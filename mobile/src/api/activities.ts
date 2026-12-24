import { api } from './client';
import type { FormTemplateDto, PeriodDto, PublicPortalDto, VerifyResultDto } from './types';

export const activitiesApi = {
  portal: () => api.get<PublicPortalDto>('/api/public/portal'),

  openPeriods: () => api.get<PeriodDto[]>('/api/public/periods'),

  periods: () => api.get<PeriodDto[]>('/api/periods'),

  forms: () => api.get<FormTemplateDto[]>('/api/forms'),

  verifyRecord: (recordId: string) =>
    api.get<VerifyResultDto>(`/api/public/verify/${encodeURIComponent(recordId)}`),

  verifyHash: (recordId: string, dataHash: string) =>
    api.post<VerifyResultDto>('/api/public/verify', { recordId, dataHash }),
};
