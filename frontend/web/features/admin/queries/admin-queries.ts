import "server-only";
import { getTranslations } from "next-intl/server";
import { notFound } from "next/navigation";
import { parsePublicSettings, type PublicSettings } from "@/features/settings";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import type {
  AdminCategory,
  AdminEvidenceType,
  AdminProviderDetail,
  AdminProviderListItem,
  ProviderFilters,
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
  AdminAccountTypeRequest,
  AdminVisitFeeRequest,
} from "../types/admin";

/**
 * Server-side reads for the admin panel. They return null when the API refuses (e.g. 403 for a missing permission),
 * so pages can show a friendly message instead of failing; one record that does not exist shows the not-found page.
 * The API is the security boundary.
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
    params: { query: { ...filters } },
  });
  return (data as Paged<AdminUserListItem> | undefined) ?? null;
}

export async function getAdminUser(id: string): Promise<AdminUserDetail | null> {
  const { data, response } = await (
    await getServerApi()
  ).GET("/api/v1/admin/users/{id}", { params: { path: { id } } });
  if (response.status === 404) notFound();
  return data ?? null;
}

/** Built-in roles come in the page's language; roles added by an admin keep the text they were given. */
export async function getRoles(): Promise<RoleDto[] | null> {
  const [{ data }, t] = await Promise.all([
    (await getServerApi()).GET("/api/v1/admin/roles"),
    getTranslations("admin.systemRoles"),
  ]);
  return (
    data?.map((role) =>
      role.isSystem && t.has(`${role.code}.name` as never)
        ? {
            ...role,
            name: t(`${role.code}.name` as never),
            description: t(`${role.code}.description` as never),
          }
        : role,
    ) ?? null
  );
}

export async function getPermissions(): Promise<PermissionDto[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/permissions");
  return data ?? null;
}

export async function getAdminCategories(): Promise<AdminCategory[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/categories");
  return data ?? null;
}

/** Current settings read live (not the website's cached copy), so admin screens always match what the API enforces. */
export async function getLiveSettings(): Promise<PublicSettings> {
  const { data } = await (await getServerApi()).GET("/api/v1/settings");
  return parsePublicSettings(data as Record<string, unknown> | undefined);
}

export async function getAdminProviders(
  filters: ProviderFilters,
): Promise<Paged<AdminProviderListItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/providers", {
    params: { query: { ...filters } },
  });
  return (data as Paged<AdminProviderListItem> | undefined) ?? null;
}

export async function getAdminProvider(id: string): Promise<AdminProviderDetail | null> {
  const { data, response } = await (
    await getServerApi()
  ).GET("/api/v1/admin/providers/{id}", { params: { path: { id } } });
  if (response.status === 404) notFound();
  return data ?? null;
}

export async function getEvidenceTypes(): Promise<AdminEvidenceType[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/evidence-types");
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

export async function getAuditLog(list: ListParams = {}, page?: number): Promise<Paged<AuditLogItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/audit", {
    params: { query: { ...list, page } },
  });
  return (data as Paged<AuditLogItem> | undefined) ?? null;
}

export async function getAccountTypeRequests(
  filters: ListParams & {
    status?: string;
    page?: number;
  },
): Promise<Paged<AdminAccountTypeRequest> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/account-type-requests", {
    params: { query: { ...filters } },
  });
  return (data as Paged<AdminAccountTypeRequest> | undefined) ?? null;
}

export async function getVisitFeeRequests(
  filters: ListParams & {
    status?: string;
    page?: number;
  },
): Promise<Paged<AdminVisitFeeRequest> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/visit-fee-requests", {
    params: { query: { ...filters } },
  });
  return (data as Paged<AdminVisitFeeRequest> | undefined) ?? null;
}

export async function getApplications(
  filters: ListParams & {
    status?: string;
    page?: number;
  },
): Promise<Paged<ApplicationQueueItem> | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/verification/applications", {
    params: { query: { ...filters } },
  });
  return (data as Paged<ApplicationQueueItem> | undefined) ?? null;
}

export async function getApplication(id: string): Promise<ApplicationDetail | null> {
  const { data, response } = await (
    await getServerApi()
  ).GET("/api/v1/admin/verification/applications/{id}", { params: { path: { id } } });
  if (response.status === 404) notFound();
  return data ?? null;
}
