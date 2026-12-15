import {useEffect,useState,type MouseEvent} from 'react';
import {Archive,ArchiveRestore,ArrowDownToLine,Eye,FileText,LockKeyhole,MoreHorizontal,PencilLine,Star,Trash2} from 'lucide-react';
import type {OwnerCv,CvUsage} from '../../shared/api/types';
import {Button} from '../../shared/components/ui';
import {studentsApi} from './api';

export interface CvCardProps {
 cv:OwnerCv;defaultCvId:string|null;busy:boolean;usageRevision:number;onEdit?:()=>void;
 onPreview:()=>void;onDownload:()=>void;onDefault:()=>void;onArchive:()=>void;onRestore?:()=>void;restoreDisabled?:boolean;onDelete:()=>void;
}
const formatBytes=(n:number)=>n>=1048576?`${(n/1048576).toFixed(2)} MiB`:`${(n/1024).toFixed(1)} KiB`;
const date=(value:string)=>new Intl.DateTimeFormat('vi-VN',{timeZone:'Asia/Ho_Chi_Minh',day:'2-digit',month:'2-digit',year:'numeric'}).format(new Date(value.endsWith('Z')?value:value+'Z'));
export function CvCard({cv,defaultCvId,busy,usageRevision,onPreview,onDownload,onDefault,onArchive,onRestore,restoreDisabled=false,onDelete,onEdit}:CvCardProps) {
 const [usage,setUsage]=useState<CvUsage|null>(null);const [failed,setFailed]=useState(false);const [retry,setRetry]=useState(0);
 useEffect(()=>{
  const controller=new AbortController();setUsage(null);setFailed(false);
  void studentsApi.usage(cv.cvId,controller.signal).then(data=>{if(!controller.signal.aborted)setUsage(data);}).catch(()=>{if(!controller.signal.aborted)setFailed(true);});
  return()=>controller.abort();
 },[cv.cvId,usageRevision,retry]);
 function act(event:MouseEvent<HTMLButtonElement>,callback:()=>void){event.currentTarget.closest('details')?.removeAttribute('open');callback();}
 const deleteHint=usage?.isReferenced?'CV đã dùng trong đơn; hãy lưu trữ để giữ lịch sử.':!usage?'Đang kiểm tra trạng thái sử dụng.':'Xóa CV chưa nộp.';
 return <article className={`cv-item ${cv.archivedAt?'archived':''}`}>
  <div className="pdf-icon"><FileText size={26}/><span>PDF</span></div>
  <div className="cv-info"><div className="cv-title"><h3 title={cv.originalFilename}>{cv.displayName||cv.originalFilename}</h3>{defaultCvId===cv.cvId&&<span className="default-badge"><Star size={11}/>Mặc định</span>}{cv.archivedAt&&<span className="archived-badge">Đã lưu trữ</span>}</div>
   {cv.displayName&&<span className="cv-original-filename">Tệp gốc: {cv.originalFilename}</span>}
   <p>{formatBytes(cv.sizeBytes)}<span/>Tải lên {date(cv.createdAt)}</p>
   <span className="cv-status"><span/>{cv.archivedAt?'Giữ cho lịch sử ứng tuyển':'Sẵn sàng ứng tuyển'}</span>
   {cv.privateNote&&<div className="cv-private-note"><strong>Ghi chú riêng: </strong>{cv.privateNote}</div>}
   <div className="cv-usage" aria-live="polite">{usage?<span className={usage.isReferenced?'usage-referenced':'usage-unused'}>{usage.isReferenced&&<LockKeyhole size={11}/>} {usage.isReferenced?'Đã dùng trong đơn':'Chưa dùng trong đơn'}</span>:failed?<button type="button" className="text-link" onClick={()=>setRetry(x=>x+1)}>Thử lại kiểm tra sử dụng</button>:<span>Đang kiểm tra sử dụng…</span>}</div>
  </div>
  <div className="cv-actions">
   <Button variant="ghost" disabled={busy} onClick={onPreview} aria-label={`Xem trước ${cv.originalFilename}`}><Eye size={17}/><span className="download-label">Xem trước</span></Button>
   <Button variant="ghost" disabled={busy} onClick={onDownload} aria-label={`Tải xuống ${cv.originalFilename}`}><ArrowDownToLine size={17}/><span className="download-label">Tải xuống</span></Button>
   {cv.archivedAt&&onRestore&&<Button variant="secondary" disabled={busy||restoreDisabled} title={restoreDisabled?'Đã đủ 3 CV hoạt động. Lưu trữ một CV khác trước.':undefined} onClick={onRestore} aria-label={`Bỏ lưu trữ ${cv.originalFilename}`}><ArchiveRestore size={17}/>Bỏ lưu trữ</Button>}
   <details className="action-menu"><summary aria-label={`Thao tác với ${cv.originalFilename}`}><MoreHorizontal size={21}/></summary><div>
    {onEdit&&<button type="button" disabled={busy} onClick={e=>act(e,onEdit)}><PencilLine size={15}/>Đổi tên &amp; ghi chú</button>}
    {!cv.archivedAt&&<button type="button" disabled={busy} onClick={e=>act(e,onDefault)}><Star size={15}/>{defaultCvId===cv.cvId?'Bỏ mặc định':'Đặt mặc định'}</button>}
    {!cv.archivedAt&&<button type="button" disabled={busy} onClick={e=>act(e,onArchive)}><Archive size={15}/>Lưu trữ</button>}
    <button type="button" disabled={busy||!usage?.canDelete} title={deleteHint} className="danger-text" onClick={e=>act(e,onDelete)}><Trash2 size={15}/>Xóa CV</button>
    {usage?.isReferenced&&<small className="cv-delete-hint">CV đã nộp được giữ nguyên; dùng Lưu trữ để tạo chỗ cho bản mới.</small>}
   </div></details>
  </div>
 </article>;
}
