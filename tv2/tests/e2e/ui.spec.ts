import {test,expect,type Page} from '../../web/node_modules/@playwright/test/index.mjs';
import {readFile} from 'node:fs/promises';
import {resolve} from 'node:path';
import type {OwnerCv} from '../../web/src/shared/api/types';
const fixtures=resolve(import.meta.dirname,'../../contracts/v1/fixtures');
async function fakeM2(page:Page) {
 let profile=JSON.parse(await readFile(resolve(fixtures,'student-profile.json'),'utf8'));
 const cvs:OwnerCv[]=[{cvId:'20000000-0000-0000-0000-000000000001',studentUserId:profile.studentUserId,originalFilename:'Nguyen_Minh_An_Frontend.pdf',sizeBytes:152472,createdAt:'2026-12-12T02:00:00Z',archivedAt:null},{cvId:'20000000-0000-0000-0000-000000000002',studentUserId:profile.studentUserId,originalFilename:'Nguyen_Minh_An_General.pdf',sizeBytes:120235,createdAt:'2026-12-11T02:00:00Z',archivedAt:null}];
 profile.defaultCvId=cvs[0].cvId;
 await page.route('**/api/v1/**',async route=>{
  const url=new URL(route.request().url());const path=url.pathname;const method=route.request().method();
  if(path.includes('/catalogs/')){const name=path.split('/').at(-1);return route.fulfill({contentType:'application/json',body:await readFile(resolve(fixtures,'../../catalogs',`${name}.json`),'utf8')});}
  if(path==='/api/v1/students/me'&&method==='GET')return route.fulfill({json:profile});
  if(path==='/api/v1/students/me'&&method==='PUT'){const body=route.request().postDataJSON();if(body.expectedVersion!==profile.version)return route.fulfill({status:409,json:{code:'VERSION_CONFLICT',message:'stale',details:null,traceId:'ui-fixture'}});const {expectedVersion,...fields}=body;profile={...profile,...fields,version:expectedVersion+1};return route.fulfill({json:profile});}
  if(path.endsWith('/cvs')&&method==='GET')return route.fulfill({json:{items:cvs,page:1,pageSize:100,totalItems:cvs.length}});
  const cv=cvs.find(c=>path.includes(c.cvId));
  if(cv&&method==='PUT'&&path.endsWith('/metadata')){
   const input=route.request().postDataJSON();if(input.expectedVersion!==profile.version)return route.fulfill({status:409,json:{code:'VERSION_CONFLICT',message:'stale',details:null,traceId:'ui-fixture'}});
   cv.displayName=input.displayName?.trim()||null;cv.privateNote=input.privateNote?.trim()||null;profile.version++;return route.fulfill({json:cv});
  }
  if(cv&&method==='POST'&&(path.endsWith('/archive')||path.endsWith('/restore'))){
   if(route.request().postDataJSON().expectedVersion!==profile.version)return route.fulfill({status:409,json:{code:'VERSION_CONFLICT',message:'stale',details:null,traceId:'ui-fixture'}});
   cv.archivedAt=path.endsWith('/archive')?new Date().toISOString():null;
   if(cv.archivedAt&&profile.defaultCvId===cv.cvId)profile.defaultCvId=null;
   profile.version++;return route.fulfill({status:204});
  }
  if(cv&&path.endsWith('/usage')&&method==='GET')return route.fulfill({json:{cvId:cv.cvId,isReferenced:cv===cvs[0],canDelete:cv!==cvs[0]}});
  if(cv&&path.endsWith('/file')&&method==='GET')return route.fulfill({contentType:'application/pdf',headers:{'Cache-Control':'no-store','X-Content-Type-Options':'nosniff'},body:await readFile(resolve(fixtures,'cv-demo-data.pdf'))});
  return route.fulfill({status:404,json:{code:'NOT_FOUND',message:'UI fixture route not implemented',details:null,traceId:'ui-fixture'}});
 });
}
test.beforeEach(async({page})=>{await fakeM2(page);});
test('profile responsive, save form, readonly identity and screenshot',async({page},info)=>{
 const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));await page.goto('/student/profile');await expect(page.getByRole('textbox',{name:'Họ và tên',exact:true})).toHaveValue('Nguyễn Minh An (hư cấu)');await expect(page.getByLabel('Mã sinh viên',{exact:true})).toHaveAttribute('readonly','');
 await expect(page.locator('body')).toHaveJSProperty('scrollWidth',await page.locator('body').evaluate(e=>e.clientWidth));
 await page.getByRole('textbox',{name:'Họ và tên',exact:true}).fill('Nguyễn Minh An');await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');
 await page.evaluate(()=>{(document.activeElement as HTMLElement)?.blur();window.scrollTo(0,0);});await page.screenshot({path:resolve(fixtures,`../../../docs/evidence/ui-profile-${info.project.name}.png`),fullPage:true});expect(errors).toEqual([]);
});
test('CV library, upload validation and modal keyboard',async({page},info)=>{
 const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));await page.goto('/student/cvs');await expect(page.getByText('Nguyen_Minh_An_Frontend.pdf',{exact:true})).toBeVisible();await expect(page.getByText('Mặc định',{exact:true})).toBeVisible();
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth)).toBe(true);
 await page.evaluate(()=>{(document.activeElement as HTMLElement)?.blur();window.scrollTo(0,0);});await page.screenshot({path:resolve(fixtures,`../../../docs/evidence/ui-cvs-${info.project.name}.png`),fullPage:true});
 await page.getByRole('button',{name:'Tải lên CV mới'}).click();await expect(page.getByRole('dialog')).toBeVisible();await page.locator('input[type=file]').setInputFiles({name:'fake.exe',mimeType:'application/pdf',buffer:Buffer.from('bad')});await expect(page.getByRole('alert')).toContainText('PDF');await expect(page.getByRole('button',{name:'Tải lên CV',exact:true})).toBeDisabled();
 await page.keyboard.press('Escape');await expect(page.getByRole('dialog')).toHaveCount(0);await expect(page.getByRole('button',{name:'Tải lên CV mới'})).toBeFocused();
 await page.getByRole('button',{name:/Đã lưu trữ/}).click();await expect(page.getByText('Chưa có CV lưu trữ')).toBeVisible();expect(errors).toEqual([]);
});
test('navigation works with keyboard on mobile and desktop',async({page})=>{
 await page.goto('/student/profile');await expect(page.getByRole('heading',{name:'Hồ sơ cá nhân',exact:true})).toBeVisible();const menu=page.getByRole('button',{name:'Mở menu',exact:true});if(await menu.isVisible()){await menu.focus();await page.keyboard.press('Enter');}
 const link=page.getByRole('navigation',{name:'Điều hướng chính'}).getByRole('link',{name:'Quản lý CV PDF'});await link.focus();await page.keyboard.press('Enter');await expect(page).toHaveURL(/\/student\/cvs$/);await expect(page.getByRole('heading',{name:'Quản lý CV',exact:true})).toBeVisible();
});
test('drawer isolates keyboard focus and closes with Escape or desktop resize',async({page})=>{
 await page.goto('/student/profile');await expect(page.getByRole('textbox',{name:'Họ và tên',exact:true})).toBeVisible();
 const menu=page.getByRole('button',{name:'Mở menu',exact:true});
 if(!(await menu.isVisible())){await expect(page.getByRole('navigation',{name:'Điều hướng chính'})).toBeVisible();return;}
 await expect(page.locator('.sidebar')).toHaveAttribute('inert','');
 await page.keyboard.press('Tab');await expect(page.getByRole('link',{name:'Đến nội dung chính'})).toBeFocused();
 await page.keyboard.press('Tab');await expect(menu).toBeFocused();expect(await page.locator('.sidebar').evaluate(el=>el.contains(document.activeElement))).toBe(false);
 await page.keyboard.press('Enter');const drawer=page.getByRole('dialog',{name:'Điều hướng sinh viên'});await expect(drawer).toBeVisible();
 await expect(page.locator('.app-main')).toHaveAttribute('inert','');
 const links=drawer.locator('a[href],button:not(:disabled)');await links.last().focus();await page.keyboard.press('Tab');await expect(links.first()).toBeFocused();
 await page.keyboard.press('Shift+Tab');await expect(links.last()).toBeFocused();
 await page.keyboard.press('Escape');await expect(page.getByRole('dialog')).toHaveCount(0);await expect(menu).toBeFocused();
 await menu.click();await page.setViewportSize({width:1366,height:1000});await expect(page.locator('.app-main')).not.toHaveAttribute('inert','');await expect(page.locator('.sidebar-overlay')).toHaveCount(0);
});

test('unsaved edits survive cancel and guard links and browser back',async({page})=>{
 await page.goto('/student/profile');const name=page.getByRole('textbox',{name:'Họ và tên',exact:true});await name.fill('Tên chưa lưu');
 await page.getByRole('link',{name:'Quản lý CV',exact:true}).click();await expect(page.getByRole('dialog')).toContainText('chưa lưu');await page.getByRole('button',{name:'Ở lại chỉnh sửa'}).click();await expect(name).toHaveValue('Tên chưa lưu');await expect(page).toHaveURL(/\/student\/profile$/);
 await page.getByRole('link',{name:'Quản lý CV',exact:true}).click();await page.getByRole('button',{name:'Rời trang, giữ nháp'}).click();await expect(page).toHaveURL(/\/student\/cvs$/);
 await page.getByRole('link',{name:'Cập nhật kỹ năng trong hồ sơ'}).click();await page.getByRole('button',{name:'Khôi phục nháp'}).click();await name.fill('Chặn lịch sử');await page.evaluate(()=>history.back());await expect(page.getByRole('dialog')).toContainText('chưa lưu');await page.getByRole('button',{name:'Ở lại chỉnh sửa'}).click();await expect(name).toHaveValue('Chặn lịch sử');
 await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');await page.getByRole('link',{name:'Quản lý CV',exact:true}).click();await expect(page).toHaveURL(/\/student\/cvs$/);await expect(page.getByRole('dialog')).toHaveCount(0);
});

test('profile checklist focuses the right field and protects navigation to CVs',async({page})=>{
 await page.goto('/student/profile');
 await page.getByRole('button',{name:'Đi đến giới thiệu bản thân'}).click();await expect(page.locator('#profile-bio')).toBeFocused();
 await page.getByRole('button',{name:'Đi đến kỹ năng nổi bật'}).click();await expect(page.locator('#skill-search')).toBeFocused();
 await page.getByRole('button',{name:'Đi đến thông tin cá nhân'}).click();const name=page.getByRole('textbox',{name:'Họ và tên',exact:true});await expect(name).toBeFocused();await name.fill('Thay đổi từ checklist');
 await page.getByRole('button',{name:'Đi đến nguyện vọng thực tập'}).click();await expect(page.locator('#preferred-province')).toBeFocused();
 await page.getByRole('button',{name:'Đi đến cv sẵn sàng ứng tuyển'}).click();await expect(page.getByRole('dialog')).toContainText('chưa lưu');await page.getByRole('button',{name:'Ở lại chỉnh sửa'}).click();await expect(name).toHaveValue('Thay đổi từ checklist');
});

test('CV usage badges control delete and PDF preview is private and responsive',async({page},info)=>{
 const errors:string[]=[];page.on('pageerror',e=>errors.push(e.message));await page.goto('/student/cvs');
 const used=page.locator('article.cv-item').filter({has:page.getByRole('heading',{name:'Nguyen_Minh_An_Frontend.pdf'})});const unused=page.locator('article.cv-item').filter({has:page.getByRole('heading',{name:'Nguyen_Minh_An_General.pdf'})});
 await expect(used).toContainText('Đã dùng trong đơn');await used.locator('summary').click();await expect(used.getByRole('button',{name:'Xóa CV',exact:true})).toBeDisabled();await expect(used.getByRole('button',{name:'Lưu trữ',exact:true})).toBeEnabled();await used.locator('summary').click();
 await expect(unused).toContainText('Chưa dùng trong đơn');await unused.locator('summary').click();await expect(unused.getByRole('button',{name:'Xóa CV',exact:true})).toBeEnabled();await unused.locator('summary').click();
 const pdf=page.waitForResponse(r=>r.url().includes('/20000000-0000-0000-0000-000000000001/file'));
 const trigger=used.getByRole('button',{name:'Xem trước Nguyen_Minh_An_Frontend.pdf'});await trigger.click();expect((await pdf).status()).toBe(200);
 const dialog=page.getByRole('dialog',{name:'Xem trước CV'});await expect(dialog.locator('iframe')).toHaveAttribute('src',/^blob:/);await expect(dialog).toBeVisible();expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
 // The native PDF plugin paints outside the page DOM; settle its renderer for the evidence image.
 await page.waitForTimeout(2500);await page.screenshot({path:resolve(fixtures,`../../../docs/evidence/ui-preview-${info.project.name}.png`)});await dialog.getByRole('button',{name:'Đóng bản xem trước',exact:true}).click();await expect(page.getByRole('dialog')).toHaveCount(0);await expect(trigger).toBeFocused();expect(errors).toEqual([]);
});

test('other year can be empty or custom and province controls its city options',async({page},info)=>{
 await page.goto('/student/profile');const year=page.getByRole('combobox',{name:'Năm học',exact:true});
 await expect(year.locator('option')).toHaveCount(5);await year.selectOption('0');
 const other=page.getByRole('textbox',{name:'Năm học khác',exact:true});await expect(other).not.toHaveAttribute('required','');
 await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');await page.reload();await expect(year).toHaveValue('0');await expect(other).toHaveValue('');
 await other.fill('Đã tốt nghiệp');
 const province=page.getByLabel('Tỉnh/thành phố',{exact:true});const city=page.getByLabel('Thành phố/khu vực',{exact:true});
 await expect(province.locator('option')).toHaveCount(35);await expect(city).toBeDisabled();await province.selectOption('DT');
 await expect(city.locator('option[value="HCM_THU_DUC"]')).toHaveCount(0);await city.selectOption('DT_CAO_LANH');await page.getByRole('button',{name:'Thêm địa điểm'}).click();
 await province.selectOption('HCM');await expect(city).toHaveValue('');await expect(city.locator('option[value="DT_CAO_LANH"]')).toHaveCount(0);await city.selectOption('HCM_THU_DUC');await page.getByRole('button',{name:'Thêm địa điểm'}).click();
 await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');await page.reload();
 await expect(other).toHaveValue('Đã tốt nghiệp');await expect(page.getByRole('list',{name:'Địa điểm đã chọn'})).toContainText('Cao Lãnh');await expect(page.getByRole('list',{name:'Địa điểm đã chọn'})).toContainText('Thủ Đức');
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
 await page.locator('#preferences').scrollIntoViewIfNeeded();await page.screenshot({path:resolve(fixtures,'../../../docs/evidence/location-preferences-'+info.project.name+'.png')});
 await year.selectOption('4');await expect(other).toHaveCount(0);
});
test('archived CV has a visible restore action and returns to active without default',async({page},info)=>{
 await page.goto('/student/cvs');const filename='Nguyen_Minh_An_Frontend.pdf';
 const card=page.locator('article.cv-item').filter({has:page.getByRole('heading',{name:filename})});
 await card.locator('summary').click();await card.getByRole('button',{name:'Lưu trữ',exact:true}).click();await page.getByRole('button',{name:'Xác nhận lưu trữ'}).click();
 await page.getByRole('button',{name:/Đã lưu trữ/}).click();await expect(card).toContainText('Đã dùng trong đơn');
 const restore=page.getByRole('button',{name:'Bỏ lưu trữ '+filename,exact:true});await expect(restore).toBeVisible();
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
 await page.screenshot({path:resolve(fixtures,'../../../docs/evidence/cv-restore-'+info.project.name+'.png'),fullPage:true});
 await restore.click();await page.getByRole('button',{name:'Xác nhận bỏ lưu trữ'}).click();await expect(page.getByText('Chưa có CV lưu trữ')).toBeVisible();
 await page.getByRole('button',{name:/Đang hoạt động/}).click();await expect(card).toBeVisible();await expect(card.getByText('Mặc định',{exact:true})).toHaveCount(0);
});

test('profile draft survives reload, stays local until submitted, and can be discarded',async({page})=>{
 let writes=0;page.on('request',request=>{if(request.method()==='PUT'&&new URL(request.url()).pathname==='/api/v1/students/me')writes++;});
 await page.goto('/student/profile');const name=page.getByRole('textbox',{name:'Họ và tên',exact:true});await name.fill('Bản nháp chưa gửi');await expect(page.getByText(/Đã lưu nháp lúc/)).toBeVisible();expect(writes).toBe(0);
 page.once('dialog',dialog=>dialog.accept());await page.reload();await expect(page.getByRole('region',{name:'Bản nháp hồ sơ'})).toBeVisible();await expect(name).toBeDisabled();
 await page.getByRole('button',{name:'Khôi phục nháp'}).click();await expect(name).toHaveValue('Bản nháp chưa gửi');await page.getByRole('button',{name:'Bỏ bản nháp'}).click();await expect(name).toHaveValue('Nguyễn Minh An (hư cấu)');
 await name.fill('Sửa rồi hoàn tác');await expect(page.getByText(/Đã lưu nháp lúc/)).toBeVisible();await name.fill('Nguyễn Minh An (hư cấu)');await expect(page.getByText(/Đã lưu nháp lúc/)).toHaveCount(0);await page.reload();await expect(page.getByRole('region',{name:'Bản nháp hồ sơ'})).toHaveCount(0);
 await name.fill('Hồ sơ đã gửi');await page.getByRole('button',{name:'Lưu thay đổi'}).click();await expect(page.getByRole('status')).toContainText('Đã lưu hồ sơ');expect(writes).toBe(1);
 await page.reload();await expect(name).toHaveValue('Hồ sơ đã gửi');await expect(page.getByRole('region',{name:'Bản nháp hồ sơ'})).toHaveCount(0);
});
test('draft recovery and deletion stay isolated while switching development accounts',async({page})=>{
 await page.goto('/student/profile');const name=page.getByRole('textbox',{name:'Họ và tên',exact:true});const account=page.getByLabel('Danh tính phát triển');
 await name.fill('Nháp riêng sinh viên 1');await expect(page.getByText(/Đã lưu nháp lúc/)).toBeVisible();await account.selectOption('10000000-0000-0000-0000-000000000002');await expect(name).toHaveValue('Nguyễn Minh An (hư cấu)');await expect(page.getByRole('region',{name:'Bản nháp hồ sơ'})).toHaveCount(0);
 await name.fill('Nháp riêng sinh viên 2');await expect(page.getByText(/Đã lưu nháp lúc/)).toBeVisible();await account.selectOption('10000000-0000-0000-0000-000000000001');await page.getByRole('button',{name:'Khôi phục nháp'}).click();await expect(name).toHaveValue('Nháp riêng sinh viên 1');await page.getByRole('button',{name:'Bỏ bản nháp'}).click();
 await account.selectOption('10000000-0000-0000-0000-000000000002');await page.getByRole('button',{name:'Khôi phục nháp'}).click();await expect(name).toHaveValue('Nháp riêng sinh viên 2');
});
test('owner CV labels persist without changing downloads and profile preview excludes private notes',async({page},info)=>{
 await page.goto('/student/cvs');const filename='Nguyen_Minh_An_Frontend.pdf';const card=page.locator('article.cv-item').filter({has:page.locator('h3[title="'+filename+'"]')});
 await card.locator('summary').click();await card.getByRole('button',{name:'Đổi tên & ghi chú'}).click();const editor=page.getByRole('dialog',{name:'Tên hiển thị và ghi chú CV'});
 await editor.getByLabel('Tên hiển thị CV').fill('CV React cho Frontend');await editor.getByLabel('Ghi chú riêng').fill('GHI CHÚ RIÊNG — chỉ chủ sở hữu xem');await editor.getByRole('button',{name:'Lưu thông tin CV'}).click();await expect(card.getByRole('heading',{name:'CV React cho Frontend'})).toBeVisible();await expect(card).toContainText('GHI CHÚ RIÊNG');
 const downloaded=page.waitForEvent('download');await card.getByRole('button',{name:'Tải xuống '+filename}).click();expect((await downloaded).suggestedFilename()).toBe(filename);
 await page.reload();await expect(card.getByRole('heading',{name:'CV React cho Frontend'})).toBeVisible();await page.getByRole('link',{name:'Cập nhật kỹ năng trong hồ sơ',exact:true}).click();
 const name=page.getByRole('textbox',{name:'Họ và tên',exact:true});await name.fill('Nguyễn An — xem trước');await page.getByRole('button',{name:'Xem trước hồ sơ',exact:true}).click();
 const preview=page.getByRole('dialog',{name:'Xem trước hồ sơ',exact:true});await expect(preview.getByRole('heading',{name:'Nguyễn An — xem trước',exact:true})).toBeVisible();await expect(preview).toContainText('có thay đổi chưa lưu');await expect(preview).not.toContainText('GHI CHÚ RIÊNG');await expect(preview).not.toContainText('CV React cho Frontend');
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);await page.screenshot({path:resolve(fixtures,'../../../docs/evidence/profile-preview-'+info.project.name+'.png')});
 await page.keyboard.press('Escape');await expect(preview).toHaveCount(0);await expect(name).toHaveValue('Nguyễn An — xem trước');
});

