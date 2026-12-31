import { Badge } from '@/components/ui/badge';
import {
  applicationStatusLabels,
  certificateStatusLabels,
  companyStatusLabels,
  internshipStatusLabels,
  logStatusLabels,
  periodStatusLabels,
  postStatusLabels,
  reportStatusLabels,
} from '@/lib/format';
import type {
  ApplicationStatus,
  CertificateStatus,
  CompanyStatus,
  InternshipStatus,
  LogStatus,
  PeriodStatus,
  PostStatus,
  ReportStatus,
} from '@/data/types';

type Variant = 'default' | 'secondary' | 'outline' | 'destructive' | 'warning' | 'success' | 'info' | 'violet';

const appVariant: Record<ApplicationStatus, Variant> = {
  sent: 'outline',
  review: 'info',
  interview: 'violet',
  offer: 'warning',
  accepted: 'success',
  rejected: 'destructive',
  withdrawn: 'secondary',
  expired: 'secondary',
};

const internVariant: Record<InternshipStatus, Variant> = {
  draft: 'secondary',
  waiting_assignment: 'violet',
  pending: 'warning',
  revision: 'warning',
  approved: 'info',
  active: 'success',
  grading: 'info',
  passed: 'success',
  failed: 'destructive',
  rejected: 'destructive',
  cancelled: 'secondary',
};

const postVariant: Record<PostStatus, Variant> = {
  draft: 'secondary',
  pending: 'warning',
  open: 'success',
  full: 'info',
  expired: 'secondary',
  closed: 'secondary',
  rejected: 'destructive',
};

const logVariant: Record<LogStatus, Variant> = {
  submitted: 'warning',
  late: 'warning',
  approved: 'success',
  revision: 'destructive',
  confirmed: 'success',
};

const reportVariant: Record<ReportStatus, Variant> = {
  pending: 'warning',
  approved: 'success',
  revision: 'destructive',
  locked: 'info',
};

const certVariant: Record<CertificateStatus, Variant> = {
  queued: 'warning',
  sent: 'info',
  confirmed: 'success',
  failed: 'destructive',
  revoked: 'destructive',
};

const companyVariant: Record<CompanyStatus, Variant> = {
  pending: 'warning',
  verified: 'success',
  locked: 'destructive',
  rejected: 'destructive',
};

const periodVariant: Record<PeriodStatus, Variant> = {
  upcoming: 'outline',
  open: 'success',
  closed: 'secondary',
};

export function ApplicationStatusBadge({ status }: { status: ApplicationStatus }) {
  return <Badge variant={appVariant[status]} dot>{applicationStatusLabels[status]}</Badge>;
}

export function InternshipStatusBadge({ status }: { status: InternshipStatus }) {
  return <Badge variant={internVariant[status]} dot>{internshipStatusLabels[status]}</Badge>;
}

export function PostStatusBadge({ status }: { status: PostStatus }) {
  return <Badge variant={postVariant[status]} dot>{postStatusLabels[status]}</Badge>;
}

export function LogStatusBadge({ status }: { status: LogStatus }) {
  return <Badge variant={logVariant[status]}>{logStatusLabels[status]}</Badge>;
}

export function ReportStatusBadge({ status }: { status: ReportStatus }) {
  return <Badge variant={reportVariant[status]}>{reportStatusLabels[status]}</Badge>;
}

export function CertificateStatusBadge({ status }: { status: CertificateStatus }) {
  return <Badge variant={certVariant[status]} dot>{certificateStatusLabels[status]}</Badge>;
}

export function CompanyStatusBadge({ status }: { status: CompanyStatus }) {
  return <Badge variant={companyVariant[status]} dot>{companyStatusLabels[status]}</Badge>;
}

export function PeriodStatusBadge({ status }: { status: PeriodStatus }) {
  return <Badge variant={periodVariant[status]} dot>{periodStatusLabels[status]}</Badge>;
}
