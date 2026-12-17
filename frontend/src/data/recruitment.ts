import type { Company, InternshipType, JobPost, WorkMode } from './types';

export function mapJob(job: Record<string, unknown>): JobPost {
  // Form đăng tin lưu quyền lợi thành một mục trong mô tả theo DTO chung.
  const text = String(job.description ?? '');
  const marker = '\n\nQuyền lợi\n';
  const section = text.lastIndexOf(marker);
  return {
    id: String(job.id),
    code: String(job.id).slice(0, 8).toUpperCase(),
    companyId: String(job.companyId),
    companyName: String(job.companyName ?? ''),
    companyLogo: job.companyLogo ? String(job.companyLogo) : undefined,
    periodId: String(job.periodId),
    title: String(job.title ?? ''),
    type: String(job.internshipType ?? 'TTCS').toUpperCase() as InternshipType,
    field: String(job.major ?? ''),
    description: section < 0 ? text : text.slice(0, section),
    requirements: String(job.requirements ?? ''),
    benefits: section < 0 ? '' : text.slice(section + marker.length),
    quota: Number(job.quota ?? 0),
    accepted: Number(job.acceptedCount ?? 0),
    location: String(job.location ?? ''),
    rejectReason: job.rejectionReason ? String(job.rejectionReason) : undefined,
    mode: job.workMode === 'Remote' ? 'online' : String(job.workMode ?? 'Onsite').toLowerCase() as WorkMode,
    allowance: String(job.allowance ?? ''),
    deadline: String(job.deadline ?? ''),
    status: ((): JobPost['status'] => {
      const s = String(job.status ?? 'Open').toLowerCase();
      if (s === 'quotareached') return 'full';
      if (s === 'pendingapproval') return 'pending';
      return s as JobPost['status'];
    })(),
    createdAt: String(job.createdAt ?? ''),
  };
}

export function mapCompany(c: Record<string, unknown>): Company {
  const name = String(c.name ?? 'Doanh nghiệp');
  const rep = String(c.representativeName || 'Bộ phận Tuyển dụng Nhân sự');
  return {
    id: String(c.id),
    name,
    shortName: name.replace(/^Công ty\s+(TNHH|Cổ phần)\s+/i, '').slice(0, 24) || name,
    taxCode: String(c.taxCode || 'Đang cập nhật'),
    address: String(c.address || 'Việt Nam'),
    field: String(c.industry || 'Đa ngành nghề'),
    size: String(c.companySize || 'Doanh nghiệp đối tác ĐH Đồng Tháp'),
    website: String(c.website ?? ''),
    description: String(c.description || `${name} — Doanh nghiệp đối tác tiếp nhận sinh viên thực tập Trường Đại học Đồng Tháp.`),
    representative: rep,
    contactName: rep,
    contactEmail: String(c.contactEmail ?? ''),
    contactPhone: String(c.contactPhone ?? ''),
    proofDocumentUrl: c.proofDocumentUrl ? String(c.proofDocumentUrl) : undefined,
    note: c.verifyNote ? String(c.verifyNote) : undefined,
    status: String(c.verifyStatus ?? 'Verified').toLowerCase() as Company['status'],
    logoText: name.slice(0, 2).toUpperCase(),
    logoUrl: c.logoUrl ? String(c.logoUrl) : undefined,
  };
}
