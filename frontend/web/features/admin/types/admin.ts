import type { components } from "@/services/api/schema";
import type { ListParams } from "@/lib/list-query";

type Schemas = components["schemas"];

export type AdminStats = Schemas["AdminStats"];
export type AdminUserListItem = Schemas["AdminUserListItem"];
export type AdminUserDetail = Schemas["AdminUserDetail"];
export type RoleDto = Schemas["RoleDto"];
export type PermissionDto = Schemas["PermissionDto"];
export type AdminCategory = Schemas["AdminCategory"];
export type AuditLogItem = Schemas["AuditLogItem"];

export type Paged<T> = { items: T[]; page: number; pageSize: number; totalCount: number };
export type ApplicationQueueItem = Schemas["ApplicationQueueItem"];
export type ApplicationDetail = Schemas["ApplicationDetail"];
export type AdminSetting = Schemas["AppSettingDto"];
export type AdminRegion = Schemas["AdminRegion"];
export type AdminRegionServices = Schemas["AdminRegionServices"];
export type AdminRegionService = Schemas["AdminRegionService"];
export type AdminProviderListItem = Schemas["AdminProviderListItem"];
export type AdminAccountTypeRequest = Schemas["AdminAccountTypeRequest"];
export type AdminVisitFeeRequest = Schemas["AdminVisitFeeRequest"];
export type AdminProviderDetail = Schemas["AdminProviderDetail"];
export type AdminEvidenceType = Schemas["AdminEvidenceType"];
export type ProviderFilters = ListParams & {
  status?: string;
  regionId?: string;
  categoryId?: string;
  followUp?: string;
  page?: number;
};
