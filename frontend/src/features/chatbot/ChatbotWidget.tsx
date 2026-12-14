import { useMemo, useRef, useState } from 'react';
import { Bot, FileText, Send, Sparkles, X } from 'lucide-react';
import { useStore } from '@/data/store';
import type { KbDocument, KbVisibilityRole } from '@/data/types';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { formatDate, formatScore, internshipStatusLabels } from '@/lib/format';

interface ChatMessage {
  id: string;
  sender: 'user' | 'assistant';
  content: string;
  citations?: { title: string; category: string }[];
  createdAt: string;
}

const roleTitleMap: Record<KbVisibilityRole, string> = {
  public: 'Trợ lý công khai',
  student: 'Trợ lý Sinh viên',
  lecturer: 'Trợ lý Giảng viên',
  employer: 'Trợ lý Nhà tuyển dụng',
  admin: 'Trợ lý Giáo vụ',
};

const quickPromptsByRole: Record<KbVisibilityRole, string[]> = {
  public: ['Điều kiện TTCS và TTTN là gì?', 'Cách xác minh chứng nhận QR?', 'Đợt nào đang mở đăng ký?'],
  student: ['Tôi có đủ điều kiện TTTN không?', 'Trạng thái hồ sơ của tôi?', 'Hạn nộp nhật ký và báo cáo?'],
  lecturer: ['Sinh viên nào đang chậm tiến độ?', 'Công thức chấm điểm TTTN?', 'Số lượng sinh viên tôi hướng dẫn?'],
  employer: ['Hạn phản hồi Offer là bao lâu?', 'Số tin đang tuyển và ứng viên?', 'Cách mời Mentor đánh giá?'],
  admin: ['Thống kê hồ sơ chờ duyệt?', 'Quy trình cấp & thu hồi chứng nhận?', 'Cách quản lý ví ISSUER_ROLE?'],
};

function tokenize(text: string): string[] {
  return text
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .split(/[^a-z0-9]+/)
    .filter((w) => w.length >= 2);
}

function retrieveChunks(docs: KbDocument[], query: string, role: KbVisibilityRole): KbDocument[] {
  const tokens = tokenize(query);
  const allowed = docs.filter((d) => d.isActive && d.visibilityRoles.includes(role));
  return allowed
    .map((doc) => {
      const haystack = tokenize(`${doc.title} ${doc.summary} ${doc.content} ${doc.category}`);
      const score = tokens.reduce((acc, t) => acc + (haystack.includes(t) ? 1 : 0), 0);
      return { doc, score };
    })
    .filter((x) => x.score > 0)
    .sort((a, b) => b.score - a.score)
    .slice(0, 5)
    .map((x) => x.doc);
}

export function ChatbotWidget() {
  const { state, session, currentStudent } = useStore();
  const role: KbVisibilityRole = session?.role ?? 'public';
  const [open, setOpen] = useState(false);
  const [input, setInput] = useState('');
  const [messages, setMessages] = useState<ChatMessage[]>([
    {
      id: 'welcome',
      sender: 'assistant',
      content: `Xin chào! Tôi là ${roleTitleMap[role]} sử dụng kho tri thức RAG. Bạn có thể hỏi về quy chế thực tập, mốc thời gian, xác minh Blockchain hoặc trạng thái hồ sơ trong phạm vi quyền của mình.`,
      createdAt: new Date().toISOString(),
    },
  ]);
  const listRef = useRef<HTMLDivElement>(null);

  const visibleDocs = useMemo(
    () => state.kbDocuments.filter((d) => d.isActive && d.visibilityRoles.includes(role)),
    [state.kbDocuments, role],
  );

  function buildAnswer(question: string): { content: string; citations: { title: string; category: string }[] } {
    const qNorm = question.toLowerCase();

    // §16.4: Chặn hỏi dữ liệu cá nhân của người khác
    if (
      role === 'student' &&
      (qNorm.includes('sinh viên khác') || qNorm.includes('bạn khác') || qNorm.includes('điểm của bạn'))
    ) {
      return {
        content: 'Tôi không thể truy xuất điểm hoặc hồ sơ của sinh viên khác vì vi phạm phạm vi phân quyền dữ liệu cá nhân.',
        citations: [],
      };
    }

    // Truy vấn dữ liệu nghiệp vụ theo vai trò (§16.2)
    const bizLines: string[] = [];
    if (role === 'public' || qNorm.includes('đợt') || qNorm.includes('tin tuyển')) {
      const openPeriods = state.periods.filter((p) => p.status === 'open');
      if (qNorm.includes('đợt')) {
        bizLines.push(
          openPeriods.length
            ? `Hiện có ${openPeriods.length} đợt đang mở: ${openPeriods.map((p) => `${p.type} (${p.name}, hạn ${formatDate(p.registerEnd)})`).join('; ')}.`
            : 'Hiện chưa có đợt thực tập nào đang mở đăng ký.',
        );
      }
      if (qNorm.includes('tin')) {
        const openJobs = state.jobs.filter((j) => j.status === 'open').length;
        bizLines.push(`Hiện có ${openJobs} tin tuyển dụng thực tập đang mở trên cổng công khai.`);
      }
    }

    if (role === 'student' && currentStudent) {
      if (qNorm.includes('điều kiện') || qNorm.includes('tín chỉ') || qNorm.includes('tttn') || qNorm.includes('ttcs')) {
        bizLines.push(
          `Hồ sơ của bạn (${currentStudent.code}): đang có ${currentStudent.credits} tín chỉ, TTCS: ${currentStudent.passedTtcs ? 'Đã đạt' : 'Chưa đạt'}.`,
        );
      }
      if (qNorm.includes('hồ sơ') || qNorm.includes('trạng thái') || qNorm.includes('nhật ký') || qNorm.includes('điểm')) {
        const myIntern = state.internships.find((i) => i.studentId === currentStudent.id);
        if (myIntern) {
          const logCount = state.logs.filter((l) => l.internshipId === myIntern.id).length;
          bizLines.push(
            `Đăng ký hiện tại: ${myIntern.position || 'Thực tập'} — trạng thái "${internshipStatusLabels[myIntern.status]}", đã nộp ${logCount} tuần nhật ký${myIntern.published && myIntern.finalScore !== undefined ? `, điểm tổng kết: ${formatScore(myIntern.finalScore)}` : ''}.`,
          );
        } else {
          bizLines.push('Bạn chưa có hồ sơ thực tập nào trong đợt hiện tại.');
        }
      }
    }

    if (role === 'lecturer' && session) {
      const mine = state.internships.filter((i) => i.lecturerId === session.userId);
      const slow = mine.filter((i) => i.status === 'active' && state.logs.filter((l) => l.internshipId === i.id).length < 2);
      if (qNorm.includes('chậm') || qNorm.includes('hướng dẫn') || qNorm.includes('sinh viên')) {
        bizLines.push(
          `Bạn đang hướng dẫn ${mine.length} sinh viên${slow.length ? ` (trong đó ${slow.length} SV cần lưu ý tiến độ nhật ký)` : ''}.`,
        );
      }
    }

    if (role === 'employer' && session) {
      const myJobs = state.jobs.filter((j) => j.companyId === session.userId);
      const myApps = state.applications.filter((a) => myJobs.some((j) => j.id === a.jobPostId));
      if (qNorm.includes('tin') || qNorm.includes('ứng viên') || qNorm.includes('tuyển')) {
        bizLines.push(
          `Doanh nghiệp của bạn đang có ${myJobs.filter((j) => j.status === 'open').length} tin đang tuyển và ${myApps.length} hồ sơ ứng tuyển.`,
        );
      }
    }

    if (role === 'admin') {
      const pendingIntern = state.internships.filter((i) => i.status === 'pending' || i.status === 'waiting_assignment').length;
      const pendingCompany = state.companies.filter((c) => c.status === 'pending').length;
      if (qNorm.includes('thống kê') || qNorm.includes('chờ duyệt') || qNorm.includes('hồ sơ')) {
        bizLines.push(`Hiện có ${pendingIntern} hồ sơ thực tập chờ duyệt/phân công và ${pendingCompany} doanh nghiệp chờ xác thực.`);
      }
    }

    const matchedDocs = retrieveChunks(visibleDocs, question, role);
    if (matchedDocs.length === 0 && bizLines.length === 0) {
      return {
        content:
          'Không tìm thấy thông tin phù hợp trong kho tri thức quy chế hiện hành. Vui lòng liên hệ Giáo vụ Khoa CNTT để được giải đáp chính xác.',
        citations: [],
      };
    }

    const docParts = matchedDocs.slice(0, 2).map((d) => d.content);
    const combined = [...bizLines, ...docParts].join('\n\n');
    return {
      content: combined,
      citations: matchedDocs.slice(0, 3).map((d) => ({ title: d.title, category: d.category })),
    };
  }

  function send(text?: string) {
    const q = (text ?? input).trim();
    if (!q) return;
    const now = new Date().toISOString();
    const userMsg: ChatMessage = { id: `u-${Date.now()}`, sender: 'user', content: q, createdAt: now };
    const { content, citations } = buildAnswer(q);
    const botMsg: ChatMessage = {
      id: `a-${Date.now() + 1}`,
      sender: 'assistant',
      content,
      citations,
      createdAt: new Date().toISOString(),
    };
    setMessages((prev) => [...prev, userMsg, botMsg]);
    if (!text) setInput('');
    window.setTimeout(() => {
      listRef.current?.scrollTo({ top: listRef.current.scrollHeight, behavior: 'smooth' });
    }, 50);
  }

  return (
    <div className="fixed right-4 bottom-4 z-50 flex flex-col items-end gap-2">
      {open && (
        <div
          role="dialog"
          aria-label={roleTitleMap[role]}
          className="flex h-[32rem] w-[min(24rem,calc(100vw-2rem))] flex-col overflow-hidden rounded-2xl border bg-card shadow-2xl"
        >
          <div className="flex items-center justify-between gap-2 border-b bg-primary px-4 py-3 text-primary-foreground">
            <div className="flex items-center gap-2 min-w-0">
              <Bot className="size-5 shrink-0" />
              <div className="min-w-0">
                <div className="truncate text-body font-semibold">{roleTitleMap[role]}</div>
                <div className="truncate text-micro opacity-80">RAG Chatbot · {visibleDocs.length} tài liệu khả dụng</div>
              </div>
            </div>
            <Button
              size="icon-sm"
              variant="ghost"
              className="text-primary-foreground hover:bg-white/15"
              onClick={() => setOpen(false)}
              aria-label="Đóng trợ lý ảo"
            >
              <X className="size-4" />
            </Button>
          </div>

          <div ref={listRef} className="flex-1 space-y-3 overflow-y-auto p-3">
            {messages.map((m) => (
              <div key={m.id} className={`flex flex-col gap-1 ${m.sender === 'user' ? 'items-end' : 'items-start'}`}>
                <div
                  className={`max-w-[88%] rounded-xl px-3 py-2 text-small whitespace-pre-line ${
                    m.sender === 'user' ? 'bg-primary text-primary-foreground' : 'border bg-secondary/50 text-foreground'
                  }`}
                >
                  {m.content}
                </div>
                {m.citations && m.citations.length > 0 && (
                  <div className="flex max-w-[88%] flex-wrap gap-1">
                    {m.citations.map((c) => (
                      <Badge key={c.title} variant="outline" className="text-[11px]">
                        <FileText className="size-3" /> {c.title}
                      </Badge>
                    ))}
                  </div>
                )}
              </div>
            ))}
          </div>

          <div className="flex flex-wrap gap-1 border-t bg-secondary/30 px-3 py-2">
            {quickPromptsByRole[role].map((prompt) => (
              <button
                key={prompt}
                type="button"
                onClick={() => send(prompt)}
                className="rounded-full border bg-background px-2.5 py-1 text-micro text-muted-foreground transition-colors hover:border-primary hover:text-primary"
              >
                {prompt}
              </button>
            ))}
          </div>

          <form
            className="flex items-center gap-2 border-t bg-card p-2.5"
            onSubmit={(e) => {
              e.preventDefault();
              send();
            }}
          >
            <Input
              value={input}
              onChange={(e) => setInput(e.target.value)}
              placeholder="Đặt câu hỏi về thực tập..."
              aria-label="Nhập câu hỏi cho trợ lý ảo"
            />
            <Button type="submit" size="icon-sm" disabled={!input.trim()} aria-label="Gửi câu hỏi">
              <Send className="size-4" />
            </Button>
          </form>
        </div>
      )}

      <Button
        type="button"
        onClick={() => setOpen((v) => !v)}
        className="h-12 rounded-full px-4 shadow-lg"
        aria-label="Mở trợ lý ảo RAG"
      >
        <Sparkles className="size-4" />
        <span>Trợ lý ảo</span>
      </Button>
    </div>
  );
}
