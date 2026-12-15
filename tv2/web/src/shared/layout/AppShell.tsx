import {useEffect,useId,useRef,useState,useSyncExternalStore,type ReactNode} from 'react';
import {NavLink,useLocation} from 'react-router-dom';
import {ArrowUpRight,BriefcaseBusiness,ChevronRight,Compass,FileText,GraduationCap,LayoutDashboard,Menu,ShieldCheck,Sparkles,UserRound,X} from 'lucide-react';

const mobileQuery='(max-width: 650px)';
function subscribeMobile(listener:()=>void) {
 const query=window.matchMedia(mobileQuery);
 query.addEventListener('change',listener);
 return ()=>query.removeEventListener('change',listener);
}
function mobileSnapshot(){return window.matchMedia(mobileQuery).matches;}

export function AppShell({children,devUser,onDevUser}:{children:ReactNode;devUser?:string;onDevUser?:(id:string)=>void}) {
 const [open,setOpen]=useState(false);const location=useLocation();const sidebarId=useId();const sidebar=useRef<HTMLElement>(null);const menuButton=useRef<HTMLButtonElement>(null);
 const mobile=useSyncExternalStore(subscribeMobile,mobileSnapshot,()=>false);
 useEffect(()=>{if(!mobile)setOpen(false);},[mobile]);
 useEffect(()=>{
  if(!open||!mobile)return;
  const panel=sidebar.current;if(!panel)return;
  const overflow=document.body.style.overflow;const returnFocus=menuButton.current;
  document.body.style.overflow='hidden';panel.querySelector<HTMLElement>('.mobile-close')?.focus();
  const key=(event:KeyboardEvent)=>{
   if(event.key==='Escape'){event.preventDefault();setOpen(false);return;}
   if(event.key!=='Tab')return;
   const items=Array.from(panel.querySelectorAll<HTMLElement>('a[href],button:not(:disabled)'));
   const first=items[0],last=items.at(-1);if(!first)return;
   if(!panel.contains(document.activeElement)){event.preventDefault();(event.shiftKey?last:first)?.focus();}
   else if(event.shiftKey&&document.activeElement===first){event.preventDefault();last?.focus();}
   else if(!event.shiftKey&&document.activeElement===last){event.preventDefault();first.focus();}
  };
  document.addEventListener('keydown',key);
  return()=>{document.removeEventListener('keydown',key);document.body.style.overflow=overflow;returnFocus?.focus();};
 },[open,mobile]);
 return <div className="app-shell">
  <a className="skip-link" href="#main">Đến nội dung chính</a>
  <aside ref={sidebar} id={sidebarId} className={'sidebar '+(open?'open':'')} inert={mobile&&!open} aria-hidden={mobile&&!open?true:undefined} role={mobile&&open?'dialog':undefined} aria-modal={mobile&&open?true:undefined} aria-label="Điều hướng sinh viên">
   <NavLink to="/student/profile" className="brand" onClick={()=>setOpen(false)}><span className="brand-icon"><GraduationCap size={25}/></span>intern<span className="brand-light">hub</span><span className="brand-dot">.</span></NavLink>
   <button type="button" className="mobile-close icon-button" aria-label="Đóng menu" onClick={()=>setOpen(false)}><X/></button>
   <div className="workspace-label">KHÔNG GIAN SINH VIÊN</div>
   <nav aria-label="Điều hướng chính">
    <div className="nav-unavailable" title="TV5 tích hợp route khám phá"><Compass size={19}/>Khám phá thực tập<span className="soon-dot"/></div>
    <div className="nav-group-label">HỒ SƠ CỦA BẠN</div>
    <NavLink onClick={()=>setOpen(false)} to="/student/profile"><UserRound size={19}/>Hồ sơ cá nhân</NavLink>
    <NavLink onClick={()=>setOpen(false)} to="/student/cvs"><FileText size={19}/>Quản lý CV<span className="nav-label">PDF</span></NavLink>
    <div className="nav-unavailable" title="TV4 tích hợp route ứng tuyển"><BriefcaseBusiness size={19}/>Đơn ứng tuyển</div>
    <div className="nav-unavailable" title="TV5 tích hợp route gợi ý"><Sparkles size={19}/>Gợi ý dành cho bạn</div>
   </nav>
   <div className="sidebar-bottom"><div className="journey-card"><div className="orbit"><GraduationCap size={28}/><span/><span/></div><h3>Bước đầu sự nghiệp,<br/>bắt đầu từ bạn.</h3><p>Một hồ sơ chỉn chu mở ra<br/>nhiều cơ hội mới.</p><NavLink to="/student/profile">Hoàn thiện hồ sơ <ArrowUpRight size={15}/></NavLink></div><div className="private-label"><ShieldCheck size={15}/>Dữ liệu cá nhân được bảo vệ</div></div>
  </aside>
  {open&&mobile&&<button type="button" tabIndex={-1} className="sidebar-overlay" aria-label="Đóng menu" onClick={()=>setOpen(false)}/>}
  <div className="app-main" inert={mobile&&open}>
   <header className="topbar"><div className="breadcrumbs"><button ref={menuButton} type="button" className="icon-button menu-toggle" aria-label="Mở menu" aria-controls={sidebarId} aria-expanded={open&&mobile} onClick={()=>setOpen(true)}><Menu/></button><LayoutDashboard size={17}/><span>Không gian sinh viên</span><ChevronRight size={15}/><strong>{location.pathname.includes('/cvs')?'Quản lý CV':'Hồ sơ cá nhân'}</strong></div><div className="topbar-right"><span className="term-badge">Kỳ thực tập 2026</span><span className="top-avatar"><UserRound size={18}/></span></div></header>
   {devUser&&onDevUser&&<div className="dev-banner"><span>Môi trường phát triển · Danh tính hư cấu</span><select aria-label="Danh tính phát triển" value={devUser} onChange={e=>onDevUser(e.target.value)}><option value="10000000-0000-0000-0000-000000000001">Sinh viên demo 1</option><option value="10000000-0000-0000-0000-000000000002">Sinh viên demo 2</option></select></div>}
   <main id="main" tabIndex={-1}>{children}</main>
   <footer className="footer"><span>InternHub · Kết nối cơ hội, khởi đầu tương lai.</span><span>Thông tin kỹ năng do sinh viên tự khai</span></footer>
  </div>
 </div>;
}
