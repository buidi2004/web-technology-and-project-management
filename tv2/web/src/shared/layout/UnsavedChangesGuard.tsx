import {useCallback,useEffect} from 'react';
import {useBlocker} from 'react-router-dom';
import {Button,Modal} from '../components/ui';

// Host must use a data router (createBrowserRouter / RouterProvider).
export function UnsavedChangesGuard({when,busy=false,draftPreserved=false}:{when:boolean;busy?:boolean;draftPreserved?:boolean}) {
 const blocker=useBlocker(({currentLocation,nextLocation})=>when&&(currentLocation.pathname!==nextLocation.pathname||currentLocation.search!==nextLocation.search));
 useEffect(()=>{
  if(!when)return;
  const beforeUnload=(event:BeforeUnloadEvent)=>event.preventDefault();
  window.addEventListener('beforeunload',beforeUnload);return()=>window.removeEventListener('beforeunload',beforeUnload);
 },[when]);
 useEffect(()=>{if(!when&&blocker.state==='blocked')blocker.proceed();},[when,blocker]);
 const stay=useCallback(()=>{if(blocker.state==='blocked')blocker.reset();},[blocker]);
 if(blocker.state!=='blocked')return null;
 return <Modal title="Bạn có thay đổi chưa lưu" onClose={stay} busy={busy}>
  <p className="dialog-copy">{draftPreserved?'Thay đổi chưa được gửi lên hệ thống. Bản nháp đã được giữ trên trình duyệt để bạn khôi phục khi quay lại.':'Rời trang sẽ bỏ các thay đổi chưa lưu trong hồ sơ. Bạn muốn tiếp tục chỉnh sửa hay rời trang?'}</p>
  <div className="dialog-actions"><Button variant="secondary" onClick={stay} disabled={busy}>Ở lại chỉnh sửa</Button><Button onClick={()=>blocker.proceed()} disabled={busy}>{draftPreserved?'Rời trang, giữ nháp':'Rời trang, bỏ thay đổi'}</Button></div>
 </Modal>;
}
