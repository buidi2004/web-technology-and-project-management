import {FileClock,RotateCcw,Trash2} from 'lucide-react';
import {Button} from '../../shared/components/ui';
import type {ProfileDraft} from './profileDraftStorage';

const time=(value:number)=>new Intl.DateTimeFormat('vi-VN',{dateStyle:'short',timeStyle:'short',timeZone:'Asia/Bangkok'}).format(value);
export function ProfileDraftNotice({pending,currentVersion,savedAt,error,onRestore,onDiscard}:{pending:ProfileDraft|null;currentVersion:number;savedAt:number|null;error:string;onRestore:()=>void;onDiscard:()=>void}) {
 return <>
  {pending?<section className="draft-notice" aria-label="Bản nháp hồ sơ"><FileClock size={22}/><div><strong>Bạn có một bản nháp chưa lưu</strong><p>Lưu trên trình duyệt này lúc {time(pending.savedAt)}. Khôi phục để tiếp tục chỉnh sửa hoặc bỏ nháp.</p>{pending.form.expectedVersion!==currentVersion&&<p className="draft-warning">Hồ sơ trên hệ thống đã thay đổi. Hãy kiểm tra kỹ nội dung sau khi khôi phục trước khi lưu.</p>}<div className="draft-actions"><Button type="button" variant="secondary" onClick={onRestore}><RotateCcw size={15}/>Khôi phục nháp</Button><Button type="button" variant="ghost" onClick={onDiscard}><Trash2 size={15}/>Bỏ nháp</Button></div></div></section>:
   savedAt?<div className="draft-saved"><FileClock size={16}/><span aria-live="polite">Đã lưu nháp lúc {time(savedAt)} · Chỉ trên trình duyệt này, chưa gửi lên hệ thống.</span><button type="button" className="text-link" onClick={onDiscard}>Bỏ bản nháp</button></div>:<p className="draft-hint">Thay đổi được tự lưu nháp trên trình duyệt này theo tài khoản, tối đa 30 ngày.</p>}
  {error&&<p className="draft-warning" role="alert">{error}</p>}
 </>;
}
