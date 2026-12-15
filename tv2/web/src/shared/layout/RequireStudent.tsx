import type {ReactNode} from 'react';
import {Navigate,useLocation} from 'react-router-dom';
import {safeReturnUrl} from '../api/client';
import {ErrorState,Loading} from '../components/ui';
import {StudentOwnerProvider} from './StudentOwnerContext';
export interface AuthSession {userId:string;role:'STUDENT'|'EMPLOYER'|'SCHOOL_ADMIN'|'SYSTEM_ADMIN'}
export function RequireStudent({session,loading=false,children}:{session:AuthSession|null;loading?:boolean;children:ReactNode}) {
 const location=useLocation();
 if(loading)return <Loading label="Đang kiểm tra phiên đăng nhập…"/>;
 if(!session)return <Navigate replace to={`/login?returnUrl=${encodeURIComponent(safeReturnUrl(location.pathname+location.search))}`}/>;
 if(session.role!=='STUDENT')return <ErrorState message="Trang này dành cho tài khoản sinh viên."/>;
 return <StudentOwnerProvider key={session.userId} userId={session.userId}>{children}</StudentOwnerProvider>;
}
