export type WorkMode = 'ONSITE' | 'HYBRID' | 'REMOTE';
export interface StudentMatch { studentUserId:string; fullName:string; studentCode:string; majorCode:string; skillCodes:string[]; preferredProvinceCodes:string[]; preferredWorkModes:WorkMode[]; preferredStartDate:string|null; preferredDurationWeeks:number|null; profileComplete:boolean }
export interface PreferredLocation {provinceCode:string;cityCodes:string[]}
export interface Profile extends StudentMatch {yearOfStudy:number;yearOfStudyOther?:string|null;preferredLocations?:PreferredLocation[]|null; bio:string; defaultCvId:string|null; version:number}
export interface ProfileInput {fullName:string; majorCode:string; yearOfStudy:number;yearOfStudyOther?:string|null;preferredLocations?:PreferredLocation[]; bio:string; skillCodes:string[]; preferredProvinceCodes:string[]; preferredWorkModes:WorkMode[]; preferredStartDate:string|null; preferredDurationWeeks:number|null; expectedVersion:number}
export interface CvRef {cvId:string;studentUserId:string;originalFilename:string;sizeBytes:number;createdAt:string;archivedAt:string|null}
export interface OwnerCv extends CvRef {displayName?:string|null;privateNote?:string|null}
export interface CvMetadataInput {displayName:string|null;privateNote:string|null;expectedVersion:number}
export interface CvUsage {cvId:string;isReferenced:boolean;canDelete:boolean}
export interface Page<T> {items:T[];page:number;pageSize:number;totalItems:number}
export interface CatalogItem {code:string;label:string}
export interface CityCatalogItem extends CatalogItem {provinceCode:string}
export interface Catalogs {majors:CatalogItem[];skills:CatalogItem[];provinces:CatalogItem[];cities?:CityCatalogItem[]}
export interface ApiErrorBody {code:string;message:string;details:unknown;traceId:string}
