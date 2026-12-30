import { BriefcaseBusiness } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { getCategories } from "@/features/catalog/server";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasNextPage } from "@/lib/paging";
import { loadAdminProviders } from "../actions/load-admin-lists";
import { isTeamSizeBand } from "@/lib/team-size";
import { getSortOptions } from "@/lib/sort-options";
import { providerStatusVariant } from "../lib/provider-status";
import { getAdminProviders, getAdminRegions, getLiveSettings } from "../queries/admin-queries";
import type { AdminProviderListItem, ProviderFilters } from "../types/admin";
import { ProvidersFilter } from "./providers-filter";

/** Every professional (registering, approved, suspended), filterable, newest first; more load on scroll.
 * Table on wide screens, cards on phones. */
export async function ProvidersList({ filters }: { filters: ProviderFilters }) {
  const [result, regions, categories, settings, sortOptions, t, tCommon, locale] = await Promise.all([
    getAdminProviders(filters),
    getAdminRegions(),
    getCategories(),
    getLiveSettings(),
    getSortOptions("providers"),
    getTranslations("admin.providers"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const name = (item: { nameEn: string; nameHi: string }) => (locale === "hi" ? item.nameHi : item.nameEn);
  const cities = (regions ?? [])
    .filter((r) => r.kind === "city")
    .map((r) => ({ id: r.id, name: name(r) }))
    .sort((a, b) => a.name.localeCompare(b.name));
  const trades = categories.filter((c) => !c.parentId).map((c) => ({ id: c.id, name: name(c) }));
  const show = { joiningFee: settings.joiningFee.enabled, welcomeKit: settings.welcomeKitEnabled };

  return (
    <div className="flex flex-col gap-5">
      <Card className="p-4">
        <ProvidersFilter cities={cities} trades={trades} initial={filters} sortOptions={sortOptions} />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<BriefcaseBusiness />} title={t("empty")} />
      ) : (
        <Card className="overflow-hidden">
          <InfiniteList
            key={JSON.stringify(filters)}
            className="w-full text-left text-sm"
            hasMore={hasNextPage(result)}
            loadMore={loadAdminProviders.bind(null, filters, show)}
            table={{
              bodyClassName: "divide-y divide-border",
              head: (
                <thead className="hidden bg-background text-muted-foreground lg:table-header-group">
                  <tr>
                    {[t("name"), t("city"), t("status"), t("followUp"), t("joined")].map((h) => (
                      <th key={h} scope="col" className="px-4 py-3 font-medium">
                        {h}
                      </th>
                    ))}
                    <th scope="col" className="px-4 py-3">
                      <span className="sr-only">{t("view")}</span>
                    </th>
                  </tr>
                </thead>
              ),
            }}
          >
            <ProviderItems items={result.items} show={show} />
          </InfiniteList>
        </Card>
      )}
    </div>
  );
}

/** Which follow-up badges the list shows (from the live settings). */
export type ProviderBadges = { joiningFee: boolean; welcomeKit: boolean };

/** One page of professionals, as table rows: the first page and each page loaded on scroll. */
export async function ProviderItems({
  items,
  show,
}: {
  items: AdminProviderListItem[];
  show: ProviderBadges;
}) {
  const [t, tCommon, locale] = await Promise.all([
    getTranslations("admin.providers"),
    getTranslations("common"),
    getLocale(),
  ]);
  return items.map((p) => (
    <tr key={p.id} className="flex flex-col gap-1.5 px-4 py-3 lg:table-row lg:px-0 lg:py-0">
      <td className="lg:px-4 lg:py-3">
        <span className="block font-semibold">{p.displayName || "—"}</span>
        {p.accountType === "business" && (
          <span className="block text-xs text-muted-foreground">
            {t("business", {
              name: p.businessName ?? "—",
              size: isTeamSizeBand(p.teamSizeBand) ? tCommon(`teamSize.${p.teamSizeBand}`) : "—",
            })}
          </span>
        )}
        <span className="text-muted-foreground">{formatIndianPhone(p.phone)}</span>
      </td>
      <td className="text-muted-foreground lg:px-4 lg:py-3">
        {(locale === "hi" ? p.cityNameHi : p.cityNameEn) ?? "—"}
        <span className="block text-xs">{t("services", { count: Number(p.serviceCount) })}</span>
      </td>
      <td className="lg:px-4 lg:py-3">
        <span className="flex flex-wrap gap-1">
          <Badge variant={providerStatusVariant(p.status)}>{t(`statuses.${p.status}` as never)}</Badge>
          {p.status === "approved" && !p.isAvailable && <Badge>{t("paused")}</Badge>}
        </span>
      </td>
      <td className="lg:px-4 lg:py-3">
        <span className="flex flex-wrap gap-1">
          {(show.joiningFee || p.joiningFeeStatus) && (
            <Badge variant={p.joiningFeeStatus ? "success" : "neutral"}>
              {p.joiningFeeStatus ? t(`fee.${p.joiningFeeStatus}` as never) : t("fee.pending")}
            </Badge>
          )}
          {p.status === "approved" && (show.welcomeKit || p.welcomeKitStatus) && (
            <Badge variant={p.welcomeKitStatus ? "success" : "neutral"}>
              {p.welcomeKitStatus ? t(`kit.${p.welcomeKitStatus}` as never) : t("kit.pending")}
            </Badge>
          )}
        </span>
      </td>
      <td className="text-muted-foreground lg:px-4 lg:py-3">{formatDate(p.createdAt, locale)}</td>
      <td className="lg:px-4 lg:py-3 lg:text-right">
        <Link
          href={`/admin/providers/${p.id}`}
          className="tap-area font-semibold text-primary underline-offset-4 hover:underline"
        >
          {t("view")}
        </Link>
      </td>
    </tr>
  ));
}
