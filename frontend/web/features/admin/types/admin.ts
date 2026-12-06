import type { components } from "@/services/api/schema";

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
