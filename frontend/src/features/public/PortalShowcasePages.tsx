import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  CalendarDays,
  Camera,
  GraduationCap,
  Mail,
  Newspaper,
  Search,
  UserRound,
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
import { useStore } from '@/data/store';
import type { GalleryPhoto, Lecturer, PortalNews } from '@/data/types';
import { formatDate, initials } from '@/lib/format';

const newsCategories = ['Tất cả', 'Tin tức', 'Thông báo', 'Sự kiện', 'Hội thảo'] as const;
const galleryCategories = [
  'Tất cả',
  'Sinh viên thực tập',
  'Hoạt động khoa',
  'Khuôn viên DThU',
  'Hội thảo & Doanh nghiệp',
] as const;

function NewsDetailDialog({
  article,
  onClose,
}: {
  article: PortalNews | null;
  onClose: () => void;
}) {
  return (
    <Dialog open={Boolean(article)} onOpenChange={(v) => !v && onClose()}>
      <DialogContent className="max-w-2xl">
        {article && (
          <>
            <DialogHeader>
              <div className="mb-1 flex flex-wrap items-center gap-2">
                <Badge variant="info">{article.category}</Badge>
                <span className="text-small text-muted-foreground">
                  {formatDate(article.publishedAt)} · {article.authorName}
                </span>
              </div>
              <DialogTitle className="leading-snug">{article.title}</DialogTitle>
              <DialogDescription>{article.summary}</DialogDescription>
            </DialogHeader>
            {article.imageUrl && (
              <div className="overflow-hidden rounded-xl border">
                <img
                  src={article.imageUrl}
                  alt={article.title}
                  className="max-h-72 w-full object-cover"
                />
              </div>
            )}
            <div className="text-body leading-relaxed whitespace-pre-line text-foreground">
              {article.content}
            </div>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
}

function PhotoLightboxDialog({
  photo,
  onClose,
}: {
  photo: GalleryPhoto | null;
  onClose: () => void;
}) {
  return (
    <Dialog open={Boolean(photo)} onOpenChange={(v) => !v && onClose()}>
      <DialogContent className="max-w-3xl">
        {photo && (
          <>
            <DialogHeader>
              <div className="mb-1 flex items-center gap-2">
                <Badge variant="secondary">{photo.category}</Badge>
                {photo.takenAt && (
                  <span className="text-small text-muted-foreground">{photo.takenAt}</span>
                )}
              </div>
              <DialogTitle>{photo.title}</DialogTitle>
              <DialogDescription>{photo.caption}</DialogDescription>
            </DialogHeader>
            <div className="overflow-hidden rounded-xl border bg-muted">
              <img
                src={photo.imageUrl}
                alt={photo.title}
                className="max-h-[70vh] w-full object-contain"
              />
            </div>
          </>
        )}
      </DialogContent>
    </Dialog>
  );
}

export function HomeShowcaseSections() {
  const { state } = useStore();
  const [selectedArticle, setSelectedArticle] = useState<PortalNews | null>(null);
  const [selectedPhoto, setSelectedPhoto] = useState<GalleryPhoto | null>(null);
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

  return (
    <>
      {/* Tin tức & Sự kiện thực tập */}
      <section className="mx-auto w-full max-w-6xl px-4 py-10">
        <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2 className="m-0 text-title font-bold tracking-tight">Tin tức &amp; Hoạt động thực tập</h2>
            <p className="m-0 mt-1 text-body text-muted-foreground">
              Cập nhật thông báo mới nhất từ Khoa Công nghệ và Kỹ thuật — Trường Đại học Đồng Tháp.
            </p>
          </div>
          <Button variant="outline" asChild>
            <Link to="/tin-tuc">
              Xem tất cả tin tức <ArrowRight />
            </Link>
          </Button>
        </div>

        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
          {publishedNews.map((item) => (
            <Card
              key={item.id}
              className="flex cursor-pointer flex-col overflow-hidden transition-shadow hover:shadow-md"
              onClick={() => setSelectedArticle(item)}
            >
              {item.imageUrl && (
                <div className="aspect-[16/10] w-full overflow-hidden bg-muted">
                  <img
                    src={item.imageUrl}
                    alt={item.title}
                    className="size-full object-cover transition-transform duration-300 hover:scale-105"
                  />
                </div>
              )}
              <CardContent className="flex flex-1 flex-col gap-2 pt-4">
                <div className="flex items-center justify-between gap-2">
                  <Badge variant={item.category === 'Thông báo' ? 'warning' : 'info'}>{item.category}</Badge>
                  <span className="flex items-center gap-1 text-micro text-muted-foreground">
                    <CalendarDays className="size-3" /> {formatDate(item.publishedAt)}
                  </span>
                </div>
                <h3 className="m-0 line-clamp-2 text-body font-bold text-foreground">{item.title}</h3>
                <p className="m-0 line-clamp-3 flex-1 text-small leading-relaxed text-muted-foreground">
                  {item.summary}
                </p>
                <span className="mt-1 inline-flex items-center gap-1 text-small font-semibold text-primary">
                  Đọc chi tiết <ArrowRight className="size-3.5" />
                </span>
              </CardContent>
            </Card>
          ))}
        </div>
      </section>

      {/* Thư viện hình ảnh sinh viên thực tập & ĐH Đồng Tháp */}
      <section className="border-y bg-secondary/35">
        <div className="mx-auto w-full max-w-6xl px-4 py-10">
          <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
            <div>
              <h2 className="m-0 text-title font-bold tracking-tight">
                Thư viện hình ảnh sinh viên thực tập
              </h2>
              <p className="m-0 mt-1 text-body text-muted-foreground">
                Khoảnh khắc sinh viên Trường Đại học Đồng Tháp học tập, hội thảo và làm việc tại doanh nghiệp.
              </p>
            </div>
            <Button variant="outline" asChild>
              <Link to="/thu-vien-anh">
                Xem toàn bộ thư viện <ArrowRight />
              </Link>
            </Button>
          </div>

          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            {publishedPhotos.map((photo) => (
              <button
                key={photo.id}
                type="button"
                onClick={() => setSelectedPhoto(photo)}
                className="group relative cursor-pointer overflow-hidden rounded-xl border bg-card p-0 text-left transition-shadow hover:shadow-md"
              >
                <div className="aspect-[4/3] w-full overflow-hidden bg-muted">
                  <img
                    src={photo.imageUrl}
                    alt={photo.title}
                    className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                  />
                </div>
                <div className="p-3">
                  <Badge variant="secondary" className="mb-1.5">{photo.category}</Badge>
                  <div className="line-clamp-1 text-body font-semibold text-foreground">{photo.title}</div>
                  <div className="mt-0.5 line-clamp-2 text-micro text-muted-foreground">{photo.caption}</div>
                </div>
              </button>
            ))}
          </div>
        </div>
      </section>

      {/* Đội ngũ giảng viên hướng dẫn */}
      <section className="mx-auto w-full max-w-6xl px-4 py-10">
        <div className="mb-5 flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2 className="m-0 text-title font-bold tracking-tight">Đội ngũ giảng viên hướng dẫn</h2>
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

        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {(showAllLecturers ? state.lecturers : state.lecturers.slice(0, 6)).map((lecturer) => {
            const supervising = state.internships.filter(
              (i) => i.lecturerId === lecturer.id && ['active', 'approved', 'grading'].includes(i.status),
            ).length;
            return (
              <Card
                key={lecturer.id}
                className="cursor-pointer transition-shadow hover:shadow-md"
                onClick={() => setSelectedLecturer(lecturer)}
              >
                <CardHeader className="flex-row items-center gap-3 pb-2">
                  {lecturer.avatarUrl ? (
                    <img
                      src={lecturer.avatarUrl}
                      alt={lecturer.name}
                      className="size-14 flex-none rounded-full border object-cover object-top shadow-xs"
                    />
                  ) : (
                    <span className="grid size-14 flex-none place-items-center rounded-full bg-accent text-lead font-bold text-primary">
                      {initials(lecturer.name)}
                    </span>
                  )}
                  <div className="min-w-0 flex-1">
                    <CardTitle className="truncate text-body">{lecturer.name}</CardTitle>
                    <p className="m-0 truncate text-small text-muted-foreground">{lecturer.department}</p>
                  </div>
                </CardHeader>
                <CardContent className="grid gap-1.5 text-small text-muted-foreground">
                  {lecturer.specialization && (
                    <p className="m-0 line-clamp-2 text-small text-foreground/85">{lecturer.specialization}</p>
                  )}
                  <div className="flex items-center gap-1.5">
                    <GraduationCap className="size-3.5 flex-none text-primary" />
                    <span>Mã GV: <strong className="text-foreground">{lecturer.code}</strong></span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <UserRound className="size-3.5 flex-none text-primary" />
                    <span>Đang hướng dẫn: {supervising}/{lecturer.maxStudents} sinh viên</span>
                  </div>
                  <div className="flex items-center gap-1.5 truncate">
                    <Mail className="size-3.5 flex-none text-primary" />
                    <span className="truncate">{lecturer.email || `${lecturer.code.toLowerCase()}@dthu.edu.vn`}</span>
                  </div>
                </CardContent>
              </Card>
            );
          })}
        </div>
      </section>

      <NewsDetailDialog article={selectedArticle} onClose={() => setSelectedArticle(null)} />
      <PhotoLightboxDialog photo={selectedPhoto} onClose={() => setSelectedPhoto(null)} />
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

export function NewsPage() {
  const { state } = useStore();
  const [category, setCategory] = useState<(typeof newsCategories)[number]>('Tất cả');
  const [q, setQ] = useState('');
  const [selected, setSelected] = useState<PortalNews | null>(null);

  const items = useMemo(() => {
    const query = q.trim().toLowerCase();
    return state.news
      .filter((n) => n.isPublished)
      .filter((n) => category === 'Tất cả' || n.category === category)
      .filter(
        (n) =>
          !query ||
          n.title.toLowerCase().includes(query) ||
          n.summary.toLowerCase().includes(query),
      )
      .sort((a, b) => b.publishedAt.localeCompare(a.publishedAt));
  }, [state.news, category, q]);

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-8">
      <div className="mb-6 flex flex-wrap items-end justify-between gap-4 border-b pb-5">
        <div>
          <Badge variant="info" className="mb-2">
            <Newspaper className="size-3" /> Cổng thông tin Thực tập số
          </Badge>
          <h1 className="m-0 text-heading font-extrabold tracking-tight">
            Tin tức &amp; Thông báo thực tập
          </h1>
          <p className="m-0 mt-1 text-body text-muted-foreground">
            Kế hoạch thực tập, hội thảo doanh nghiệp và hướng dẫn dành cho sinh viên Trường Đại học Đồng Tháp.
          </p>
        </div>
        <div className="relative w-full sm:w-72">
          <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            value={q}
            onChange={(e) => setQ(e.target.value)}
            placeholder="Tìm tin tức, thông báo..."
            className="pl-9"
          />
        </div>
      </div>

      <div className="mb-5 flex flex-wrap gap-2">
        {newsCategories.map((cat) => (
          <Button
            key={cat}
            size="sm"
            variant={category === cat ? 'default' : 'outline'}
            onClick={() => setCategory(cat)}
          >
            {cat}
          </Button>
        ))}
      </div>

      {items.length === 0 ? (
        <Card>
          <EmptyState
            icon={<Newspaper />}
            title="Chưa có bài viết phù hợp"
            description="Thử đổi danh mục hoặc từ khóa tìm kiếm."
          />
        </Card>
      ) : (
        <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
          {items.map((item) => (
            <Card
              key={item.id}
              className="flex cursor-pointer flex-col overflow-hidden transition-shadow hover:shadow-md"
              onClick={() => setSelected(item)}
            >
              {item.imageUrl && (
                <div className="aspect-[16/9] w-full overflow-hidden bg-muted">
                  <img src={item.imageUrl} alt={item.title} className="size-full object-cover" />
                </div>
              )}
              <CardContent className="flex flex-1 flex-col gap-2 pt-4">
                <div className="flex items-center justify-between gap-2">
                  <Badge variant={item.category === 'Thông báo' ? 'warning' : 'info'}>{item.category}</Badge>
                  <span className="text-micro text-muted-foreground">{formatDate(item.publishedAt)}</span>
                </div>
                <h2 className="m-0 text-lead font-bold text-foreground">{item.title}</h2>
                <p className="m-0 flex-1 text-body leading-relaxed text-muted-foreground">{item.summary}</p>
                <span className="text-small font-semibold text-primary">Đọc bài viết →</span>
              </CardContent>
            </Card>
          ))}
        </div>
      )}

      <NewsDetailDialog article={selected} onClose={() => setSelected(null)} />
    </div>
  );
}

export function GalleryPage() {
  const { state } = useStore();
  const [category, setCategory] = useState<(typeof galleryCategories)[number]>('Tất cả');
  const [selected, setSelected] = useState<GalleryPhoto | null>(null);

  const photos = useMemo(
    () =>
      state.gallery
        .filter((g) => g.isPublished)
        .filter((g) => category === 'Tất cả' || g.category === category)
        .sort((a, b) => a.sortOrder - b.sortOrder),
    [state.gallery, category],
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
            onClick={() => setCategory(cat)}
          >
            {cat}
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
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {photos.map((photo) => (
            <button
              key={photo.id}
              type="button"
              onClick={() => setSelected(photo)}
              className="group cursor-pointer overflow-hidden rounded-xl border bg-card p-0 text-left transition-shadow hover:shadow-md"
            >
              <div className="aspect-[4/3] w-full overflow-hidden bg-muted">
                <img
                  src={photo.imageUrl}
                  alt={photo.title}
                  className="size-full object-cover transition-transform duration-300 group-hover:scale-105"
                />
              </div>
              <div className="p-3.5">
                <div className="mb-1.5 flex items-center justify-between gap-2">
                  <Badge variant="secondary">{photo.category}</Badge>
                  {photo.takenAt && <span className="text-micro text-muted-foreground">{photo.takenAt}</span>}
                </div>
                <strong className="block text-body font-semibold text-foreground">{photo.title}</strong>
                <p className="m-0 mt-1 text-small text-muted-foreground">{photo.caption}</p>
              </div>
            </button>
          ))}
        </div>
      )}

      <PhotoLightboxDialog photo={selected} onClose={() => setSelected(null)} />
    </div>
  );
}
