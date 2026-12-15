import {useEffect,useId,useRef,type ButtonHTMLAttributes,type InputHTMLAttributes,type ReactNode,type SelectHTMLAttributes} from 'react';
import {AlertCircle,CheckCircle2,LoaderCircle,X} from 'lucide-react';
import {Dialog} from 'radix-ui';
export function Button({children,variant='primary',busy=false,className='',...props}:ButtonHTMLAttributes<HTMLButtonElement>&{variant?:'primary'|'secondary'|'ghost'|'danger';busy?:boolean}) {
 return <button type="button" {...props} disabled={props.disabled||busy} aria-busy={busy} data-slot="button" className={`button ${variant} shrink-0 transition-colors disabled:pointer-events-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 ${className}`}>{busy&&<LoaderCircle size={17} className="spin"/>}{children}</button>;
}
export function FormField({label,required,hint,error,children,id}:{label:string;required?:boolean;hint?:string;error?:string;children:(props:{id:string;'aria-describedby'?:string;'aria-invalid'?:boolean})=>ReactNode;id?:string}) {
 const generated=useId();const fieldId=id??generated;
 return <div className="form-field"><label htmlFor={fieldId}>{label}{required&&<span className="required" aria-hidden="true"> *</span>}</label>{children({id:fieldId,'aria-describedby':error||hint?`${fieldId}-description`:undefined,'aria-invalid':!!error})}{(error||hint)&&<small id={`${fieldId}-description`} className={error?'field-error':'field-hint'}>{error??hint}</small>}</div>;
}
export function Input(props:InputHTMLAttributes<HTMLInputElement>) {return <input {...props} data-slot="input" className={`input disabled:cursor-not-allowed disabled:opacity-60 ${props.className??''}`}/>;}
export function Select({children,...props}:SelectHTMLAttributes<HTMLSelectElement>) {return <select {...props} data-slot="select" className={`input disabled:cursor-not-allowed disabled:opacity-60 ${props.className??''}`}>{children}</select>;}
export function Loading({label='Đang tải dữ liệu…'}:{label?:string}) {return <div className="state" role="status"><LoaderCircle className="spin"/>{label}</div>;}
export function ErrorState({message,onRetry}:{message:string;onRetry?:()=>void}) {return <div className="error-box" role="alert"><AlertCircle size={20}/><div>{message}{onRetry&&<button type="button" className="text-link" onClick={onRetry}>Tải lại dữ liệu</button>}</div></div>;}
export function EmptyState({icon,title,children}:{icon:ReactNode;title:string;children:ReactNode}) {return <div className="empty-state"><div className="empty-icon">{icon}</div><h3>{title}</h3><p>{children}</p></div>;}
export function Toast({message,onClose}:{message:string;onClose:()=>void}) {
 useEffect(()=>{const timer=setTimeout(onClose,5000);return()=>clearTimeout(timer);},[onClose]);
 return <div className="toast" role="status"><CheckCircle2 size={19}/>{message}<button type="button" aria-label="Đóng thông báo" onClick={onClose}><X size={17}/></button></div>;
}
export function Modal({title,children,onClose,busy=false,className=''}:{title:string;children:ReactNode;onClose:()=>void;busy?:boolean;className?:string}) {
 const returnFocus=useRef<HTMLElement|null>(null);
 return <Dialog.Root open onOpenChange={open=>{if(!open&&!busy)onClose();}}><Dialog.Portal>
  <Dialog.Overlay className="modal-backdrop" data-slot="dialog-overlay"/>
  <Dialog.Content className={`modal m2-dialog-content ${className}`} data-slot="dialog-content" aria-describedby={undefined}
   onOpenAutoFocus={()=>{returnFocus.current=document.activeElement instanceof HTMLElement?document.activeElement:null;}}
   onCloseAutoFocus={event=>{event.preventDefault();if(returnFocus.current?.isConnected)returnFocus.current.focus();}}
   onEscapeKeyDown={event=>{if(busy)event.preventDefault();}}
   onInteractOutside={event=>{if(busy)event.preventDefault();}}>
   <div className="modal-heading"><Dialog.Title asChild><h2>{title}</h2></Dialog.Title><Dialog.Close asChild><button type="button" className="icon-button" aria-label="Đóng hộp thoại" disabled={busy}><X/></button></Dialog.Close></div>{children}
  </Dialog.Content>
 </Dialog.Portal></Dialog.Root>;
}
export function ConfirmDialog({title,children,onClose,onConfirm,busy,danger=false,error,confirmLabel}:{title:string;children:ReactNode;onClose:()=>void;onConfirm:()=>void;busy:boolean;danger?:boolean;error?:string;confirmLabel?:string}) {
 return <Modal title={title} onClose={onClose} busy={busy}><div className="dialog-copy">{children}</div>{error&&<ErrorState message={error}/>}<div className="dialog-actions"><Button variant="secondary" disabled={busy} onClick={onClose}>Quay lại</Button><Button variant={danger?'danger':'primary'} busy={busy} onClick={onConfirm}>{confirmLabel??`Xác nhận ${danger?'xóa':'lưu trữ'}`}</Button></div></Modal>;
}
export function Pagination({page,total,pageSize=20,onChange,disabled=false}:{page:number;total:number;pageSize?:number;onChange:(p:number)=>void;disabled?:boolean}) {
 const pages=Math.max(1,Math.ceil(total/pageSize));if(pages===1)return null;
 return <nav className="pagination" aria-label="Phân trang"><Button variant="secondary" disabled={page===1||disabled} onClick={()=>onChange(page-1)}>Trước</Button><span>Trang {page} / {pages}</span><Button variant="secondary" disabled={page>=pages||disabled} onClick={()=>onChange(page+1)}>Sau</Button></nav>;
}
