import {useEffect,useState,useId,useRef} from 'react';
import {Link} from 'react-router-dom';
import {Eye,FileText} from 'lucide-react';
import type {CvRef,OwnerCv} from '../../shared/api/types';
import {errorMessage} from '../../shared/api/client';
import {Button,EmptyState,ErrorState,Loading} from '../../shared/components/ui';
import {studentsApi} from './api';
import {CvPreviewDialog} from './CvPreviewDialog';
export interface CvPickerProps {value:string|null;onChange:(cvId:string|null)=>void;disabled?:boolean;defaultCvId?:string|null;onLoaded?:(cvs:CvRef[])=>void}
function sharedRef(cv:CvRef):CvRef {
 return {cvId:cv.cvId,studentUserId:cv.studentUserId,originalFilename:cv.originalFilename,sizeBytes:cv.sizeBytes,createdAt:cv.createdAt,archivedAt:cv.archivedAt};
}
// Controlled component. M4 re-checks owner+active under transaction before apply.
export function CvPicker({value,onChange,disabled=false,defaultCvId=null,onLoaded}:CvPickerProps) {
 const [preview,setPreview]=useState<CvRef|null>(null);
 const name=useId();const loadedCallback=useRef(onLoaded);
 useEffect(()=>{loadedCallback.current=onLoaded;},[onLoaded]);
 const [cvs,setCvs]=useState<OwnerCv[]>([]);const [loading,setLoading]=useState(true);const [error,setError]=useState('');const [revision,setRevision]=useState(0);
 useEffect(()=>{const c=new AbortController();setLoading(true);setError('');void studentsApi.cvs(false,1,c.signal).then(r=>{if(!c.signal.aborted){setCvs(r.items);loadedCallback.current?.(r.items.map(sharedRef));}}).catch(e=>{if(!c.signal.aborted)setError(errorMessage(e));}).finally(()=>{if(!c.signal.aborted)setLoading(false);});return()=>c.abort();},[revision]);
 // Invalidate a previously selected ID if it disappeared/was archived.
 useEffect(()=>{if(!loading&&!error&&value&&!cvs.some(c=>c.cvId===value))onChange(null);},[cvs,loading,error,value,onChange]);
 if(loading)return <Loading label="Đang tải CV có thể chọn…"/>;
 if(error)return <ErrorState message={error} onRetry={()=>setRevision(x=>x+1)}/>;
 if(!cvs.length)return <EmptyState icon={<FileText/>} title="Bạn chưa có CV hoạt động"><Link to="/student/cvs">Tải lên CV trước khi ứng tuyển</Link></EmptyState>;
 return <><fieldset className="cv-picker" disabled={disabled}><legend>Chọn CV để ứng tuyển</legend>{cvs.map(c=><div className="picker-row" key={c.cvId}><label className={'picker-option '+(value===c.cvId?'selected':'')}><input type="radio" name={name} value={c.cvId} checked={value===c.cvId} onChange={()=>onChange(c.cvId)}/><FileText size={21}/><span><strong>{c.displayName||c.originalFilename}</strong><small>{c.displayName?c.originalFilename+' · ':''}{(c.sizeBytes/1024).toFixed(1)} KiB{c.cvId===defaultCvId?' · Mặc định':''}</small></span></label><Button variant="ghost" disabled={disabled} aria-label={'Xem trước '+c.originalFilename} onClick={()=>setPreview(sharedRef(c))}><Eye size={17}/><span>Xem trước</span></Button></div>)}</fieldset>{preview&&<CvPreviewDialog key={preview.cvId} cv={preview} onClose={()=>setPreview(null)}/>}</>;
}
