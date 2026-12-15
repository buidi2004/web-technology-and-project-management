import {render,screen,waitFor} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {MemoryRouter} from 'react-router-dom';
import {expect,it,vi} from 'vitest';
import {CvPicker} from './CvPicker';
import {studentsApi} from './api';
import * as client from '../../shared/api/client';
import {Modal} from '../../shared/components/ui';
import {afterEach} from 'vitest';
afterEach(()=>vi.unstubAllGlobals());
const cv={cvId:'a',studentUserId:'demo',originalFilename:'CV demo.pdf',sizeBytes:1200,createdAt:'2026-12-12T00:00:00Z',archivedAt:null};
it('only requests active CVs and emits controlled selection',async()=>{
 const query=vi.spyOn(studentsApi,'cvs').mockResolvedValue({items:[cv],page:1,pageSize:20,totalItems:1});const change=vi.fn();render(<MemoryRouter><CvPicker value={null} onChange={change}/></MemoryRouter>);
 await userEvent.click(await screen.findByRole('radio'));expect(change).toHaveBeenCalledWith('a');expect(query.mock.calls[0][0]).toBe(false);
});
it('clears an archived or missing selection',async()=>{vi.spyOn(studentsApi,'cvs').mockResolvedValue({items:[],page:1,pageSize:20,totalItems:0});const change=vi.fn();render(<MemoryRouter><CvPicker value="gone" onChange={change}/></MemoryRouter>);await waitFor(()=>expect(change).toHaveBeenCalledWith(null));expect(screen.getByRole('link')).toHaveAttribute('href','/student/cvs');});
it('disables selection while an application submits',async()=>{vi.spyOn(studentsApi,'cvs').mockResolvedValue({items:[cv],page:1,pageSize:20,totalItems:1});render(<MemoryRouter><CvPicker value="a" onChange={vi.fn()} disabled/></MemoryRouter>);expect(await screen.findByRole('radio')).toBeDisabled();});
it('offers a retry after a network error',async()=>{vi.spyOn(studentsApi,'cvs').mockRejectedValueOnce(new TypeError('network')).mockResolvedValueOnce({items:[cv],page:1,pageSize:20,totalItems:1});render(<MemoryRouter><CvPicker value={null} onChange={vi.fn()}/></MemoryRouter>);await userEvent.click(await screen.findByText('Tải lại dữ liệu'));expect(await screen.findByRole('radio')).toBeInTheDocument();});
it('previews inside an application dialog without selecting a CV or closing the parent',async()=>{
 class TestURL extends URL {static createObjectURL=vi.fn(()=> 'blob:picker-preview');static revokeObjectURL=vi.fn();}vi.stubGlobal('URL',TestURL);
 vi.spyOn(studentsApi,'cvs').mockResolvedValue({items:[cv],page:1,pageSize:20,totalItems:1});vi.spyOn(client,'getCvFile').mockResolvedValue(new Blob(['PDF'],{type:'application/pdf'}));const change=vi.fn(),close=vi.fn();
 render(<MemoryRouter><Modal title="Ứng tuyển mẫu" onClose={close}><CvPicker value={null} onChange={change}/></Modal></MemoryRouter>);
 const preview=await screen.findByRole('button',{name:'Xem trước CV demo.pdf'});await userEvent.click(preview);expect(await screen.findByTitle('Bản xem trước CV demo.pdf')).toHaveAttribute('src','blob:picker-preview#view=FitH');expect(change).not.toHaveBeenCalled();
 await userEvent.keyboard('{Escape}');expect(screen.getByRole('dialog',{name:'Ứng tuyển mẫu'})).toBeInTheDocument();expect(close).not.toHaveBeenCalled();expect(preview).toHaveFocus();expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:picker-preview');
});
it('shows the owner label but strips all private metadata from the M4 onLoaded callback',async()=>{
 const owned={...cv,displayName:'CV React riêng',privateNote:'SECRET NOTE'};vi.spyOn(studentsApi,'cvs').mockResolvedValue({items:[owned],page:1,pageSize:20,totalItems:1});const loaded=vi.fn();const change=vi.fn();
 render(<MemoryRouter><CvPicker value={null} onChange={change} onLoaded={loaded}/></MemoryRouter>);expect(await screen.findByText('CV React riêng')).toBeVisible();expect(screen.queryByText('SECRET NOTE')).not.toBeInTheDocument();expect(loaded).toHaveBeenCalledWith([cv]);
 await userEvent.click(screen.getByRole('radio'));expect(change).toHaveBeenCalledWith('a');
});
