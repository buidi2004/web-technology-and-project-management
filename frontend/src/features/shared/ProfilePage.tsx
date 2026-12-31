import { useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  BadgeCheck,
  Briefcase,
  Building2,
  GraduationCap,
  Lock,
  Mail,
  Phone,
  RotateCcw,
  Upload,
  User,
} from 'lucide-react';
import {
  ProfilePage as KitProfilePage,
  type ProfileField,
  type ProfileNavGroup,
  type ProfileSummary,
} from '@/components/blocks/dashboard';
import { SecuritySettings, type SecuritySession } from '@/components/blocks/auth';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import type { Student } from '@/data/types';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Switch } from '@/components/ui/switch';
import { api } from '@/lib/api';
import { useStore } from '@/data/store';
import { initials, roleLabels } from '@/lib/format';

export function ProfilePage({ section = 'info' }: { section?: 'info' | 'security' }) {
  const navigate = useNavigate();
  const { session, state, currentStudent, updateStudent, uploadFile, refreshData, notify, logout } = useStore();
  const [pwSubmitting, setPwSubmitting] = useState(false);
  const [pwError, setPwError] = useState('');

  const lecturer = useMemo(
    () => state.lecturers.find((l) => l.id === session?.userId),
    [state.lecturers, session?.userId],
  );
  const company = useMemo(
    () => state.companies.find((c) => c.id === session?.userId),
    [state.companies, session?.userId],
  );

  if (!session) return null;

  const displayName =
    session.role === 'student'
      ? (currentStudent?.name ?? session.name)
      : session.role === 'lecturer'
        ? (lecturer?.name ?? session.name)
        : session.role === 'employer'
          ? (company?.name ?? session.name)
          : session.name;

  const position = roleLabels[session.role];
  const department =
    session.role === 'student'
      ? `${currentStudent?.className ?? ''} · ${currentStudent?.major ?? ''}`
      : session.role === 'lecturer'
        ? (lecturer?.department ?? 'Khoa Công nghệ thông tin')
        : session.role === 'employer'
          ? (company?.field ?? 'Doanh nghiệp đối tác')
          : 'Phòng Đào tạo · Khoa Công nghệ thông tin';

  const nav: ProfileNavGroup[] = [
    {
      label: 'Tài khoản',
      items: [
        { id: 'info', label: 'Thông tin cá nhân', icon: <User /> },
        { id: 'pw', label: 'Bảo mật & mật khẩu', icon: <Lock /> },
      ],
    },
  ];

  const fields: ProfileField[] =
    session.role === 'student' && currentStudent
      ? [
          { id: 'name', icon: <User />, label: 'Họ và tên', value: currentStudent.name, readOnly: true },
          { id: 'email', icon: <Mail />, label: 'Email', value: currentStudent.email, type: 'email', readOnly: true },
          { id: 'phone', icon: <Phone />, label: 'Số điện thoại', value: currentStudent.phone, type: 'tel' },
        ]
      : session.role === 'lecturer' && lecturer
        ? [
            { id: 'name', icon: <User />, label: 'Họ và tên', value: lecturer.name, required: true },
            { id: 'email', icon: <Mail />, label: 'Email', value: lecturer.email, type: 'email', required: true },
          ]
        : session.role === 'employer' && company
          ? [
              { id: 'name', icon: <Building2 />, label: 'Người liên hệ', value: company.contactName, required: true },
              { id: 'email', icon: <Mail />, label: 'Email', value: company.contactEmail, type: 'email', required: true },
              { id: 'phone', icon: <Phone />, label: 'Số điện thoại', value: company.contactPhone, type: 'tel' },
            ]
          : [
              { id: 'name', icon: <User />, label: 'Họ và tên', value: session.name, required: true },
              { id: 'email', icon: <Mail />, label: 'Email', value: 'thuctap@dthu.edu.vn', type: 'email' },
            ];

  const workFields: ProfileField[] =
    session.role === 'student' && currentStudent
      ? [
          { id: 'code', icon: <User />, label: 'Mã số sinh viên', value: currentStudent.code },
          { id: 'class', icon: <GraduationCap />, label: 'Lớp / Ngành', value: `${currentStudent.className} · ${currentStudent.major}` },
          { id: 'credits', icon: <Briefcase />, label: 'Tín chỉ tích lũy', value: `${currentStudent.credits} tín chỉ` },
        ]
      : session.role === 'lecturer' && lecturer
        ? [
            { id: 'code', icon: <User />, label: 'Mã giảng viên', value: lecturer.code },
            { id: 'dept', icon: <GraduationCap />, label: 'Khoa / Bộ môn', value: lecturer.department },
            { id: 'quota', icon: <Briefcase />, label: 'Định mức hướng dẫn', value: `${lecturer.maxStudents} sinh viên` },
          ]
        : session.role === 'employer' && company
          ? [
              { id: 'tax', icon: <Building2 />, label: 'Mã số thuế', value: company.taxCode },
              { id: 'status', icon: <BadgeCheck />, label: 'Trạng thái xác thực', value: company.status === 'verified' ? 'Đã xác thực' : 'Chờ xác thực' },
            ]
          : [
              { id: 'unit', icon: <Building2 />, label: 'Đơn vị', value: 'Phòng Đào tạo · Khoa CNTT' },
              { id: 'role', icon: <Briefcase />, label: 'Vai trò', value: roleLabels[session.role] },
            ];

  const summaries: ProfileSummary[] = [
    {
      id: 'role',
      icon: <User />,
      label: 'Vai trò hệ thống',
      value: roleLabels[session.role],
      hint: session.username,
      tone: 'primary',
    },
    {
      id: 'security',
      icon: <Lock />,
      label: 'Bảo mật',
      value: 'Mật khẩu tài khoản',
      hint: 'Quản lý tại mục Bảo mật',
      tone: 'muted',
    },
  ];

  const demoSessions: SecuritySession[] = [
    {
      id: 'current',
      device: 'Trình duyệt hiện tại',
      kind: 'desktop',
      location: 'Đồng Tháp, Việt Nam',
      lastActive: 'Đang hoạt động',
      current: true,
    },
  ];

  return (
    <div className="h-full overflow-y-auto p-3 sm:p-4">
      <div className="mx-auto w-full max-w-6xl">
        <KitProfilePage
          initials={initials(displayName)}
          name={displayName}
          position={position}
          department={department}
          username={session.username}
          roles={[roleLabels[session.role]]}
          summaries={summaries}
          nav={nav}
          activeNav={section === 'security' ? 'pw' : 'info'}
          onNavChange={(id) => {
            navigate(id === 'pw' ? '/app/bao-mat-tai-khoan' : '/app/ho-so-ca-nhan');
          }}
          fields={fields}
          workFields={workFields}
          onSave={
            session.role === 'student'
              ? (vals) => {
                  updateStudent({
                    phone: vals.phone,
                  }).catch(() => undefined);
                }
              : () => notify('Thông tin tài khoản được quản lý tập trung qua Phòng Đào tạo / SQL Server.', 'info')
          }
        >
          {section === 'security' ? (
            <SecuritySettings
              passwordChangedAt="Quản lý trực tiếp qua tài khoản hệ thống"
              passwordSubmitting={pwSubmitting}
              passwordError={pwError}
              onChangePassword={(v) => {
                setPwSubmitting(true);
                setPwError('');
                void api
                  .changePassword({ currentPassword: v.current, newPassword: v.password })
                  .then(() => {
                    logout();
                    notify('Đã đổi mật khẩu. Vui lòng đăng nhập lại.');
                    navigate('/da-dang-xuat', { replace: true });
                  })
                  .catch((err) => setPwError(err instanceof Error ? err.message : 'Đổi mật khẩu thất bại.'))
                  .finally(() => setPwSubmitting(false));
              }}
              sessions={demoSessions}
            />
          ) : (
            <div className="grid gap-3">
              {session.role === 'student' && currentStudent && (
                <Card>
                  <CardHeader>
                    <CardTitle>Hồ sơ & CV thực tập</CardTitle>
                  </CardHeader>
                  <CardContent className="grid gap-3">
                    <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border bg-secondary/40 px-3 py-2.5">
                      <div>
                        <div className="text-body font-semibold text-foreground">CV đính kèm</div>
                        <div className="text-small text-muted-foreground">
                          {currentStudent.cvName ?? 'Chưa tải lên CV'}
                        </div>
                      </div>
                      {currentStudent.cvUrl && (
                        <Button size="sm" variant="outline" onClick={() => {
                          void api.downloadFile(currentStudent.cvUrl!, currentStudent.cvName ?? 'CV')
                            .catch((err: unknown) => notify(err instanceof Error ? err.message : 'Không tải được CV.', 'destructive'));
                        }}>Tải CV</Button>
                      )}
                      <label className="inline-flex cursor-pointer items-center gap-1.5 rounded-md border bg-background px-3 py-1.5 text-small font-medium hover:bg-accent">
                        <Upload className="size-4" />
                        Cập nhật CV
                        <input
                          type="file"
                          accept=".pdf,.docx"
                          className="sr-only"
                          onChange={(e) => {
                            const file = e.target.files?.[0];
                            if (file) {
                              void uploadFile(file, 'cv').then((res) => updateStudent({ cvUrl: res.url, cvName: file.name }))
                                .catch((err: unknown) => notify(err instanceof Error ? err.message : 'Tải CV thất bại.', 'destructive'));
                              e.target.value = '';
                            }
                          }}
                        />
                      </label>
                    </div>
                    <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border px-3 py-2.5">
                      <div className="min-w-0 flex-1">
                        <div className="text-body font-semibold text-foreground">Đồng ý chia sẻ CV cho doanh nghiệp (Consent)</div>
                        <div className="text-small text-muted-foreground">
                          Theo quy định bảo vệ dữ liệu cá nhân, bạn cần bật đồng ý chia sẻ CV trước khi ứng tuyển tin thực tập.
                        </div>
                      </div>
                      <Switch
                        checked={currentStudent.cvShareConsent ?? false}
                        onCheckedChange={(checked) => void updateStudent({ cvShareConsent: checked }).catch(() => undefined)}
                        aria-label="Đồng ý chia sẻ CV"
                      />
                    </div>
                    <StudentProfileDetails
                      key={JSON.stringify([currentStudent.id, currentStudent.skills, currentStudent.summary])}
                      student={currentStudent}
                      save={updateStudent}
                    />
                  </CardContent>
                </Card>
              )}

              {session.role === 'employer' && (
                <Card>
                  <CardContent className="flex items-center justify-between gap-3 py-4">
                    <div className="text-body text-muted-foreground">
                      Quản lý thông tin giới thiệu và giấy phép doanh nghiệp
                    </div>
                    <Button size="sm" variant="outline" asChild>
                      <Link to="/app/doanh-nghiep">Hồ sơ doanh nghiệp</Link>
                    </Button>
                  </CardContent>
                </Card>
              )}

              <Card>
                <CardHeader>
                  <CardTitle>Đồng bộ dữ liệu</CardTitle>
                </CardHeader>
                <CardContent className="flex flex-wrap items-center justify-between gap-3">
                  <p className="m-0 text-body text-muted-foreground">
                    Dữ liệu được đồng bộ trực tiếp từ máy chủ Backend API.
                  </p>
                  <Button variant="outline" size="sm" onClick={() => void refreshData()}>
                    <RotateCcw /> Đồng bộ lại
                  </Button>
                </CardContent>
              </Card>
            </div>
          )}
        </KitProfilePage>
      </div>
    </div>
  );
}

function StudentProfileDetails({ student, save }: { student: Student; save: (patch: Partial<Student>) => Promise<void> }) {
  const [skills, setSkills] = useState(student.skills.join(', '));
  const [summary, setSummary] = useState(student.summary ?? '');
  const [saving, setSaving] = useState(false);

  return (
    <form className="grid gap-3 border-t pt-3" onSubmit={async (event) => {
      event.preventDefault();
      setSaving(true);
      try {
        await save({ skills: [...new Set(skills.split(',').map((skill) => skill.trim()).filter(Boolean))], summary: summary.trim() });
      } catch {
        // The store shows the server error.
      } finally {
        setSaving(false);
      }
    }}>
      <label className="grid gap-1.5 text-small font-medium">
        Kỹ năng
        <Input value={skills} onChange={(event) => setSkills(event.target.value)} placeholder="Ví dụ: React, SQL, Git" maxLength={1000} />
      </label>
      <label className="grid gap-1.5 text-small font-medium">
        Giới thiệu bản thân
        <Textarea value={summary} onChange={(event) => setSummary(event.target.value)} maxLength={2000} />
      </label>
      <Button className="justify-self-start" type="submit" disabled={saving}>Lưu kỹ năng và giới thiệu</Button>
    </form>
  );
}
