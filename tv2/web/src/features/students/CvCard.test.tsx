import {render,screen} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {expect,it,vi} from 'vitest';
import {CvCard} from './CvCard';
import {studentsApi} from './api';
const cv={cvId:'a',studentUserId:'demo',originalFilename:'CV demo.pdf',sizeBytes:1200,createdAt:'2026-12-12T00:00:00Z',archivedAt:null};
function props(){return {cv,defaultCvId:null,busy:false,usageRevision:0,onPreview:vi.fn(),onDownload:vi.fn(),onDefault:vi.fn(),onArchive:vi.fn(),onDelete:vi.fn()};}
it('explains used CV and disables deletion while keeping archive available',async()=>{
 vi.spyOn(studentsApi,'usage').mockResolvedValue({cvId:'a',isReferenced:true,canDelete:false});render(<CvCard {...props()}/>);
 expect(await screen.findByText('Đã dùng trong đơn')).toBeInTheDocument();await userEvent.click(screen.getByLabelText('Thao tác với CV demo.pdf'));
 expect(screen.getByRole('button',{name:'Xóa CV'})).toBeDisabled();expect(screen.getByRole('button',{name:'Lưu trữ'})).toBeEnabled();
});
it('allows deletion only after unused status is known',async()=>{
 vi.spyOn(studentsApi,'usage').mockResolvedValue({cvId:'a',isReferenced:false,canDelete:true});const p=props();render(<CvCard {...p}/>);
 await screen.findByText('Chưa dùng trong đơn');await userEvent.click(screen.getByLabelText('Thao tác với CV demo.pdf'));await userEvent.click(screen.getByRole('button',{name:'Xóa CV'}));expect(p.onDelete).toHaveBeenCalledOnce();
});
it('allows retry when reference status cannot be loaded',async()=>{
 vi.spyOn(studentsApi,'usage').mockRejectedValueOnce(new TypeError('network')).mockResolvedValueOnce({cvId:'a',isReferenced:true,canDelete:false});render(<CvCard {...props()}/>);
 await userEvent.click(await screen.findByText('Thử lại kiểm tra sử dụng'));expect(await screen.findByText('Đã dùng trong đơn')).toBeInTheDocument();
});
it('restores archived CV even when referenced and explains the active quota',async()=>{
 vi.spyOn(studentsApi,'usage').mockResolvedValue({cvId:'a',isReferenced:true,canDelete:false});
 const onRestore=vi.fn();const p={...props(),cv:{...cv,archivedAt:'2026-12-13T00:00:00Z'},onRestore};const view=render(<CvCard {...p}/>);
 await screen.findByText('Đã dùng trong đơn');await userEvent.click(screen.getByRole('button',{name:'Bỏ lưu trữ CV demo.pdf'}));expect(onRestore).toHaveBeenCalledOnce();
 view.rerender(<CvCard {...p} restoreDisabled/>);expect(screen.getByRole('button',{name:'Bỏ lưu trữ CV demo.pdf'})).toBeDisabled();expect(screen.getByRole('button',{name:'Bỏ lưu trữ CV demo.pdf'})).toHaveAttribute('title',expect.stringContaining('3 CV'));
});
it('uses the owner display name and note but keeps file actions tied to the original filename',async()=>{
 vi.spyOn(studentsApi,'usage').mockResolvedValue({cvId:'a',isReferenced:false,canDelete:true});const onEdit=vi.fn();render(<CvCard {...props()} cv={{...cv,displayName:'CV React',privateNote:'Ghi chú <script> riêng'}} onEdit={onEdit}/>);
 expect(screen.getByRole('heading',{name:'CV React'})).toBeVisible();expect(screen.getByText('Tệp gốc: CV demo.pdf')).toBeVisible();expect(screen.getByText('Ghi chú <script> riêng')).toBeVisible();expect(screen.getByRole('button',{name:'Tải xuống CV demo.pdf'})).toBeEnabled();
 await userEvent.click(screen.getByLabelText('Thao tác với CV demo.pdf'));await userEvent.click(screen.getByRole('button',{name:'Đổi tên & ghi chú'}));expect(onEdit).toHaveBeenCalledOnce();
});
