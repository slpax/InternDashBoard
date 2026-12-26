using InternDashBoard.Api.Data;
using InternDashBoard.Api.Features.Attendance.Import;
using InternDashBoard.Api.Features.Attendance.Manager;
using InternDashBoard.Api.Features.Attendance.Reporting;
using InternDashBoard.Api.Features.Attendance.Sync;
using InternDashBoard.Api.Services.Attendance;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using InternDashBoard.Api.Features.AccountSecurity;
using Microsoft.AspNetCore.RateLimiting;
using InternDashBoard.Api.Features.Email;

using UserModel = InternDashBoard.Api.Models.User;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// DATABASE
// ----------------------------------------------------

// Database provider: SQLite by default (zero-setup, file database),
// SQL Server when Database:Provider = "SqlServer".
var databaseProvider =
    builder.Configuration["Database:Provider"] ?? "Sqlite";

var useSqlite = !string.Equals(
    databaseProvider, "SqlServer",
    StringComparison.OrdinalIgnoreCase);

InternDashBoardContext.UseSqliteDefaults = useSqlite;

builder.Services.AddDbContext<InternDashBoardContext>(
    options =>
    {
        if (useSqlite)
        {
            var sqliteConnection =
                builder.Configuration.GetConnectionString(
                    "SqliteConnection")
                ?? "Data Source=InternDashBoard.db";

            options.UseSqlite(sqliteConnection);
            return;
        }

        var connectionString =
            builder.Configuration.GetConnectionString(
                "DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The DefaultConnection connection string is missing.");
        }

        options.UseSqlServer(connectionString);
    });

// ----------------------------------------------------
// PASSWORD HASHING
// ----------------------------------------------------

// Hashes and verifies user passwords securely.
builder.Services.AddScoped<
    IPasswordHasher<UserModel>,
    PasswordHasher<UserModel>>();

// ----------------------------------------------------
// EXISTING ATTENDANCE SERVICE
// ----------------------------------------------------

// Handles File Number eligibility and reads attendance
// from our SQL Server database.
builder.Services.AddHttpClient<
    IAttendanceService,
    HospitalAttendanceService>(client =>
{
    client.BaseAddress =
        new Uri("https://attendance.wdbcs.com/");

    client.Timeout =
        TimeSpan.FromSeconds(90);

    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 InternDashBoard/1.0");
});

// ----------------------------------------------------
// WDBCS ATTENDANCE WEBSITE CLIENT
// ----------------------------------------------------

// Downloads and parses the external WDBCS HTML page.
builder.Services.AddHttpClient<
    IAttendanceWebsiteClient,
    WdbcsAttendanceWebsiteClient>(client =>
{
    client.BaseAddress =
        new Uri("https://attendance.wdbcs.com/");

    client.Timeout =
        TimeSpan.FromMinutes(5);

    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 InternDashBoard/1.0");

    client.DefaultRequestHeaders.Accept.ParseAdd(
        "text/html");
});

// ----------------------------------------------------
// ATTENDANCE WEBSITE SYNCHRONIZATION
// ----------------------------------------------------

// Matches WDBCS File Numbers to registered interns,
// then inserts or updates attendance in SQL Server.
builder.Services.AddScoped<
    IAttendanceWebsiteSyncService,
    AttendanceWebsiteSyncService>();

// ----------------------------------------------------
// EXCEL ATTENDANCE IMPORT
// ----------------------------------------------------

// Reads and validates uploaded Excel attendance rows.
builder.Services.AddScoped<
    IAttendanceFileParser,
    AttendanceExcelFileParser>();

// Saves validated Excel rows into SQL Server.
builder.Services.AddScoped<
    IAttendanceImportService,
    AttendanceImportService>();

// ----------------------------------------------------
// INTERN ATTENDANCE REPORTING
// ----------------------------------------------------

// Calculates weekly attendance cards and diagram data
// for the logged-in intern.
builder.Services.AddScoped<
    IAttendanceReportService,
    AttendanceReportService>();

// ----------------------------------------------------
// MANAGER ATTENDANCE REPORTING
// ----------------------------------------------------

// Searches for an intern by File Number and calculates
// the Manager's weekly attendance report.
builder.Services.AddScoped<
    IManagerAttendanceReportService,
    ManagerAttendanceReportService>();

// Generates the Manager-only Excel workbook.
builder.Services.AddScoped<
    IManagerAttendanceExcelExporter,
    ManagerAttendanceExcelExporter>();

// ----------------------------------------------------
// BACKGROUND SYNCHRONIZATION
// ----------------------------------------------------

// Do not enable the old AttendanceSyncBackgroundService
// yet because it currently synchronizes File Numbers every
// five minutes.
//
// After manual synchronization and Manager reports are fully
// tested, we will replace it with the Sunday–Thursday,
// 08:00–16:00, every-15-minute implementation.
//
// builder.Services.AddHostedService<
//     AttendanceSyncBackgroundService>();

// ----------------------------------------------------
// CONTROLLERS
// ----------------------------------------------------

builder.Services.AddControllers();

// ----------------------------------------------------
// AUTHENTICATION
// ----------------------------------------------------

// Authentication verifies who the user is.
// The login identity is stored in a protected cookie.
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name =
            "InternDashBoard.Auth";

        // JavaScript cannot read the authentication cookie.
        options.Cookie.HttpOnly = true;

        // Appropriate for localhost development.
        options.Cookie.SameSite =
            SameSiteMode.Lax;

        // Mark the cookie Secure automatically when the site is served over HTTPS.
        // Can be forced with Cookies:SecureAlways = true once HTTPS is guaranteed.
        options.Cookie.SecurePolicy =
            builder.Configuration.GetValue("Cookies:SecureAlways", false)
                ? CookieSecurePolicy.Always
                : CookieSecurePolicy.SameAsRequest;

        options.Cookie.Path = "/";

        // Login expires after 30 minutes.
        options.ExpireTimeSpan =
            TimeSpan.FromMinutes(30);

        // Do not silently extend the login expiration.
        options.SlidingExpiration = false;

        // APIs return 401 instead of redirecting
        // to an HTML login page.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            return System.Threading.Tasks.Task
                .CompletedTask;
        };

        // APIs return 403 when the user is logged in
        // but lacks the required role or permission.
        options.Events.OnRedirectToAccessDenied =
            context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;

                return System.Threading.Tasks.Task
                    .CompletedTask;
            };
    });

// ----------------------------------------------------
// AUTHORIZATION
// ----------------------------------------------------

// Authorization decides what an authenticated user
// is allowed to access.
builder.Services.AddAuthorization(options =>
{
    // Can view intern information.
    options.AddPolicy(
        "Interns.View",
        policy =>
            policy.RequireClaim(
                "permission",
                "interns.view"));

    // Can view general attendance information.
    options.AddPolicy(
        "Attendance.View",
        policy =>
            policy.RequireClaim(
                "permission",
                "attendance.view"));

    // Manager/Admin can view other interns.
    options.AddPolicy(
        "Attendance.ViewAll",
        policy =>
            policy.RequireClaim(
                "permission",
                "attendance.view_all"));

    // Manager/Admin can export attendance.
    options.AddPolicy(
        "Attendance.Export",
        policy =>
            policy.RequireClaim(
                "permission",
                "attendance.export"));

    // Can create and manage tasks.
    options.AddPolicy(
        "Tasks.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "tasks.manage"));

    // Can create and manage projects.
    options.AddPolicy(
        "Projects.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "projects.manage"));

    // Can manage users.
    options.AddPolicy(
        "Users.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "users.manage"));

    // Can manage intern reviews.
    options.AddPolicy(
        "Reviews.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "reviews.manage"));

    // Can manage support tickets.
    options.AddPolicy(
        "Tickets.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "tickets.manage"));

    // Can manage announcements.
    options.AddPolicy(
        "Announcements.Manage",
        policy =>
            policy.RequireClaim(
                "permission",
                "announcements.manage"));
});

// ----------------------------------------------------
// SWAGGER
// ----------------------------------------------------

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ----------------------------------------------------
// CORS
// ----------------------------------------------------

// Allows the local Vite frontend to call the API
// and send the protected authentication cookie.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:Origins").Get<string[]>()
    ?? new[]
    {
        "http://localhost:5173",
        "http://127.0.0.1:5173"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "Frontend",
        policy =>
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
});

// Account password and email security.
builder.Services.AddScoped<
    IAccountSecurityService,
    AccountSecurityService>();



// Limits forgot-password requests by IP address.
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy(
        "ForgotPassword",
        httpContext =>
        {
            var address =
                httpContext.Connection
                    .RemoteIpAddress?
                    .ToString()
                ?? "unknown";

            return RateLimitPartition
                .GetFixedWindowLimiter(
                    address,
                    _ => new
                        FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window =
                                TimeSpan.FromMinutes(10),

                            QueueLimit = 0,

                            AutoReplenishment = true
                        });
        });
});

builder.Services.AddScoped<
    IAccountSecurityService,
    AccountSecurityService>();

    // ----------------------------------------------------
// EMAIL CONFIGURATION AND SERVICES
// ----------------------------------------------------

// Reads the "Email" section from appsettings.json.
builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection(
        EmailOptions.SectionName));

// Queues task and announcement emails.
builder.Services.AddScoped<
    IEmailQueue,
    EmailQueue>();

// Sends queued messages through Gmail SMTP.
builder.Services.AddScoped<
    IEmailSender,
    SmtpEmailSender>();

// Processes notifications.EmailOutbox.
builder.Services.AddHostedService<
    EmailOutboxWorker>();

// ----------------------------------------------------
// BUILD APPLICATION
// ----------------------------------------------------

var app = builder.Build();

// ----------------------------------------------------
// DATABASE SCHEMA + DEMO SEED
// ----------------------------------------------------

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider
        .GetRequiredService<ILogger<Program>>();

    try
    {
        var database = scope.ServiceProvider
            .GetRequiredService<InternDashBoardContext>();

        var hasher = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<UserModel>>();

        await database.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(database, hasher);
    }
    catch (Exception exception)
    {
        logger.LogError(
            exception,
            "Database initialization failed. The API will start, but database-backed endpoints may be unavailable.");
    }
}

// ----------------------------------------------------
// STATIC FRONTEND (wwwroot) — the React build is copied
// here by the deployment script so the UI and API share
// one origin (cookies/CORS work without extra setup).
// ----------------------------------------------------

app.UseDefaultFiles();
app.UseStaticFiles();

// ----------------------------------------------------
// CORS
// ----------------------------------------------------

app.UseCors("Frontend");

// ----------------------------------------------------
// SWAGGER
// ----------------------------------------------------

// Keep Swagger enabled during local development.
app.UseSwagger();
app.UseSwaggerUI();

// ----------------------------------------------------
// HTTPS
// ----------------------------------------------------

// Avoid localhost HTTPS redirection warnings while
// developing on http://localhost:5275.
//
// Production environments still redirect to HTTPS.
if (app.Configuration.GetValue("HttpsRedirection:Enabled", false))
{
    app.UseHttpsRedirection();
}

app.UseRateLimiter();


// ----------------------------------------------------
// AUTHENTICATION + AUTHORIZATION
// ----------------------------------------------------

// Authentication must run before Authorization.
app.UseAuthentication();
app.UseAuthorization();

// ----------------------------------------------------
// CONTROLLER ROUTES
// ----------------------------------------------------

app.MapControllers();

// SPA fallback: any non-API route returns the React index.html.
var spaIndex = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
if (spaIndex.Exists && app.Environment.WebRootPath is { Length: > 0 } webRoot)
{
    var spaIndexPath = Path.Combine(webRoot, "index.html");

    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(spaIndexPath);
    });
}

// ----------------------------------------------------
// DATABASE HEALTH CHECK
// ----------------------------------------------------

// GET /api/health
//
// Confirms that the API can connect to SQL Server.
app.MapGet(
    "/api/health",
    async (InternDashBoardContext database) =>
    {
        try
        {
            await database.Database
                .OpenConnectionAsync();

            return Results.Ok(new
            {
                status = "OK",

                database = database.Database
                    .GetDbConnection()
                    .Database,

                server = database.Database
                    .GetDbConnection()
                    .DataSource
            });
        }
        catch (Exception exception)
        {
            return Results.Problem(
                title: "Database connection failed",
                detail: exception.Message);
        }
        finally
        {
            await database.Database
                .CloseConnectionAsync();
        }
    });

// ----------------------------------------------------
// START APPLICATION
// ----------------------------------------------------

app.Run();