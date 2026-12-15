import {afterEach,describe,expect,it,vi} from 'vitest';
import {ApiError,configureApi,errorMessage,getCvFile,request,safeReturnUrl} from './client';
describe('safe return URL',()=>{
 it.each(['https://evil.test','//evil.test','/\\evil.test','/\n/evil.test','javascript:alert(1)',null])('blocks external value %s',(value)=>expect(safeReturnUrl(value)).toBe('/student/profile'));
 it('keeps internal path and query',()=>expect(safeReturnUrl('/internships/demo?tab=apply')).toBe('/internships/demo?tab=apply'));
});
describe('shared HTTP client',()=>{
 afterEach(()=>{vi.unstubAllGlobals();configureApi({});});
 it('sends in-memory JWT, never serializes it into a URL',async()=>{
  const fetch=vi.fn().mockResolvedValue(new Response(JSON.stringify({ok:true})));vi.stubGlobal('fetch',fetch);configureApi({getAccessToken:()=> 'memory-token'});
  await request('/students/me');expect(fetch.mock.calls[0][0]).toBe('/api/v1/students/me');expect(fetch.mock.calls[0][1].headers.get('Authorization')).toBe('Bearer memory-token');expect(fetch.mock.calls[0][1].cache).toBe('no-store');
 });
 it('does not set multipart content-type boundary manually',async()=>{const fetch=vi.fn().mockResolvedValue(new Response('{}'));vi.stubGlobal('fetch',fetch);await request('/students/me/cvs',{method:'POST',body:new FormData()});expect(fetch.mock.calls[0][1].headers.has('Content-Type')).toBe(false);});
 it('accepts empty 204 response',async()=>{vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response(null,{status:204})));expect(await request('/test')).toBeUndefined();});
 it('invalidates session on 401',async()=>{const onUnauthorized=vi.fn();configureApi({onUnauthorized});vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response(JSON.stringify({code:'UNAUTHENTICATED',message:'expired',traceId:'a',details:null}),{status:401})));await expect(request('/students/me')).rejects.toBeInstanceOf(ApiError);expect(onUnauthorized).toHaveBeenCalledOnce();});
 it('maps version conflicts by error code',()=>expect(errorMessage(new ApiError(409,{code:'VERSION_CONFLICT',message:'arbitrary',details:null,traceId:'a'}))).toContain('phiên khác'));
 it('fetches a private PDF with auth, cancellation and no-store',async()=>{const controller=new AbortController();const fetch=vi.fn().mockResolvedValue(new Response('%PDF-1.7',{headers:{'Content-Type':'application/pdf'}}));vi.stubGlobal('fetch',fetch);configureApi({getAccessToken:()=> 'memory-token'});const file=await getCvFile('cv/a',controller.signal);expect(file.type).toBe('application/pdf');expect(fetch.mock.calls[0][0]).toBe('/api/v1/students/me/cvs/cv%2Fa/file');expect(fetch.mock.calls[0][1].headers.get('Authorization')).toBe('Bearer memory-token');expect(fetch.mock.calls[0][1].signal).toBe(controller.signal);expect(fetch.mock.calls[0][1].cache).toBe('no-store');});
 it('invalidates auth on a binary endpoint 401 even for a non-JSON error',async()=>{const onUnauthorized=vi.fn();configureApi({onUnauthorized});vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response('expired',{status:401})));await expect(getCvFile('cv')).rejects.toMatchObject({status:401});expect(onUnauthorized).toHaveBeenCalledOnce();});
 it('rejects HTML returned instead of a PDF',async()=>{vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response('<html>login</html>',{headers:{'Content-Type':'text/html'}})));await expect(getCvFile('cv')).rejects.toThrow('Invalid PDF response type');});
});
