import { useMemo, useState } from 'react';
import { Download, FileText, Printer, Search } from 'lucide-react';
import { AppPage } from '@/components/shared';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';

type FormAudience = 'all' | 'student' | 'lecturer' | 'employer';

interface FormTemplate {
  id: string;
  title: string;
  description: string;
  fileName: string;
  version: string;
  updated: string;
  audience: FormAudience;
  fields: string[];
  note?: string;
}

const audienceLabels: Record<FormAudience, string> = {
  all: 'Dùng chung',
  student: 'Sinh viên',
  lecturer: 'Giảng viên',
  employer: 'Doanh nghiệp',
};

const templates: FormTemplate[] = [
  {
    id: 'F01',
    title: 'Giấy giới thiệu thực tập',
    description: 'Giấy giới thiệu sinh viên đến doanh nghiệp, có xác nhận của Khoa và Phòng Đào tạo.',
    fileName: 'giay-gioi-thieu-thuc-tap',
    version: '2.1',
    updated: '2026-08-15',
    audience: 'student',
    fields: ['Họ tên sinh viên', 'Mã số sinh viên', 'Lớp / Ngành', 'Đợt thực tập', 'Doanh nghiệp tiếp nhận', 'Thời gian thực tập', 'Giảng viên hướng dẫn'],
  },
  {
    id: 'F02',
    title: 'Mẫu đề cương thực tập tốt nghiệp',
    description: 'Khung đề cương gồm mục tiêu, phạm vi, nội dung công việc và kế hoạch thực hiện theo tuần.',
    fileName: 'mau-de-cuong-tttn',
    version: '1.4',
    updated: '2026-09-02',
    audience: 'student',
    fields: ['Tên đề tài', 'Đơn vị thực tập', 'Mentor hướng dẫn', 'Mục tiêu', 'Phạm vi và giới hạn', 'Nội dung công việc', 'Kế hoạch theo tuần', 'Sản phẩm dự kiến'],
  },
  {
    id: 'F03',
    title: 'Mẫu báo cáo thực tập',
    description: 'Bìa, mục lục, nội dung chương và phụ lục minh chứng theo quy định của Trường.',
    fileName: 'mau-bao-cao-thuc-tap',
    version: '3.0',
    updated: '2026-09-02',
    audience: 'student',
    fields: ['Thông tin sinh viên', 'Thông tin doanh nghiệp', 'Giới thiệu đơn vị', 'Nội dung và kết quả công việc', 'Bài học kinh nghiệm', 'Đề xuất kiến nghị', 'Tài liệu tham khảo', 'Phụ lục minh chứng'],
  },
  {
    id: 'F04',
    title: 'Phiếu theo dõi nhật ký tuần',
    description: 'Mẫu nhật ký tuần dùng khi mentor không có tài khoản trên hệ thống.',
    fileName: 'phieu-nhat-ky-tuan',
    version: '1.2',
    updated: '2026-09-10',
    audience: 'student',
    fields: ['Tuần thứ', 'Công việc đã thực hiện', 'Kết quả đạt được', 'Khó khăn vướng mắc', 'Kế hoạch tuần sau', 'Xác nhận của mentor'],
  },
  {
    id: 'F05',
    title: 'Phiếu đánh giá của doanh nghiệp',
    description: 'Rubric chấm điểm quá trình thực tập của mentor: thái độ, chuyên môn, kỹ năng, kỷ luật.',
    fileName: 'phieu-danh-gia-doanh-nghiep',
    version: '2.0',
    updated: '2026-10-01',
    audience: 'employer',
    fields: ['Thông tin thực tập sinh', 'Ý thức kỷ luật (20%)', 'Kiến thức chuyên môn (30%)', 'Kỹ năng làm việc (30%)', 'Thái độ và giao tiếp (20%)', 'Điểm tổng kết', 'Nhận xét của mentor', 'Đề nghị tiếp nhận'],
  },
  {
    id: 'F06',
    title: 'Phiếu chấm điểm của giảng viên',
    description: 'Rubric chấm quá trình và báo cáo cuối kỳ, kèm phần nhận xét và đề nghị công nhận.',
    fileName: 'phieu-cham-diem-giang-vien',
    version: '2.0',
    updated: '2026-10-01',
    audience: 'lecturer',
    fields: ['Thông tin sinh viên', 'Hiểu biết đơn vị (20%)', 'Nội dung chuyên môn (40%)', 'Hình thức trình bày (20%)', 'Bài học và đề xuất (20%)', 'Điểm tổng kết', 'Nhận xét', 'Đề nghị công nhận'],
  },
  {
    id: 'F07',
    title: 'Biên bản nghiệm thu thực tập',
    description: 'Biên bản hội đồng nghiệm thu, dùng cho sinh viên thực tập tốt nghiệp có phản biện.',
    fileName: 'bien-ban-nghiem-thu',
    version: '1.1',
    updated: '2026-10-12',
    audience: 'lecturer',
    fields: ['Thời gian, địa điểm', 'Thành phần hội đồng', 'Tên đề tài', 'Điểm phản biện', 'Điểm hội đồng', 'Kết luận', 'Chữ ký các thành viên'],
  },
  {
    id: 'F08',
    title: 'Quy chế thực tập (trích lược)',
    description: 'Tóm tắt điều kiện, quyền lợi, nghĩa vụ và các mốc thời gian bắt buộc của sinh viên.',
    fileName: 'quy-che-thuc-tap',
    version: '2026.1',
    updated: '2026-08-01',
    audience: 'all',
    fields: ['Điều kiện đăng ký', 'Quyền lợi sinh viên', 'Nghĩa vụ sinh viên', 'Quy định nhật ký và báo cáo', 'Quy định đánh giá', 'Xử lý vi phạm'],
  },
];

function buildFormHtml(form: FormTemplate): string {
  const rows = form.fields
    .map(
      (field, index) => `
      <tr>
        <td class="no">${index + 1}</td>
        <td class="label">${field}</td>
        <td class="value"></td>
      </tr>`,
    )
    .join('');
  return `<!doctype html>
<html lang="vi"><head><meta charset="utf-8" />
<title>${form.title}</title>
<style>
  body { font-family: "Times New Roman", serif; font-size: 14pt; margin: 28px; color: #111; }
  .head { display: flex; justify-content: space-between; font-size: 11pt; }
  .head strong { display: block; text-transform: uppercase; }
  h1 { font-size: 17pt; text-align: center; margin: 28px 0 4px; text-transform: uppercase; }
  .sub { text-align: center; font-size: 11pt; margin-bottom: 22px; }
  table { width: 100%; border-collapse: collapse; }
  td, th { border: 1px solid #444; padding: 8px 10px; vertical-align: top; }
  th { background: #f1f1f1; text-align: left; }
  .no { width: 36px; text-align: center; }
  .label { width: 42%; font-weight: 600; }
  .value { height: 34px; }
  .sign { display: flex; justify-content: space-between; margin-top: 42px; text-align: center; font-size: 12pt; }
  .sign div { width: 32%; }
  .sign em { font-style: normal; font-size: 10pt; color: #555; }
  .note { margin-top: 18px; font-size: 10pt; color: #555; }
  @media print { body { margin: 12mm; } }
</style></head>
<body>
  <div class="head">
    <div><strong>Trường Đại học Đồng Tháp</strong><span>Phòng Đào tạo</span></div>
    <div style="text-align:right"><strong>Hệ thống Thực tập số</strong><span>Mẫu ${form.id} · Phiên bản ${form.version}</span></div>
  </div>
  <h1>${form.title}</h1>
  <p class="sub">${form.description}</p>
  <table>
    <thead><tr><th class="no">STT</th><th class="label">Nội dung</th><th>Ghi nhận</th></tr></thead>
    <tbody>${rows}</tbody>
  </table>
  <div class="sign">
    <div><strong>Người lập biểu</strong><br /><em>(Ký, ghi rõ họ tên)</em></div>
    <div><strong>Giảng viên hướng dẫn</strong><br /><em>(Ký, ghi rõ họ tên)</em></div>
    <div><strong>Xác nhận đơn vị</strong><br /><em>(Ký, đóng dấu)</em></div>
  </div>
  <p class="note">Mẫu được tải từ Hệ thống Quản lý &amp; Đăng ký Thực tập Sinh viên — cập nhật ${form.updated}. ${form.note ?? ''}</p>
</body></html>`;
}

function download(form: FormTemplate) {
  const blob = new Blob([buildFormHtml(form)], { type: 'text/html;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `${form.fileName}.html`;
  link.click();
  URL.revokeObjectURL(url);
}

export function AdminFormsPage() {
  const [audience, setAudience] = useState<'all' | FormAudience>('all');
  const [query, setQuery] = useState('');

  const rows = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return templates.filter(
      (f) =>
        (audience === 'all' || f.audience === audience || f.audience === 'all') &&
        (!needle || f.title.toLowerCase().includes(needle) || f.description.toLowerCase().includes(needle)),
    );
  }, [audience, query]);

  return (
    <AppPage
      title="Biểu mẫu"
      description={`${templates.length} biểu mẫu đang áp dụng · tải về để in hoặc nộp trực tiếp`}
      actions={
        <Button variant="outline" size="toolbar" onClick={() => download(templates[0])}>
          <Printer /> Tải mẫu giấy giới thiệu
        </Button>
      }
      wide
    >
      <Card className="p-3">
        <div className="flex flex-wrap items-center gap-2">
          <div className="relative min-w-56 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input className="pl-9" placeholder="Tìm biểu mẫu..." value={query} onChange={(e) => setQuery(e.target.value)} />
          </div>
          <NativeSelect className="w-52" value={audience} onChange={(e) => setAudience(e.target.value as typeof audience)}>
            <option value="all">Tất cả đối tượng</option>
            <option value="student">Sinh viên</option>
            <option value="lecturer">Giảng viên</option>
            <option value="employer">Doanh nghiệp</option>
          </NativeSelect>
        </div>
      </Card>

      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        {rows.map((form) => (
          <Card key={form.id} className="flex flex-col">
            <CardHeader className="gap-1">
              <span className="grid size-9 place-items-center rounded-lg bg-primary/10 text-primary">
                <FileText className="size-4.5" />
              </span>
              <CardTitle className="text-title">{form.title}</CardTitle>
              <div className="flex flex-wrap items-center gap-1.5 text-small text-muted-foreground">
                <Badge variant="outline">Mẫu {form.id}</Badge>
                <Badge variant="secondary">{audienceLabels[form.audience]}</Badge>
                <span>v{form.version}</span>
              </div>
            </CardHeader>
            <CardContent className="flex flex-1 flex-col gap-3 pt-0">
              <p className="m-0 text-body text-muted-foreground">{form.description}</p>
              <p className="m-0 mt-auto text-micro text-muted-foreground">Cập nhật {form.updated} · {form.fields.length} mục</p>
              <Button variant="outline" size="sm" onClick={() => download(form)}>
                <Download /> Tải biểu mẫu
              </Button>
            </CardContent>
          </Card>
        ))}
      </div>

      {rows.length === 0 && (
        <Card className="p-6 text-center text-body text-muted-foreground">Không tìm thấy biểu mẫu phù hợp.</Card>
      )}
    </AppPage>
  );
}
