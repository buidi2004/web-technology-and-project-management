import { useState } from 'react';
import { Camera, Eye, EyeOff, Newspaper, Pencil, Plus, Trash2 } from 'lucide-react';
import { AppPage, Field, Stat } from '@/components/shared';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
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
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { Textarea } from '@/components/ui/textarea';
import { useStore } from '@/data/store';
import type { GalleryPhoto, PortalNews } from '@/data/types';
import { formatDate } from '@/lib/format';

const DTHU_IMAGE_PRESETS = [
  '/images/dthu/dthu-09.png',
  '/images/dthu/dthu-10.png',
  '/images/dthu/dthu-11.png',
  '/images/dthu/dthu-12.png',
  '/images/dthu/dthu-13.png',
  '/images/dthu/dthu-16.jpg',
  '/images/dthu/dthu-17.jpg',
  '/images/dthu/dthu-18.jpg',
];

export function AdminPortalPage() {
  const { state, saveNews, deleteNews, savePhoto, deletePhoto } = useStore();
  const [tab, setTab] = useState<'news' | 'gallery'>('news');

  // News form dialog
  const [newsOpen, setNewsOpen] = useState(false);
  const [savingNews, setSavingNews] = useState(false);
  const [editingNews, setEditingNews] = useState<PortalNews | null>(null);
  const [newsForm, setNewsForm] = useState<Omit<PortalNews, 'id'>>(() => ({
    title: '',
    category: 'Tin tức',
    summary: '',
    content: '',
    imageUrl: '/images/dthu/dthu-09.png',
    publishedAt: new Date().toISOString().slice(0, 10),
    isPublished: true,
    isFeatured: true,
    authorName: 'Khoa Công nghệ và Kỹ thuật',
  }));

  // Gallery form dialog
  const [photoOpen, setPhotoOpen] = useState(false);
  const [savingPhoto, setSavingPhoto] = useState(false);
  const [editingPhoto, setEditingPhoto] = useState<GalleryPhoto | null>(null);
  const [photoForm, setPhotoForm] = useState<Omit<GalleryPhoto, 'id'>>({
    title: '',
    category: 'Sinh viên thực tập',
    caption: '',
    imageUrl: '/images/dthu/dthu-09.png',
    takenAt: '12/2026',
    isPublished: true,
    sortOrder: 1,
  });

  function openNewArticle() {
    setEditingNews(null);
    setNewsForm({
      title: '',
      category: 'Tin tức',
      summary: '',
      content: '',
      imageUrl: '/images/dthu/dthu-09.png',
      publishedAt: new Date().toISOString().slice(0, 10),
      isPublished: true,
      isFeatured: true,
      authorName: 'Khoa Công nghệ và Kỹ thuật',
    });
    setNewsOpen(true);
  }

  function openEditArticle(item: PortalNews) {
    setEditingNews(item);
    setNewsForm({
      title: item.title,
      category: item.category,
      summary: item.summary,
      content: item.content,
      imageUrl: item.imageUrl ?? '',
      publishedAt: item.publishedAt.slice(0, 10),
      isPublished: item.isPublished,
      isFeatured: item.isFeatured,
      authorName: item.authorName,
    });
    setNewsOpen(true);
  }

  async function submitNews() {
    if (!newsForm.title.trim() || savingNews) return;
    setSavingNews(true);
    try {
      await saveNews({
        ...newsForm,
        id: editingNews?.id,
        publishedAt: new Date(newsForm.publishedAt || Date.now()).toISOString(),
      });
      setNewsOpen(false);
    } catch {
      // runMutation đã hiển thị thông báo lỗi; giữ nguyên dialog để người dùng sửa lại.
    } finally {
      setSavingNews(false);
    }
  }

  function openNewPhoto() {
    setEditingPhoto(null);
    setPhotoForm({
      title: '',
      category: 'Sinh viên thực tập',
      caption: '',
      imageUrl: '/images/dthu/dthu-16.jpg',
      takenAt: '12/2026',
      isPublished: true,
      sortOrder: state.gallery.length + 1,
    });
    setPhotoOpen(true);
  }

  function openEditPhoto(item: GalleryPhoto) {
    setEditingPhoto(item);
    setPhotoForm({
      title: item.title,
      category: item.category,
      caption: item.caption,
      imageUrl: item.imageUrl,
      takenAt: item.takenAt ?? '',
      isPublished: item.isPublished,
      sortOrder: item.sortOrder,
    });
    setPhotoOpen(true);
  }

  async function submitPhoto() {
    if (!photoForm.title.trim() || !photoForm.imageUrl.trim() || savingPhoto) return;
    setSavingPhoto(true);
    try {
      await savePhoto({ ...photoForm, id: editingPhoto?.id });
      setPhotoOpen(false);
    } catch {
      // runMutation đã hiển thị thông báo lỗi; giữ nguyên dialog để người dùng sửa lại.
    } finally {
      setSavingPhoto(false);
    }
  }

  return (
    <AppPage
      wide
      title="Quản lý Tin tức & Thư viện ảnh"
      description="Biên tập tin tức thực tập, thông báo khoa và thư viện hình ảnh sinh viên ĐH Đồng Tháp hiển thị trên trang chủ."
      actions={
        tab === 'news' ? (
          <Button size="toolbar" onClick={openNewArticle}>
            <Plus /> Đăng tin mới
          </Button>
        ) : (
          <Button size="toolbar" onClick={openNewPhoto}>
            <Plus /> Thêm hình ảnh
          </Button>
        )
      }
    >
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Stat label="Tổng bài viết" value={state.news.length} unit="bài" />
        <Stat label="Đang hiển thị" value={state.news.filter((n) => n.isPublished).length} unit="bài" highlight />
        <Stat label="Hình ảnh thư viện" value={state.gallery.length} unit="ảnh" />
        <Stat label="Giảng viên hiển thị" value={state.lecturers.length} unit="GV" />
      </div>

      <div className="flex flex-wrap gap-2">
        <Button variant={tab === 'news' ? 'default' : 'outline'} size="sm" onClick={() => setTab('news')}>
          <Newspaper /> Tin tức &amp; Thông báo ({state.news.length})
        </Button>
        <Button variant={tab === 'gallery' ? 'default' : 'outline'} size="sm" onClick={() => setTab('gallery')}>
          <Camera /> Thư viện hình ảnh ({state.gallery.length})
        </Button>
      </div>

      {tab === 'news' ? (
        <Card>
          <CardHeader>
            <CardTitle>Danh sách tin tức &amp; thông báo</CardTitle>
          </CardHeader>
          <CardContent className="overflow-x-auto">
            <Table className="min-w-[52rem]">
              <TableHeader>
                <TableRow>
                  <TableHead>Bài viết</TableHead>
                  <TableHead>Danh mục</TableHead>
                  <TableHead>Ngày đăng</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {state.news.map((item) => (
                  <TableRow key={item.id}>
                    <TableCell>
                      <div className="flex items-center gap-3">
                        {item.imageUrl && (
                          <img
                            src={item.imageUrl}
                            alt=""
                            className="size-11 flex-none rounded-md border object-cover"
                          />
                        )}
                        <div className="min-w-0">
                          <div className="font-semibold text-foreground">{item.title}</div>
                          <div className="line-clamp-1 text-small text-muted-foreground">{item.summary}</div>
                        </div>
                      </div>
                    </TableCell>
                    <TableCell><Badge variant="info">{item.category}</Badge></TableCell>
                    <TableCell className="text-small text-muted-foreground">{formatDate(item.publishedAt)}</TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-1">
                        <Badge variant={item.isPublished ? 'success' : 'secondary'}>
                          {item.isPublished ? 'Đang hiện' : 'Đang ẩn'}
                        </Badge>
                        {item.isFeatured && <Badge variant="warning">Nổi bật</Badge>}
                      </div>
                    </TableCell>
                    <TableCell className="text-right">
                      <div className="inline-flex gap-1">
                        <Button
                          size="xs"
                          variant="ghost"
                          title={item.isPublished ? 'Ẩn bài viết' : 'Hiển thị'}
                          onClick={() => void saveNews({ ...item, isPublished: !item.isPublished }).catch(() => {})}
                        >
                          {item.isPublished ? <EyeOff className="size-3.5" /> : <Eye className="size-3.5" />}
                        </Button>
                        <Button size="xs" variant="ghost" onClick={() => openEditArticle(item)}>
                          <Pencil className="size-3.5" />
                        </Button>
                        <Button size="xs" variant="ghost" onClick={() => void deleteNews(item.id).catch(() => {})}>
                          <Trash2 className="size-3.5 text-destructive" />
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </CardContent>
        </Card>
      ) : (
        <Card>
          <CardHeader>
            <CardTitle>Thư viện hình ảnh sinh viên thực tập &amp; ĐH Đồng Tháp</CardTitle>
          </CardHeader>
          <CardContent className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {state.gallery.map((photo) => (
              <div key={photo.id} className="overflow-hidden rounded-xl border bg-card">
                <div className="aspect-[16/10] w-full overflow-hidden bg-muted">
                  <img src={photo.imageUrl} alt={photo.title} className="size-full object-cover" />
                </div>
                <div className="grid gap-2 p-3">
                  <div className="flex items-center justify-between gap-2">
                    <Badge variant="secondary">{photo.category}</Badge>
                    <Badge variant={photo.isPublished ? 'success' : 'secondary'}>
                      {photo.isPublished ? 'Đang hiện' : 'Đang ẩn'}
                    </Badge>
                  </div>
                  <strong className="line-clamp-1 text-body font-semibold">{photo.title}</strong>
                  <p className="m-0 line-clamp-2 text-small text-muted-foreground">{photo.caption}</p>
                  <div className="flex items-center justify-end gap-1 border-t pt-2">
                    <Button
                      size="xs"
                      variant="ghost"
                      onClick={() => void savePhoto({ ...photo, isPublished: !photo.isPublished }).catch(() => {})}
                    >
                      {photo.isPublished ? <EyeOff className="size-3.5" /> : <Eye className="size-3.5" />}
                    </Button>
                    <Button size="xs" variant="ghost" onClick={() => openEditPhoto(photo)}>
                      <Pencil className="size-3.5" />
                    </Button>
                    <Button size="xs" variant="ghost" onClick={() => void deletePhoto(photo.id).catch(() => {})}>
                      <Trash2 className="size-3.5 text-destructive" />
                    </Button>
                  </div>
                </div>
              </div>
            ))}
          </CardContent>
        </Card>
      )}

      {/* Dialog Thêm/Sửa Tin tức */}
      <Dialog open={newsOpen} onOpenChange={setNewsOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle>{editingNews ? 'Chỉnh sửa bài viết' : 'Đăng tin tức / thông báo mới'}</DialogTitle>
            <DialogDescription>Bài viết sẽ hiển thị trên trang chủ và chuyên mục Tin tức.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Tiêu đề" htmlFor="news-title" required className="sm:col-span-2">
              <Input
                id="news-title"
                value={newsForm.title}
                onChange={(e) => setNewsForm((f) => ({ ...f, title: e.target.value }))}
              />
            </Field>
            <Field label="Danh mục" htmlFor="news-cat">
              <NativeSelect
                id="news-cat"
                value={newsForm.category}
                onChange={(e) =>
                  setNewsForm((f) => ({ ...f, category: e.target.value as PortalNews['category'] }))
                }
              >
                <option value="Tin tức">Tin tức</option>
                <option value="Thông báo">Thông báo</option>
                <option value="Sự kiện">Sự kiện</option>
                <option value="Hội thảo">Hội thảo</option>
              </NativeSelect>
            </Field>
            <Field label="Ngày đăng" htmlFor="news-date">
              <Input
                id="news-date"
                type="date"
                value={newsForm.publishedAt}
                onChange={(e) => setNewsForm((f) => ({ ...f, publishedAt: e.target.value }))}
              />
            </Field>
            <Field label="Ảnh đại diện (URL hoặc chọn mẫu DThU)" htmlFor="news-img" className="sm:col-span-2">
              <div className="grid gap-2">
                <Input
                  id="news-img"
                  value={newsForm.imageUrl ?? ''}
                  onChange={(e) => setNewsForm((f) => ({ ...f, imageUrl: e.target.value }))}
                />
                <div className="flex flex-wrap gap-1.5">
                  {DTHU_IMAGE_PRESETS.map((src, i) => (
                    <button
                      key={src}
                      type="button"
                      onClick={() => setNewsForm((f) => ({ ...f, imageUrl: src }))}
                      className="cursor-pointer overflow-hidden rounded border p-0 hover:border-primary"
                    >
                      <img src={src} alt={`DThU ${i + 1}`} className="size-10 object-cover" />
                    </button>
                  ))}
                </div>
              </div>
            </Field>
            <Field label="Tóm tắt" htmlFor="news-sum" className="sm:col-span-2">
              <Textarea
                id="news-sum"
                value={newsForm.summary}
                onChange={(e) => setNewsForm((f) => ({ ...f, summary: e.target.value }))}
              />
            </Field>
            <Field label="Nội dung chi tiết" htmlFor="news-body" className="sm:col-span-2">
              <Textarea
                id="news-body"
                className="min-h-28"
                value={newsForm.content}
                onChange={(e) => setNewsForm((f) => ({ ...f, content: e.target.value }))}
              />
            </Field>
            <label className="flex items-center gap-2 text-body">
              <Checkbox
                checked={newsForm.isPublished}
                onCheckedChange={(v) => setNewsForm((f) => ({ ...f, isPublished: Boolean(v) }))}
              />
              Hiển thị công khai
            </label>
            <label className="flex items-center gap-2 text-body">
              <Checkbox
                checked={newsForm.isFeatured}
                onCheckedChange={(v) => setNewsForm((f) => ({ ...f, isFeatured: Boolean(v) }))}
              />
              Ghim nổi bật trang chủ
            </label>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setNewsOpen(false)} disabled={savingNews}>Hủy</Button>
            <Button onClick={() => void submitNews()} disabled={savingNews}>
              {savingNews ? 'Đang lưu...' : editingNews ? 'Lưu thay đổi' : 'Đăng bài'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Dialog Thêm/Sửa Hình ảnh */}
      <Dialog open={photoOpen} onOpenChange={setPhotoOpen}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>{editingPhoto ? 'Chỉnh sửa hình ảnh' : 'Thêm hình ảnh mới'}</DialogTitle>
            <DialogDescription>Hiển thị trong Thư viện hình ảnh sinh viên thực tập &amp; DThU.</DialogDescription>
          </DialogHeader>
          <div className="grid gap-3">
            <Field label="Tiêu đề ảnh" htmlFor="ph-title" required>
              <Input
                id="ph-title"
                value={photoForm.title}
                onChange={(e) => setPhotoForm((f) => ({ ...f, title: e.target.value }))}
              />
            </Field>
            <Field label="Chủ đề" htmlFor="ph-cat">
              <NativeSelect
                id="ph-cat"
                value={photoForm.category}
                onChange={(e) =>
                  setPhotoForm((f) => ({ ...f, category: e.target.value as GalleryPhoto['category'] }))
                }
              >
                <option value="Sinh viên thực tập">Sinh viên thực tập</option>
                <option value="Hoạt động khoa">Hoạt động khoa</option>
                <option value="Khuôn viên DThU">Khuôn viên DThU</option>
                <option value="Hội thảo & Doanh nghiệp">Hội thảo &amp; Doanh nghiệp</option>
              </NativeSelect>
            </Field>
            <Field label="Đường dẫn ảnh" htmlFor="ph-url" required>
              <div className="grid gap-2">
                <Input
                  id="ph-url"
                  value={photoForm.imageUrl}
                  onChange={(e) => setPhotoForm((f) => ({ ...f, imageUrl: e.target.value }))}
                />
                <div className="flex flex-wrap gap-1.5">
                  {DTHU_IMAGE_PRESETS.map((src, i) => (
                    <button
                      key={src}
                      type="button"
                      onClick={() => setPhotoForm((f) => ({ ...f, imageUrl: src }))}
                      className="cursor-pointer overflow-hidden rounded border p-0 hover:border-primary"
                    >
                      <img src={src} alt={`DThU ${i + 1}`} className="size-10 object-cover" />
                    </button>
                  ))}
                </div>
              </div>
            </Field>
            <Field label="Mô tả ngắn" htmlFor="ph-cap">
              <Textarea
                id="ph-cap"
                value={photoForm.caption}
                onChange={(e) => setPhotoForm((f) => ({ ...f, caption: e.target.value }))}
              />
            </Field>
            <label className="flex items-center gap-2 text-body">
              <Checkbox
                checked={photoForm.isPublished}
                onCheckedChange={(v) => setPhotoForm((f) => ({ ...f, isPublished: Boolean(v) }))}
              />
              Hiển thị công khai
            </label>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setPhotoOpen(false)} disabled={savingPhoto}>Hủy</Button>
            <Button onClick={() => void submitPhoto()} disabled={savingPhoto}>
              {savingPhoto ? 'Đang lưu...' : editingPhoto ? 'Lưu' : 'Thêm ảnh'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </AppPage>
  );
}
