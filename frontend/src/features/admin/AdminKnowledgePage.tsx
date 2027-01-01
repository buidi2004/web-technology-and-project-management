import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { BarChart3, CheckCircle2, Database, Eye, EyeOff, FileText, Loader2, Pencil, Play, Plus, RefreshCw, ScanSearch, Search, SearchCheck, ShieldAlert, Trash2, Upload, X } from 'lucide-react';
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
import { api, type KbAnalyticsDto, type KbBenchmarkReportDto, type KbSearchHitDto, type KbStatsDto } from '@/lib/api';
import { formatDate, formatDateTime } from '@/lib/format';
import { kbRoleToApi } from '@/lib/kb';

const allRoles: { value: KbVisibilityRole; label: string }[] = [
  { value: 'public', label: 'Công khai (Khách)' },
  { value: 'student', label: 'Sinh viên' },
  { value: 'lecturer', label: 'Giảng viên' },
  { value: 'employer', label: 'Nhà tuyển dụng' },
  { value: 'admin', label: 'Giáo vụ' },
];

const ACCEPTED_EXTENSIONS = ['.pdf', '.docx', '.md', '.txt'];
const MAX_UPLOAD_BYTES = 20 * 1024 * 1024;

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

type EditingDoc = Omit<KbDocument, 'id' | 'updatedAt'> & { id?: string };

function validateUpload(file: File): string | null {
  const lower = file.name.toLowerCase();
  if (!ACCEPTED_EXTENSIONS.some((ext) => lower.endsWith(ext))) {
    return 'Chỉ hỗ trợ tệp .pdf, .docx, .md hoặc .txt.';
  }
  if (file.size > MAX_UPLOAD_BYTES) return 'Tệp vượt quá dung lượng tối đa 20 MB.';
  return null;
}

export function AdminKnowledgePage() {
  const { state, session, notify, saveKbDocument, toggleKbDocument, deleteKbDocument, uploadKbDocument, reindexKb } =
    useStore();
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState('all');
  const [editing, setEditing] = useState<EditingDoc | null>(null);
  const [uploadFile, setUploadFile] = useState<File | null>(null);
  const [saving, setSaving] = useState(false);
  const [reindexing, setReindexing] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  // Retrieval test
  const [testQuery, setTestQuery] = useState('');
  const [testRole, setTestRole] = useState<KbVisibilityRole>('student');
  const [testHits, setTestHits] = useState<KbSearchHitDto[] | null>(null);
  const [testing, setTesting] = useState(false);
  const [testError, setTestError] = useState<string | null>(null);
  const [kbStats, setKbStats] = useState<KbStatsDto | null>(null);
  const [analytics, setAnalytics] = useState<KbAnalyticsDto | null>(null);
  const [benchmark, setBenchmark] = useState<KbBenchmarkReportDto | null>(null);
  const [benchmarking, setBenchmarking] = useState(false);
  const [ocrDoc, setOcrDoc] = useState<KbDocument | null>(null);
  const [ocrText, setOcrText] = useState('');
  const [ocrBusy, setOcrBusy] = useState(false);

  const loadStats = useCallback(async () => {
    try {
      const [stats, report] = await Promise.all([api.kbStats(), api.kbAnalytics()]);
      setKbStats(stats);
      setAnalytics(report);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không tải được thống kê kho tri thức.', 'destructive');
    }
  }, [notify]);

  useEffect(() => {
    let cancelled = false;
    void Promise.all([api.kbStats(), api.kbAnalytics()])
      .then(([stats, report]) => {
        if (!cancelled) {
          setKbStats(stats);
          setAnalytics(report);
        }
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          notify(err instanceof Error ? err.message : 'Không tải được thống kê kho tri thức.', 'destructive');
        }
      });
    return () => {
      cancelled = true;
    };
  }, [state.kbDocuments.length, notify]);

  async function runBenchmark() {
    setBenchmarking(true);
    try {
      const result = await api.kbBenchmark();
      setBenchmark(result);
      notify(
        `Kiểm tra thông minh: ${result.passedCount}/${result.totalCount} kịch bản đạt (${result.passRatePercent}%)`,
        result.passedCount === result.totalCount ? 'success' : 'info',
      );
      await loadStats();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không chạy được kiểm tra chất lượng Chatbot', 'destructive');
    } finally {
      setBenchmarking(false);
    }
  }

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return state.kbDocuments.filter((d) => {
      if (category !== 'all' && d.category !== category) return false;
      if (!q) return true;
      return `${d.title} ${d.summary} ${d.fileName}`.toLowerCase().includes(q);
    });
  }, [state.kbDocuments, query, category]);

  const activeDocs = state.kbDocuments.filter((d) => d.isActive);
  const indexedChunks = activeDocs.reduce((s, d) => s + (d.chunkCount ?? 0), 0);

  function openNew(withUpload = false) {
    setUploadFile(null);
    setEditing({ ...emptyDoc, updatedBy: session?.name ?? 'Giáo vụ' });
    if (withUpload) window.setTimeout(() => fileInputRef.current?.click(), 150);
  }

  function closeDialog() {
    setEditing(null);
    setUploadFile(null);
  }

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

  function pickFile(file: File | undefined) {
    if (!file || !editing) return;
    const error = validateUpload(file);
    if (error) {
      notify(error, 'warning');
      return;
    }
    setUploadFile(file);
    setEditing({
      ...editing,
      title: editing.title.trim() ? editing.title : file.name.replace(/\.[^.]+$/, '').replace(/[_-]+/g, ' '),
      fileName: file.name,
    });
  }

  async function handleSave() {
    if (!editing || !editing.title.trim()) {
      notify('Vui lòng nhập tiêu đề tài liệu.', 'warning');
      return;
    }
    if (editing.visibilityRoles.length === 0) {
      notify('Chọn ít nhất một vai trò được phép truy xuất.', 'warning');
      return;
    }
    if (!uploadFile && !editing.content.trim()) {
      notify('Nhập nội dung tài liệu hoặc chọn tệp để tải lên.', 'warning');
      return;
    }
    setSaving(true);
    try {
      if (uploadFile && !editing.id) {
        await uploadKbDocument(uploadFile, {
          title: editing.title,
          category: editing.category,
          visibilityRoles: editing.visibilityRoles,
          summary: editing.summary,
        });
      } else {
        await saveKbDocument({ ...editing, fileName: editing.fileName.trim() || 'Tai_lieu_moi.md' });
      }
      closeDialog();
      void loadStats();
    } catch {
      // toast already shown by the store
    } finally {
      setSaving(false);
    }
  }

  async function handleReindex() {
    setReindexing(true);
    try {
      await reindexKb();
      void loadStats();
    } catch {
      // toast already shown by the store
    } finally {
      setReindexing(false);
    }
  }

  async function runRetrievalTest() {
    const q = testQuery.trim();
    if (!q) return;
    setTesting(true);
    setTestError(null);
    try {
      setTestHits(await api.searchKb(q, kbRoleToApi(testRole)));
      void loadStats();
    } catch (err) {
      setTestHits(null);
      setTestError(err instanceof Error ? err.message : 'Không truy xuất được kho tri thức.');
    } finally {
      setTesting(false);
    }
  }

  async function openOcrReview(doc: KbDocument) {
    setOcrDoc(doc);
    setOcrText(doc.content ?? '');
    setOcrBusy(true);
    try {
      const existing = await api.extractionForEntity('KbDocument', doc.id);
      if (existing?.rawText) {
        setOcrText(existing.rawText);
      } else {
        const started = await api.runKbOcr(doc.id);
        setOcrText(started.rawText ?? doc.content ?? '');
        notify('Đã khởi tạo tác vụ OCR nền cho tài liệu.', 'info');
      }
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Chưa chạy được OCR cho tài liệu này.', 'destructive');
    } finally {
      setOcrBusy(false);
    }
  }

  async function approveOcr() {
    if (!ocrDoc || !ocrText.trim()) return;
    setOcrBusy(true);
    try {
      await api.approveKbOcr(ocrDoc.id, ocrText.trim(), ocrDoc.summary);
      notify('Đã duyệt nội dung OCR và lập chỉ mục Qdrant!', 'success');
      setOcrDoc(null);
      await loadStats();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không duyệt được nội dung OCR.', 'destructive');
    } finally {
      setOcrBusy(false);
    }
  }

  function confirmDelete(doc: KbDocument) {
    if (!window.confirm(`Xóa tài liệu "${doc.title}" khỏi kho tri thức?`)) return;
    void deleteKbDocument(doc.id).then(() => loadStats()).catch(() => undefined);
  }

  const columns: Column<KbDocument>[] = [
    {
      key: 'title',
      header: 'Tài liệu tri thức',
      cell: (doc) => (
        <div className="min-w-0">
          <div className="truncate font-semibold text-foreground">{doc.title}</div>
          <div className="truncate text-small text-muted-foreground">
            {doc.fileUrl ? (
              <a href={doc.fileUrl} target="_blank" rel="noreferrer" className="hover:text-primary hover:underline">
                {doc.fileName}
              </a>
            ) : (
              doc.fileName
            )}
            {doc.summary ? ` · ${doc.summary}` : ''}
          </div>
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
      width: 220,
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
      key: 'index',
      header: 'Chỉ mục',
      width: 150,
      cell: (doc) => (
        <div className="text-small">
          <div className="font-medium tabular-nums text-foreground">{doc.chunkCount ?? 0} đoạn</div>
          <div className="text-micro tabular-nums text-muted-foreground" title={doc.embeddingModel}>
            {doc.indexedAt ? formatDateTime(doc.indexedAt) : 'Chưa lập chỉ mục'}
          </div>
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
      cell: (doc) => (
        <div className="text-small">
          <div className="tabular-nums text-muted-foreground">{formatDate(doc.updatedAt)}</div>
          {doc.updatedBy && <div className="truncate text-micro text-muted-foreground">{doc.updatedBy}</div>}
        </div>
      ),
    },
    {
      key: '__actions',
      header: '',
      width: 210,
      cell: (doc) => (
        <div className="flex justify-end gap-1">
          <Button
            size="xs"
            variant="outline"
            onClick={() => {
              setUploadFile(null);
              setEditing(doc);
            }}
          >
            <Pencil /> Sửa
          </Button>
          {doc.fileUrl && (
            <Button size="xs" variant="ghost" onClick={() => void openOcrReview(doc)} title="Chạy hoặc duyệt nội dung OCR">
              <ScanSearch /> OCR
            </Button>
          )}
          <Button size="xs" variant="ghost" onClick={() => void toggleKbDocument(doc.id).then(() => loadStats()).catch(() => undefined)}>
            {doc.isActive ? <EyeOff /> : <Eye />}
            {doc.isActive ? 'Ẩn' : 'Hiện'}
          </Button>
          <Button size="xs" variant="ghost" onClick={() => confirmDelete(doc)} aria-label="Xóa tài liệu">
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
        <div className="flex flex-wrap gap-2">
          <Button size="toolbar" variant="outline" onClick={() => void handleReindex()} disabled={reindexing}>
            {reindexing ? <Loader2 className="animate-spin" /> : <RefreshCw />} Đánh chỉ mục lại
          </Button>
          <Button size="toolbar" variant="outline" onClick={() => openNew(true)}>
            <Upload /> Tải tệp lên
          </Button>
          <Button size="toolbar" onClick={() => openNew()}>
            <Plus /> Thêm tài liệu
          </Button>
        </div>
      }
    >
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label="Tổng tài liệu" value={state.kbDocuments.length} unit="tài liệu" />
        <Stat label="Đang kích hoạt" value={activeDocs.length} unit="tài liệu" />
        <Stat label="Đoạn chỉ mục" value={indexedChunks} unit="chunks" />
        <Stat
          label={kbStats?.vectorStore.provider === 'qdrant' ? 'Vector DB (Qdrant HNSW)' : 'Vector Store'}
          value={kbStats?.vectorStore.pointCount ?? indexedChunks}
          unit="vectors"
          description={
            kbStats
              ? `${kbStats.vectorStore.healthy ? 'Sẵn sàng' : 'Fallback SQL'} · ${kbStats.embeddingDimensions}d · TB ${kbStats.cache.avgLatencyMs}ms`
              : 'Hybrid Vector + BM25 + RRF'
          }
        />
      </div>

      {kbStats && (
        <Card className="px-4 py-3">
          <div className="flex flex-wrap items-center justify-between gap-2 text-small">
            <div className="flex flex-wrap items-center gap-2">
              <Database className="size-4 text-primary" />
              <span className="font-semibold text-foreground">Hạ tầng RAG hiệu năng cao:</span>
              <Badge variant={kbStats.vectorStore.healthy ? 'success' : 'secondary'} dot>
                {kbStats.vectorStore.provider.toUpperCase()} · {kbStats.vectorStore.collection}
              </Badge>
              <Badge variant="outline">{kbStats.embeddingModel}</Badge>
              <Badge variant={kbStats.llmEnabled ? 'success' : 'secondary'}>
                {kbStats.llmEnabled ? `Gemini · ${kbStats.llmModel ?? 'LLM'}` : 'Extractive (chưa bật LLM)'}
              </Badge>
              <Badge variant="outline">Hybrid Dense + BM25 + RRF</Badge>
            </div>
            <span className="text-micro tabular-nums text-muted-foreground">
              Cache: {kbStats.cache.hits} hit / {kbStats.cache.misses} miss · Độ trễ TB: {kbStats.cache.avgLatencyMs} ms
            </span>
          </div>
        </Card>
      )}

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
          minWidthClass="min-w-[66rem]"
          emptyTitle="Chưa có tài liệu"
          emptyDescription="Thêm tài liệu quy chế hoặc FAQ để trợ lý ảo trả lời có trích dẫn."
        />
      </Card>

      <Card>
        <CardHeader className="flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2">
            <SearchCheck className="size-4 text-primary" /> Thử truy xuất
          </CardTitle>
          <span className="text-small text-muted-foreground">Kiểm tra đoạn tri thức trợ lý ảo sẽ dùng theo từng vai trò</span>
        </CardHeader>
        <div className="grid gap-3 px-4 pb-4">
          <form
            className="flex flex-wrap items-center gap-2"
            onSubmit={(e) => {
              e.preventDefault();
              void runRetrievalTest();
            }}
          >
            <Input
              value={testQuery}
              onChange={(e) => setTestQuery(e.target.value)}
              placeholder="VD: Điều kiện thực tập tốt nghiệp?"
              aria-label="Câu hỏi thử truy xuất"
              className="min-w-[16rem] flex-1"
            />
            <NativeSelect
              value={testRole}
              onChange={(e) => setTestRole(e.target.value as KbVisibilityRole)}
              className="w-48"
              aria-label="Vai trò người hỏi"
            >
              {allRoles.map((r) => (
                <option key={r.value} value={r.value}>
                  {r.label}
                </option>
              ))}
            </NativeSelect>
            <Button type="submit" size="toolbar" disabled={!testQuery.trim() || testing}>
              {testing ? <Loader2 className="animate-spin" /> : <Search />} Truy xuất
            </Button>
          </form>
          {testError && <p className="text-small text-destructive">{testError}</p>}
          {testHits && testHits.length === 0 && (
            <p className="text-small text-muted-foreground">Không có đoạn tri thức nào khớp với vai trò đã chọn.</p>
          )}
          {testHits && testHits.length > 0 && (
            <ol className="grid gap-2">
              {testHits.map((hit, i) => (
                <li key={`${hit.documentId}-${i}`} className="rounded-lg border bg-secondary/30 p-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex min-w-0 items-center gap-2">
                      <Database className="size-3.5 shrink-0 text-primary" />
                      <span className="truncate font-semibold text-foreground">
                        [{i + 1}] {hit.title}
                        {hit.section ? ` – ${hit.section}` : ''}
                      </span>
                      <Badge variant="outline">{hit.category}</Badge>
                    </div>
                    <Badge variant="secondary" className="tabular-nums">
                      score {hit.score.toFixed(3)}
                    </Badge>
                  </div>
                  <p className="mt-1.5 line-clamp-3 text-small text-muted-foreground">{hit.snippet}</p>
                </li>
              ))}
            </ol>
          )}
        </div>
      </Card>

      <Card>
        <CardHeader className="flex-wrap items-center justify-between gap-2">
          <CardTitle className="flex items-center gap-2">
            <BarChart3 className="size-4 text-primary" /> Báo cáo nâng cao &amp; Kiểm tra chất lượng Chatbot
          </CardTitle>
          <Button size="toolbar" variant="outline" onClick={() => void runBenchmark()} disabled={benchmarking}>
            {benchmarking ? <Loader2 className="animate-spin" /> : <Play />} Chạy kiểm tra chuyên sâu (20 kịch bản)
          </Button>
        </CardHeader>
        <div className="grid gap-4 px-4 pb-4">
          {analytics && (
            <>
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
                <div className="rounded-lg border bg-secondary/30 p-3">
                  <div className="text-micro text-muted-foreground">Phiên hội thoại</div>
                  <div className="mt-0.5 text-lg font-bold tabular-nums">{analytics.totalSessions}</div>
                  <div className="text-micro text-muted-foreground">{analytics.totalUserMessages} câu hỏi</div>
                </div>
                <div className="rounded-lg border bg-secondary/30 p-3">
                  <div className="text-micro text-muted-foreground">Tỷ lệ có căn cứ (Grounded)</div>
                  <div className="mt-0.5 text-lg font-bold tabular-nums text-emerald-600 dark:text-emerald-400">
                    {analytics.groundedRatePercent}%
                  </div>
                  <div className="text-micro text-muted-foreground">
                    {analytics.groundedAnswers} đạt / {analytics.noInfoAnswers} no-info
                  </div>
                </div>
                <div className="rounded-lg border bg-secondary/30 p-3">
                  <div className="text-micro text-muted-foreground">Tỷ lệ Cache Hit</div>
                  <div className="mt-0.5 text-lg font-bold tabular-nums">{analytics.cacheHitRatePercent}%</div>
                  <div className="text-micro text-muted-foreground">Độ trễ TB {analytics.avgLatencyMs} ms</div>
                </div>
                <div className="rounded-lg border bg-secondary/30 p-3">
                  <div className="text-micro text-muted-foreground">Phân bổ theo vai trò</div>
                  <div className="mt-1 flex flex-wrap gap-1">
                    {analytics.sessionsByRole
                      .filter((r) => r.sessions > 0)
                      .map((r) => (
                        <Badge key={r.role} variant="outline" className="text-[11px]">
                          {r.role}: {r.sessions}
                        </Badge>
                      ))}
                    {analytics.sessionsByRole.every((r) => r.sessions === 0) && (
                      <span className="text-micro text-muted-foreground">Chưa có phiên</span>
                    )}
                  </div>
                </div>
                <div className="rounded-lg border bg-secondary/30 p-3">
                  <div className="text-micro text-muted-foreground">Kho tri thức theo loại</div>
                  <div className="mt-1 flex flex-wrap gap-1">
                    {analytics.documentsByCategory.map((c) => (
                      <Badge key={c.category} variant="secondary" className="text-[11px]">
                        {c.category}: {c.documents} ({c.chunks}c)
                      </Badge>
                    ))}
                  </div>
                </div>
              </div>

              {analytics.recentQuestions.length > 0 && (
                <div className="grid gap-1.5">
                  <div className="text-small font-semibold text-foreground">Câu hỏi người dùng gần đây</div>
                  <div className="grid gap-1.5 sm:grid-cols-2">
                    {analytics.recentQuestions.slice(0, 6).map((q, idx) => (
                      <div
                        key={`${q.sessionId}-${idx}`}
                        className="flex items-center justify-between gap-2 rounded-md border px-3 py-2 text-small"
                      >
                        <div className="min-w-0">
                          <div className="truncate font-medium text-foreground">{q.question}</div>
                          <div className="text-micro text-muted-foreground">
                            {q.role} · {q.citationCount} nguồn · {formatDateTime(q.createdAt)}
                          </div>
                        </div>
                        <Badge variant={q.grounded ? 'success' : 'secondary'}>
                          {q.grounded ? 'Có căn cứ' : 'No-info'}
                        </Badge>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </>
          )}

          {benchmark && (
            <div className="grid gap-2 border-t pt-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-2 text-small font-semibold">
                  <span>Kết quả kiểm tra chất lượng RAG &amp; Đề xuất Công ty:</span>
                  <Badge variant={benchmark.passedCount === benchmark.totalCount ? 'success' : 'destructive'}>
                    {benchmark.passedCount}/{benchmark.totalCount} đạt ({benchmark.passRatePercent}%)
                  </Badge>
                  <Badge variant="outline">
                    {benchmark.vectorBackend} · TB {benchmark.avgLatencyMs} ms
                  </Badge>
                </div>
                <span className="text-micro text-muted-foreground">{formatDateTime(benchmark.ranAtUtc)}</span>
              </div>
              <div className="grid gap-2 sm:grid-cols-2">
                {benchmark.cases.map((c) => (
                  <div key={c.name} className="rounded-lg border bg-secondary/20 p-3 text-small">
                    <div className="flex items-center justify-between gap-2">
                      <span className="flex items-center gap-1.5 font-semibold text-foreground">
                        {c.passed ? (
                          <CheckCircle2 className="size-4 shrink-0 text-emerald-600" />
                        ) : (
                          <ShieldAlert className="size-4 shrink-0 text-destructive" />
                        )}
                        {c.name}
                      </span>
                      <Badge variant="outline" className="tabular-nums text-[11px]">
                        {c.role} · {c.latencyMs}ms
                      </Badge>
                    </div>
                    <div className="mt-1 truncate text-micro text-muted-foreground">“{c.query}”</div>
                    <div className="mt-1 flex flex-wrap items-center justify-between gap-1 text-micro">
                      <span className="text-muted-foreground">{c.detail}</span>
                      {c.topScore != null && (
                        <Badge variant="secondary" className="tabular-nums text-[11px]">
                          score {c.topScore.toFixed(3)}
                        </Badge>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </Card>

      <Dialog open={!!editing} onOpenChange={(o) => !o && closeDialog()}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>{editing?.id ? 'Cập nhật tài liệu tri thức' : 'Thêm tài liệu tri thức mới'}</DialogTitle>
            <DialogDescription>
              Chatbot chỉ truy xuất từ tài liệu đang kích hoạt và khớp vai trò người hỏi. Lưu sẽ tự động lập chỉ mục lại.
            </DialogDescription>
          </DialogHeader>
          {editing && (
            <div className="grid gap-3">
              {!editing.id && (
                <div className="flex flex-wrap items-center gap-2 rounded-lg border border-dashed bg-secondary/30 p-3">
                  <input
                    ref={fileInputRef}
                    type="file"
                    accept={ACCEPTED_EXTENSIONS.join(',')}
                    className="hidden"
                    onChange={(e) => {
                      pickFile(e.target.files?.[0]);
                      e.target.value = '';
                    }}
                  />
                  <Button size="xs" variant="outline" type="button" onClick={() => fileInputRef.current?.click()}>
                    <Upload /> Chọn tệp
                  </Button>
                  {uploadFile ? (
                    <span className="flex min-w-0 items-center gap-1 text-small">
                      <FileText className="size-3.5 shrink-0 text-primary" />
                      <span className="truncate">{uploadFile.name}</span>
                      <span className="text-muted-foreground">({(uploadFile.size / 1024 / 1024).toFixed(2)} MB)</span>
                      <Button
                        size="icon-xs"
                        variant="ghost"
                        type="button"
                        onClick={() => setUploadFile(null)}
                        aria-label="Bỏ chọn tệp"
                      >
                        <X />
                      </Button>
                    </span>
                  ) : (
                    <span className="text-small text-muted-foreground">
                      Tải tệp .pdf, .docx, .md, .txt (≤ 20 MB) để hệ thống tự trích xuất nội dung, hoặc dán nội dung bên dưới.
                    </span>
                  )}
                </div>
              )}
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
                    disabled={!!uploadFile}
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
              {!uploadFile && (
                <Field label="Nội dung trích xuất (chunks)" htmlFor="kb-content" required>
                  <Textarea
                    id="kb-content"
                    className="min-h-32"
                    value={editing.content}
                    onChange={(e) => setEditing({ ...editing, content: e.target.value })}
                    placeholder="Dán nội dung quy chế / hướng dẫn để hệ thống lập chỉ mục vector..."
                  />
                </Field>
              )}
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
            <Button variant="outline" onClick={closeDialog} disabled={saving}>
              Hủy
            </Button>
            <Button onClick={() => void handleSave()} disabled={saving}>
              {saving && <Loader2 className="animate-spin" />}
              {uploadFile && !editing?.id ? 'Tải lên & lập chỉ mục' : 'Lưu tài liệu'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={!!ocrDoc} onOpenChange={(open) => !open && setOcrDoc(null)}>
        <DialogContent className="sm:max-w-2xl">
          <DialogHeader>
            <DialogTitle>Duyệt nội dung OCR · {ocrDoc?.title}</DialogTitle>
            <DialogDescription>
              Chỉnh sửa nếu cần rồi bấm Xác nhận để lập chỉ mục vào Qdrant (P1.3A).
            </DialogDescription>
          </DialogHeader>
          <Field label="Văn bản OCR / Markdown" htmlFor="kb-ocr-text" required>
            <Textarea
              id="kb-ocr-text"
              className="min-h-64 font-mono text-small"
              value={ocrText}
              onChange={(e) => setOcrText(e.target.value)}
              placeholder="Nội dung OCR sẽ hiển thị tại đây..."
            />
          </Field>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOcrDoc(null)} disabled={ocrBusy}>
              Đóng
            </Button>
            <Button onClick={() => void approveOcr()} disabled={ocrBusy || !ocrText.trim()}>
              {ocrBusy && <Loader2 className="animate-spin" />}
              Xác nhận & lập chỉ mục Qdrant
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
