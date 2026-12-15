import {render,screen,waitFor} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {expect,it,vi} from 'vitest';
import {ErrorState,Modal} from './ui';
import {validatePdfSelection} from './FileUpload';
import {useState} from 'react';
it('rejects files larger than 5 MiB',()=>expect(validatePdfSelection(new File([new Uint8Array(5*1024*1024+1)],'cv.pdf',{type:'application/pdf'}))).toContain('5 MiB'));
it('rejects an executable disguised by MIME',()=>expect(validatePdfSelection(new File(['bytes'],'cv.exe',{type:'application/pdf'}))).not.toBeNull());
it('rejects empty PDF',()=>expect(validatePdfSelection(new File([],'cv.pdf',{type:'application/pdf'}))).toContain('trống'));
it('focuses a modal, closes by Escape and restores focus',async()=>{const onClose=vi.fn();const trigger=document.createElement('button');document.body.append(trigger);trigger.focus();const view=render(<Modal title="Xác nhận" onClose={onClose}><button>Thao tác</button></Modal>);expect(screen.getByLabelText('Đóng hộp thoại')).toHaveFocus();await userEvent.keyboard('{Escape}');expect(onClose).toHaveBeenCalledOnce();view.unmount();await waitFor(()=>expect(trigger).toHaveFocus());trigger.remove();});
it('does not close a busy modal by Escape',async()=>{const onClose=vi.fn();render(<Modal title="Đang gửi" onClose={onClose} busy><button disabled>Gửi</button></Modal>);await userEvent.keyboard('{Escape}');expect(onClose).not.toHaveBeenCalled();});
it('retry inside a form does not submit unsaved data',async()=>{
 const submit=vi.fn((event:React.FormEvent)=>event.preventDefault());const retry=vi.fn();
 render(<form onSubmit={submit}><ErrorState message="Dữ liệu cũ" onRetry={retry}/></form>);
 await userEvent.click(screen.getByRole('button',{name:'Tải lại dữ liệu'}));expect(retry).toHaveBeenCalledOnce();expect(submit).not.toHaveBeenCalled();
});
it('preserves the opening focus across busy and callback changes',async()=>{
 const trigger=document.createElement('button');document.body.append(trigger);trigger.focus();
 const view=render(<Modal title="Tải CV" onClose={vi.fn()}><button>Tải lên</button></Modal>);
 view.rerender(<Modal title="Tải CV" onClose={vi.fn()} busy><button disabled>Đang tải</button></Modal>);
 view.rerender(<Modal title="Tải CV" onClose={vi.fn()}><button>Tải lên</button></Modal>);
 view.unmount();await waitFor(()=>expect(trigger).toHaveFocus());trigger.remove();
});
it('keeps textarea in the modal keyboard loop',async()=>{
 render(<Modal title="Lý do" onClose={vi.fn()}><textarea aria-label="Lý do"/></Modal>);
 await userEvent.keyboard('{Shift>}{Tab}{/Shift}');expect(screen.getByRole('textbox')).toHaveFocus();
 await userEvent.keyboard('{Tab}');expect(screen.getByLabelText('Đóng hộp thoại')).toHaveFocus();
});
it('Escape closes only the top nested dialog and restores outer focus',async()=>{
 const outer=vi.fn();const inner=vi.fn();
 function Nested(){const [open,setOpen]=useState(false);return <Modal title="Ứng tuyển" onClose={outer}><button onClick={()=>setOpen(true)}>Mở CV</button>{open&&<Modal title="Bản xem trước" onClose={()=>{inner();setOpen(false);}}><p>PDF</p></Modal>}</Modal>;}
 render(<Nested/>);await userEvent.click(screen.getByText('Mở CV'));await userEvent.keyboard('{Escape}');
 expect(inner).toHaveBeenCalledOnce();expect(outer).not.toHaveBeenCalled();expect(screen.getByText('Mở CV')).toHaveFocus();expect(getComputedStyle(document.body).overflow).toBe('hidden');
});
