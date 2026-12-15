import {useState} from 'react';
import {createBrowserRouter,Navigate,Outlet,RouterProvider} from 'react-router-dom';
import {configureApi} from './shared/api/client';
import {AppShell} from './shared/layout/AppShell';
import {studentRoutes} from './features/students/routes';
import {StudentOwnerProvider} from './shared/layout/StudentOwnerContext';
const devEnabled=import.meta.env.DEV&&import.meta.env.VITE_ENABLE_DEV_AUTH==='true';

function DevShell() {
 const [devUser,setDevUser]=useState('10000000-0000-0000-0000-000000000001');
 configureApi({getDevUser:()=>devUser});
 return <StudentOwnerProvider userId={devUser}><AppShell devUser={devUser} onDevUser={setDevUser}><Outlet key={devUser}/></AppShell></StudentOwnerProvider>;
}
const router=devEnabled?createBrowserRouter([{element:<DevShell/>,children:[
 ...studentRoutes,{path:'*',element:<Navigate replace to="/student/profile"/>},
]}]):null;
export function App() {
 if(!router)return <div className="standalone-gate"><h1>InternHub · M2</h1><p>Đây là gói module sinh viên. Tích hợp các trang với phiên đăng nhập M1 để sử dụng.</p><p>Chạy bản xem thử bằng hướng dẫn trong README, với DevAuth chỉ ở Development.</p></div>;
 return <RouterProvider router={router}/>;
}
