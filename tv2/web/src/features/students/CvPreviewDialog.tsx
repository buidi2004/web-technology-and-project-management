import {useEffect,useState} from 'react';
import {ArrowDownToLine,ShieldCheck} from 'lucide-react';
import type {CvRef} from '../../shared/api/types';
import {downloadCv,errorMessage,getCvFile} from '../../shared/api/client';
import {Button,ErrorState,Loading,Modal} from '../../shared/components/ui';

export function CvPreviewDialog({cv,onClose}:{cv:CvRef;onClose:()=>void}) {
 const [content,setContent]=useState<{cvId:string;url:string}|null>(null);const [error,setError]=useState('');
 const [revision,setRevision]=useState(0);const [downloading,setDownloading]=useState(false);
 useEffect(()=>{
  const controller=new AbortController();let objectUrl:string|undefined;setContent(null);setError('');
  void getCvFile(cv.cvId,controller.signal).then(blob=>{
   if(controller.signal.aborted)return;
   objectUrl=URL.createObjectURL(blob);setContent({cvId:cv.cvId,url:objectUrl});
  }).catch(e=>{if(!controller.signal.aborted)setError(errorMessage(e));});
  return()=>{controller.abort();if(objectUrl)URL.revokeObjectURL(objectUrl);};
 },[cv.cvId,revision]);
 async function download(){setDownloading(true);try{await downloadCv(cv.cvId,cv.originalFilename);}catch(e){setError(errorMessage(e));}finally{setDownloading(false);}}
 const url=content?.cvId===cv.cvId?content.url:null;
 return <Modal title="Xem trước CV" onClose={onClose} busy={downloading} className="pdf-preview-modal">
  <div className="pdf-preview-meta"><strong>{cv.originalFilename}</strong><span>{(cv.sizeBytes/1024).toFixed(1)} KiB{cv.archivedAt?' · Đã lưu trữ':''}</span></div>
  {error&&<ErrorState message={error} onRetry={()=>setRevision(x=>x+1)}/>}
  {!url&&!error&&<Loading label="Đang tải bản xem trước riêng tư…"/>}
  {url&&<iframe className="pdf-preview-frame" title={`Bản xem trước ${cv.originalFilename}`} src={`${url}#view=FitH`} tabIndex={0}/>}
  <p className="pdf-preview-note"><ShieldCheck size={15}/>Bản xem trước riêng tư. Nếu trình duyệt không hiển thị PDF, hãy tải xuống để xem.</p>
  <div className="dialog-actions"><Button variant="secondary" onClick={onClose} disabled={downloading}>Đóng bản xem trước</Button><Button onClick={download} busy={downloading} disabled={!url}><ArrowDownToLine size={17}/>Tải xuống CV</Button></div>
 </Modal>;
}
