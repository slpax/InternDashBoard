import React, { useCallback, useEffect, useMemo, useState } from "react";
import {
  ListTodo, FolderKanban, Star, CalendarCheck, CheckCircle2, Clock, AlertTriangle,
  Timer, TrendingUp, Award, Megaphone, Bell, Plus, Search, Calendar, User, ChevronLeft,
  Send, Download, CheckCheck, UsersRound, Mail, Phone, ShieldCheck, LoaderCircle,
} from "lucide-react";
import {
  api, endpoints, managerReportPath, managerExportPath, downloadFile, pick, asArray,
} from "../api";
import {
  formatDate, formatTime, formatShort, relativeTime, num, dayName, statusInfo,
  STATUS_OPTIONS, normalizeTaskStatus, normalizePriority, normalizeTicketStatus,
} from "../lib/format";
import { Badge, Avatar, Loader, Empty, ErrorBox, Modal } from "../components/Ui";
import { BarChart, LineChart } from "../components/Charts";

/* ------------------------------------------------------------------ */
/* Helpers                                                             */
/* ------------------------------------------------------------------ */

const errText = (e) => (e?.message ? e.message : "حدث خطأ غير متوقع، حاول مرة أخرى.");

function useLoad(loader, deps = []) {
  const [state, setState] = useState({ loading: true, error: "", data: null });
  const [tick, setTick] = useState(0);
  useEffect(() => {
    let alive = true;
    setState((s) => ({ ...s, loading: true, error: "" }));
    Promise.resolve()
      .then(loader)
      .then((data) => { if (alive) setState({ loading: false, error: "", data }); })
      .catch((e) => { if (alive) setState({ loading: false, error: errText(e), data: null }); });
    return () => { alive = false; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [...deps, tick]);
  return { ...state, reload: () => setTick((t) => t + 1) };
}

function PageHead({ kicker, title, sub, action }) {
  return (
    <div className="page-lead">
      <div>
        {kicker && <span className="eyebrow">{kicker}</span>}
        <h2>{title}</h2>
        {sub && <p>{sub}</p>}
      </div>
      {action && <div className="lead-actions">{action}</div>}
    </div>
  );
}

const placeLabel = (type) => {
  const t = String(type || "").toLowerCase();
  if (t.includes("online") && t.includes("onsite")) return "المقر + عن بُعد";
  if (t.includes("online")) return "عن بُعد";
  return "المقر الرئيسي";
};

const dayMonth = (value) => formatDate(value).split(" ").slice(0, 2).join(" ");
const ticketNo = (t) => String(t?.ticketNumber ?? t?.TicketNumber ?? t?.ticketId ?? "").replace(/^TKT-/i, "");
const ticketDisplay = (t) => {
  const n = ticketNo(t);
  const digits = /^\d+$/.test(n) ? n : (/(\d{3,})\s*$/.exec(n)?.[1] || n);
  return `#${digits}`;
};

function MetricCard({ icon: Icon, tone, label, value, sub }) {
  return (
    <div className="metric">
      <span className={`metric-icon tone-${tone}`}><Icon size={18} /></span>
      <div className="metric-body">
        <span>{label}</span>
        <strong>{value}</strong>
        {sub && <small>{sub}</small>}
      </div>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* 1) Intern Dashboard (PDF page 2)                                    */
/* ------------------------------------------------------------------ */

export function Dashboard({ me, role, go }) {
  const isIntern = role === "Intern";
  const { loading, error, data, reload } = useLoad(async () => {
    const [tasks, projects, reviews, announcements, notifications] = await Promise.all([
      api(isIntern ? endpoints.tasksMe : endpoints.tasks),
      api(endpoints.projects),
      api(endpoints.reviews),
      api(endpoints.announcements),
      api(endpoints.notificationsMe),
    ]);
    return {
      tasks: asArray(tasks), projects: asArray(projects), reviews: asArray(reviews),
      announcements: asArray(announcements), notifications: asArray(notifications),
    };
  });

  const name = me?.fullName || me?.FullName || "المستخدم";
  const firstName = String(name).trim().split(/\s+/)[0];
  const fileNo = me?.fileNo || me?.FileNo || "—";

  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;

  const { tasks, projects, reviews, announcements, notifications } = data;
  const myTasks = isIntern ? tasks : tasks.filter((t) => String(t.assignedToUserId ?? t.assigneeUserId) === String(me?.userId || 1));
  const pending = tasks.filter((t) => normalizeTaskStatus(t.status) !== "Completed");
  const activeTasks = (isIntern ? pending : pending).length;
  const activeProjects = projects.filter((p) => String(p.status || "").toLowerCase() === "active").length;
  const completedReviews = reviews.filter((r) => String(r.status || "").toLowerCase() === "reviewed" || String(r.status || "").toLowerCase() === "completed").length;
  const pendingTaskNote = pending.length === 1 ? "لديك مهمة واحدة مستحقة اليوم." : pending.length === 2 ? "لديك مهمتان مستحقتان اليوم." : `لديك ${pending.length} مهام مستحقة اليوم.`;

  return (
    <div className="stack">
      <section className="hero-banner">
        <div className="hero-copy">
          <span className="hero-pill">ملفي التدريبي</span>
          <h2>مرحبًا، {firstName}</h2>
          <p>{pendingTaskNote}</p>
          <div className="hero-actions">
            <button className="btn btn-gold" onClick={() => go("tasks")}><ListTodo size={16} /> عرض المهام</button>
            <button className="btn btn-ghost" onClick={() => go("announcements")}><Megaphone size={16} /> الإعلانات</button>
          </div>
        </div>
        <div className="hero-file">
          <strong>{fileNo}</strong>
          <span>رقم الملف</span>
        </div>
      </section>

      <div className="metric-grid">
        <MetricCard icon={ListTodo} tone="green" label="المهام" value={activeTasks} sub="قيد التنفيذ" />
        <MetricCard icon={FolderKanban} tone="gold" label="المشاريع" value={activeProjects} sub="مشاريع حالية" />
        <MetricCard icon={CalendarCheck} tone="blue" label="الحضور" value={44} sub="يومًا منذ بدء التدريب" />
        <MetricCard icon={Star} tone="green" label="التقييمات" value={completedReviews || reviews.length} sub="تقييمات مكتملة" />
      </div>

      <div className="two-col">
        <section className="panel">
          <div className="panel-head">
            <div>
              <span className="eyebrow">إدارة التدريب</span>
              <h3>آخر الإعلانات</h3>
            </div>
            <button className="link-btn" onClick={() => go("announcements")}>عرض الكل</button>
          </div>
          {announcements.length === 0 ? <Empty title="لا توجد إعلانات" text="لم يتم نشر أي إعلانات حتى الآن." /> : announcements.slice(0, 4).map((a, i) => (
            <div className="ann-row" key={a.announcementId ?? i}>
              <span className="ann-icon"><Megaphone size={17} /></span>
              <div className="ann-main">
                <strong>{a.title}</strong>
                <p>{a.body}</p>
              </div>
              <time>{relativeTime(a.publishedAt || a.createdAt)}</time>
            </div>
          ))}
        </section>

        <section className="panel">
          <div className="panel-head">
            <div>
              <span className="eyebrow">حسابي</span>
              <h3>الإشعارات</h3>
            </div>
            <button className="link-btn" onClick={() => go("notifications")}>عرض الكل</button>
          </div>
          {notifications.length === 0 ? <Empty title="لا توجد إشعارات" text="ستظهر إشعاراتك الجديدة هنا." /> : notifications.slice(0, 4).map((n, i) => (
            <div className="list-row" key={n.notificationId ?? i}>
              <span className={`list-dot ${n.isRead ? "muted" : "green"}`} />
              <div className="list-main">
                <strong>{n.title}</strong>
                <p>{n.body || n.message}</p>
              </div>
              <time>{relativeTime(n.createdAt)}</time>
            </div>
          ))}
        </section>
      </div>
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* 2) Attendance (PDF pages 3 & 6)                                     */
/* ------------------------------------------------------------------ */

function AttendanceTable({ rows, caption }) {
  return (
    <div className="table-wrap">
      <table className="data">
        <thead>
          <tr>
            <th>التاريخ</th><th>اليوم</th><th>مكان التدريب</th><th>وقت الدخول</th>
            <th>وقت الخروج</th><th>عدد الساعات</th><th>الحالة</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r, i) => (
            <tr key={`${r.date}-${i}`}>
              <td className="num">{caption ? formatDate(r.date) : formatDate(r.date)}</td>
              <td>{r.day}</td>
              <td>{r.place}</td>
              <td className="num" dir="ltr">{r.checkIn}</td>
              <td className="num" dir="ltr">{r.checkOut}</td>
              <td className="num">{r.hours}</td>
              <td><Badge value={r.status} /></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function mapReportDays(report) {
  return asArray(report?.days).map((d) => ({
    date: d.date,
    day: dayName(d.date),
    place: placeLabel(d.attendanceType),
    checkIn: d.checkInTime ? formatTime(d.checkInTime) : "—",
    checkOut: d.checkOutTime ? formatTime(d.checkOutTime) : "—",
    hours: d.hours != null ? Number(d.hours).toFixed(2) : "—",
    status: d.status,
  }));
}

function AttendanceFilters({ fileNo, setFileNo, fromDate, setFromDate, toDate, setToDate, onSubmit, busy, rightSlot }) {
  return (
    <form className="panel filter-bar" onSubmit={(e) => { e.preventDefault(); onSubmit(); }}>
      <div className="field narrow">
        <label>رقم ملف المتدرب</label>
        <input className="input" inputMode="numeric" value={fileNo} onChange={(e) => setFileNo(e.target.value.replace(/[^\d]/g, ""))} placeholder="13466" />
      </div>
      <div className="field narrow">
        <label>من تاريخ</label>
        <div className="input-icon">
          <Calendar size={15} />
          <input className="input" type="date" dir="ltr" value={fromDate} onChange={(e) => setFromDate(e.target.value)} />
        </div>
      </div>
      <div className="field narrow">
        <label>إلى تاريخ</label>
        <div className="input-icon">
          <Calendar size={15} />
          <input className="input" type="date" dir="ltr" value={toDate} onChange={(e) => setToDate(e.target.value)} />
        </div>
      </div>
      <button className="btn btn-primary" disabled={busy}>
        {busy ? <LoaderCircle size={16} className="spin" /> : <Search size={16} />} عرض النتائج
      </button>
      {rightSlot}
    </form>
  );
}

const DEFAULT_FROM = "2026-06-28";
const DEFAULT_TO = "2026-08-20";

export function Attendance({ role, me, go }) {
  const isStaff = role === "Admin" || role === "Manager";
  if (!isStaff) return <MyAttendance me={me} />;
  return <ManagerAttendance go={go} />;
}

function ManagerAttendance({ go }) {
  const [fileNo, setFileNo] = useState("13466");
  const [fromDate, setFromDate] = useState(DEFAULT_FROM);
  const [toDate, setToDate] = useState(DEFAULT_TO);
  const [query, setQuery] = useState({ fileNo: "13466", fromDate: DEFAULT_FROM, toDate: DEFAULT_TO });
  const [busy, setBusy] = useState(false);
  const { loading, error, data: report, reload } = useLoad(
    () => api(managerReportPath, { method: "POST", body: JSON.stringify({ fileNo: query.fileNo, fromDate: query.fromDate || null, toDate: query.toDate || null }) }),
    [query.fileNo, query.fromDate, query.toDate],
  );

  function apply(e) {
    e?.preventDefault?.();
    if (!/^\d{3,20}$/.test(fileNo.trim())) { setQuery((q) => ({ ...q, fileNo: "__invalid__" })); return; }
    setBusy(true);
    setQuery({ fileNo: fileNo.trim(), fromDate, toDate });
    setBusy(false);
  }
  useEffect(() => { setBusy(false); }, [report, error]);

  const submit = (e) => { e?.preventDefault?.(); apply(e); };

  if (error && query.fileNo === "__invalid__") {
    return (
      <div className="stack">
        <AttendanceFilters {...{ fileNo, setFileNo, fromDate, setFromDate, toDate, setToDate }} onSubmit={submit} busy={busy} />
        <ErrorBox message="يرجى إدخال رقم ملف صحيح (أرقام فقط)." />
      </div>
    );
  }

  const days = mapReportDays(report);
  const weekly = asArray(report?.weeklyProgress).map((w) => ({ label: dayMonth(w.weekStart), value: Number(w.totalHours) || 0 }));
  const lineData = weekly.length ? weekly : [{ label: "—", value: 0 }];
  const barData = report ? [
    { label: "في الموعد", value: report.present || 0, color: "#2f7d63" },
    { label: "متأخر", value: report.late || 0, color: "#d2a04f" },
    { label: "غائب", value: report.absent || 0, color: "#c76a64" },
    { label: "إجازة", value: report.excused || 0, color: "#b9b2a3" },
  ] : [];
  const pct = report ? Math.round(Number(report.attendancePercentage) || 0) : 0;
  const equiv = report ? (Number(report.totalHours) / 8).toFixed(2) : "0";

  return (
    <div className="stack">
      <AttendanceFilters
        {...{ fileNo, setFileNo, fromDate, setFromDate, toDate, setToDate }}
        onSubmit={submit} busy={busy || loading}
        rightSlot={<button type="button" className="link-btn" onClick={() => go("attendance-log")}>عرض سجل الحضور الكامل</button>}
      />

      {loading && !report && <Loader />}
      {error && query.fileNo !== "__invalid__" && <ErrorBox message={error} onRetry={reload} />}

      {report && !error && (
        <>
          <section className="att-hero">
            <div className="att-person">
              <Avatar name={report.fullName} size={46} tone="green" />
              <div>
                <small>المتدرب</small>
                <strong>{report.fullName}</strong>
                <span>رقم الملف <bdi>{report.fileNo}</bdi> · {report.days?.length ? (report.workDays ?? report.days.length) : 0} يوم عمل</span>
              </div>
            </div>
            <div className="att-percent">
              <strong>{pct}%</strong>
              <span>نسبة الحضور</span>
            </div>
          </section>

          <div className="metric-grid six">
            <MetricCard icon={CheckCircle2} tone="green" label="في الموعد" value={num(report.present)} sub="يوما" />
            <MetricCard icon={Clock} tone="gold" label="تأخير" value={num(report.late)} sub="أيام" />
            <MetricCard icon={AlertTriangle} tone="red" label="غياب" value={num(report.absent)} sub="أيام" />
            <MetricCard icon={Timer} tone="blue" label="إجمالي الساعات" value={num(report.totalHours)} sub="ساعة" />
            <MetricCard icon={TrendingUp} tone="green" label="المتوسط اليومي" value={num(report.averageHoursPerWorkedDay)} sub="ساعة لكل يوم مكتمل" />
            <MetricCard icon={Award} tone="gold" label="أيام العمل المكافئة" value={equiv} sub="بواقع 8 ساعات يوميًا" />
          </div>

          <div className="charts-grid">
            <section className="panel chart-card">
              <div className="panel-head">
                <div>
                  <span className="eyebrow">إجمالي الساعات لكل أسبوع</span>
                  <h3>ساعات الحضور</h3>
                </div>
              </div>
              <div className="chart-box"><LineChart data={lineData} height={230} /></div>
            </section>
            <section className="panel chart-card">
              <div className="panel-head">
                <div>
                  <span className="eyebrow">عدد الأيام حسب الحالة</span>
                  <h3>أيام العمل</h3>
                </div>
              </div>
              <div className="chart-box"><BarChart data={barData} height={230} /></div>
            </section>
          </div>

          <section className="panel">
            <div className="panel-head">
              <div>
                <span className="eyebrow">سجل الدخول والخروج</span>
                <h3>تفاصيل الحضور</h3>
              </div>
              <div className="table-caption">
                <bdi style={{ fontWeight: 700, color: "var(--ink)" }}>{report.fileNo}</bdi>
                <i />
                <span>{report.fullName}</span>
              </div>
            </div>
            {days.length === 0 ? <Empty title="لا توجد سجلات حضور" text="لم يتم العثور على سجلات ضمن الفترة المحددة." /> : (
              <>
                <AttendanceTable rows={days.slice(0, 4)} />
                <div className="table-foot">
                  <span className="intern-note">عرض {Math.min(4, days.length)} من أصل {days.length} يومًا</span>
                  {days.length > 4 && (
                    <button className="btn btn-outline btn-sm" onClick={() => go("attendance-log")}>
                      عرض السجل الكامل <ChevronLeft size={14} />
                    </button>
                  )}
                </div>
              </>
            )}
          </section>
        </>
      )}
    </div>
  );
}

function MyAttendance({ me }) {
  const { loading, error, data, reload } = useLoad(async () => {
    const [summary, records] = await Promise.all([
      api(endpoints.attendanceSummaryMe).catch(() => null),
      api(endpoints.attendanceMe),
    ]);
    return { summary, records: asArray(records) };
  });
  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;

  const { summary, records } = data;
  const rows = records.map((r) => {
    let hours = "—";
    if (r.checkInTime && r.checkOutTime) {
      const toMin = (v) => {
        if (typeof v === "string" && /^\d{1,2}:\d{2}/.test(v)) { const [h, m] = v.split(":").map(Number); return h * 60 + m; }
        const t = /T(\d{2}):(\d{2})/.exec(String(v)); return t ? Number(t[1]) * 60 + Number(t[2]) : null;
      };
      const a = toMin(r.checkInTime), b = toMin(r.checkOutTime);
      if (a != null && b != null && b > a) hours = ((b - a) / 60).toFixed(2);
    }
    return {
      date: r.date, day: dayName(r.date), place: placeLabel(r.attendanceType),
      checkIn: r.checkInTime ? formatTime(r.checkInTime) : "—",
      checkOut: r.checkOutTime ? formatTime(r.checkOutTime) : "—",
      hours, status: r.status,
    };
  }).sort((a, b) => String(b.date).localeCompare(String(a.date)));

  return (
    <div className="stack">
      <section className="att-hero">
        <div className="att-person">
          <Avatar name={me?.fullName || "م"} size={46} tone="gold" />
          <div>
            <small>المتدرب</small>
            <strong>{me?.fullName}</strong>
            <span>رقم الملف <bdi>{me?.fileNo || "—"}</bdi> · {rows.length} يوم مسجّل</span>
          </div>
        </div>
        <div className="att-percent">
          <strong>{Math.round(Number(summary?.attendancePercentage ?? 0))}%</strong>
          <span>نسبة الحضور</span>
        </div>
      </section>

      <div className="metric-grid">
        <MetricCard icon={CheckCircle2} tone="green" label="في الموعد" value={num(summary?.present ?? 0)} sub="يوم" />
        <MetricCard icon={Clock} tone="gold" label="تأخير" value={num(summary?.late ?? 0)} sub="يوم" />
        <MetricCard icon={AlertTriangle} tone="red" label="غياب" value={num(summary?.absent ?? 0)} sub="يوم" />
        <MetricCard icon={Timer} tone="blue" label="ساعات هذا الأسبوع" value={num(summary?.totalHoursThisWeek ?? 0)} sub="ساعة" />
      </div>

      <section className="panel">
        <div className="panel-head">
          <div>
            <span className="eyebrow">سجل الدخول والخروج</span>
            <h3>تفاصيل الحضور</h3>
          </div>
          <div className="table-caption"><bdi style={{ fontWeight: 700, color: "var(--ink)" }}>{me?.fileNo || "—"}</bdi><i /><span>{me?.fullName}</span></div>
        </div>
        {rows.length === 0 ? <Empty title="لا توجد سجلات حضور" text="لم تُسجَّل أي أيام حضور بعد." /> : <AttendanceTable rows={rows} />}
      </section>
    </div>
  );
}

export function AttendanceLog({ go, role }) {
  const isStaff = role === "Admin" || role === "Manager";
  const [fileNo, setFileNo] = useState("13466");
  const [fromDate, setFromDate] = useState(DEFAULT_FROM);
  const [toDate, setToDate] = useState(DEFAULT_TO);
  const [query, setQuery] = useState({ fileNo: "13466", fromDate: DEFAULT_FROM, toDate: DEFAULT_TO });
  const [exporting, setExporting] = useState(false);
  const [exportMsg, setExportMsg] = useState("");

  const { loading, error, data: report, reload } = useLoad(
    () => (isStaff
      ? api(managerReportPath, { method: "POST", body: JSON.stringify({ fileNo: query.fileNo, fromDate: query.fromDate || null, toDate: query.toDate || null }) })
      : api(endpoints.attendanceMe)),
    [query.fileNo, query.fromDate, query.toDate, isStaff],
  );

  const submit = (e) => {
    e?.preventDefault?.();
    if (!/^\d{3,20}$/.test(fileNo.trim())) { setExportMsg("يرجى إدخال رقم ملف صحيح."); return; }
    setExportMsg("");
    setQuery({ fileNo: fileNo.trim(), fromDate, toDate });
  };

  async function exportExcel() {
    if (!isStaff) return;
    setExporting(true); setExportMsg("");
    try {
      await downloadFile(managerExportPath, { fileNo: query.fileNo, fromDate: query.fromDate || null, toDate: query.toDate || null }, `attendance-${query.fileNo}.xlsx`);
    } catch (e) { setExportMsg(errText(e)); } finally { setExporting(false); }
  }

  const days = isStaff
    ? mapReportDays(report)
    : asArray(report).map((r) => ({
        date: r.date, day: dayName(r.date), place: placeLabel(r.attendanceType),
        checkIn: r.checkInTime ? formatTime(r.checkInTime) : "—",
        checkOut: r.checkOutTime ? formatTime(r.checkOutTime) : "—",
        hours: "—", status: r.status,
      })).sort((a, b) => String(b.date).localeCompare(String(a.date)));

  return (
    <div className="stack">
      {isStaff && (
        <AttendanceFilters
          {...{ fileNo, setFileNo, fromDate, setFromDate, toDate, setToDate }}
          onSubmit={submit} busy={loading}
          rightSlot={<button type="button" className="link-btn" onClick={() => go("attendance")}>العودة إلى ملخص الحضور</button>}
        />
      )}
      {loading && <Loader />}
      {error && <ErrorBox message={error} onRetry={reload} />}
      {!loading && !error && (
        <>
          <section className="panel">
            <div className="panel-head">
              <div>
                <span className="eyebrow">سجل الدخول والخروج</span>
                <h3>سجل الحضور {isStaff && report?.fullName ? `— ${report.fullName}` : ""}</h3>
              </div>
              {isStaff && report && (
                <div className="table-caption">
                  <bdi style={{ fontWeight: 700, color: "var(--ink)" }}>{report.fileNo}</bdi><i /><span>{report.fullName}</span>
                </div>
              )}
            </div>
            {days.length === 0 ? <Empty title="لا توجد سجلات حضور" text="لم يتم العثور على سجلات ضمن الفترة المحددة." /> : <AttendanceTable rows={days} />}
          </section>

          {isStaff && (
            <div className="export-bar">
              <div className="export-text">
                <span className="export-icon"><Download size={17} /></span>
                <div>
                  <strong>تصدير السجل</strong>
                  <span>يشمل التقرير أوقات الدخول والخروج خلال الفترة المحددة.</span>
                </div>
              </div>
              <div style={{ display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
                {exportMsg && <span className="intern-note" style={{ color: "var(--danger-ink)" }}>{exportMsg}</span>}
                <button className="btn btn-primary" onClick={exportExcel} disabled={exporting || !days.length}>
                  {exporting ? <LoaderCircle size={16} className="spin" /> : <Download size={16} />} تصدير إلى Excel
                </button>
              </div>
            </div>
          )}
        </>
      )}
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* 3) Tasks (PDF page 4)                                               */
/* ------------------------------------------------------------------ */

function TaskCard({ task, onSubmitStatus, canEdit }) {
  const [status, setStatus] = useState(normalizeTaskStatus(task.status));
  const [busy, setBusy] = useState(false);
  useEffect(() => { setStatus(normalizeTaskStatus(task.status)); }, [task.status]);

  async function change(value) {
    if (!canEdit) return;
    setStatus(value);
    setBusy(true);
    try { await onSubmitStatus(task, value); } catch { setStatus(normalizeTaskStatus(task.status)); } finally { setBusy(false); }
  }

  return (
    <article className="task-card">
      <div className="task-top">
        <span className="task-date"><Calendar size={14} /> {formatDate(task.dueDate || task.createdAt)}</span>
        <Badge value={normalizePriority(task.priority)}>{normalizePriority(task.priority) === "High" ? "أولوية عالية" : normalizePriority(task.priority) === "Medium" ? "أولوية متوسطة" : "أولوية منخفضة"}</Badge>
      </div>
      <h4 dir="ltr" style={{ textAlign: "right" }}>{task.title}</h4>
      {task.description && <p style={{ direction: "ltr", textAlign: "right" }}>{task.description}</p>}
      <div className="task-foot">
        <span className="task-assignee"><User size={15} /> {task.assigneeName || "—"}</span>
        <div className="select-wrap">
          <span className="select-caret" />
          <select className="select" value={status} disabled={!canEdit || busy} onChange={(e) => change(e.target.value)} aria-label="حالة المهمة">
            {STATUS_OPTIONS.task.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
          </select>
        </div>
      </div>
    </article>
  );
}

export function Tasks({ role, me }) {
  const isStaff = role === "Admin" || role === "Manager";
  const [interns, setInterns] = useState([]);
  const [selected, setSelected] = useState("");
  const [tasks, setTasks] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [modal, setModal] = useState(false);
  const [form, setForm] = useState({ title: "", description: "", assignedToUserId: "", priority: "High", dueDate: "2026-08-20" });
  const [formErr, setFormErr] = useState("");
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!isStaff) return;
    api(endpoints.interns).then((res) => {
      const list = asArray(res);
      setInterns(list);
      if (list.length) {
        const preferred = list.find((x) => String(x.fileNo) === "13466") || list[0];
        setSelected(String(preferred.userId));
        setForm((f) => ({ ...f, assignedToUserId: String(preferred.userId) }));
      }
    }).catch((e) => setError(errText(e)));
  }, [isStaff]);

  const loadTasks = useCallback(async () => {
    setLoading(true); setError("");
    try {
      const res = isStaff
        ? (selected ? await api(`/Tasks/intern/${selected}`) : [])
        : await api(endpoints.tasksMe);
      setTasks(asArray(res));
    } catch (e) { setError(errText(e)); } finally { setLoading(false); }
  }, [isStaff, selected]);

  useEffect(() => { if (!isStaff || selected) loadTasks(); }, [isStaff, selected, loadTasks]);

  const internName = useMemo(() => {
    if (!isStaff) return me?.fullName || "";
    const u = interns.find((x) => String(x.userId) === String(selected));
    return u?.fullName || "";
  }, [interns, selected, isStaff, me]);

  async function updateStatus(task, status) {
    try {
      await api(`/Tasks/${task.taskId}/status`, { method: "PUT", body: JSON.stringify({ status }) });
      setTasks((arr) => arr.map((t) => t.taskId === task.taskId ? { ...t, status, completedAt: status === "Completed" ? new Date().toISOString() : null } : t));
    } catch (e) { setError(errText(e)); throw e; }
  }

  async function createTask(e) {
    e.preventDefault();
    setFormErr("");
    if (!form.title.trim()) { setFormErr("عنوان المهمة مطلوب."); return; }
    if (!form.assignedToUserId) { setFormErr("يرجى اختيار المتدرب."); return; }
    setSaving(true);
    try {
      await api(endpoints.tasks, {
        method: "POST",
        body: JSON.stringify({
          title: form.title.trim(), description: form.description.trim() || null,
          assignedToUserId: Number(form.assignedToUserId), priority: form.priority,
          dueDate: form.dueDate || null, startDate: null, techStack: null, projectId: null,
        }),
      });
      setModal(false);
      setForm((f) => ({ ...f, title: "", description: "" }));
      if (isStaff && String(form.assignedToUserId) !== String(selected)) setSelected(String(form.assignedToUserId));
      else loadTasks();
    } catch (err) { setFormErr(errText(err)); } finally { setSaving(false); }
  }

  const shown = tasks.map((t) => ({ ...t, assigneeName: t.assigneeName || internName }));

  return (
    <div className="stack">
      <PageHead
        kicker="متابعة المتدربين"
        title="المهام"
        sub={isStaff ? "اختر متدربًا لعرض مهامه أو إضافة مهمة جديدة." : "تابع مهامك وحدّث حالتها أولًا بأول."}
        action={isStaff && <button className="btn btn-primary" onClick={() => { setFormErr(""); setModal(true); }}>مهمة جديدة <Plus size={16} /></button>}
      />

      {isStaff && (
        <div className="panel intern-select" style={{ padding: "14px 16px" }}>
          <div className="field">
            <label htmlFor="intern-select">المتدرب</label>
            <div className="select-wrap">
              <select id="intern-select" className="select" value={selected} onChange={(e) => setSelected(e.target.value)}>
                {interns.length === 0 && <option value="">لا يوجد متدربون</option>}
                {interns.map((u) => <option key={u.userId} value={u.userId}>{u.fullName} · {u.fileNo}</option>)}
              </select>
            </div>
          </div>
        </div>
      )}

      {loading && <Loader />}
      {error && <ErrorBox message={error} onRetry={loadTasks} />}
      {!loading && !error && (
        shown.length === 0
          ? <Empty title="لا توجد مهام" text={isStaff ? "لم يتم إسناد أي مهام لهذا المتدرب بعد. أضف مهمة جديدة للبدء." : "لم تُسند إليك أي مهام بعد."} />
          : <div className="task-grid">
              {shown.map((t) => (
                <TaskCard key={t.taskId} task={t} canEdit={!isStaff || true} onSubmitStatus={updateStatus} />
              ))}
            </div>
      )}

      {modal && (
        <Modal title="مهمة جديدة" subtitle="إسناد مهمة جديدة إلى متدرب" onClose={() => setModal(false)}>
          <form className="form-grid" onSubmit={createTask}>
            <div className="field">
              <label>عنوان المهمة</label>
              <input className="input" dir="ltr" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="Task title" autoFocus />
            </div>
            <div className="field">
              <label>الوصف</label>
              <textarea className="textarea" dir="ltr" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} placeholder="Task details..." />
            </div>
            <div className="form-grid two">
              <div className="field">
                <label>المتدرب</label>
                <div className="select-wrap" style={{ width: "100%" }}>
                  <select className="select" style={{ width: "100%", height: 40 }} value={form.assignedToUserId} onChange={(e) => setForm({ ...form, assignedToUserId: e.target.value })}>
                    {interns.map((u) => <option key={u.userId} value={u.userId}>{u.fullName} · {u.fileNo}</option>)}
                  </select>
                </div>
              </div>
              <div className="field">
                <label>الأولوية</label>
                <div className="select-wrap" style={{ width: "100%" }}>
                  <select className="select" style={{ width: "100%", height: 40 }} value={form.priority} onChange={(e) => setForm({ ...form, priority: e.target.value })}>
                    {STATUS_OPTIONS.priority.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                  </select>
                </div>
              </div>
            </div>
            <div className="field">
              <label>تاريخ التسليم</label>
              <input className="input" type="date" dir="ltr" value={form.dueDate} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} />
            </div>
            {formErr && <div className="form-error">{formErr}</div>}
            <div className="form-actions">
              <button type="button" className="btn btn-outline" onClick={() => setModal(false)}>إلغاء</button>
              <button className="btn btn-primary" disabled={saving}>{saving ? <LoaderCircle size={16} className="spin" /> : <Plus size={16} />} إضافة المهمة</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* 4) Tickets (PDF page 5)                                             */
/* ------------------------------------------------------------------ */

export function Tickets({ role, me }) {
  const isStaff = role === "Admin" || role === "Manager";
  const [tickets, setTickets] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [createOpen, setCreateOpen] = useState(false);
  const [form, setForm] = useState({ title: "", description: "", priority: "High", categoryId: "1" });
  const [formErr, setFormErr] = useState("");
  const [saving, setSaving] = useState(false);
  const [detail, setDetail] = useState(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailErr, setDetailErr] = useState("");
  const [reply, setReply] = useState("");
  const [replying, setReplying] = useState(false);
  const [updating, setUpdating] = useState(false);

  const load = useCallback(async () => {
    setLoading(true); setError("");
    try {
      const res = await api(isStaff ? endpoints.tickets : endpoints.ticketsMe);
      const list = asArray(res).slice().sort((a, b) => String(b.createdAt).localeCompare(String(a.createdAt)));
      setTickets(list);
    } catch (e) { setError(errText(e)); } finally { setLoading(false); }
  }, [isStaff]);

  useEffect(() => { load(); }, [load]);

  async function openTicket(t) {
    setDetail({ ...t, comments: [] }); setDetailErr(""); setReply(""); setDetailLoading(true);
    try {
      const d = await api(`/Tickets/${t.ticketId}`);
      const comments = asArray(d.comments).slice().sort((a, b) => String(a.createdAt).localeCompare(String(b.createdAt)));
      setDetail({ ...t, ...d, comments });
    } catch (e) { setDetailErr(errText(e)); } finally { setDetailLoading(false); }
  }

  async function createTicket(e) {
    e.preventDefault(); setFormErr("");
    if (!form.title.trim()) { setFormErr("عنوان التذكرة مطلوب."); return; }
    if (!form.description.trim()) { setFormErr("وصف المشكلة مطلوب."); return; }
    setSaving(true);
    try {
      await api(endpoints.tickets, {
        method: "POST",
        body: JSON.stringify({
          title: form.title.trim(), description: form.description.trim(),
          priority: form.priority, categoryId: Number(form.categoryId) || 1,
        }),
      });
      setCreateOpen(false); setForm({ title: "", description: "", priority: "High", categoryId: "1" });
      await load();
    } catch (e2) { setFormErr(errText(e2)); } finally { setSaving(false); }
  }

  async function sendReply(e) {
    e?.preventDefault?.();
    if (!reply.trim() || !detail) return;
    setReplying(true); setDetailErr("");
    try {
      const c = await api(`/Tickets/${detail.ticketId}/comments`, { method: "POST", body: JSON.stringify({ body: reply.trim() }) });
      const comment = { ...c, userName: c.userName || c.authorName || me?.fullName || "", authorName: c.authorName || me?.fullName || "" };
      setDetail((d) => ({ ...d, comments: [...(d.comments || []), comment] }));
      setReply("");
    } catch (e2) { setDetailErr(errText(e2)); } finally { setReplying(false); }
  }

  async function changeStatus(status) {
    if (!detail) return;
    setUpdating(true); setDetailErr("");
    try {
      await api(`/Tickets/${detail.ticketId}/status`, { method: "PUT", body: JSON.stringify({ status }) });
      setDetail((d) => ({ ...d, status }));
      setTickets((arr) => arr.map((t) => t.ticketId === detail.ticketId ? { ...t, status } : t));
    } catch (e2) { setDetailErr(errText(e2)); } finally { setUpdating(false); }
  }

  const statusNow = detail ? normalizeTicketStatus(detail.status) : "Open";

  return (
    <div className="stack">
      <PageHead
        kicker="الدعم الفني"
        title="التذاكر"
        sub="تابع طلبات الدعم والردود عليها."
        action={<button className="btn btn-primary" onClick={() => { setFormErr(""); setCreateOpen(true); }}>تذكرة جديدة <Plus size={16} /></button>}
      />

      <section className="panel">
        <div className="panel-head">
          <div>
            <span className="eyebrow">{isStaff ? "كل التذاكر" : "تذاكراتي"}</span>
            <h3>طلبات الدعم</h3>
          </div>
          {tickets.length > 0 && <span className="intern-note">{tickets.length} تذكرة</span>}
        </div>

        {loading && <Loader />}
        {error && <ErrorBox message={error} onRetry={load} />}
        {!loading && !error && (tickets.length === 0
          ? <Empty title="لا توجد تذاكر" text="لم يتم إنشاء أي تذاكر دعم حتى الآن." />
          : (
            <div className="ticket-list">
              {tickets.map((t) => (
                <button className="ticket-row" key={t.ticketId} onClick={() => openTicket(t)}>
                  <div className="ticket-main">
                    <strong>{t.title}</strong>
                    <span>
                      <bdi>{ticketDisplay(t)}</bdi><i />
                      <span>{formatDate(t.createdAt)}</span>
                    </span>
                  </div>
                  <Badge value={normalizeTicketStatus(t.status)} />
                  <Badge value={normalizePriority(t.priority)} />
                  <ChevronLeft size={17} className="row-chevron" />
                </button>
              ))}
            </div>
          ))}
      </section>

      {createOpen && (
        <Modal title="تذكرة جديدة" subtitle="أخبر فريق الدعم بمشكلتك وسنعاود التواصل معك." onClose={() => setCreateOpen(false)}>
          <form className="form-grid" onSubmit={createTicket}>
            <div className="field">
              <label>عنوان التذكرة</label>
              <input className="input" dir="ltr" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} placeholder="Ticket title" autoFocus />
            </div>
            <div className="field">
              <label>وصف المشكلة</label>
              <textarea className="textarea" dir="ltr" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} placeholder="Describe the issue..." />
            </div>
            <div className="form-grid two">
              <div className="field">
                <label>الأولوية</label>
                <div className="select-wrap" style={{ width: "100%" }}>
                  <select className="select" style={{ width: "100%", height: 40 }} value={form.priority} onChange={(e) => setForm({ ...form, priority: e.target.value })}>
                    {STATUS_OPTIONS.ticketPriority.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                  </select>
                </div>
              </div>
              <div className="field">
                <label>التصنيف</label>
                <div className="select-wrap" style={{ width: "100%" }}>
                  <select className="select" style={{ width: "100%", height: 40 }} value={form.categoryId} onChange={(e) => setForm({ ...form, categoryId: e.target.value })}>
                    <option value="1">عام</option><option value="2">الحضور</option><option value="3">المهام والمشاريع</option><option value="4">الحساب</option>
                  </select>
                </div>
              </div>
            </div>
            {formErr && <div className="form-error">{formErr}</div>}
            <div className="form-actions">
              <button type="button" className="btn btn-outline" onClick={() => setCreateOpen(false)}>إلغاء</button>
              <button className="btn btn-primary" disabled={saving}>{saving ? <LoaderCircle size={16} className="spin" /> : <Send size={15} />} إرسال التذكرة</button>
            </div>
          </form>
        </Modal>
      )}

      {detail && (
        <Modal
          wide
          title={detail.title}
          subtitle={`${ticketDisplay(detail)} · ${formatDate(detail.createdAt)}`}
          onClose={() => setDetail(null)}
        >
          <div className="detail-meta">
            <span>الحالة: <Badge value={normalizeTicketStatus(detail.status)} /></span>
            <span>الأولوية: <Badge value={normalizePriority(detail.priority)} /></span>
            {detail.categoryName && <span>التصنيف: {detail.categoryName}</span>}
          </div>
          {detail.description && <p className="detail-desc" dir="ltr" style={{ textAlign: "right" }}>{detail.description}</p>}

          {isStaff && (
            <div className="field" style={{ marginBottom: 14, maxWidth: 230 }}>
              <label>تحديث حالة التذكرة</label>
              <div className="select-wrap" style={{ width: "100%" }}>
                <select className="select" style={{ width: "100%", height: 38 }} value={statusNow} disabled={updating} onChange={(e) => changeStatus(e.target.value)}>
                  {STATUS_OPTIONS.ticketStatus.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
                </select>
              </div>
            </div>
          )}

          <h4 style={{ margin: "0 0 8px", fontSize: 13.5 }}>المحادثة</h4>
          {detailLoading && <div className="intern-note">جارٍ تحميل الردود...</div>}
          {detail.comments?.length ? (
            <div className="comments">
              {detail.comments.map((c, i) => (
                <div className={`comment ${String(c.userId) === String(me?.userId) ? "me" : ""}`} key={c.commentId ?? i}>
                  <div className="comment-head">
                    <strong>{c.userName || c.authorName || "مستخدم"}</strong>
                    <time>{relativeTime(c.createdAt)}</time>
                  </div>
                  <p>{c.body}</p>
                </div>
              ))}
            </div>
          ) : (!detailLoading && <p className="intern-note" style={{ marginBottom: 14 }}>لا توجد ردود بعد على هذه التذكرة.</p>)}

          {detailErr && <div className="form-error" style={{ marginBottom: 10 }}>{detailErr}</div>}

          <form className="form-grid" onSubmit={sendReply}>
            <div className="field">
              <label>إضافة رد</label>
              <textarea className="textarea" value={reply} onChange={(e) => setReply(e.target.value)} placeholder="اكتب ردك هنا..." style={{ minHeight: 76 }} />
            </div>
            <div className="form-actions">
              <button type="button" className="btn btn-outline" onClick={() => setDetail(null)}>إغلاق</button>
              <button className="btn btn-primary" disabled={replying || !reply.trim()}>{replying ? <LoaderCircle size={16} className="spin" /> : <Send size={15} />} إرسال الرد</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
}

/* ------------------------------------------------------------------ */
/* 5) Projects / Reviews / Announcements / Notifications / Interns     */
/* ------------------------------------------------------------------ */

export function Projects() {
  const { loading, error, data, reload } = useLoad(() => api(endpoints.projects));
  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;
  const list = asArray(data);
  return (
    <div className="stack">
      <PageHead kicker="متابعة المتدربين" title="المشاريع" sub="المشاريع التدريبية الحالية وسير العمل عليها." />
      {list.length === 0 ? <Empty title="لا توجد مشاريع" text="لم تتم إضافة أي مشاريع بعد." /> : (
        <div className="simple-grid">
          {list.map((p) => (
            <article className="info-card" key={p.projectId}>
              <div className="section-title" style={{ marginBottom: 6 }}>
                <h4 style={{ margin: 0 }}>{p.projectName}</h4>
                <Badge value={p.status} />
              </div>
              <p>{p.description || "لا يوجد وصف للمشروع."}</p>
              <div className="card-meta">
                <span><User size={13} style={{ verticalAlign: "-2px" }} /> {p.managerName || "غير محدد"}</span>
                {(p.startDate || p.endDate) && <span><Calendar size={13} style={{ verticalAlign: "-2px" }} /> {formatDate(p.startDate)} — {formatDate(p.endDate)}</span>}
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function Reviews({ role }) {
  const { loading, error, data, reload } = useLoad(() => api(endpoints.reviews));
  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;
  const list = asArray(data);
  const rated = list.filter((r) => r.rating != null);
  const avg = rated.length ? (rated.reduce((s, r) => s + Number(r.rating), 0) / rated.length).toFixed(1) : "—";
  return (
    <div className="stack">
      <PageHead kicker="متابعة المتدربين" title="التقييمات" sub={role === "Intern" ? "تقييمات مشرفك لأدائك خلال فترة التدريب." : "تقييمات المتدربين وملاحظات المشرفين."} />
      <div className="panel" style={{ display: "flex", alignItems: "center", gap: 14, flexWrap: "wrap" }}>
        <span className="metric-icon tone-gold" style={{ width: 42, height: 42 }}><Star size={20} /></span>
        <div style={{ flex: 1, minWidth: 160 }}>
          <span style={{ fontSize: 11.5, color: "var(--muted)" }}>متوسط التقييم العام</span>
          <strong style={{ display: "block", fontSize: 24, lineHeight: 1.3 }}>{avg} <span style={{ fontSize: 12, color: "var(--muted)", fontWeight: 500 }}>من 5</span></strong>
        </div>
        <span className="intern-note">{list.length} تقييم</span>
      </div>
      {list.length === 0 ? <Empty title="لا توجد تقييمات" text="لم تتم إضافة أي تقييمات بعد." /> : (
        <div className="simple-grid">
          {list.map((r) => (
            <article className="info-card" key={r.reviewId}>
              <div className="section-title" style={{ marginBottom: 6 }}>
                <h4 style={{ margin: 0 }}>{r.featureName || "تقييم"}</h4>
                <Badge value={r.status} />
              </div>
              {r.rating != null && (
                <div style={{ color: "#d2a04f", display: "inline-flex", alignItems: "center", gap: 4, fontSize: 12, fontWeight: 700, marginBottom: 6 }}>
                  <Star size={14} fill="currentColor" /> {Number(r.rating).toFixed(1)} / 5
                </div>
              )}
              <p>{r.feedback || "لا توجد ملاحظات نصية."}</p>
              <div className="card-meta">
                {r.internName && <span><User size={13} style={{ verticalAlign: "-2px" }} /> {r.internName}</span>}
                <span>المقيّم: {r.reviewerName || "—"}</span>
                <span>{formatDate(r.reviewedAt || r.createdAt)}</span>
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function Announcements({ role }) {
  const canManage = role === "Admin" || role === "Manager";
  const { loading, error, data, reload } = useLoad(() => api(endpoints.announcements));
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ title: "", body: "" });
  const [formErr, setFormErr] = useState("");
  const [saving, setSaving] = useState(false);

  async function create(e) {
    e.preventDefault(); setFormErr("");
    if (!form.title.trim() || !form.body.trim()) { setFormErr("العنوان والنص مطلوبان."); return; }
    setSaving(true);
    try {
      await api(endpoints.announcements, { method: "POST", body: JSON.stringify({ title: form.title.trim(), body: form.body.trim(), publishNow: true }) });
      setOpen(false); setForm({ title: "", body: "" }); reload();
    } catch (e2) { setFormErr(errText(e2)); } finally { setSaving(false); }
  }

  const list = asArray(data);
  return (
    <div className="stack">
      <PageHead
        kicker="إدارة التدريب" title="الإعلانات" sub="آخر إعلانات وتنبيهات إدارة التدريب للمتدربين."
        action={canManage && <button className="btn btn-primary" onClick={() => { setFormErr(""); setOpen(true); }}>إعلان جديد <Plus size={16} /></button>}
      />
      {loading && <Loader />}
      {error && <ErrorBox message={error} onRetry={reload} />}
      {!loading && !error && (list.length === 0 ? <Empty title="لا توجد إعلانات" text="لم يتم نشر أي إعلانات حتى الآن." /> : (
        <div className="stack" style={{ gap: 12 }}>
          {list.map((a, i) => (
            <article className="panel ann-row" key={a.announcementId ?? i} style={{ borderBottom: 0 }}>
              <span className="ann-icon"><Megaphone size={17} /></span>
              <div className="ann-main">
                <strong>{a.title}</strong>
                <p>{a.body}</p>
                <span className="intern-note" style={{ fontSize: 10.5 }}>{a.createdBy || a.createdByName || "إدارة التدريب"} · {relativeTime(a.publishedAt || a.createdAt)}</span>
              </div>
            </article>
          ))}
        </div>
      ))}

      {open && (
        <Modal title="إعلان جديد" subtitle="سيظهر الإعلان لجميع المتدربين فور النشر." onClose={() => setOpen(false)}>
          <form className="form-grid" onSubmit={create}>
            <div className="field">
              <label>عنوان الإعلان</label>
              <input className="input" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} autoFocus />
            </div>
            <div className="field">
              <label>نص الإعلان</label>
              <textarea className="textarea" value={form.body} onChange={(e) => setForm({ ...form, body: e.target.value })} />
            </div>
            {formErr && <div className="form-error">{formErr}</div>}
            <div className="form-actions">
              <button type="button" className="btn btn-outline" onClick={() => setOpen(false)}>إلغاء</button>
              <button className="btn btn-primary" disabled={saving}>{saving ? <LoaderCircle size={16} className="spin" /> : <Megaphone size={15} />} نشر الإعلان</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  );
}

export function Notifications() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    setLoading(true); setError("");
    try { setItems(asArray(await api(endpoints.notificationsMe))); }
    catch (e) { setError(errText(e)); } finally { setLoading(false); }
  }, []);
  useEffect(() => { load(); }, [load]);

  async function markRead(n) {
    if (n.isRead) return;
    try {
      await api(`/Notifications/${n.notificationId}/read`, { method: "PUT" });
      setItems((arr) => arr.map((x) => x.notificationId === n.notificationId ? { ...x, isRead: true } : x));
    } catch { /* keep visual state */ }
  }

  const unread = items.filter((n) => !n.isRead).length;
  return (
    <div className="stack">
      <PageHead kicker="حسابي" title="الإشعارات" sub={unread ? `لديك ${unread} إشعارات غير مقروءة.` : "جميع إشعاراتك مقروءة."} />
      <section className="panel">
        {loading && <Loader />}
        {error && <ErrorBox message={error} onRetry={load} />}
        {!loading && !error && (items.length === 0 ? <Empty title="لا توجد إشعارات" text="ستظهر إشعاراتك الجديدة هنا." /> : (
          <div>
            {items.map((n) => (
              <button key={n.notificationId} className="ticket-row" style={{ alignItems: "flex-start", cursor: n.isRead ? "default" : "pointer" }} onClick={() => markRead(n)}>
                <span className={`list-dot ${n.isRead ? "muted" : "green"}`} style={{ marginTop: 8 }} />
                <div className="ticket-main">
                  <strong style={{ direction: "rtl", textAlign: "right", fontFamily: "inherit" }}>{n.title}</strong>
                  <p style={{ margin: "2px 0 0", fontSize: 12, color: "var(--muted)" }}>{n.body || n.message}</p>
                  <span style={{ marginTop: 3 }}><span>{relativeTime(n.createdAt)}</span></span>
                </div>
                {!n.isRead ? <span className="demo-chip">جديد</span> : <CheckCheck size={16} style={{ color: "var(--muted-2)", flex: "0 0 auto", marginTop: 4 }} />}
              </button>
            ))}
          </div>
        ))}
      </section>
    </div>
  );
}

export function Interns() {
  const { loading, error, data, reload } = useLoad(() => api(endpoints.interns));
  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;
  const list = asArray(data);
  return (
    <div className="stack">
      <PageHead kicker="إدارة التدريب" title="المتدربون" sub="قائمة المتدربين المسجلين في برنامج التدريب." />
      <section className="panel">
        {list.length === 0 ? <Empty title="لا يوجد متدربون" text="لم يتم تسجيل أي متدربين بعد." /> : (
          <div className="table-wrap">
            <table className="data">
              <thead><tr><th>المتدرب</th><th>رقم الملف</th><th>البريد الإلكتروني</th><th>الحالة</th></tr></thead>
              <tbody>
                {list.map((u) => (
                  <tr key={u.userId || u.fileNo}>
                    <td><span style={{ display: "inline-flex", alignItems: "center", gap: 8 }}><Avatar name={u.fullName} size={30} /><strong>{u.fullName}</strong></span></td>
                    <td className="num"><bdi>{u.fileNo || "—"}</bdi></td>
                    <td dir="ltr" style={{ textAlign: "right" }}>{u.email || "—"}</td>
                    <td><Badge value={u.isActive ? "active" : "inactive"} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}

export function System() {
  const { loading, error, data, reload } = useLoad(() => api("/User"));
  if (loading) return <Loader />;
  if (error) return <ErrorBox message={error} onRetry={reload} />;
  const list = asArray(data);
  return (
    <div className="stack">
      <PageHead kicker="إدارة النظام" title="المستخدمون والأدوار" sub="حسابات المستخدمين وصلاحياتهم في البوابة." />
      <section className="panel">
        {list.length === 0 ? <Empty title="لا يوجد مستخدمون" text="لم يتم العثور على حسابات." /> : (
          <div className="table-wrap">
            <table className="data">
              <thead><tr><th>المستخدم</th><th>رقم الملف</th><th>البريد الإلكتروني</th><th>الدور</th><th>الحالة</th></tr></thead>
              <tbody>
                {list.map((u) => (
                  <tr key={u.userId}>
                    <td><span style={{ display: "inline-flex", alignItems: "center", gap: 8 }}><Avatar name={u.fullName} size={30} /><strong>{u.fullName}</strong></span></td>
                    <td className="num"><bdi>{u.fileNo || "—"}</bdi></td>
                    <td dir="ltr" style={{ textAlign: "right" }}>{u.email}</td>
                    <td><Badge value={u.isActive ? "active" : "inactive"}>{u.roleLabel || (String(u.fileNo) === "90001" ? "مشرف" : "متدرب")}</Badge></td>
                    <td><Badge value={u.isActive ? "active" : "inactive"} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
