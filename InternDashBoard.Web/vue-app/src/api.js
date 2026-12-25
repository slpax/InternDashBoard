export const API_BASE = "http://localhost:5275/api";

export async function api(path, options = {}) {
  const response = await fetch(API_BASE + path, {
    credentials: "include",
    headers: { "Content-Type": "application/json", ...(options.headers || {}) },
    ...options,
  });

  const text = await response.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }

  if (!response.ok) {
    throw new Error(data?.message || data?.title || `Request failed (${response.status})`);
  }
  return data;
}

export const endpoints = {
  login: "/Auth/login",
  me: "/Auth/me",
  logout: "/Auth/logout",
  checkFileNo: "/Registration/check-fileno",
  register: "/Registration/register",
  attendanceMe: "/Attendance/me",
  syncAttendance: "/Attendance/sync-file-numbers",
  projects: "/Projects",
  tasksMe: "/Tasks/me",
  reviewsMe: "/Reviews/me",
  ticketsMe: "/Tickets/me",
  tickets: "/Tickets",
  announcements: "/Announcements",
  notificationsMe: "/Notifications/me",
  interns: "/Intern",
};
