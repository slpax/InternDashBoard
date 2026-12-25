# KFMC Intern Dashboard — local setup

The browser talks only to the frontend. The frontend's server-side proxy forwards requests to the ASP.NET API, so the API address and authentication cookie are not handled directly by browser components.

## 1. Start the ASP.NET API

In PowerShell:

```powershell
cd C:\Users\22500\OneDrive\code\projects\InternDashBoard\interndashboard.api
dotnet run
```

Confirm that this opens successfully:

```text
http://localhost:5275/api/health
```

## 2. Connect the frontend to the API

Create this file inside `interndashboard.web`:

```text
.env.local
```

Put only this line inside it:

```dotenv
KFMC_API_BASE_URL=http://localhost:5275/api
```

Do not put passwords, database connection strings, or user credentials in this file. `.env.local` is ignored by Git.

## 3. Start the frontend

Open a second PowerShell window:

```powershell
cd C:\Users\22500\OneDrive\code\projects\InternDashBoard\interndashboard.web
npm install
npm run dev
```

Open the URL printed by Vite, normally `http://localhost:5173`.

## Attendance behavior

- Intern: `/Attendance/me` and `/Attendance/summary/me`; only the signed-in intern's data is requested.
- Manager/Admin: searches with File Number through `/Attendance/manager/intern-progress`.
- Compatibility: if the full-progress endpoint is not available yet, the frontend falls back to `/Attendance/manager/intern-report` and clearly labels the result as weekly.
- Export: Manager/Admin only through `/Attendance/manager/export-excel`.
- Manual source sync: Admin button through `/Attendance/sync-attendance`.
- No frontend attendance request sends or displays the database `UserId`.
- Friday and Saturday must be excluded by backend reporting logic; the frontend does not invent absence records.

## Full-progress response contract

For complete history instead of one week, the backend should expose:

```text
POST /api/Attendance/manager/intern-progress
```

Request:

```json
{
  "fileNo": "13466",
  "fromDate": null,
  "toDate": null
}
```

The response should include `fileNo`, `fullName`, `periodStart`, `periodEnd`, `present`, `late`, `absent`, `excused`, `totalHours`, `averageHoursPerWorkedDay`, `averageHoursPerWeek`, `attendancePercentage`, `days`, `dailyHours`, and `weeklyProgress`.

Keep user lookup, authorization, weekend rules, and calculations in ASP.NET services. The React page should only present the authorized DTO returned by the API.

## Before production

1. Remove temporary anonymous password/test endpoints.
2. Set the authentication cookie to HTTPS-only in production.
3. Host ASP.NET and SQL Server on an always-on server; Firebase Hosting alone cannot run the .NET API.
4. Set `KFMC_API_BASE_URL` on the frontend host to the public HTTPS API URL ending in `/api`.
5. Restrict backend CORS to the final frontend domain if any browser-to-API calls are retained.
