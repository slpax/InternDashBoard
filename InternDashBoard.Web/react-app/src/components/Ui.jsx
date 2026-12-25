import React, { useEffect } from "react";
import { X, Inbox, AlertCircle, LoaderCircle } from "lucide-react";
import { statusInfo } from "../lib/format";

export function Badge({ value, tone, children }) {
  const [label, autoTone] = statusInfo(value);
  return <span className={`badge badge-${tone || autoTone}`}>{children ?? label}</span>;
}

export function Avatar({ name = "", size = 38, tone = "gold" }) {
  const initial = (name || "?").trim().charAt(0) || "?";
  return <span className={`avatar avatar-${tone}`} style={{ width: size, height: size, fontSize: Math.round(size * 0.42) }}>{initial}</span>;
}

export function Loader({ label = "جارٍ تحميل البيانات..." }) {
  return <div className="state-box"><LoaderCircle className="spin" size={28} /><p>{label}</p></div>;
}

export function Empty({ title = "لا توجد بيانات", text = "لم يتم العثور على أي عناصر لعرضها هنا بعد." }) {
  return <div className="empty-box"><span className="empty-icon"><Inbox size={24} /></span><strong>{title}</strong><p>{text}</p></div>;
}

export function ErrorBox({ message, onRetry }) {
  return (
    <div className="error-box" role="alert">
      <AlertCircle size={20} />
      <div><strong>تعذّر إكمال الطلب</strong><p>{message || "حدث خطأ غير متوقع، حاول مرة أخرى."}</p></div>
      {onRetry && <button className="btn btn-ghost btn-sm" onClick={onRetry}>إعادة المحاولة</button>}
    </div>
  );
}

export function Modal({ title, subtitle, onClose, children, footer, wide }) {
  useEffect(() => {
    const onKey = (e) => { if (e.key === "Escape") onClose?.(); };
    document.addEventListener("keydown", onKey);
    document.body.classList.add("modal-open");
    return () => { document.removeEventListener("keydown", onKey); document.body.classList.remove("modal-open"); };
  }, [onClose]);
  return (
    <div className="modal-backdrop" onMouseDown={(e) => { if (e.target === e.currentTarget) onClose?.(); }}>
      <section className={`modal ${wide ? "modal-wide" : ""}`} role="dialog" aria-modal="true" aria-label={title}>
        <header className="modal-head">
          <div><h3>{title}</h3>{subtitle && <p>{subtitle}</p>}</div>
          <button className="icon-btn" onClick={onClose} aria-label="إغلاق"><X size={18} /></button>
        </header>
        <div className="modal-body">{children}</div>
        {footer && <footer className="modal-foot">{footer}</footer>}
      </section>
    </div>
  );
}
