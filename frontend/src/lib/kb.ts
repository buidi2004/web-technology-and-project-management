import type { KbDocument, KbVisibilityRole } from '@/data/types';
import type { ApiChatRole, KbDocumentDto, KbDocumentInput } from '@/lib/api';

const toApi: Record<KbVisibilityRole, ApiChatRole> = {
  public: 'Guest',
  student: 'Student',
  lecturer: 'Lecturer',
  employer: 'CompanyMember',
  admin: 'Admin',
};

const fromApi: Record<string, KbVisibilityRole> = {
  Guest: 'public',
  Student: 'student',
  Lecturer: 'lecturer',
  CompanyMember: 'employer',
  Admin: 'admin',
};

export function kbRoleToApi(role: KbVisibilityRole): ApiChatRole {
  return toApi[role];
}

export function kbRoleFromApi(role: string): KbVisibilityRole {
  return fromApi[role] ?? 'public';
}

export function mapKbDocument(dto: KbDocumentDto): KbDocument {
  return {
    id: String(dto.id),
    title: dto.title ?? '',
    category: dto.category ?? 'Quy chế',
    visibilityRoles: (dto.visibilityRoles ?? []).map(kbRoleFromApi),
    fileName: dto.fileName ?? '',
    fileUrl: dto.fileUrl ?? undefined,
    summary: dto.summary ?? '',
    content: dto.content ?? '',
    isActive: Boolean(dto.isActive),
    chunkCount: typeof dto.chunkCount === 'number' ? dto.chunkCount : undefined,
    embeddingModel: dto.embeddingModel ?? undefined,
    indexedAt: dto.indexedAt ?? undefined,
    updatedBy: dto.updatedByName ?? '',
    updatedAt: dto.updatedAt ?? new Date().toISOString(),
  };
}

export function toKbDocumentInput(doc: Pick<KbDocument, 'title' | 'category' | 'visibilityRoles' | 'summary' | 'content' | 'fileName' | 'isActive'>): KbDocumentInput {
  return {
    title: doc.title.trim(),
    category: doc.category,
    visibilityRoles: doc.visibilityRoles.map(kbRoleToApi),
    summary: doc.summary,
    content: doc.content,
    fileName: doc.fileName,
    isActive: doc.isActive,
  };
}
