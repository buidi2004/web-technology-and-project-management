import {act,render,screen} from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import {afterEach,beforeEach,expect,it,vi} from 'vitest';
import {StrictMode} from 'react';
import * as client from '../../shared/api/client';
import {CvPreviewDialog} from './CvPreviewDialog';
const cv={cvId:'a',studentUserId:'demo',originalFilename:'CV demo.pdf',sizeBytes:1200,createdAt:'2026-12-12T00:00:00Z',archivedAt:null};
beforeEach(()=>{
 class TestURL extends URL {static createObjectURL=vi.fn(()=> 'blob:private-preview');static revokeObjectURL=vi.fn();}
 vi.stubGlobal('URL',TestURL);
});
afterEach(()=>vi.unstubAllGlobals());
it('renders a private blob and revokes it on close',async()=>{
 vi.spyOn(client,'getCvFile').mockResolvedValue(new Blob(['PDF'],{type:'application/pdf'}));
 const view=render(<CvPreviewDialog cv={cv} onClose={vi.fn()}/>);
 expect(await screen.findByTitle('Bản xem trước CV demo.pdf')).toHaveAttribute('src','blob:private-preview#view=FitH');
 view.unmount();expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-preview');
});
it('cancels a pending request and never creates a late blob after closing',async()=>{
 let resolve!:(value:Blob)=>void;const get=vi.spyOn(client,'getCvFile').mockImplementation(()=>new Promise(r=>{resolve=r;}));
 const create=URL.createObjectURL;const view=render(<CvPreviewDialog cv={cv} onClose={vi.fn()}/>);view.unmount();
 expect(get.mock.calls[0][1]?.aborted).toBe(true);await act(async()=>resolve(new Blob(['PDF'],{type:'application/pdf'})));
 expect(create).not.toHaveBeenCalled();
});
it('offers retry for failed preview without a public file URL',async()=>{
 vi.spyOn(client,'getCvFile').mockRejectedValueOnce(new TypeError('network')).mockResolvedValueOnce(new Blob(['PDF'],{type:'application/pdf'}));
 render(<CvPreviewDialog cv={cv} onClose={vi.fn()}/>);await userEvent.click(await screen.findByText('Tải lại dữ liệu'));
 expect(await screen.findByTitle('Bản xem trước CV demo.pdf')).toHaveAttribute('src','blob:private-preview#view=FitH');
});
it('ignores the cancelled StrictMode probe and renders only the active PDF response',async()=>{
 const resolvers:((blob:Blob)=>void)[]=[];const get=vi.spyOn(client,'getCvFile').mockImplementation(()=>new Promise(resolve=>resolvers.push(resolve)));
 const active=new Blob(['%PDF-active'],{type:'application/pdf'});render(<StrictMode><CvPreviewDialog cv={cv} onClose={vi.fn()}/></StrictMode>);
 expect(get).toHaveBeenCalledTimes(2);expect(get.mock.calls[0][1]?.aborted).toBe(true);expect(get.mock.calls[1][1]?.aborted).toBe(false);
 await act(async()=>resolvers[0](new Blob([],{type:'application/pdf'})));expect(URL.createObjectURL).not.toHaveBeenCalled();
 await act(async()=>resolvers[1](active));expect(await screen.findByTitle('Bản xem trước CV demo.pdf')).toHaveAttribute('src','blob:private-preview#view=FitH');expect(URL.createObjectURL).toHaveBeenCalledExactlyOnceWith(active);
});
