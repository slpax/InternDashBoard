import React, { useState } from "react";
import {
  User, ChevronLeft, Info, Headset, ShieldCheck, Clock3, FolderKanban,
  CheckCircle2, AlertCircle, LoaderCircle, KeyRound, ArrowRight, Sparkles, Mail, Phone,
} from "lucide-react";

export const SUPPORT_EMAIL = "malikalbishre@gmail.com";
export const SUPPORT_PHONE = "+966590851169";
import { api, endpoints, isDemo, ApiError } from "../api";
import logo from "../assets/kfmc-logo.png";
import { Modal } from "../components/Ui";

export default function Auth({ onLoggedIn }) {
  const [step, setStep] = useState("fileNo"); // fileNo | password | register
  const [fileNo, setFileNo] = useState("");
  const [password, setPassword] = useState("");
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [regPassword, setRegPassword] = useState("");
  const [knownName, setKnownName] = useState("");
  const [info, setInfo] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [support, setSupport] = useState(false);
  const [demoMode, setDemoMode] = useState(isDemo());

  const clearMsg = () => { setError(""); setInfo(""); };

  async function handleCheck(e) {
    e?.preventDefault();
    clearMsg();
    const no = fileNo.trim();
    if (!/^\d{3,20}$/.test(no)) {
      setError("يرجى إدخال رقم ملف صحيح (أرقام فقط).");
      return;
    }
    setBusy(true);
    try {
      const res = await api(endpoints.checkFileNo, {
        method: "POST",
        body: JSON.stringify({ fileNo: no }),
      });
      setDemoMode(isDemo());
      if (res?.alreadyRegistered) {
        setKnownName(res.fullName || "");
        setStep("password");
        setPassword("");
      } else {
        setInfo(res?.message || "");
        setStep("register");
      }
    } catch (err) {
      setDemoMode(isDemo());
      setError(err.message || "تعذّر التحقق من رقم الملف. حاول مرة أخرى.");
    } finally {
      setBusy(false);
    }
  }

  async function handleLogin(e) {
    e?.preventDefault();
    clearMsg();
    if (!password) {
      setError("يرجى إدخال كلمة المرور.");
      return;
    }
    setBusy(true);
    try {
      await api(endpoints.login, {
        method: "POST",
        body: JSON.stringify({ fileNo: fileNo.trim(), password }),
      });
      await onLoggedIn();
    } catch (err) {
      setError(err.message || "رقم الملف أو كلمة المرور غير صحيحة.");
    } finally {
      setBusy(false);
    }
  }

  async function handleRegister(e) {
    e?.preventDefault();
    clearMsg();
    if (!fullName.trim() || !email.trim() || regPassword.length < 8) {
      setError("يرجى تعبئة الاسم والبريد الإلكتروني وكلمة مرور من 8 أحرف على الأقل.");
      return;
    }
    setBusy(true);
    try {
      await api(endpoints.register, {
        method: "POST",
        body: JSON.stringify({
          fileNo: fileNo.trim(), fullName: fullName.trim(),
          email: email.trim(), phone: phone.trim(), password: regPassword,
        }),
      });
      await api(endpoints.login, {
        method: "POST",
        body: JSON.stringify({ fileNo: fileNo.trim(), password: regPassword }),
      });
      await onLoggedIn();
    } catch (err) {
      setError(err.message || "تعذّر إنشاء الحساب. تحقق من البيانات وحاول مرة أخرى.");
    } finally {
      setBusy(false);
    }
  }

  const back = () => { clearMsg(); setStep("fileNo"); setPassword(""); setRegPassword(""); };

  return (
    <div className="auth" dir="rtl">
      {/* ============ Green hero (right side in RTL) ============ */}
      <section className="auth-hero">
        <div className="auth-brand">
          <span className="brand-logo"><img src={logo} alt="مدينة الملك فهد الطبية" /></span>
          <div className="brand-text">
            <strong>بوابة التدريب</strong>
            <span>مدينة الملك فهد الطبية</span>
          </div>
        </div>

        <div className="auth-orbit" aria-hidden="true">
          <i /><i /><i />
          <div>KFMC</div>
        </div>

        <div className="auth-copy">
          <span className="pill">بوابة المتدربين</span>
          <h1>كل ما تحتاجه خلال رحلتك التدريبية في مكان واحد.</h1>
          <p>تابع حضورك ومهامك ومشاريعك، واطّلع على تقييماتك من حسابك.</p>
        </div>

        <div className="auth-features">
          <article>
            <Clock3 size={22} />
            <div><strong>سجل الحضور</strong><span>أوقات الدخول والخروج وساعات التدريب</span></div>
          </article>
          <article>
            <FolderKanban size={22} />
            <div><strong>المهام والمشاريع</strong><span>تفاصيل المهام ومواعيد التسليم</span></div>
          </article>
          <article>
            <ShieldCheck size={22} />
            <div><strong>حساب المتدرب</strong><span>بيانات التدريب والتقييمات</span></div>
          </article>
        </div>
      </section>

      {/* ============ Cream panel with login card ============ */}
      <section className="auth-panel">
        <div className="auth-panel-inner">
        <div className="auth-card">
          {step === "fileNo" && (
            <form onSubmit={handleCheck}>
              <div className="auth-card-top">
                <span className="auth-step">01</span>
                <span>تسجيل الدخول</span>
              </div>
              <h2>أدخل رقم الملف</h2>
              <p className="lead">استخدم رقم الملف المسجل لدى إدارة التدريب.</p>

              <div className="field">
                <label htmlFor="fileNo">رقم الملف</label>
                <div className="input-icon">
                  <User size={17} />
                  <input
                    id="fileNo" className="input" inputMode="numeric" autoComplete="username"
                    placeholder="مثال: 13466" value={fileNo}
                    onChange={(e) => setFileNo(e.target.value.replace(/[^\d]/g, "").slice(0, 20))}
                    autoFocus
                  />
                </div>
              </div>

              <div className="auth-hint"><Info size={15} /><span>نستخدم هذا الرقم للتحقق من بياناتك.</span></div>
              {error && <div className="form-error" style={{ marginBottom: 12 }}>{error}</div>}

              <button className="btn btn-primary btn-block submit" disabled={busy}>
                {busy ? <LoaderCircle size={18} className="spin" /> : <>متابعة <ChevronLeft size={18} /></>}
              </button>

              <button type="button" className="link-btn auth-forgot" onClick={() => setSupport(true)}>
                نسيت رقم الملف؟
              </button>

              <div className="auth-divider" />
              <div className="auth-footer">
                <span>هل تحتاج إلى مساعدة؟</span>
                <button type="button" className="support-link" onClick={() => setSupport(true)}>
                  <Headset size={16} /> الدعم الفني
                </button>
              </div>
              {demoMode && (
                <div className="auth-mini-row">
                  <span className="demo-chip"><Sparkles size={12} /> وضع العرض التجريبي</span>
                  <span style={{ fontSize: 10.5, color: "var(--muted-2)" }}>13466 (متدرب) · 90001 (مشرف) · 12345678</span>
                </div>
              )}
            </form>
          )}

          {step === "password" && (
            <form onSubmit={handleLogin}>
              <div className="auth-card-top">
                <span className="auth-step">02</span>
                <span>تسجيل الدخول</span>
              </div>
              <h2>{knownName ? `مرحبًا، ${knownName}` : "أدخل كلمة المرور"}</h2>
              <p className="lead">رقم الملف <bdi style={{ fontWeight: 700, color: "var(--ink)" }}>{fileNo}</bdi> مسجّل مسبقًا. أدخل كلمة المرور للمتابعة.</p>

              <div className="field">
                <label htmlFor="password">كلمة المرور</label>
                <div className="input-icon">
                  <KeyRound size={17} />
                  <input
                    id="password" className="input" type="password" autoComplete="current-password"
                    placeholder="••••••••" value={password}
                    onChange={(e) => setPassword(e.target.value)} autoFocus
                  />
                </div>
              </div>

              {error && <div className="form-error" style={{ marginTop: 12 }}>{error}</div>}

              <button className="btn btn-primary btn-block submit" style={{ marginTop: 14 }} disabled={busy}>
                {busy ? <LoaderCircle size={18} className="spin" /> : <>تسجيل الدخول <ChevronLeft size={18} /></>}
              </button>

              <div className="auth-mini-row">
                <button type="button" className="link-btn" onClick={back}><ArrowRight size={13} style={{ verticalAlign: "-2px" }} /> تغيير رقم الملف</button>
                <button type="button" className="link-btn" onClick={() => setSupport(true)}>نسيت كلمة المرور؟</button>
              </div>

              <div className="auth-divider" style={{ marginTop: 14 }} />
              <div className="auth-footer">
                <span>هل تحتاج إلى مساعدة؟</span>
                <button type="button" className="support-link" onClick={() => setSupport(true)}>
                  <Headset size={16} /> الدعم الفني
                </button>
              </div>
            </form>
          )}

          {step === "register" && (
            <form onSubmit={handleRegister}>
              <div className="auth-card-top">
                <span className="auth-step">02</span>
                <span>إنشاء حساب متدرب</span>
              </div>
              <h2>أكمل بياناتك</h2>
              <p className="lead">
                رقم الملف <bdi style={{ fontWeight: 700, color: "var(--ink)" }}>{fileNo}</bdi> مؤهل للتسجيل. أكمل البيانات لإنشاء حسابك.
              </p>

              {info && <div className="form-ok" style={{ marginBottom: 12 }}><CheckCircle2 size={14} style={{ verticalAlign: "-2px" }} /> {info}</div>}

              <div className="field" style={{ marginBottom: 10 }}>
                <label>الاسم الكامل</label>
                <input className="input" value={fullName} onChange={(e) => setFullName(e.target.value)} placeholder="الاسم كما هو في الهوية" autoFocus />
              </div>
              <div className="field" style={{ marginBottom: 10 }}>
                <label>البريد الإلكتروني</label>
                <input className="input" type="email" dir="ltr" value={email} onChange={(e) => setEmail(e.target.value)} placeholder="name@example.com" />
              </div>
              <div className="field" style={{ marginBottom: 10 }}>
                <label>رقم الجوال (اختياري)</label>
                <input className="input" dir="ltr" inputMode="tel" value={phone} onChange={(e) => setPhone(e.target.value)} placeholder="05xxxxxxxx" />
              </div>
              <div className="field">
                <label>كلمة المرور (8 أحرف على الأقل)</label>
                <input className="input" type="password" value={regPassword} onChange={(e) => setRegPassword(e.target.value)} placeholder="••••••••" />
              </div>

              {error && <div className="form-error" style={{ marginTop: 12 }}>{error}</div>}

              <button className="btn btn-primary btn-block submit" style={{ marginTop: 14 }} disabled={busy}>
                {busy ? <LoaderCircle size={18} className="spin" /> : <>إنشاء الحساب والمتابعة <ChevronLeft size={18} /></>}
              </button>

              <div className="auth-mini-row">
                <button type="button" className="link-btn" onClick={back}><ArrowRight size={13} style={{ verticalAlign: "-2px" }} /> تغيير رقم الملف</button>
                <button type="button" className="link-btn" onClick={() => { clearMsg(); setStep("password"); }}>
                  لدي حساب بالفعل — إدخال كلمة المرور
                </button>
              </div>
            </form>
          )}
        </div>

        <div className="auth-contact" aria-label="بيانات التواصل للدعم الفني">
          <a href={`mailto:${SUPPORT_EMAIL}`} dir="ltr"><Mail size={15} /> {SUPPORT_EMAIL}</a>
          <a href={`tel:${SUPPORT_PHONE}`} dir="ltr"><Phone size={15} /> {SUPPORT_PHONE}</a>
        </div>
        <p className="auth-credit">Created by <strong>Malik</strong></p>
        </div>
      </section>

      {support && (
        <Modal title="الدعم الفني" subtitle="إدارة التدريب — مدينة الملك فهد الطبية" onClose={() => setSupport(false)}>
          <div className="auth-support">
            <p style={{ marginTop: 0 }}>للمساعدة في رقم الملف أو كلمة المرور أو بيانات الحساب، تواصل مع الدعم الفني:</p>
            <a href={`mailto:${SUPPORT_EMAIL}`} dir="ltr"><Mail size={16} /> {SUPPORT_EMAIL}</a>
            <a href={`tel:${SUPPORT_PHONE}`} dir="ltr"><Phone size={16} /> {SUPPORT_PHONE}</a>
            <div className="auth-support" style={{ marginTop: 10, background: "#fff", fontSize: 12 }}>
              <AlertCircle size={15} style={{ verticalAlign: "-3px", color: "var(--gold-ink)" }} />{" "}
              {demoMode
                ? "وضع العرض التجريبي: استخدم رقم الملف 13466 (متدرب) أو 90001 (مشرف) وكلمة المرور 12345678."
                : "في حال نسيان كلمة المرور يمكن لمدير النظام إعادة تعيين بيانات الدخول من لوحة الإدارة."}
            </div>
          </div>
          <div className="form-actions" style={{ marginTop: 12 }}>
            <button className="btn btn-primary" onClick={() => setSupport(false)}>حسنًا</button>
          </div>
        </Modal>
      )}
    </div>
  );
}
