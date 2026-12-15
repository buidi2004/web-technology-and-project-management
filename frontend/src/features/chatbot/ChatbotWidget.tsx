import { useCallback, useEffect, useRef, useState } from 'react';
import { Bot, Database, FileText, Loader2, RotateCcw, Send, Sparkles, X } from 'lucide-react';
import { useStore } from '@/data/store';
import type { KbVisibilityRole } from '@/data/types';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { api, ApiError, type ChatCitationDto, type ChatSessionDto } from '@/lib/api';
import { kbRoleFromApi } from '@/lib/kb';

interface ChatMessage {
  id: string;
  sender: 'user' | 'assistant';
  content: string;
  citations?: ChatCitationDto[];
  createdAt: string;
  error?: boolean;
}

const MAX_QUESTION_LENGTH = 1000;
const NETWORK_ERROR_MESSAGE = 'Không kết nối được máy chủ trợ lý ảo, vui lòng thử lại.';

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

function welcomeMessage(role: KbVisibilityRole): ChatMessage {
  return {
    id: `welcome-${Date.now()}`,
    sender: 'assistant',
    content: `Xin chào! Tôi là ${roleTitleMap[role]} sử dụng kho tri thức RAG. Bạn có thể hỏi về quy chế thực tập, mốc thời gian, xác minh Blockchain hoặc trạng thái hồ sơ trong phạm vi quyền của mình.`,
    createdAt: new Date().toISOString(),
  };
}

function errorMessage(err: unknown): string {
  if (err instanceof ApiError && err.status !== 0 && err.status < 500) {
    return `Xin lỗi, không thể xử lý câu hỏi: ${err.message}`;
  }
  return NETWORK_ERROR_MESSAGE;
}

function citationLabel(c: ChatCitationDto): string {
  return `[${c.index}] ${c.title}${c.section ? ` – ${c.section}` : ''}`;
}

export function ChatbotWidget() {
  const { session } = useStore();
  const localRole: KbVisibilityRole = session?.role ?? 'public';
  const sessionKey = `${localRole}:${session?.userId ?? 'guest'}`;

  const [open, setOpen] = useState(false);
  const [input, setInput] = useState('');
  const [chatSession, setChatSession] = useState<ChatSessionDto | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>(() => [welcomeMessage(localRole)]);
  const [followUps, setFollowUps] = useState<string[]>([]);
  const [engineMeta, setEngineMeta] = useState<string>('');
  const [pending, setPending] = useState(false);
  const [connecting, setConnecting] = useState(false);

  const listRef = useRef<HTMLDivElement>(null);
  const chatKeyRef = useRef<string | null>(null);
  const creatingRef = useRef<Promise<ChatSessionDto | null> | null>(null);

  const role: KbVisibilityRole = chatSession ? kbRoleFromApi(chatSession.role) : localRole;

  const scrollToBottom = useCallback(() => {
    window.setTimeout(() => {
      listRef.current?.scrollTo({ top: listRef.current.scrollHeight, behavior: 'smooth' });
    }, 50);
  }, []);

  /** Create a fresh chat session on the server and reset the transcript (or resume latest for logged-in user). */
  const startSession = useCallback(
    async (forceNew = false): Promise<ChatSessionDto | null> => {
      if (creatingRef.current) return creatingRef.current;
      const key = sessionKey;
      const promise = (async () => {
        setConnecting(true);
        try {
          // Người dùng đã đăng nhập: khôi phục phiên gần nhất cùng vai trò + lịch sử tin nhắn (GET /chat/sessions + /messages).
          if (!forceNew && session) {
            const mine = await api.chatSessions().catch(() => []);
            const latest = mine.find((s) => kbRoleFromApi(s.role) === localRole);
            if (latest) {
              const history = await api.chatMessages(latest.id).catch(() => []);
              chatKeyRef.current = key;
              setChatSession(latest);
              setFollowUps([]);
              setEngineMeta('');
              setMessages([
                welcomeMessage(kbRoleFromApi(latest.role)),
                ...history.map((m) => ({
                  id: m.id,
                  sender: m.sender,
                  content: m.content,
                  citations: m.citations ?? [],
                  createdAt: m.createdAt,
                })),
              ]);
              scrollToBottom();
              return latest;
            }
          }
          const created = await api.createChatSession();
          chatKeyRef.current = key;
          setChatSession(created);
          setFollowUps([]);
          setEngineMeta('');
          setMessages([welcomeMessage(kbRoleFromApi(created.role))]);
          return created;
        } catch {
          chatKeyRef.current = null;
          setChatSession(null);
          return null;
        } finally {
          setConnecting(false);
          creatingRef.current = null;
        }
      })();
      creatingRef.current = promise;
      return promise;
    },
    [sessionKey, session, localRole, scrollToBottom],
  );

  // Create the session on first open; recreate when login/role changes.
  useEffect(() => {
    if (!open) return;
    if (chatKeyRef.current === sessionKey) return;
    void startSession();
  }, [open, sessionKey, startSession]);

  async function send(text?: string) {
    const q = (text ?? input).trim().slice(0, MAX_QUESTION_LENGTH);
    if (!q || pending) return;

    const tempId = `u-${Date.now()}`;
    let added = false;
    const addUserMessage = () => {
      added = true;
      setMessages((prev) => [...prev, { id: tempId, sender: 'user', content: q, createdAt: new Date().toISOString() }]);
      scrollToBottom();
    };
    if (!text) setInput('');
    setPending(true);

    try {
      // Resolve (or recreate) the session first: starting a session resets the transcript.
      let current = chatKeyRef.current === sessionKey ? chatSession : null;
      if (!current) current = await startSession();
      addUserMessage();
      if (!current) throw new Error('no-session');

      let result;
      try {
        result = await api.sendChatMessage(current.id, q);
      } catch (err) {
        // 409: guest session reused after login -> create a new session and retry once.
        if (!(err instanceof ApiError && err.status === 409)) throw err;
        const fresh = await startSession(true);
        if (!fresh) throw err;
        setMessages((prev) => [...prev, { id: tempId, sender: 'user', content: q, createdAt: new Date().toISOString() }]);
        result = await api.sendChatMessage(fresh.id, q);
      }

      const { question, answer, followUpSuggestions, vectorBackend, latencyMs, fromCache } = result;
      if (followUpSuggestions?.length) setFollowUps(followUpSuggestions);
      if (vectorBackend && vectorBackend !== 'none') {
        const label = vectorBackend === 'qdrant' ? 'Qdrant HNSW' : 'Hybrid SQL';
        setEngineMeta(`${label}${latencyMs != null ? ` · ${latencyMs}ms` : ''}${fromCache ? ' · cache' : ''}`);
      }
      setMessages((prev) => [
        ...prev.map((m) => (m.id === tempId ? { ...m, id: question.id, createdAt: question.createdAt } : m)),
        {
          id: answer.id,
          sender: 'assistant',
          content: answer.content,
          citations: answer.citations ?? [],
          createdAt: answer.createdAt,
        },
      ]);
    } catch (err) {
      if (!added) addUserMessage();
      setMessages((prev) => [
        ...prev,
        {
          id: `e-${Date.now()}`,
          sender: 'assistant',
          content: errorMessage(err),
          createdAt: new Date().toISOString(),
          error: true,
        },
      ]);
    } finally {
      setPending(false);
      scrollToBottom();
    }
  }

  const prompts = followUps.length
    ? followUps
    : chatSession?.suggestedQuestions?.length
      ? chatSession.suggestedQuestions
      : quickPromptsByRole[role];
  const busy = pending || connecting;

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
                <div className="truncate text-micro opacity-80">
                  {engineMeta ? `Hybrid RAG · ${engineMeta}` : 'Hybrid RAG · Qdrant Vector DB + BM25'}
                </div>
              </div>
            </div>
            <div className="flex shrink-0 items-center gap-1">
              <Button
                size="xs"
                variant="ghost"
                className="text-primary-foreground hover:bg-white/15"
                onClick={() => void startSession(true)}
                disabled={busy}
                aria-label="Bắt đầu phiên trò chuyện mới"
              >
                <RotateCcw className="size-3.5" /> Phiên mới
              </Button>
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
          </div>

          <div ref={listRef} className="flex-1 space-y-3 overflow-y-auto p-3" aria-live="polite">
            {messages.map((m) => (
              <div key={m.id} className={`flex flex-col gap-1 ${m.sender === 'user' ? 'items-end' : 'items-start'}`}>
                <div
                  className={`max-w-[88%] rounded-xl px-3 py-2 text-small whitespace-pre-line ${
                    m.sender === 'user'
                      ? 'bg-primary text-primary-foreground'
                      : m.error
                        ? 'border border-destructive/40 bg-destructive/10 text-destructive'
                        : 'border bg-secondary/50 text-foreground'
                  }`}
                >
                  {m.content}
                </div>
                {m.citations && m.citations.length > 0 && (
                  <div className="flex max-w-[88%] flex-wrap gap-1">
                    {m.citations.map((c) => (
                      <Badge
                        key={`${c.index}-${c.documentId ?? c.title}`}
                        variant="outline"
                        className="max-w-full text-[11px]"
                        title={`${c.category}${c.score != null ? ` · độ khớp ${c.score.toFixed(2)}` : ''}`}
                      >
                        {c.kind === 'data' ? <Database className="size-3" /> : <FileText className="size-3" />}
                        <span className="truncate">{citationLabel(c)}</span>
                      </Badge>
                    ))}
                  </div>
                )}
              </div>
            ))}
            {pending && (
              <div className="flex items-start">
                <div className="flex items-center gap-2 rounded-xl border bg-secondary/50 px-3 py-2 text-small text-muted-foreground">
                  <Loader2 className="size-3.5 animate-spin" /> Đang trả lời…
                </div>
              </div>
            )}
          </div>

          <div className="flex flex-wrap gap-1 border-t bg-secondary/30 px-3 py-2">
            {prompts.map((prompt) => (
              <button
                key={prompt}
                type="button"
                disabled={busy}
                onClick={() => void send(prompt)}
                className="rounded-full border bg-background px-2.5 py-1 text-micro text-muted-foreground transition-colors hover:border-primary hover:text-primary disabled:pointer-events-none disabled:opacity-50"
              >
                {prompt}
              </button>
            ))}
          </div>

          <form
            className="flex items-center gap-2 border-t bg-card p-2.5"
            onSubmit={(e) => {
              e.preventDefault();
              void send();
            }}
          >
            <Input
              value={input}
              onChange={(e) => setInput(e.target.value)}
              placeholder={connecting ? 'Đang kết nối trợ lý ảo…' : 'Đặt câu hỏi về thực tập...'}
              aria-label="Nhập câu hỏi cho trợ lý ảo"
              maxLength={MAX_QUESTION_LENGTH}
              disabled={busy}
            />
            <Button type="submit" size="icon-sm" disabled={!input.trim() || busy} aria-label="Gửi câu hỏi">
              {pending ? <Loader2 className="size-4 animate-spin" /> : <Send className="size-4" />}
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
