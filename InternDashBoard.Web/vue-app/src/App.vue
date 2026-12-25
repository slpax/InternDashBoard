<script setup>
import {ref,onMounted,computed} from "vue";
import {api,endpoints} from "./api";
import {LayoutDashboard,CalendarCheck,ListTodo,FolderKanban,Star,Ticket,Megaphone,Bell,Users,RefreshCw,Settings,LogOut} from "lucide-vue-next";

const me=ref(null),loading=ref(true),view=ref("dashboard"),error=ref(""),data=ref([]);
const authMode=ref("login"),eligible=ref(false),authMsg=ref("");

const role=computed(()=>{
  const rs=me.value?.roles||me.value?.Roles||[];
  return rs.includes("Admin")?"Admin":rs.includes("Manager")?"Manager":rs.includes("Intern")?"Intern":rs[0]||"Intern";
});
const menus={
Intern:[["dashboard","الرئيسية",LayoutDashboard],["attendance","الحضور",CalendarCheck],["tasks","المهام",ListTodo],["projects","المشاريع",FolderKanban],["reviews","التقييمات",Star],["tickets","التذاكر",Ticket],["announcements","الإعلانات",Megaphone],["notifications","الإشعارات",Bell]],
Manager:[["dashboard","الرئيسية",LayoutDashboard],["interns","المتدربون",Users],["projects","المشاريع",FolderKanban],["tasks","المهام",ListTodo],["reviews","التقييمات",Star],["tickets","التذاكر",Ticket],["announcements","الإعلانات",Megaphone],["attendance-sync","مزامنة الحضور",RefreshCw],["notifications","الإشعارات",Bell]],
Admin:[["dashboard","الرئيسية",LayoutDashboard],["interns","المتدربون",Users],["projects","المشاريع",FolderKanban],["tasks","المهام",ListTodo],["reviews","التقييمات",Star],["tickets","التذاكر",Ticket],["announcements","الإعلانات",Megaphone],["attendance-sync","مزامنة الحضور",RefreshCw],["notifications","الإشعارات",Bell],["system","النظام",Settings]]
};
const arr=x=>Array.isArray(x)?x:[];
const fmt=v=>v?new Intl.DateTimeFormat("ar-SA",{year:"numeric",month:"short",day:"numeric"}).format(new Date(v)):"—";

async function loadMe(){try{me.value=await api(endpoints.me)}catch{me.value=null}finally{loading.value=false}}
async function login(e){authMsg.value="";const f=new FormData(e.target);try{await api(endpoints.login,{method:"POST",body:JSON.stringify({email:f.get("email"),password:f.get("password")})});await loadMe();await navigate("dashboard")}catch(x){authMsg.value=x.message}}
async function checkFileNo(){const fileNo=document.getElementById("vfno").value.trim();try{const r=await api(endpoints.checkFileNo,{method:"POST",body:JSON.stringify({fileNo})});eligible.value=(r.eligible??r.Eligible)&&!(r.alreadyRegistered??r.AlreadyRegistered);authMsg.value=eligible.value?"الرقم مؤهل للتسجيل.":(r.message||"غير مؤهل.")}catch(x){authMsg.value=x.message}}
async function register(e){const f=new FormData(e.target);try{await api(endpoints.register,{method:"POST",body:JSON.stringify({fileNo:f.get("fileNo"),fullName:f.get("fullName"),email:f.get("email"),phone:f.get("phone")||null,password:f.get("password")})});authMode.value="login";authMsg.value="تم إنشاء الحساب."}catch(x){authMsg.value=x.message}}
async function logout(){try{await api(endpoints.logout,{method:"POST",body:""})}catch{}me.value=null}
async function navigate(key){view.value=key;error.value="";data.value=[];try{
  if(key==="attendance") data.value=arr(await api(endpoints.attendanceMe));
  else if(key==="tasks") data.value= role.value==="Intern"?arr(await api(endpoints.tasksMe)):arr(await api(endpoints.projects)).flatMap(p=>arr(p.tasks||p.Tasks));
  else if(key==="projects") data.value=arr(await api(endpoints.projects));
  else if(key==="reviews") data.value=role.value==="Intern"?arr(await api(endpoints.reviewsMe)):[];
  else if(key==="tickets") data.value=arr(await api(role.value==="Intern"?endpoints.ticketsMe:endpoints.tickets));
  else if(key==="announcements") data.value=arr(await api(endpoints.announcements));
  else if(key==="notifications") data.value=arr(await api(endpoints.notificationsMe));
  else if(key==="interns") data.value=arr(await api(endpoints.interns));
  else if(key==="dashboard"){
    const p=arr(await api(endpoints.projects).catch(()=>[])); const n=arr(await api(endpoints.notificationsMe).catch(()=>[]));
    if(role.value==="Intern"){data.value={projects:p,notifications:n,tasks:arr(await api(endpoints.tasksMe).catch(()=>[])),tickets:arr(await api(endpoints.ticketsMe).catch(()=>[])),reviews:arr(await api(endpoints.reviewsMe).catch(()=>[]))}}
    else data.value={projects:p,notifications:n,tickets:arr(await api(endpoints.tickets).catch(()=>[])),interns:arr(await api(endpoints.interns).catch(()=>[]))}
  }
}catch(x){error.value=x.message}}
async function syncAttendance(){try{const r=await api(endpoints.syncAttendance,{method:"POST",body:""});error.value=`تمت المزامنة: ${r.fileNumbersFound??r.FileNumbersFound} FileNo`}catch(x){error.value=x.message}}
onMounted(async()=>{await loadMe();if(me.value)await navigate("dashboard")});
</script>

<template>
<div v-if="loading" class="center">جاري التحميل...</div>
<div v-else-if="!me" class="auth">
  <section class="identity"><img src="/kfmc-logo.png"><span>KFMC Internship Portal</span><h1>بوابة التدريب<br>مدينة الملك فهد الطبية</h1><p>لوحة موحّدة للحضور والمشاريع والمهام والتقييمات والتواصل.</p></section>
  <section class="authbox">
    <div class="tabs"><button :class="{active:authMode==='login'}" @click="authMode='login'">تسجيل الدخول</button><button :class="{active:authMode==='register'}" @click="authMode='register'">إنشاء حساب</button></div>
    <form v-if="authMode==='login'" @submit.prevent="login"><h2>مرحبًا بعودتك</h2><label>البريد<input name="email" type="email" required></label><label>كلمة المرور<input name="password" type="password" required></label><p class="msg">{{authMsg}}</p><button class="primary">دخول</button></form>
    <form v-else @submit.prevent="register"><h2>تسجيل متدرب</h2><label>FileNo<input id="vfno" name="fileNo" required></label><button type="button" class="secondary" @click="checkFileNo">تحقق</button><p class="msg">{{authMsg}}</p><template v-if="eligible"><label>الاسم<input name="fullName" required></label><label>البريد<input name="email" type="email" required></label><label>الجوال<input name="phone"></label><label>كلمة المرور<input name="password" type="password" minlength="8" required></label><button class="primary">إنشاء الحساب</button></template></form>
  </section>
</div>
<div v-else class="shell">
  <aside><div class="logo"><img src="/kfmc-logo.png"></div><div class="who"><b>{{me.fullName||me.FullName}}</b><small>{{role}}</small></div><nav><button v-for="[k,l,I] in menus[role]" :key="k" :class="{active:view===k}" @click="navigate(k)"><component :is="I" :size="17"/>{{l}}</button></nav><button class="logout" @click="logout"><LogOut :size="17"/>تسجيل الخروج</button></aside>
  <main><header><div><small>بوابة التدريب</small><h2>{{({dashboard:'الرئيسية',attendance:'الحضور',tasks:'المهام',projects:'المشاريع',reviews:'التقييمات',tickets:'التذاكر',announcements:'الإعلانات',notifications:'الإشعارات',interns:'المتدربون','attendance-sync':'مزامنة الحضور',system:'النظام'})[view]}}</h2></div><span class="online">● متصل</span></header>
  <div class="content">
    <div v-if="error" class="msg">{{error}}</div>
    <template v-if="view==='dashboard'">
      <section class="hero"><div><small>KFMC Internship Portal</small><h1>مرحبًا، {{me.fullName||me.FullName}}</h1><p>لوحة عمل مركزة لمتابعة برنامج التدريب.</p></div><b>{{role}}</b></section>
      <div class="metrics" v-if="data.projects">
        <div class="metric"><span>المشاريع</span><b>{{data.projects.length}}</b></div>
        <div class="metric"><span>{{role==='Intern'?'المهام':'المتدربون'}}</span><b>{{role==='Intern'?data.tasks.length:data.interns.length}}</b></div>
        <div class="metric"><span>التذاكر</span><b>{{data.tickets.length}}</b></div>
        <div class="metric"><span>الإشعارات</span><b>{{data.notifications.length}}</b></div>
      </div>
    </template>
    <section v-else-if="view==='attendance-sync'" class="card"><h3>مزامنة الحضور</h3><p>يتم استخدام SQL المحلي للتسجيل السريع.</p><button class="primary" @click="syncAttendance">مزامنة الآن</button></section>
    <section v-else-if="view==='system'" class="card"><h3>النظام والصلاحيات</h3><p>Intern · Manager · Admin · Senior Developer · IT · HR</p></section>
    <section v-else class="card"><h3>{{view}}</h3><div class="tablewrap"><table><tbody><tr v-for="(x,i) in data" :key="i"><td v-for="(val,key) in x" :key="key" v-show="typeof val!=='object'">{{key}}</td><td>{{x.title||x.Title||x.fullName||x.FullName||x.projectName||x.ProjectName||x.fileNo||x.FileNo||'سجل'}}</td><td>{{x.status||x.Status||x.email||x.Email||''}}</td></tr></tbody></table></div><p v-if="!data.length" class="empty">لا توجد بيانات.</p></section>
  </div></main>
</div>
</template>
