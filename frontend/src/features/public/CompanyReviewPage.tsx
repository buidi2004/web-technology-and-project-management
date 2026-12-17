import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ClipboardCheck, Clock, FileWarning } from 'lucide-react';
import { Field } from '@/components/shared';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { api, type CompanyReview } from '@/lib/api';

export function CompanyReviewPage() {
  const [review, setReview] = useState<CompanyReview>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const rejected = review?.status === 'Rejected';

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    const credentials = { identifier: String(data.get('email')).trim(), password: String(data.get('password')) };
    setBusy(true);
    setError('');
    try {
      if (rejected) {
        const file = data.get('proof');
        if (!(file instanceof File) || !file.size || file.size > 5 * 1024 * 1024 || !/\.(pdf|png|jpe?g)$/i.test(file.name)) {
          throw new Error('Chọn tệp PDF, JPG hoặc PNG có nội dung, tối đa 5 MB.');
        }
        const proof = await api.upload(file, 'company');
        setReview(await api.resubmitCompany({ ...credentials, proofDocumentUrl: proof.url }));
        form.reset();
      } else {
        const result = await api.companyReview(credentials);
        setReview(result);
        if (result.status === 'Pending') form.reset();
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Chưa kết nối được máy chủ. Vui lòng thử lại.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="mx-auto w-full max-w-xl px-4 py-10">
      <Card>
        <CardHeader className="gap-2">
          <ClipboardCheck className="size-7 text-primary" aria-hidden />
          <CardTitle>Tra cứu hồ sơ doanh nghiệp</CardTitle>
          <p className="m-0 text-body text-muted-foreground">Dùng email và mật khẩu đã đăng ký để xem kết quả xét duyệt.</p>
        </CardHeader>
        <CardContent>
          <form className="grid gap-4" onSubmit={submit}>
            {review && (
              <div role="status" className="grid gap-2 rounded-lg border bg-secondary/50 p-4 text-body wrap-anywhere">
                <strong>{review.name} · MST {review.taxCode}</strong>
                {rejected ? <>
                  <span className="flex items-center gap-2 font-semibold text-destructive"><FileWarning className="size-4" /> Hồ sơ bị từ chối</span>
                  <div className="whitespace-pre-wrap">{review.note}</div>
                </> : <span className="flex items-center gap-2 text-primary"><Clock className="size-4" /> Hồ sơ đang chờ Giáo vụ xét duyệt</span>}
              </div>
            )}
            <div hidden={!!review} className={review ? 'hidden' : 'grid gap-4'}>
              <Field label="Email đăng ký" htmlFor="review-email" required>
                <Input id="review-email" name="email" type="email" autoComplete="username" required readOnly={busy || !!review} />
              </Field>
              <Field label="Mật khẩu" htmlFor="review-password" required>
                <Input id="review-password" name="password" type="password" autoComplete="current-password" required readOnly={busy || !!review} />
              </Field>
            </div>
            {rejected && (
              <Field label="Giấy tờ thay thế" htmlFor="review-file" hint="PDF, JPG hoặc PNG, tối đa 5 MB. Giữ nguyên tài khoản và mã số thuế." required>
                <Input id="review-file" name="proof" type="file" accept=".pdf,.jpg,.jpeg,.png" required disabled={busy} />
              </Field>
            )}
            {error && <p role="alert" className="m-0 text-body text-destructive">{error}</p>}
            {(!review || rejected) && <Button disabled={busy} type="submit">{busy ? 'Đang xử lý…' : rejected ? 'Gửi lại hồ sơ' : 'Tra cứu hồ sơ'}</Button>}
            {review && <Button type="reset" disabled={busy} variant="outline" onClick={() => { setError(''); setReview(undefined); }}>Tra cứu lại</Button>}
            <Link className="text-center text-body font-semibold text-primary" to="/dang-nhap">Về trang đăng nhập</Link>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
