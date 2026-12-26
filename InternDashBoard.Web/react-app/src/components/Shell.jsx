import React, { useEffect, useState } from "react";
import {
  LayoutDashboard, UsersRound, CalendarCheck, ListTodo, FolderKanban, Star, Ticket,
  Megaphone, Bell, ShieldCheck, ChevronLeft, LogOut, Activity, Menu, X,
} from "lucide-react";
import logo from "../assets/kfmc-logo.png";
import { Avatar } from "./Ui";
import { isDemo } from "../api";

const ICONS = {
  dashboard: LayoutDashboard, interns: UsersRound, attendance: CalendarCheck, tasks: ListTodo,
  projects: FolderKanban, reviews: Star, tickets: Ticket, announcements: Megaphone,
  notifications: Bell, system: ShieldCheck,
};

export const MENUS = {
  Intern: [
    ["dashboard", "الرئيسية"], ["attendance", "الحضور"], ["tasks", "المهام"], ["projects", "المشاريع"],
    ["reviews", "التقييمات"], ["tickets", "التذاكر"], ["announcements", "الإعلانات"], ["notifications", "الإشعارات"],
  ],
  Manager: [
    ["dashboard", "الرئيسية"], ["interns", "المتدربون"], ["attendance", "الحضور"], ["tasks", "المهام"],
    ["projects", "المشاريع"], ["reviews", "التقييمات"], ["tickets", "التذاكر"], ["announcements", "الإعلانات"], ["notifications", "الإشعارات"],
  ],
  Admin: [
    ["dashboard", "الرئيسية"], ["interns", "المتدربون"], ["attendance", "الحضور"], ["tasks", "المهام"],
    ["projects", "المشاريع"], ["reviews", "التقييمات"], ["tickets", "التذاكر"], ["announcements", "الإعلانات"],
    ["notifications", "الإشعارات"], ["system", "المستخدمون والأدوار"],
  ],
};

const META = {
  Intern: {
    dashboard: ["حساب المتدرب", "لوحة المتابعة"], attendance: ["حساب المتدرب", "الحضور"], "attendance-log": ["حساب المتدرب", "سجل الحضور"],
    tasks: ["حساب المتدرب", "المهام"], projects: ["حساب المتدرب", "المشاريع"], reviews: ["حساب المتدرب", "التقييمات"],
    tickets: ["الدعم الفني", "التذاكر"], announcements: ["إدارة التدريب", "الإعلانات"], notifications: ["حساب المتدرب", "الإشعارات"],
  },
  Manager: {
    dashboard: ["إدارة التدريب", "لوحة المتابعة"], interns: ["إدارة التدريب", "المتدربون"], attendance: ["إدارة التدريب", "الحضور"],
    "attendance-log": ["إدارة التدريب", "سجل الحضور"], tasks: ["متابعة المتدربين", "المهام"], projects: ["متابعة المتدربين", "المشاريع"],
    reviews: ["متابعة المتدربين", "التقييمات"], tickets: ["الدعم الفني", "التذاكر"], announcements: ["إدارة التدريب", "الإعلانات"],
    notifications: ["إدارة التدريب", "الإشعارات"],
  },
  Admin: {
    dashboard: ["إدارة التدريب", "لوحة المتابعة"], interns: ["إدارة التدريب", "المتدربون"], attendance: ["إدارة التدريب", "الحضور"],
    "attendance-log": ["إدارة التدريب", "سجل الحضور"], tasks: ["إدارة التدريب", "المهام"], projects: ["إدارة التدريب", "المشاريع"],
    reviews: ["إدارة التدريب", "التقييمات"], tickets: ["الدعم الفني", "التذاكر"], announcements: ["إدارة التدريب", "الإعلانات"],
    notifications: ["إدارة التدريب", "الإشعارات"], system: ["إدارة النظام", "المستخدمون والأدوار"],
  },
};

export const roleLabel = (role) => (role === "Admin" ? "مشرف" : role === "Manager" ? "مدير" : "متدرب");

export default function Shell({ me, role, view, setView, onLogout, children }) {
  const [open, setOpen] = useState(false);
  const [demo, setDemo] = useState(isDemo());
  useEffect(() => { setDemo(isDemo()); }, [view]);
  useEffect(() => { setOpen(false); }, [view]);

  const active = view === "attendance-log" ? "attendance" : view;
  const [kicker, title] = (META[role] || META.Intern)[view] || META.Intern.dashboard;
  const name = me?.fullName || me?.FullName || "المستخدم";
  const menu = MENUS[role] || MENUS.Intern;

  const go = (key) => { setView(key); setOpen(false); };

  return (
    <div className="shell">
      {open && <div className="sidebar-scrim" onClick={() => setOpen(false)} />}
      <aside className={`sidebar ${open ? "open" : ""}`}>
        <div className="brand">
          <span className="brand-logo"><img src={logo} alt="مدينة الملك فهد الطبية" /></span>
          <div className="brand-text"><strong>بوابة التدريب</strong><span>مدينة الملك فهد الطبية</span></div>
          <button className="sidebar-close" onClick={() => setOpen(false)} aria-label="إغلاق القائمة"><X size={18} /></button>
        </div>
        <span className="menu-label">القائمة</span>
        <nav className="side-nav">
          {menu.map(([key, label]) => {
            const Icon = ICONS[key];
            return (
              <button key={key} className={active === key ? "active" : ""} onClick={() => go(key)}>
                <span className="nav-main"><Icon size={17} strokeWidth={1.9} /><span>{label}</span></span>
                <ChevronLeft size={15} className="nav-chevron" />
              </button>
            );
          })}
        </nav>
        <div className="side-foot">
          <div className="last-update">
            <div><small>آخر تحديث</small><span>{demo ? "وضع العرض التجريبي" : "قبل دقيقة"}</span></div>
            <Activity size={18} />
          </div>
          <div className="side-user">
            <button className="logout-btn" onClick={onLogout} title="تسجيل الخروج" aria-label="تسجيل الخروج"><LogOut size={18} /></button>
            <div className="side-user-info"><strong>{name}</strong><span>{roleLabel(role)}</span></div>
            <Avatar name={name} size={40} />
          </div>
        </div>
      </aside>

      <div className="main">
        <header className="topbar">
          <div className="topbar-title"><span>{kicker}</span><h1>{title}</h1></div>
          <div className="topbar-actions">
            <button className="icon-btn bell-btn" onClick={() => go("notifications")} aria-label="الإشعارات"><Bell size={19} /></button>
            <span className="online-pill"><i /> متصل</span>
            <button className="icon-btn menu-btn" onClick={() => setOpen(true)} aria-label="فتح القائمة"><Menu size={19} /></button>
          </div>
        </header>
        <main className="content">{children}</main>
        <footer className="site-footer" dir="rtl">
          <span>© {new Date().getFullYear()} بوابة التدريب — مدينة الملك فهد الطبية</span>
          <span className="site-credit">Created by <strong>Malik</strong></span>
        </footer>
      </div>
    </div>
  );
}
