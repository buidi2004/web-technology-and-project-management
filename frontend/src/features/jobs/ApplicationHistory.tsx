import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { api } from '@/lib/api';

const eventLabels: Record<string, string> = {
  Submitted: 'Đã nộp đơn',
  Resubmitted: 'Đã nộp lại',
  UnderReview: 'Đang xem xét',
  Interview: 'Đã đặt lịch phỏng vấn',
  Offered: 'Doanh nghiệp đã gửi đề nghị',
  Accepted: 'Sinh viên đã nhận đề nghị',
  Rejected: 'Doanh nghiệp đã từ chối',
  Withdrawn: 'Sinh viên đã rút đơn',
  AutoWithdrawn: 'Hệ thống đã rút đơn',
  Declined: 'Sinh viên đã từ chối đề nghị',
  Expired: 'Đề nghị đã hết hạn',
};

type History = Awaited<ReturnType<typeof api.applicationHistory>>;

export function ApplicationHistory({ applicationId }: { applicationId: string }) {
  const [expanded, setExpanded] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [result, setResult] = useState<{ id: string; attempt: number; data?: History }>();

  useEffect(() => {
    if (!expanded) return;
    let active = true;
    api.applicationHistory(applicationId).then(data => {
      if (active) setResult({ id: applicationId, attempt, data });
    }).catch(() => {
      if (active) setResult({ id: applicationId, attempt });
    });
    return () => { active = false; };
  }, [applicationId, expanded, attempt]);

  const current = result?.id === applicationId && result.attempt === attempt ? result : undefined;
  return (
    <div className="space-y-2 rounded-md border px-3 py-2 text-small">
      <Button size="xs" variant="ghost" aria-expanded={expanded} onClick={() => setExpanded(!expanded)}>
        {expanded ? 'Ẩn lịch sử' : 'Xem lịch sử xử lý'}
      </Button>
      {expanded && (
        !current ? <p role="status">Đang tải lịch sử…</p>
          : !current.data ? <p role="alert">Chưa tải được lịch sử. <Button size="xs" onClick={() => setAttempt(attempt + 1)}>Thử lại</Button></p>
            : current.data.length === 0 ? <p>Chưa có sự kiện được ghi cho đơn này.</p>
              : <ol className="max-h-44 space-y-2 overflow-y-auto" aria-label="Các mốc xử lý đơn">
                {current.data.map((item, index) => (
                  <li key={`${item.event}-${item.createdAt}-${index}`} className="border-l pl-2">
                    <p className="font-medium">{eventLabels[item.event] ?? item.event}</p>
                    <time dateTime={item.createdAt} className="text-muted-foreground">
                      {new Date(item.createdAt).toLocaleString('vi-VN')}
                    </time>
                    {item.reason && <p className="break-words">{item.reason}</p>}
                  </li>
                ))}
              </ol>
      )}
    </div>
  );
}
