import { FormEvent, useEffect, useMemo, useState } from "react";
import {
  Activity,
  BarChart3,
  Bell,
  Building2,
  CalendarCheck2,
  Check,
  CheckCircle2,
  ChevronLeft,
  ClipboardCheck,
  Clock3,
  Download,
  Edit3,
  FileChartColumnIncreasing,
  Filter,
  FolderKanban,
  LayoutDashboard,
  LoaderCircle,
  Menu,
  MessageSquareText,
  MoreHorizontal,
  Plus,
  Search,
  ShieldCheck,
  Sparkles,
  TicketCheck,
  Trash2,
  TrendingUp,
  UserRoundCheck,
  UsersRound,
  Wifi,
  WifiOff,
  X,
} from "lucide-react";
import {
  Area,
  AreaChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
} from "recharts";

type ViewKey =
  | "dashboard"
  | "users"
  | "departments"
  | "tasks"
  | "projects"
  | "attendance"
  | "tickets"
  | "reports";

type User = {
  userId: number;
  fullName: string;
  email: string;
  fileNo: string;
  badgeId: string;
  departmentId: number | null;
  departmentName: string;
  role: string;
  isActive: boolean;
  lastSeen: string;
};

type Department = {
  departmentId: number;
  departmentName: string;
  description: string;
  isActive: boolean;
  memberCount: number;
};

type UserFormValues = {
  fullName: string;
  email: string;
  password: string;
  fileNo: string;
  badgeId: string;
  departmentId: string;
};

type DepartmentFormValues = {
  departmentName: string;
  description: string;
  isActive: boolean;
};

type EditorState =
  | { kind: "user"; mode: "create" | "edit"; item?: User }
  | { kind: "department"; mode: "create" | "edit"; item?: Department }
  | null;

type ConnectionState = "demo" | "loading" | "connected" | "error";

// اترك العنوان فارغًا ليستخدم Vite proxy، أو ضع عنوان الخادم الكامل عند الحاجة.
const API_BASE_URL = import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, "") ?? "";
const API_ENABLED = import.meta.env.VITE_API_ENABLED !== "false";

const navItems: Array<{
  key: ViewKey;
  label: string;
  icon: typeof LayoutDashboard;
}> = [
  { key: "dashboard", label: "الرئيسية", icon: LayoutDashboard },
  { key: "users", label: "المستخدمون", icon: UsersRound },
  { key: "departments", label: "الإدارات", icon: Building2 },
  { key: "tasks", label: "المهام", icon: ClipboardCheck },
  { key: "projects", label: "المشاريع", icon: FolderKanban },
  { key: "attendance", label: "الحضور", icon: CalendarCheck2 },
  { key: "tickets", label: "التذاكر", icon: TicketCheck },
  { key: "reports", label: "التقارير", icon: BarChart3 },
];

const initialUsers: User[] = [
  {
    userId: 1,
    fullName: "سارة محمد العتيبي",
    email: "s.alotaibi@kfmc.med.sa",
    fileNo: "INT-24031",
    badgeId: "KF-8831",
    departmentId: 2,
    departmentName: "تقنية المعلومات",
    role: "متدربة",
    isActive: true,
    lastSeen: "منذ 8 دقائق",
  },
  {
    userId: 2,
    fullName: "خالد عبدالله الحربي",
    email: "k.alharbi@kfmc.med.sa",
    fileNo: "INT-24028",
    badgeId: "KF-8794",
    departmentId: 3,
    departmentName: "إدارة المشاريع",
    role: "متدرب",
    isActive: true,
    lastSeen: "منذ 24 دقيقة",
  },
  {
    userId: 3,
    fullName: "نورة سعد القحطاني",
    email: "n.alqahtani@kfmc.med.sa",
    fileNo: "SUP-1082",
    badgeId: "KF-4202",
    departmentId: 2,
    departmentName: "تقنية المعلومات",
    role: "مشرفة",
    isActive: true,
    lastSeen: "متصلة الآن",
  },
  {
    userId: 4,
    fullName: "فيصل أحمد الدوسري",
    email: "f.aldosari@kfmc.med.sa",
    fileNo: "INT-24017",
    badgeId: "KF-8661",
    departmentId: 4,
    departmentName: "الأمن السيبراني",
    role: "متدرب",
    isActive: false,
    lastSeen: "منذ يومين",
  },
];

const initialDepartments: Department[] = [
  {
    departmentId: 2,
    departmentName: "تقنية المعلومات",
    description: "الحلول الرقمية، الأنظمة الداخلية والدعم التقني",
    isActive: true,
    memberCount: 18,
  },
  {
    departmentId: 3,
    departmentName: "إدارة المشاريع",
    description: "تخطيط ومتابعة المبادرات والمشاريع المؤسسية",
    isActive: true,
    memberCount: 12,
  },
  {
    departmentId: 4,
    departmentName: "الأمن السيبراني",
    description: "حماية الأصول الرقمية وإدارة مخاطر المعلومات",
    isActive: true,
    memberCount: 9,
  },
  {
    departmentId: 5,
    departmentName: "تجربة المستفيد",
    description: "تحسين رحلة المستفيد وقياس جودة الخدمات",
    isActive: true,
    memberCount: 7,
  },
];

const performanceData = [
  { day: "الأحد", completed: 18, assigned: 22 },
  { day: "الاثنين", completed: 25, assigned: 30 },
  { day: "الثلاثاء", completed: 21, assigned: 27 },
  { day: "الأربعاء", completed: 31, assigned: 35 },
  { day: "الخميس", completed: 28, assigned: 32 },
];

const tasks = [
  { title: "تحديث دليل المستخدم", owner: "سارة العتيبي", due: "اليوم، 2:30 م", status: "قيد التنفيذ", tone: "gold" },
  { title: "مراجعة صلاحيات النظام", owner: "فيصل الدوسري", due: "غدًا، 10:00 ص", status: "للمراجعة", tone: "green" },
  { title: "إعداد تقرير الأداء الأسبوعي", owner: "خالد الحربي", due: "21 أغسطس", status: "مخططة", tone: "sand" },
  { title: "اختبار واجهة طلبات الوصول", owner: "سارة العتيبي", due: "22 أغسطس", status: "متوقفة", tone: "rose" },
];

const activities = [
  { icon: CheckCircle2, title: "اكتملت مهمة تحديث قاعدة المعرفة", meta: "سارة العتيبي · منذ 12 دقيقة", tone: "green" },
  { icon: UserRoundCheck, title: "تم تفعيل حساب متدرب جديد", meta: "مدير النظام · منذ 38 دقيقة", tone: "gold" },
  { icon: MessageSquareText, title: "تعليق جديد على مشروع البوابة", meta: "نورة القحطاني · منذ ساعة", tone: "sand" },
  { icon: ShieldCheck, title: "تمت الموافقة على طلب وصول", meta: "الأمن السيبراني · منذ ساعتين", tone: "green" },
];

const viewTitles: Record<ViewKey, { eyebrow: string; title: string }> = {
  dashboard: { eyebrow: "مساحة العمل", title: "لوحة المتابعة" },
  users: { eyebrow: "إدارة الهوية", title: "المستخدمون" },
  departments: { eyebrow: "الهيكل التنظيمي", title: "الإدارات" },
  tasks: { eyebrow: "العمل اليومي", title: "المهام" },
  projects: { eyebrow: "مسارات التطوير", title: "المشاريع" },
  attendance: { eyebrow: "الالتزام", title: "الحضور" },
  tickets: { eyebrow: "الدعم", title: "التذاكر" },
  reports: { eyebrow: "القياس والتحليل", title: "التقارير" },
};

export default function Home() {
  const [activeView, setActiveView] = useState<ViewKey>("dashboard");
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const [users, setUsers] = useState(initialUsers);
  const [departments, setDepartments] = useState(initialDepartments);
  const [query, setQuery] = useState("");
  const [activeFilter, setActiveFilter] = useState("all");
  const [editor, setEditor] = useState<EditorState>(null);
  const [connection, setConnection] = useState<ConnectionState>(API_ENABLED ? "loading" : "demo");
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState("");

  useEffect(() => {
    if (!API_ENABLED) return;

    // نقرأ الأقسام أولًا حتى نستطيع إظهار اسم القسم مع كل مستخدم.
    const loadApiData = async () => {
      try {
        const [departmentResponse, userResponse] = await Promise.all([
          fetch(`${API_BASE_URL}/api/Department`),
          fetch(`${API_BASE_URL}/api/User`),
        ]);

        if (!departmentResponse.ok || !userResponse.ok) throw new Error("تعذّر الوصول إلى الـ API");

        const departmentRows = (await departmentResponse.json()) as Array<Partial<Department>>;
        const userRows = (await userResponse.json()) as Array<Partial<User>>;
        const normalizedDepartments = departmentRows.map((item) => ({
          departmentId: Number(item.departmentId),
          departmentName: item.departmentName ?? "إدارة غير مسماة",
          description: item.description ?? "",
          isActive: item.isActive ?? true,
          memberCount: 0,
        }));

        setDepartments(normalizedDepartments);
        setUsers(
          userRows.map((item) => ({
            userId: Number(item.userId),
            fullName: item.fullName ?? "مستخدم جديد",
            email: item.email ?? "",
            fileNo: item.fileNo ?? "—",
            badgeId: item.badgeId ?? "—",
            departmentId: item.departmentId ?? null,
            departmentName:
              normalizedDepartments.find((department) => department.departmentId === item.departmentId)?.departmentName ?? "غير محددة",
            role: item.role ?? "متدرب",
            isActive: item.isActive ?? true,
            lastSeen: "متصل بالنظام",
          })),
        );
        setConnection("connected");
      } catch {
        setConnection("error");
        setNotice("تعذّر الاتصال بالـ API؛ تم إبقاء البيانات التجريبية.");
        window.setTimeout(() => setNotice(""), 3600);
      }
    };

    loadApiData();
  }, []);

  const filteredUsers = useMemo(() => {
    return users.filter((user) => {
      const matchesQuery = [user.fullName, user.email, user.fileNo, user.departmentName]
        .join(" ")
        .toLowerCase()
        .includes(query.toLowerCase());
      const matchesFilter =
        activeFilter === "all" ||
        (activeFilter === "active" && user.isActive) ||
        (activeFilter === "inactive" && !user.isActive);
      return matchesQuery && matchesFilter;
    });
  }, [activeFilter, query, users]);

  const changeView = (view: ViewKey) => {
    setActiveView(view);
    setSidebarOpen(false);
    setQuery("");
  };

  const showNotice = (message: string) => {
    setNotice(message);
    window.setTimeout(() => setNotice(""), 3600);
  };

  const saveUser = async (values: UserFormValues) => {
    setSaving(true);
    const departmentId = Number(values.departmentId);
    const payload = {
      fullName: values.fullName.trim(),
      email: values.email.trim(),
      fileNo: values.fileNo.trim(),
      badgeId: values.badgeId.trim(),
      departmentId,
      ...(editor?.kind === "user" && editor.mode === "create" ? { password: values.password } : {}),
    };

    try {
      let savedId = editor?.kind === "user" && editor.item ? editor.item.userId : Date.now();
      if (API_ENABLED) {
        const isEdit = editor?.kind === "user" && editor.mode === "edit" && editor.item;
        const response = await fetch(`${API_BASE_URL}/api/User${isEdit ? `/${editor.item?.userId}` : ""}`, {
          method: isEdit ? "PUT" : "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(payload),
        });
        if (!response.ok) throw new Error(await response.text());
        if (!isEdit) {
          const created = (await response.json()) as Partial<User>;
          savedId = Number(created.userId ?? savedId);
        }
      }

      const nextUser: User = {
        userId: savedId,
        ...payload,
        departmentName: departments.find((item) => item.departmentId === departmentId)?.departmentName ?? "غير محددة",
        role: editor?.kind === "user" && editor.item ? editor.item.role : "متدرب",
        isActive: editor?.kind === "user" && editor.item ? editor.item.isActive : true,
        lastSeen: "تم التحديث الآن",
      };

      setUsers((current) => {
        const exists = current.some((item) => item.userId === nextUser.userId);
        return exists ? current.map((item) => (item.userId === nextUser.userId ? nextUser : item)) : [nextUser, ...current];
      });
      setEditor(null);
      showNotice(editor?.kind === "user" && editor.mode === "edit" ? "تم تحديث بيانات المستخدم." : "تمت إضافة المستخدم بنجاح.");
    } catch (error) {
      showNotice(error instanceof Error && error.message ? error.message : "لم نتمكن من حفظ المستخدم.");
    } finally {
      setSaving(false);
    }
  };

  const saveDepartment = async (values: DepartmentFormValues) => {
    setSaving(true);
    try {
      let savedId = editor?.kind === "department" && editor.item ? editor.item.departmentId : Date.now();
      if (API_ENABLED) {
        const isEdit = editor?.kind === "department" && editor.mode === "edit" && editor.item;
        const response = await fetch(`${API_BASE_URL}/api/Department${isEdit ? `/${editor.item?.departmentId}` : ""}`, {
          method: isEdit ? "PUT" : "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(values),
        });
        if (!response.ok) throw new Error(await response.text());
        if (!isEdit) {
          const created = (await response.json()) as Partial<Department>;
          savedId = Number(created.departmentId ?? savedId);
        }
      }

      const nextDepartment: Department = {
        departmentId: savedId,
        ...values,
        memberCount: editor?.kind === "department" && editor.item ? editor.item.memberCount : 0,
      };
      setDepartments((current) => {
        const exists = current.some((item) => item.departmentId === nextDepartment.departmentId);
        return exists
          ? current.map((item) => (item.departmentId === nextDepartment.departmentId ? nextDepartment : item))
          : [nextDepartment, ...current];
      });
      setEditor(null);
      showNotice(editor?.kind === "department" && editor.mode === "edit" ? "تم تحديث الإدارة." : "تمت إضافة الإدارة بنجاح.");
    } catch (error) {
      showNotice(error instanceof Error && error.message ? error.message : "لم نتمكن من حفظ الإدارة.");
    } finally {
      setSaving(false);
    }
  };

  const deleteUser = async (user: User) => {
    if (!window.confirm(`هل تريد حذف ${user.fullName}؟`)) return;
    try {
      if (API_ENABLED) {
        const response = await fetch(`${API_BASE_URL}/api/User/${user.userId}`, { method: "DELETE" });
        if (!response.ok) throw new Error(await response.text());
      }
      setUsers((current) => current.filter((item) => item.userId !== user.userId));
      showNotice("تم حذف المستخدم.");
    } catch (error) {
      showNotice(error instanceof Error && error.message ? error.message : "تعذّر حذف المستخدم.");
    }
  };

  const deleteDepartment = async (department: Department) => {
    if (!window.confirm(`هل تريد حذف إدارة ${department.departmentName}؟`)) return;
    try {
      if (API_ENABLED) {
        const response = await fetch(`${API_BASE_URL}/api/Department/${department.departmentId}`, { method: "DELETE" });
        if (!response.ok) throw new Error(await response.text());
      }
      setDepartments((current) => current.filter((item) => item.departmentId !== department.departmentId));
      showNotice("تم حذف الإدارة.");
    } catch (error) {
      showNotice(error instanceof Error && error.message ? error.message : "تعذّر حذف الإدارة؛ قد تكون مرتبطة بمستخدمين.");
    }
  };

  return (
    <div className="app-shell" dir="rtl">
      <button className="mobile-menu" aria-label="فتح القائمة" onClick={() => setSidebarOpen(true)}>
        <Menu size={22} />
      </button>

      {sidebarOpen && <button className="sidebar-backdrop" aria-label="إغلاق القائمة" onClick={() => setSidebarOpen(false)} />}

      <aside className={`sidebar ${sidebarOpen ? "is-open" : ""}`}>
        <div className="sidebar-brand">
          <div className="logo-frame"><img src="/kfmc-logo.png" width={445} height={219} alt="مدينة الملك فهد الطبية" /></div>
          <div className="brand-copy"><strong>بوابة التدريب</strong><span>مدينة الملك فهد الطبية</span></div>
          <button className="sidebar-close" aria-label="إغلاق القائمة" onClick={() => setSidebarOpen(false)}><X size={20} /></button>
        </div>

        <div className="nav-label">القائمة الرئيسية</div>
        <nav className="main-nav" aria-label="التنقل الرئيسي">
          {navItems.map((item) => {
            const Icon = item.icon;
            return (
              <button key={item.key} className={activeView === item.key ? "active" : ""} onClick={() => changeView(item.key)}>
                <Icon size={19} strokeWidth={1.8} /><span>{item.label}</span>
                {item.key === "tickets" && <em>3</em>}
                <ChevronLeft className="nav-arrow" size={15} />
              </button>
            );
          })}
        </nav>

        <div className="sidebar-help">
          <div className="help-icon"><Sparkles size={19} /></div>
          <div><strong>تحتاج مساعدة؟</strong><span>تواصل مع فريق دعم الأنظمة</span></div>
          <button aria-label="فتح الدعم"><ChevronLeft size={17} /></button>
        </div>

        <div className="sidebar-profile">
          <div className="avatar">نق</div>
          <div><strong>نورة القحطاني</strong><span>مشرفة التدريب</span></div>
          <button aria-label="خيارات الحساب"><MoreHorizontal size={18} /></button>
        </div>
      </aside>

      <main className="main-area">
        <header className="topbar">
          <div className="page-identity"><span>{viewTitles[activeView].eyebrow}</span><h1>{viewTitles[activeView].title}</h1></div>
          <div className="topbar-actions">
            <div className={`connection-pill ${connection}`} title={connection === "connected" ? "الواجهة متصلة بقاعدة البيانات" : "وضع العرض التجريبي"}>
              {connection === "loading" ? <LoaderCircle size={15} className="spin" /> : connection === "connected" ? <Wifi size={15} /> : <WifiOff size={15} />}
              <span>{connection === "loading" ? "جارٍ الاتصال" : connection === "connected" ? "متصل" : "عرض تجريبي"}</span>
            </div>
            <label className="global-search"><Search size={18} /><input placeholder="ابحث في النظام..." aria-label="البحث في النظام" /><kbd>⌘ K</kbd></label>
            <button className="language-button">EN</button>
            <button className="icon-button notification-button" aria-label="الإشعارات"><Bell size={20} /><span /></button>
          </div>
        </header>

        <div className="content-wrap">
          {/* المفتاح يعيد تشغيل الحركة عند الانتقال بين الصفحات. */}
          <div key={activeView} className="page-transition">
            {activeView === "dashboard" && <DashboardView usersCount={users.length} departmentsCount={departments.length} onNavigate={changeView} />}
            {activeView === "users" && <UsersView users={filteredUsers} query={query} onQueryChange={setQuery} activeFilter={activeFilter} onFilterChange={setActiveFilter} onAdd={() => setEditor({ kind: "user", mode: "create" })} onEdit={(item) => setEditor({ kind: "user", mode: "edit", item })} onDelete={deleteUser} />}
            {activeView === "departments" && <DepartmentsView departments={departments} onAdd={() => setEditor({ kind: "department", mode: "create" })} onEdit={(item) => setEditor({ kind: "department", mode: "edit", item })} onDelete={deleteDepartment} />}
            {activeView === "tasks" && <TasksView />}
            {activeView === "projects" && <ProjectsView />}
            {activeView === "attendance" && <AttendanceView />}
            {activeView === "tickets" && <TicketsView />}
            {activeView === "reports" && <ReportsView />}
          </div>
        </div>
      </main>

      {editor?.kind === "user" && <UserEditor editor={editor} departments={departments} saving={saving} onClose={() => setEditor(null)} onSave={saveUser} />}
      {editor?.kind === "department" && <DepartmentEditor editor={editor} saving={saving} onClose={() => setEditor(null)} onSave={saveDepartment} />}
      {notice && <div className="toast" role="status"><CheckCircle2 size={19} /><span>{notice}</span><button onClick={() => setNotice("")} aria-label="إغلاق التنبيه"><X size={16} /></button></div>}
    </div>
  );
}

function DashboardView({ usersCount, departmentsCount, onNavigate }: { usersCount: number; departmentsCount: number; onNavigate: (view: ViewKey) => void }) {
  const stats = [
    { label: "المتدربون النشطون", value: usersCount + 42, change: "+8 هذا الشهر", icon: UsersRound, tone: "green" },
    { label: "الإدارات المشاركة", value: departmentsCount + 4, change: "جميعها نشطة", icon: Building2, tone: "gold" },
    { label: "المهام المكتملة", value: "84%", change: "+12% عن الأسبوع الماضي", icon: CheckCircle2, tone: "sand" },
    { label: "نسبة الحضور", value: "96.4%", change: "ممتاز", icon: CalendarCheck2, tone: "forest" },
  ];

  return (
    <div className="view-stack">
      <section className="welcome-panel">
        <div className="welcome-copy">
          <span className="welcome-date">الثلاثاء، 18 أغسطس 2026</span>
          <h2>أهلًا نورة، يوم جديد لصناعة أثر جميل.</h2>
          <p>لديك 6 مهام قيد المتابعة و3 طلبات تحتاج إلى مراجعتك اليوم.</p>
          <div className="welcome-actions"><button className="primary-action" onClick={() => onNavigate("tasks")}>عرض مهام اليوم <ChevronLeft size={17} /></button><button className="soft-action" onClick={() => onNavigate("reports")}>ملخص الأداء</button></div>
        </div>
        <div className="welcome-art" aria-hidden="true"><span className="art-ring ring-one" /><span className="art-ring ring-two" /><span className="art-orb"><Activity size={42} /></span><i>96%</i><small>التزام اليوم</small></div>
      </section>

      <section className="stats-grid">
        {stats.map((stat) => { const Icon = stat.icon; return <article className="stat-card" key={stat.label}><div className={`stat-icon ${stat.tone}`}><Icon size={22} /></div><div className="stat-value-row"><strong>{stat.value}</strong><span><TrendingUp size={13} /> {stat.change}</span></div><p>{stat.label}</p><div className={`stat-line ${stat.tone}`} /></article>; })}
      </section>

      <section className="dashboard-grid">
        <article className="panel performance-panel">
          <PanelHeader eyebrow="آخر 5 أيام" title="إيقاع الإنجاز" action="التقرير الكامل" />
          <div className="chart-legend"><span><i className="legend-dot green" /> مهام مكتملة</span><span><i className="legend-dot gold" /> مهام مسندة</span></div>
          <div className="chart-wrap" dir="ltr"><ResponsiveContainer width="100%" height="100%"><AreaChart data={performanceData} margin={{ top: 12, right: 4, bottom: 0, left: 4 }}><defs><linearGradient id="completedFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="#1f5a49" stopOpacity={0.32} /><stop offset="100%" stopColor="#1f5a49" stopOpacity={0.02} /></linearGradient></defs><CartesianGrid stroke="#dfd7c7" strokeDasharray="4 7" vertical={false} /><XAxis dataKey="day" axisLine={false} tickLine={false} tick={{ fill: "#7d786d", fontSize: 12 }} /><Tooltip content={<ChartTooltip />} /><Area type="monotone" dataKey="assigned" stroke="#b3883d" strokeWidth={2} fill="transparent" /><Area type="monotone" dataKey="completed" stroke="#1f5a49" strokeWidth={3} fill="url(#completedFill)" /></AreaChart></ResponsiveContainer></div>
        </article>

        <article className="panel progress-panel">
          <PanelHeader eyebrow="أغسطس" title="تقدم البرنامج" action="التفاصيل" />
          <div className="progress-body"><div className="progress-ring"><span>72%</span><small>من الخطة</small></div><div className="progress-list"><div><span><i className="green" /> منجز</span><strong>38</strong></div><div><span><i className="gold" /> قيد التنفيذ</span><strong>14</strong></div><div><span><i className="sand" /> متبقٍ</span><strong>11</strong></div></div></div>
          <div className="deadline-note"><Clock3 size={17} /><div><strong>المحطة القادمة</strong><span>تقييم منتصف البرنامج · بعد 8 أيام</span></div></div>
        </article>
      </section>

      <section className="dashboard-grid lower-grid">
        <article className="panel tasks-panel"><PanelHeader eyebrow="الأولوية" title="مهام تحتاج انتباهك" action="كل المهام" /><div className="compact-list">{tasks.map((task) => <div className="task-row" key={task.title}><div className={`task-mark ${task.tone}`}><Check size={15} /></div><div className="task-copy"><strong>{task.title}</strong><span>{task.owner} · {task.due}</span></div><span className={`status-chip ${task.tone}`}>{task.status}</span><button aria-label="خيارات المهمة"><MoreHorizontal size={18} /></button></div>)}</div></article>
        <article className="panel activity-panel"><PanelHeader eyebrow="مباشر" title="آخر النشاطات" action="عرض الكل" /><div className="activity-list">{activities.map((item) => { const Icon = item.icon; return <div className="activity-row" key={item.title}><div className={`activity-icon ${item.tone}`}><Icon size={17} /></div><div><strong>{item.title}</strong><span>{item.meta}</span></div></div>; })}</div></article>
      </section>
    </div>
  );
}

function UsersView({ users, query, onQueryChange, activeFilter, onFilterChange, onAdd, onEdit, onDelete }: { users: User[]; query: string; onQueryChange: (value: string) => void; activeFilter: string; onFilterChange: (value: string) => void; onAdd: () => void; onEdit: (user: User) => void; onDelete: (user: User) => void }) {
  return (
    <div className="view-stack"><PageIntro title="فريق التدريب" description="اعثر على أي مستخدم، راجع حالته، وأدر بياناته من مكان واحد." button="إضافة مستخدم" onAction={onAdd} /><section className="panel data-panel"><div className="table-tools"><label className="table-search"><Search size={18} /><input value={query} onChange={(event) => onQueryChange(event.target.value)} placeholder="ابحث بالاسم، البريد أو الرقم..." /></label><div className="segmented-filter">{[{ key: "all", label: "الكل" }, { key: "active", label: "نشط" }, { key: "inactive", label: "غير نشط" }].map((item) => <button key={item.key} className={activeFilter === item.key ? "active" : ""} onClick={() => onFilterChange(item.key)}>{item.label}</button>)}</div><button className="outline-button"><Filter size={17} /> تصفية</button><button className="outline-button" onClick={() => exportUsers(users)}><Download size={17} /> تصدير CSV</button></div><div className="table-scroll"><table className="data-table"><thead><tr><th>المستخدم</th><th>الإدارة</th><th>رقم الملف</th><th>الصلاحية</th><th>الحالة</th><th aria-label="الإجراءات" /></tr></thead><tbody>{users.map((user) => <tr key={user.userId}><td><div className="user-cell"><div className="mini-avatar">{user.fullName.split(" ").slice(0, 2).map((part) => part[0]).join("")}</div><div><strong>{user.fullName}</strong><span>{user.email}</span></div></div></td><td>{user.departmentName}</td><td><bdi>{user.fileNo}</bdi></td><td><span className="role-chip">{user.role}</span></td><td><div className="state-cell"><span className={user.isActive ? "state-dot active" : "state-dot"} /><div><strong>{user.isActive ? "نشط" : "غير نشط"}</strong><span>{user.lastSeen}</span></div></div></td><td><div className="row-actions"><button aria-label="تعديل" onClick={() => onEdit(user)}><Edit3 size={17} /></button><button className="danger" aria-label="حذف" onClick={() => onDelete(user)}><Trash2 size={17} /></button></div></td></tr>)}</tbody></table></div>{users.length === 0 && <div className="empty-state"><Search size={27} /><strong>لا توجد نتائج مطابقة</strong><span>جرّب كلمة بحث أو تصفية مختلفة.</span></div>}<div className="table-footer"><span>عرض {users.length} مستخدمًا</span><div><button disabled>السابق</button><button className="current">1</button><button disabled>التالي</button></div></div></section></div>
  );
}

function DepartmentsView({ departments, onAdd, onEdit, onDelete }: { departments: Department[]; onAdd: () => void; onEdit: (department: Department) => void; onDelete: (department: Department) => void }) {
  return <div className="view-stack"><PageIntro title="الإدارات المشاركة" description="نظرة على فرق التدريب وتوزيع المتدربين داخل المدينة الطبية." button="إضافة إدارة" onAction={onAdd} /><section className="department-grid">{departments.map((department, index) => <article className="department-card" key={department.departmentId}><div className="department-top"><div className={`department-symbol symbol-${(index % 4) + 1}`}><Building2 size={23} /></div><div className="department-actions"><button aria-label="تعديل" onClick={() => onEdit(department)}><Edit3 size={18} /></button><button className="danger" aria-label="حذف" onClick={() => onDelete(department)}><Trash2 size={18} /></button></div></div><h3>{department.departmentName}</h3><p>{department.description || "لا يوجد وصف لهذه الإدارة حتى الآن."}</p><div className="department-meta"><span><UsersRound size={16} /> {department.memberCount} عضوًا</span><span className={`status-chip ${department.isActive ? "green" : "rose"}`}>{department.isActive ? "نشطة" : "غير نشطة"}</span></div><div className="department-footer"><div className="avatar-stack"><i>سم</i><i>خح</i><i>نق</i>{department.memberCount > 3 && <i>+{department.memberCount - 3}</i>}</div><button onClick={() => onEdit(department)}>عرض التفاصيل <ChevronLeft size={16} /></button></div></article>)}<button className="new-department-card" onClick={onAdd}><span><Plus size={24} /></span><strong>إضافة إدارة جديدة</strong><small>أنشئ فريقًا واربط به المتدربين</small></button></section></div>;
}

function TasksView() {
  return <div className="view-stack"><PageIntro title="مساحة إنجاز واضحة" description="رتّب المهام حسب المرحلة وتابع تقدّم الفريق بسهولة." button="مهمة جديدة" /><section className="kanban-grid">{[{ title: "للعمل", count: 5, tone: "sand" }, { title: "قيد التنفيذ", count: 4, tone: "gold" }, { title: "للمراجعة", count: 3, tone: "green" }].map((column, columnIndex) => <div className="kanban-column" key={column.title}><div className="kanban-head"><div><i className={column.tone} /><strong>{column.title}</strong><span>{column.count}</span></div><button><Plus size={17} /></button></div>{tasks.slice(columnIndex, columnIndex + 2).map((task, index) => <article className="kanban-card" key={`${column.title}-${task.title}`}><div className="kanban-tags"><span>{index ? "تحسين" : "أولوية عالية"}</span><button><MoreHorizontal size={18} /></button></div><h3>{task.title}</h3><p>تحديث التفاصيل والتأكد من توافقها مع متطلبات الفريق.</p><div className="kanban-progress"><span><i style={{ width: `${55 + index * 25}%` }} /></span><b>{55 + index * 25}%</b></div><div className="kanban-foot"><span className="tiny-avatar">{task.owner.slice(0, 2)}</span><span><Clock3 size={14} /> {task.due}</span></div></article>)}<button className="add-card"><Plus size={16} /> إضافة مهمة</button></div>)}</section></div>;
}

function ProjectsView() {
  const projects = [{ name: "بوابة الخدمات الداخلية", team: "فريق التحول الرقمي", progress: 78, date: "30 أغسطس", tone: "green" }, { name: "منصة متابعة المتدربين", team: "تقنية المعلومات", progress: 64, date: "8 سبتمبر", tone: "gold" }, { name: "أتمتة طلبات الصلاحيات", team: "الأمن السيبراني", progress: 42, date: "18 سبتمبر", tone: "sand" }];
  return <div className="view-stack"><PageIntro title="مشاريع تصنع أثرًا" description="تابع نطاق العمل، فرق التنفيذ ونسب الإنجاز." button="مشروع جديد" /><section className="project-grid">{projects.map((project) => <article className="project-card" key={project.name}><div className={`project-icon ${project.tone}`}><FolderKanban size={24} /></div><span className="status-chip green">نشط</span><h3>{project.name}</h3><p>{project.team}</p><div className="project-progress-label"><span>نسبة الإنجاز</span><strong>{project.progress}%</strong></div><div className="project-progress"><i style={{ width: `${project.progress}%` }} /></div><div className="project-foot"><span className="avatar-stack"><i>سم</i><i>خح</i><i>+3</i></span><span><CalendarCheck2 size={15} /> {project.date}</span></div></article>)}</section></div>;
}

function AttendanceView() {
  const days = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس"];
  return <div className="view-stack"><PageIntro title="حضور اليوم" description="متابعة فورية لالتزام المتدربين وساعات التدريب." button="تسجيل حضور" /><section className="attendance-layout"><article className="panel attendance-summary"><div className="attendance-score"><span>96.4%</span><small>نسبة الحضور اليوم</small></div><div className="attendance-numbers"><div><strong>42</strong><span>حاضر</span></div><div><strong>2</strong><span>متأخر</span></div><div><strong>1</strong><span>غائب</span></div></div></article><article className="panel weekly-attendance"><PanelHeader eyebrow="هذا الأسبوع" title="سجل الالتزام" action="تحميل السجل" /><div className="attendance-bars">{days.map((day, index) => <div key={day}><span>{day}</span><i><b style={{ width: `${[94, 98, 92, 96, 88][index]}%` }} /></i><strong>{[94, 98, 92, 96, 88][index]}%</strong></div>)}</div></article></section></div>;
}

function TicketsView() {
  const ticketRows = [["TK-1048", "تعذّر الدخول إلى بوابة المشاريع", "سارة العتيبي", "عالية", "مفتوحة"], ["TK-1047", "طلب صلاحية مستودع الشفرة", "خالد الحربي", "متوسطة", "قيد المعالجة"], ["TK-1046", "تحديث بيانات الملف الشخصي", "فيصل الدوسري", "منخفضة", "بانتظار المستخدم"]];
  return <div className="view-stack"><PageIntro title="مركز الدعم" description="طلبات واضحة واستجابة أسرع للمتدربين." button="تذكرة جديدة" /><section className="panel data-panel"><div className="table-tools"><label className="table-search"><Search size={18} /><input placeholder="ابحث في التذاكر..." /></label><button className="outline-button"><Filter size={17} /> الحالة</button></div><div className="table-scroll"><table className="data-table"><thead><tr><th>الرقم</th><th>الموضوع</th><th>مقدم الطلب</th><th>الأولوية</th><th>الحالة</th><th /></tr></thead><tbody>{ticketRows.map((row) => <tr key={row[0]}>{row.slice(0, 5).map((cell, index) => <td key={cell}>{index === 3 || index === 4 ? <span className={`status-chip ${index === 3 ? "gold" : "green"}`}>{cell}</span> : index === 0 ? <bdi>{cell}</bdi> : cell}</td>)}<td><button className="table-link">فتح <ChevronLeft size={15} /></button></td></tr>)}</tbody></table></div></section></div>;
}

function ReportsView() {
  return <div className="view-stack"><PageIntro title="تقارير تساعدك على القرار" description="صدّر المؤشرات الأساسية وشاركها مع أصحاب العلاقة." button="إنشاء تقرير" /><section className="report-grid">{[{ icon: UsersRound, title: "تقرير المتدربين", text: "بيانات المتدربين، الإدارات والحالة الحالية", color: "green" }, { icon: CalendarCheck2, title: "تقرير الحضور", text: "سجل الحضور والتأخير وساعات التدريب", color: "gold" }, { icon: ClipboardCheck, title: "تقرير المهام", text: "نسب الإنجاز والأداء حسب المتدرب والمشروع", color: "sand" }, { icon: FileChartColumnIncreasing, title: "التقرير الشامل", text: "ملخص تنفيذي لجميع مؤشرات البرنامج", color: "forest" }].map((report) => { const Icon = report.icon; return <article className="report-card" key={report.title}><div className={`report-icon ${report.color}`}><Icon size={24} /></div><div><h3>{report.title}</h3><p>{report.text}</p></div><button><Download size={18} /> تصدير</button></article>; })}</section></div>;
}

function UserEditor({ editor, departments, saving, onClose, onSave }: { editor: Extract<EditorState, { kind: "user" }>; departments: Department[]; saving: boolean; onClose: () => void; onSave: (values: UserFormValues) => Promise<void> }) {
  const [values, setValues] = useState<UserFormValues>({
    fullName: editor.item?.fullName ?? "",
    email: editor.item?.email ?? "",
    password: "",
    fileNo: editor.item?.fileNo ?? "",
    badgeId: editor.item?.badgeId ?? "",
    departmentId: editor.item?.departmentId?.toString() ?? departments[0]?.departmentId.toString() ?? "",
  });

  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSave(values);
  };

  return (
    <div className="modal-backdrop" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <section className="editor-modal" role="dialog" aria-modal="true" aria-labelledby="user-editor-title">
        <div className="modal-head"><div><span>{editor.mode === "edit" ? "تحديث السجل" : "عضو جديد"}</span><h2 id="user-editor-title">{editor.mode === "edit" ? "تعديل المستخدم" : "إضافة مستخدم"}</h2></div><button onClick={onClose} aria-label="إغلاق"><X size={20} /></button></div>
        <form onSubmit={submit} className="editor-form">
          <label className="field wide"><span>الاسم الكامل</span><input autoFocus required minLength={3} value={values.fullName} onChange={(event) => setValues({ ...values, fullName: event.target.value })} placeholder="مثال: سارة محمد العتيبي" /></label>
          <label className="field wide"><span>البريد الإلكتروني</span><input type="email" required value={values.email} onChange={(event) => setValues({ ...values, email: event.target.value })} placeholder="name@kfmc.med.sa" dir="ltr" /></label>
          {editor.mode === "create" && <label className="field wide"><span>كلمة المرور المؤقتة</span><input type="password" required minLength={8} value={values.password} onChange={(event) => setValues({ ...values, password: event.target.value })} placeholder="8 أحرف على الأقل" /></label>}
          <label className="field"><span>رقم الملف</span><input required value={values.fileNo} onChange={(event) => setValues({ ...values, fileNo: event.target.value })} placeholder="INT-24031" dir="ltr" /></label>
          <label className="field"><span>رقم البطاقة</span><input required value={values.badgeId} onChange={(event) => setValues({ ...values, badgeId: event.target.value })} placeholder="KF-8831" dir="ltr" /></label>
          <label className="field wide"><span>الإدارة</span><select required value={values.departmentId} onChange={(event) => setValues({ ...values, departmentId: event.target.value })}><option value="" disabled>اختر الإدارة</option>{departments.map((department) => <option key={department.departmentId} value={department.departmentId}>{department.departmentName}</option>)}</select></label>
          <div className="form-note"><ShieldCheck size={17} /><span>سيتم التحقق من الحقول في الواجهة ثم إرسالها إلى الخادم للتحقق النهائي.</span></div>
          <div className="modal-actions"><button type="button" className="soft-action" onClick={onClose}>إلغاء</button><button className="primary-action" disabled={saving}>{saving ? <LoaderCircle className="spin" size={18} /> : <Check size={18} />} {saving ? "جارٍ الحفظ" : "حفظ المستخدم"}</button></div>
        </form>
      </section>
    </div>
  );
}

function DepartmentEditor({ editor, saving, onClose, onSave }: { editor: Extract<EditorState, { kind: "department" }>; saving: boolean; onClose: () => void; onSave: (values: DepartmentFormValues) => Promise<void> }) {
  const [values, setValues] = useState<DepartmentFormValues>({
    departmentName: editor.item?.departmentName ?? "",
    description: editor.item?.description ?? "",
    isActive: editor.item?.isActive ?? true,
  });

  return (
    <div className="modal-backdrop" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <section className="editor-modal compact" role="dialog" aria-modal="true" aria-labelledby="department-editor-title">
        <div className="modal-head"><div><span>{editor.mode === "edit" ? "تحديث الهيكل" : "فريق جديد"}</span><h2 id="department-editor-title">{editor.mode === "edit" ? "تعديل الإدارة" : "إضافة إدارة"}</h2></div><button onClick={onClose} aria-label="إغلاق"><X size={20} /></button></div>
        <form className="editor-form" onSubmit={(event) => { event.preventDefault(); onSave(values); }}>
          <label className="field wide"><span>اسم الإدارة</span><input autoFocus required minLength={2} value={values.departmentName} onChange={(event) => setValues({ ...values, departmentName: event.target.value })} placeholder="مثال: تقنية المعلومات" /></label>
          <label className="field wide"><span>الوصف</span><textarea rows={4} value={values.description} onChange={(event) => setValues({ ...values, description: event.target.value })} placeholder="اكتب وصفًا قصيرًا لدور الإدارة..." /></label>
          <label className="switch-field wide"><div><strong>إدارة نشطة</strong><span>تظهر الإدارة في القوائم ويمكن إسناد مستخدمين إليها.</span></div><input type="checkbox" checked={values.isActive} onChange={(event) => setValues({ ...values, isActive: event.target.checked })} /></label>
          <div className="modal-actions"><button type="button" className="soft-action" onClick={onClose}>إلغاء</button><button className="primary-action" disabled={saving}>{saving ? <LoaderCircle className="spin" size={18} /> : <Check size={18} />} {saving ? "جارٍ الحفظ" : "حفظ الإدارة"}</button></div>
        </form>
      </section>
    </div>
  );
}

function exportUsers(users: User[]) {
  // BOM يجعل Excel يعرض العربية بصورة صحيحة عند فتح ملف CSV.
  const rows = [["الاسم", "البريد", "رقم الملف", "رقم البطاقة", "الإدارة", "الحالة"], ...users.map((user) => [user.fullName, user.email, user.fileNo, user.badgeId, user.departmentName, user.isActive ? "نشط" : "غير نشط"])];
  const csv = `\uFEFF${rows.map((row) => row.map((cell) => `"${String(cell).replaceAll('"', '""')}"`).join(",")).join("\n")}`;
  const url = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = "kfmc-users.csv";
  link.click();
  URL.revokeObjectURL(url);
}

function PageIntro({ title, description, button, onAction }: { title: string; description: string; button: string; onAction?: () => void }) {
  return <section className="page-intro"><div><span>إدارة سلسة، تفاصيل أوضح</span><h2>{title}</h2><p>{description}</p></div><button className="primary-action" onClick={onAction}><Plus size={18} /> {button}</button></section>;
}

function PanelHeader({ eyebrow, title, action }: { eyebrow: string; title: string; action: string }) {
  return <div className="panel-header"><div><span>{eyebrow}</span><h3>{title}</h3></div><button>{action} <ChevronLeft size={15} /></button></div>;
}

function ChartTooltip({ active, payload, label }: { active?: boolean; payload?: Array<{ value: number; name: string }>; label?: string }) {
  if (!active || !payload?.length) return null;
  return <div className="chart-tooltip" dir="rtl"><strong>{label}</strong><span>مكتملة: {payload[1]?.value ?? payload[0]?.value}</span><span>مسندة: {payload[0]?.value}</span></div>;
}
