import { useEffect, useMemo, useState, type ReactNode, type SyntheticEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  ArrowRight,
  CalendarClock,
  CalendarDays,
  Camera,
  Check,
  ChevronLeft,
  ChevronRight,
  Clock,
  ExternalLink,
  Link2,
  Newspaper,
  Printer,
  Search,
  UserRound,
  ZoomIn,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { EmptyState } from '@/components/ui/empty-state';
import { Input } from '@/components/ui/input';
import { TypeBadge } from '@/components/shared';
import { useStore } from '@/data/store';
import type { PortalNews } from '@/data/types';
import { daysLeft, formatDate, initials } from '@/lib/format';

const newsCategories = ['Tất cả', 'Tin tức', 'Thông báo', 'Sự kiện', 'Hội thảo'] as const;
const FALLBACK_DTHU_IMAGE = '/images/dthu/dthu-12.png';

function handleImgError(e: SyntheticEvent<HTMLImageElement>) {
  const img = e.currentTarget;
  if (img.dataset.fallbackApplied === '1') return;
  img.dataset.fallbackApplied = '1';
  img.src = FALLBACK_DTHU_IMAGE;
}

function isSafeImageSrc(url: string): boolean {
  return url.startsWith('/images/') || /^https?:\/\//i.test(url);
}

function renderInlineText(text: string): ReactNode {
  const tokenRegex = /\[([^\]]+)\]\((https?:\/\/[^\s)]+)\)|(https?:\/\/[^\s)>,.;!?]+)/g;
  const parts: ReactNode[] = [];
  let lastIndex = 0;
  let match: RegExpExecArray | null;
  while ((match = tokenRegex.exec(text)) !== null) {
    if (match.index > lastIndex) {
      parts.push(text.slice(lastIndex, match.index));
    }
    const label = match[1] ?? match[3];
    const href = match[2] ?? match[3];
    parts.push(
      <a
        key={`${match.index}-${href}`}
        href={href}
        target="_blank"
        rel="noopener noreferrer"
        className="inline-flex items-center gap-1 font-medium text-primary underline decoration-primary/40 underline-offset-2 hover:decoration-primary"
      >
        <span>{label}</span>
        <ExternalLink className="size-3 shrink-0" />
      </a>,
    );
    lastIndex = tokenRegex.lastIndex;
  }
  if (lastIndex === 0) return text;
  if (lastIndex < text.length) parts.push(text.slice(lastIndex));
  return parts;
}

function extractArticleImages(article: PortalNews): { url: string; caption: string }[] {
  const list: { url: string; caption: string }[] = [];
  const seen = new Set<string>();
  if (article.imageUrl && isSafeImageSrc(article.imageUrl)) {
    seen.add(article.imageUrl);
    list.push({ url: article.imageUrl, caption: article.title });
  }
  const imgLineRe = /^!\[([^\]]*)\]\(([^)]+)\)$/gm;
  let m: RegExpExecArray | null;
  while ((m = imgLineRe.exec(article.content)) !== null) {
    const caption = m[1].trim() || article.title;
    const url = m[2].trim();
    if (url && isSafeImageSrc(url) && !seen.has(url)) {
      seen.add(url);
      list.push({ url, caption });
    }
  }
  return list;
}

function estimateReadingMinutes(article: PortalNews): number {
  const words = `${article.summary} ${article.content}`.trim().split(/\s+/).filter(Boolean).length;
  return Math.max(1, Math.ceil(words / 180));
}

function categoryBadgeVariant(category: PortalNews['category']): 'warning' | 'info' | 'secondary' {
  if (category === 'Thông báo') return 'warning';
  if (category === 'Sự kiện' || category === 'Hội thảo') return 'secondary';
  return 'info';
}

function renderFormattedBody(content: string, onOpenImage?: (url: string) => void) {
  const blocks = content
    .replace(/\r\n/g, '\n')
    .split(/\n\s*\n/)
    .map((b) => b.trim())
    .filter(Boolean);

  if (blocks.length === 0) return null;

  return blocks.map((block, idx) => {
    const lines = block.split('\n').map((l) => l.trim()).filter(Boolean);
    if (lines.length === 1) {
      const imgMatch = /^!\[([^\]]*)\]\(([^)]+)\)$/.exec(lines[0]);
      if (imgMatch && isSafeImageSrc(imgMatch[2].trim())) {
        const caption = imgMatch[1].trim();
        const url = imgMatch[2].trim();
        return (
          <figure key={idx} className="m-0 my-1">
            <button
              type="button"
              onClick={() => onOpenImage?.(url)}
              className="group relative block w-full cursor-pointer overflow-hidden rounded-xl border bg-muted/40 p-0 text-left focus-visible:ring-2 focus-visible:ring-ring"
              aria-label={`Phóng to ảnh: ${caption || 'Hình ảnh bài viết'}`}
            >
              <img
                src={url}
                alt={caption || 'Hình ảnh hoạt động Trường Đại học Đồng Tháp'}
                loading="lazy"
                onError={handleImgError}
                className="max-h-[480px] w-full object-contain transition-transform duration-300 group-hover:scale-[1.01]"
              />
              <span className="pointer-events-none absolute right-2.5 bottom-2.5 inline-flex items-center gap-1 rounded-full bg-dthu-navy-dark/80 px-2.5 py-1 text-micro font-medium text-white opacity-90 shadow-xs backdrop-blur-xs transition-opacity group-hover:opacity-100">
                <ZoomIn className="size-3.5" /> Phóng to
              </span>
            </button>
            {caption && (
              <figcaption className="mt-2 text-center text-micro italic text-muted-foreground">
                {caption}
              </figcaption>
            )}
          </figure>
        );
      }
      if (/^#{1,3}\s+/.test(lines[0])) {
        return (
          <h2 key={idx} className="m-0 pt-2 text-title font-bold tracking-tight text-foreground">
            {lines[0].replace(/^#{1,3}\s+/, '')}
          </h2>
        );
      }
    }
    const isList = lines.length > 1 && lines.every((l) => /^[-•*]\s+/.test(l));
    if (isList) {
      return (
        <ul key={idx} className="m-0 grid list-disc gap-2 pl-5 text-[15px] leading-[1.8] text-foreground/90">
          {lines.map((l, i) => (
            <li key={i}>{renderInlineText(l.replace(/^[-•*]\s+/, ''))}</li>
          ))}
        </ul>
      );
    }
    return (
      <p key={idx} className="m-0 text-[15px] leading-[1.85] whitespace-pre-line text-foreground/90">
        {renderInlineText(block)}
      </p>
    );
  });
}

/**
 * Trang danh sách Tin tức (/tin-tuc) thiết kế theo bố cục báo chí Thế Giới Di Động:
 * - Thanh danh mục ngang + tìm kiếm
 * - Khối tiêu điểm 3 cột bất đối xứng (Bài chính lớn | 2 bài nổi bật phụ | Bảng xếp hạng Đọc nhiều)
 * - Luồng tin mới nhất 2 cột (Danh sách thẻ ngang 8 cột | Sidebar học vụ & thư viện ảnh 4 cột)
 */
export function NewsPage() {
  const { state, session } = useStore();
  const [category, setCategory] = useState<(typeof newsCategories)[number]>('Tất cả');
  const [q, setQ] = useState('');
  const [visibleCount, setVisibleCount] = useState(12);

  const publishedAll = useMemo(
    () =>
      state.news
        .filter((n) => n.isPublished)
        .sort((a, b) => b.publishedAt.localeCompare(a.publishedAt)),
    [state.news],
  );

  const items = useMemo(() => {
    const query = q.trim().toLowerCase();
    return publishedAll
      .filter((n) => category === 'Tất cả' || n.category === category)
      .filter(
        (n) =>
          !query ||
          n.title.toLowerCase().includes(query) ||
          n.summary.toLowerCase().includes(query) ||
          n.content.toLowerCase().includes(query),
      );
  }, [publishedAll, category, q]);

  const categoryCounts = useMemo(() => {
    const map: Record<string, number> = { 'Tất cả': publishedAll.length };
    for (const n of publishedAll) map[n.category] = (map[n.category] ?? 0) + 1;
    return map;
  }, [publishedAll]);

  const featuredSorted = useMemo(
    () => [...items].sort((a, b) => Number(b.isFeatured) - Number(a.isFeatured) || b.publishedAt.localeCompare(a.publishedAt)),
    [items],
  );

  const showTopGrid = !q.trim() && featuredSorted.length >= 2;
  const heroArticle = showTopGrid ? featuredSorted[0] : null;
  const secondaryArticles = showTopGrid ? featuredSorted.slice(1, 3) : [];
  const rankedArticles = publishedAll.slice(0, 5);
  const feedItems = showTopGrid && featuredSorted.length > 3 ? featuredSorted.slice(3) : items;

  const openPeriods = useMemo(() => state.periods.filter((p) => p.status === 'open').slice(0, 2), [state.periods]);
  const miniGallery = useMemo(
    () => state.gallery.filter((g) => g.isPublished).sort((a, b) => a.sortOrder - b.sortOrder).slice(0, 4),
    [state.gallery],
  );

  return (
    <div className="bg-secondary/25">
      {/* Thanh tiêu đề & bộ lọc danh mục ngang kiểu TGDD */}
      <div className="border-b bg-card">
        <div className="mx-auto w-full max-w-6xl px-4 pt-6 pb-4">
          <div className="flex flex-wrap items-end justify-between gap-4">
            <div>
              <div className="mb-1.5 flex items-center gap-1.5 text-micro text-muted-foreground">
                <Link to="/" className="text-muted-foreground no-underline hover:text-primary">
                  Trang chủ
                </Link>
                <ChevronRight className="size-3.5" />
                <span className="font-semibold text-foreground">Tin tức &amp; Sự kiện</span>
              </div>
              <h1 className="m-0 text-[clamp(1.5rem,2.6vw,2rem)] leading-tight font-extrabold tracking-tight text-foreground">
                Bản tin Thực tập &amp; Sự kiện Khoa
              </h1>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Thông báo học vụ, hội thảo doanh nghiệp và hướng dẫn thực tập — Trường Đại học Đồng Tháp.
              </p>
            </div>
            <div className="relative w-full sm:w-80">
              <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                value={q}
                onChange={(e) => {
                  setQ(e.target.value);
                  setVisibleCount(12);
                }}
                placeholder="Tìm kiếm bài viết, thông báo..."
                aria-label="Tìm kiếm tin tức"
                className="pl-9"
              />
            </div>
          </div>

          <div className="mt-5 flex items-center gap-1.5 overflow-x-auto pb-1" role="tablist" aria-label="Danh mục tin tức">
            {newsCategories.map((cat) => {
              const active = category === cat;
              const count = categoryCounts[cat] ?? 0;
              return (
                <button
                  key={cat}
                  type="button"
                  role="tab"
                  aria-selected={active}
                  onClick={() => {
                    setCategory(cat);
                    setVisibleCount(12);
                  }}
                  className={`inline-flex flex-none cursor-pointer items-center gap-1.5 rounded-full border px-3.5 py-1.5 text-small font-semibold transition-colors ${
                    active
                      ? 'border-dthu-navy bg-dthu-navy text-white'
                      : 'border-border bg-background text-muted-foreground hover:border-primary/40 hover:text-foreground'
                  }`}
                >
                  <span>{cat}</span>
                  <span
                    className={`rounded-full px-1.5 py-0.2 text-micro tabular-nums ${
                      active ? 'bg-white/20 text-white' : 'bg-secondary text-muted-foreground'
                    }`}
                  >
                    {count}
                  </span>
                </button>
              );
            })}
          </div>
        </div>
      </div>

      <div className="mx-auto w-full max-w-6xl px-4 py-8">
        {items.length === 0 ? (
          <Card>
            <EmptyState
              icon={<Newspaper />}
              title="Chưa có bài viết phù hợp"
              description="Thử chọn danh mục khác hoặc nhập từ khóa ngắn hơn."
              action={
                <Button
                  size="sm"
                  variant="outline"
                  onClick={() => {
                    setCategory('Tất cả');
                    setQ('');
                  }}
                >
                  Xem tất cả bài viết
                </Button>
              }
            />
          </Card>
        ) : (
          <div className="grid gap-8">
            {/* KHỐI 1: Tin nổi bật 3 cột kiểu TGDD (6 / 3 / 3) */}
            {showTopGrid && heroArticle && (
              <section aria-label="Tin nổi bật" className="grid gap-4 lg:grid-cols-12">
                {/* Cột trái (6): Bài tiêu điểm lớn */}
                <Link
                  to={`/tin-tuc/${heroArticle.id}`}
                  className="group flex flex-col overflow-hidden rounded-2xl border bg-card text-foreground no-underline transition-all hover:border-primary/40 hover:shadow-md lg:col-span-6"
                >
                  {heroArticle.imageUrl && (
                    <div className="relative aspect-[16/10] w-full overflow-hidden bg-muted">
                      <img
                        src={heroArticle.imageUrl}
                        alt={heroArticle.title}
                        onError={handleImgError}
                        className="size-full object-cover transition-transform duration-500 group-hover:scale-105"
                      />
                      <div className="absolute top-3 left-3 flex items-center gap-1.5">
                        <Badge variant={categoryBadgeVariant(heroArticle.category)}>{heroArticle.category}</Badge>
                        {heroArticle.isFeatured && (
                          <Badge className="border-0 bg-dthu-navy-dark/85 text-dthu-gold">Tiêu điểm</Badge>
                        )}
                      </div>
                    </div>
                  )}
                  <div className="flex flex-1 flex-col gap-2.5 p-5">
                    <div className="flex flex-wrap items-center gap-2 text-micro text-muted-foreground">
                      <span className="inline-flex items-center gap-1">
                        <CalendarDays className="size-3.5 text-primary" /> {formatDate(heroArticle.publishedAt)}
                      </span>
                      <span>·</span>
                      <span>{heroArticle.authorName}</span>
                      <span>·</span>
                      <span className="inline-flex items-center gap-1">
                        <Clock className="size-3" /> {estimateReadingMinutes(heroArticle)} phút đọc
                      </span>
                    </div>
                    <h2 className="m-0 text-[1.3rem] leading-snug font-extrabold tracking-tight text-foreground transition-colors group-hover:text-primary">
                      {heroArticle.title}
                    </h2>
                    <p className="m-0 line-clamp-3 flex-1 text-body leading-relaxed text-muted-foreground">
                      {heroArticle.summary}
                    </p>
                    <span className="inline-flex items-center gap-1 pt-1 text-small font-semibold text-primary">
                      Đọc chi tiết <ArrowRight className="size-3.5 transition-transform group-hover:translate-x-0.5" />
                    </span>
                  </div>
                </Link>

                {/* Cột giữa (3): 2 bài nổi bật phụ */}
                <div className="grid gap-4 sm:grid-cols-2 lg:col-span-3 lg:grid-cols-1">
                  {secondaryArticles.map((art) => (
                    <Link
                      key={art.id}
                      to={`/tin-tuc/${art.id}`}
                      className="group flex flex-col overflow-hidden rounded-2xl border bg-card text-foreground no-underline transition-all hover:border-primary/40 hover:shadow-sm"
                    >
                      {art.imageUrl && (
                        <div className="aspect-[16/10] w-full overflow-hidden bg-muted">
                          <img
                            src={art.imageUrl}
                            alt={art.title}
                            onError={handleImgError}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />
                        </div>
                      )}
                      <div className="flex flex-1 flex-col justify-between gap-2 p-3.5">
                        <div className="flex items-center justify-between gap-2">
                          <Badge variant={categoryBadgeVariant(art.category)}>{art.category}</Badge>
                          <span className="text-micro text-muted-foreground">{formatDate(art.publishedAt)}</span>
                        </div>
                        <h3 className="m-0 line-clamp-3 text-body leading-snug font-bold text-foreground transition-colors group-hover:text-primary">
                          {art.title}
                        </h3>
                      </div>
                    </Link>
                  ))}
                </div>

                {/* Cột phải (3): Bảng xếp hạng Đọc nhiều kiểu TGDD */}
                <Card className="flex flex-col lg:col-span-3">
                  <CardHeader className="border-b pb-3">
                    <CardTitle className="flex items-center gap-2 text-body font-bold uppercase tracking-wide text-dthu-navy">
                      <span className="inline-block h-4 w-1 rounded-full bg-dthu-navy" />
                      Xem nhiều nhất
                    </CardTitle>
                  </CardHeader>
                  <CardContent className="flex-1 divide-y divide-border/70 p-0">
                    {rankedArticles.map((art, idx) => (
                      <Link
                        key={art.id}
                        to={`/tin-tuc/${art.id}`}
                        className="group flex items-start gap-3 px-4 py-3.5 text-foreground no-underline transition-colors hover:bg-secondary/50"
                      >
                        <span
                          className={`grid size-7 flex-none place-items-center rounded-lg font-mono text-small font-extrabold ${
                            idx === 0
                              ? 'bg-dthu-navy text-white'
                              : idx === 1
                                ? 'bg-primary/15 text-primary'
                                : 'bg-secondary text-muted-foreground'
                          }`}
                        >
                          {idx + 1}
                        </span>
                        <div className="min-w-0 flex-1">
                          <div className="line-clamp-2 text-small leading-snug font-semibold text-foreground transition-colors group-hover:text-primary">
                            {art.title}
                          </div>
                          <div className="mt-1 flex items-center gap-1.5 text-micro text-muted-foreground">
                            <span>{art.category}</span>
                            <span>·</span>
                            <span>{formatDate(art.publishedAt)}</span>
                          </div>
                        </div>
                      </Link>
                    ))}
                  </CardContent>
                </Card>
              </section>
            )}

            {/* KHỐI 2: Tin mới nhất 2 cột (8 cột danh sách ngang | 4 cột sidebar) */}
            <section className="grid items-start gap-6 lg:grid-cols-12">
              <div className="min-w-0 lg:col-span-8">
                <div className="mb-4 flex items-center justify-between border-b pb-2.5">
                  <h2 className="m-0 flex items-center gap-2 text-title font-bold tracking-tight text-foreground">
                    <span className="inline-block h-5 w-1 rounded-full bg-dthu-navy" />
                    {category === 'Tất cả' ? 'Tất cả tin tức mới nhất' : `Chuyên mục: ${category}`}
                  </h2>
                  <span className="text-micro font-medium text-muted-foreground">{items.length} bài viết</span>
                </div>

                <div className="divide-y divide-border rounded-2xl border bg-card">
                  {feedItems.slice(0, visibleCount).map((item) => (
                    <Link
                      key={item.id}
                      to={`/tin-tuc/${item.id}`}
                      className="group flex flex-col gap-4 p-4 text-foreground no-underline transition-colors hover:bg-secondary/35 sm:flex-row sm:p-5"
                    >
                      {item.imageUrl && (
                        <div className="aspect-[16/10] w-full flex-none overflow-hidden rounded-xl bg-muted sm:w-60">
                          <img
                            src={item.imageUrl}
                            alt={item.title}
                            loading="lazy"
                            onError={handleImgError}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />
                        </div>
                      )}
                      <div className="flex min-w-0 flex-1 flex-col justify-between gap-2">
                        <div className="grid gap-1.5">
                          <div className="flex flex-wrap items-center gap-2">
                            <Badge variant={categoryBadgeVariant(item.category)}>{item.category}</Badge>
                            <span className="text-micro text-muted-foreground">{formatDate(item.publishedAt)}</span>
                            <span className="text-micro text-muted-foreground">
                              · {estimateReadingMinutes(item)} phút đọc
                            </span>
                          </div>
                          <h3 className="m-0 line-clamp-2 text-emph leading-snug font-bold text-foreground transition-colors group-hover:text-primary">
                            {item.title}
                          </h3>
                          <p className="m-0 line-clamp-2 text-small leading-relaxed text-muted-foreground">
                            {item.summary}
                          </p>
                        </div>
                        <div className="flex items-center justify-between gap-2 pt-1 text-micro text-muted-foreground">
                          <span className="inline-flex items-center gap-1.5">
                            <UserRound className="size-3.5 text-primary" /> {item.authorName}
                          </span>
                          <span className="inline-flex items-center gap-1 font-semibold text-primary">
                            Xem chi tiết <ArrowRight className="size-3.5 transition-transform group-hover:translate-x-0.5" />
                          </span>
                        </div>
                      </div>
                    </Link>
                  ))}
                </div>

                {feedItems.length > visibleCount && (
                  <div className="mt-4 flex flex-wrap items-center justify-center gap-2">
                    <Button
                      variant="outline"
                      onClick={() => setVisibleCount((prev) => prev + 12)}
                    >
                      Xem thêm bài viết (còn {feedItems.length - visibleCount} bài)
                    </Button>
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => setVisibleCount(feedItems.length)}
                    >
                      Hiện tất cả ({feedItems.length})
                    </Button>
                  </div>
                )}
              </div>

              {/* Sidebar phải 4 cột */}
              <aside className="grid min-w-0 gap-4 lg:sticky lg:top-20 lg:col-span-4">
                {openPeriods.length > 0 && (
                  <Card className="overflow-hidden">
                    <div className="h-1 w-full bg-dthu-navy" />
                    <CardHeader className="pb-2">
                      <CardTitle className="flex items-center gap-2 text-body font-bold">
                        <CalendarClock className="size-4 text-primary" /> Đợt thực tập đang mở
                      </CardTitle>
                    </CardHeader>
                    <CardContent className="grid gap-3">
                      {openPeriods.map((p) => (
                        <div key={p.id} className="grid gap-1.5 rounded-lg border bg-secondary/40 p-3">
                          <div className="flex items-center justify-between gap-2">
                            <TypeBadge type={p.type} />
                            <Badge variant={daysLeft(p.registerEnd) <= 10 ? 'warning' : 'secondary'}>
                              Còn {Math.max(0, daysLeft(p.registerEnd))} ngày
                            </Badge>
                          </div>
                          <div className="text-small font-bold text-foreground">{p.name}</div>
                          <div className="text-micro text-muted-foreground">
                            Hạn ĐK: {formatDate(p.registerEnd)} · ≥ {p.minCredits} TC
                          </div>
                        </div>
                      ))}
                      <Button size="sm" className="w-full" asChild>
                        <Link to={session ? '/app/dang-ky' : '/dang-nhap'}>
                          Đăng ký thực tập ngay <ArrowRight />
                        </Link>
                      </Button>
                    </CardContent>
                  </Card>
                )}

                {miniGallery.length > 0 && (
                  <Card>
                    <CardHeader className="flex-row items-center justify-between pb-3">
                      <CardTitle className="flex items-center gap-2 text-body font-bold">
                        <Camera className="size-4 text-primary" /> Hình ảnh hoạt động
                      </CardTitle>
                      <Link to="/thu-vien-anh" className="text-micro font-semibold text-primary no-underline hover:underline">
                        Xem tất cả
                      </Link>
                    </CardHeader>
                    <CardContent className="grid grid-cols-2 gap-2">
                      {miniGallery.map((g) => (
                        <Link
                          key={g.id}
                          to="/thu-vien-anh"
                          className="group relative aspect-[4/3] overflow-hidden rounded-lg bg-muted"
                        >
                          <img
                            src={g.imageUrl}
                            alt={g.title}
                            loading="lazy"
                            onError={handleImgError}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />
                        </Link>
                      ))}
                    </CardContent>
                  </Card>
                )}
              </aside>
            </section>
          </div>
        )}
      </div>
    </div>
  );
}

/**
 * Trang Chi tiết Tin tức (/tin-tuc/:id) theo bố cục báo chí Thế Giới Di Động:
 * Breadcrumb -> Cột bài viết 8 cột (H1, tác giả/ngày/sao chép link, Sapo, ảnh bìa, nội dung, Tin liên quan)
 * + Sidebar sticky 4 cột (Tin mới nhất đánh số, Đợt thực tập đang mở).
 */
export function NewsDetailPage() {
  const { id } = useParams();
  const { state, session, notify } = useStore();
  const [copied, setCopied] = useState(false);
  const [lightboxState, setLightboxState] = useState<{ articleId: string | undefined; index: number } | null>(null);
  const lightboxIndex = lightboxState && lightboxState.articleId === id ? lightboxState.index : null;
  const setLightboxIndex = (next: number | null | ((prev: number | null) => number | null)) => {
    setLightboxState((prevState) => {
      const current = prevState && prevState.articleId === id ? prevState.index : null;
      const resolved = typeof next === 'function' ? next(current) : next;
      return resolved === null ? null : { articleId: id, index: resolved };
    });
  };

  useEffect(() => {
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }, [id]);

  const published = useMemo(
    () => state.news.filter((n) => n.isPublished).sort((a, b) => b.publishedAt.localeCompare(a.publishedAt)),
    [state.news],
  );

  const article = useMemo(
    () => state.news.find((n) => n.id === id) ?? null,
    [state.news, id],
  );

  const articleImages = useMemo(
    () => (article ? extractArticleImages(article) : []),
    [article],
  );

  useEffect(() => {
    if (lightboxIndex === null || articleImages.length <= 1) return;
    function onKeyDown(e: KeyboardEvent) {
      if (e.key === 'ArrowLeft') {
        setLightboxState((prevState) => {
          const cur = prevState && prevState.articleId === id ? prevState.index : 0;
          return { articleId: id, index: (cur - 1 + articleImages.length) % articleImages.length };
        });
      } else if (e.key === 'ArrowRight') {
        setLightboxState((prevState) => {
          const cur = prevState && prevState.articleId === id ? prevState.index : 0;
          return { articleId: id, index: (cur + 1) % articleImages.length };
        });
      }
    }
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [lightboxIndex, articleImages.length, id]);

  const related = useMemo(() => {
    if (!article) return [];
    const sameCat = published.filter((n) => n.id !== article.id && n.category === article.category);
    const others = published.filter((n) => n.id !== article.id && n.category !== article.category);
    return [...sameCat, ...others].slice(0, 3);
  }, [article, published]);

  const latestList = useMemo(
    () => published.filter((n) => n.id !== id).slice(0, 5),
    [published, id],
  );

  const openPeriods = useMemo(() => state.periods.filter((p) => p.status === 'open').slice(0, 2), [state.periods]);

  async function copyLink() {
    try {
      await navigator.clipboard.writeText(window.location.href);
      setCopied(true);
      notify('Đã sao chép đường dẫn bài viết.', 'success');
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      notify('Không thể sao chép đường dẫn.', 'warning');
    }
  }

  if (!article && state.news.length === 0) {
    return (
      <div className="mx-auto w-full max-w-6xl px-4 py-12">
        <div className="grid gap-6 lg:grid-cols-12">
          <div className="grid gap-4 lg:col-span-8">
            <div className="h-6 w-48 animate-pulse rounded bg-muted" />
            <div className="h-10 w-full animate-pulse rounded bg-muted" />
            <div className="aspect-[16/9] w-full animate-pulse rounded-2xl bg-muted" />
            <div className="h-28 w-full animate-pulse rounded bg-muted" />
          </div>
          <div className="hidden lg:col-span-4 lg:block">
            <div className="h-72 w-full animate-pulse rounded-2xl bg-muted" />
          </div>
        </div>
      </div>
    );
  }

  if (!article) {
    return (
      <div className="mx-auto w-full max-w-4xl px-4 py-14">
        <Card>
          <EmptyState
            icon={<Newspaper />}
            title="Không tìm thấy bài viết"
            description="Bài viết có thể đã bị gỡ hoặc đường dẫn không chính xác."
            action={
              <Button asChild>
                <Link to="/tin-tuc">
                  <ArrowLeft /> Quay lại trang Tin tức
                </Link>
              </Button>
            }
          />
        </Card>
      </div>
    );
  }

  const readMins = estimateReadingMinutes(article);

  return (
    <div className="bg-secondary/20 pb-14">
      {/* Breadcrumb bar */}
      <div className="border-b bg-card">
        <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center gap-1.5 px-4 py-3 text-micro text-muted-foreground">
          <Link to="/" className="text-muted-foreground no-underline hover:text-primary">
            Trang chủ
          </Link>
          <ChevronRight className="size-3.5" />
          <Link to="/tin-tuc" className="text-muted-foreground no-underline hover:text-primary">
            Tin tức
          </Link>
          <ChevronRight className="size-3.5" />
          <span className="font-medium text-primary">{article.category}</span>
          <ChevronRight className="size-3.5" />
          <span className="line-clamp-1 max-w-xs text-foreground sm:max-w-md">{article.title}</span>
        </div>
      </div>

      <div className="mx-auto w-full max-w-6xl px-4 pt-7">
        <div className="grid items-start gap-8 lg:grid-cols-12">
          {/* Cột trái 8 cột: Nội dung bài viết chuẩn báo chí */}
          <article className="min-w-0 lg:col-span-8">
            <div className="rounded-2xl border bg-card p-5 sm:p-8">
              <div className="mb-3 flex flex-wrap items-center gap-2">
                <Badge variant={categoryBadgeVariant(article.category)}>{article.category}</Badge>
                {article.isFeatured && (
                  <Badge className="border-0 bg-dthu-navy text-dthu-gold">Tiêu điểm</Badge>
                )}
              </div>

              <h1 className="m-0 text-[clamp(1.45rem,2.7vw,2.05rem)] leading-[1.25] font-extrabold tracking-tight text-foreground">
                {article.title}
              </h1>

              {/* Thanh tác giả, thời gian & chia sẻ kiểu TGDD */}
              <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-y py-3">
                <div className="flex items-center gap-2.5">
                  <span className="grid size-9 place-items-center rounded-full bg-accent text-small font-bold text-primary">
                    {initials(article.authorName)}
                  </span>
                  <div className="leading-tight">
                    <div className="text-small font-bold text-foreground">{article.authorName}</div>
                    <div className="mt-0.5 flex flex-wrap items-center gap-1.5 text-micro text-muted-foreground">
                      <span className="inline-flex items-center gap-1">
                        <CalendarDays className="size-3" /> {formatDate(article.publishedAt)}
                      </span>
                      <span>·</span>
                      <span className="inline-flex items-center gap-1">
                        <Clock className="size-3" /> {readMins} phút đọc
                      </span>
                    </div>
                  </div>
                </div>
                <div className="flex items-center gap-1.5">
                  {articleImages.length > 1 && (
                    <Button size="xs" variant="ghost" onClick={() => setLightboxIndex(0)}>
                      <Camera className="text-primary" /> {articleImages.length} ảnh
                    </Button>
                  )}
                  <Button size="xs" variant="outline" onClick={() => void copyLink()}>
                    {copied ? <Check className="text-success" /> : <Link2 />}
                    {copied ? 'Đã sao chép' : 'Sao chép link'}
                  </Button>
                  <Button size="xs" variant="ghost" onClick={() => window.print()} aria-label="In bài viết">
                    <Printer /> In
                  </Button>
                </div>
              </div>

              {/* Sapo (đoạn dẫn nhập) */}
              {article.summary && (
                <p className="m-0 mt-5 rounded-r-xl border-l-3 border-dthu-navy bg-secondary/45 px-4 py-3 text-emph leading-relaxed font-semibold text-foreground">
                  {article.summary}
                </p>
              )}

              {/* Ảnh bìa bài viết */}
              {article.imageUrl && (
                <figure className="m-0 mt-6">
                  <button
                    type="button"
                    onClick={() => setLightboxIndex(0)}
                    className="group relative block w-full cursor-pointer overflow-hidden rounded-xl border bg-muted p-0 text-left focus-visible:ring-2 focus-visible:ring-ring"
                    aria-label="Xem ảnh bìa kích thước lớn"
                  >
                    <img
                      src={article.imageUrl}
                      alt={article.title}
                      onError={handleImgError}
                      className="max-h-[440px] w-full object-cover transition-transform duration-300 group-hover:scale-[1.01]"
                    />
                    <span className="pointer-events-none absolute right-2.5 bottom-2.5 inline-flex items-center gap-1 rounded-full bg-dthu-navy-dark/80 px-2.5 py-1 text-micro font-medium text-white opacity-90 shadow-xs backdrop-blur-xs transition-opacity group-hover:opacity-100">
                      <ZoomIn className="size-3.5" /> Xem ảnh lớn
                    </span>
                  </button>
                  <figcaption className="mt-2 text-center text-micro italic text-muted-foreground">
                    {article.title} — Ảnh: Cổng Thực tập số ĐH Đồng Tháp.
                  </figcaption>
                </figure>
              )}

              {/* Nội dung chi tiết */}
              <div className="mt-6 grid gap-4">
                {renderFormattedBody(article.content, (url) => {
                  const foundIdx = articleImages.findIndex((img) => img.url === url);
                  setLightboxIndex(foundIdx >= 0 ? foundIdx : 0);
                })}
              </div>

              {/* Chân bài viết */}
              <div className="mt-8 flex flex-wrap items-center justify-between gap-3 border-t pt-5">
                <Button variant="outline" size="sm" asChild>
                  <Link to="/tin-tuc">
                    <ArrowLeft /> Quay lại danh sách tin tức
                  </Link>
                </Button>
                <div className="flex flex-wrap gap-2">
                  <Button size="sm" variant="outline" asChild>
                    <Link to="/xac-minh">Xác minh chứng nhận</Link>
                  </Button>
                  <Button size="sm" asChild>
                    <Link to={session ? '/app/dang-ky' : '/dang-nhap'}>
                      Đăng ký thực tập <ArrowRight />
                    </Link>
                  </Button>
                </div>
              </div>
            </div>

            {/* Tin liên quan (3 cột) */}
            {related.length > 0 && (
              <section className="mt-8">
                <div className="mb-4 flex items-center justify-between">
                  <h2 className="m-0 flex items-center gap-2 text-title font-bold text-foreground">
                    <span className="inline-block h-5 w-1 rounded-full bg-dthu-navy" />
                    Bài viết liên quan
                  </h2>
                  <Link to="/tin-tuc" className="text-small font-semibold text-primary no-underline hover:underline">
                    Xem tất cả →
                  </Link>
                </div>
                <div className="grid gap-4 sm:grid-cols-3">
                  {related.map((item) => (
                    <Link
                      key={item.id}
                      to={`/tin-tuc/${item.id}`}
                      className="group flex flex-col overflow-hidden rounded-xl border bg-card text-foreground no-underline transition-all hover:border-primary/40 hover:shadow-sm"
                    >
                      {item.imageUrl && (
                        <div className="aspect-[16/10] w-full overflow-hidden bg-muted">
                          <img
                            src={item.imageUrl}
                            alt={item.title}
                            loading="lazy"
                            onError={handleImgError}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />
                        </div>
                      )}
                      <div className="flex flex-1 flex-col gap-1.5 p-3.5">
                        <div className="flex items-center justify-between gap-2 text-micro text-muted-foreground">
                          <span className="font-semibold text-primary">{item.category}</span>
                          <span>{formatDate(item.publishedAt)}</span>
                        </div>
                        <h3 className="m-0 line-clamp-2 text-small leading-snug font-bold text-foreground transition-colors group-hover:text-primary">
                          {item.title}
                        </h3>
                      </div>
                    </Link>
                  ))}
                </div>
              </section>
            )}
          </article>

          {/* Cột phải 4 cột sticky: Tin mới nhất + Đợt thực tập đang mở */}
          <aside className="grid min-w-0 gap-4 lg:sticky lg:top-20 lg:col-span-4">
            {latestList.length > 0 && (
              <Card>
                <CardHeader className="border-b pb-3">
                  <CardTitle className="flex items-center gap-2 text-body font-bold uppercase tracking-wide text-dthu-navy">
                    <span className="inline-block h-4 w-1 rounded-full bg-dthu-navy" />
                    Tin mới nhất
                  </CardTitle>
                </CardHeader>
                <CardContent className="divide-y divide-border/70 p-0">
                  {latestList.map((item, idx) => (
                    <Link
                      key={item.id}
                      to={`/tin-tuc/${item.id}`}
                      className="group flex items-start gap-3 px-4 py-3 text-foreground no-underline transition-colors hover:bg-secondary/50"
                    >
                      {item.imageUrl ? (
                        <div className="aspect-[16/11] w-20 flex-none overflow-hidden rounded-lg bg-muted">
                          <img
                            src={item.imageUrl}
                            alt={item.title}
                            loading="lazy"
                            onError={handleImgError}
                            className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                          />
                        </div>
                      ) : (
                        <span className="grid size-7 flex-none place-items-center rounded-lg bg-secondary font-mono text-small font-bold text-muted-foreground">
                          {idx + 1}
                        </span>
                      )}
                      <div className="min-w-0 flex-1">
                        <div className="line-clamp-2 text-small leading-snug font-semibold text-foreground transition-colors group-hover:text-primary">
                          {item.title}
                        </div>
                        <div className="mt-1 text-micro text-muted-foreground">{formatDate(item.publishedAt)}</div>
                      </div>
                    </Link>
                  ))}
                </CardContent>
              </Card>
            )}

            {openPeriods.length > 0 && (
              <Card className="overflow-hidden">
                <div className="h-1 w-full bg-dthu-navy" />
                <CardHeader className="pb-2">
                  <CardTitle className="flex items-center gap-2 text-body font-bold">
                    <CalendarClock className="size-4 text-primary" /> Đợt thực tập đang mở
                  </CardTitle>
                </CardHeader>
                <CardContent className="grid gap-2.5">
                  {openPeriods.map((p) => (
                    <div key={p.id} className="grid gap-1 rounded-lg border bg-secondary/40 p-3">
                      <div className="flex items-center justify-between gap-2">
                        <TypeBadge type={p.type} />
                        <Badge variant={daysLeft(p.registerEnd) <= 10 ? 'warning' : 'secondary'}>
                          Còn {Math.max(0, daysLeft(p.registerEnd))} ngày
                        </Badge>
                      </div>
                      <div className="text-small font-bold text-foreground">{p.name}</div>
                      <div className="text-micro text-muted-foreground">Hạn đăng ký: {formatDate(p.registerEnd)}</div>
                    </div>
                  ))}
                  <Button size="sm" className="w-full" asChild>
                    <Link to={session ? '/app/dang-ky' : '/dang-nhap'}>
                      Đăng ký ngay <ArrowRight />
                    </Link>
                  </Button>
                </CardContent>
              </Card>
            )}
          </aside>
        </div>
      </div>

      <Dialog open={lightboxIndex !== null} onOpenChange={(v) => !v && setLightboxIndex(null)}>
        <DialogContent className="max-w-4xl">
          {lightboxIndex !== null && articleImages[lightboxIndex] && (
            <>
              <DialogHeader>
                <div className="mb-1 flex items-center gap-2">
                  <Badge variant="secondary">{article.category}</Badge>
                  <span className="text-micro font-semibold text-muted-foreground tabular-nums">
                    Ảnh {lightboxIndex + 1} / {articleImages.length}
                  </span>
                </div>
                <DialogTitle className="line-clamp-2">{articleImages[lightboxIndex].caption}</DialogTitle>
                <DialogDescription>{article.title}</DialogDescription>
              </DialogHeader>
              <div className="relative overflow-hidden rounded-xl border bg-muted/40">
                <img
                  src={articleImages[lightboxIndex].url}
                  alt={articleImages[lightboxIndex].caption}
                  onError={handleImgError}
                  className="max-h-[72vh] w-full object-contain"
                />
              </div>
              <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3">
                <div className="flex items-center gap-2">
                  {articleImages.length > 1 && (
                    <>
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() =>
                          setLightboxIndex((prev) =>
                            prev === null ? 0 : (prev - 1 + articleImages.length) % articleImages.length,
                          )
                        }
                      >
                        <ChevronLeft /> Trước
                      </Button>
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() =>
                          setLightboxIndex((prev) => (prev === null ? 0 : (prev + 1) % articleImages.length))
                        }
                      >
                        Sau <ChevronRight />
                      </Button>
                    </>
                  )}
                </div>
                <Button size="sm" variant="ghost" asChild>
                  <a href={articleImages[lightboxIndex].url} target="_blank" rel="noopener noreferrer">
                    Mở ảnh gốc <ExternalLink />
                  </a>
                </Button>
              </div>
            </>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
