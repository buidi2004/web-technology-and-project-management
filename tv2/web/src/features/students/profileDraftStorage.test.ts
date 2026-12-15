import {beforeEach,expect,it} from 'vitest';
import type {ProfileInput} from '../../shared/api/types';
import {clearProfileDraft,draftRetentionMs,readProfileDraft,sameProfileInput,writeProfileDraft} from './profileDraftStorage';
export const input:ProfileInput={fullName:'Nháp',majorCode:'IT',yearOfStudy:0,yearOfStudyOther:null,bio:'Chưa hoàn thiện',skillCodes:[],preferredProvinceCodes:[],preferredLocations:[],preferredWorkModes:[],preferredStartDate:null,preferredDurationWeeks:null,expectedVersion:1};
beforeEach(()=>localStorage.clear());
it('isolates draft storage and deletion by account',()=>{
 writeProfileDraft('a',input);writeProfileDraft('b',{...input,fullName:'B'});
 expect(readProfileDraft('a')?.form.fullName).toBe('Nháp');expect(readProfileDraft('b')?.form.fullName).toBe('B');clearProfileDraft('a');expect(readProfileDraft('a')).toBeNull();expect(readProfileDraft('b')).not.toBeNull();
});
it('expires old drafts and rejects corrupt, foreign or oversized entries',()=>{
 const now=Date.now();writeProfileDraft('a',input,localStorage,now-draftRetentionMs-1);expect(readProfileDraft('a',localStorage,now)).toBeNull();
 const key='internhub:m2:profile-draft:v1:a';
 for(const raw of ['{broken',JSON.stringify({schemaVersion:1,ownerId:'b',savedAt:now,form:input}),'x'.repeat(50001)]){localStorage.setItem(key,raw);expect(readProfileDraft('a')).toBeNull();expect(localStorage.getItem(key)).toBeNull();}
});
it('accepts unfinished forms but rejects invalid types and bounds',()=>{
 expect(writeProfileDraft('a',{...input,fullName:'',majorCode:''})).toBe(true);
 for(const invalid of [{...input,preferredDurationWeeks:0},{...input,yearOfStudy:99},{...input,bio:'x'.repeat(2001)},{...input,preferredWorkModes:['INVALID']},{...input,preferredLocations:[{provinceCode:'HN',cityCodes:null}]}])expect(writeProfileDraft('a',invalid as ProfileInput)).toBe(false);
});
it('only restores allowed profile fields and compares key ordering consistently',()=>{
 writeProfileDraft('a',{...input,studentCode:'malicious',defaultCvId:'secret'} as ProfileInput);
 const draft=readProfileDraft('a')!;expect(draft.form).not.toHaveProperty('studentCode');expect(draft.form).not.toHaveProperty('defaultCvId');expect(sameProfileInput(input,draft.form)).toBe(true);
});
it('treats profile catalog collections as sets instead of reporting reordered selections as unsaved edits',()=>{
 const left={...input,skillCodes:['SQL','GIT'],preferredProvinceCodes:['DT','HN'],preferredLocations:[{provinceCode:'DT',cityCodes:['DT_SA_DEC','DT_CAO_LANH']},{provinceCode:'HN',cityCodes:[]}]};
 const right={...left,skillCodes:['GIT','SQL'],preferredProvinceCodes:['HN','DT'],preferredLocations:[{provinceCode:'HN',cityCodes:[]},{provinceCode:'DT',cityCodes:['DT_CAO_LANH','DT_SA_DEC']}]};
 expect(sameProfileInput(left,right)).toBe(true);expect(sameProfileInput(left,{...right,skillCodes:['GIT']})).toBe(false);
});
