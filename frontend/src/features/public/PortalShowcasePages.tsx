import { useEffect, useMemo, useState, type SyntheticEvent } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  CalendarDays,
  Camera,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  Mail,
  UserRound,
  ZoomIn,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Progress } from '@/components/ui/progress';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import { EmptyState } from '@/components/ui/empty-state';
import { useStore } from '@/data/store';
import type { GalleryPhoto, Lecturer } from '@/data/types';
import { formatDate, initials } from '@/lib/format';

const galleryCategories = [
  'Tất cả',
  'Sinh viên thực tập',
  'Hoạt động khoa',
  'Khuôn viên DThU',
  'Hội thảo & Doanh nghiệp',
] as const;

const FALLBACK_DTHU_IMAGE = '/images/dthu/dthu-12.png';

function handleImgError(e: SyntheticEvent<HTMLImageElement>) {
  const img = e.currentTarget;
  if (img.dataset.fallbackApplied === '1') return;
  img.dataset.fallbackApplied = '1';
  img.src = FALLBACK_DTHU_IMAGE;
}

function PhotoLightboxDialog({
  photos,
  index,
  onClose,
  onChangeIndex,
}: {
  photos: GalleryPhoto[];
  index: number | null;
  onClose: () => void;
  onChangeIndex: (nextIndex: number) => void;
}) {
  const photo = index !== null ? (photos[index] ?? null) : null;

  useEffect(() => {
    if (index === null || photos.length <= 1) return;
    const currentIndex = index;
    function onKeyDown(e: KeyboardEvent) {
      if (e.key === 'ArrowLeft') {
        onChangeIndex((currentIndex - 1 + photos.length) % photos.length);
      } else if (e.key === 'ArrowRight') {
        onChangeIndex((currentIndex + 1) % photos.length);
      }
    }
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [index, photos.length, onChangeIndex]);

  return (
    <Dialog open={Boolean(photo)} onOpenChange={(v) => !v && onClose()}>
      <DialogContent className="max-w-4xl">
        {photo && index !== null && (
          <>
            <DialogHeader>
              <div className="mb-1 flex flex-wrap items-center gap-2">
                <Badge variant="secondary">{photo.category}</Badge>
                {photo.takenAt && (
                  <span className="text-small text-muted-foreground">{photo.takenAt}</span>
                )}
                {photos.length > 1 && (
                  <span className="text-micro font-semibold text-muted-foreground tabular-nums">
                    Ảnh {index + 1} / {photos.length}
                  </span>
                )}
              </div>
              <DialogTitle>{photo.title}</DialogTitle>
              <DialogDescription>{photo.caption}</DialogDescription>
            </DialogHeader>
            <div className="overflow-hidden rounded-xl border bg-muted/40">
              <img
                src={photo.imageUrl}
                alt={photo.title}
                onError={handleImgError}
                className="max-h-[72vh] w-full object-contain"
              />
            </div>
            <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3">
              <div className="flex items-center gap-2">
                {photos.length > 1 && (
                  <>
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => onChangeIndex((index - 1 + photos.length) % photos.length)}
                    >
                      <ChevronLeft /> Trước
                    </Button>
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => onChangeIndex((index + 1) % photos.length)}
                    >
                      Sau <ChevronRight />
                    </Button>
                  </>
                )}
              </div>
              <Button size="sm" variant="ghost" asChild>
                <a href={photo.imageUrl} target="_blank" rel="noopener noreferrer">
                  Mở ảnh gốc <ExternalLink />
                </a>
              </Button>
            </div>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
}

export function HomeShowcaseSections() {
  const { state } = useStore();
  const [selectedPhotoIndex, setSelectedPhotoIndex] = useState<number | null>(null);
  const [selectedLecturer, setSelectedLecturer] = useState<Lecturer | null>(null);
  const [showAllLecturers, setShowAllLecturers] = useState(false);

  const publishedNews = useMemo(
    () =>
      state.news
        .filter((n) => n.isPublished)
        .sort((a, b) => Number(b.isFeatured) - Number(a.isFeatured) || b.publishedAt.localeCompare(a.publishedAt))
        .slice(0, 4),
    [state.news],
  );

  const publishedPhotos = useMemo(
    () =>
      state.gallery
        .filter((g) => g.isPublished)
        .sort((a, b) => a.sortOrder - b.sortOrder)
        .slice(0, 8),
    [state.gallery],
  );

  const [leadArticle, ...sideArticles] = publishedNews;

  return (
    <>
      {/* Tin tức & Sự kiện thực tập — Bố cục báo chí So le (7/5) */}
      <section id="tin-tuc" className="mx-auto w-full max-w-6xl px-4 py-14">
        <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
          <div>
            <span className="text-micro font-bold tracking-wider text-primary uppercase">Bản tin Khoa</span>
            <h2 className="m-0 mt-1 text-heading font-extrabold tracking-tight text-foreground">
              Tin tức &amp; Hoạt động thực tập
            </h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Cập nhật thông báo, hội thảo doanh nghiệp và sự kiện mới nhất từ Trường Đại học Đồng Tháp.
            </p>
          </div>
          <Button variant="outline" asChild>
            <Link to="/tin-tuc">
              Xem tất cả tin tức <ArrowRight />
            </Link>
          </Button>
        </div>

        {leadArticle && (
          <div className="grid gap-4 lg:grid-cols-12">
            {/* Bài tiêu điểm bên trái (7 cột) */}
            <Link
              to={`/tin-tuc/${leadArticle.id}`}
              className="group flex flex-col overflow-hidden rounded-xl border bg-card text-foreground no-underline transition-all hover:border-primary/40 hover:shadow-md lg:col-span-7"
            >
              {leadArticle.imageUrl && (
                <div className="relative aspect-[16/9] w-full overflow-hidden bg-muted">
                  <img
                    src={leadArticle.imageUrl}
                    alt={leadArticle.title}
                    onError={handleImgError}
                    className="size-full object-cover transition-transform duration-500 group-hover:scale-105"
                  />
                  <div className="absolute top-3 left-3 flex items-center gap-1.5">
                    <Badge variant={leadArticle.category === 'Thông báo' ? 'warning' : 'info'}>
                      {leadArticle.category}
                    </Badge>
                    {leadArticle.isFeatured && (
                      <Badge className="border-0 bg-dthu-navy-dark/80 text-dthu-gold backdrop-blur-xs">Nổi bật</Badge>
                    )}
                  </div>
                </div>
              )}
              <div className="flex flex-1 flex-col gap-2.5 p-5">
                <div className="flex items-center gap-2 text-micro text-muted-foreground">
                  <CalendarDays className="size-3.5 text-primary" />
                  <span>{formatDate(leadArticle.publishedAt)}</span>
                  <span>·</span>
                  <span>{leadArticle.authorName}</span>
                </div>
                <h3 className="m-0 text-title leading-snug font-bold text-foreground transition-colors group-hover:text-primary">
                  {leadArticle.title}
                </h3>
                <p className="m-0 line-clamp-3 flex-1 text-body leading-relaxed text-muted-foreground">
                  {leadArticle.summary}
                </p>
                <span className="mt-1 inline-flex items-center gap-1 text-small font-semibold text-primary">
                  Đọc bài viết <ArrowRight className="size-3.5 transition-transform group-hover:translate-x-0.5" />
                </span>
              </div>
            </Link>

            {/* 3 bài phụ xếp dọc bên phải (5 cột) */}
            <div className="grid gap-3 lg:col-span-5">
              {sideArticles.map((item) => (
                <Link
                  key={item.id}
                  to={`/tin-tuc/${item.id}`}
                  className="group flex overflow-hidden rounded-xl border bg-card text-foreground no-underline transition-all hover:border-primary/35 hover:shadow-sm"
                >
                  {item.imageUrl && (
                    <div className="w-28 flex-none overflow-hidden bg-muted sm:w-32">
                      <img
                        src={item.imageUrl}
                        alt={item.title}
                        loading="lazy"
                        onError={handleImgError}
                        className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                      />
                    </div>
                  )}
                  <div className="flex min-w-0 flex-1 flex-col justify-between gap-1.5 py-3.5 pr-4 pl-3.5">
                    <div className="flex items-center justify-between gap-2">
                      <Badge variant={item.category === 'Thông báo' ? 'warning' : 'secondary'}>{item.category}</Badge>
                      <span className="text-micro text-muted-foreground">{formatDate(item.publishedAt)}</span>
                    </div>
                    <h3 className="m-0 line-clamp-2 text-body leading-snug font-bold text-foreground transition-colors group-hover:text-primary">
                      {item.title}
                    </h3>
                    <p className="m-0 line-clamp-2 text-micro leading-relaxed text-muted-foreground">{item.summary}</p>
                  </div>
                </Link>
              ))}
            </div>
          </div>
        )}
      </section>

      {/* Thư viện hình ảnh sinh viên thực tập — Bento Mosaic So le */}
      <section className="border-y bg-secondary/40 py-14">
        <div className="mx-auto w-full max-w-6xl px-4">
          <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
            <div>
              <span className="text-micro font-bold tracking-wider text-primary uppercase">Khoảnh khắc thực tế</span>
              <h2 className="m-0 mt-1 text-heading font-extrabold tracking-tight text-foreground">
                Thư viện hình ảnh sinh viên thực tập
              </h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Hoạt động học tập, hội thảo doanh nghiệp và làm việc tại đơn vị đối tác của sinh viên ĐH Đồng Tháp.
              </p>
            </div>
            <Button variant="outline" asChild>
              <Link to="/thu-vien-anh">
                Xem toàn bộ thư viện <ArrowRight />
              </Link>
            </Button>
          </div>

          <div className="grid auto-rows-[190px] gap-3 sm:grid-cols-2 lg:grid-cols-4">
            {publishedPhotos.slice(0, 7).map((photo, idx) => {
              const isHeroTile = idx === 0;
              const isWideTile = idx === 5;
              return (
                <button
                  key={photo.id}
                  type="button"
                  onClick={() => setSelectedPhotoIndex(idx)}
                  className={`group relative cursor-pointer overflow-hidden rounded-2xl border border-border bg-muted p-0 text-left transition-all hover:border-primary/45 hover:shadow-md ${
                    isHeroTile ? 'sm:col-span-2 sm:row-span-2' : isWideTile ? 'sm:col-span-2' : ''
                  }`}
                >
                  <img
                    src={photo.imageUrl}
                    alt={photo.title}
                    loading="lazy"
                    onError={handleImgError}
                    className="size-full object-cover transition-transform duration-500 group-hover:scale-105"
                  />
                  <div
                    aria-hidden
                    className="pointer-events-none absolute inset-0 bg-gradient-to-t from-dthu-navy-dark/88 via-black/25 to-transparent opacity-90 transition-opacity group-hover:opacity-100"
                  />
                  <div className="absolute inset-x-0 bottom-0 p-3.5 text-white">
                    <span className="inline-block rounded-full border border-white/20 bg-dthu-navy-dark/75 px-2.5 py-0.5 text-micro font-medium text-white/95 backdrop-blur-xs">
                      {photo.category}
                    </span>
                    <div className={`mt-1.5 line-clamp-1 font-bold ${isHeroTile ? 'text-emph' : 'text-small'}`}>
                      {photo.title}
                    </div>
                    {isHeroTile && (
                      <div className="mt-0.5 line-clamp-2 text-small text-white/80">{photo.caption}</div>
                    )}
                  </div>
                </button>
              );
            })}
          </div>
        </div>
      </section>

      {/* Đội ngũ giảng viên hướng dẫn */}
      <section className="mx-auto w-full max-w-6xl px-4 py-14">
        <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
          <div>
            <span className="text-micro font-bold tracking-wider text-primary uppercase">Đồng hành học thuật</span>
            <h2 className="m-0 mt-1 text-heading font-extrabold tracking-tight text-foreground">
              Đội ngũ giảng viên hướng dẫn
            </h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Giảng viên Khoa Công nghệ và Kỹ thuật — Trường Đại học Đồng Tháp trực tiếp hướng dẫn, duyệt đề cương và chấm điểm.
            </p>
          </div>
          <div className="flex items-center gap-2">
            <Badge variant="outline">{state.lecturers.length} giảng viên phụ trách</Badge>
            {state.lecturers.length > 6 && (
              <Button size="sm" variant="outline" onClick={() => setShowAllLecturers((v) => !v)}>
                {showAllLecturers ? 'Thu gọn' : `Xem tất cả (${state.lecturers.length})`}
              </Button>
            )}
          </div>
        </div>

        <div className="grid gap-3.5 sm:grid-cols-2 lg:grid-cols-3">
          {(showAllLecturers ? state.lecturers : state.lecturers.slice(0, 6)).map((lecturer) => {
            const supervising = state.internships.filter(
              (i) => i.lecturerId === lecturer.id && ['active', 'approved', 'grading'].includes(i.status),
            ).length;
            const loadPct = lecturer.maxStudents > 0 ? Math.min(100, Math.round((supervising / lecturer.maxStudents) * 100)) : 0;
            return (
              <Card
                key={lecturer.id}
                className="group cursor-pointer overflow-hidden border transition-all hover:-translate-y-0.5 hover:border-primary/40 hover:shadow-sm"
                onClick={() => setSelectedLecturer(lecturer)}
              >
                <div className="h-0.5 w-full bg-primary/35 transition-colors group-hover:bg-primary" />
                <CardHeader className="flex-row items-center gap-3.5 pb-2">
                  {lecturer.avatarUrl ? (
                    <img
                      src={lecturer.avatarUrl}
                      alt={lecturer.name}
                      className="size-14 flex-none rounded-2xl border object-cover object-top shadow-2xs"
                    />
                  ) : (
                    <span className="grid size-14 flex-none place-items-center rounded-2xl bg-accent text-lead font-bold text-primary">
                      {initials(lecturer.name)}
                    </span>
                  )}
                  <div className="min-w-0 flex-1">
                    <div className="flex items-center justify-between gap-2">
                      <CardTitle className="truncate text-body font-bold transition-colors group-hover:text-primary">
                        {lecturer.name}
                      </CardTitle>
                      <Badge variant="secondary" className="flex-none font-mono text-micro">
                        {lecturer.code}
                      </Badge>
                    </div>
                    <p className="m-0 mt-0.5 truncate text-small text-muted-foreground">{lecturer.department}</p>
                  </div>
                </CardHeader>
                <CardContent className="grid gap-2.5 text-small text-muted-foreground">
                  {lecturer.specialization && (
                    <p className="m-0 line-clamp-2 min-h-[2.4rem] text-small leading-relaxed text-foreground/85">
                      {lecturer.specialization}
                    </p>
                  )}
                  <div className="grid gap-1 rounded-lg bg-secondary/50 px-3 py-2">
                    <div className="flex items-center justify-between text-micro">
                      <span className="flex items-center gap-1">
                        <UserRound className="size-3 text-primary" /> Đang hướng dẫn
                      </span>
                      <strong className="tabular-nums text-foreground">
                        {supervising}/{lecturer.maxStudents} SV
                      </strong>
                    </div>
                    <Progress value={loadPct} tone={loadPct >= 85 ? 'warning' : 'primary'} className="h-1.5" />
                  </div>
                  <div className="flex items-center gap-1.5 truncate text-micro">
                    <Mail className="size-3.5 flex-none text-primary" />
                    <span className="truncate">{lecturer.email || `${lecturer.code.toLowerCase()}@dthu.edu.vn`}</span>
                  </div>
                </CardContent>
              </Card>
            );
          })}
        </div>
      </section>

      <PhotoLightboxDialog
        photos={publishedPhotos.slice(0, 7)}
        index={selectedPhotoIndex}
        onClose={() => setSelectedPhotoIndex(null)}
        onChangeIndex={setSelectedPhotoIndex}
      />
      <Dialog open={Boolean(selectedLecturer)} onOpenChange={(v) => !v && setSelectedLecturer(null)}>
        <DialogContent className="max-w-lg">
          {selectedLecturer && (
            <>
              <DialogHeader className="flex-row items-center gap-4 text-left">
                {selectedLecturer.avatarUrl ? (
                  <img
                    src={selectedLecturer.avatarUrl}
                    alt={selectedLecturer.name}
                    className="size-20 flex-none rounded-full border object-cover object-top shadow-sm"
                  />
                ) : (
                  <span className="grid size-20 flex-none place-items-center rounded-full bg-accent text-title font-bold text-primary">
                    {initials(selectedLecturer.name)}
                  </span>
                )}
                <div className="min-w-0">
                  <Badge variant="info" className="mb-1">{selectedLecturer.code}</Badge>
                  <DialogTitle>{selectedLecturer.name}</DialogTitle>
                  <DialogDescription>{selectedLecturer.department}</DialogDescription>
                </div>
              </DialogHeader>
              <div className="grid gap-2.5 rounded-xl border bg-secondary/40 p-4 text-body">
                <div>
                  <div className="text-micro font-semibold text-muted-foreground uppercase">Chuyên môn &amp; Hướng nghiên cứu</div>
                  <div className="mt-0.5 text-foreground">{selectedLecturer.specialization || 'Công nghệ thông tin & Kỹ thuật'}</div>
                </div>
                <div>
                  <div className="text-micro font-semibold text-muted-foreground uppercase">Email công vụ</div>
                  <div className="mt-0.5 font-medium text-primary">{selectedLecturer.email}</div>
                </div>
                <div>
                  <div className="text-micro font-semibold text-muted-foreground uppercase">Định mức hướng dẫn</div>
                  <div className="mt-0.5 text-foreground">Tối đa {selectedLecturer.maxStudents} sinh viên / đợt</div>
                </div>
              </div>
            </>
          )}
        </DialogContent>
      </Dialog>
    </>
  );
}

export { NewsDetailPage, NewsPage } from '@/features/public/NewsPages';

export function GalleryPage() {
  const { state } = useStore();
  const [category, setCategory] = useState<(typeof galleryCategories)[number]>('Tất cả');
  const [selectedIndex, setSelectedIndex] = useState<number | null>(null);
  const [visibleCount, setVisibleCount] = useState(18);

  const publishedAll = useMemo(
    () =>
      state.gallery
        .filter((g) => g.isPublished)
        .sort((a, b) => a.sortOrder - b.sortOrder),
    [state.gallery],
  );

  const categoryCounts = useMemo(() => {
    const map: Record<string, number> = { 'Tất cả': publishedAll.length };
    for (const g of publishedAll) map[g.category] = (map[g.category] ?? 0) + 1;
    return map;
  }, [publishedAll]);

  const photos = useMemo(
    () =>
      publishedAll.filter((g) => category === 'Tất cả' || g.category === category),
    [publishedAll, category],
  );

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-8">
      <div className="mb-6 border-b pb-5">
        <Badge variant="info" className="mb-2">
          <Camera className="size-3" /> Thư viện ảnh DThU
        </Badge>
        <h1 className="m-0 text-heading font-extrabold tracking-tight">
          Hình ảnh sinh viên thực tập &amp; Trường Đại học Đồng Tháp
        </h1>
        <p className="m-0 mt-1 text-body text-muted-foreground">
          Ghi nhận hoạt động thực tập tại doanh nghiệp, hội thảo chuyên đề và khuôn viên Nhà trường.
        </p>
      </div>

      <div className="mb-5 flex flex-wrap gap-2">
        {galleryCategories.map((cat) => (
          <Button
            key={cat}
            size="sm"
            variant={category === cat ? 'default' : 'outline'}
            onClick={() => {
              setCategory(cat);
              setSelectedIndex(null);
              setVisibleCount(18);
            }}
          >
            <span>{cat}</span>
            <span className="ml-1 rounded-full bg-black/10 px-1.5 py-0.2 text-micro tabular-nums">
              {categoryCounts[cat] ?? 0}
            </span>
          </Button>
        ))}
      </div>

      {photos.length === 0 ? (
        <Card>
          <EmptyState
            icon={<Camera />}
            title="Chưa có hình ảnh trong mục này"
            description="Chọn danh mục khác để xem thư viện ảnh."
          />
        </Card>
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {photos.slice(0, visibleCount).map((photo, idx) => (
              <button
                key={photo.id}
                type="button"
                onClick={() => setSelectedIndex(idx)}
                className="group cursor-pointer overflow-hidden rounded-xl border bg-card p-0 text-left transition-shadow hover:shadow-md"
              >
                <div className="relative aspect-[4/3] w-full overflow-hidden bg-muted">
                  <img
                    src={photo.imageUrl}
                    alt={photo.title}
                    loading="lazy"
                    onError={handleImgError}
                    className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                  />
                  <span className="pointer-events-none absolute right-2.5 bottom-2.5 inline-flex items-center gap-1 rounded-full bg-dthu-navy-dark/80 px-2 py-0.5 text-micro font-medium text-white opacity-0 transition-opacity group-hover:opacity-100">
                    <ZoomIn className="size-3" /> Xem ảnh
                  </span>
                </div>
                <div className="p-3.5">
                  <div className="mb-1.5 flex items-center justify-between gap-2">
                    <Badge variant="secondary">{photo.category}</Badge>
                    {photo.takenAt && <span className="text-micro text-muted-foreground">{photo.takenAt}</span>}
                  </div>
                  <strong className="line-clamp-2 block text-body font-semibold text-foreground">{photo.title}</strong>
                  <p className="m-0 mt-1 line-clamp-2 text-small text-muted-foreground">{photo.caption}</p>
                </div>
              </button>
            ))}
          </div>

          {photos.length > visibleCount && (
            <div className="mt-6 flex flex-wrap items-center justify-center gap-2">
              <Button
                variant="outline"
                onClick={() => setVisibleCount((prev) => prev + 18)}
              >
                Xem thêm ảnh (còn {photos.length - visibleCount} ảnh)
              </Button>
              <Button
                variant="ghost"
                size="sm"
                onClick={() => setVisibleCount(photos.length)}
              >
                Hiện tất cả ({photos.length})
              </Button>
            </div>
          )}
        </>
      )}

      <PhotoLightboxDialog
        photos={photos}
        index={selectedIndex}
        onClose={() => setSelectedIndex(null)}
        onChangeIndex={setSelectedIndex}
      />
    </div>
  );
}
