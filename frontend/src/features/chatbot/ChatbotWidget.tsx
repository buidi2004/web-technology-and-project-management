import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import {
  ArrowDown,
  Bot,
  Check,
  ChevronDown,
  ChevronRight,
  ChevronUp,
  Copy,
  Database,
  FileText,
  Loader2,
  Maximize2,
  Minimize2,
  RefreshCw,
  RotateCcw,
  Send,
  Sparkles,
  User,
  X,
} from 'lucide-react';
import { useStore } from '@/data/store';
import type { KbVisibilityRole } from '@/data/types';
import { Button } from '@/components/ui/button';
import { api, ApiError, type ChatAnswerDto, type ChatCitationDto, type ChatSessionDto } from '@/lib/api';
import { kbRoleFromApi } from '@/lib/kb';

interface ChatMessage {
  id: string;
  sender: 'user' | 'assistant';
  content: string;
  citations?: ChatCitationDto[];
  createdAt: string;
  mode?: ChatAnswerDto['mode'];
  error?: boolean;
  retryQuery?: string;
}

interface InlineRenderContext {
  msgId: string;
  citations?: ChatCitationDto[];
  expandedCiteKey: string | null;
  onToggleCite: (key: string) => void;
}

const MAX_QUESTION_LENGTH = 1000;
const LONG_REPLY_THRESHOLD = 360;
const NETWORK_ERROR_MESSAGE = 'Không kết nối được máy chủ trợ lý ảo, vui lòng thử lại.';

const roleTitleMap: Record<KbVisibilityRole, string> = {
  public: 'Trợ lý công khai',
  student: 'Trợ lý Sinh viên',
  lecturer: 'Trợ lý Giảng viên',
  employer: 'Trợ lý Nhà tuyển dụng',
  admin: 'Trợ lý Giáo vụ',
};

const quickPromptsByRole: Record<KbVisibilityRole, string[]> = {
  public: [
    'Đề xuất công ty thực tập CNTT phù hợp?',
    'Điều kiện TTCS và TTTN là gì?',
    'Cách viết báo cáo thực tập nâng cao?',
  ],
  student: [
    'Đề xuất công ty thực tập phù hợp với tôi?',
    'Tôi có đủ điều kiện TTTN không?',
    'Cách viết báo cáo & bảo vệ phản biện điểm cao?',
  ],
  lecturer: [
    'Sinh viên nào đang chậm tiến độ?',
    'Công thức chấm điểm TTTN?',
    'Số lượng sinh viên tôi hướng dẫn?',
  ],
  employer: [
    'Hạn phản hồi Offer là bao lâu?',
    'Số tin đang tuyển và ứng viên?',
    'Cách mời Mentor đánh giá?',
  ],
  admin: [
    'Thống kê hồ sơ chờ duyệt?',
    'Quy trình cấp & thu hồi chứng nhận?',
    'Cách quản lý ví ISSUER_ROLE?',
  ],
};

function welcomeMessage(role: KbVisibilityRole): ChatMessage {
  return {
    id: `welcome-${Date.now()}`,
    sender: 'assistant',
    content: `Xin chào! Tôi là **${roleTitleMap[role]}** sử dụng kho tri thức RAG + Gemini. Bạn có thể hỏi về **đề xuất công ty & vị trí thực tập phù hợp**, quy chế thực tập, cách viết báo cáo nâng cao, xác minh Blockchain hoặc trạng thái hồ sơ trong phạm vi quyền của mình.`,
    createdAt: new Date().toISOString(),
  };
}

function errorMessage(err: unknown): string {
  if (err instanceof ApiError && err.status !== 0 && err.status < 500) {
    return `Xin lỗi, không thể xử lý câu hỏi: ${err.message}`;
  }
  return NETWORK_ERROR_MESSAGE;
}

function formatTime(iso: string): string {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return '';
  return d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
}

function citationLabel(c: ChatCitationDto): string {
  return `[${c.index}] ${c.title}${c.section ? ` – ${c.section}` : ''}`;
}

function isSafeLinkUrl(url: string): boolean {
  return (url.startsWith('/') && !url.startsWith('//')) || url.startsWith('https://');
}

function renderInline(text: string, ctx: InlineRenderContext | null): ReactNode {
  const pattern = ctx
    ? /(\[[^\]\n]+\]\((?:\/[^)\s]*|https:\/\/[^)\s]*)\)|\*\*[^*\n]+\*\*|\*[^*\n]+\*|`[^`\n]+`|\[\d{1,2}\])/g
    : /(\*\*[^*\n]+\*\*|`[^`\n]+`)/g;
  const parts = text.split(pattern);

  return parts.map((part, idx) => {
    if (ctx) {
      const linkMatch = part.match(/^\[([^\]\n]+)\]\(((?:\/[^)\s]*|https:\/\/[^)\s]*))\)$/);
      if (linkMatch && isSafeLinkUrl(linkMatch[2])) {
        const external = linkMatch[2].startsWith('https://');
        return (
          <a
            key={idx}
            href={linkMatch[2]}
            target={external ? '_blank' : undefined}
            rel={external ? 'noopener noreferrer' : undefined}
            className="font-medium text-primary underline underline-offset-2 hover:opacity-80"
          >
            {linkMatch[1]}
          </a>
        );
      }
    }
    if (part.startsWith('**') && part.endsWith('**') && part.length > 4) {
      return (
        <strong key={idx} className="font-semibold text-foreground">
          {part.slice(2, -2)}
        </strong>
      );
    }
    if (ctx && part.startsWith('*') && part.endsWith('*') && part.length > 2 && !part.startsWith('**')) {
      return (
        <em key={idx} className="italic">
          {part.slice(1, -1)}
        </em>
      );
    }
    if (part.startsWith('`') && part.endsWith('`') && part.length > 2) {
      return (
        <code
          key={idx}
          className="break-all rounded bg-black/8 px-1 py-0.5 font-mono text-[0.85em] dark:bg-white/12"
        >
          {part.slice(1, -1)}
        </code>
      );
    }
    if (ctx && /^\[\d{1,2}\]$/.test(part)) {
      const num = Number.parseInt(part.slice(1, -1), 10);
      const hasCitation = ctx.citations?.some((c) => c.index === num) ?? false;
      if (!hasCitation) {
        return (
          <span
            key={idx}
            className="mx-0.5 inline-flex items-center rounded bg-primary/10 px-1 py-px text-[11px] font-semibold text-primary align-baseline"
          >
            {part}
          </span>
        );
      }
      const citeKey = `${ctx.msgId}-${num}`;
      const active = ctx.expandedCiteKey === citeKey;
      return (
        <button
          key={idx}
          type="button"
          onClick={() => ctx.onToggleCite(citeKey)}
          aria-label={`Xem nguồn trích dẫn ${num}`}
          className={`mx-0.5 inline-flex cursor-pointer items-center rounded px-1 py-px text-[11px] font-semibold align-baseline transition-colors ${
            active
              ? 'bg-primary text-primary-foreground'
              : 'bg-primary/12 text-primary hover:bg-primary/22'
          }`}
        >
          {part}
        </button>
      );
    }
    return part;
  });
}

function renderMessageContent(content: string, ctx: InlineRenderContext | null): ReactNode {
  if (!ctx) {
    return <span className="whitespace-pre-line">{content}</span>;
  }

  const lines = content.replace(/\r/g, '').split('\n');
  const blocks: ReactNode[] = [];
  let idx = 0;

  while (idx < lines.length) {
    const rawLine = lines[idx];
    const trimmed = rawLine.trim();
    if (!trimmed) {
      idx++;
      continue;
    }

    // Horizontal rule (--- or ***)
    if (/^(?:-{3,}|\*{3,})$/.test(trimmed)) {
      blocks.push(<hr key={`hr-${idx}`} className="my-1.5 border-border/60" />);
      idx++;
      continue;
    }

    // Bullet list block (top-level • / - / * and indented sub-bullets)
    if (/^(?:•|-|\*)\s+/.test(trimmed)) {
      const items: { text: string; sub: boolean }[] = [];
      while (idx < lines.length && /^(?:•|-|\*)\s+/.test(lines[idx].trim())) {
        const line = lines[idx];
        const isSub = /^\s{2,}(?:•|-|\*)\s+/.test(line);
        items.push({
          text: line.trim().replace(/^(?:•|-|\*)\s+/, ''),
          sub: isSub,
        });
        idx++;
      }
      blocks.push(
        <ul key={`ul-${idx}`} className="space-y-1.5 pl-0.5">
          {items.map((item, j) => (
            <li key={j} className={`flex items-start gap-2 ${item.sub ? 'ml-4 text-[0.95em]' : ''}`}>
              <span
                className={`mt-[0.45rem] size-1.5 shrink-0 rounded-full ${
                  item.sub ? 'border border-primary/70 bg-transparent' : 'bg-primary/80'
                }`}
                aria-hidden="true"
              />
              <span className="min-w-0 flex-1">{renderInline(item.text, ctx)}</span>
            </li>
          ))}
        </ul>,
      );
      continue;
    }

    // Numbered list block: 1. , 2.
    if (/^\d+\.\s+/.test(trimmed)) {
      const items: { num: string; text: string }[] = [];
      while (idx < lines.length && /^\d+\.\s+/.test(lines[idx].trim())) {
        const match = lines[idx].trim().match(/^(\d+)\.\s+(.*)$/);
        if (match) items.push({ num: match[1], text: match[2] });
        idx++;
      }
      blocks.push(
        <ol key={`ol-${idx}`} className="space-y-1.5 pl-0.5">
          {items.map((item, j) => (
            <li key={j} className="flex items-start gap-2">
              <span className="min-w-[1.25rem] shrink-0 font-semibold tabular-nums text-primary">
                {item.num}.
              </span>
              <span className="min-w-0 flex-1">{renderInline(item.text, ctx)}</span>
            </li>
          ))}
        </ol>,
      );
      continue;
    }

    // Markdown heading (#, ##, ###)
    const headingMatch = trimmed.match(/^#{1,3}\s+(.*)$/);
    if (headingMatch) {
      blocks.push(
        <div key={`h-${idx}`} className="pt-0.5 font-semibold text-foreground">
          {renderInline(headingMatch[1], ctx)}
        </div>,
      );
      idx++;
      continue;
    }

    blocks.push(<p key={`p-${idx}`}>{renderInline(trimmed, ctx)}</p>);
    idx++;
  }

  return <div className="space-y-2 leading-relaxed">{blocks}</div>;
}

export function ChatbotWidget() {
  const { session } = useStore();
  const localRole: KbVisibilityRole = session?.role ?? 'public';
  const sessionKey = `${localRole}:${session?.userId ?? 'guest'}`;

  const [open, setOpen] = useState(false);
  const [expanded, setExpanded] = useState(false);
  const [input, setInput] = useState('');
  const [chatSession, setChatSession] = useState<ChatSessionDto | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>(() => [welcomeMessage(localRole)]);
  const [followUps, setFollowUps] = useState<string[]>([]);
  const [showFollowUps, setShowFollowUps] = useState(true);
  const [engineMeta, setEngineMeta] = useState<string>('');
  const [justReset, setJustReset] = useState(false);
  const [pending, setPending] = useState(false);
  const [connecting, setConnecting] = useState(false);
  const [copiedId, setCopiedId] = useState<string | null>(null);
  const [expandedCiteKey, setExpandedCiteKey] = useState<string | null>(null);
  const [showScrollDown, setShowScrollDown] = useState(false);

  const listRef = useRef<HTMLDivElement>(null);
  const inputRef = useRef<HTMLTextAreaElement>(null);
  const msgRefs = useRef<Map<string, HTMLDivElement>>(new Map());
  const chatKeyRef = useRef<string | null>(null);
  const creatingRef = useRef<Promise<ChatSessionDto | null> | null>(null);

  const role: KbVisibilityRole = chatSession ? kbRoleFromApi(chatSession.role) : localRole;

  const scrollToBottom = useCallback((instant = false) => {
    window.setTimeout(() => {
      listRef.current?.scrollTo({
        top: listRef.current.scrollHeight,
        behavior: instant ? 'auto' : 'smooth',
      });
    }, 45);
  }, []);

  const scrollToMessageStart = useCallback((id: string) => {
    window.setTimeout(() => {
      msgRefs.current.get(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }, 55);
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
              setShowFollowUps(true);
              setEngineMeta('');
              setExpandedCiteKey(null);
              setShowScrollDown(false);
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
              scrollToBottom(true);
              return latest;
            }
          }
          const created = await api.createChatSession();
          chatKeyRef.current = key;
          setChatSession(created);
          setFollowUps([]);
          setShowFollowUps(true);
          setEngineMeta('');
          setExpandedCiteKey(null);
          setShowScrollDown(false);
          setMessages([welcomeMessage(kbRoleFromApi(created.role))]);
          if (forceNew) {
            setJustReset(true);
            window.setTimeout(() => setJustReset(false), 1800);
          }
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

  // Focus input when dialog opens; close on Escape.
  useEffect(() => {
    if (!open) return;
    const focusTimer = window.setTimeout(() => inputRef.current?.focus(), 60);
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false);
    };
    window.addEventListener('keydown', onKeyDown);
    return () => {
      window.clearTimeout(focusTimer);
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [open]);

  // Auto-resize composer textarea.
  useEffect(() => {
    const el = inputRef.current;
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = `${Math.min(el.scrollHeight, 112)}px`;
  }, [input]);

  function handleListScroll() {
    const el = listRef.current;
    if (!el) return;
    const distanceFromBottom = el.scrollHeight - el.scrollTop - el.clientHeight;
    setShowScrollDown(distanceFromBottom > 120);
  }

  async function copyAnswer(msg: ChatMessage) {
    try {
      await navigator.clipboard.writeText(msg.content);
      setCopiedId(msg.id);
      window.setTimeout(() => {
        setCopiedId((cur) => (cur === msg.id ? null : cur));
      }, 1800);
    } catch {
      // Clipboard may be blocked in non-HTTPS contexts.
    }
  }

  function toggleCitation(citeKey: string) {
    setExpandedCiteKey((cur) => (cur === citeKey ? null : citeKey));
  }

  async function send(text?: string, opts?: { reuseLastUserBubble?: boolean }) {
    const q = (text ?? input).trim().slice(0, MAX_QUESTION_LENGTH);
    if (!q || pending) return;

    const tempId = `u-${Date.now()}`;
    let added = false;
    const addUserMessage = () => {
      if (added) return;
      added = true;
      if (opts?.reuseLastUserBubble) {
        setMessages((prev) => {
          const last = prev.at(-1);
          if (last?.sender === 'user' && last.content === q) return prev;
          return [...prev, { id: tempId, sender: 'user', content: q, createdAt: new Date().toISOString() }];
        });
      } else {
        setMessages((prev) => [
          ...prev,
          { id: tempId, sender: 'user', content: q, createdAt: new Date().toISOString() },
        ]);
      }
      scrollToBottom();
    };
    if (!text) setInput('');
    else window.setTimeout(() => inputRef.current?.focus(), 0);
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
        setMessages((prev) => [
          ...prev,
          { id: tempId, sender: 'user', content: q, createdAt: new Date().toISOString() },
        ]);
        result = await api.sendChatMessage(fresh.id, q);
      }

      const { question, answer, mode, followUpSuggestions, vectorBackend, latencyMs, fromCache, llmModel } = result;
      if (followUpSuggestions?.length) {
        setFollowUps(followUpSuggestions);
        setShowFollowUps(true);
      }
      if (mode === 'guard') {
        setEngineMeta('Bảo mật phân quyền');
      } else if (mode === 'llm' || (vectorBackend && vectorBackend !== 'none')) {
        const backendLabel =
          vectorBackend === 'qdrant'
            ? 'Qdrant HNSW'
            : vectorBackend === 'bm25-fallback'
              ? 'BM25 Fallback'
              : vectorBackend && vectorBackend !== 'none'
                ? 'Hybrid SQL'
                : '';
        const llmLabel = mode === 'llm' ? `Gemini (${llmModel ?? 'LLM'})` : mode === 'extractive' ? 'Extractive' : '';
        const latLabel = latencyMs != null && latencyMs > 0 ? (latencyMs < 1 ? '<1ms' : `${Math.round(latencyMs)}ms`) : '';
        const metaParts = [
          llmLabel,
          backendLabel,
          latLabel,
          fromCache ? 'cache' : '',
        ].filter(Boolean);
        setEngineMeta(metaParts.join(' · '));
      }
      setMessages((prev) => [
        ...prev.map((m) => (m.id === tempId ? { ...m, id: question.id, createdAt: question.createdAt } : m)),
        {
          id: answer.id,
          sender: 'assistant',
          content: answer.content,
          citations: answer.citations ?? [],
          createdAt: answer.createdAt,
          mode,
        },
      ]);

      if (answer.content.length > LONG_REPLY_THRESHOLD) {
        scrollToMessageStart(answer.id);
      } else {
        scrollToBottom();
      }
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
          retryQuery: q,
        },
      ]);
      scrollToBottom();
    } finally {
      setPending(false);
    }
  }

  function retryMessage(errorMsgId: string, query: string) {
    if (pending) return;
    setMessages((prev) => prev.filter((m) => m.id !== errorMsgId));
    void send(query, { reuseLastUserBubble: true });
  }

  const prompts = followUps.length
    ? followUps
    : chatSession?.suggestedQuestions?.length
      ? chatSession.suggestedQuestions
      : quickPromptsByRole[role];
  const busy = pending || connecting;
  const isFreshConversation = messages.length <= 1;

  return (
    <div className="fixed right-3 bottom-3 z-50 flex flex-col items-end gap-2.5 sm:right-4 sm:bottom-4">
      {open && (
        <div
          role="dialog"
          aria-label={roleTitleMap[role]}
          data-state="open"
          className={`anim-pop flex flex-col overflow-hidden rounded-2xl border border-border/80 bg-card shadow-2xl transition-[width,height] duration-200 max-sm:fixed max-sm:inset-3 max-sm:h-auto max-sm:w-auto ${
            expanded
              ? 'h-[min(45rem,calc(100dvh-6.5rem))] w-[min(42rem,calc(100vw-2rem))]'
              : 'h-[min(36rem,calc(100dvh-6.5rem))] w-[min(27rem,calc(100vw-1.5rem))]'
          }`}
        >
          {/* Header */}
          <div className="flex items-center justify-between gap-2 bg-gradient-to-r from-[#003a61] via-[#00568c] to-[#0b6ea8] px-4 py-3 text-white dark:from-[#0a2437] dark:to-[#134d8b]">
            <div className="flex min-w-0 items-center gap-2.5">
              <div className="relative flex size-9 shrink-0 items-center justify-center rounded-full bg-white/15 ring-1 ring-white/25">
                <Bot className="size-5" />
                <span
                  className="absolute right-0 bottom-0 size-2.5 rounded-full bg-emerald-400 ring-2 ring-[#003a61] dark:ring-[#0a2437]"
                  aria-hidden="true"
                />
              </div>
              <div className="min-w-0">
                <div className="truncate text-body font-semibold leading-tight">{roleTitleMap[role]}</div>
                <div className="truncate text-[11px] text-white/80">
                  {justReset ? 'Đã tạo phiên mới' : engineMeta || 'Gemini AI · Hybrid RAG (Qdrant + BM25)'}
                </div>
              </div>
            </div>
            <div className="flex shrink-0 items-center gap-1">
              <Button
                type="button"
                size="xs"
                variant="ghost"
                className="text-white hover:bg-white/15 hover:text-white"
                onClick={() => void startSession(true)}
                disabled={busy}
                aria-label="Bắt đầu phiên trò chuyện mới"
                title="Phiên trò chuyện mới"
              >
                <RotateCcw className="size-3.5" />
                <span className="hidden sm:inline">Phiên mới</span>
              </Button>
              <Button
                type="button"
                size="icon-sm"
                variant="ghost"
                className="hidden text-white hover:bg-white/15 hover:text-white sm:inline-flex"
                onClick={() => setExpanded((v) => !v)}
                aria-label={expanded ? 'Thu gọn khung trò chuyện' : 'Mở rộng khung trò chuyện'}
                title={expanded ? 'Thu gọn' : 'Mở rộng'}
              >
                {expanded ? <Minimize2 className="size-4" /> : <Maximize2 className="size-4" />}
              </Button>
              <Button
                type="button"
                size="icon-sm"
                variant="ghost"
                className="text-white hover:bg-white/15 hover:text-white"
                onClick={() => setOpen(false)}
                aria-label="Đóng trợ lý ảo"
                title="Đóng (Esc)"
              >
                <X className="size-4" />
              </Button>
            </div>
          </div>

          {/* Messages canvas */}
          <div className="relative flex-1 overflow-hidden bg-secondary/25">
            <div
              ref={listRef}
              onScroll={handleListScroll}
              role="log"
              aria-live="polite"
              className="h-full space-y-3.5 overflow-y-auto px-3.5 py-3.5"
            >
              {messages.map((m, idx) => {
                const isUser = m.sender === 'user';
                const isWelcome = idx === 0 && !isUser;
                const timeStr = formatTime(m.createdAt);
                const inlineCtx: InlineRenderContext | null = isUser
                  ? null
                  : {
                      msgId: m.id,
                      citations: m.citations,
                      expandedCiteKey,
                      onToggleCite: toggleCitation,
                    };

                return (
                  <div
                    key={m.id}
                    ref={(el) => {
                      if (el) msgRefs.current.set(m.id, el);
                      else msgRefs.current.delete(m.id);
                    }}
                    className={`flex items-start gap-2 ${isUser ? 'flex-row-reverse' : 'flex-row'}`}
                  >
                    <div
                      className={`mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-full border ${
                        isUser
                          ? 'border-primary bg-primary text-primary-foreground'
                          : 'border-border bg-card text-primary shadow-xs'
                      }`}
                      aria-hidden="true"
                    >
                      {isUser ? <User className="size-3.5" /> : <Bot className="size-3.5" />}
                    </div>

                    <div className={`flex min-w-0 max-w-[85%] flex-col gap-1.5 ${isUser ? 'items-end' : 'items-start'}`}>
                      <div
                        className={`max-w-full break-words [overflow-wrap:anywhere] rounded-2xl px-3.5 py-2.5 text-small ${
                          isUser
                            ? 'rounded-tr-sm bg-primary text-primary-foreground shadow-xs'
                            : m.error
                              ? 'rounded-tl-sm border border-destructive/40 bg-destructive/10 text-destructive'
                              : m.mode === 'guard'
                                ? 'rounded-tl-sm border border-amber-500/40 bg-amber-500/10 text-foreground'
                                : 'rounded-tl-sm border border-border/80 bg-card text-foreground shadow-xs'
                        }`}
                      >
                        {renderMessageContent(m.content, inlineCtx)}

                        {m.error && m.retryQuery && (
                          <div className="mt-2">
                            <Button
                              type="button"
                              size="xs"
                              variant="outline"
                              disabled={busy}
                              onClick={() => retryMessage(m.id, m.retryQuery!)}
                              className="h-7 border-destructive/40 text-destructive hover:bg-destructive/10"
                            >
                              <RefreshCw className="size-3" /> Thử lại
                            </Button>
                          </div>
                        )}
                      </div>

                      {/* Interactive citations */}
                      {m.citations && m.citations.length > 0 && (
                        <div className="flex w-full flex-col gap-1.5">
                          <div className="flex flex-wrap items-center gap-1">
                            {m.citations.map((c) => {
                              const citeKey = `${m.id}-${c.index}`;
                              const isSelected = expandedCiteKey === citeKey;
                              return (
                                <button
                                  key={citeKey}
                                  type="button"
                                  onClick={() => toggleCitation(citeKey)}
                                  className={`inline-flex max-w-full cursor-pointer items-center gap-1 rounded-full border px-2 py-0.5 text-[11px] font-medium transition-colors ${
                                    isSelected
                                      ? 'border-primary bg-primary/12 text-primary'
                                      : c.kind === 'data'
                                        ? 'border-emerald-600/30 bg-emerald-500/10 text-emerald-700 hover:border-emerald-600/60 dark:text-emerald-300'
                                        : 'border-border bg-card text-muted-foreground hover:border-primary/50 hover:text-foreground'
                                  }`}
                                  title={`${c.category}${c.score != null ? ` · độ khớp ${c.score.toFixed(2)}` : ''}`}
                                >
                                  {c.kind === 'data' ? (
                                    <Database className="size-3 shrink-0" />
                                  ) : (
                                    <FileText className="size-3 shrink-0" />
                                  )}
                                  <span className="truncate">{citationLabel(c)}</span>
                                </button>
                              );
                            })}
                          </div>

                          {m.citations.map((c) => {
                            const citeKey = `${m.id}-${c.index}`;
                            if (expandedCiteKey !== citeKey) return null;
                            return (
                              <div
                                key={`${citeKey}-detail`}
                                className="rounded-xl border border-primary/25 bg-card px-3 py-2 text-[11px] shadow-xs"
                              >
                                <div className="font-semibold text-foreground">
                                  [{c.index}] {c.title}
                                </div>
                                <div className="mt-0.5 flex flex-wrap gap-x-2 gap-y-0.5 text-muted-foreground">
                                  <span>Loại: {c.category}</span>
                                  {c.section && <span>· Mục: {c.section}</span>}
                                  {c.score != null && (
                                    <span>· Độ khớp: {(c.score * 100).toFixed(0)}% ({c.score.toFixed(2)})</span>
                                  )}
                                </div>
                              </div>
                            );
                          })}
                        </div>
                      )}

                      {/* Subtle footer: timestamp + copy */}
                      {!isWelcome && (
                        <div className="flex items-center gap-2 px-1 text-[10px] text-muted-foreground">
                          {timeStr && <span className="tabular-nums">{timeStr}</span>}
                          {!isUser && !m.error && (
                            <button
                              type="button"
                              onClick={() => void copyAnswer(m)}
                              className="inline-flex cursor-pointer items-center gap-1 rounded px-1 py-0.5 transition-colors hover:bg-secondary hover:text-foreground"
                              aria-label="Sao chép câu trả lời"
                            >
                              {copiedId === m.id ? (
                                <>
                                  <Check className="size-3 text-emerald-600" />
                                  <span className="text-emerald-600">Đã chép</span>
                                </>
                              ) : (
                                <>
                                  <Copy className="size-3" />
                                  <span>Sao chép</span>
                                </>
                              )}
                            </button>
                          )}
                        </div>
                      )}
                    </div>
                  </div>
                );
              })}

              {/* Fresh conversation starter cards */}
              {isFreshConversation && !pending && (
                <div className="ml-9 space-y-1.5 pt-1">
                  <div className="text-[11px] font-medium text-muted-foreground">Gợi ý câu hỏi nhanh:</div>
                  <div className="grid gap-1.5">
                    {prompts.map((prompt) => (
                      <button
                        key={prompt}
                        type="button"
                        disabled={busy}
                        onClick={() => void send(prompt)}
                        className="group flex cursor-pointer items-center justify-between gap-2 rounded-xl border border-border/80 bg-card px-3 py-2 text-left text-small text-foreground shadow-xs transition-all hover:border-primary/60 hover:bg-accent/50 disabled:pointer-events-none disabled:opacity-50"
                      >
                        <span className="line-clamp-2">{prompt}</span>
                        <ChevronRight className="size-3.5 shrink-0 text-muted-foreground transition-transform group-hover:translate-x-0.5 group-hover:text-primary" />
                      </button>
                    ))}
                  </div>
                </div>
              )}

              {/* Animated typing indicator */}
              {pending && (
                <div className="flex items-start gap-2">
                  <div
                    className="mt-0.5 flex size-7 shrink-0 items-center justify-center rounded-full border border-border bg-card text-primary shadow-xs"
                    aria-hidden="true"
                  >
                    <Bot className="size-3.5" />
                  </div>
                  <div className="flex items-center gap-2 rounded-2xl rounded-tl-sm border border-border/80 bg-card px-3.5 py-2.5 text-small text-muted-foreground shadow-xs">
                    <span className="flex items-center gap-1" aria-hidden="true">
                      <span className="size-1.5 animate-bounce rounded-full bg-primary motion-reduce:animate-none [animation-delay:-0.3s]" />
                      <span className="size-1.5 animate-bounce rounded-full bg-primary motion-reduce:animate-none [animation-delay:-0.15s]" />
                      <span className="size-1.5 animate-bounce rounded-full bg-primary motion-reduce:animate-none" />
                    </span>
                    <span>Đang tra cứu &amp; tổng hợp…</span>
                  </div>
                </div>
              )}
            </div>

            {showScrollDown && (
              <button
                type="button"
                onClick={() => scrollToBottom()}
                aria-label="Cuộn xuống tin nhắn mới nhất"
                className="absolute right-3 bottom-3 flex size-8 cursor-pointer items-center justify-center rounded-full border border-border bg-card/95 text-foreground shadow-md backdrop-blur transition-transform hover:scale-105 hover:border-primary hover:text-primary"
              >
                <ArrowDown className="size-4" />
              </button>
            )}
          </div>

          {/* Collapsible wrap follow-up rail after conversation starts */}
          {!isFreshConversation && prompts.length > 0 && (
            <div className="border-t bg-secondary/35 px-3 py-2">
              <div className="flex items-center justify-between gap-2">
                <span className="text-[11px] font-medium text-muted-foreground">Gợi ý tiếp</span>
                <button
                  type="button"
                  onClick={() => setShowFollowUps((v) => !v)}
                  className="inline-flex cursor-pointer items-center gap-0.5 text-[11px] text-muted-foreground hover:text-foreground"
                  aria-expanded={showFollowUps}
                >
                  {showFollowUps ? (
                    <>
                      <span>Ẩn</span>
                      <ChevronDown className="size-3" />
                    </>
                  ) : (
                    <>
                      <span>Hiện gợi ý</span>
                      <ChevronUp className="size-3" />
                    </>
                  )}
                </button>
              </div>
              {showFollowUps && (
                <div className="mt-1.5 flex flex-wrap gap-1.5">
                  {prompts.slice(0, 3).map((prompt) => (
                    <button
                      key={prompt}
                      type="button"
                      disabled={busy}
                      onClick={() => void send(prompt)}
                      className="max-w-full cursor-pointer rounded-full border border-border bg-card px-2.5 py-1 text-left text-micro text-muted-foreground transition-colors hover:border-primary hover:bg-accent/50 hover:text-primary disabled:pointer-events-none disabled:opacity-50"
                    >
                      <span className="line-clamp-1">{prompt}</span>
                    </button>
                  ))}
                </div>
              )}
            </div>
          )}

          {/* Multi-line Composer */}
          <form
            className="border-t bg-card px-3 py-2.5"
            onSubmit={(e) => {
              e.preventDefault();
              void send();
            }}
          >
            <div className="flex items-end gap-2 rounded-xl border border-input/70 bg-background px-2.5 py-1.5 transition-shadow focus-within:border-primary focus-within:ring-2 focus-within:ring-primary/20">
              <textarea
                ref={inputRef}
                rows={1}
                value={input}
                onChange={(e) => setInput(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
                    e.preventDefault();
                    void send();
                  }
                }}
                placeholder={connecting ? 'Đang kết nối trợ lý ảo…' : 'Đặt câu hỏi về thực tập, công ty, báo cáo...'}
                aria-label="Nhập câu hỏi cho trợ lý ảo"
                maxLength={MAX_QUESTION_LENGTH}
                disabled={connecting}
                className="max-h-28 min-h-[2rem] flex-1 resize-none bg-transparent py-1 text-small text-foreground outline-none placeholder:text-muted-foreground disabled:opacity-60"
              />
              <Button
                type="submit"
                size="icon-sm"
                disabled={!input.trim() || busy}
                aria-label="Gửi câu hỏi"
                className="mb-0.5 shrink-0 rounded-lg"
              >
                {pending ? <Loader2 className="size-4 animate-spin" /> : <Send className="size-4" />}
              </Button>
            </div>
            <div className="mt-1 flex items-center justify-between px-1 text-[10px] text-muted-foreground">
              <span>Enter để gửi · Shift+Enter xuống dòng</span>
              {input.length >= 700 && (
                <span className="tabular-nums">
                  {input.length}/{MAX_QUESTION_LENGTH}
                </span>
              )}
            </div>
          </form>
        </div>
      )}

      {/* Floating Launcher (hidden on mobile when dialog is open to prevent overlap) */}
      <Button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-label="Mở trợ lý ảo RAG"
        className={`${
          open ? 'hidden sm:inline-flex' : 'inline-flex'
        } h-12 gap-2 rounded-full bg-gradient-to-r from-[#003a61] via-[#00568c] to-[#0b6ea8] px-4 text-white shadow-lg transition-transform hover:scale-[1.03] hover:brightness-110`}
      >
        <span className="relative flex items-center justify-center">
          <Sparkles className="size-4" />
          <span
            className="absolute -top-0.5 -right-0.5 size-2 rounded-full bg-emerald-400 ring-2 ring-[#00568c]"
            aria-hidden="true"
          />
        </span>
        <span className="font-semibold">{open ? 'Đang mở trợ lý' : 'Trợ lý ảo'}</span>
      </Button>
    </div>
  );
}
