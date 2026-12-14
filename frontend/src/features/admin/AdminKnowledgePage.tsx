import { useMemo, useState } from 'react';
import { Eye, EyeOff, FileText, Pencil, Plus, Search, Trash2 } from 'lucide-react';
import { AppPage, Field, Stat } from '@/components/shared';
import { DataTable, type Column } from '@/components/blocks/shell';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardHeader, CardTitle } from '@/components/ui/card';
import { Checkbox } from '@/components/ui/checkbox';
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
import type { KbDocument, KbVisibilityRole } from '@/data/types';
import { formatDate } from '@/lib/format';

const allRoles: { value: KbVisibilityRole; label: string }[] = [
  { value: 'public', label: 'Công khai (Khách)' },
  { value: 'student', label: 'Sinh viên' },
  { value: 'lecturer', label: 'Giảng viên' },
  { value: 'employer', label: 'Nhà tuyển dụng' },
  { value: 'admin', label: 'Giáo vụ' },
];

const emptyDoc: Omit<KbDocument, 'id' | 'updatedAt'> = {
  title: '',
  category: 'Quy chế',
  visibilityRoles: ['public', 'student'],
  fileName: '',
  summary: '',
  content: '',
  isActive: true,
  updatedBy: 'Giáo vụ Khoa CNTT',
};

export function AdminKnowledgePage() {
  const { state, session, saveKbDocument, toggleKbDocument, deleteKbDocument } = useStore();
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('all');
  const [editing, setEditing] = useState<(Omit<KbDocument, 'id' | 'updatedAt'> & { id?: string }) | null>(null);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return state.kbDocuments.filter((d) => {
      if (category !== 'all' && d.category !== category) return false;
      if (!q) return true;
      return `${d.title} ${d.summary} ${d.fileName}`.toLowerCase().includes(q);
    });
  }, [state.kbDocuments, query, category]);

  function toggleRole(role: KbVisibilityRole) {
    if (!editing) return;
    const has = editing.visibilityRoles.includes(role);
    setEditing({
      ...editing,
      visibilityRoles: has
        ? editing.visibilityRoles.filter((r) => r !== role)
        : [...editing.visibilityRoles, role],
    });
  }

  const columns: Column<KbDocument>[] = [
    {
      key: 'title',
      header: 'Tài liệu tri thức',
      cell: (doc) => (
        <div className="min-w-0">
          <div className="truncate font-semibold text-foreground">{doc.title}</div>
          <div className="truncate text-small text-muted-foreground">{doc.fileName} · {doc.summary}</div>
        </div>
      ),
    },
    {
      key: 'category',
      header: 'Phân loại',
      width: 110,
      cell: (doc) => <Badge variant="outline">{doc.category}</Badge>,
    },
    {
      key: 'roles',
      header: 'Phạm vi vai trò',
      width: 240,
      cell: (doc) => (
        <div className="flex flex-wrap gap-1">
          {doc.visibilityRoles.map((r) => (
            <Badge key={r} variant="secondary">
              {allRoles.find((x) => x.value === r)?.label ?? r}
            </Badge>
          ))}
        </div>
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      width: 120,
      cell: (doc) => (
        <Badge variant={doc.isActive ? 'success' : 'secondary'} dot>
          {doc.isActive ? 'Đang kích hoạt' : 'Đang ẩn'}
        </Badge>
      ),
    },
    {
      key: 'updated',
      header: 'Cập nhật',
      width: 120,
      cell: (doc) => <span className="text-small tabular-nums text-muted-foreground">{formatDate(doc.updatedAt)}</span>,
    },
    {
      key: '__actions',
      header: '',
      width: 210,
      cell: (doc) => (
        <div className="flex justify-end gap-1">
          <Button size="xs" variant="outline" onClick={() => setEditing(doc)}>
            <Pencil /> Sửa
          </Button>
          <Button size="xs" variant="ghost" onClick={() => void toggleKbDocument(doc.id)}>
            {doc.isActive ? <EyeOff /> : <Eye />}
            {doc.isActive ? 'Ẩn' : 'Hiện'}
          </Button>
          <Button size="xs" variant="ghost" onClick={() => void deleteKbDocument(doc.id)} aria-label="Xóa tài liệu">
            <Trash2 className="text-destructive" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <AppPage
      title="Quản lý tri thức Chatbot (RAG)"
      description="Tải lên, phân quyền vai trò và bật/ẩn tài liệu quy chế phục vụ trợ lý ảo"
      wide
      actions={
        <Button
          size="toolbar"
          onClick={() =>
            setEditing({
              ...emptyDoc,
              updatedBy: session?.name ?? 'Giáo vụ',
            })
          }
        >
          <Plus /> Thêm tài liệu
        </Button>
      }
    >
      <div className="grid gap-3 sm:grid-cols-3">
        <Stat label="Tổng tài liệu" value={state.kbDocuments.length} unit="tài liệu" />
        <Stat label="Đang kích hoạt" value={state.kbDocuments.filter((d) => d.isActive).length} unit="tài liệu" />
        <Stat
          label="Đoạn chỉ mục (ước tính)"
          value={state.kbDocuments.filter((d) => d.isActive).reduce((s, d) => s + Math.max(1, Math.ceil(d.content.length / 220)), 0)}
          unit="chunks"
        />
      </div>

      <Card>
        <CardHeader className="flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2">
            <FileText className="size-4 text-primary" /> Kho tài liệu quy chế &amp; hướng dẫn
          </CardTitle>
          <div className="flex flex-wrap gap-2">
            <div className="relative w-64">
              <Search className="pointer-events-none absolute top-2.5 left-2.5 size-4 text-muted-foreground" />
              <Input
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder="Tìm tiêu đề, tên file..."
                className="pl-8"
              />
            </div>
            <NativeSelect value={category} onChange={(e) => setCategory(e.target.value)} className="w-40">
              <option value="all">Tất cả loại</option>
              <option value="Quy chế">Quy chế</option>
              <option value="Hướng dẫn">Hướng dẫn</option>
              <option value="Biểu mẫu">Biểu mẫu</option>
              <option value="FAQ">FAQ</option>
            </NativeSelect>
          </div>
        </CardHeader>
        <DataTable
          label="Tài liệu tri thức RAG"
          columns={columns}
          rows={filtered}
          getRowId={(d) => d.id}
          minWidthClass="min-w-[60rem]"
          emptyTitle="Chưa có tài liệu"
          emptyDescription="Thêm tài liệu quy chế hoặc FAQ để trợ lý ảo trả lời có trích dẫn."
        />
      </Card>

      <Dialog open={!!editing} onOpenChange={(o) => !o && setEditing(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>{editing?.id ? 'Cập nhật tài liệu tri thức' : 'Thêm tài liệu tri thức mới'}</DialogTitle>
            <DialogDescription>
              Chatbot chỉ truy xuất từ tài liệu đang kích hoạt và khớp vai trò người hỏi.
            </DialogDescription>
          </DialogHeader>
          {editing && (
            <div className="grid gap-3">
              <div className="grid gap-3 sm:grid-cols-2">
                <Field label="Tiêu đề tài liệu" htmlFor="kb-title" required className="sm:col-span-2">
                  <Input
                    id="kb-title"
                    value={editing.title}
                    onChange={(e) => setEditing({ ...editing, title: e.target.value })}
                    placeholder="VD: Quy chế thực tập 2026"
                  />
                </Field>
                <Field label="Phân loại" htmlFor="kb-cat">
                  <NativeSelect
                    id="kb-cat"
                    value={editing.category}
                    onChange={(e) => setEditing({ ...editing, category: e.target.value as KbDocument['category'] })}
                  >
                    <option value="Quy chế">Quy chế</option>
                    <option value="Hướng dẫn">Hướng dẫn</option>
                    <option value="Biểu mẫu">Biểu mẫu</option>
                    <option value="FAQ">FAQ</option>
                  </NativeSelect>
                </Field>
                <Field label="Tên file nguồn" htmlFor="kb-file">
                  <Input
                    id="kb-file"
                    value={editing.fileName}
                    onChange={(e) => setEditing({ ...editing, fileName: e.target.value })}
                    placeholder="Quy_che_2026.pdf"
                  />
                </Field>
              </div>
              <Field label="Tóm tắt ngắn" htmlFor="kb-sum">
                <Input
                  id="kb-sum"
                  value={editing.summary}
                  onChange={(e) => setEditing({ ...editing, summary: e.target.value })}
                />
              </Field>
              <Field label="Nội dung trích xuất (chunks)" htmlFor="kb-content" required>
                <Textarea
                  id="kb-content"
                  className="min-h-32"
                  value={editing.content}
                  onChange={(e) => setEditing({ ...editing, content: e.target.value })}
                  placeholder="Dán nội dung quy chế / hướng dẫn để hệ thống lập chỉ mục vector..."
                />
              </Field>
              <Field label="Phạm vi vai trò được phép truy xuất" htmlFor="kb-roles">
                <div className="flex flex-wrap gap-3 pt-1">
                  {allRoles.map((r) => (
                    <label key={r.value} className="flex items-center gap-1.5 text-small">
                      <Checkbox
                        checked={editing.visibilityRoles.includes(r.value)}
                        onCheckedChange={() => toggleRole(r.value)}
                      />
                      {r.label}
                    </label>
                  ))}
                </div>
              </Field>
            </div>
          )}
          <DialogFooter>
            <Button variant="outline" onClick={() => setEditing(null)}>Hủy</Button>
            <Button
              onClick={() => {
                if (!editing || !editing.title.trim() || !editing.content.trim()) return;
                void saveKbDocument({
                  ...editing,
                  fileName: editing.fileName.trim() || 'Tai_lieu_moi.pdf',
                }).then(() => setEditing(null));
              }}
            >
              Lưu tài liệu
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
