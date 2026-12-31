import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { Download, FileText, Plus, Printer, RefreshCw, Search, Upload } from 'lucide-react';
import { AppPage, Field } from '@/components/shared';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { NativeSelect } from '@/components/ui/native-select';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import { api } from '@/lib/api';
import { formatDate } from '@/lib/format';

type FormAudience = 'all' | 'student' | 'lecturer' | 'employer';

interface BuiltinFormTemplate {
  id: string;
  title: string;
  description: string;
  fileName: string;
  version: string;
  updated: string;
  category: string;
  audience: FormAudience;
  fields: string[];
  note?: string;
}

interface RemoteFormTemplate {
  id: string;
  title: string;
  category: string;
  description?: string | null;
  fileUrl: string;
  createdAt?: string | null;
}

const audienceLabels: Record<FormAudience, string> = {
  all: 'Dùng chung',
  student: 'Sinh viên',
  lecturer: 'Giảng viên',
  employer: 'Doanh nghiệp',
};

const FORM_CATEGORIES = ['TTCS', 'TTTN', 'Chung', 'Sinh viên', 'Giảng viên', 'Doanh nghiệp'] as const;

const templates: BuiltinFormTemplate[] = [
  {
    id: 'F01',
    title: 'Giấy giới thiệu thực tập',
    description: 'Giấy giới thiệu sinh viên đến doanh nghiệp, có xác nhận của Khoa và Phòng Đào tạo.',
    fileName: 'giay-gioi-thieu-thuc-tap',
    version: '2.1',
    updated: '2026-08-15',
    category: 'Chung',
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
    category: 'TTTN',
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
    category: 'Chung',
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
    category: 'TTCS',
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
    category: 'Doanh nghiệp',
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
    category: 'Giảng viên',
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
    category: 'TTTN',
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
    category: 'Chung',
    audience: 'all',
    fields: ['Điều kiện đăng ký', 'Quyền lợi sinh viên', 'Nghĩa vụ sinh viên', 'Quy định nhật ký và báo cáo', 'Quy định đánh giá', 'Xử lý vi phạm'],
  },
];

function buildFormHtml(form: BuiltinFormTemplate): string {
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

function downloadBuiltin(form: BuiltinFormTemplate) {
  const blob = new Blob([buildFormHtml(form)], { type: 'text/html;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `${form.fileName}.html`;
  link.click();
  URL.revokeObjectURL(url);
}

function slugFileName(title: string, fileUrl: string): string {
  const extMatch = /\.(pdf|docx)$/i.exec(fileUrl);
  const ext = extMatch ? extMatch[0].toLowerCase() : '';
  const slug = title
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
  return `${slug || 'bieu-mau-thuc-tap'}${ext}`;
}

export function AdminFormsPage() {
  const { notify } = useStore();
  const [audience, setAudience] = useState<'all' | FormAudience>('all');
  const [categoryFilter, setCategoryFilter] = useState<string>('all');
  const [query, setQuery] = useState('');

  const [remoteForms, setRemoteForms] = useState<RemoteFormTemplate[]>([]);
  const [loadingRemote, setLoadingRemote] = useState(false);

  const [uploadOpen, setUploadOpen] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [uploadError, setUploadError] = useState('');
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState<string>('TTCS');
  const [description, setDescription] = useState('');
  const [file, setFile] = useState<File | null>(null);

  const loadRemoteForms = useCallback(async () => {
    setLoadingRemote(true);
    try {
      const list = (await api.forms()) as Array<Record<string, unknown>>;
      const mapped: RemoteFormTemplate[] = list.map((f) => ({
        id: String(f.id ?? ''),
        title: String(f.title ?? ''),
        category: String(f.category ?? 'Chung'),
        description: f.description ? String(f.description) : null,
        fileUrl: String(f.fileUrl ?? ''),
        createdAt: f.createdAt ? String(f.createdAt) : null,
      }));
      setRemoteForms(mapped);
    } catch {
      // Giữ danh sách biểu mẫu in sẵn khi chạy offline
    } finally {
      setLoadingRemote(false);
    }
  }, []);

  useEffect(() => {
    void loadRemoteForms();
  }, [loadRemoteForms]);

  const availableCategories = useMemo(() => {
    const set = new Set<string>(FORM_CATEGORIES);
    for (const f of remoteForms) {
      if (f.category.trim()) set.add(f.category.trim());
    }
    return Array.from(set);
  }, [remoteForms]);

  const filteredRemote = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return remoteForms.filter((f) => {
      const catOk = categoryFilter === 'all' || f.category.toLowerCase() === categoryFilter.toLowerCase();
      const textOk =
        !needle ||
        f.title.toLowerCase().includes(needle) ||
        (f.description ?? '').toLowerCase().includes(needle) ||
        f.category.toLowerCase().includes(needle);
      return catOk && textOk;
    });
  }, [remoteForms, categoryFilter, query]);

  const rows = useMemo(() => {
    const needle = query.trim().toLowerCase();
    return templates.filter(
      (f) =>
        (audience === 'all' || f.audience === audience || f.audience === 'all') &&
        (categoryFilter === 'all' || f.category.toLowerCase() === categoryFilter.toLowerCase()) &&
        (!needle || f.title.toLowerCase().includes(needle) || f.description.toLowerCase().includes(needle)),
    );
  }, [audience, categoryFilter, query]);

  async function handleDownloadRemote(item: RemoteFormTemplate) {
    try {
      if (item.fileUrl.startsWith('/api/files/')) {
        await api.downloadFile(item.fileUrl, slugFileName(item.title, item.fileUrl));
      } else {
        window.open(item.fileUrl, '_blank', 'noopener,noreferrer');
      }
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không thể tải biểu mẫu đính kèm.', 'destructive');
    }
  }

  async function handlePublishForm(e: FormEvent) {
    e.preventDefault();
    setUploadError('');
    if (!title.trim()) {
      setUploadError('Vui lòng nhập tiêu đề biểu mẫu.');
      return;
    }
    if (!file) {
      setUploadError('Vui lòng chọn tệp biểu mẫu (.pdf hoặc .docx, tối đa 10 MB).');
      return;
    }
    const lowerName = file.name.toLowerCase();
    if (!lowerName.endsWith('.pdf') && !lowerName.endsWith('.docx')) {
      setUploadError('Chỉ chấp nhận định dạng biểu mẫu .pdf hoặc .docx.');
      return;
    }
    if (file.size > 10 * 1024 * 1024) {
      setUploadError('Dung lượng tệp biểu mẫu không vượt quá 10 MB.');
      return;
    }

    setSubmitting(true);
    try {
      const uploaded = await api.upload(file, 'form');
      await api.addForm({
        title: title.trim(),
        category,
        description: description.trim() || null,
        attachmentId: uploaded.id,
      });
      setTitle('');
      setCategory('TTCS');
      setDescription('');
      setFile(null);
      setUploadOpen(false);
      notify('Đã công bố biểu mẫu thực tập mới.');
      await loadRemoteForms();
    } catch (err) {
      setUploadError(err instanceof Error ? err.message : 'Không thể đăng biểu mẫu. Vui lòng thử lại.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <AppPage
      title="Biểu mẫu thực tập"
      description={`${remoteForms.length + templates.length} biểu mẫu đang áp dụng · công bố tệp PDF/DOCX và mẫu in trực tiếp`}
      actions={
        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" size="toolbar" onClick={() => void loadRemoteForms()} disabled={loadingRemote}>
            <RefreshCw className={loadingRemote ? 'animate-spin' : ''} /> Làm mới
          </Button>
          <Button variant="outline" size="toolbar" onClick={() => downloadBuiltin(templates[0])}>
            <Printer /> Tải mẫu giấy giới thiệu
          </Button>
          <Button size="toolbar" onClick={() => { setUploadError(''); setUploadOpen(true); }}>
            <Plus /> Đăng biểu mẫu mới
          </Button>
        </div>
      }
      wide
    >
      <Card className="p-3">
        <div className="flex flex-wrap items-center gap-2">
          <div className="relative min-w-56 flex-1">
            <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input className="pl-9" placeholder="Tìm biểu mẫu theo tên, mô tả, phân nhóm..." value={query} onChange={(e) => setQuery(e.target.value)} />
          </div>
          <NativeSelect className="w-44" value={categoryFilter} onChange={(e) => setCategoryFilter(e.target.value)}>
            <option value="all">Tất cả phân nhóm</option>
            {availableCategories.map((c) => (
              <option key={c} value={c}>{c}</option>
            ))}
          </NativeSelect>
          <NativeSelect className="w-48" value={audience} onChange={(e) => setAudience(e.target.value as typeof audience)}>
            <option value="all">Tất cả đối tượng</option>
            <option value="student">Sinh viên</option>
            <option value="lecturer">Giảng viên</option>
            <option value="employer">Doanh nghiệp</option>
          </NativeSelect>
        </div>
      </Card>

      {filteredRemote.length > 0 && (
        <section className="grid gap-3">
          <div className="flex items-center justify-between">
            <h2 className="m-0 text-title font-bold">Biểu mẫu Khoa &amp; Phòng Đào tạo ban hành ({filteredRemote.length})</h2>
            <Badge variant="info">Lưu trữ trên Kho tệp hệ thống</Badge>
          </div>
          <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
            {filteredRemote.map((item) => (
              <Card key={item.id} className="flex flex-col border-primary/25">
                <CardHeader className="gap-1">
                  <span className="grid size-9 place-items-center rounded-lg bg-primary/10 text-primary">
                    <FileText className="size-4.5" />
                  </span>
                  <CardTitle className="text-title">{item.title}</CardTitle>
                  <div className="flex flex-wrap items-center gap-1.5 text-small text-muted-foreground">
                    <Badge variant="info">{item.category}</Badge>
                    {item.createdAt && <span>Ban hành {formatDate(item.createdAt)}</span>}
                  </div>
                </CardHeader>
                <CardContent className="flex flex-1 flex-col gap-3 pt-0">
                  <p className="m-0 text-body text-muted-foreground">
                    {item.description || 'Biểu mẫu chính thức phục vụ sinh viên, giảng viên và doanh nghiệp thực tập.'}
                  </p>
                  <Button variant="outline" size="sm" className="mt-auto" onClick={() => void handleDownloadRemote(item)}>
                    <Download /> {item.fileUrl.startsWith('/api/files/') ? 'Tải tệp biểu mẫu' : 'Mở trang hướng dẫn'}
                  </Button>
                </CardContent>
              </Card>
            ))}
          </div>
        </section>
      )}

      <section className="grid gap-3">
        {remoteForms.length > 0 && (
          <h2 className="m-0 text-title font-bold">Mẫu chuẩn in nhanh của Trường ({rows.length})</h2>
        )}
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
                  <Badge variant="info">{form.category}</Badge>
                  <Badge variant="secondary">{audienceLabels[form.audience]}</Badge>
                  <span>v{form.version}</span>
                </div>
              </CardHeader>
              <CardContent className="flex flex-1 flex-col gap-3 pt-0">
                <p className="m-0 text-body text-muted-foreground">{form.description}</p>
                <p className="m-0 mt-auto text-micro text-muted-foreground">Cập nhật {form.updated} · {form.fields.length} mục</p>
                <Button variant="outline" size="sm" onClick={() => downloadBuiltin(form)}>
                  <Download /> Tải biểu mẫu
                </Button>
              </CardContent>
            </Card>
          ))}
        </div>
      </section>

      {rows.length === 0 && filteredRemote.length === 0 && (
        <Card className="p-6 text-center text-body text-muted-foreground">Không tìm thấy biểu mẫu phù hợp.</Card>
      )}

      <Dialog open={uploadOpen} onOpenChange={setUploadOpen}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Công bố biểu mẫu thực tập mới</DialogTitle>
            <DialogDescription>
              Tệp tải lên được kiểm tra định dạng (.pdf, .docx ≤ 10 MB), băm SHA-256 qua FileService và lưu vào danh mục biểu mẫu chính thức.
            </DialogDescription>
          </DialogHeader>
          <form className="grid gap-3" onSubmit={(e) => void handlePublishForm(e)}>
            <Field label="Tiêu đề biểu mẫu" htmlFor="form-title" required>
              <Input
                id="form-title"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Ví dụ: Mẫu đề cương thực tập tốt nghiệp HK1 2026-2027"
              />
            </Field>
            <Field label="Phân nhóm" htmlFor="form-category" required>
              <NativeSelect id="form-category" value={category} onChange={(e) => setCategory(e.target.value)}>
                {FORM_CATEGORIES.map((c) => (
                  <option key={c} value={c}>{c}</option>
                ))}
              </NativeSelect>
            </Field>
            <Field label="Mô tả hướng dẫn sử dụng" htmlFor="form-desc">
              <Textarea
                id="form-desc"
                rows={3}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Ghi chú đối tượng áp dụng, thời điểm nộp hoặc yêu cầu chữ ký..."
              />
            </Field>
            <Field label="Tệp đính kèm (.pdf, .docx ≤ 10 MB)" htmlFor="form-file" required>
              <label
                htmlFor="form-file"
                className="flex cursor-pointer items-center justify-between gap-3 rounded-md border border-dashed bg-secondary/40 px-3 py-2.5 text-body text-muted-foreground hover:border-primary"
              >
                <span className="flex min-w-0 items-center gap-2 truncate">
                  <Upload className="size-4 flex-none text-primary" />
                  <span className="truncate">{file ? `${file.name} (${(file.size / 1024).toFixed(0)} KB)` : 'Chọn tệp PDF hoặc Word (.docx)'}</span>
                </span>
                <span className="flex-none text-small font-medium text-primary">Chọn tệp</span>
                <input
                  id="form-file"
                  type="file"
                  accept=".pdf,.docx,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                  className="sr-only"
                  onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                />
              </label>
            </Field>
            {uploadError && (
              <p role="alert" className="m-0 rounded-md border border-destructive/30 bg-destructive/10 px-3 py-2 text-small text-destructive">
                {uploadError}
              </p>
            )}
            <DialogFooter>
              <Button type="button" variant="outline" onClick={() => setUploadOpen(false)} disabled={submitting}>
                Hủy
              </Button>
              <Button type="submit" disabled={submitting}>
                <Upload /> {submitting ? 'Đang tải lên...' : 'Công bố biểu mẫu'}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
