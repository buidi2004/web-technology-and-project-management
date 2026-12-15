import type { ApiErrorBody } from './types';
export class ApiError extends Error {
  constructor(public status:number, public body:ApiErrorBody) {super(body.message);}
}
const messages:Record<string,string> = {
  VERSION_CONFLICT:'Dữ liệu đã thay đổi ở một phiên khác. Hãy tải lại để lấy phiên bản mới trước khi lưu.',
  CV_LIMIT_REACHED:'Đã đạt giới hạn 3 CV hoạt động hoặc 50 MiB tổng lưu trữ. Hãy lưu trữ hoặc xóa CV phù hợp.',
  CV_IN_USE:'CV đã được nộp trong đơn ứng tuyển nên được giữ nguyên. Hãy dùng Lưu trữ để tạo chỗ cho CV mới.',
  CV_NOT_SELECTABLE:'CV đã lưu trữ không thể được chọn cho đơn mới.',
  UNAUTHENTICATED:'Phiên đăng nhập đã kết thúc. Vui lòng đăng nhập lại.',
  FORBIDDEN:'Bạn không có quyền thực hiện thao tác này.',
  FILE_TOO_LARGE:'Mỗi CV được phép tối đa 5 MiB.',
  RATE_LIMITED:'Bạn thao tác quá nhanh. Vui lòng thử lại sau một phút.',
  RETRY_LATER:'Dữ liệu đang được xử lý. Vui lòng thử lại.',
  CV_NOT_FOUND:'Không tìm thấy CV hoặc bạn không có quyền truy cập.',
};
export function errorMessage(e:unknown) { return e instanceof ApiError ? messages[e.body.code] ?? e.body.message : e instanceof TypeError ? 'Không kết nối được máy chủ. Kiểm tra kết nối và thử lại.' : 'Không thể xử lý yêu cầu. Vui lòng thử lại.'; }
interface ApiConfiguration {getAccessToken?:()=>string|null;getDevUser?:()=>string|null;onUnauthorized?:()=>void}
let configuration:ApiConfiguration = {};
export function configureApi(options:ApiConfiguration) {configuration=options;}
export async function request<T>(path:string, options:RequestInit = {}):Promise<T> {
  const headers=new Headers(options.headers);
  if(options.body && !(options.body instanceof FormData)) headers.set('Content-Type','application/json');
  const token=configuration.getAccessToken?.(); if(token) headers.set('Authorization',`Bearer ${token}`);
  if(import.meta.env.DEV && import.meta.env.VITE_ENABLE_DEV_AUTH === 'true') {
    const dev=configuration.getDevUser?.(); if(dev) headers.set('X-Dev-User',dev);
  }
  const response=await fetch(`/api/v1${path}`,{...options,headers,cache:'no-store'});
  if(!response.ok) {
    let body:ApiErrorBody;
    try {body=await response.json();} catch {body={code:'INTERNAL_ERROR',message:'Không thể xử lý yêu cầu.',details:null,traceId:''};}
    if(response.status===401) configuration.onUnauthorized?.();
    throw new ApiError(response.status,body);
  }
  return (response.status===204 ? undefined : await response.json()) as T;
}
export async function getCvFile(cvId:string, signal?:AbortSignal):Promise<Blob> {
  const headers=new Headers();const token=configuration.getAccessToken?.();if(token)headers.set('Authorization',`Bearer ${token}`);
  if(import.meta.env.DEV && import.meta.env.VITE_ENABLE_DEV_AUTH==='true') {const dev=configuration.getDevUser?.();if(dev)headers.set('X-Dev-User',dev);}
  const response=await fetch(`/api/v1/students/me/cvs/${encodeURIComponent(cvId)}/file`,{headers,signal,cache:'no-store'});
  if(!response.ok) {
    if(response.status===401)configuration.onUnauthorized?.();
    let body:ApiErrorBody;
    try {body=await response.json();}catch{body={code:'INTERNAL_ERROR',message:'Không thể tải CV. Vui lòng thử lại.',details:null,traceId:''};}
    throw new ApiError(response.status,body);
  }
  const blob=await response.blob();
  if(blob.type.split(';')[0].toLowerCase()!=='application/pdf')throw new Error('Invalid PDF response type.');
  return blob;
}
export async function downloadCv(cvId:string, filename:string) {
  const url=URL.createObjectURL(await getCvFile(cvId));const a=document.createElement('a');a.href=url;a.download=filename;document.body.append(a);a.click();a.remove();setTimeout(()=>URL.revokeObjectURL(url),1000);
}
export function safeReturnUrl(raw:string|null):string {
  if(!raw || !raw.startsWith('/') || raw.startsWith('//') || /[\\\u0000-\u001f\u007f]/.test(raw))return '/student/profile';
  try {const u=new URL(raw,'https://internal.invalid');return u.origin==='https://internal.invalid'?u.pathname+u.search+u.hash:'/student/profile';}catch{return '/student/profile';}
}
