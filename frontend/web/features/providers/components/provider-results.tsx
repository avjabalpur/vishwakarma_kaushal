import { SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { localizedName, type CategoryItem, type RegionItem } from "@/features/catalog";
import { searchProviders } from "../queries/search-providers";
import { PROVIDER_SEARCH_PAGE_SIZE } from "../types/provider-search";
import { ProviderResultCard } from "./provider-result-card";

/** Professionals for a service in a city, PM Vishwakarma holders first. Call only when the service is offered there. */
export async function ProviderResults({
  service,
  city,
  page,
}: {
  service: CategoryItem;
  city: RegionItem;
  page: number;
}) {
  const [result, t, tCommon, locale] = await Promise.all([
    searchProviders(service.id, city.id, page),
    getTranslations("providers.results"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("tryAgain")} />;

  const values = { service: localizedName(service, locale), city: localizedName(city, locale) };
  if (result.items.length === 0) {
    return <EmptyState icon={<SearchX />} title={t("emptyTitle", values)} text={t("emptyText")} />;
  }

  const total = Number(result.total);
  return (
    <section aria-labelledby="provider-results" className="flex flex-col gap-4">
      <h2 id="provider-results" className="text-lg font-bold">
        {t("count", { count: total, ...values })}
      </h2>
      {result.items.some((p) => p.pmVishwakarma) && (
        <p className="text-sm text-muted-foreground">{t("pmNote")}</p>
      )}
      <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {result.items.map((provider) => (
          <li key={provider.id}>
            <ProviderResultCard provider={provider} />
          </li>
        ))}
      </ul>
      <Pagination
        page={page}
        pageSize={PROVIDER_SEARCH_PAGE_SIZE}
        totalCount={total}
        pathname={`/services/${service.slug}`}
        query={{ city: city.id }}
      />
    </section>
  );
}
