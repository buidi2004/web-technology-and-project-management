import {act,renderHook,waitFor} from '@testing-library/react';
import {beforeEach,expect,it,vi} from 'vitest';
import type {ProfileInput} from '../../shared/api/types';
import {readProfileDraft,writeProfileDraft} from './profileDraftStorage';
import {useProfileDraft} from './useProfileDraft';
const input:ProfileInput={fullName:'Trên hệ thống',majorCode:'IT',yearOfStudy:4,yearOfStudyOther:null,bio:'',skillCodes:[],preferredProvinceCodes:[],preferredLocations:[],preferredWorkModes:[],preferredStartDate:null,preferredDurationWeeks:null,expectedVersion:1};
beforeEach(()=>localStorage.clear());
it('autosaves edits, offers recovery after remount and can discard back to server values',async()=>{
 const view=renderHook(()=>useProfileDraft('a',input,true));act(()=>view.result.current.setForm({...input,fullName:'Chưa lưu'}));
 await waitFor(()=>expect(readProfileDraft('a')?.form.fullName).toBe('Chưa lưu'));view.unmount();
 const next=renderHook(()=>useProfileDraft('a',input,true));await waitFor(()=>expect(next.result.current.pending).not.toBeNull());expect(next.result.current.form.fullName).toBe('Trên hệ thống');
 act(()=>next.result.current.restoreDraft());expect(next.result.current.form.fullName).toBe('Chưa lưu');
 act(()=>next.result.current.discardDraft());expect(next.result.current.dirty).toBe(false);expect(readProfileDraft('a')).toBeNull();
});
it('never writes the previous account form under the new account key',async()=>{
 const view=renderHook(({owner})=>useProfileDraft(owner,input,true),{initialProps:{owner:'a'}});
 act(()=>view.result.current.setForm({...input,fullName:'Riêng A'}));await waitFor(()=>expect(readProfileDraft('a')).not.toBeNull());
 view.rerender({owner:'b'});await waitFor(()=>expect(view.result.current.form.fullName).toBe('Trên hệ thống'));expect(view.result.current.pending).toBeNull();expect(readProfileDraft('b')).toBeNull();
 view.rerender({owner:'a'});await waitFor(()=>expect(view.result.current.pending?.form.fullName).toBe('Riêng A'));
});
it('restores a stale draft onto the latest version only after explicit recovery',async()=>{
 writeProfileDraft('a',{...input,fullName:'Nháp cũ'});const latest={...input,expectedVersion:3,fullName:'Dữ liệu mới'};
 const view=renderHook(()=>useProfileDraft('a',latest,true));await waitFor(()=>expect(view.result.current.pending?.form.expectedVersion).toBe(1));expect(view.result.current.form.fullName).toBe('Dữ liệu mới');
 act(()=>view.result.current.restoreDraft());expect(view.result.current.form.expectedVersion).toBe(3);expect(view.result.current.form.fullName).toBe('Nháp cũ');
});
it('clears a submitted draft without recreating the old form during server refresh',async()=>{
 const view=renderHook(({baseline})=>useProfileDraft('a',baseline,true),{initialProps:{baseline:input}});
 act(()=>view.result.current.setForm({...input,fullName:'Đã sửa'}));await waitFor(()=>expect(readProfileDraft('a')).not.toBeNull());
 act(()=>view.result.current.clearSavedDraft());view.rerender({baseline:{...input,fullName:'Đã sửa',expectedVersion:2}});
 await waitFor(()=>expect(view.result.current.form.expectedVersion).toBe(2));expect(readProfileDraft('a')).toBeNull();expect(view.result.current.dirty).toBe(false);
});
it('does not write without identity or readiness and reports unavailable browser storage',async()=>{
 const view=renderHook(({owner,ready}:{owner:string|null;ready:boolean})=>useProfileDraft(owner,input,ready),{initialProps:{owner:null as string|null,ready:false}});
 act(()=>view.result.current.setForm({...input,fullName:'Chưa xác thực'}));expect(localStorage.length).toBe(0);
 vi.spyOn(Storage.prototype,'setItem').mockImplementation(()=>{throw new DOMException('quota','QuotaExceededError');});
 view.rerender({owner:'a',ready:true});act(()=>view.result.current.setForm({...input,fullName:'Không ghi được'}));
 await waitFor(()=>expect(view.result.current.storageError).toContain('Không lưu được nháp'));expect(view.result.current.form.fullName).toBe('Không ghi được');
});
it('removes the saved draft when every edit is undone instead of restoring abandoned values later',async()=>{
 const view=renderHook(()=>useProfileDraft('a',input,true));
 act(()=>view.result.current.setForm({...input,fullName:'Sửa rồi bỏ'}));await waitFor(()=>expect(readProfileDraft('a')?.form.fullName).toBe('Sửa rồi bỏ'));
 act(()=>view.result.current.setForm({...input}));await waitFor(()=>expect(readProfileDraft('a')).toBeNull());expect(view.result.current.savedAt).toBeNull();expect(view.result.current.dirty).toBe(false);
 view.unmount();const next=renderHook(()=>useProfileDraft('a',input,true));expect(next.result.current.pending).toBeNull();expect(next.result.current.form.fullName).toBe(input.fullName);
});
