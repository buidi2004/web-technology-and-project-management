import {useCallback,useEffect,useRef,useState} from 'react';
import type {ProfileInput} from '../../shared/api/types';
import {clearProfileDraft,readProfileDraft,sameProfileInput,writeProfileDraft,type ProfileDraft} from './profileDraftStorage';

export function useProfileDraft(ownerId:string|null,baseline:ProfileInput,ready:boolean) {
 const [form,setForm]=useState(baseline);const [pending,setPending]=useState<ProfileDraft|null>(null);
 const [hydratedOwner,setHydratedOwner]=useState<string|null>(null);const [savedAt,setSavedAt]=useState<number|null>(null);const [storageError,setStorageError]=useState('');
 const wroteDraft=useRef(false);
 const dirty=!sameProfileInput(form,baseline);
 useEffect(()=>{
  if(!ready)return;
  wroteDraft.current=false;
  setForm(baseline);setPending(null);setSavedAt(null);setStorageError('');
  if(ownerId){try{const draft=readProfileDraft(ownerId);if(draft&&!sameProfileInput(draft.form,baseline))setPending(draft);}catch{setStorageError('Trình duyệt không cho phép đọc bản nháp. Bạn vẫn có thể lưu hồ sơ lên hệ thống.');}}
  setHydratedOwner(ownerId);
 },[ownerId,baseline,ready]);
 useEffect(()=>{
  if(!ready||!ownerId||hydratedOwner!==ownerId||pending||form.expectedVersion!==baseline.expectedVersion)return;
  if(!dirty){
   if(wroteDraft.current){try{clearProfileDraft(ownerId);wroteDraft.current=false;setSavedAt(null);setStorageError('');}catch{setStorageError('Không thể xóa nháp trên trình duyệt.');}}
   return;
  }
  try{const now=Date.now();if(writeProfileDraft(ownerId,form,localStorage,now)){wroteDraft.current=true;setSavedAt(now);setStorageError('');}
   else setStorageError('Nháp chưa được lưu: một số giá trị đang ngoài giới hạn. Nội dung vẫn được giữ trong biểu mẫu.');}
  catch{setStorageError('Không lưu được nháp trên trình duyệt. Hãy lưu hồ sơ lên hệ thống để giữ thay đổi.');}
 },[ownerId,ready,hydratedOwner,pending,dirty,form,baseline.expectedVersion]);
 const clearSavedDraft=useCallback(()=>{if(ownerId){try{clearProfileDraft(ownerId);wroteDraft.current=false;}catch{setStorageError('Không thể xóa nháp trên trình duyệt.');}}setPending(null);setSavedAt(null);},[ownerId]);
 function restoreDraft(){if(pending){setForm({...pending.form,expectedVersion:baseline.expectedVersion});setPending(null);}}
 function discardDraft(){clearSavedDraft();setForm(baseline);}
 return {form,setForm,dirty,pending,savedAt,storageError,restoreDraft,discardDraft,clearSavedDraft};
}
