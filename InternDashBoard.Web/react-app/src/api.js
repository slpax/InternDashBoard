import { demoRequest } from "./demo";

const ENV_BASE = import.meta.env.VITE_API_BASE_URL;
const FORCED_DEMO = import.meta.env.VITE_DEMO_MODE === "true" || ENV_BASE === "demo";
const API_BASE = (ENV_BASE && ENV_BASE !== "demo" ? ENV_BASE : "/api").replace(/\/$/, "");

let demoActive = FORCED_DEMO;

export const isDemo = () => demoActive;
export const API_BASE_URL = API_BASE;

export class ApiError extends Error {
  constructor(message, status = 0) { super(message); this.status = status; }
}
class UnreachableError extends Error {}

async function realRequest(path, options) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 12000);
  let response;
  try {
    response = await fetch(API_BASE + path, {
      credentials: "include",
      ...options,
      signal: controller.signal,
      headers: { Accept: "application/json", ...(options?.body ? { "Content-Type": "application/json" } : {}), ...(options?.headers || {}) },
    });
  } catch {
    clearTimeout(timer);
    throw new UnreachableError();
  }
  clearTimeout(timer);
  const contentType = response.headers.get("content-type") || "";
  const text = await response.text();
  let data = null;
  if (contentType.includes("json") && text) { try { data = JSON.parse(text); } catch { data = null; } }
  if (!response.ok) {
    // A static host (GitHub Pages etc.) answers /api/* with HTML 404/405 -> treat as "API not deployed".
    if (!contentType.includes("json")) throw new UnreachableError();
    throw new ApiError(data?.message || data?.title || `Request failed (${response.status})`, response.status);
  }
  if (text && data === null && (contentType.includes("html") || text.trim().startsWith("<"))) throw new UnreachableError();
  return data;
}

/** Calls the real API, transparently switching to the built-in demo backend if the API is unreachable. */
export async function api(path, options = {}) {
  if (demoActive) return demoRequest(path, options);
  try {
    return await realRequest(path, options);
  } catch (error) {
    if (error instanceof UnreachableError) {
      demoActive = true;
      return demoRequest(path, options);
    }
    throw error;
  }
}

export async function downloadFile(path, body, fallbackName) {
  if (demoActive) {
    const res = await demoRequest(path, { method: "POST", body: JSON.stringify(body) });
    if (res?.__file) {
      const blob = new Blob([res.csv], { type: "text/csv;charset=utf-8" });
      triggerDownload(blob, res.fileName || fallbackName);
      return;
    }
    throw new ApiError("Export is not available in demo mode.");
  }
  let response;
  try {
    response = await fetch(API_BASE + path, {
      method: "POST", credentials: "include",
      headers: { "Content-Type": "application/json" }, body: JSON.stringify(body),
    });
  } catch {
    demoActive = true;
    const res = await demoRequest(path, { method: "POST", body: JSON.stringify(body) });
    const blob = new Blob([res.csv], { type: "text/csv;charset=utf-8" });
    triggerDownload(blob, res.fileName || fallbackName);
    return;
  }
  if (!response.ok) {
    let message = `تعذّر التصدير (${response.status})`;
    try { const j = await response.json(); message = j.message || message; } catch { /* ignore */ }
    throw new ApiError(message, response.status);
  }
  const blob = await response.blob();
  const cd = response.headers.get("content-disposition") || "";
  const match = /filename\*?=(?:UTF-8''|")?([^";]+)/i.exec(cd);
  triggerDownload(blob, match ? decodeURIComponent(match[1].replace(/"/g, "")) : fallbackName);
}

function triggerDownload(blob, fileName) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url; a.download = fileName; document.body.appendChild(a); a.click();
  a.remove(); setTimeout(() => URL.revokeObjectURL(url), 2000);
}

export const endpoints = {
  login: "/Auth/login",
  me: "/Auth/me",
  logout: "/Auth/logout",
  checkFileNo: "/Registration/check-fileno",
  register: "/Registration/register",
  attendanceMe: "/Attendance/me",
  attendanceSummaryMe: "/Attendance/summary/me",
  interns: "/Intern/list",
  projects: "/Projects",
  tasks: "/Tasks",
  tasksMe: "/Tasks/me",
  reviews: "/Reviews/me",
  tickets: "/Tickets",
  ticketsMe: "/Tickets/me",
  announcements: "/Announcements",
  notificationsMe: "/Notifications/me",
};

export const managerReportPath = "/Attendance/manager/intern-progress";
export const managerExportPath = "/Attendance/manager/export-excel";

/** Reads a property regardless of backend casing (camelCase / PascalCase). */
export const pick = (obj, ...keys) => {
  if (!obj) return undefined;
  for (const k of keys) if (obj[k] !== undefined && obj[k] !== null) return obj[k];
  return undefined;
};
export const asArray = (x) => (Array.isArray(x) ? x : Array.isArray(x?.items) ? x.items : Array.isArray(x?.data) ? x.data : Array.isArray(x?.$values) ? x.$values : []);
