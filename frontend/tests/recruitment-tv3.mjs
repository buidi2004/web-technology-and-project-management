// Use the same fresh, local SQL Server fixture as recruitment-tv3.mjs.
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { randomInt } from 'node:crypto';
import { login, student, request, password, run, pdf } from '../../backend/tests/e2e/recruitment-tv3.mjs';

const origin = process.env.TV3_WEB ?? 'http://localhost:5174';
assert.match(origin, /^https?:\/\/(localhost|127\.0\.0\.1):\d+$/);
const browser = await chromium.launch();
const errors = [];
const screenshots = process.env.TV3_SCREENSHOTS;
const period = (await request(null, '/public/periods')).find(p => p.type === 'Ttcs');
const admin = await login('admin', 'Admin@123');

async function workflow(width, height) {
  const title = 'Web Intern ' + run + '-' + width;
  const email = width + '-' + run + '@example.org';
  const taxCode = String(randomInt(1000000000, 9999999999));
  const pages = [];
  async function actor(token) {
    const p = await browser.newPage({ viewport: { width, height }, isMobile: width < 600, hasTouch: width < 600 });
    pages.push(p);
    p.setDefaultTimeout(13000);
    if (token) await p.addInitScript(jwt => localStorage.setItem('internship.access-token', jwt), token);
    p.on('pageerror', e => errors.push(e.message));
    p.on('console', m => { if (m.type() === 'error') errors.push(m.text() + ' ' + m.location().url); });
    p.on('response', r => { if (r.status() >= 400 && r.url().includes('/api/')) errors.push(r.status() + ' ' + r.url()); });
    return p;
  }
  const button = (p, name) => p.getByRole('button', { name, exact: true });
  const row = (p, text) => p.locator('tr').filter({ hasText: text }).first();
  const check = async (p, path, marker) => {
    await p.goto(origin + path);
    if (path.endsWith('/tin-thuc-tap')) await p.getByLabel('Tìm tin thực tập', { exact: true }).fill(title);
    await p.getByText(marker, { exact: false }).filter({ visible: true }).first().waitFor();
    await p.waitForLoadState('networkidle');
    assert.ok(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), 'viewport overflow ' + path);
    console.log(width, path);
  };
  const submit = async (p, target, suffix) => {
    const [res] = await Promise.all([p.waitForResponse(r => r.url().endsWith(suffix) && r.request().method() === 'POST'), target.click()]);
    assert.ok(res.ok(), suffix + ' ' + res.status() + ' ' + (res.ok() ? '' : await res.text()));
    await p.waitForLoadState('networkidle');
    return res.status() === 204 ? null : res.json();
  };
  try {
    const guest = await actor();
    await check(guest, '/dang-ky-doanh-nghiep', 'Đăng ký tài khoản doanh nghiệp');
    for (const [key, val] of Object.entries({ name: 'TV3 ' + run + width, tax: taxCode, address: 'Cao Lãnh, Đồng Tháp',
      rep: 'Trần Minh', contact: 'Lê An', email, phone: '0901234567', password })) await guest.fill('#reg-' + key, val);
    await guest.setInputFiles('#reg-file', { name: 'proof.pdf', mimeType: 'application/pdf', buffer: pdf });
    await guest.getByRole('checkbox').first().check();
    const { companyId } = await submit(guest, button(guest, 'Gửi hồ sơ đăng ký'), '/auth/register-company');
    await guest.getByText('Đã gửi hồ sơ đăng ký doanh nghiệp', { exact: true }).waitFor();
    const school = await actor(admin);
    const review = '/app/duyet-doanh-nghiep';
    await check(school, review, 'Xác thực doanh nghiệp');
    await school.getByLabel('Tìm doanh nghiệp').fill(taxCode);
    await submit(school, button(row(school, taxCode), 'Xác thực'), '/' + companyId + '/verify');

    const token = await login(email, password);
    const hr = await actor(token);
    await check(hr, '/app/doanh-nghiep', 'Hồ sơ doanh nghiệp');
    await check(hr, '/app/tin-tuyen-dung', 'Đăng tin mới');
    await check(hr, '/app/tin-tuyen-dung/moi', 'Đăng tin tuyển dụng');
    await hr.selectOption('#post-period', period.id);
    for (const [key, val] of Object.entries({ title, desc: 'Tham gia phát triển sản phẩm thực tập trên nền tảng web .NET và React',
      req: 'Biết lập trình React và C# cơ bản', location: 'Đồng Tháp', allowance: '3 triệu', deadline: period.registerEnd.slice(0, 10) }))
      await hr.fill('#post-' + key, val);
    const job = await submit(hr, button(hr, 'Gửi duyệt'), '/job-posts');
    await hr.waitForURL('**/app/tin-tuyen-dung');
    await check(school, review, title);
    await submit(school, button(row(school, title), 'Duyệt'), '/' + job.id + '/approve');
    await check(guest, '/tin-thuc-tap', title);
    await check(guest, '/tin-thuc-tap/' + job.id, title);
    if (screenshots) await guest.screenshot({ path: screenshots + '/tin-thuc-tap-' + width + '.png' });

    const sv = await actor((await student('sv001')).token);
    await check(sv, '/app/tin-thuc-tap', title);
    await check(sv, '/app/tin-thuc-tap/' + job.id, title);
    await button(sv, 'Ứng tuyển ngay').click();
    await sv.fill('#apply-cover', 'Em mong muốn tham gia dự án phần mềm thực tế để trau dồi kỹ năng lập trình.');
    const application = await submit(sv, button(sv, 'Gửi đơn ứng tuyển'), '/applications');
    await check(hr, '/app/ung-vien', title);
    const process = async status => {
      await button(row(hr, title), 'Xử lý').click();
      await hr.selectOption('#candidate-status', status);
      if (status === 'interview') {
        await hr.fill('#interview-at', new Date(Date.now() + 86400000).toISOString().slice(0, 16));
        await hr.fill('#interview-location', 'Phòng TV3');
      }
      await submit(hr, button(hr.getByRole('dialog'), 'Cập nhật'), '/' + application.id + '/decision');
      await hr.getByRole('dialog').waitFor({ state: 'hidden' });
    };
    await process('review');
    await process('interview');
    await check(sv, '/app/don-ung-tuyen', 'Phòng TV3');
    await button(row(sv, title), 'Lịch sử').click();
    await button(sv, 'Xem lịch sử xử lý').click();
    await sv.getByText('Đã đặt lịch phỏng vấn', { exact: true }).waitFor();
    if (screenshots) await sv.screenshot({ path: screenshots + '/lich-su-ung-tuyen-' + width + '.png' });
    await sv.keyboard.press('Escape');
    await check(hr, '/app/lich-phong-van', 'Phòng TV3');
    await submit(hr, button(hr, 'Gửi Offer'), '/' + application.id + '/decision');
    await check(hr, '/app/thong-ke-dn', 'Phễu tuyển dụng');
    await check(sv, '/app/don-ung-tuyen', 'đề nghị nhận thực tập cần phản hồi');
    if (screenshots) await sv.screenshot({ path: screenshots + '/offer-' + width + '.png' });
    await button(sv, 'Chấp nhận').first().click();
    const result = await submit(sv, button(sv, 'Chấp nhận đề nghị'), '/' + application.id + '/accept');
    assert.equal((await request(admin, '/internships/' + result.internshipId)).status, 'Pending');
    await request(admin, '/internships/' + result.internshipId + '/cancel', { reason: 'TV3 E2E' });
    const reopened = await request(null, '/job-posts/' + job.id);
    assert.equal(reopened.acceptedCount, 0);
    assert.equal(reopened.status, 'Open');
    await check(hr, '/app/tin-tuyen-dung/' + job.id, 'Chỉnh sửa tin tuyển dụng');
    await request(token, '/job-posts/' + job.id + '/close', {});
    await check(sv, '/app/ung-vien', '403');
    assert.deepEqual(errors, []);
    console.log('PASS', width, 'BR-22 and RBAC, no console errors');
  } catch (err) {
    console.error(errors.slice(0, 8));
    for (const page of pages) console.error(page.url(), (await page.locator('body').innerText()).slice(-290));
    throw err;
  } finally {
    for (const page of pages) await page.context().close();
  }
}

try {
  await workflow(1440, 900);
  await workflow(390, 844);
} finally { await browser.close(); }
