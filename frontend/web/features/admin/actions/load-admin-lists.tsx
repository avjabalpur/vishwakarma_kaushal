"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { AccountTypeRequestItems } from "../components/account-type-requests-list";
import { ApplicationItems } from "../components/applications-list";
import { AuditItems } from "../components/audit-items";
import { ProviderItems, type ProviderBadges } from "../components/providers-list";
import { UserItems, type UserFilters } from "../components/users-list";
import { VisitFeeRequestItems } from "../components/visit-fee-requests-list";
import {
  getAccountTypeRequests,
  getAdminProviders,
  getAdminUsers,
  getApplications,
  getAuditLog,
  getVisitFeeRequests,
} from "../queries/admin-queries";
import type { ProviderFilters } from "../types/admin";

// The next page of each admin list, rendered. The API checks the admin's permissions; null means it failed.

export async function loadAdminUsers(
  filters: UserFilters,
  roleNames: Record<string, string>,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminUsers({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result
    ? { items: <UserItems items={result.items} roleNames={roleNames} />, hasMore: hasNextPage(result) }
    : null;
}

export async function loadAdminProviders(
  filters: ProviderFilters,
  show: ProviderBadges,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminProviders({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result
    ? { items: <ProviderItems items={result.items} show={show} />, hasMore: hasNextPage(result) }
    : null;
}

export async function loadApplications(
  status: string | undefined,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  const result = await getApplications({ status, ...list, page: toPageNumber(page) }).catch(() => null);
  return result ? { items: <ApplicationItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}

export async function loadAccountTypeRequests(
  status: string | undefined,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  const result = await getAccountTypeRequests({ status, ...list, page: toPageNumber(page) }).catch(
    () => null,
  );
  return result
    ? { items: <AccountTypeRequestItems items={result.items} />, hasMore: hasNextPage(result) }
    : null;
}

export async function loadVisitFeeRequests(
  status: string | undefined,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  const result = await getVisitFeeRequests({ status, ...list, page: toPageNumber(page) }).catch(() => null);
  return result
    ? { items: <VisitFeeRequestItems items={result.items} />, hasMore: hasNextPage(result) }
    : null;
}

export async function loadAuditLog(list: ListParams, page: number): Promise<MorePage | null> {
  const result = await getAuditLog(list, toPageNumber(page)).catch(() => null);
  return result ? { items: <AuditItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
