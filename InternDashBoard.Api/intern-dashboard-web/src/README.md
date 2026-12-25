# KFMC Intern Dashboard Frontend

Arabic-first RTL frontend styled with KFMC-inspired forest green, muted gold, and warm white.

## Run
1. Keep the ASP.NET API running at `http://localhost:5275`.
2. Open this folder in VS Code.
3. Start `index.html` with Live Server.

If your API port changes, edit the first line in `app.js`:

```js
const API_BASE = "http://localhost:5275/api";
```

## CORS for Live Server
Add this before `builder.Build()` in `Program.cs`:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5500", "http://127.0.0.1:5500")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
```

Then after `var app = builder.Build();` and before authorization/controllers:

```csharp
app.UseCors("Frontend");
```

## Backend features wired
- Auth login / me / logout
- Registration FileNo check and register
- Attendance / manual sync
- Projects
- Tasks
- Reviews
- Tickets
- Announcements
- Notifications
- Intern list
- Intern performance
- Role-based navigation for Intern, Manager and Admin

## Thmanyah font
The CSS uses `"Thmanyah Sans"` first. Install the Thmanyah font from its official source on the computer that displays the site. The font binaries are not bundled in this project.
