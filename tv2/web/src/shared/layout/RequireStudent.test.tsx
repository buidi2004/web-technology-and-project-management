import {render,screen} from '@testing-library/react';
import {MemoryRouter,Route,Routes,useLocation} from 'react-router-dom';
import {expect,it} from 'vitest';
import {RequireStudent,type AuthSession} from './RequireStudent';
import {useState} from 'react';
import {useStudentOwner} from './StudentOwnerContext';
function Location(){return <span>{useLocation().search}</span>;}
function setup(session:AuthSession|null,loading=false){render(<MemoryRouter initialEntries={['/student/cvs?tab=active']}><Routes><Route path="/student/cvs" element={<RequireStudent session={session} loading={loading}><span>Nội dung sinh viên</span></RequireStudent>}/><Route path="/login" element={<Location/>}/></Routes></MemoryRouter>);}
it('returns a protected internal URL to the M1 login route',async()=>{setup(null);expect(await screen.findByText('?returnUrl=%2Fstudent%2Fcvs%3Ftab%3Dactive')).toBeInTheDocument();});
it('allows the student role',()=>{setup({userId:'fixture',role:'STUDENT'});expect(screen.getByText('Nội dung sinh viên')).toBeInTheDocument();});
it.each(['EMPLOYER','SCHOOL_ADMIN','SYSTEM_ADMIN'] as const)('does not expose student screens to %s',role=>{setup({userId:'fixture',role});expect(screen.getByRole('alert')).toHaveTextContent('sinh viên');expect(screen.queryByText('Nội dung sinh viên')).toBeNull();});
it('waits for the real auth store before redirecting',()=>{setup(null,true);expect(screen.getByRole('status')).toHaveTextContent('kiểm tra phiên');});
it('provides trusted owner identity and remounts profile state when M1 switches account',()=>{
 function Form(){const owner=useStudentOwner();const [initialOwner]=useState(owner);return <span>{owner}:{initialOwner}</span>;}
 const view=render(<MemoryRouter><RequireStudent session={{userId:'a',role:'STUDENT'}}><Form/></RequireStudent></MemoryRouter>);expect(screen.getByText('a:a')).toBeVisible();
 view.rerender(<MemoryRouter><RequireStudent session={{userId:'b',role:'STUDENT'}}><Form/></RequireStudent></MemoryRouter>);expect(screen.getByText('b:b')).toBeVisible();expect(screen.queryByText('b:a')).not.toBeInTheDocument();
});
