# KFMC Intern Dashboard — بوابة التدريب

منصة تدريب المتدربين لمدينة الملك فهد الطبية: واجهة React عربية (RTL) + خلفية ASP.NET Core 9.

## Live demo (frontend)

- https://slpax.github.io/InternDashBoard/

The static GitHub Pages build runs with a built-in demo backend (data is stored in the browser) so the full UI works without a server.
Demo accounts (also work against the local API):

| Role | File No | Password |
|---|---|---|
| متدرب (Intern) | `13466` | `12345678` |
| مشرف / مدير التدريب (Admin + Manager) | `90001` | `12345678` |

## Backend API (ASP.NET Core 9)

The API now runs out of the box with **SQLite** (no SQL Server needed). On first start it creates `InternDashBoard.db` and seeds roles, permissions and KFMC demo data (interns, attendance from 28 Jun – 20 Aug 2026, tasks, projects, reviews, tickets, announcements, notifications).

```powershell
cd InternDashBoard.Api
dotnet run --urls http://localhost:5275
```

- Swagger: http://localhost:5275/swagger
- Health: http://localhost:5275/api/health
- Login accepts `{ "fileNo": "13466", "password": "12345678" }` or `{ "email": "...", "password": "..." }`.

Switch back to SQL Server in `appsettings.json`:

```json
"Database": { "Provider": "SqlServer" }
```

and set `ConnectionStrings:DefaultConnection`. Email sending is disabled by default (`Email:Enabled = false`); configure SMTP credentials via user-secrets or environment variables.

## Frontend (React + Vite)

```powershell
cd InternDashBoard.Web\react-app
npm install
npm run dev        # http://localhost:5173, proxies /api to http://localhost:5275
npm run build
```

If the real API is unreachable (or `VITE_DEMO_MODE=true`), the app automatically falls back to the built-in demo backend. Set `VITE_API_BASE_URL` to point the build to a deployed API.

## Structure

- `InternDashBoard.Api/` — REST API (Auth cookie, Attendance, Tasks, Projects, Reviews, Tickets, Announcements, Notifications, Interns, Users).
- `InternDashBoard.Web/react-app/` — the current React UI (login, intern dashboard, admin attendance, attendance log, tasks, tickets, projects, reviews, announcements, notifications, interns, users).
- `.github/workflows/deploy-pages.yml` — builds the React app and deploys it to GitHub Pages.
- Older Next.js / Vue experiments remain under `InternDashBoard.Web/` (`app/`, `vue-app/`) but are not used.
