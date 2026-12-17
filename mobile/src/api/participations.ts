import { api } from './client';
import type {
  CertificateDto,
  InternshipDto,
  MeetingDto,
  NotificationListResponse,
  PagedResult,
  WeeklyLogDto,
} from './types';

export const participationsApi = {
  internships: (pageSize = 30) =>
    api.get<PagedResult<InternshipDto>>(`/api/internships?pageSize=${pageSize}`),

  internshipDetail: (id: string) => api.get<InternshipDto>(`/api/internships/${id}`),

  logs: (internshipId: string) =>
    api.get<WeeklyLogDto[]>(`/api/internships/${internshipId}/logs`),

  meetings: (internshipId: string) =>
    api.get<MeetingDto[]>(`/api/internships/${internshipId}/meetings`),

  notifications: (unreadOnly = false, take = 30) =>
    api.get<NotificationListResponse>(`/api/notifications?unreadOnly=${unreadOnly}&take=${take}`),

  markAllNotificationsRead: () => api.post<void>('/api/notifications/read'),

  certificates: () => api.get<CertificateDto[]>('/api/certificates'),
};
