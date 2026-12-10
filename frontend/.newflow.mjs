import { JSDOM } from 'jsdom';

const dom = new JSDOM('<!doctype html><html><body><div id="root"></div></body></html>', { url: 'http://localhost/', pretendToBeVisual: true });
const w = dom.window;

globalThis.window = w;
Object.defineProperty(globalThis, 'location', { value: w.location, configurable: true });
globalThis.document = w.document;
Object.defineProperty(globalThis, 'navigator', { value: w.navigator, configurable: true });
globalThis.localStorage = w.localStorage;
for (const key of ['HTMLElement', 'HTMLInputElement', 'HTMLTextAreaElement', 'HTMLSelectElement', 'HTMLDivElement', 'HTMLButtonElement', 'Element', 'Node', 'NodeFilter', 'DOMParser', 'Event', 'CustomEvent', 'MouseEvent', 'MutationObserver']) {
  globalThis[key] = w[key];
}
globalThis.getComputedStyle = w.getComputedStyle.bind(w);
globalThis.requestAnimationFrame = (cb) => setTimeout(() => cb(Date.now()), 0);
globalThis.cancelAnimationFrame = (id) => clearTimeout(id);
const matchMediaStub = () => ({ matches: false, addEventListener() {}, removeEventListener() {}, addListener() {}, removeListener() {} });
globalThis.matchMedia = matchMediaStub;
w.matchMedia = matchMediaStub;
globalThis.ResizeObserver = class { observe() {} unobserve() {} disconnect() {} };
globalThis.IntersectionObserver = class { observe() {} unobserve() {} disconnect() {} takeRecords() { return []; } };
w.scrollTo = () => {};
w.HTMLElement.prototype.scrollIntoView = () => {};
globalThis.IS_REACT_ACT_ENVIRONMENT = true;

const React = await import('react');
const { act } = React;
const { createRoot } = await import('react-dom/client');
const { createMemoryRouter, RouterProvider } = await import('react-router-dom');
const { StoreProvider, useStore, router, Toaster } = await import('./.smoke-bundle.mjs');

const STATE_KEY = 'tttn.demo.state.v2';
const SESSION_KEY = 'tttn.demo.session.v2';

const results = [];
function check(name, ok, detail = '') {
  results.push({ name, ok, detail });
}

let api = null;
function Harness() {
  api = useStore();
  return null;
}

async function withStore(session, script, keep = false) {
  if (!keep) w.localStorage.clear();
  w.localStorage.removeItem(SESSION_KEY);
  if (session) w.localStorage.setItem(SESSION_KEY, JSON.stringify(session));
  const container = w.document.createElement('div');
  w.document.body.appendChild(container);
  const root = createRoot(container);
  await act(async () => {
    root.render(React.createElement(StoreProvider, null, React.createElement(Harness, null)));
  });
  try {
    return await script();
  } finally {
    await act(async () => root.unmount());
    container.remove();
  }
}

// ---------- Store flows ----------
await withStore({ username: 'SV001', role: 'student', userId: 'SV001', name: 'Nguyễn Thu Hà' }, async () => {
  const internship = api.state.internships.find((i) => i.studentId === 'SV001' && ['active', 'grading', 'approved'].includes(i.status)) ?? api.state.internships.find((i) => i.studentId === 'SV001');
  await act(async () => {
    api.requestCancellation(internship.id, 'change', 'Doanh nghiệp ngừng tiếp nhận thực tập sinh từ tháng 1.');
  });
  const after = api.state.internships.find((i) => i.id === internship.id);
  check('gửi yêu cầu đổi nơi thực tập', after?.cancelRequest?.status === 'pending' && after?.cancelRequest?.kind === 'change', after?.cancelRequest?.status);
  const note = api.state.notifications.find((n) => n.userId === 'ADMIN' && n.title.includes('Yêu cầu'));
  check('giáo vụ nhận thông báo yêu cầu', !!note, note?.title);
});

await withStore({ username: 'ADMIN', role: 'admin', userId: 'ADMIN', name: 'Nguyễn Thị Kim Ngân' }, async () => {
  const pending = api.state.internships.find((i) => i.cancelRequest?.status === 'pending');
  check('yêu cầu hiển thị cho giáo vụ', !!pending);
  if (pending) {
    await act(async () => {
      api.decideCancellation(pending.id, true, 'Đã duyệt, giữ nhật ký cũ.');
    });
    const after = api.state.internships.find((i) => i.id === pending.id);
    check('duyệt yêu cầu chuyển sang đã hủy', after?.status === 'cancelled' && after?.cancelRequest?.status === 'approved', after?.status);
    const notifyStudent = api.state.notifications.find((n) => n.userId === pending.studentId && n.title.includes('đã được duyệt'));
    check('sinh viên nhận phản hồi', !!notifyStudent);
  }
}, true);

await withStore({ username: 'SV001', role: 'student', userId: 'SV001', name: 'Nguyễn Thu Hà' }, async () => {
  const internship = api.state.internships.find((i) => i.studentId === 'SV001' && i.published) ?? api.state.internships.find((i) => i.studentId === 'SV001');
  await act(async () => {
    api.reviewCompany(internship.id, 4, 'Mentor tận tình, môi trường tốt.');
  });
  const after = api.state.internships.find((i) => i.id === internship.id);
  check('đánh giá doanh nghiệp được lưu', after?.companyReview?.rating === 4, after?.companyReview?.rating);
});

await withStore({ username: 'GV001', role: 'lecturer', userId: 'GV001', name: 'TS. Phạm Văn Bình' }, async () => {
  const ids = api.state.internships.filter((i) => i.lecturerId === 'GV001').map((i) => i.studentId);
  await act(async () => {
    api.sendGroupNotice(ids, 'Nhắc nộp nhật ký', 'Các em nộp bổ sung nhật ký trước 17h thứ Sáu.');
  });
  const created = api.state.notifications.filter((n) => n.title === 'Nhắc nộp nhật ký');
  check('gửi thông báo nhóm', created.length === ids.length, `${created.length}/${ids.length}`);
});

// ---------- Route rendering ----------
const routes = [
  ['student', { username: 'SV001', role: 'student', userId: 'SV001', name: 'Nguyễn Thu Hà' }, [
    '/app/thong-bao',
    '/app/dot-cua-toi',
    '/app/dang-ky?dot=P01',
  ]],
  ['lecturer', { username: 'GV001', role: 'lecturer', userId: 'GV001', name: 'TS. Phạm Văn Bình' }, [
    '/app/thong-bao',
    '/app/sinh-vien',
    '/app/cham-diem',
  ]],
  ['admin', { username: 'ADMIN', role: 'admin', userId: 'ADMIN', name: 'Nguyễn Thị Kim Ngân' }, [
    '/app/thong-bao',
    '/app/yeu-cau',
    '/app/nhat-ky-he-thong',
    '/app/bieu-mau',
    '/app/chung-nhan',
  ]],
];

for (const [role, session, paths] of routes) {
  for (const path of paths) {
    w.localStorage.clear();
    w.localStorage.setItem(SESSION_KEY, JSON.stringify(session));
    const container = w.document.getElementById('root');
    container.innerHTML = '';
    const root = createRoot(container);
    const memRouter = createMemoryRouter(router.routes, { initialEntries: [path] });
    const errors = [];
    const origError = console.error;
    console.error = (...args) => {
      const text = args.map((a) => (a instanceof Error ? a.message : String(a))).join(' ');
      if (!text.includes('not wrapped in act') && !text.includes('%o')) errors.push(text);
    };
    try {
      await act(async () => {
        root.render(React.createElement(StoreProvider, null, React.createElement(React.Fragment, null, React.createElement(RouterProvider, { router: memRouter }), React.createElement(Toaster, null))));
      });
      await new Promise((r) => setTimeout(r, 20));
      const text = container.textContent ?? '';
      check(`render ${role} ${path}`, text.length > 50 && errors.length === 0, errors[0] ?? `${text.length} ký tự`);
    } catch (error) {
      check(`render ${role} ${path}`, false, String(error?.message ?? error));
    } finally {
      console.error = origError;
      await act(async () => root.unmount());
      container.innerHTML = '';
    }
  }
}

// ---------- UI interaction: notifications ----------
{
  w.localStorage.clear();
  const state = JSON.parse(w.localStorage.getItem(STATE_KEY) ?? 'null');
  void state;
}

let failed = 0;
for (const r of results) {
  if (!r.ok) failed += 1;
  console.log(`${r.ok ? 'ok  ' : 'FAIL'} ${r.name}${r.detail ? ` — ${r.detail}` : ''}`);
}
console.log(`\n${failed === 0 ? 'Tất cả kiểm tra giao diện mới đạt' : `${failed} lỗi`}`);
process.exit(failed ? 1 : 0);
