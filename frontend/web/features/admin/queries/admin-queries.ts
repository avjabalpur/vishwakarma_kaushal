import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type {
  AdminCategory,
  AdminRegion,
  AdminSetting,
  AdminStats,
  AdminUserDetail,
  AdminUserListItem,
  ApplicationDetail,
  ApplicationQueueItem,
  AuditLogItem,
  Paged,
  PermissionDto,
  RoleDto,
} from "../types/admin";

/**
 * Server-side reads for the admin panel. They return null when the API refuses (e.g. 403 for a missing permission),
 * so pages can show a friendly message instead of failing. The API is the security boundary.
 */
export async function getAdminStats(): Promise<AdminStats | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/stats");
  return data ?? null;
}

export async function getAdminUsers(filters: {
  search?: string;
  role?: string;
  status?: string;
  page?: number;
}): Promise<Paged<AdminUserListItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/users", {
    params: { query: { ...filters, pageSize: 20 } },
  });
  return (data as Paged<AdminUserListItem> | undefined) ?? null;
}

export async function getAdminUser(id: string): Promise<AdminUserDetail | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/users/{id}", { params: { path: { id } } });
  return data ?? null;
}

export async function getRoles(): Promise<RoleDto[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/roles");
  return data ?? null;
}

export async function getPermissions(): Promise<PermissionDto[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/permissions");
  return data ?? null;
}

export async function getAdminCategories(): Promise<AdminCategory[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/categories");
  return data ?? null;
}

export async function getAdminRegions(): Promise<AdminRegion[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/regions");
  return data ?? null;
}

export async function getAdminSettings(): Promise<AdminSetting[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/settings");
  return data ?? null;
}

export async function getAuditLog(page?: number): Promise<Paged<AuditLogItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/audit", {
    params: { query: { page, pageSize: 25 } },
  });
  return (data as Paged<AuditLogItem> | undefined) ?? null;
}

export async function getApplications(filters: {
  status?: string;
  page?: number;
}): Promise<Paged<ApplicationQueueItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/verification/applications", {
    params: { query: { ...filters, pageSize: 20 } },
  });
  return (data as Paged<ApplicationQueueItem> | undefined) ?? null;
}

export async function getApplication(id: string): Promise<ApplicationDetail | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/verification/applications/{id}", { params: { path: { id } } });
  return data ?? null;
}
