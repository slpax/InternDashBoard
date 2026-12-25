// Local demo backend. Used automatically when the real ASP.NET API is unreachable
// (for example on the static GitHub Pages preview) or when VITE_DEMO_MODE=true.
// It mirrors the JSON shapes of the real API so the UI code is identical in both modes.

const KEY = "kfmc_demo_state_v1";

const DEMO_USERS = [
  {
    userId: 1, fileNo: "13466", fullName: "مالك", email: "malik@kfmc.local",
    phone: "0590851169", isActive: true, roles: ["Intern"], roleLabel: "متدرب",
    password: "12345678", jobTitle: "متدرب تطوير برمجيات",
  },
  {
    userId: 2, fileNo: "90001", fullName: "مدير التدريب", email: "admin@kfmc.local",
    phone: "0500000001", isActive: true, roles: ["Admin"], roleLabel: "مشرف",
    password: "12345678", jobTitle: "مدير إدارة التدريب",
  },
];

const ATTENDANCE_DAYS = [
  ["2026-08-20", "OnSite", "08:24", "16:06", 7.7, "Late"],
  ["2026-08-19", "Online", "07:55", "15:31", 7.6, "Present"],
  ["2026-08-18", "OnSite", "08:00", "15:30", 7.5, "Present"],
  ["2026-08-17", "OnSite", "07:57", "15:27", 7.5, "Present"],
  ["2026-08-16", "OnSite", "08:00", "15:42", 7.7, "Present"],
  ["2026-08-13", "Online", "08:18", "15:24", 7.1, "Late"],
  ["2026-08-12", "OnSite", "08:00", "15:00", 7.0, "Present"],
  ["2026-08-11", "Online", "07:53", null, null, "Present"],
  ["2026-08-10", "OnSite", "07:58", "14:52", 6.9, "Present"],
  ["2026-08-09", "OnSite", "08:00", "15:00", 7.0, "Present"],
  ["2026-08-06", "OnSite", "08:12", null, null, "Late"],
  ["2026-08-05", "Online", "07:56", null, null, "Present"],
  ["2026-08-04", "OnSite", "07:54", "13:54", 6.0, "Present"],
  ["2026-08-03", "OnSite", "08:16", null, null, "Late"],
  ["2026-08-02", "Online", "08:00", null, null, "Present"],
  ["2026-07-30", "OnSite", "08:20", "16:20", 8.0, "Late"],
].map(([date, type, ci, co, hours, status], i) => ({
  recordId: i + 1,
  date,
  attendanceType: type,
  checkInTime: ci ? `${date}T${ci}:00` : null,
  checkOutTime: co ? `${date}T${co}:00` : null,
  hours,
  status,
}));

const WEEKLY = [
  { weekStart: "2026-06-28", label: "28 يونيو", totalHours: 31.0 },
  { weekStart: "2026-07-05", label: "5 يوليو", totalHours: 39.2 },
  { weekStart: "2026-07-12", label: "12 يوليو", totalHours: 28.0 },
  { weekStart: "2026-07-19", label: "19 يوليو", totalHours: 24.0 },
  { weekStart: "2026-07-26", label: "26 يوليو", totalHours: 16.0 },
  { weekStart: "2026-08-02", label: "2 أغسطس", totalHours: 4.8 },
  { weekStart: "2026-08-09", label: "9 أغسطس", totalHours: 27.2 },
  { weekStart: "2026-08-16", label: "16 أغسطس", totalHours: 39.33 },
];

function seed() {
  return {
    sessionUserId: null,
    users: DEMO_USERS,
    tasks: [
      {
        taskId: 1, title: "Build the training portal homepage",
        description: "Include links to attendance, tasks and projects.",
        priority: "High", status: "In Progress", dueDate: "2026-08-20",
        assignedToUserId: 1, assigneeUserId: 1, assigneeName: "مالك", projectId: 1,
        projectName: "بوابة التدريب", createdByUserId: 2, createdAt: "2026-08-17T09:00:00",
      },
      {
        taskId: 2, title: "Document the attendance export flow",
        description: "Write a short guide for managers exporting the Excel report.",
        priority: "Medium", status: "Completed", dueDate: "2026-08-12",
        assignedToUserId: 1, assigneeUserId: 1, assigneeName: "مالك", projectId: 1,
        projectName: "بوابة التدريب", createdByUserId: 2, createdAt: "2026-08-05T09:00:00",
      },
    ],
    projects: [
      { projectId: 1, projectName: "بوابة التدريب", description: "منصة موحدة لمتابعة حضور ومهام ومشاريع المتدربين.", status: "Active", startDate: "2026-06-28", endDate: "2026-08-20", managerName: "مدير التدريب" },
      { projectId: 2, projectName: "لوحة تقارير الحضور", description: "تقارير أسبوعية ومؤشرات أداء لإدارة التدريب.", status: "Active", startDate: "2026-07-12", endDate: "2026-08-20", managerName: "مدير التدريب" },
    ],
    reviews: [
      { reviewId: 1, featureName: "تقييم الأسبوع الأول", feedback: "التزام ممتاز بمواعيد الحضور وسرعة في التعلم.", rating: 4.5, reviewerName: "مدير التدريب", createdAt: "2026-07-09T10:00:00", status: "Reviewed" },
      { reviewId: 2, featureName: "تقييم الأسبوع الثاني", feedback: "تنفيذ جيد للمهام المطلوبة مع ملاحظات بسيطة على التوثيق.", rating: 4.5, reviewerName: "مدير التدريب", createdAt: "2026-07-16T10:00:00", status: "Reviewed" },
      { reviewId: 3, featureName: "تقييم الأسبوع الثالث", feedback: "تحسن واضح في تنظيم الكود والتعامل مع المهام.", rating: 5, reviewerName: "مدير التدريب", createdAt: "2026-07-23T10:00:00", status: "Reviewed" },
      { reviewId: 4, featureName: "تقييم الأسبوع الرابع", feedback: "أداء متوازن والتزام كامل بالمهام المسندة.", rating: 5, reviewerName: "مدير التدريب", createdAt: "2026-07-30T10:00:00", status: "Reviewed" },
      { reviewId: 5, featureName: "تقييم الأسبوع الخامس", feedback: "انضباط عالٍ في الحضور والتسليم في الوقت المحدد.", rating: 5, reviewerName: "مدير التدريب", createdAt: "2026-08-06T10:00:00", status: "Reviewed" },
    ],
    announcements: [
      { announcementId: 4, title: "Daily team meeting", body: "We'll meet at 9:00 AM in room 204.", createdAt: new Date(Date.now() - 10 * 60000).toISOString(), createdBy: "إدارة التدريب", isPublished: true },
      { announcementId: 3, title: "Project review", body: "Today's review has moved to 1:00 PM.", createdAt: new Date(Date.now() - 2 * 3600000).toISOString(), createdBy: "إدارة التدريب", isPublished: true },
      { announcementId: 2, title: "Training log reminder", body: "Please upload your signed log by Thursday.", createdAt: new Date(Date.now() - 26 * 3600000).toISOString(), createdBy: "إدارة التدريب", isPublished: true },
      { announcementId: 1, title: "Weekly reports", body: "Starting next week, reports are due on Tuesday.", createdAt: new Date(Date.now() - 3 * 86400000).toISOString(), createdBy: "إدارة التدريب", isPublished: true },
    ],
    notifications: [
      { notificationId: 4, userId: 1, title: "مهمة جديدة", body: "أُسندت إليك مهمة تصميم الصفحة الرئيسية.", message: "أُسندت إليك مهمة تصميم الصفحة الرئيسية.", createdAt: new Date(Date.now() - 35 * 60000).toISOString(), isRead: false },
      { notificationId: 3, userId: 1, title: "رد على تذكرتك", body: "أضاف فريق الدعم ردًا على التذكرة رقم 1041.", message: "أضاف فريق الدعم ردًا على التذكرة رقم 1041.", createdAt: new Date(Date.now() - 3 * 3600000).toISOString(), isRead: false },
      { notificationId: 2, userId: 1, title: "تقييم جديد", body: "أضاف مشرفك تقييم الأسبوع الماضي.", message: "أضاف مشرفك تقييم الأسبوع الماضي.", createdAt: new Date(Date.now() - 26 * 3600000).toISOString(), isRead: true },
      { notificationId: 1, userId: 1, title: "تحديث الحضور", body: "سجّل وقت انصرافك ليوم الأربعاء.", message: "سجّل وقت انصرافك ليوم الأربعاء.", createdAt: new Date(Date.now() - 50 * 3600000).toISOString(), isRead: true },
    ],
    tickets: [
      { ticketId: 1047, ticketNumber: "1047", title: "Signature needed on my attendance sheet", description: "I need my attendance sheet signed by my supervisor for this week.", priority: "High", status: "Open", createdAt: "2026-08-20T10:00:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1046, ticketNumber: "1046", title: "Approval for this week's training log", description: "Please review and approve the training log I uploaded for this week.", priority: "High", status: "Open", createdAt: "2026-08-20T09:00:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1045, ticketNumber: "1045", title: "Missing attachment in my evaluation", description: "The evaluation attachment is missing from my account page.", priority: "High", status: "Open", createdAt: "2026-08-19T11:00:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1044, ticketNumber: "1044", title: "Please sign my training completion form", description: "I need the training completion form signed before Thursday.", priority: "High", status: "Open", createdAt: "2026-08-19T09:30:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1043, ticketNumber: "1043", title: "Unable to upload my report", description: "The upload button shows an error whenever I try to attach my weekly report.", priority: "High", status: "Open", createdAt: "2026-08-18T12:00:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1042, ticketNumber: "1042", title: "Trouble signing in to the training portal", description: "I was signed out several times while working on my tasks.", priority: "High", status: "Open", createdAt: "2026-08-18T09:00:00", createdByUserId: 1, requesterName: "مالك" },
      { ticketId: 1041, ticketNumber: "1041", title: "Cannot access project files", description: "The project files page shows an empty list for my account.", priority: "Medium", status: "In Progress", createdAt: "2026-08-17T10:00:00", createdByUserId: 1, requesterName: "مالك" },
    ],
    ticketComments: {
      1041: [
        { commentId: 1, ticketId: 1041, authorName: "فريق الدعم", authorUserId: 2, body: "تم استلام طلبك وجارٍ التحقق من صلاحيات الملفات.", createdAt: "2026-08-17T12:30:00" },
        { commentId: 2, ticketId: 1041, authorName: "مالك", authorUserId: 1, body: "شكرًا لكم، ما زلت لا أرى الملفات.", createdAt: "2026-08-18T09:15:00" },
      ],
    },
    nextTicketId: 1048,
    nextTaskId: 3,
    nextCommentId: 3,
  };
}

function load() {
  try {
    const raw = localStorage.getItem(KEY);
    if (raw) {
      const parsed = JSON.parse(raw);
      if (parsed && parsed.users) return parsed;
    }
  } catch { /* ignore corrupted storage */ }
  const s = seed();
  save(s);
  return s;
}

function save(state) {
  try { localStorage.setItem(KEY, JSON.stringify(state)); } catch { /* ignore quota */ }
}

export function resetDemo() {
  try { localStorage.removeItem(KEY); } catch { /* ignore */ }
}

const wait = (value) => new Promise((resolve) => setTimeout(() => resolve(value), 180));
class DemoError extends Error { constructor(message, status = 400) { super(message); this.status = status; } }

function currentUser(state) {
  return state.users.find((u) => u.userId === state.sessionUserId) || null;
}

function publicUser(u) {
  if (!u) return null;
  return {
    userId: u.userId, fileNo: u.fileNo, fullName: u.fullName, email: u.email,
    phone: u.phone, roles: u.roles, roleLabel: u.roleLabel, jobTitle: u.jobTitle,
  };
}

const normEmail = (s) => String(s || "").trim().toLowerCase();
const dayDiff = (d) => Math.max(0, Math.floor((Date.now() - new Date(d).getTime()) / 86400000));

function buildDays(state) {
  const user = state.users.find((u) => u.fileNo === "13466");
  return ATTENDANCE_DAYS.map((d) => ({ ...d, userId: user?.userId || 1 }));
}

function fullReport(state, fileNo, fromDate, toDate) {
  const intern = state.users.find((u) => u.fileNo === fileNo && u.roles.includes("Intern") && u.isActive);
  if (!intern) throw new DemoError("No active intern matches this File Number.", 404);
  let days = buildDays(state);
  if (fromDate) days = days.filter((d) => d.date >= fromDate);
  if (toDate) days = days.filter((d) => d.date <= toDate);
  const isFullRange = (!fromDate || fromDate <= "2026-06-28") && (!toDate || toDate >= "2026-08-20");
  const toDto = (d) => ({
    date: d.date, dayName: d.date, attendanceType: d.attendanceType,
    checkInTime: d.checkInTime, checkOutTime: d.checkOutTime, status: d.status, hours: d.hours,
  });
  if (isFullRange) {
    return {
      fileNo: intern.fileNo, fullName: intern.fullName,
      weekStart: "2026-06-28", weekEnd: "2026-08-20", periodStart: "2026-06-28", periodEnd: "2026-08-20",
      isAllHistory: !fromDate && !toDate,
      present: 30, late: 10, absent: 0, excused: 0,
      totalHours: 209.53, averageHoursPerWorkedDay: 7.23, averageHoursPerWeek: 26.19,
      attendancePercentage: 100, workDays: 40,
      days: days.map(toDto), weeklyProgress: WEEKLY,
    };
  }
  const present = days.filter((d) => d.status === "Present").length;
  const late = days.filter((d) => d.status === "Late").length;
  const absent = days.filter((d) => d.status === "Absent").length;
  const excused = days.filter((d) => d.status === "Excused").length;
  const totalHours = Math.round(days.reduce((s, d) => s + (d.hours || 0), 0) * 100) / 100;
  const worked = days.filter((d) => d.hours > 0).length;
  const counted = present + late + absent + excused;
  return {
    fileNo: intern.fileNo, fullName: intern.fullName,
    weekStart: fromDate || "2026-06-28", weekEnd: toDate || "2026-08-20",
    periodStart: fromDate || "2026-06-28", periodEnd: toDate || "2026-08-20",
    isAllHistory: false, present, late, absent, excused, totalHours,
    averageHoursPerWorkedDay: worked ? Math.round((totalHours / worked) * 100) / 100 : 0,
    averageHoursPerWeek: 0,
    attendancePercentage: counted ? Math.round(((present + late) * 10000) / counted) / 100 : 0,
    workDays: counted, days: days.map(toDto), weeklyProgress: [],
  };
}

function computeStats(state) {
  const tasks = state.tasks.filter((t) => t.assigneeUserId === 1);
  const activeTasks = tasks.filter((t) => t.status !== "Completed").length;
  const activeProjects = state.projects.filter((p) => p.status === "Active").length;
  const reviews = state.reviews.filter((r) => r.status === "Completed").length;
  return { activeTasks, activeProjects, attendanceDays: 44, reviews };
}

export async function demoRequest(path, options = {}) {
  const method = (options.method || "GET").toUpperCase();
  const state = load();
  const rawSeg = path.replace(/^\/+/, "").split("?")[0].split("/").filter(Boolean);
  const seg = rawSeg[0] === "api" ? rawSeg.slice(1) : rawSeg;
  const body = options.body ? JSON.parse(options.body) : {};
  const [action, id, sub] = seg;

  const need = () => {
    const u = currentUser(state);
    if (!u) throw new DemoError("انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى.", 401);
    return u;
  };
  const seen = () => { state.lastSeen = new Date().toISOString(); };

  // ---------- Auth ----------
  if (action === "Auth" && id === "login" && method === "POST") {
    const fileNo = String(body.fileNo || "").trim();
    const email = normEmail(body.email);
    const password = String(body.password || "");
    if ((!fileNo && !email) || !password) throw new DemoError("رقم الملف وكلمة المرور مطلوبان.");
    const user = state.users.find((u) => (fileNo ? u.fileNo === fileNo : normEmail(u.email) === email));
    if (!user) throw new DemoError("رقم الملف غير مسجل. يمكنك إنشاء حساب متدرب جديد.", 401);
    if (!user.isActive) throw new DemoError("هذا الحساب غير مفعّل.", 403);
    state.sessionUserId = user.userId;
    save(state);
    return wait({ ...publicUser(user), fileNo: user.fileNo, fullName: user.fullName, email: user.email, roles: user.roles, permissions: [] });
  }
  if (action === "Auth" && id === "me" && method === "GET") {
    const u = need();
    return wait({ ...publicUser(u), fileNo: u.fileNo, fullName: u.fullName, email: u.email, roles: u.roles, permissions: [] });
  }
  if (action === "Auth" && id === "logout" && method === "POST") {
    state.sessionUserId = null; save(state);
    return wait({ message: "Logged out" });
  }

  // ---------- Registration ----------
  if (action === "Registration" && id === "check-fileno" && method === "POST") {
    const fileNo = String(body.fileNo || "").trim();
    if (!/^\d{3,20}$/.test(fileNo)) throw new DemoError("رقم الملف يجب أن يحتوي على أرقام فقط.");
    const existing = state.users.find((u) => u.fileNo === fileNo);
    if (existing) {
      return wait({ eligible: true, alreadyRegistered: true, fullName: existing.fullName, message: "رقم الملف مسجل مسبقًا. أدخل كلمة المرور للمتابعة." });
    }
    return wait({ eligible: true, alreadyRegistered: false, message: "رقم الملف مؤهل للتسجيل." });
  }
  if (action === "Registration" && id === "register" && method === "POST") {
    const fileNo = String(body.fileNo || "").trim();
    if (!/^\d{3,20}$/.test(fileNo)) throw new DemoError("رقم الملف غير صالح.");
    if (state.users.some((u) => u.fileNo === fileNo)) throw new DemoError("رقم الملف مسجل مسبقًا.");
    if (!body.fullName || !body.email || !body.password || String(body.password).length < 8) {
      throw new DemoError("يرجى تعبئة جميع الحقول المطلوبة (كلمة المرور 8 أحرف على الأقل).");
    }
    const u = {
      userId: Math.max(...state.users.map((x) => x.userId)) + 1, fileNo,
      fullName: String(body.fullName).trim(), email: String(body.email).trim(),
      phone: body.phone || "", isActive: true, roles: ["Intern"], roleLabel: "متدرب",
      password: String(body.password), jobTitle: "متدرب",
    };
    state.users.push(u); save(state);
    return wait(publicUser(u));
  }

  // ---------- Attendance (intern) ----------
  if (action === "Attendance" && id === "me" && method === "GET") {
    const u = need();
    const days = buildDays(state).filter((d) => d.userId === u.userId).map((d) => ({
      fileNo: u.fileNo, date: d.date, attendanceType: d.attendanceType,
      checkInTime: d.checkInTime, checkOutTime: d.checkOutTime, status: d.status, hours: d.hours,
    }));
    return wait(days);
  }
  if (action === "Attendance" && id === "manager" && (sub === "intern-progress" || sub === "intern-report") && method === "POST") {
    const u = need();
    if (!u.roles.some((r) => r === "Admin" || r === "Manager")) throw new DemoError("ليس لديك صلاحية لعرض تقارير المتدربين.", 403);
    return wait(fullReport(state, String(body.fileNo || "").trim(), body.fromDate || null, body.toDate || null));
  }
  if (action === "Attendance" && id === "manager" && sub === "export-excel" && method === "POST") {
    need();
    const report = fullReport(state, String(body.fileNo || "").trim(), body.fromDate || null, body.toDate || null);
    return wait({ __file: true, csv: reportToCsv(report), fileName: `attendance-${report.fileNo}.csv` });
  }

  // ---------- Interns ----------
  if (action === "Intern" && (id === "list" || !id) && method === "GET") {
    return wait(state.users.filter((u) => u.roles.includes("Intern")).map((u) => ({
      userId: u.userId, fileNo: u.fileNo, fullName: u.fullName, email: u.email, phone: u.phone,
      jobTitle: u.jobTitle, isActive: u.isActive, roleLabel: u.roleLabel,
    })));
  }

  // ---------- Tasks ----------
  if (action === "Tasks" && id === "me" && method === "GET") {
    const u = need();
    const rows = u.roles.includes("Intern") ? state.tasks.filter((t) => t.assigneeUserId === u.userId) : state.tasks;
    return wait(rows.map((t) => ({ ...t })));
  }
  if (action === "Tasks" && !id && method === "GET") {
    need();
    return wait(state.tasks.map((t) => ({ ...t })));
  }
  if (action === "Tasks" && id === "intern" && sub && method === "GET") {
    need();
    return wait(state.tasks.filter((t) => String(t.assignedToUserId) === String(sub)).map((t) => ({ ...t })));
  }
  if (action === "Tasks" && !id && method === "POST") {
    const u = need();
    const targetId = body.assignedToUserId ?? body.assigneeUserId;
    if (!body.title || !targetId) throw new DemoError("عنوان المهمة والمتدرب المعني مطلوبان.");
    const assignee = state.users.find((x) => String(x.userId) === String(targetId));
    if (!assignee) throw new DemoError("المتدرب المحدد غير موجود.");
    const project = state.projects.find((p) => String(p.projectId) === String(body.projectId));
    const task = {
      taskId: state.nextTaskId++, title: String(body.title).trim(), description: body.description || "",
      priority: body.priority || "Medium", status: "Not Started", dueDate: body.dueDate || new Date().toISOString().slice(0, 10),
      assignedToUserId: assignee.userId, assigneeUserId: assignee.userId, assigneeName: assignee.fullName,
      projectId: project?.projectId || null, projectName: project?.projectName || null,
      createdByUserId: u.userId, createdAt: new Date().toISOString(),
    };
    state.tasks.unshift(task);
    state.notifications.unshift({
      notificationId: Date.now(), userId: assignee.userId, title: "مهمة جديدة",
      message: `أُسندت إليك مهمة ${task.title}.`, createdAt: new Date().toISOString(), isRead: false,
    });
    save(state);
    return wait(task);
  }
  if (action === "Tasks" && id && (sub === "status" || !sub) && (method === "PUT" || method === "PATCH")) {
    need();
    const task = state.tasks.find((t) => String(t.taskId) === String(id));
    if (!task) throw new DemoError("المهمة غير موجودة.", 404);
    if (body.status) task.status = body.status;
    if (body.priority) task.priority = body.priority;
    if (body.title) task.title = body.title;
    if (body.description !== undefined) task.description = body.description;
    if (body.dueDate) task.dueDate = body.dueDate;
    save(state);
    return wait(task);
  }

  // ---------- Projects ----------
  if (action === "Projects" && !id && method === "GET") {
    need();
    return wait(state.projects.map((p) => ({ ...p })));
  }

  // ---------- Reviews ----------
  if (action === "Reviews" && ((id === "me") || (!id && method === "GET")) && method === "GET") {
    need();
    return wait(state.reviews.map((r) => ({ ...r })));
  }

  // ---------- Announcements ----------
  if (action === "Announcements" && !id && method === "GET") {
    need();
    return wait(state.announcements.filter((a) => a.isPublished).map((a) => ({ ...a })));
  }
  if (action === "Announcements" && !id && method === "POST") {
    const u = need();
    if (!u.roles.includes("Admin") && !u.roles.includes("Manager")) throw new DemoError("ليس لديك صلاحية.", 403);
    if (!body.title) throw new DemoError("عنوان الإعلان مطلوب.");
    const a = {
      announcementId: Math.max(0, ...state.announcements.map((x) => x.announcementId)) + 1,
      title: body.title, body: body.body || "", createdAt: new Date().toISOString(),
      createdBy: u.fullName, isPublished: true,
    };
    state.announcements.unshift(a); save(state);
    if (body.publishNow) {
      state.users.filter((x) => x.isActive).forEach((x) => {
        state.notifications.unshift({
          notificationId: Date.now() + x.userId, userId: x.userId, title: a.title, body: a.body,
          message: a.body, createdAt: a.createdAt, isRead: false,
        });
      });
      save(state);
    }
    return wait(a);
  }

  // ---------- Notifications ----------
  if (action === "Notifications" && id === "me" && method === "GET") {
    const u = need();
    return wait(state.notifications.filter((n) => n.userId === u.userId).map((n) => ({ ...n })));
  }
  if (action === "Notifications" && id && sub === "read" && (method === "PUT" || method === "PATCH")) {
    const u = need();
    const n = state.notifications.find((x) => String(x.notificationId) === String(id) && x.userId === u.userId);
    if (!n) throw new DemoError("الإشعار غير موجود.", 404);
    n.isRead = true; n.readAt = new Date().toISOString(); save(state);
    return wait({ notificationId: n.notificationId, readAt: n.readAt, isRead: true });
  }

  // ---------- Users (demo admin list) ----------
  if (action === "User" && !id && method === "GET") {
    need();
    return wait(state.users.map((u) => ({
      userId: u.userId, fileNo: u.fileNo, fullName: u.fullName, email: u.email,
      isActive: u.isActive, phone: u.phone, roleLabel: u.roleLabel,
    })));
  }

  // ---------- Tickets ----------
  if (action === "Tickets" && id === "me" && method === "GET") {
    const u = need();
    return wait(state.tickets.filter((t) => t.createdByUserId === u.userId).map((t) => ({ ...t })));
  }
  if (action === "Tickets" && !id && method === "GET") {
    need();
    return wait(state.tickets.map((t) => ({ ...t })));
  }
  if (action === "Tickets" && !id && method === "POST") {
    const u = need();
    if (!body.title) throw new DemoError("عنوان التذكرة مطلوب.");
    const t = {
      ticketId: state.nextTicketId++, title: String(body.title).trim(), description: body.description || "",
      priority: body.priority || "Medium", status: "Open", createdAt: new Date().toISOString(),
      createdByUserId: u.userId, requesterName: u.fullName,
    };
    state.tickets.unshift(t);
    state.ticketComments[t.ticketId] = [];
    save(state);
    return wait(t);
  }
  if (action === "Tickets" && id && !sub && method === "GET") {
    need();
    const t = state.tickets.find((x) => String(x.ticketId) === String(id));
    if (!t) throw new DemoError("التذكرة غير موجودة.", 404);
    return wait({ ...t, comments: state.ticketComments[t.ticketId] || [] });
  }
  if (action === "Tickets" && id && sub === "comments" && method === "POST") {
    const u = need();
    const t = state.tickets.find((x) => String(x.ticketId) === String(id));
    if (!t) throw new DemoError("التذكرة غير موجودة.", 404);
    if (!body.body && !body.message && !body.comment) throw new DemoError("نص الرد مطلوب.");
    const c = {
      commentId: state.nextCommentId++, ticketId: t.ticketId, authorName: u.fullName,
      authorUserId: u.userId, body: body.body || body.message || body.comment, createdAt: new Date().toISOString(),
    };
    (state.ticketComments[t.ticketId] ||= []).push(c);
    save(state);
    return wait(c);
  }
  if (action === "Tickets" && id && sub === "status" && (method === "PUT" || method === "PATCH")) {
    need();
    const t = state.tickets.find((x) => String(x.ticketId) === String(id));
    if (!t) throw new DemoError("التذكرة غير موجودة.", 404);
    t.status = body.status || t.status;
    save(state);
    return wait(t);
  }

  // ---------- Dashboard helper (demo only) ----------
  if (action === "Dashboard" && id === "summary") {
    need();
    return wait(computeStats(state));
  }

  throw new DemoError(`Demo backend does not handle ${method} /${path}`, 404);
}

function reportToCsv(report) {
  const head = ["التاريخ", "اليوم", "مكان التدريب", "وقت الدخول", "وقت الخروج", "عدد الساعات", "الحالة"];
  const statusAr = { Present: "حاضر", Late: "متأخر", Absent: "غائب", Excused: "بعذر" };
  const rows = report.days.map((d) => [d.date, d.date, d.attendanceType === "Online" ? "عن بُعد" : "المقر الرئيسي",
    d.checkInTime ? d.checkInTime.slice(11, 16) : "", d.checkOutTime ? d.checkOutTime.slice(11, 16) : "",
    d.hours ?? "", statusAr[d.status] || d.status]);
  return "\uFEFF" + [head, ...rows].map((r) => r.map((c) => `"${String(c).replace(/"/g, '""')}"`).join(",")).join("\r\n");
}
