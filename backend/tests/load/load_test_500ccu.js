// Kịch bản kiểm thử tải 500 CCU (k6) — Thành viên 5 (QA Hệ thống)
// Cao điểm ngày mở đợt đăng ký & công bố điểm thực tập.
//
// Cách chạy:
//   k6 run -e BASE_URL=http://127.0.0.1:5000/api backend/tests/load/load_test_500ccu.js

import http from 'k6/http';
import { check, sleep } from 'k6';
import { Rate, Trend } from 'k6/metrics';

const BASE = (__ENV.BASE_URL || 'http://127.0.0.1:5000/api').replace(/\/$/, '');

const errorRate = new Rate('http_5xx_or_fail');
const dashboardTrend = new Trend('tv5_dashboard_ms');
const notificationsTrend = new Trend('tv5_notifications_ms');
const statsTrend = new Trend('tv5_admin_stats_ms');

export const options = {
  scenarios: {
    peak_500_ccu: {
      executor: 'ramping-vus',
      startVUs: 25,
      stages: [
        { duration: '20s', target: 150 },
        { duration: '30s', target: 500 }, // Đạt đỉnh 500 CCU
        { duration: '60s', target: 500 }, // Duy trì ổn định 500 CCU
        { duration: '20s', target: 0 },
      ],
      gracefulRampDown: '10s',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],           // Lỗi < 1%
    http_5xx_or_fail: ['rate<0.005'],         // HTTP 5xx < 0.5%
    http_req_duration: ['p(95)<500', 'p(99)<1200'],
    tv5_dashboard_ms: ['p(95)<450'],
    tv5_notifications_ms: ['p(95)<350'],
    tv5_admin_stats_ms: ['p(95)<600'],
  },
};

function login(identifier, password) {
  const res = http.post(
    `${BASE}/auth/login`,
    JSON.stringify({ identifier, password }),
    { headers: { 'Content-Type': 'application/json' } },
  );
  if (res.status !== 200) return null;
  return res.json('accessToken');
}

export function setup() {
  return {
    studentToken: login('sv001@student.dthu.edu.vn', 'Sv@12345'),
    lecturerToken: login('luong.thai.ngoc@dthu.edu.vn', 'Gv@12345'),
    adminToken: login('admin@dthu.edu.vn', 'Admin@123'),
  };
}

export default function (data) {
  const r = Math.random();

  if (r < 0.45 && data.studentToken) {
    // 45% lưu lượng: Sinh viên tra cứu điểm & thông báo khi công bố điểm
    const headers = { Authorization: `Bearer ${data.studentToken}` };
    const rDash = http.get(`${BASE}/dashboard/student`, { headers });
    dashboardTrend.add(rDash.timings.duration);
    const rNotif = http.get(`${BASE}/notifications?unreadOnly=false&take=20`, { headers });
    notificationsTrend.add(rNotif.timings.duration);
    const ok = check(rDash, { 'student dashboard 200': (res) => res.status === 200 }) &&
      check(rNotif, { 'student notifications 200': (res) => res.status === 200 });
    errorRate.add(!ok);
  } else if (r < 0.70) {
    // 25% lưu lượng: Khách & SV mở cổng thông tin / sàn tin thực tập ngày mở đợt
    const rPortal = http.get(`${BASE}/public/portal`);
    const rJobs = http.get(`${BASE}/job-posts?page=1&pageSize=20`);
    const ok = check(rPortal, { 'public portal 200': (res) => res.status === 200 }) &&
      check(rJobs, { 'job posts 200': (res) => res.status === 200 });
    errorRate.add(!ok);
  } else if (r < 0.88 && data.lecturerToken) {
    // 18% lưu lượng: Giảng viên xem Dashboard & lấy template rubric chấm điểm
    const headers = { Authorization: `Bearer ${data.lecturerToken}` };
    const rLec = http.get(`${BASE}/dashboard/lecturer`, { headers });
    const rTpl = http.get(`${BASE}/evaluations/template/LecturerReport`, { headers });
    const ok = check(rLec, { 'lecturer dashboard 200': (res) => res.status === 200 }) &&
      check(rTpl, { 'rubric template 200': (res) => res.status === 200 });
    errorRate.add(!ok);
  } else if (data.adminToken) {
    // 12% lưu lượng: Giáo vụ theo dõi thống kê tổng hợp
    const headers = { Authorization: `Bearer ${data.adminToken}` };
    const rStats = http.get(`${BASE}/admin/stats`, { headers });
    statsTrend.add(rStats.timings.duration);
    const ok = check(rStats, { 'admin stats 200': (res) => res.status === 200 });
    errorRate.add(!ok);
  }

  sleep(0.3);
}
