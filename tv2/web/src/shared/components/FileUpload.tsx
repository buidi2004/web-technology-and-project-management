import {useId,useRef,useState} from 'react';
import {FileText,UploadCloud,X} from 'lucide-react';
export const MAX_PDF_BYTES=5*1024*1024;
export function validatePdfSelection(file:File):string|null {
 if(file.size>MAX_PDF_BYTES)return 'Mỗi CV được phép tối đa 5 MiB.';
 if(!file.name.toLowerCase().endsWith('.pdf')||file.type!=='application/pdf')return 'Vui lòng chọn tệp PDF hợp lệ.';
 if(!file.size)return 'Tệp đang trống. Vui lòng chọn một PDF khác.';
 return null;
}
export function FileUpload({value,onChange,disabled=false,onError}:{value:File|null;onChange:(file:File|null)=>void;disabled?:boolean;onError:(message:string)=>void}) {
 const id=useId();const input=useRef<HTMLInputElement>(null);const [drag,setDrag]=useState(false);
 function select(files:FileList|null) {if(disabled||!files?.length)return;if(files.length!==1){onError('Vui lòng chọn đúng một PDF.');return;}const file=files[0];const error=validatePdfSelection(file);if(error){onError(error);return;}onError('');onChange(file);}
 return <div><label htmlFor={id} className={`upload-dropzone ${drag?'dragging':''} ${disabled?'disabled':''}`} onDragOver={e=>{e.preventDefault();if(!disabled)setDrag(true);}} onDragLeave={()=>setDrag(false)} onDrop={e=>{e.preventDefault();setDrag(false);select(e.dataTransfer.files);}}><span className="upload-icon"><UploadCloud size={30}/></span><strong>Kéo thả CV vào đây</strong><span>hoặc <span className="text-link">chọn tệp từ máy tính</span></span><small>Định dạng PDF · Tối đa 5 MiB</small><input ref={input} id={id} type="file" accept=".pdf,application/pdf" disabled={disabled} className="file-input" onChange={e=>{select(e.target.files);e.target.value='';}}/></label>{value&&<div className="selected-file"><FileText/><div><strong>{value.name}</strong><small>{(value.size/1024).toFixed(1)} KiB</small></div><button type="button" className="icon-button" aria-label="Bỏ tệp đã chọn" disabled={disabled} onClick={()=>onChange(null)}><X size={18}/></button></div>}</div>;
}
