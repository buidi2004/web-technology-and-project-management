// Node 22+. Run only on a fresh, seeded development database. See docs/bao-cao/BaoCao_ThanhVien3.md.
import assert from 'node:assert/strict';
import { randomInt, randomUUID } from 'node:crypto';

export const base = process.env.TV3_API ?? 'http://127.0.0.1:5000/api';
assert.match(base, /^https?:\/\/(localhost|127\.0\.0\.1):\d+\/api$/);
export const run = randomUUID().slice(0, 8);
export const password = 'Test!' + randomUUID();
export const email = 'hr-' + run + '@example.org';
export const taxCode = String(randomInt(1000000000, 9999999999));
export const pdf = Buffer.from('%PDF-1.4\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n2 0 obj\n<< /Type /Pages /Kids [] /Count 0 >>\nendobj\ntrailer\n<< /Root 1 0 R >>\n%%EOF');

export async function request(token, path, data, expected, method = data === undefined ? 'GET' : 'POST') {
  const form = data instanceof FormData;
  const res = await fetch(base + path, {
    method, body: form ? data : JSON.stringify(data),
    headers: { ...(form ? {} : { 'Content-Type': 'application/json' }), ...(token ? { Authorization: 'Bearer ' + token } : {}) },
  });
  const raw = await res.text();
  assert.ok(expected ? [expected].flat().includes(res.status) : res.ok, method + ' ' + path + ' ' + res.status + ' ' + raw.slice(0, 250));
  return raw ? JSON.parse(raw) : null;
}

export async function login(identifier, password) {
  return (await request(null, '/auth/login', { identifier, password })).accessToken;
}

export async function upload(token, category) {
  const form = new FormData();
  form.append('file', new Blob([pdf], { type: 'application/pdf' }), category + '.pdf');
  return (await request(token, '/files?category=' + category, form)).url;
}

export async function student(code) {
  const token = await login(code, 'Sv@12345');
  const cvUrl = await upload(token, 'cv');
  await request(token, '/me/student-profile', { cvUrl, cvShareConsent: true }, 204, 'PUT');
  return { token, cvUrl };
}

async function exercise() {
  const admin = await login('admin', 'Admin@123');
  const [s1, s2] = await Promise.all([student('sv001'), student('sv002')]);
  const invalid = new FormData();
  invalid.append('file', new Blob(['invalid content']), 'invalid.pdf');
  await request(null, '/files?category=cv', invalid, 401);
  await request(null, '/files?category=company', invalid, 400);
  const proofDocumentUrl = await upload(null, 'company');
  const registration = { email, password, taxCode, name: 'TV3 ' + run, address: 'Đồng Tháp', representativeName: 'An',
    fullName: 'Minh An', contactEmail: email, proofDocumentUrl };
  await request(null, '/auth/register-company', { ...registration, proofDocumentUrl: null }, 400);
  const { companyId } = await request(null, '/auth/register-company', registration, 201);
  await request(null, '/auth/register-company', registration, 409);
  await request(null, '/auth/login', { identifier: email, password }, 403);
  const companies = await request(admin, '/companies?status=Pending&q=' + taxCode);
  assert.equal(companies.items[0].proofDocumentUrl, proofDocumentUrl);
  await request(s1.token, '/companies', undefined, 403);
  const credentials = { identifier: email, password };
  const review = '/auth/company-review';
  const resubmit = '/auth/resubmit-company';
  await request(null, review, { identifier: 'sv001', password: 'Sv@12345' }, 403);
  await request(admin, '/companies/' + companyId + '/verify', { approve: false, note: 'Thiếu dấu' });
  await request(null, review, { ...credentials, password: 'wrong' }, 401);
  const rejected = await request(null, review, credentials);
  assert.equal(rejected.note, 'Thiếu dấu');
  assert.equal(rejected.status, 'Rejected');
  assert.ok(!rejected.accessToken);
  await request(null, resubmit, { ...credentials, proofDocumentUrl }, 400);
  await request(null, resubmit, { ...credentials, proofDocumentUrl: s1.cvUrl }, 400);
  const replacement = { ...credentials, proofDocumentUrl: await upload(null, 'company') };
  const pending = await request(null, resubmit, replacement);
  assert.equal(pending.status, 'Pending');
  assert.equal(pending.note, null);
  await request(null, resubmit, replacement, 409);
  await request(null, '/auth/login', credentials, 403);
  assert.equal((await request(admin, '/companies/' + companyId)).proofDocumentUrl, replacement.proofDocumentUrl);
  await request(admin, '/companies/' + companyId + '/verify', { approve: true });
  await request(null, resubmit, replacement, 403);
  const hr = await login(email, password);
  assert.equal((await request(hr, '/companies/me')).id, companyId);
  await request(hr, '/companies/me', { industry: 'CNTT' }, 200, 'PUT');
  assert.equal((await request(s1.token, '/companies/' + companyId)).proofDocumentUrl, null);
  await request(s1.token, proofDocumentUrl.slice(4), undefined, 403);
  const member = { fullName: 'Mentor', email: 'm-' + email, password, memberRole: 'Mentor' };
  const mentorMember = await request(hr, '/companies/me/members', member);
  assert.equal((await request(hr, '/companies/me/members')).length, 2);
  const mentor = await login(member.email, password);
  await request(mentor, '/applications/company', undefined, 403);

  const period = (await request(null, '/public/periods')).find(p => p.type === 'Ttcs' && p.status === 'Open');
  const body = { periodId: period.id, title: 'TV3 ' + run, internshipType: period.type, major: 'CNTT', quota: 1,
    workMode: 'Remote', description: 'Xây dựng ứng dụng tuyển dụng thực tập sinh trên .NET 10',
    requirements: 'Biết C# và cơ sở dữ liệu SQL Server', location: 'Đồng Tháp', deadline: period.registerEnd };
  await request(hr, '/job-posts', { ...body, internshipType: period.type === 'Ttcs' ? 'Tttn' : 'Ttcs' }, 400);
  const post = await request(hr, '/job-posts', body);
  const path = '/job-posts/' + post.id;
  await request(null, path, undefined, 404);
  await request(hr, path + '/submit', {});
  assert.ok((await request(admin, '/job-posts/pending')).some(p => p.id === post.id));
  await request(admin, path + '/reject', { reason: 'Sửa tiêu đề' });
  const edited = await request(hr, path, { ...body, title: body.title + ' Web' }, 200, 'PUT');
  assert.equal(edited.status, 'Draft');
  const jobs = [post];
  for (let n = 1; n < 6; n++) jobs.push(await request(hr, path + '/clone', {}));
  for (const job of jobs) {
    await request(hr, '/job-posts/' + job.id + '/submit', {});
    await request(admin, '/job-posts/' + job.id + '/approve', {});
  }
  const publicJobs = await request(null, '/job-posts?workMode=Remote&internshipType=Ttcs&companyId=' + companyId);
  assert.equal(publicJobs.total, 6);
  assert.equal((await request(null, path)).status, 'Open');
  console.log('PASS BR-04 registration, RBAC, documents, review, clone, publish, search');

  const apply = (sv, job, expected) => request(sv.token, '/applications', { jobPostId: job.id, cvUrl: sv.cvUrl }, expected);
  await apply({ ...s1, cvUrl: s2.cvUrl }, post, 400);
  const a = await apply(s1, post);
  const b = await apply(s2, post);
  const historyPath = '/applications/' + a.id + '/history';
  assert.deepEqual((await request(s1.token, historyPath)).map(x => x.event), ['Submitted']);
  await request(s2.token, historyPath, undefined, 404);
  await request(mentor, historyPath, undefined, 403);
  await request(admin, s1.cvUrl.slice(4), undefined, 403);
  await request(mentor, s1.cvUrl.slice(4), undefined, 403);
  const cvResponse = await fetch(base + s1.cvUrl.slice(4), { headers: { Authorization: 'Bearer ' + hr } });
  assert.ok(cvResponse.ok);
  await cvResponse.arrayBuffer();
  const others = [];
  for (const j of jobs.slice(1, 4)) others.push(await apply(s1, j));
  const last = await Promise.all(jobs.slice(4).map(j => apply(s1, j, [200, 409])));
  assert.equal(last.filter(x => x.id).length, 1);
  const other = others[0];
  await request(s1.token, '/applications/' + other.id + '/withdraw', {});
  assert.equal((await apply(s1, jobs[1])).id, other.id);
  const decide = (x, status, fields) => request(hr, '/applications/' + x.id + '/decision', { status, ...fields });
  await decide(others[1], 'UnderReview');
  await decide(others[1], 'Offered');
  await request(s1.token, '/applications/' + others[1].id + '/decline', { reason: 'Trùng lịch' });
  const past = await request(hr, '/applications/' + others[1].id + '/history');
  assert.equal(past.at(-1).event, 'Declined');
  assert.equal(past.at(-1).reason, 'Trùng lịch');
  assert.equal((await request(hr, '/applications/company?jobPostId=' + others[1].jobPostId))[0].cvUrl, '');
  const offerTerms = {
    offerPositionTitle: 'Backend .NET Intern ' + run,
    offerMentorUserId: mentorMember.userId,
    offerStartDate: period.startDate,
    offerEndDate: period.endDate,
  };
  const beforeStartUtc = new Date(Date.parse(period.startDate) - 86400000).toISOString();
  const shiftedOffsetStart = period.startDate.slice(0, 10) + 'T00:00:00+07:00';
  for (const x of [a, b]) {
    await decide(x, 'UnderReview');
    await decide(x, 'Interview', { interviewAt: new Date(Date.now() + 3600000), interviewLocation: 'Cao Lãnh' });
    if (x === a) {
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerPositionTitle: '   ' }, 400);
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerMentorUserId: randomUUID() }, 400);
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerEndDate: null }, 400);
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerStartDate: period.endDate, offerEndDate: period.startDate }, 400);
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerStartDate: beforeStartUtc }, 400);
      await request(hr, '/applications/' + x.id + '/decision', { status: 'Offered', ...offerTerms, offerStartDate: shiftedOffsetStart }, 400);
    }
    const offer = await decide(x, 'Offered', offerTerms);
    assert.equal(offer.offerPositionTitle, offerTerms.offerPositionTitle);
    assert.equal(offer.offerMentorUserId, mentorMember.userId);
    assert.equal(offer.offerMentorName, member.fullName);
    assert.ok(offer.offerStartDate && offer.offerEndDate);
    assert.ok(Math.abs(Date.parse(offer.offerExpiresAt) - Date.now() - 72 * 3600000) < 30000);
  }
  const s1Offer = (await request(s1.token, '/applications/mine')).find(x => x.id === a.id);
  assert.equal(s1Offer.offerPositionTitle, offerTerms.offerPositionTitle);
  assert.equal(s1Offer.offerMentorName, member.fullName);
  assert.equal((await request(hr, '/applications/company?status=Offered&skill=React&jobPostId=' + post.id)).length, 2);
  assert.equal((await request(hr, '/dashboard/company')).pendingOffers, 2);
  console.log('PASS BR-05/25 simultaneous fifth and sixth submissions, resubmit, interview, decline, 72h, NTD-07 offer terms');

  const accept = (sv, x) => request(sv.token, '/applications/' + x.id + '/accept', {}, [200, 409]);
  const results = await Promise.all([accept(s1, a), accept(s2, b)]);
  const won = results.filter(r => r.internshipId);
  assert.equal(won.length, 1);
  assert.match(results.find(r => !r.internshipId).title, /hết chỗ/);
  const mine = async () => (await request(hr, '/job-posts/mine')).find(x => x.id === post.id);
  const full = await mine();
  assert.equal(full.acceptedCount, 1);
  assert.equal(full.status, 'QuotaReached');
  const checkAndRelease = async (id, action) => {
    const record = await request(admin, '/internships/' + id);
    assert.equal(record.source, 'SystemOffer');
    assert.equal(record.status, 'Pending');
    assert.equal(record.positionTitle, offerTerms.offerPositionTitle);
    assert.equal(record.mentorName, member.fullName);
    assert.equal(record.mentorEmail, member.email);
    await request(admin, '/internships/' + id + '/' + action, { note: 'TV3', reason: 'TV3' });
    const reopened = await mine();
    assert.equal(reopened.acceptedCount, 0);
    assert.equal(reopened.status, 'Open');
  };
  await checkAndRelease(won[0].internshipId, 'cancel');
  const second = results[0].internshipId ? await accept(s2, b) : await accept(s1, a);
  const list = await request(s1.token, '/applications/mine');
  assert.equal(list.filter(x => x.status === 'Withdrawn' && jobs.some(j => j.id === x.jobPostId)).length, 4);
  await checkAndRelease(second.internshipId, 'reject');
  // One student responding to two different offers at the same time must also win just one.
  const pair = [];
  for (const job of jobs.slice(1, 3)) {
    const app = await apply(s1, job);
    await decide(app, 'UnderReview');
    await decide(app, 'Offered');
    pair.push(app);
  }
  const simultaneous = await Promise.all(pair.map(app => accept(s1, app)));
  const accepted = simultaneous.filter(r => r.internshipId);
  assert.equal(accepted.length, 1);
  const after = (await request(s1.token, '/applications/mine')).filter(x => pair.some(a => x.id === a.id));
  assert.deepEqual(after.map(a => a.status).sort(), ['Accepted', 'Withdrawn']);
  await request(admin, '/internships/' + accepted[0].internshipId + '/cancel', { reason: 'TV3' });
  console.log('PASS BR-06 two different offers for the same student, exactly one acceptance');
  await request(hr, path + '/close', {});
  await request(admin, '/companies/' + companyId + '/lock', { reason: 'Kết thúc kiểm thử' });
  await request(hr, '/job-posts', body, 403);
  console.log('PASS BR-06/08/22 exactly one winner, auto-withdraw, pending internship, cancellation and rejection refund, lock');
}

if (process.argv[1] && import.meta.url === (await import('node:url')).pathToFileURL(process.argv[1]).href) await exercise();
