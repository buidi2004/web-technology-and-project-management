import type {ProfileInput} from '../../shared/api/types';

const prefix='internhub:m2:profile-draft:v1:';
export const draftRetentionMs=30*24*60*60*1000;
export interface ProfileDraft {schemaVersion:1;ownerId:string;savedAt:number;form:ProfileInput}
const record=(v:unknown):v is Record<string,unknown>=>typeof v==='object'&&v!==null&&!Array.isArray(v);
const text=(v:unknown,max:number):v is string=>typeof v==='string'&&v.length<=max;
const nullableText=(v:unknown,max:number)=>v==null||text(v,max);
const codes=(v:unknown,max:number):v is string[]=>Array.isArray(v)&&v.length<=max&&v.every(code=>text(code,64));
export function validDraftForm(value:unknown):value is ProfileInput {
 if(!record(value))return false;
 return text(value.fullName,100)&&text(value.majorCode,32)&&Number.isInteger(value.yearOfStudy)&&Number(value.yearOfStudy)>=0&&Number(value.yearOfStudy)<=8&&
  nullableText(value.yearOfStudyOther,100)&&text(value.bio,2000)&&codes(value.skillCodes,50)&&codes(value.preferredProvinceCodes,34)&&
  Array.isArray(value.preferredWorkModes)&&value.preferredWorkModes.length<=3&&value.preferredWorkModes.every(mode=>['ONSITE','HYBRID','REMOTE'].includes(mode))&&
  (value.preferredStartDate===null||(text(value.preferredStartDate,10)&&/^\d{4}-\d{2}-\d{2}$/.test(value.preferredStartDate)))&&
  (value.preferredDurationWeeks===null||(Number.isInteger(value.preferredDurationWeeks)&&Number(value.preferredDurationWeeks)>=1&&Number(value.preferredDurationWeeks)<=52))&&
  Number.isSafeInteger(value.expectedVersion)&&Number(value.expectedVersion)>=0&&
  (value.preferredLocations===undefined||(Array.isArray(value.preferredLocations)&&value.preferredLocations.length<=34&&value.preferredLocations.every(item=>record(item)&&text(item.provinceCode,32)&&codes(item.cityCodes,50))));
}
function allowedForm(value:ProfileInput):ProfileInput {
 return {fullName:value.fullName,majorCode:value.majorCode,yearOfStudy:value.yearOfStudy,yearOfStudyOther:value.yearOfStudyOther??null,bio:value.bio,
  skillCodes:[...value.skillCodes],preferredProvinceCodes:[...value.preferredProvinceCodes],preferredWorkModes:[...value.preferredWorkModes],
  preferredStartDate:value.preferredStartDate,preferredDurationWeeks:value.preferredDurationWeeks,expectedVersion:value.expectedVersion,
  preferredLocations:value.preferredLocations?.map(item=>({provinceCode:item.provinceCode,cityCodes:[...item.cityCodes]}))};
}
export function readProfileDraft(ownerId:string,storage:Storage=localStorage,now=Date.now()):ProfileDraft|null {
 const key=prefix+ownerId;const raw=storage.getItem(key);if(!raw)return null;
 try {
  if(raw.length>50000)throw new Error('oversize');
  const draft:unknown=JSON.parse(raw);
  if(!record(draft)||draft.schemaVersion!==1||draft.ownerId!==ownerId||!Number.isFinite(draft.savedAt)||Number(draft.savedAt)>now+60000||now-Number(draft.savedAt)>draftRetentionMs||!validDraftForm(draft.form))throw new Error('invalid draft');
  return {schemaVersion:1,ownerId,savedAt:Number(draft.savedAt),form:allowedForm(draft.form)};
 }catch{storage.removeItem(key);return null;}
}
export function writeProfileDraft(ownerId:string,form:ProfileInput,storage:Storage=localStorage,now=Date.now()) {
 if(!validDraftForm(form))return false;
 storage.setItem(prefix+ownerId,JSON.stringify({schemaVersion:1,ownerId,savedAt:now,form:allowedForm(form)}));return true;
}
// The M1 host should call this when explicitly logging out or clearing local data.
export function clearProfileDraft(ownerId:string,storage:Storage=localStorage){storage.removeItem(prefix+ownerId);}
export function sameProfileInput(left:ProfileInput,right:ProfileInput) {
 // Profile collections are sets: selection order is not a server-side change.
 const canonical=(value:unknown):unknown=>Array.isArray(value)?value.map(canonical).sort((a,b)=>JSON.stringify(a).localeCompare(JSON.stringify(b))):record(value)?Object.fromEntries(Object.keys(value).sort().map(key=>[key,canonical(value[key])])):value;
 return JSON.stringify(canonical(left))===JSON.stringify(canonical(right));
}
