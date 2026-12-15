import {test,expect} from '../../web/node_modules/@playwright/test/index.mjs';
import {resolve} from 'node:path';

test('Scalar renders the reviewed OpenAPI document using local assets',async({page})=>{
 test.skip(process.env.M2_LIVE!=='true','Start the Development API and set M2_LIVE=true.');
 const loaded=page.waitForResponse(r=>r.url()==='http://127.0.0.1:5082/openapi/v1.json');
 await page.goto('http://127.0.0.1:5082/scalar');const response=await loaded;expect(response.status()).toBe(200);
 const contract=await response.json();expect(contract.paths['/students/me/cvs/{id}/usage']).toBeTruthy();
 await expect(page.getByRole('heading',{name:/M2 Students & CV/}).first()).toBeVisible();
 await expect(page.getByText('/students/me/cvs/{id}/usage',{exact:true}).first()).toBeVisible();
 await page.screenshot({path:resolve(import.meta.dirname,'../../docs/evidence/scalar-sqlserver.png')});
});
test('real UI -> M2 API -> SQL Server: save profile, upload, default, archive, delete',async({page})=>{
 test.skip(process.env.M2_LIVE!=='true','Start real M2/SQL Server and set M2_LIVE=true. No HTTP mocking.');
 let createdCvId:string|null=null;
 try {
 await page.goto('/student/profile');await page.getByLabel('Danh tính phát triển').selectOption('10000000-0000-0000-0000-000000000002');await expect(page.getByRole('textbox',{name:'Họ và tên',exact:true})).toBeVisible();
 await page.getByRole('textbox',{name:'Họ và tên',exact:true}).fill(`Sinh viên kiểm thử E2E ${Date.now()}`);await page.getByRole('combobox',{name:'Chuyên ngành',exact:true}).selectOption('IT');await page.getByRole('combobox',{name:'Năm học',exact:true}).selectOption('0');await page.getByRole('textbox',{name:'Năm học khác',exact:true}).fill('Năm 5');await page.getByLabel('Tỉnh/thành phố',{exact:true}).selectOption('DT');await page.getByLabel('Thành phố/khu vực',{exact:true}).selectOption('DT_SA_DEC');await page.getByRole('button',{name:'Thêm địa điểm'}).click();await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');await page.reload();await page.getByLabel('Danh tính phát triển').selectOption('10000000-0000-0000-0000-000000000002');await expect(page.getByLabel('Mã sinh viên',{exact:true})).toHaveValue('DEMO2026002');await expect(page.getByRole('textbox',{name:'Năm học khác',exact:true})).toHaveValue('Năm 5');await expect(page.getByRole('list',{name:'Địa điểm đã chọn'})).toContainText('Sa Đéc');
 await page.getByRole('button',{name:'Xem trước hồ sơ',exact:true}).click();await expect(page.getByRole('dialog',{name:'Xem trước hồ sơ'})).toContainText('Năm 5');await page.getByRole('button',{name:'Tiếp tục chỉnh sửa'}).click();
 await page.getByRole('link',{name:'Quản lý CV',exact:true}).click();await page.getByRole('button',{name:'Tải lên CV mới'}).click();await page.locator('input[type=file]').setInputFiles(resolve(import.meta.dirname,'../../contracts/v1/fixtures/cv-demo-data.pdf'));const uploaded=page.waitForResponse(response=>response.request().method()==='POST'&&new URL(response.url()).pathname==='/api/v1/students/me/cvs');await page.getByRole('button',{name:'Tải lên CV',exact:true}).click();const uploadedCv=await (await uploaded).json();createdCvId=uploadedCv.cvId;await expect(page.getByRole('heading',{name:'cv-demo-data.pdf'})).toBeVisible();await page.getByLabel('Thao tác với cv-demo-data.pdf',{exact:true}).click();await page.getByRole('button',{name:'Đổi tên & ghi chú'}).click();await page.getByLabel('Tên hiển thị CV').fill('CV E2E React');await page.getByLabel('Ghi chú riêng').fill('Ghi chú E2E riêng tư');await page.getByRole('button',{name:'Lưu thông tin CV'}).click();await expect(page.getByRole('heading',{name:'CV E2E React'})).toBeVisible();await expect(page.locator('.cv-private-note')).toContainText('Ghi chú E2E riêng tư');
 await page.getByLabel('Thao tác với cv-demo-data.pdf',{exact:true}).click();await page.getByRole('button',{name:'Đặt mặc định',exact:true}).click();await expect(page.getByText('Mặc định',{exact:true})).toBeVisible();
 await expect(page.getByText('Chưa dùng trong đơn',{exact:true})).toBeVisible();
 // StrictMode may cancel its first probe after headers. Verify a completed request and the actual rendered blob, not an aborted CDP response body.
 const pdf=page.waitForResponse(async response=>{
  if(!response.url().endsWith('/'+createdCvId+'/file')||response.request().method()!=='GET')return false;
  return await response.finished()===null&&response.request().failure()===null;
 });
 await page.getByRole('button',{name:'Xem trước cv-demo-data.pdf',exact:true}).click();const fileResponse=await pdf;
 expect(fileResponse.status()).toBe(200);expect(fileResponse.headers()['cache-control']).toContain('no-store');expect(fileResponse.headers()['x-content-type-options']).toBe('nosniff');
 const frame=page.getByRole('dialog',{name:'Xem trước CV'}).locator('iframe');await expect(frame).toHaveAttribute('src',/^blob:/);
 const renderedPdf=await frame.evaluate(async element=>{const response=await fetch((element as HTMLIFrameElement).src.split('#')[0]);const bytes=new Uint8Array(await response.arrayBuffer());return {size:bytes.length,prefix:new TextDecoder().decode(bytes.subarray(0,5)),type:response.headers.get('content-type')};});
 expect(renderedPdf.prefix).toBe('%PDF-');expect(renderedPdf.size).toBe(uploadedCv.sizeBytes);expect(renderedPdf.type).toContain('application/pdf');
 await expect(page.getByRole('dialog').locator('iframe')).toHaveAttribute('src',/^blob:/);await page.waitForTimeout(2500);await page.screenshot({path:resolve(import.meta.dirname,'../../docs/evidence/live-m2-preview.png')});await page.getByRole('button',{name:'Đóng bản xem trước',exact:true}).click();
 await page.evaluate(()=>window.scrollTo(0,0));await page.screenshot({path:resolve(import.meta.dirname,'../../docs/evidence/live-m2-cvs.png'),fullPage:true});
 const download=page.waitForEvent('download');await page.getByRole('button',{name:'Tải xuống cv-demo-data.pdf'}).click();expect((await download).suggestedFilename()).toBe('cv-demo-data.pdf');
 await page.getByLabel('Thao tác với cv-demo-data.pdf',{exact:true}).click();await page.getByRole('button',{name:'Lưu trữ',exact:true}).click();await page.getByRole('button',{name:'Xác nhận lưu trữ'}).click();await expect(page.getByRole('heading',{name:'CV tiếp theo của bạn bắt đầu ở đây'})).toBeVisible();
 await page.getByRole('button',{name:/Đã lưu trữ/}).click();await page.getByRole('button',{name:'Xem trước cv-demo-data.pdf',exact:true}).click();await expect(page.getByRole('dialog').locator('iframe')).toHaveAttribute('src',/^blob:/);await expect(page.getByRole('dialog')).toContainText('Đã lưu trữ');await page.getByRole('button',{name:'Đóng bản xem trước',exact:true}).click();await page.getByRole('button',{name:'Bỏ lưu trữ cv-demo-data.pdf',exact:true}).click();await page.getByRole('button',{name:'Xác nhận bỏ lưu trữ'}).click();await expect(page.getByText('Chưa có CV lưu trữ')).toBeVisible();await page.getByRole('button',{name:/Đang hoạt động/}).click();await expect(page.getByRole('heading',{name:'CV E2E React'})).toBeVisible();await expect(page.getByText('Mặc định',{exact:true})).toHaveCount(0);
 await page.getByLabel('Thao tác với cv-demo-data.pdf',{exact:true}).click();await page.getByRole('button',{name:'Lưu trữ',exact:true}).click();await page.getByRole('button',{name:'Xác nhận lưu trữ'}).click();await page.getByRole('button',{name:/Đã lưu trữ/}).click();await page.getByLabel('Thao tác với cv-demo-data.pdf',{exact:true}).click();await page.getByRole('button',{name:'Xóa CV',exact:true}).click();await page.getByRole('button',{name:'Xác nhận xóa'}).click();await expect(page.getByText('Chưa có CV lưu trữ')).toBeVisible();
 }finally{
  // Only the UUID created by this test is eligible for cleanup, even after an assertion failure.
  if(createdCvId){
   const headers={'X-Dev-User':'10000000-0000-0000-0000-000000000002'};
   const exists=await page.request.get('http://127.0.0.1:5082/api/v1/students/me/cvs/'+createdCvId+'/usage',{headers});
   if(exists.ok()){
    const profile=await (await page.request.get('http://127.0.0.1:5082/api/v1/students/me',{headers})).json();
    const removed=await page.request.delete('http://127.0.0.1:5082/api/v1/students/me/cvs/'+createdCvId+'?expectedVersion='+profile.version,{headers});
    expect([204,404]).toContain(removed.status());
   }
  }
 }

});

