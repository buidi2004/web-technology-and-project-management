import {request} from '../../shared/api/client';
import type {CatalogItem,CityCatalogItem,Catalogs,CvRef,CvUsage,Page,Profile,ProfileInput,OwnerCv,CvMetadataInput} from '../../shared/api/types';
export const studentsApi = {
  profile:(signal?:AbortSignal)=>request<Profile>('/students/me',{signal}),
  save:(input:ProfileInput)=>request<Profile>('/students/me',{method:'PUT',body:JSON.stringify(input)}),
  cvs:(includeArchived=false,page=1,signal?:AbortSignal)=>request<Page<CvRef>>(`/students/me/cvs?includeArchived=${includeArchived}&page=${page}&pageSize=20`,{signal}),
  usage:(cvId:string,signal?:AbortSignal)=>request<CvUsage>(`/students/me/cvs/${encodeURIComponent(cvId)}/usage`,{signal}),
  catalogs:async(signal?:AbortSignal):Promise<Catalogs>=> {const [majors,skills,provinces,cities]=await Promise.all([request<CatalogItem[]>('/catalogs/majors',{signal}),request<CatalogItem[]>('/catalogs/skills',{signal}),request<CatalogItem[]>('/catalogs/provinces',{signal}),request<CityCatalogItem[]>('/catalogs/cities',{signal})]);return {majors,skills,provinces,cities};},
  upload:(file:File)=> {const form=new FormData();form.append('file',file);return request<CvRef>('/students/me/cvs',{method:'POST',body:form});},
  setDefault:(cvId:string|null,expectedVersion:number)=>request<Profile>('/students/me/default-cv',{method:'PUT',body:JSON.stringify({cvId,expectedVersion})}),
  archive:(id:string,expectedVersion:number)=>request<void>(`/students/me/cvs/${id}/archive`,{method:'POST',body:JSON.stringify({expectedVersion})}),
  restore:(id:string,expectedVersion:number)=>request<void>(`/students/me/cvs/${id}/restore`,{method:'POST',body:JSON.stringify({expectedVersion})}),
  metadata:(id:string,input:CvMetadataInput)=>request<OwnerCv>(`/students/me/cvs/${encodeURIComponent(id)}/metadata`,{method:'PUT',body:JSON.stringify(input)}),
  remove:(id:string,expectedVersion:number)=>request<void>(`/students/me/cvs/${id}?expectedVersion=${expectedVersion}`,{method:'DELETE'}),
};
