import {useCallback,useEffect,useState} from 'react';
import {ApiError,errorMessage,request} from '../../shared/api/client';
import type {Catalogs,OwnerCv,Page,Profile} from '../../shared/api/types';
import {studentsApi} from './api';
export function useStudentData() {
 const [profile,setProfile]=useState<Profile|null>(null);const [cvs,setCvs]=useState<OwnerCv[]>([]);const [catalogs,setCatalogs]=useState<Catalogs>({majors:[],skills:[],provinces:[]});
 const [loading,setLoading]=useState(true);const [error,setError]=useState('');const [revision,setRevision]=useState(0);
 const reload=useCallback(()=>setRevision(x=>x+1),[]);
 useEffect(()=>{
  const controller=new AbortController();setLoading(true);setError('');
  async function load() {
   const profileRequest=studentsApi.profile(controller.signal).catch(e=>{if(e instanceof ApiError&&e.status===404)return null;throw e;});
   const allCvs=async()=>{const list:OwnerCv[]=[];let page=1;let total=0;do{const res=await request<Page<OwnerCv>>(`/students/me/cvs?includeArchived=true&page=${page++}&pageSize=100`,{signal:controller.signal});list.push(...res.items);total=res.totalItems;if(!res.items.length)break;}while(list.length<total);return list;};
   try {const [p,c,cat]=await Promise.all([profileRequest,allCvs(),studentsApi.catalogs(controller.signal)]);if(!controller.signal.aborted){setProfile(p);setCvs(c);setCatalogs(cat);}}
   catch(e){if(!controller.signal.aborted)setError(errorMessage(e));}finally{if(!controller.signal.aborted)setLoading(false);}
  }
  void load();return()=>controller.abort();
 },[revision]);
 return {profile,setProfile,cvs,catalogs,loading,error,reload};
}
