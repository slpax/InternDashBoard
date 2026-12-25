const MONTHS = ["يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"];
const DAYS = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];

function parts(value) {
  if (!value) return null;
  if (typeof value === "string") {
    const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
    if (m) {
      const y = +m[1], mo = +m[2], d = +m[3];
      return { y, mo, d, date: new Date(Date.UTC(y, mo - 1, d)), time: value.length >= 16 && value[10] === "T" ? value.slice(11, 16) : null };
    }
  }
  const dt = new Date(value);
  if (Number.isNaN(dt.getTime())) return null;
  return { y: dt.getFullYear(), mo: dt.getMonth() + 1, d: dt.getDate(), date: dt, time: null };
}

/** 20 أغسطس 2026 */
export function formatDate(value) {
  const p = parts(value);
  if (!p) return "—";
  return `${p.d} ${MONTHS[p.mo - 1]} ${p.y}`;
}

/** الخميس */
export function dayName(value) {
  const p = parts(value);
  if (!p) return "—";
  return DAYS[p.date.getUTCDay()];
}

/** 08:24 */
export function formatTime(value) {
  if (typeof value === "string" && /^\d{1,2}:\d{2}/.test(value)) {
    const [h, m] = value.split(":");
    return `${h.padStart(2, "0")}:${m}`;
  }
  const p = parts(value);
  if (!p) return "—";
  if (p.time) return p.time;
  const dt = p.date;
  return `${String(dt.getHours()).padStart(2, "0")}:${String(dt.getMinutes()).padStart(2, "0")}`;
}

/** 20/08/2026 */
export function formatShort(value) {
  const p = parts(value);
  if (!p) return "";
  return `${String(p.d).padStart(2, "0")}/${String(p.mo).padStart(2, "0")}/${p.y}`;
}

export function relativeTime(value) {
  const p = parts(value);
  if (!p) return "";
  const diff = Math.max(0, Date.now() - p.date.getTime());
  const mins = Math.floor(diff / 60000);
  if (mins < 1) return "الآن";
  if (mins < 60) return mins === 1 ? "منذ دقيقة" : mins === 2 ? "منذ دقيقتين" : `منذ ${mins} دقائق`;
  const hours = Math.floor(mins / 60);
  if (hours < 24) return hours === 1 ? "منذ ساعة" : hours === 2 ? "منذ ساعتين" : `منذ ${hours} ساعات`;
  const days = Math.floor(hours / 24);
  if (days === 1) return "أمس";
  if (days === 2) return "منذ يومين";
  if (days < 30) return `منذ ${days} أيام`;
  return formatDate(value);
}

export function num(value, maxDigits = 2) {
  const n = Number(value);
  if (!Number.isFinite(n)) return "0";
  return n.toLocaleString("en-US", { maximumFractionDigits: maxDigits, minimumFractionDigits: 0 });
}

const STATUS = {
  present: ["حاضر", "ok"], "حاضر": ["حاضر", "ok"],
  late: ["متأخر", "warn"], "متأخر": ["متأخر", "warn"], "متاخر": ["متأخر", "warn"],
  absent: ["غائب", "danger"], "غائب": ["غائب", "danger"],
  excused: ["بعذر", "neutral"], "بعذر": ["بعذر", "neutral"], "إجازة": ["إجازة", "neutral"], "اجازة": ["إجازة", "neutral"],
  open: ["مفتوحة", "neutral"], "مفتوحة": ["مفتوحة", "neutral"],
  inprogress: ["قيد المعالجة", "warn"], "قيد المعالجة": ["قيد المعالجة", "warn"],
  pending: ["قيد الانتظار", "neutral"], "قيد الانتظار": ["قيد الانتظار", "neutral"],
  completed: ["مكتملة", "ok"], "مكتملة": ["مكتملة", "ok"], "مكتمل": ["مكتمل", "ok"],
  reviewed: ["مكتملة", "ok"], "reviewed": ["مكتملة", "ok"], "in review": ["قيد المراجعة", "warn"],
  "not started": ["قيد الانتظار", "neutral"], notstarted: ["قيد الانتظار", "neutral"],
  "in progress": ["قيد التنفيذ", "warn"], todo: ["قيد الانتظار", "neutral"],
  urgent: ["عاجلة", "danger"], resolved: ["محلولة", "ok"],
  oncampus: ["المقر الرئيسي", "neutral"], "onsite": ["المقر الرئيسي", "neutral"], online: ["عن بُعد", "neutral"],
  closed: ["مغلقة", "ok"], "مغلقة": ["مغلقة", "ok"], resolved: ["محلولة", "ok"],
  active: ["نشط", "ok"], inactive: ["غير نشط", "neutral"],
  high: ["عالية", "danger"], "عالية": ["عالية", "danger"],
  medium: ["متوسطة", "warn"], "متوسطة": ["متوسطة", "warn"],
  low: ["منخفضة", "ok"], "منخفضة": ["منخفضة", "ok"],
  ontime: ["في الموعد", "ok"], "في الموعد": ["في الموعد", "ok"],
};

export function statusInfo(value) {
  const key = String(value ?? "").trim().toLowerCase().replace(/[\s_-]/g, "");
  return STATUS[key] || [String(value ?? "—"), "neutral"];
}

/** Normalised backend status values (for selects / API payloads). */
export const STATUS_OPTIONS = {
  task: [
    { value: "Not Started", label: "قيد الانتظار" },
    { value: "In Progress", label: "قيد التنفيذ" },
    { value: "Completed", label: "مكتملة" },
  ],
  priority: [
    { value: "High", label: "عالية" },
    { value: "Medium", label: "متوسطة" },
    { value: "Low", label: "منخفضة" },
  ],
  ticketStatus: [
    { value: "Open", label: "مفتوحة" },
    { value: "In Progress", label: "قيد المعالجة" },
    { value: "Resolved", label: "محلولة" },
    { value: "Closed", label: "مغلقة" },
  ],
  ticketPriority: [
    { value: "High", label: "عالية" },
    { value: "Medium", label: "متوسطة" },
    { value: "Low", label: "منخفضة" },
  ],
};

export function normalizeTaskStatus(value) {
  const k = String(value ?? "").toLowerCase().replace(/[\s_-]/g, "");
  if (["completed", "done", "مكتملة", "مكتمل"].includes(k)) return "Completed";
  if (["inprogress", "قيدالتنفيذ"].includes(k)) return "In Progress";
  if (["blocked", "متعطلة"].includes(k)) return "Blocked";
  return "Not Started";
}
export function normalizePriority(value) {
  const k = String(value ?? "").toLowerCase().replace(/[\s_-]/g, "");
  if (["high", "عالية", "urgent", "critical"].includes(k)) return "High";
  if (["low", "منخفضة"].includes(k)) return "Low";
  return "Medium";
}
export function normalizeTicketStatus(value) {
  const k = String(value ?? "").toLowerCase().replace(/[\s_-]/g, "");
  if (["closed", "مغلقة"].includes(k)) return "Closed";
  if (["resolved", "محلولة"].includes(k)) return "Resolved";
  if (["inprogress", "قيدالمعالجة", "pending"].includes(k)) return "In Progress";
  return "Open";
}
