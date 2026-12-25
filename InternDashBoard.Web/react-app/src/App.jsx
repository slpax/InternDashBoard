import React, { useCallback, useEffect, useState } from "react";
import { api, endpoints } from "./api";
import Shell from "./components/Shell";
import { Loader } from "./components/Ui";
import Auth from "./pages/Auth";
import {
  Dashboard, Attendance, AttendanceLog, Tasks, Projects, Reviews, Tickets,
  Announcements, Notifications, Interns, System,
} from "./pages/Views";

export default function App() {
  const [me, setMe] = useState(null);
  const [checking, setChecking] = useState(true);
  const [view, setView] = useState("dashboard");

  const refreshMe = useCallback(async () => {
    try {
      const user = await api(endpoints.me);
      setMe(user);
      return user;
    } catch {
      setMe(null);
      return null;
    } finally {
      setChecking(false);
    }
  }, []);

  useEffect(() => { refreshMe(); }, [refreshMe]);

  if (checking) {
    return <div style={{ minHeight: "100vh", display: "grid", placeItems: "center" }}><Loader label="جارٍ تحميل لوحة التحكم..." /></div>;
  }

  if (!me) {
    return (
      <Auth
        onLoggedIn={async () => {
          setView("dashboard");
          await refreshMe();
        }}
      />
    );
  }

  const roles = me.roles || me.Roles || [];
  const role = roles.includes("Admin") ? "Admin" : roles.includes("Manager") ? "Manager" : roles.includes("Intern") ? "Intern" : roles[0] || "Intern";

  async function logout() {
    try { await api(endpoints.logout, { method: "POST" }); } catch { /* ignore */ }
    setMe(null);
    setView("dashboard");
  }

  const pages = {
    dashboard: <Dashboard me={me} role={role} go={setView} />,
    attendance: <Attendance role={role} me={me} go={setView} />,
    "attendance-log": <AttendanceLog role={role} me={me} go={setView} />,
    tasks: <Tasks role={role} me={me} />,
    projects: <Projects role={role} me={me} />,
    reviews: <Reviews role={role} me={me} />,
    tickets: <Tickets role={role} me={me} />,
    announcements: <Announcements role={role} />,
    notifications: <Notifications me={me} />,
    interns: <Interns />,
    system: <System />,
  };

  return (
    <Shell me={me} role={role} view={view} setView={setView} onLogout={logout}>
      {pages[view] || pages.dashboard}
    </Shell>
  );
}
