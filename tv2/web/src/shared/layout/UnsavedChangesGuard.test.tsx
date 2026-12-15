import {useState} from 'react';
import {render,screen} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {createMemoryRouter,Link,RouterProvider,useNavigate} from 'react-router-dom';
import {expect,it} from 'vitest';
import {UnsavedChangesGuard} from './UnsavedChangesGuard';
function Editing(){const [dirty,setDirty]=useState(true);const navigate=useNavigate();return <><UnsavedChangesGuard when={dirty}/><Link to="/student/cvs">Đi đến CV</Link><button onClick={()=>setDirty(false)}>Lưu hồ sơ mẫu</button><button onClick={()=>navigate(-1)}>Quay lại</button></>;}
function setup(back=false){const router=createMemoryRouter([{path:'/student/profile',element:<Editing/>},{path:'/student/cvs',element:<h1>Kho CV mẫu</h1>}],{initialEntries:back?['/student/cvs','/student/profile']:['/student/profile']});return render(<RouterProvider router={router}/>);}
it('keeps the form when navigation is cancelled',async()=>{setup();await userEvent.click(screen.getByText('Đi đến CV'));await userEvent.click(await screen.findByText('Ở lại chỉnh sửa'));expect(screen.getByText('Lưu hồ sơ mẫu')).toBeInTheDocument();expect(screen.queryByText('Kho CV mẫu')).toBeNull();});
it('continues the intended navigation only when discarding is confirmed',async()=>{setup();await userEvent.click(screen.getByText('Đi đến CV'));await userEvent.click(await screen.findByText('Rời trang, bỏ thay đổi'));expect(await screen.findByText('Kho CV mẫu')).toBeInTheDocument();});
it('does not prompt after changes have been saved',async()=>{setup();await userEvent.click(screen.getByText('Lưu hồ sơ mẫu'));await userEvent.click(screen.getByText('Đi đến CV'));expect(await screen.findByText('Kho CV mẫu')).toBeInTheDocument();expect(screen.queryByRole('dialog')).toBeNull();});
it('protects browser history back as well as links',async()=>{setup(true);await userEvent.click(screen.getByText('Quay lại'));expect(await screen.findByRole('dialog')).toHaveTextContent('chưa lưu');await userEvent.click(screen.getByText('Ở lại chỉnh sửa'));expect(screen.getByText('Lưu hồ sơ mẫu')).toBeInTheDocument();});
it('protects reload only while dirty and removes the listener on unmount',()=>{const view=setup();const dirty=new Event('beforeunload',{cancelable:true});window.dispatchEvent(dirty);expect(dirty.defaultPrevented).toBe(true);view.unmount();const clean=new Event('beforeunload',{cancelable:true});window.dispatchEvent(clean);expect(clean.defaultPrevented).toBe(false);});
