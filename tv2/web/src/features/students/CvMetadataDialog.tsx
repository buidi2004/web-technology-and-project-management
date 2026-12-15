import {useState,type FormEvent} from 'react';
import {LockKeyhole,Save} from 'lucide-react';
import type {CvMetadataInput,OwnerCv} from '../../shared/api/types';
import {Button,ErrorState,FormField,Input,Modal} from '../../shared/components/ui';

export function CvMetadataDialog({cv,version,busy,error,onClose,onSave,onReload}:{cv:OwnerCv;version:number;busy:boolean;error:string;onClose:()=>void;onSave:(input:CvMetadataInput)=>Promise<void>;onReload?:()=>void}) {
 const [name,setName]=useState(cv.displayName??'');const [note,setNote]=useState(cv.privateNote??'');
 const dirty=name!==(cv.displayName??'')||note!==(cv.privateNote??'');
 function submit(event:FormEvent){event.preventDefault();if(dirty&&!busy)void onSave({displayName:name.trim()||null,privateNote:note.trim()||null,expectedVersion:version});}
 return <Modal title="Tên hiển thị và ghi chú CV" onClose={onClose} busy={busy}>
  <p className="dialog-description break-word">Tệp gốc: <strong>{cv.originalFilename}</strong></p>
  <form onSubmit={submit}><fieldset disabled={busy}>
   <FormField label="Tên hiển thị CV" hint="Không bắt buộc. Để trống để dùng tên tệp gốc.">{props=><Input {...props} value={name} onChange={event=>setName(event.target.value)} maxLength={100} placeholder="Ví dụ: CV Frontend React" autoComplete="off"/>}</FormField>
   <FormField label="Ghi chú riêng" hint="Chỉ bạn xem được ghi chú này. Không gửi kèm khi ứng tuyển.">{props=><><textarea {...props} className="input" rows={4} maxLength={1000} value={note} onChange={event=>setNote(event.target.value)} placeholder="Phiên bản tập trung vào dự án React, dùng cho vị trí Frontend…"/><small className="field-hint">{note.length}/1000 ký tự</small></>}</FormField>
  </fieldset><div className="inline-note"><LockKeyhole size={15}/>Đổi thông tin riêng không sửa PDF hay CV đã nộp trong đơn cũ.</div>
  {error&&<ErrorState message={error} onRetry={onReload}/>}
  <div className="dialog-actions"><Button type="button" variant="secondary" disabled={busy} onClick={onClose}>Đóng</Button><Button type="submit" busy={busy} disabled={!dirty}><Save size={16}/>Lưu thông tin CV</Button></div></form>
 </Modal>;
}
