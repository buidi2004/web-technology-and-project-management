// Use the same fresh, local SQL Server fixture as recruitment-tv3.mjs.
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { randomInt } from 'node:crypto';
import { student, request, password, run, pdf } from '../../backend/tests/e2e/recruitment-tv3.mjs';

const origin = process.env.TV3_WEB ?? 'http://localhost:5174';
assert.match(origin, /^https?:\/\/(localhost|127\.0\.0\.1):\d+$/);
const browser = await chromium.launch();
const errors = [];
const screenshots = process.env.TV3_SCREENSHOTS;
const period = (await request(null, '/public/periods')).find(p => p.type === 'Ttcs');


async function workflow(width, height) {
  const title = 'Web Intern ' + run + '-' + width;
  const email = width + '-' + run + '@example.org';
  const taxCode = String(randomInt(1000000000, 9999999999));
  const pages = [];
  async function actor() {
    const p = await browser.newPage({ viewport: { width, height }, isMobile: width < 600, hasTouch: width < 600 });
    pages.push(p);
    p.setDefaultTimeout(13000);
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
  async function signIn(identifier, secret) {
    const page = await actor();
    await page.goto(origin + '/dang-nhap');
    await page.fill('#login-username', identifier);
    await page.fill('#login-password', secret);
    const result = await submit(page, button(page, 'Đăng nhập'), '/auth/login');
    await page.waitForURL('**/app**');
    return { page, token: result.accessToken };
  }
  try {
    const guest = await actor();
    await check(guest, '/dang-ky-doanh-nghiep', 'Đăng ký tài khoản doanh nghiệp');
    for (const [key, val] of Object.entries({ name: 'TV3 ' + run + width, tax: taxCode, address: 'Cao Lãnh, Đồng Tháp',
      rep: 'Trần Minh', contact: 'Lê An', email, phone: '0901234567', password })) await guest.fill('#reg-' + key, val);
    await guest.setInputFiles('#reg-file', { name: 'proof.pdf', mimeType: 'application/pdf', buffer: pdf });
    await guest.getByRole('checkbox').first().check();
    const { companyId } = await submit(guest, button(guest, 'Gửi hồ sơ đăng ký'), '/auth/register-company');
    await guest.getByText('Đã gửi hồ sơ đăng ký doanh nghiệp', { exact: true }).waitFor();
    const { page: school, token: admin } = await signIn('admin', 'Admin@123');
    const review = '/app/duyet-doanh-nghiep';
    await check(school, review, 'Xác thực doanh nghiệp');
    await school.getByLabel('Tìm doanh nghiệp').fill(taxCode);
    const decideCompany = async (action, reason, endpoint) => {
      await button(row(school, taxCode), action).click();
      await school.fill('#company-reason', reason);
      await submit(school, button(school.getByRole('dialog'), action), '/' + companyId + endpoint);
      await school.getByRole('dialog').waitFor({ state: 'hidden' });
    };
    await decideCompany('Từ chối', 'Vui lòng bổ sung bản có dấu', '/verify');
    await guest.getByRole('link', { name: 'Tra cứu hồ sơ doanh nghiệp' }).click();
    await guest.fill('#review-email', email);
    await guest.fill('#review-password', password);
    await submit(guest, button(guest, 'Tra cứu hồ sơ'), '/auth/company-review');
    await guest.getByText('Vui lòng bổ sung bản có dấu').waitFor();
    await guest.setInputFiles('#review-file', { name: 'replacement.pdf', mimeType: 'application/pdf', buffer: pdf });
    if (screenshots) await guest.screenshot({ path: screenshots + '/bo-sung-' + width + '.png' });
    await submit(guest, button(guest, 'Gửi lại hồ sơ'), '/auth/resubmit-company');
    await guest.getByText('Hồ sơ đang chờ Giáo vụ xét duyệt').waitFor();
    assert.ok(await guest.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1));
    await check(school, review, 'Xác thực doanh nghiệp');
    await school.getByLabel('Tìm doanh nghiệp').fill(taxCode);
    await school.selectOption('[aria-label="Trạng thái xác thực"]', 'pending');
    await submit(school, button(row(school, taxCode), 'Xác thực'), '/' + companyId + '/verify');

    const { page: hr, token } = await signIn(email, password);
    await check(hr, '/app/doanh-nghiep', 'Hồ sơ doanh nghiệp');
    await check(hr, '/app/tin-tuyen-dung', 'Đăng tin mới');
    await check(hr, '/app/tin-tuyen-dung/moi', 'Đăng tin tuyển dụng');
    await hr.selectOption('#post-period', period.id);
    for (const [key, val] of Object.entries({ title, desc: 'Tham gia phát triển sản phẩm thực tập trên nền tảng web .NET và React',
      req: 'Biết lập trình React và C# cơ bản', benefits: 'Hỗ trợ chi phí đi lại', location: 'Đồng Tháp', allowance: '3 triệu', deadline: period.registerEnd.slice(0, 10) }))
      await hr.fill('#post-' + key, val);
    const job = await submit(hr, button(hr, 'Gửi duyệt'), '/job-posts');
    await hr.waitForURL('**/app/tin-tuyen-dung');
    await check(school, review, title);
    await submit(school, button(row(school, title), 'Duyệt'), '/' + job.id + '/approve');
    await check(guest, '/tin-thuc-tap', title);
    await guest.getByLabel('Loại thực tập', { exact: true }).selectOption('TTCS');
    await guest.getByLabel('Hình thức', { exact: true }).selectOption('onsite');
    await guest.getByLabel('Sắp xếp', { exact: true }).selectOption('title');
    await guest.getByRole('link', { name: title, exact: true }).waitFor();
    await guest.reload();
    await guest.getByRole('link', { name: title, exact: true }).waitFor();
    await check(guest, '/tin-thuc-tap/' + job.id, title);
    if (screenshots) await guest.screenshot({ path: screenshots + '/tin-thuc-tap-' + width + '.png' });

    await student('sv001');
    const { page: sv } = await signIn('sv001', 'Sv@12345');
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
    await school.goto(origin + '/app/duyet-dang-ky');
    await school.fill('#registration-search', result.internshipId);
    await button(school, 'Xử lý').click();
    await school.getByLabel('Lý do hủy hồ sơ thực tập').fill('TV3 E2E');
    await submit(school, button(school.getByRole('dialog'), 'Hủy hồ sơ'), '/' + result.internshipId + '/cancel');
    const reopened = await request(null, '/job-posts/' + job.id);
    assert.equal(reopened.acceptedCount, 0);
    assert.equal(reopened.status, 'Open');
    await check(hr, '/app/tin-tuyen-dung/' + job.id, 'Chỉnh sửa tin tuyển dụng');
    await hr.reload();
    await hr.locator('#post-title').waitFor();
    assert.equal(await hr.inputValue('#post-title'), title);
    assert.equal(await hr.inputValue('#post-period'), period.id);
    assert.equal(await hr.inputValue('#post-location'), 'Đồng Tháp');
    assert.equal(await hr.inputValue('#post-benefits'), 'Hỗ trợ chi phí đi lại');
    assert.ok(!(await hr.inputValue('#post-desc')).includes('Hỗ trợ chi phí đi lại'));
    // Prepare a second offer for a different student, then decline through the UI.
    const other = await student('sv002');
    const second = await request(other.token, '/applications', { jobPostId: job.id, cvUrl: other.cvUrl });
    for (const status of ['UnderReview', 'Offered'])
      await request(token, '/applications/' + second.id + '/decision', { status });
    const { page: sv2 } = await signIn('sv002', 'Sv@12345');
    await check(sv2, '/app/don-ung-tuyen', 'đề nghị nhận thực tập cần phản hồi');
    await button(sv2, 'Từ chối').first().click();
    await sv2.getByLabel('Lý do từ chối').fill('Trùng lịch học');
    await submit(sv2, button(sv2, 'Xác nhận từ chối'), '/' + second.id + '/decline');
    const history = await request(token, '/applications/' + second.id + '/history');
    assert.equal(history.at(-1).event, 'Declined');
    assert.equal(history.at(-1).reason, 'Trùng lịch học');

    // Check the real second page, then load its detail outside the home page snapshot.
    if (width === 1440) {
      for (let i = 0; i < 24; i++) {
        const copy = await request(token, '/job-posts/' + job.id + '/clone', {});
        await request(token, '/job-posts/' + copy.id + '/submit', {});
        await request(admin, '/job-posts/' + copy.id + '/approve', {});
      }
      await check(guest, '/tin-thuc-tap', 'trong 25 tin đang tuyển');
      const list = guest.getByRole('region', { name: 'Danh sách tin thực tập' });
      const firstPage = await list.getByRole('link').evaluateAll(links => links.map(link => link.href));
      assert.equal(firstPage.length, 24);
      await button(guest, 'Trang sau').click();
      await guest.getByText('Trang 2 / 2').waitFor();
      const last = list.getByRole('link');
      assert.equal(await last.count(), 1);
      assert.ok(!firstPage.includes(await last.evaluate(link => link.href)));
      await last.click();
      await guest.reload();
      await guest.getByText(title).first().waitFor();
      console.log('PASS 25 jobs, page 2, direct detail');
    }
    await check(school, review, 'Xác thực doanh nghiệp');
    await school.getByLabel('Tìm doanh nghiệp').fill(taxCode);
    await decideCompany('Khóa', 'Kết thúc kiểm thử TV3', '/lock');
    assert.equal((await request(null, '/job-posts?companyId=' + companyId)).total, 0);
    assert.equal((await request(admin, '/job-posts/' + job.id)).status, 'Closed');
    await check(sv, '/app/ung-vien', '403');
    assert.deepEqual(errors, []);
    console.log('PASS', width, 'login, resubmission, edit reload, BR-22, decline, lock, RBAC, no console errors');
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
