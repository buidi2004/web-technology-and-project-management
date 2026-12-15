import {render,screen} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {expect,it,vi} from 'vitest';
import {CvMetadataDialog} from './CvMetadataDialog';
const cv={cvId:'a',studentUserId:'owner',originalFilename:'original.pdf',sizeBytes:1000,createdAt:'2026-12-12T00:00:00Z',archivedAt:null,displayName:'CV cũ',privateNote:'Ghi chú cũ'};
it('edits owner metadata and sends the current version while retaining the original filename',async()=>{
 const onSave=vi.fn().mockResolvedValue(undefined);render(<CvMetadataDialog cv={cv} version={4} busy={false} error="" onClose={vi.fn()} onSave={onSave}/>);
 expect(screen.getByText('original.pdf')).toBeVisible();const name=screen.getByLabelText('Tên hiển thị CV');const note=screen.getByLabelText('Ghi chú riêng');expect(name).toHaveAttribute('maxlength','100');expect(note).toHaveAttribute('maxlength','1000');
 await userEvent.clear(name);await userEvent.type(name,'  CV React  ');await userEvent.clear(note);await userEvent.type(note,'  Dùng riêng  ');await userEvent.click(screen.getByRole('button',{name:'Lưu thông tin CV'}));expect(onSave).toHaveBeenCalledWith({displayName:'CV React',privateNote:'Dùng riêng',expectedVersion:4});
});
it('allows clearing both optional fields and blocks busy dialog dismissal',async()=>{
 const onClose=vi.fn();const onSave=vi.fn().mockResolvedValue(undefined);const props={cv,version:4,busy:false,error:'',onClose,onSave};const view=render(<CvMetadataDialog {...props}/>);
 await userEvent.clear(screen.getByLabelText('Tên hiển thị CV'));await userEvent.clear(screen.getByLabelText('Ghi chú riêng'));await userEvent.click(screen.getByRole('button',{name:'Lưu thông tin CV'}));expect(onSave).toHaveBeenCalledWith({displayName:null,privateNote:null,expectedVersion:4});
 view.rerender(<CvMetadataDialog {...props} busy error="Phiên bản đã thay đổi"/>);expect(screen.getByLabelText('Tên hiển thị CV')).toBeDisabled();expect(screen.getByRole('alert')).toHaveTextContent('Phiên bản');await userEvent.keyboard('{Escape}');expect(onClose).not.toHaveBeenCalled();
});
