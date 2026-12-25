"use client";

import Image from "next/image";
import { FormEvent, ReactNode, useCallback, useEffect, useMemo, useState } from "react";
import {
  Activity, AlertTriangle, Bell, CalendarDays, CheckCircle2, ChevronLeft, ClipboardCheck,
  CircleHelp, Clock3, Download, ExternalLink,
  FolderKanban, LayoutDashboard, LoaderCircle, LogOut, Menu, MessageCircle, Megaphone,
  Mail, Pencil, Phone, Plus, RefreshCw, Search, ShieldCheck, Star, TicketCheck, Trash2,
  TrendingUp, UserCog, UserRound, UsersRound, X,
} from "lucide-react";
import {
  Bar, BarChart, CartesianGrid, Cell, Legend, Line, LineChart,
  ResponsiveContainer, Tooltip, XAxis, YAxis,
} from "recharts";

type Row = Record<string, unknown>;
type Role = "Intern" | "Manager" | "Admin" | "User";
type ViewKey = "dashboard" | "interns" | "attendance" | "tasks" | "projects" | "reviews" | "tickets" | "announcements" | "notifications" | "directory";
type Session = { fileNo?: string; fullName: string; email: string; roles: string[]; permissions: string[] };
type ApiError = Error & { status?: number };
type AttendanceRecord = {
  fileNo?: string;
  date: string;
  attendanceType: string;
  checkInTime?: string | null;
  checkOutTime?: string | null;
  status: string;
};
type AttendanceDay = AttendanceRecord & { dayName?: string; hours?: number };
type DailyHours = { date: string; hours: number };
type WeeklyProgress = {
  weekStart: string;
  totalHours: number;
  present: number;
  late: number;
  absent: number;
};
type AttendanceProgress = {
  fileNo?: string;
  fullName?: string;
  periodStart?: string;
  periodEnd?: string;
  weekStart?: string;
  weekEnd?: string;
  present: number;
  late: number;
  absent: number;
  excused: number;
  totalHours: number;
  averageHoursPerWorkedDay: number;
  averageHoursPerWeek?: number;
  attendancePercentage: number;
  days: AttendanceDay[];
  dailyHours: DailyHours[];
  weeklyProgress: WeeklyProgress[];
};
const API = "/api/backend";

async function api<T = unknown>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers);
  if (options.body && !(options.body instanceof FormData) && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
  const response = await fetch(`${API}${path}`, { credentials: "include", ...options, headers });
  const raw = await response.text();
  let data: unknown = null;
  try { data = raw ? JSON.parse(raw) : null; } catch { data = raw; }
  if (!response.ok) {
    const body = data as Row | null;
    const validationErrors = body?.errors && typeof body.errors === "object"
      ? Object.values(body.errors as Record<string, unknown>)
        .flatMap(value => Array.isArray(value) ? value : [value])
        .map(String)
        .join(" ")
      : "";
    const rawMessage = String(body?.message ?? validationErrors ?? body?.title ?? (typeof data === "string" ? data : "تعذّر تنفيذ الطلب"));
    const error = new Error(translateApiMessage(rawMessage)) as ApiError;
    error.status = response.status;
    throw error;
  }
  return data as T;
}

function translateApiMessage(message: string): string {
  const translations: Record<string, string> = {
    "Title is required.": "العنوان مطلوب.",
    "Announcement body is required.": "محتوى الإعلان مطلوب.",
    "Department does not exist.": "الإدارة المحددة غير موجودة.",
    "Expiration date must be in the future.": "يجب أن يكون تاريخ الانتهاء في المستقبل.",
    "Assigned user does not exist.": "المتدرب المحدد غير موجود.",
    "Project does not exist.": "المشروع المحدد غير موجود.",
    "Assigned user is not a member of this project.": "المتدرب المحدد ليس عضوًا نشطًا في هذا المشروع. اختر بدون مشروع أو أضفه إلى المشروع أولًا.",
    "Status must be Not Started, In Progress, or Completed.": "حالة المهمة غير صالحة.",
  };
  return translations[message] ?? message;
}

async function downloadApiFile(path: string, body: unknown, fallbackName: string): Promise<void> {
  const response = await fetch(`${API}${path}`, {
    method: "POST",
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!response.ok) {
    const raw = await response.text();
    let message = "تعذّر تنزيل الملف";
    try { message = String((JSON.parse(raw) as Row).message ?? message); } catch { if (raw) message = raw; }
    const error = new Error(message) as ApiError;
    error.status = response.status;
    throw error;
  }
  const blob = await response.blob();
  const disposition = response.headers.get("content-disposition") ?? "";
  const match = disposition.match(/filename\*?=(?:UTF-8''|\")?([^\";]+)/i);
  const fileName = match ? decodeURIComponent(match[1].replace(/\"/g, "")) : fallbackName;
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

const rows = (value: unknown): Row[] => Array.isArray(value) ? value as Row[] : [];
const get = (row: Row | null | undefined, ...keys: string[]): unknown => {
  if (!row) return undefined;
  for (const key of keys) if (row[key] !== undefined && row[key] !== null) return row[key];
};
const text = (row: Row | null | undefined, ...keys: string[]) => String(get(row, ...keys) ?? "—");
const number = (row: Row | null | undefined, ...keys: string[]) => Number(get(row, ...keys) ?? 0);
const formatDate = (value: unknown) => {
  if (!value) return "—";
  const date = new Date(String(value));
  return Number.isNaN(date.getTime()) ? String(value) : new Intl.DateTimeFormat("ar-SA", { day: "numeric", month: "short", year: "numeric" }).format(date);
};
const initials = (name: string) => name.split(" ").filter(Boolean).slice(0, 2).map(part => part[0]).join("") || "م";

const managerNav: Array<{ key: ViewKey; label: string; icon: typeof LayoutDashboard }> = [
  { key: "dashboard", label: "الرئيسية", icon: LayoutDashboard }, { key: "interns", label: "المتدربون", icon: UsersRound },
  { key: "attendance", label: "الحضور", icon: CalendarDays }, { key: "tasks", label: "المهام", icon: ClipboardCheck },
  { key: "projects", label: "المشاريع", icon: FolderKanban }, { key: "reviews", label: "التقييمات", icon: Star },
  { key: "tickets", label: "التذاكر", icon: TicketCheck }, { key: "announcements", label: "الإعلانات", icon: Megaphone },
  { key: "notifications", label: "الإشعارات", icon: Bell },
];
const internNav = managerNav.filter(item => item.key !== "interns");
const navByRole: Record<Role, typeof managerNav> = { Intern: internNav, Manager: managerNav, Admin: [...managerNav, { key: "directory", label: "المستخدمون والإدارات", icon: ShieldCheck }], User: internNav };
const viewTitles: Record<ViewKey, [string, string]> = {
  dashboard: ["مساحة العمل", "لوحة المتابعة"], interns: ["إدارة البرنامج", "المتدربون"], attendance: ["الالتزام", "الحضور"],
  tasks: ["العمل اليومي", "المهام"], projects: ["فرق العمل", "المشاريع"], reviews: ["الأداء", "التقييمات"],
  tickets: ["الدعم", "التذاكر"], announcements: ["التواصل", "الإعلانات"], notifications: ["التحديثات", "الإشعارات"],
  directory: ["إدارة النظام", "المستخدمون والإدارات"],
};

export default function Home() {
  const [session, setSession] = useState<Session | null>(null);
  const [booting, setBooting] = useState(true);
  const [securityFlowReady, setSecurityFlowReady] = useState(false);
  const [resetToken, setResetToken] = useState("");
  const [view, setView] = useState<ViewKey>("dashboard");
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [notice, setNotice] = useState("");
  const loadSession = useCallback(async () => {
    try {
      const data = await api<Row>("/Auth/me");
      const fileNo = text(data, "fileNo", "FileNo");
      setSession({ fileNo: fileNo === "—" ? undefined : fileNo, fullName: text(data, "fullName", "FullName"), email: text(data, "email", "Email"), roles: (get(data, "roles", "Roles") as string[]) ?? [], permissions: (get(data, "permissions", "Permissions") as string[]) ?? [] });
    } catch { setSession(null); } finally { setBooting(false); }
  }, []);
  useEffect(() => {
    const timer = window.setTimeout(() => void loadSession(), 0);
    return () => window.clearTimeout(timer);
  }, [loadSession]);
  useEffect(() => {
    const timer = window.setTimeout(() => {
      const token = new URLSearchParams(window.location.search).get("resetToken")?.trim() ?? "";
      setResetToken(token);
      setSecurityFlowReady(true);
    }, 0);
    return () => window.clearTimeout(timer);
  }, []);
  const role = useMemo<Role>(() => session?.roles.includes("Admin") ? "Admin" : session?.roles.includes("Manager") ? "Manager" : session?.roles.includes("Intern") ? "Intern" : "User", [session]);
  const showNotice = (message: string) => { setNotice(message); window.setTimeout(() => setNotice(""), 4200); };
  const logout = async () => { try { await api("/Auth/logout", { method: "POST" }); } finally { setSession(null); setView("dashboard"); } };
  const finishAuthentication = async () => {
    await loadSession();
    setResetToken("");
  };
  if (booting || !securityFlowReady) return <FullPageLoader />;
  if (resetToken || !session) return <AccessPortal initialResetToken={resetToken} onAuthenticated={finishAuthentication} />;
  return (
    <div className="app-shell" dir="rtl">
      <button className="mobile-menu" aria-label="فتح القائمة" onClick={() => setSidebarOpen(true)}><Menu size={22} /></button>
      {sidebarOpen && <button className="sidebar-backdrop" aria-label="إغلاق القائمة" onClick={() => setSidebarOpen(false)} />}
      <aside className={`sidebar ${sidebarOpen ? "is-open" : ""}`}>
        <div className="sidebar-brand"><Logo /><div><strong>بوابة التدريب</strong><span>مدينة الملك فهد الطبية</span></div><button className="sidebar-close" onClick={() => setSidebarOpen(false)} aria-label="إغلاق"><X size={19} /></button></div>
        <span className="nav-label">مساحة {role === "Intern" ? "المتدرب" : role === "Manager" ? "الإدارة" : "النظام"}</span>
        <nav className="main-nav" aria-label="التنقل الرئيسي">{navByRole[role].map(item => { const Icon = item.icon; return <button key={item.key} className={view === item.key ? "active" : ""} onClick={() => { setView(item.key); setSidebarOpen(false); }}><Icon size={19} /><span>{item.label}</span><ChevronLeft size={15} /></button>; })}</nav>
        <div className="sidebar-status"><Activity size={18} /><div><strong>بيانات مباشرة</strong><span>كل الأرقام من النظام الفعلي</span></div></div>
        <div className="sidebar-profile"><div className="avatar">{initials(session.fullName)}</div><div><strong>{session.fullName}</strong><span>{role === "Intern" ? "متدرب" : role === "Manager" ? "مدير" : "مسؤول النظام"}</span></div><button onClick={logout} aria-label="تسجيل الخروج"><LogOut size={18} /></button></div>
      </aside>
      <main className="main-area"><header className="topbar"><div className="page-identity"><span>{viewTitles[view][0]}</span><h1>{viewTitles[view][1]}</h1></div><div className="topbar-actions"><div className="live-pill"><span /> متصل</div><button className="icon-button" onClick={() => setView("notifications")} aria-label="الإشعارات"><Bell size={20} /></button></div></header><div className="content-wrap"><WorkspaceView view={view} role={role} session={session} notify={showNotice} navigate={setView} /></div></main>
      {notice && <div className="toast" role="status"><CheckCircle2 size={18} /><span>{notice}</span><button onClick={() => setNotice("")}><X size={15} /></button></div>}
    </div>
  );
}

function AccessPortal({ onAuthenticated, initialResetToken = "" }: { onAuthenticated: () => Promise<void>; initialResetToken?: string }) {
  const [mode, setMode] = useState<"file" | "register" | "login" | "forgot" | "recover-email" | "reset">(initialResetToken ? "reset" : "file");
  const resetToken = initialResetToken;
  const [fileNo, setFileNo] = useState(""); const [email, setEmail] = useState(""); const [message, setMessage] = useState(""); const [busy, setBusy] = useState(false);
  const [infoModal, setInfoModal] = useState<"support" | "about" | null>(null);
  const checkFile = async (event: FormEvent) => {
    event.preventDefault(); setBusy(true); setMessage("");
    try {
      const result = await api<Row>("/Registration/check-fileno", { method: "POST", body: JSON.stringify({ fileNo: fileNo.trim() }) });
      const eligible = Boolean(get(result, "eligible", "Eligible")); const registered = Boolean(get(result, "alreadyRegistered", "AlreadyRegistered"));
      if (registered) { setMessage("هذا الرقم مسجل مسبقًا. سجّل دخولك للمتابعة."); setMode("login"); }
      else if (eligible) { setMessage("تم التحقق من أهليتك بنجاح."); setMode("register"); }
      else setMessage(text(result, "message", "Message"));
    } catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const register = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setMessage(""); const form = new FormData(event.currentTarget);
    try {
      await api("/Registration/register", { method: "POST", body: JSON.stringify({ fileNo, fullName: form.get("fullName"), email: form.get("email"), phone: form.get("phone") || null, password: form.get("password") }) });
      setEmail(String(form.get("email") ?? "")); setMessage("تم إنشاء الحساب. يمكنك تسجيل الدخول الآن."); setMode("login");
    } catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const login = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setMessage(""); const form = new FormData(event.currentTarget);
    try { await api("/Auth/login", { method: "POST", body: JSON.stringify({ email: form.get("email"), password: form.get("password") }) }); await onAuthenticated(); }
    catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const forgotPassword = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setMessage(""); const form = new FormData(event.currentTarget);
    try {
      const result = await api<Row>("/Auth/forgot-password", { method: "POST", body: JSON.stringify({ email: form.get("email") }) });
      setMessage(text(result, "message", "Message"));
    } catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const recoverEmail = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setMessage(""); const form = new FormData(event.currentTarget);
    try {
      const result = await api<Row>("/Auth/recover-email", { method: "POST", body: JSON.stringify({ fileNo: form.get("fileNo"), phone: form.get("phone") }) });
      const maskedEmail = text(result, "maskedEmail", "MaskedEmail");
      setMessage(maskedEmail === "—" ? text(result, "message", "Message") : `البريد المرتبط بالحساب: ${maskedEmail}`);
    } catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const resetPassword = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); setBusy(true); setMessage(""); const form = new FormData(event.currentTarget);
    const newPassword = String(form.get("newPassword") ?? "");
    const confirmPassword = String(form.get("confirmPassword") ?? "");
    if (newPassword !== confirmPassword) { setMessage("كلمتا المرور غير متطابقتين."); setBusy(false); return; }
    try {
      const result = await api<Row>("/Auth/reset-password", { method: "POST", body: JSON.stringify({ token: resetToken, newPassword, confirmPassword }) });
      window.history.replaceState({}, "", window.location.pathname);
      setMessage(text(result, "message", "Message"));
      setMode("login");
    } catch (error) { setMessage((error as Error).message); } finally { setBusy(false); }
  };
  const modeHeading = mode === "file" ? ["الخطوة الأولى", "01"] : mode === "register" ? ["إنشاء الحساب", "02"] : mode === "forgot" ? ["استعادة الحساب", "✉"] : mode === "recover-email" ? ["العثور على البريد", "؟"] : mode === "reset" ? ["حماية الحساب", "🔒"] : ["مرحبًا بعودتك", "↗"];
  return <main className="access-page" dir="rtl">
    <section className="access-story"><div className="story-brand"><Logo /><div><strong>بوابة التدريب</strong><span>مدينة الملك فهد الطبية</span></div></div><div className="story-copy"><span>تجربة تدريب أكثر وضوحًا</span><h1>كل ما تحتاجه خلال رحلتك التدريبية، في مكان واحد.</h1><p>الحضور والمهام والمشاريع والتقييمات والدعم—مرتبطة مباشرة بنظام البرنامج.</p></div><div className="story-grid"><article><CalendarDays /><strong>حضور موحّد</strong><span>سجلك الفعلي من نظام الحضور</span></article><article><FolderKanban /><strong>تقدم واضح</strong><span>مشاريع ومهام وتقييمات مباشرة</span></article><article><ShieldCheck /><strong>وصول آمن</strong><span>صلاحيات حسب دورك</span></article></div><div className="story-orbit"><i /><i /><i /><div>KFMC</div></div></section>
    <section className="access-panel"><div className="access-card"><div className="access-kicker"><span>{modeHeading[0]}</span><small>{modeHeading[1]}</small></div>
      {mode === "file" && <form onSubmit={checkFile}><h2>ابدأ برقم الملف</h2><p>سنطابق رقمك مع سجل التدريب قبل المتابعة.</p><label><span>رقم الملف</span><div className="input-wrap"><UserRound size={19} /><input autoFocus required inputMode="numeric" pattern="[0-9]+" value={fileNo} onChange={e => setFileNo(e.target.value.replace(/\D/g, ""))} placeholder="مثال: 13466" dir="ltr" /></div></label><div className="form-hint"><RefreshCw size={15} /><span>تتم مزامنة أرقام الملفات وبيانات الحضور تلقائيًا كل 15 دقيقة من 8:00 صباحًا إلى 4:00 مساءً.</span></div><button className="submit-button" disabled={busy}>{busy ? <LoaderCircle className="spin" /> : <>تحقق من الرقم <ChevronLeft /></>}</button><button type="button" className="text-button" onClick={() => setMode("login")}>لديك حساب بالفعل؟ تسجيل الدخول</button></form>}
      {mode === "register" && <form onSubmit={register}><button type="button" className="back-link" onClick={() => setMode("file")}>→ تغيير رقم الملف</button><h2>أكمل بياناتك</h2><p>رقم الملف <bdi>{fileNo}</bdi> مؤهل للتسجيل.</p><label><span>الاسم الكامل</span><input required name="fullName" /></label><label><span>البريد الإلكتروني</span><input required name="email" type="email" dir="ltr" /></label><div className="form-row"><label><span>رقم الجوال</span><input name="phone" dir="ltr" /></label><label><span>كلمة المرور</span><input required minLength={8} name="password" type="password" dir="ltr" /></label></div><button className="submit-button" disabled={busy}>{busy ? <LoaderCircle className="spin" /> : <>إنشاء الحساب <ChevronLeft /></>}</button></form>}
      {mode === "login" && <form onSubmit={login}><button type="button" className="back-link" onClick={() => setMode("file")}>→ العودة للتحقق</button><h2>تسجيل الدخول</h2><p>سيتم فتح الواجهة المناسبة لصلاحيات حسابك.</p><label><span>البريد الإلكتروني</span><input required name="email" type="email" value={email} onChange={e => setEmail(e.target.value)} dir="ltr" /></label><label><span>كلمة المرور</span><input required name="password" type="password" dir="ltr" /></label><button className="submit-button" disabled={busy}>{busy ? <LoaderCircle className="spin" /> : <>دخول إلى البوابة <ChevronLeft /></>}</button><div className="form-row"><button type="button" className="text-button" onClick={() => { setMessage(""); setMode("forgot"); }}>نسيت كلمة المرور؟</button><button type="button" className="text-button" onClick={() => { setMessage(""); setMode("recover-email"); }}>نسيت البريد؟</button></div></form>}
      {mode === "forgot" && <form onSubmit={forgotPassword}><button type="button" className="back-link" onClick={() => setMode("login")}>→ العودة لتسجيل الدخول</button><h2>نسيت كلمة المرور؟</h2><p>أدخل بريد حسابك وسنرسل لك رابطًا آمنًا صالحًا لمدة محدودة.</p><label><span>البريد الإلكتروني</span><input required name="email" type="email" defaultValue={email} onChange={e => setEmail(e.target.value)} dir="ltr" /></label><button className="submit-button" disabled={busy}>{busy ? <LoaderCircle className="spin" /> : <>إرسال رابط الاستعادة <ChevronLeft /></>}</button></form>}
      {mode === "recover-email" && <form onSubmit={recoverEmail}><button type="button" className="back-link" onClick={() => setMode("login")}>→ العودة لتسجيل الدخول</button><h2>نسيت البريد الإلكتروني؟</h2><p>لأمان حسابك، أدخل رقم الملف ورقم الجوال المسجل. سنعرض بريدًا مخفيًا جزئيًا فقط.</p><label><span>رقم الملف</span><input required name="fileNo" inputMode="numeric" dir="ltr" /></label><label><span>رقم الجوال المسجل</span><input required name="phone" type="tel" dir="ltr" /></label><button className="submit-button" disabled={busy}>{busy ? <LoaderCircle className="spin" /> : <>العثور على البريد <ChevronLeft /></>}</button></form>}
      {mode === "reset" && <form onSubmit={resetPassword}><h2>عيّن كلمة مرور جديدة</h2><p>اختر كلمة مرور قوية ومختلفة عن كلمات المرور السابقة.</p><label><span>كلمة المرور الجديدة</span><input required minLength={10} autoComplete="new-password" name="newPassword" type="password" dir="ltr" /></label><label><span>تأكيد كلمة المرور</span><input required minLength={10} autoComplete="new-password" name="confirmPassword" type="password" dir="ltr" /></label><small>استخدم 10 أحرف على الأقل مع أحرف كبيرة وصغيرة ورقم ورمز.</small><button className="submit-button" disabled={busy || !resetToken}>{busy ? <LoaderCircle className="spin" /> : <>حفظ كلمة المرور <ChevronLeft /></>}</button>{!resetToken && <div className="form-message">رابط الاستعادة غير صالح أو لا يحتوي على رمز.</div>}</form>}
      {message && <div className="form-message">{message}</div>}<footer><span>نظام التدريب الداخلي</span><span className="access-footer-links"><button type="button" onClick={() => setInfoModal("support")}>دعم تقني</button><i>·</i><button type="button" onClick={() => setInfoModal("about")}>عن الموقع</button></span></footer>
    </div></section>
    {infoModal && <InfoModal kind={infoModal} close={() => setInfoModal(null)} />}
  </main>;
}

function InfoModal({ kind, close }: { kind: "support" | "about"; close: () => void }) {
  const support = kind === "support";
  return <div className="modal-backdrop info-backdrop" onMouseDown={event => event.currentTarget === event.target && close()}>
    <section className="modal info-modal" role="dialog" aria-modal="true" aria-labelledby="info-title">
      <header><div><span>بوابة التدريب</span><h2 id="info-title">{support ? "الدعم التقني" : "عن الموقع"}</h2></div><button type="button" onClick={close} aria-label="إغلاق"><X /></button></header>
      {support ? <div className="contact-stack"><div className="info-emblem"><CircleHelp size={30} /></div><h3>نحن هنا للمساعدة</h3><p>إذا واجهت مشكلة في الدخول أو الحضور أو المهام، تواصل مباشرة مع الدعم التقني.</p><a href="https://wa.me/966590851169" target="_blank" rel="noreferrer"><MessageCircle size={19} /><span><strong>واتساب</strong><bdi>0590851169</bdi></span><ExternalLink size={16} /></a><a href="tel:+966590851169"><Phone size={19} /><span><strong>اتصال</strong><bdi>0590851169</bdi></span><ExternalLink size={16} /></a><a href="mailto:malikalbishre@gmail.com"><Mail size={19} /><span><strong>البريد الإلكتروني</strong><bdi>malikalbishre@gmail.com</bdi></span><ExternalLink size={16} /></a></div> : <div className="about-content"><div className="info-emblem"><UserCog size={30} /></div><span>مشروع التدريب الداخلي</span><h3>بوابة تدريب موحّدة وآمنة</h3><p>تجمع البوابة الحضور والمهام والمشاريع والتقييمات والإعلانات في مساحة واحدة مرتبطة ببيانات النظام الفعلية.</p><dl><div><dt>صمّم وطوّر بواسطة</dt><dd>Malik Albishre</dd></div><div><dt>رقم الملف</dt><dd><bdi>13466</bdi></dd></div><div><dt>الجهة</dt><dd>مدينة الملك فهد الطبية</dd></div></dl></div>}
    </section>
  </div>;
}

function WorkspaceView({ view, role, session, notify, navigate }: { view: ViewKey; role: Role; session: Session; notify: (message: string) => void; navigate: (view: ViewKey) => void }) {
  if (view === "dashboard") return <Dashboard role={role} session={session} navigate={navigate} />;
  if (view === "interns") return <InternsView notify={notify} />;
  if (view === "attendance") return <AttendanceView role={role} session={session} notify={notify} />;
  if (view === "tasks") return <TasksView role={role} notify={notify} />;
  if (view === "projects") return <ProjectsView role={role} notify={notify} />;
  if (view === "reviews") return <ReviewsView role={role} notify={notify} />;
  if (view === "tickets") return <TicketsView role={role} notify={notify} />;
  if (view === "announcements") return <AnnouncementsView role={role} notify={notify} />;
  if (view === "notifications") return <NotificationsView notify={notify} />;
  return <DirectoryView notify={notify} />;
}

function Dashboard({ role, session, navigate }: { role: Role; session: Session; navigate: (view: ViewKey) => void }) {
  const [data, setData] = useState<Record<string, unknown>>({}); const [loading, setLoading] = useState(true);
  useEffect(() => { let live = true; (async () => {
    const endpoints = role === "Intern" ? { projects: "/Projects", tasks: "/Tasks/me", tickets: "/Tickets/me", reviews: "/Reviews/me", attendance: "/Attendance/me", notifications: "/Notifications/me", announcements: "/Announcements" } : { projects: "/Projects", tickets: "/Tickets", interns: "/Intern/list", summary: "/DashBoard/summery", notifications: "/Notifications/me", announcements: "/Announcements" };
    const result = await Promise.all(Object.entries(endpoints).map(async ([key, path]) => [key, await api(path).catch(() => key === "summary" ? {} : [])]));
    if (live) { setData(Object.fromEntries(result)); setLoading(false); }
  })(); return () => { live = false; }; }, [role]);
  if (loading) return <SectionLoader />;
  const projects = rows(data.projects), tickets = rows(data.tickets), notifications = rows(data.notifications), announcements = rows(data.announcements);
  const metrics = role === "Intern" ? [
    ["المهام", rows(data.tasks).length, ClipboardCheck, "مهام مسندة إليك"], ["المشاريع", projects.length, FolderKanban, "مشاريع مرتبطة بحسابك"],
    ["الحضور", rows(data.attendance).length, CalendarDays, "سجلات حضور متاحة"], ["التقييمات", rows(data.reviews).length, Star, "مراجعات وتقييمات"],
  ] : [
    ["المتدربون", number(data.summary as Row, "totalInterns", "TotalInterns") || rows(data.interns).length, UsersRound, "إجمالي المسجلين"],
    ["المتدربون النشطون", number(data.summary as Row, "activeIntern", "ActiveIntern"), Activity, "قيد التدريب حاليًا"],
    ["المشاريع", projects.length, FolderKanban, "مشاريع في النظام"], ["التذاكر", tickets.length, TicketCheck, "طلبات الدعم"],
  ];
  return <div className="view-stack"><section className="welcome-panel"><div><span>{new Intl.DateTimeFormat("ar-SA", { weekday: "long", day: "numeric", month: "long" }).format(new Date())}</span><h2>مرحبًا، {session.fullName.split(" ")[0]}</h2><p>{role === "Intern" ? "تابع تقدمك اليوم من بيانات البرنامج الفعلية." : "هذه نظرة مباشرة على حالة برنامج التدريب."}</p><div className="welcome-actions"><button onClick={() => navigate(role === "Intern" ? "tasks" : "interns")}>{role === "Intern" ? "مهامي الحالية" : "عرض المتدربين"}<ChevronLeft size={17} /></button><button className="ghost" onClick={() => navigate("announcements")}>آخر الإعلانات</button></div></div><div className="welcome-badge"><strong>{role === "Intern" ? session.fileNo ?? "—" : role}</strong><span>{role === "Intern" ? "رقم الملف" : "صلاحية الحساب"}</span></div></section>
    <section className="metrics-grid">{metrics.map(([label, value, Icon, helper]) => { const MetricIcon = Icon as typeof Activity; return <article className="metric-card" key={String(label)}><div className="metric-icon"><MetricIcon size={21} /></div><div><span>{String(label)}</span><strong>{String(value)}</strong><small>{String(helper)}</small></div></article>; })}</section>
    <div className="dashboard-grid"><Panel title="آخر الإعلانات" subtitle="من إدارة برنامج التدريب">{announcements.length ? announcements.slice(0, 4).map(item => <article className="feed-item" key={text(item, "announcementId", "AnnouncementId", "title", "Title")}><div className="feed-icon"><Megaphone size={18} /></div><div><strong>{text(item, "title", "Title")}</strong><p>{text(item, "body", "Body")}</p></div><time>{formatDate(get(item, "publishedAt", "PublishedAt", "createdAt", "CreatedAt"))}</time></article>) : <EmptyState message="لا توجد إعلانات منشورة حاليًا." />}</Panel>
      <Panel title="الإشعارات" subtitle="آخر تحديثات حسابك">{notifications.length ? notifications.slice(0, 5).map(item => <article className="compact-item" key={text(item, "notificationId", "NotificationId", "title", "Title")}><span className={!get(item, "readAt", "ReadAt") ? "unread-dot" : "read-dot"} /><div><strong>{text(item, "title", "Title")}</strong><p>{text(item, "body", "Body")}</p></div></article>) : <EmptyState message="لا توجد إشعارات جديدة." />}</Panel></div>
  </div>;
}

function useResource(path: string) {
  const [items, setItems] = useState<Row[]>([]); const [loading, setLoading] = useState(true); const [error, setError] = useState("");
  const reload = useCallback(async () => { setLoading(true); setError(""); try { setItems(rows(await api(path))); } catch (e) { setError((e as Error).message); } finally { setLoading(false); } }, [path]);
  useEffect(() => {
    const timer = window.setTimeout(() => void reload(), 0);
    return () => window.clearTimeout(timer);
  }, [reload]); return { items, loading, error, reload };
}

function InternPicker({ value, onChange }: { value: string; onChange: (id: string) => void }) {
  const { items } = useResource("/Intern/list");
  useEffect(() => { if (!value && items[0]) onChange(text(items[0], "userId", "UserId")); }, [items, onChange, value]);
  return <label className="select-control"><span>المتدرب</span><select value={value} onChange={e => onChange(e.target.value)}><option value="">اختر متدربًا</option>{items.map(item => <option key={text(item, "userId", "UserId")} value={text(item, "userId", "UserId")}>{text(item, "fullName", "FullName")} · {text(item, "fileNo", "FileNo")}</option>)}</select></label>;
}

function InternsView({ notify }: { notify: (message: string) => void }) {
  const { items, loading, error } = useResource("/Intern/list"); const [performance, setPerformance] = useState<Row | null>(null); const [query, setQuery] = useState("");
  const filtered = items.filter(item => [text(item, "fullName", "FullName"), text(item, "fileNo", "FileNo"), text(item, "email", "Email")].join(" ").toLowerCase().includes(query.toLowerCase()));
  const open = async (id: string) => { try { setPerformance(await api<Row>(`/Intern/${id}/performance`)); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="المتدربون" description="ابحث عن أي متدرب وافتح ملف الأداء المباشر." /><div className="toolbar"><label className="search-box"><Search size={18} /><input value={query} onChange={e => setQuery(e.target.value)} placeholder="الاسم، البريد أو رقم الملف" /></label><span>{filtered.length} متدرب</span></div><Panel title="دليل المتدربين" subtitle="الحسابات المرتبطة بدور Intern"><LoadState loading={loading} error={error}>{filtered.length ? <div className="card-list">{filtered.map(item => <button className="person-card" key={text(item, "userId", "UserId")} onClick={() => open(text(item, "userId", "UserId"))}><div className="mini-avatar">{initials(text(item, "fullName", "FullName"))}</div><div><strong>{text(item, "fullName", "FullName")}</strong><span>{text(item, "email", "Email")}</span></div><bdi>{text(item, "fileNo", "FileNo")}</bdi><Status value={Boolean(get(item, "isActive", "IsActive")) ? "Active" : "Inactive"} /></button>)}</div> : <EmptyState message="لا توجد حسابات متدربين." />}</LoadState></Panel>{performance && <PerformanceModal data={performance} close={() => setPerformance(null)} />}</div>;
}

function AttendanceView({ role, session, notify }: { role: Role; session: Session; notify: (message: string) => void }) {
  return role === "Intern"
    ? <InternAttendance session={session} />
    : <ManagerAttendance role={role} notify={notify} />;
}

function InternAttendance({ session }: { session: Session }) {
  const [summary, setSummary] = useState<AttendanceProgress | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    setLoading(true); setError("");
    try {
      const [attendance, report] = await Promise.all([
        api<AttendanceRecord[]>("/Attendance/me"),
        api<Row>("/Attendance/summary/me"),
      ]);
      setSummary(normalizeProgress(report, attendance, session.fileNo, session.fullName));
    } catch (e) { setError((e as Error).message); }
    finally { setLoading(false); }
  }, [session.fileNo, session.fullName]);

  useEffect(() => {
    const initialLoad = window.setTimeout(() => void load(), 0);
    const refreshTimer = window.setInterval(() => void load(), 60_000);
    return () => {
      window.clearTimeout(initialLoad);
      window.clearInterval(refreshTimer);
    };
  }, [load]);

  return <div className="view-stack">
    <PageLead title="حضوري وتقدمي" description="سجل حضورك محفوظ في النظام ويُحدّث تلقائيًا. الجمعة والسبت لا يُحسبان غيابًا." action={<button className="secondary-button" onClick={() => void load()}><RefreshCw size={17} /> تحديث</button>} />
    <LoadState loading={loading} error={error}>{summary ? <AttendanceReport report={summary} records={summary.days} canExport={false} /> : <EmptyState message="لا توجد بيانات حضور بعد." />}</LoadState>
  </div>;
}

function ManagerAttendance({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const [fileNo, setFileNo] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [report, setReport] = useState<AttendanceProgress | null>(null);
  const [loading, setLoading] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [syncing, setSyncing] = useState(false);
  const [error, setError] = useState("");
  const [weeklyFallback, setWeeklyFallback] = useState(false);

  const requestBody = useMemo(() => ({
    fileNo: fileNo.trim(),
    fromDate: fromDate || null,
    toDate: toDate || null,
  }), [fileNo, fromDate, toDate]);

  const search = async (event?: FormEvent) => {
    event?.preventDefault();
    if (!/^\d+$/.test(fileNo.trim())) { setError("أدخل رقم ملف صحيحًا مكوّنًا من أرقام فقط."); return; }
    setLoading(true); setError(""); setReport(null); setWeeklyFallback(false);
    try {
      let data: Row;
      try {
        data = await api<Row>("/Attendance/manager/intern-progress", { method: "POST", body: JSON.stringify(requestBody) });
      } catch (e) {
        if ((e as ApiError).status !== 404) throw e;
        data = await api<Row>("/Attendance/manager/intern-report", { method: "POST", body: JSON.stringify({ fileNo: fileNo.trim(), weekStart: fromDate || null }) });
        setWeeklyFallback(true);
      }
      setReport(normalizeProgress(data));
    } catch (e) { setError((e as Error).message); }
    finally { setLoading(false); }
  };

  const exportExcel = async () => {
    if (!report) return;
    setExporting(true);
    try {
      await downloadApiFile(
        "/Attendance/manager/export-excel",
        requestBody,
        `attendance-${fileNo.trim()}.xlsx`,
      );
      notify("تم تنزيل تقرير Excel.");
    } catch (e) { notify((e as Error).message); }
    finally { setExporting(false); }
  };

  const sync = async () => {
    setSyncing(true);
    try {
      const result = await api<Row>("/Attendance/sync-attendance", { method: "POST" });
      notify(`اكتملت المزامنة: ${number(result, "dailyRecords", "DailyRecords")} سجل يومي`);
      if (report) await search();
    } catch (e) { notify((e as Error).message); }
    finally { setSyncing(false); }
  };

  return <div className="view-stack">
    <PageLead
      title="تقدم حضور المتدربين"
      description="ابحث برقم الملف فقط. لا يتم إرسال أو عرض رقم المستخدم الداخلي."
      action={role === "Admin" ? <button className="secondary-button" disabled={syncing} onClick={sync}>{syncing ? <LoaderCircle className="spin" size={17} /> : <RefreshCw size={17} />} مزامنة الحضور</button> : undefined}
    />
    <form className="attendance-search" onSubmit={search}>
      <label className="attendance-main-field"><span>رقم ملف المتدرب</span><div><Search size={19} /><input required inputMode="numeric" pattern="[0-9]+" value={fileNo} onChange={e => setFileNo(e.target.value.replace(/\D/g, ""))} placeholder="مثال: 13466" dir="ltr" /></div></label>
      <label><span>من تاريخ <small>اختياري</small></span><input type="date" value={fromDate} onChange={e => setFromDate(e.target.value)} /></label>
      <label><span>إلى تاريخ <small>اختياري</small></span><input type="date" value={toDate} onChange={e => setToDate(e.target.value)} /></label>
      <button className="primary-button" disabled={loading}>{loading ? <LoaderCircle className="spin" size={18} /> : <Search size={18} />} عرض التقدم</button>
    </form>
    {weeklyFallback && <div className="attendance-notice"><AlertTriangle size={18} /><span>الخادم الحالي يعيد التقرير الأسبوعي. عند إضافة مسار التقدم الكامل ستتحول الصفحة تلقائيًا إلى كل السجل.</span></div>}
    {error && <div className="error-state attendance-error"><ShieldCheck /><strong>تعذّر عرض المتدرب</strong><p>{error}</p></div>}
    {loading && <SectionLoader />}
    {!loading && report && <AttendanceReport report={report} records={report.days} canExport exportExcel={exportExcel} exporting={exporting} />}
    {!loading && !report && !error && <div className="attendance-placeholder"><div><UserRound size={27} /></div><h3>ابدأ برقم الملف</h3><p>سيظهر ملخص الحضور والساعات والاتجاه الأسبوعي بعد التحقق من المتدرب.</p></div>}
  </div>;
}

function AttendanceReport({ report, records, canExport, exportExcel, exporting }: { report: AttendanceProgress; records: AttendanceDay[]; canExport: boolean; exportExcel?: () => void; exporting?: boolean }) {
  const chartData = report.weeklyProgress.length
    ? report.weeklyProgress.map(item => ({ label: shortDate(item.weekStart), hours: item.totalHours, present: item.present, late: item.late, absent: item.absent }))
    : report.dailyHours.map(item => ({ label: shortDate(item.date), hours: item.hours }));
  const statusData = [
    { label: "حاضر", value: report.present, color: "#2b6352" },
    { label: "متأخر", value: report.late, color: "#cf963b" },
    { label: "غائب", value: report.absent, color: "#b95e55" },
    { label: "بعذر", value: report.excused, color: "#6b8fa1" },
  ];
  const periodStart = report.periodStart ?? report.weekStart;
  const periodEnd = report.periodEnd ?? report.weekEnd;

  return <>
    <section className="attendance-identity">
      <div className="mini-avatar">{initials(report.fullName ?? "متدرب")}</div>
      <div><span>تقرير الحضور</span><h3>{report.fullName ?? "سجلي الشخصي"}</h3><p>رقم الملف <bdi>{report.fileNo ?? "—"}</bdi>{periodStart && periodEnd ? ` · ${formatDate(periodStart)} — ${formatDate(periodEnd)}` : ""}</p></div>
      <div className="attendance-rate"><strong>{formatNumber(report.attendancePercentage)}%</strong><span>نسبة الحضور</span></div>
    </section>
    <section className="attendance-metrics">
      <AttendanceMetric label="حاضر" value={report.present} helper="أيام مكتملة" tone="green" icon={<CheckCircle2 />} />
      <AttendanceMetric label="متأخر" value={report.late} helper="مرات التأخر" tone="gold" icon={<Clock3 />} />
      <AttendanceMetric label="غائب" value={report.absent} helper="أيام العمل فقط" tone="red" icon={<AlertTriangle />} />
      <AttendanceMetric label="إجمالي الساعات" value={formatNumber(report.totalHours)} helper="ساعة مسجلة" tone="blue" icon={<Activity />} />
      <AttendanceMetric label="متوسط اليوم" value={formatNumber(report.averageHoursPerWorkedDay)} helper="ساعة لكل يوم عمل" tone="green" icon={<TrendingUp />} />
      <AttendanceMetric label="متوسط الأسبوع" value={report.averageHoursPerWeek === undefined ? "—" : formatNumber(report.averageHoursPerWeek)} helper="ساعة أسبوعيًا" tone="gold" icon={<CalendarDays />} />
    </section>
    <section className="attendance-charts">
      <Panel title="تطور ساعات الحضور" subtitle={report.weeklyProgress.length ? "إجمالي الساعات حسب الأسبوع" : "الساعات حسب يوم العمل"}>
        {chartData.length ? <div className="chart-wrap" dir="ltr"><ResponsiveContainer width="100%" height="100%"><LineChart data={chartData} margin={{ top: 16, right: 12, left: -14, bottom: 4 }}><CartesianGrid stroke="#e7dece" strokeDasharray="4 4" vertical={false} /><XAxis dataKey="label" tick={{ fontSize: 10, fill: "#756d61" }} axisLine={false} tickLine={false} /><YAxis tick={{ fontSize: 10, fill: "#756d61" }} axisLine={false} tickLine={false} /><Tooltip contentStyle={{ borderRadius: 12, borderColor: "#dfd3be", fontFamily: "inherit" }} /><Line type="monotone" dataKey="hours" name="الساعات" stroke="#2b6352" strokeWidth={3} dot={{ r: 4, fill: "#cf963b", strokeWidth: 0 }} /></LineChart></ResponsiveContainer></div> : <EmptyState message="لا توجد ساعات للرسم." />}
      </Panel>
      <Panel title="حالة أيام العمل" subtitle="الجمعة والسبت مستبعدان من الغياب">
        <div className="chart-wrap" dir="ltr"><ResponsiveContainer width="100%" height="100%"><BarChart data={statusData} margin={{ top: 16, right: 8, left: -18, bottom: 4 }}><CartesianGrid stroke="#e7dece" strokeDasharray="4 4" vertical={false} /><XAxis dataKey="label" tick={{ fontSize: 10, fill: "#756d61" }} axisLine={false} tickLine={false} /><YAxis allowDecimals={false} tick={{ fontSize: 10, fill: "#756d61" }} axisLine={false} tickLine={false} /><Tooltip contentStyle={{ borderRadius: 12, borderColor: "#dfd3be", fontFamily: "inherit" }} /><Legend /><Bar dataKey="value" name="الأيام" radius={[8, 8, 0, 0]}>{statusData.map(item => <Cell key={item.label} fill={item.color} />)}</Bar></BarChart></ResponsiveContainer></div>
      </Panel>
    </section>
    <Panel title="تفاصيل الحضور" subtitle={`${records.length} سجل · الحضور الحضوري وعن بُعد`}>
      {records.length ? <DataTable headers={["التاريخ", "اليوم", "النوع", "الدخول", "الخروج", "الساعات", "الحالة"]} rows={records.map((item, index) => [formatDate(item.date), item.dayName ?? dayName(item.date), item.attendanceType || "—", formatTime(item.checkInTime), formatTime(item.checkOutTime), item.hours === undefined ? calculateHours(item.checkInTime, item.checkOutTime) : formatNumber(item.hours), <Status key={`status-${index}`} value={translateStatus(item.status)} />])} /> : <EmptyState message="لا توجد سجلات حضور في هذه الفترة." />}
    </Panel>
    {canExport && <section className="attendance-export"><div><Download size={22} /><div><strong>تصدير التقرير</strong><span>ملف Excel من بيانات الخادم المصرّح بها، ويشمل الملخص والتفاصيل.</span></div></div><button className="primary-button" disabled={exporting} onClick={exportExcel}>{exporting ? <LoaderCircle className="spin" size={18} /> : <Download size={18} />} تصدير إلى Excel</button></section>}
  </>;
}

function AttendanceMetric({ label, value, helper, tone, icon }: { label: string; value: string | number; helper: string; tone: string; icon: ReactNode }) {
  return <article className={`attendance-metric ${tone}`}><div>{icon}</div><span>{label}</span><strong>{value}</strong><small>{helper}</small></article>;
}

function normalizeProgress(data: Row, records: AttendanceRecord[] = [], fallbackFileNo?: string, fallbackName?: string): AttendanceProgress {
  const dayRows = rows(get(data, "days", "Days"));
  const dailyRows = rows(get(data, "dailyHours", "DailyHours"));
  const weeklyRows = rows(get(data, "weeklyProgress", "WeeklyProgress"));
  const normalizedDays: AttendanceDay[] = dayRows.length
    ? dayRows.map(item => ({
      fileNo: textOrUndefined(item, "fileNo", "FileNo"), date: String(get(item, "date", "Date") ?? ""), dayName: textOrUndefined(item, "dayName", "DayName"), attendanceType: String(get(item, "attendanceType", "AttendanceType") ?? ""), checkInTime: get(item, "checkInTime", "CheckInTime") as string | null | undefined, checkOutTime: get(item, "checkOutTime", "CheckOutTime") as string | null | undefined, status: String(get(item, "status", "Status") ?? "Unknown"), hours: number(item, "hours", "Hours"),
    }))
    : records.map(item => ({ ...item, hours: calculateHoursNumber(item.checkInTime, item.checkOutTime) }));
  return {
    fileNo: textOrUndefined(data, "fileNo", "FileNo") ?? fallbackFileNo,
    fullName: textOrUndefined(data, "fullName", "FullName") ?? fallbackName,
    periodStart: textOrUndefined(data, "periodStart", "PeriodStart"), periodEnd: textOrUndefined(data, "periodEnd", "PeriodEnd"),
    weekStart: textOrUndefined(data, "weekStart", "WeekStart"), weekEnd: textOrUndefined(data, "weekEnd", "WeekEnd"),
    present: number(data, "present", "Present"), late: number(data, "late", "Late"), absent: number(data, "absent", "Absent"), excused: number(data, "excused", "Excused"),
    totalHours: number(data, "totalHours", "TotalHours"),
    averageHoursPerWorkedDay: number(data, "averageHoursPerWorkedDay", "AverageHoursPerWorkedDay", "averageHours", "AverageHours"),
    averageHoursPerWeek: get(data, "averageHoursPerWeek", "AverageHoursPerWeek") === undefined ? undefined : number(data, "averageHoursPerWeek", "AverageHoursPerWeek"),
    attendancePercentage: number(data, "attendancePercentage", "AttendancePercentage"),
    days: normalizedDays,
    dailyHours: dailyRows.map(item => ({ date: String(get(item, "date", "Date") ?? ""), hours: number(item, "hours", "Hours") })),
    weeklyProgress: weeklyRows.map(item => ({ weekStart: String(get(item, "weekStart", "WeekStart") ?? ""), totalHours: number(item, "totalHours", "TotalHours"), present: number(item, "present", "Present"), late: number(item, "late", "Late"), absent: number(item, "absent", "Absent") })),
  };
}

function textOrUndefined(row: Row, ...keys: string[]): string | undefined { const value = get(row, ...keys); return value === undefined || value === null || value === "" ? undefined : String(value); }
function shortDate(value: string): string { if (!value) return "—"; const date = new Date(`${value.slice(0, 10)}T12:00:00`); return Number.isNaN(date.getTime()) ? value : new Intl.DateTimeFormat("ar-SA", { day: "numeric", month: "short" }).format(date); }
function dayName(value: string): string { const date = new Date(value); return Number.isNaN(date.getTime()) ? "—" : new Intl.DateTimeFormat("ar-SA", { weekday: "long" }).format(date); }
function formatNumber(value: number): string { return new Intl.NumberFormat("ar-SA", { maximumFractionDigits: 2 }).format(value || 0); }
function formatTime(value?: string | null): string { if (!value) return "—"; const match = value.match(/(?:T|^)(\d{1,2}):(\d{2})/); return match ? `${match[1].padStart(2, "0")}:${match[2]}` : value; }
function parseTime(value?: string | null): number | null { if (!value) return null; const match = value.match(/(?:T|^)(\d{1,2}):(\d{2})(?::(\d{2}))?/); if (!match) return null; return Number(match[1]) + Number(match[2]) / 60 + Number(match[3] ?? 0) / 3600; }
function calculateHoursNumber(checkIn?: string | null, checkOut?: string | null): number { const start = parseTime(checkIn); const end = parseTime(checkOut); return start === null || end === null || end <= start ? 0 : Math.round((end - start) * 100) / 100; }
function calculateHours(checkIn?: string | null, checkOut?: string | null): string { const hours = calculateHoursNumber(checkIn, checkOut); return hours ? formatNumber(hours) : "—"; }
function translateStatus(value: string): string { const normalized = value.trim().toLowerCase(); if (normalized === "present") return "حاضر"; if (normalized === "late") return "متأخر"; if (normalized === "absent") return "غائب"; if (normalized === "excused") return "بعذر"; return value || "غير معروف"; }

function TasksView({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const [internId, setInternId] = useState("");
  const [createOpen, setCreateOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");
  const path = role === "Intern" ? "/Tasks/me" : internId ? `/Tasks/intern/${internId}` : "/Tasks/intern/0";
  const resource = useResource(path);
  const create = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!internId) { setFormError("اختر متدربًا قبل إنشاء المهمة."); return; }
    const f = new FormData(event.currentTarget);
    setSaving(true); setFormError("");
    try {
      await api("/Tasks", { method: "POST", body: JSON.stringify({
        assignedToUserId: Number(internId),
        projectId: f.get("projectId") ? Number(f.get("projectId")) : null,
        title: String(f.get("title") ?? "").trim(),
        description: String(f.get("description") ?? "").trim() || null,
        techStack: String(f.get("techStack") ?? "").trim() || null,
        priority: f.get("priority"),
        startDate: f.get("startDate") || null,
        dueDate: f.get("dueDate") || null,
      }) });
      setCreateOpen(false);
      notify("تم إنشاء المهمة وربطها بالمتدرب.");
      await resource.reload();
    } catch (e) { setFormError((e as Error).message); }
    finally { setSaving(false); }
  };
  const updateStatus = async (id: string, status: string) => { try { await api(`/Tasks/${id}/status`, { method: "PUT", body: JSON.stringify({ status }) }); notify("تم تحديث حالة المهمة."); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="المهام" description={role === "Intern" ? "المهام المسندة إليك وحالتها الحالية." : "اختر المتدرب أولًا، ثم أنشئ المهمة وتابع حالتها."} action={role !== "Intern" ? <button className="primary-button" disabled={!internId} title={!internId ? "اختر متدربًا أولًا" : undefined} onClick={() => { setFormError(""); setCreateOpen(true); }}><Plus size={17} /> مهمة جديدة</button> : undefined} />{role !== "Intern" && <InternPicker value={internId} onChange={setInternId} />}<div className="task-grid"><LoadState loading={resource.loading} error={resource.error}>{resource.items.length ? resource.items.map(item => <article className="task-card" key={text(item, "taskId", "TaskId")}><div><Status value={text(item, "priority", "Priority")} /><time>{formatDate(get(item, "dueDate", "DueDate"))}</time></div><h3>{text(item, "title", "Title")}</h3><p>{text(item, "description", "Description")}</p><footer><span>{text(item, "projectName", "ProjectName", "techStack", "TechStack")}</span><select value={text(item, "status", "Status")} onChange={e => updateStatus(text(item, "taskId", "TaskId"), e.target.value)}><option>Not Started</option><option>In Progress</option><option>Completed</option></select></footer></article>) : <EmptyState message="لا توجد مهام لعرضها." />}</LoadState></div>{createOpen && <Modal title="إنشاء مهمة" close={() => !saving && setCreateOpen(false)}><form className="modal-form" onSubmit={create}><div className="selection-summary"><UserRound size={17} /><span>سيتم إسناد المهمة إلى المتدرب المحدد في الصفحة.</span></div><Field name="title" label="عنوان المهمة" required /><ProjectSelect /><Field name="description" label="الوصف" area /><Field name="techStack" label="التقنيات" /><div className="form-row"><Select name="priority" label="الأولوية" options={["Low", "Medium", "High"]} /><Field name="startDate" label="تاريخ البداية" type="date" /></div><Field name="dueDate" label="تاريخ الاستحقاق" type="date" />{formError && <div className="inline-form-error" role="alert"><AlertTriangle size={16} /><span>{formError}</span></div>}<Submit label="إنشاء المهمة" disabled={saving} busy={saving} /></form></Modal>}</div>;
}

function ProjectSelect() {
  const projects = useResource("/Projects");
  return <label className="field"><span>المشروع (اختياري)</span><select name="projectId" defaultValue=""><option value="">بدون مشروع</option>{projects.items.map(project => <option key={text(project, "projectId", "ProjectId")} value={text(project, "projectId", "ProjectId")}>{text(project, "projectName", "ProjectName")}</option>)}</select><small>إذا اخترت مشروعًا، يجب أن يكون المتدرب عضوًا نشطًا فيه.</small></label>;
}

function ProjectsView({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const resource = useResource("/Projects"); const [createOpen, setCreateOpen] = useState(false);
  const create = async (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); const f = new FormData(event.currentTarget); try { await api("/Projects", { method: "POST", body: JSON.stringify({ projectName: f.get("projectName"), managerUserId: Number(f.get("managerUserId")), departmentId: f.get("departmentId") ? Number(f.get("departmentId")) : null, startDate: f.get("startDate") || null, endDate: f.get("endDate") || null, description: f.get("description"), status: "Active" }) }); notify("تم إنشاء المشروع."); setCreateOpen(false); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  const updateStatus = async (id: string, status: string) => { try { await api(`/Projects/${id}/status`, { method: "PUT", body: JSON.stringify({ status }) }); notify("تم تحديث المشروع."); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="المشاريع" description="فرق العمل، المدد، والحالة الحالية لكل مشروع." action={role !== "Intern" ? <button className="primary-button" onClick={() => setCreateOpen(true)}><Plus size={17} /> مشروع جديد</button> : undefined} /><LoadState loading={resource.loading} error={resource.error}><div className="project-grid">{resource.items.length ? resource.items.map(item => <article className="project-card" key={text(item, "projectId", "ProjectId")}><header><div className="project-symbol"><FolderKanban /></div><Status value={text(item, "status", "Status")} /></header><h3>{text(item, "projectName", "ProjectName")}</h3><p>{text(item, "description", "Description")}</p><div className="project-dates"><span>البداية <b>{formatDate(get(item, "startDate", "StartDate"))}</b></span><span>النهاية <b>{formatDate(get(item, "endDate", "EndDate"))}</b></span></div>{role !== "Intern" && <select value={text(item, "status", "Status")} onChange={e => updateStatus(text(item, "projectId", "ProjectId"), e.target.value)}><option>Planned</option><option>Active</option><option>On Hold</option><option>Completed</option><option>Cancelled</option></select>}</article>) : <EmptyState message="لا توجد مشاريع حاليًا." />}</div></LoadState>{createOpen && <Modal title="مشروع جديد" close={() => setCreateOpen(false)}><form className="modal-form" onSubmit={create}><Field name="projectName" label="اسم المشروع" required /><div className="form-row"><Field name="managerUserId" label="رقم المدير" type="number" required /><Field name="departmentId" label="رقم الإدارة" type="number" /></div><Field name="description" label="الوصف" area /><div className="form-row"><Field name="startDate" label="تاريخ البداية" type="date" /><Field name="endDate" label="تاريخ النهاية" type="date" /></div><Submit label="إنشاء المشروع" /></form></Modal>}</div>;
}

function ReviewsView({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const [internId, setInternId] = useState(""); const [open, setOpen] = useState(false); const path = role === "Intern" ? "/Reviews/me" : internId ? `/Reviews/intern/${internId}` : "/Reviews/intern/0"; const resource = useResource(path);
  const create = async (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); const f = new FormData(event.currentTarget); try { await api("/Reviews", { method: "POST", body: JSON.stringify({ internUserId: Number(internId), featureName: f.get("featureName"), reviewUrl: f.get("reviewUrl") || null, status: f.get("status"), feedback: f.get("feedback"), rating: f.get("rating") ? Number(f.get("rating")) : null, artifactId: null }) }); notify("تم حفظ التقييم."); setOpen(false); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="التقييمات" description={role === "Intern" ? "ملاحظات المشرفين وتقييمات عملك." : "تقييم أداء المتدربين وتوثيق الملاحظات."} action={role !== "Intern" ? <button className="primary-button" onClick={() => setOpen(true)}><Plus size={17} /> تقييم جديد</button> : undefined} />{role !== "Intern" && <InternPicker value={internId} onChange={setInternId} />}<Panel title="سجل التقييمات" subtitle="مراجعات الأداء والكود"><LoadState loading={resource.loading} error={resource.error}>{resource.items.length ? <div className="review-list">{resource.items.map(item => <article key={text(item, "codeReviewId", "CodeReviewId", "reviewId", "ReviewId")}><div className="rating">{[1,2,3,4,5].map(n => <Star key={n} size={16} fill={n <= number(item, "rating", "Rating") ? "currentColor" : "none"} />)}</div><div><strong>{text(item, "featureName", "FeatureName")}</strong><p>{text(item, "feedback", "Feedback")}</p></div><Status value={text(item, "status", "Status")} /></article>)}</div> : <EmptyState message="لا توجد تقييمات حتى الآن." />}</LoadState></Panel>{open && <Modal title="تقييم جديد" close={() => setOpen(false)}><form className="modal-form" onSubmit={create}><Field name="featureName" label="المهمة أو الميزة" required /><Field name="reviewUrl" label="رابط المراجعة" dir="ltr" /><Field name="feedback" label="الملاحظات" area required /><div className="form-row"><Select name="status" label="الحالة" options={["Reviewed", "Needs Changes", "Approved"]} /><Select name="rating" label="التقييم" options={["1","2","3","4","5"]} /></div><Submit label="حفظ التقييم" /></form></Modal>}</div>;
}

function TicketsView({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const resource = useResource(role === "Intern" ? "/Tickets/me" : "/Tickets"); const [open, setOpen] = useState(false); const [detail, setDetail] = useState<Row | null>(null);
  const create = async (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); const f = new FormData(event.currentTarget); try { await api("/Tickets", { method: "POST", body: JSON.stringify({ title: f.get("title"), description: f.get("description"), priority: f.get("priority"), categoryId: f.get("categoryId") ? Number(f.get("categoryId")) : null }) }); notify("تم إنشاء التذكرة."); setOpen(false); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  const show = async (id: string) => { try { setDetail(await api<Row>(`/Tickets/${id}`)); } catch (e) { notify((e as Error).message); } };
  const addComment = async (event: FormEvent<HTMLFormElement>) => { event.preventDefault(); if (!detail) return; const f = new FormData(event.currentTarget); const id = text(detail, "ticketId", "TicketId"); try { await api(`/Tickets/${id}/comments`, { method: "POST", body: JSON.stringify({ body: f.get("body") }) }); setDetail(await api<Row>(`/Tickets/${id}`)); event.currentTarget.reset(); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="التذاكر" description="طلبات الدعم، التعليقات، وسجل الحالة." action={<button className="primary-button" onClick={() => setOpen(true)}><Plus size={17} /> تذكرة جديدة</button>} /><Panel title="طلبات الدعم" subtitle={role === "Intern" ? "التذاكر التي أنشأتها" : "جميع تذاكر البرنامج"}><LoadState loading={resource.loading} error={resource.error}>{resource.items.length ? <div className="ticket-list">{resource.items.map(item => <button key={text(item, "ticketId", "TicketId")} onClick={() => show(text(item, "ticketId", "TicketId"))}><div><strong>{text(item, "title", "Title")}</strong><span>#{text(item, "ticketNumber", "TicketNumber", "ticketId", "TicketId")} · {formatDate(get(item, "createdAt", "CreatedAt"))}</span></div><Status value={text(item, "priority", "Priority")} /><Status value={text(item, "status", "Status")} /><ChevronLeft size={17} /></button>)}</div> : <EmptyState message="لا توجد تذاكر حاليًا." />}</LoadState></Panel>{open && <Modal title="تذكرة جديدة" close={() => setOpen(false)}><form className="modal-form" onSubmit={create}><Field name="title" label="عنوان الطلب" required /><Field name="description" label="التفاصيل" area required /><div className="form-row"><Select name="priority" label="الأولوية" options={["Low", "Medium", "High"]} /><Field name="categoryId" label="رقم التصنيف" type="number" /></div><Submit label="إرسال التذكرة" /></form></Modal>}{detail && <Modal title={text(detail, "title", "Title")} close={() => setDetail(null)}><p className="detail-copy">{text(detail, "description", "Description")}</p><div className="detail-meta"><Status value={text(detail, "status", "Status")} /><Status value={text(detail, "priority", "Priority")} /></div><div className="comments">{rows(get(detail, "comments", "Comments")).map(comment => <article key={text(comment, "ticketCommentId", "TicketCommentId", "createdAt", "CreatedAt")}><MessageCircle size={16} /><div><strong>{text(comment, "createdByName", "CreatedByName", "userName", "UserName")}</strong><p>{text(comment, "body", "Body")}</p></div></article>)}</div><form className="comment-form" onSubmit={addComment}><input name="body" required placeholder="أضف تعليقًا..." /><button>إرسال</button></form></Modal>}</div>;
}

function AnnouncementsView({ role, notify }: { role: Role; notify: (message: string) => void }) {
  const resource = useResource(role === "Intern" ? "/Announcements" : "/Announcements/manage");
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<Row | null>(null);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");
  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const f = new FormData(event.currentTarget);
    const expirationDate = String(f.get("expiresAt") ?? "");
    const payload = {
      title: String(f.get("title") ?? "").trim(),
      body: String(f.get("body") ?? "").trim(),
      departmentId: f.get("departmentId") ? Number(f.get("departmentId")) : null,
      expiresAt: expirationDate ? new Date(`${expirationDate}T23:59:59+03:00`).toISOString() : null,
      publishNow: f.get("publishNow") === "on",
    };
    setSaving(true); setFormError("");
    try {
      const announcementId = editing ? text(editing, "announcementId", "AnnouncementId") : "";
      await api(announcementId ? `/Announcements/${announcementId}` : "/Announcements", {
        method: announcementId ? "PUT" : "POST",
        body: JSON.stringify(payload),
      });
      setOpen(false);
      setEditing(null);
      notify(announcementId ? "تم تحديث الإعلان بنجاح." : "تم حفظ الإعلان بنجاح.");
      await resource.reload();
    } catch (e) { setFormError((e as Error).message); }
    finally { setSaving(false); }
  };
  const publish = async (id: string) => { try { await api(`/Announcements/${id}/publish`, { method: "PUT" }); notify("تم نشر الإعلان."); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  const remove = async (id: string) => {
    if (!window.confirm("هل تريد حذف هذا الإعلان؟ لا يمكن التراجع عن الحذف.")) return;
    try { await api(`/Announcements/${id}`, { method: "DELETE" }); notify("تم حذف الإعلان."); await resource.reload(); }
    catch (e) { notify((e as Error).message); }
  };
  const startCreate = () => { setEditing(null); setFormError(""); setOpen(true); };
  const startEdit = (item: Row) => { setEditing(item); setFormError(""); setOpen(true); };
  const close = () => { if (!saving) { setOpen(false); setEditing(null); setFormError(""); } };
  return <div className="view-stack"><PageLead title="الإعلانات" description="إنشاء الإعلانات وتعديلها ونشرها للمستخدمين." action={role !== "Intern" ? <button className="primary-button" onClick={startCreate}><Plus size={17} /> إعلان جديد</button> : undefined} /><div className="announcement-grid"><LoadState loading={resource.loading} error={resource.error}>{resource.items.length ? resource.items.map(item => { const id = text(item, "announcementId", "AnnouncementId"); const published = Boolean(get(item, "isPublished", "IsPublished", "publishedAt", "PublishedAt")); return <article className="announcement-card" key={id}><div><Megaphone size={20} /><time>{formatDate(get(item, "publishedAt", "PublishedAt", "createdAt", "CreatedAt"))}</time></div><h3>{text(item, "title", "Title")}</h3><p>{text(item, "body", "Body")}</p><div className="announcement-meta"><Status value={published ? "Published" : "Draft"} />{get(item, "departmentName", "DepartmentName") && <span>{text(item, "departmentName", "DepartmentName")}</span>}</div>{role !== "Intern" && <div className="announcement-actions">{!published && <button onClick={() => publish(id)}>نشر الآن</button>}<button onClick={() => startEdit(item)}><Pencil size={14} /> تعديل</button><button className="danger" onClick={() => remove(id)}><Trash2 size={14} /> حذف</button></div>}</article>; }) : <EmptyState message="لا توجد إعلانات منشورة." />}</LoadState></div>{open && <Modal title={editing ? "تعديل الإعلان" : "إعلان جديد"} close={close}><form className="modal-form" onSubmit={save}><Field name="title" label="العنوان" required defaultValue={editing ? text(editing, "title", "Title") : ""} /><Field name="body" label="محتوى الإعلان" area required defaultValue={editing ? text(editing, "body", "Body") : ""} /><div className="form-row"><DepartmentSelect defaultValue={editing ? String(get(editing, "departmentId", "DepartmentId") ?? "") : ""} /><label className="field"><span>تاريخ الانتهاء (اختياري)</span><input name="expiresAt" type="date" min={tomorrowDateInput()} defaultValue={editing ? dateInputValue(get(editing, "expiresAt", "ExpiresAt")) : ""} /></label></div>{!editing && <label className="check-field"><input type="checkbox" name="publishNow" /> نشر الإعلان مباشرة وإرسال إشعار للمستخدمين</label>}{formError && <div className="inline-form-error" role="alert"><AlertTriangle size={16} /><span>{formError}</span></div>}<Submit label={editing ? "حفظ التعديلات" : "حفظ الإعلان"} disabled={saving} busy={saving} /></form></Modal>}</div>;
}

function DepartmentSelect({ defaultValue = "" }: { defaultValue?: string }) {
  const departments = useResource("/Department");
  return <label className="field"><span>الإدارة (اختياري)</span><select name="departmentId" defaultValue={defaultValue}><option value="">جميع الإدارات</option>{departments.items.filter(department => get(department, "isActive", "IsActive") !== false).map(department => <option key={text(department, "departmentId", "DepartmentId")} value={text(department, "departmentId", "DepartmentId")}>{text(department, "departmentName", "DepartmentName")}</option>)}</select></label>;
}

function dateInputValue(value: unknown): string {
  if (!value) return "";
  const date = new Date(String(value));
  if (Number.isNaN(date.getTime())) return "";
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

function tomorrowDateInput(): string {
  const tomorrow = new Date();
  tomorrow.setDate(tomorrow.getDate() + 1);
  return `${tomorrow.getFullYear()}-${String(tomorrow.getMonth() + 1).padStart(2, "0")}-${String(tomorrow.getDate()).padStart(2, "0")}`;
}

function NotificationsView({ notify }: { notify: (message: string) => void }) {
  const resource = useResource("/Notifications/me"); const mark = async (id: string) => { try { await api(`/Notifications/${id}/read`, { method: "PUT" }); await resource.reload(); } catch (e) { notify((e as Error).message); } };
  return <div className="view-stack"><PageLead title="الإشعارات" description="كل تحديث مرتبط بحسابك." /><Panel title="مركز الإشعارات" subtitle={`${resource.items.filter(item => !get(item, "readAt", "ReadAt")).length} غير مقروء`}><LoadState loading={resource.loading} error={resource.error}>{resource.items.length ? <div className="notification-list">{resource.items.map(item => { const unread = !get(item, "readAt", "ReadAt"); return <button key={text(item, "notificationId", "NotificationId")} className={unread ? "unread" : ""} onClick={() => unread && mark(text(item, "notificationId", "NotificationId"))}><div className="notification-icon"><Bell size={18} /></div><div><strong>{text(item, "title", "Title")}</strong><p>{text(item, "body", "Body")}</p><time>{formatDate(get(item, "createdAt", "CreatedAt"))}</time></div>{unread && <span />}</button>; })}</div> : <EmptyState message="لا توجد إشعارات." />}</LoadState></Panel></div>;
}

function DirectoryView({ notify }: { notify: (message: string) => void }) {
  const [tab, setTab] = useState<"users" | "departments">("users");
  const users = useResource("/admin/interns");
  const departments = useResource("/Department");
  const source = tab === "users" ? users : departments;
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<Row | null>(null);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState("");

  const startCreate = () => { setEditing(null); setFormError(""); setOpen(true); };
  const startEdit = (item: Row) => { setEditing(item); setFormError(""); setOpen(true); };
  const close = () => { if (!saving) { setOpen(false); setEditing(null); setFormError(""); } };

  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setSaving(true); setFormError("");
    try {
      if (tab === "users") {
        const originalFileNo = editing ? text(editing, "fileNo", "FileNo") : "";
        const payload: Row = {
          fullName: String(form.get("fullName") ?? "").trim(),
          email: String(form.get("email") ?? "").trim().toLowerCase(),
          phone: form.get("phone") || null,
          fileNo: form.get("fileNo") || null,
          badgeId: form.get("badgeId") || null,
          departmentId: form.get("departmentId") ? Number(form.get("departmentId")) : null,
          isActive: form.get("isActive") === "on",
        };
        if (!editing) payload.password = form.get("password");
        await api(originalFileNo ? `/admin/interns/${encodeURIComponent(originalFileNo)}` : "/admin/interns", { method: originalFileNo ? "PUT" : "POST", body: JSON.stringify(payload) });
        notify(originalFileNo ? "تم تحديث المتدرب." : "تم إنشاء المتدرب.");
        await users.reload();
      } else {
        const id = editing ? text(editing, "departmentId", "DepartmentId") : "";
        const payload = {
          departmentName: String(form.get("departmentName") ?? "").trim(),
          description: String(form.get("description") ?? "").trim() || null,
          isActive: form.get("isActive") === "on",
        };
        await api(id ? `/Department/${id}` : "/Department", { method: id ? "PUT" : "POST", body: JSON.stringify(payload) });
        notify(id ? "تم تحديث الإدارة." : "تم إنشاء الإدارة.");
        await departments.reload();
      }
      setOpen(false);
      setEditing(null);
      setFormError("");
    } catch (e) { setFormError((e as Error).message); }
    finally { setSaving(false); }
  };

  const removeUser = async (item: Row) => {
    const internFileNo = text(item, "fileNo", "FileNo");
    const name = text(item, "fullName", "FullName");
    if (!window.confirm(`تعطيل حساب ${name}؟ سيُمنع تسجيل الدخول مع الاحتفاظ بسجلات الحضور والمهام.`)) return;
    try { await api(`/admin/interns/${encodeURIComponent(internFileNo)}`, { method: "DELETE" }); notify("تم تعطيل الحساب بأمان."); await users.reload(); }
    catch (e) { notify((e as Error).message); }
  };

  const removeDepartment = async (item: Row) => {
    const id = text(item, "departmentId", "DepartmentId");
    if (!window.confirm("تعطيل هذه الإدارة؟")) return;
    try { await api(`/Department/${id}`, { method: "DELETE" }); notify("تم تعطيل الإدارة."); await departments.reload(); }
    catch (e) { notify((e as Error).message); }
  };

  const isEditingUser = tab === "users" && editing;
  const isEditingDepartment = tab === "departments" && editing;

  return <div className="view-stack">
    <PageLead title="المستخدمون والإدارات" description="عمليات الإضافة والعرض والتعديل والتعطيل بصلاحية مسؤول النظام." action={<button className="primary-button" onClick={startCreate}><Plus size={17} /> {tab === "users" ? "مستخدم" : "إدارة"}</button>} />
    <div className="tabs"><button className={tab === "users" ? "active" : ""} onClick={() => { setTab("users"); close(); }}>المستخدمون</button><button className={tab === "departments" ? "active" : ""} onClick={() => { setTab("departments"); close(); }}>الإدارات</button></div>
    <Panel title={tab === "users" ? "حسابات النظام" : "الإدارات"} subtitle="بيانات مباشرة من قاعدة البيانات">
      <LoadState loading={source.loading} error={source.error}>{source.items.length ? tab === "users" ? <DataTable headers={["الاسم", "البريد", "رقم الملف", "البطاقة", "الحالة", "الإجراءات"]} rows={source.items.map(item => [text(item, "fullName", "FullName"), text(item, "email", "Email"), text(item, "fileNo", "FileNo"), text(item, "badgeId", "BadgeId"), <Status key="status" value={Boolean(get(item, "isActive", "IsActive")) ? "Active" : "Inactive"} />, <div className="row-actions" key="actions"><button className="row-button" onClick={() => startEdit(item)}><Pencil size={13} /> تعديل</button><button className="row-button danger" disabled={!Boolean(get(item, "isActive", "IsActive"))} onClick={() => removeUser(item)}><Trash2 size={13} /> تعطيل</button></div>])} /> : <DataTable headers={["الإدارة", "الوصف", "الحالة", "تاريخ الإنشاء", "الإجراءات"]} rows={source.items.map(item => [text(item, "departmentName", "DepartmentName"), text(item, "description", "Description"), <Status key="status" value={Boolean(get(item, "isActive", "IsActive")) ? "Active" : "Inactive"} />, formatDate(get(item, "createdAt", "CreatedAt")), <div className="row-actions" key="actions"><button className="row-button" onClick={() => startEdit(item)}><Pencil size={13} /> تعديل</button><button className="row-button danger" onClick={() => removeDepartment(item)}><Trash2 size={13} /> تعطيل</button></div>])} /> : <EmptyState message="لا توجد بيانات." />}</LoadState>
    </Panel>
    {open && <Modal title={editing ? (tab === "users" ? "تعديل المستخدم" : "تعديل الإدارة") : (tab === "users" ? "مستخدم جديد" : "إدارة جديدة")} close={close}><form className="modal-form" onSubmit={save}>{tab === "users" ? <><Field name="fullName" label="الاسم الكامل" required defaultValue={isEditingUser ? text(editing, "fullName", "FullName") : ""} /><Field name="email" label="البريد" type="email" dir="ltr" required defaultValue={isEditingUser ? text(editing, "email", "Email") : ""} /><div className="form-row"><Field name="phone" label="رقم الجوال" dir="ltr" defaultValue={isEditingUser ? String(get(editing, "phone", "Phone") ?? "") : ""} /><Field name="fileNo" label="رقم الملف" dir="ltr" defaultValue={isEditingUser ? String(get(editing, "fileNo", "FileNo") ?? "") : ""} /></div><div className="form-row"><Field name="badgeId" label="رقم البطاقة" dir="ltr" defaultValue={isEditingUser ? String(get(editing, "badgeId", "BadgeId") ?? "") : ""} /><Field name="departmentId" label="رقم الإدارة" type="number" defaultValue={isEditingUser ? String(get(editing, "departmentId", "DepartmentId") ?? "") : ""} /></div>{!editing && <Field name="password" label="كلمة المرور المؤقتة" type="password" required />}<label className="check-field"><input type="checkbox" name="isActive" defaultChecked={!editing || Boolean(get(editing, "isActive", "IsActive"))} /> الحساب نشط ويمكنه تسجيل الدخول</label></> : <><Field name="departmentName" label="اسم الإدارة" required defaultValue={isEditingDepartment ? text(editing, "departmentName", "DepartmentName") : ""} /><Field name="description" label="الوصف" area defaultValue={isEditingDepartment ? String(get(editing, "description", "Description") ?? "") : ""} /><label className="check-field"><input type="checkbox" name="isActive" defaultChecked={!editing || Boolean(get(editing, "isActive", "IsActive"))} /> الإدارة نشطة</label></>}{formError && <div className="inline-form-error" role="alert"><AlertTriangle size={16} /><span>{formError}</span></div>}<Submit label={editing ? "حفظ التعديلات" : "إنشاء"} disabled={saving} busy={saving} /></form></Modal>}
  </div>;
}

function PerformanceModal({ data, close }: { data: Row; close: () => void }) {
  const attendance = get(data, "attendance", "Attendance") as Row; const tasks = get(data, "tasks", "Tasks") as Row; const reviews = get(data, "reviews", "Reviews") as Row; const intern = get(data, "intern", "Intern") as Row;
  return <Modal title={`أداء ${text(intern, "fullName", "FullName")}`} close={close}><div className="performance-grid"><Metric label="نسبة الحضور" value={`${number(attendance, "rate", "Rate")}%`} /><Metric label="إنجاز المهام" value={`${number(tasks, "completionRate", "CompletionRate")}%`} /><Metric label="المشاريع النشطة" value={String(number(data, "activeProjects", "ActiveProjects"))} /><Metric label="متوسط التقييم" value={String(get(reviews, "averageRating", "AverageRating") ?? "—")} /></div><div className="performance-details"><span>حاضر <b>{number(attendance, "present", "Present")}</b></span><span>متأخر <b>{number(attendance, "late", "Late")}</b></span><span>غائب <b>{number(attendance, "absent", "Absent")}</b></span><span>مهام متأخرة <b>{number(tasks, "overdue", "Overdue")}</b></span></div></Modal>;
}

function FullPageLoader() { return <div className="full-loader" dir="rtl"><Logo /><LoaderCircle className="spin" /><span>جارٍ الاتصال بنظام التدريب…</span></div>; }
function SectionLoader() { return <div className="section-loader"><LoaderCircle className="spin" /><span>جارٍ تحميل البيانات الفعلية…</span></div>; }
function LoadState({ loading, error, children }: { loading: boolean; error: string; children: ReactNode }) { if (loading) return <SectionLoader />; if (error) return <div className="error-state"><ShieldCheck /><strong>تعذّر الوصول إلى البيانات</strong><p>{error}</p></div>; return <>{children}</>; }
function Logo() { return <div className="logo-frame"><Image src="/kfmc-logo.png" width={445} height={219} priority unoptimized alt="مدينة الملك فهد الطبية" /></div>; }
function Panel({ title, subtitle, children }: { title: string; subtitle: string; children: ReactNode }) { return <section className="panel"><header className="panel-header"><div><span>{subtitle}</span><h3>{title}</h3></div></header>{children}</section>; }
function PageLead({ title, description, action }: { title: string; description: string; action?: ReactNode }) { return <section className="page-lead"><div><span>بيانات مباشرة، قرارات أوضح</span><h2>{title}</h2><p>{description}</p></div>{action}</section>; }
function EmptyState({ message }: { message: string }) { return <div className="empty-state"><Activity size={24} /><strong>{message}</strong><span>ستظهر البيانات هنا فور إضافتها إلى النظام.</span></div>; }
function Status({ value }: { value: string }) { const normalized = value.toLowerCase(); const tone = /active|present|complete|approved|resolved|published|نشط|حاضر|مكتمل/.test(normalized) ? "success" : /high|absent|cancel|closed|inactive|غائب|ملغ/.test(normalized) ? "danger" : /late|hold|progress|pending|medium|متأخر|قيد/.test(normalized) ? "warning" : "neutral"; return <span className={`status ${tone}`}>{value}</span>; }
function DataTable({ headers, rows: tableRows }: { headers: string[]; rows: ReactNode[][] }) { return <div className="table-scroll"><table><thead><tr>{headers.map(header => <th key={header}>{header}</th>)}</tr></thead><tbody>{tableRows.map((row, index) => <tr key={index}>{row.map((cell, cellIndex) => <td key={cellIndex}>{cell}</td>)}</tr>)}</tbody></table></div>; }
function Modal({ title, close, children }: { title: string; close: () => void; children: ReactNode }) { return <div className="modal-backdrop" onMouseDown={e => e.currentTarget === e.target && close()}><section className="modal"><header><div><span>بوابة التدريب</span><h2>{title}</h2></div><button onClick={close} aria-label="إغلاق"><X /></button></header>{children}</section></div>; }
function Field({ name, label, required, type = "text", area, dir, defaultValue = "" }: { name: string; label: string; required?: boolean; type?: string; area?: boolean; dir?: string; defaultValue?: string }) { return <label className="field"><span>{label}</span>{area ? <textarea name={name} required={required} rows={4} defaultValue={defaultValue} /> : <input name={name} required={required} type={type} dir={dir} defaultValue={defaultValue} />}</label>; }
function Select({ name, label, options }: { name: string; label: string; options: string[] }) { return <label className="field"><span>{label}</span><select name={name}>{options.map(option => <option key={option} value={option}>{option}</option>)}</select></label>; }
function Submit({ label, disabled = false, busy = false }: { label: string; disabled?: boolean; busy?: boolean }) { return <button type="submit" className="submit-button" disabled={disabled}>{busy ? <LoaderCircle className="spin" size={18} /> : <>{label}<ChevronLeft size={18} /></>}</button>; }
function Metric({ label, value }: { label: string; value: string }) { return <article className="performance-metric"><span>{label}</span><strong>{value}</strong></article>; }
