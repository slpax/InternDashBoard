<#
.SYNOPSIS
  Full deploy of the KFMC Intern Dashboard (React UI + ASP.NET Core API + SQL Server database)
  to SmarterASP.NET over FTP.

.DESCRIPTION
  1. Builds the React app (same-origin API, demo fallback disabled) and copies it to InternDashBoard.Api\wwwroot.
  2. Publishes the API in Release mode to .\publish.
  3. Writes publish\appsettings.Production.json (SqlServer provider + your connection string + CORS) — never committed.
  4. Uploads the publish folder to the SmarterASP site over FTP (takes the app offline while files are replaced).

  Get FTP host/user/password and the SQL connection string from the SmarterASP control panel:
    Websites -> your site -> FTP details / WebDeploy
    Databases -> MSSQL -> Connection String Examples

.EXAMPLE
  .\scripts\deploy-smarterasp.ps1 -FtpHost "ftp.yoursite.smarterasp.net" -FtpUser "yoursite" -FtpPassword "***" `
      -SqlConnectionString "Data Source=sqlXXXX.site4now.net;Initial Catalog=DB_XXXX;User Id=DB_XXXX_admin;Password=***" `
      -SiteUrl "https://yoursite.smarterasp.net"
#>
param(
    [Parameter(Mandatory = $true)][string]$FtpHost,
    [Parameter(Mandatory = $true)][string]$FtpUser,
    [Parameter(Mandatory = $true)][string]$FtpPassword,
    [Parameter(Mandatory = $true)][string]$SqlConnectionString,
    [string]$SiteUrl = "",
    [string]$FtpRoot = "",
    [string]$Configuration = "Release",
    [switch]$UseSsl,
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$apiDir = Join-Path $root "InternDashBoard.Api"
$webDir = Join-Path $root "InternDashBoard.Web\react-app"
$wwwroot = Join-Path $apiDir "wwwroot"
$publishDir = Join-Path $root "publish"

# ------------------------------------------------------------
# 1. React build -> API wwwroot
# ------------------------------------------------------------
if (-not $SkipBuild) {
    Write-Host "==> Building React app (same-origin /api)..." -ForegroundColor Cyan
    Push-Location $webDir
    try {
        if (-not (Test-Path "node_modules")) { npm ci }
        # Same-origin API, real backend (demo fallback only kicks in if the API is unreachable).
        $env:VITE_API_BASE_URL = ""
        $env:VITE_DEMO_MODE = "false"
        npm run build
        if ($LASTEXITCODE -ne 0) { throw "npm run build failed" }
    } finally { Pop-Location }

    if (Test-Path $wwwroot) { Remove-Item $wwwroot -Recurse -Force }
    New-Item -ItemType Directory -Path $wwwroot | Out-Null
    Copy-Item (Join-Path $webDir "dist\*") $wwwroot -Recurse -Force
} elseif (-not (Test-Path (Join-Path $wwwroot "index.html"))) {
    throw "wwwroot\index.html not found. Run without -SkipBuild first."
}

# ------------------------------------------------------------
# 2. Publish API
# ------------------------------------------------------------
Write-Host "==> Publishing API ($Configuration)..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
dotnet publish $apiDir -c $Configuration -o $publishDir --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# ------------------------------------------------------------
# 3. Production configuration (not committed to the repo)
# ------------------------------------------------------------
$origins = @("https://slpax.github.io")
if ($SiteUrl) { $origins = @($SiteUrl.TrimEnd("/")) + $origins }
$prodConfig = [ordered]@{
    Database          = @{ Provider = "SqlServer" }
    ConnectionStrings = @{ DefaultConnection = $SqlConnectionString }
    Cors              = @{ Origins = $origins }
    Email             = @{ Enabled = $false }
} | ConvertTo-Json -Depth 5
[IO.File]::WriteAllText(
    (Join-Path $publishDir "appsettings.Production.json"),
    $prodConfig,
    (New-Object System.Text.UTF8Encoding($false))
)

# ------------------------------------------------------------
# 4. FTP upload
# ------------------------------------------------------------
function Get-FtpUrl([string]$relativePath) {
    $rel = ($relativePath -replace '\\', '/').TrimStart('/')
    $prefix = if ($FtpRoot) { $FtpRoot.Trim('/') + "/" } else { "" }
    $scheme = if ($UseSsl) { "ftps" } else { "ftp" }
    return "$scheme`://$FtpHost/$prefix$rel"
}

$curl = (Get-Command curl.exe -ErrorAction SilentlyContinue).Source
if (-not $curl) { $curl = "curl.exe" }

function Send-FtpFile([string]$localFile, [string]$url) {
    $out = & $curl --silent --show-error --fail --ftp-create-dirs --retry 3 `
        --user "${FtpUser}:${FtpPassword}" -T $localFile $url 2>&1
    if ($LASTEXITCODE -ne 0) { throw "FTP upload failed for $url`n$out" }
}

$offlineFile = Join-Path $publishDir "app_offline.htm"
[IO.File]::WriteAllText($offlineFile, "<!doctype html><html><body style='font-family:sans-serif;text-align:center;padding:60px'><h2>Updating the application…</h2><p>Please try again in a minute.</p></body></html>", (New-Object System.Text.UTF8Encoding($false)))

$offlineUrl = Get-FtpUrl "app_offline.htm"
$rootUrl = if ($FtpRoot) { "$(if ($UseSsl) { 'ftps' } else { 'ftp' })://$FtpHost/$($FtpRoot.Trim('/'))/" } else { "$(if ($UseSsl) { 'ftps' } else { 'ftp' })://$FtpHost/" }

Write-Host "==> Taking app offline on $FtpHost ..." -ForegroundColor Cyan
Send-FtpFile $offlineFile $offlineUrl
Start-Sleep -Seconds 4

try {
    $files = Get-ChildItem $publishDir -Recurse -File | Where-Object { $_.Name -ne "app_offline.htm" }
    Write-Host "==> Uploading $($files.Count) files..." -ForegroundColor Cyan
    $i = 0
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($publishDir.Length + 1)
        Send-FtpFile $f.FullName (Get-FtpUrl $rel)
        $i++
        if ($i % 25 -eq 0) { Write-Host "    uploaded $i / $($files.Count)" }
    }
    Write-Host "==> Upload complete ($i files)." -ForegroundColor Green
} finally {
    Write-Host "==> Bringing app back online..." -ForegroundColor Cyan
    & $curl --silent --show-error --user "${FtpUser}:${FtpPassword}" -Q "DELE app_offline.htm" $rootUrl | Out-Null
}

if ($SiteUrl) {
    Write-Host "Done. Open: $SiteUrl" -ForegroundColor Green
    Write-Host "Health check: $($SiteUrl.TrimEnd('/'))/api/health"
}
