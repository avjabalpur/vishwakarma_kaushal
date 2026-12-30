import { SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { localizedName, type CategoryItem, type RegionItem } from "@/features/catalog";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { Card } from "@/components/ui/card";
import type { ListParams } from "@/lib/list-query";
import { getSortOptions } from "@/lib/sort-options";
import { loadProviderResults } from "../actions/load-provider-results";
import { searchProviders } from "../queries/search-providers";
import { hasMoreResults, type ProviderSearchItem } from "../types/provider-search";
import { ProviderResultCard } from "./provider-result-card";

/**
 * Professionals for a service in a city, PM Vishwakarma holders first unless sorted, with a name search (in the URL); more
 * load on scroll. Call only when the service is offered there.
 */
export async function ProviderResults({
  service,
  city,
  pathname,
  list,
}: {
  service: CategoryItem;
  city: RegionItem;
  /** The service page, for the search form. */
  pathname: string;
  list: ListParams;
}) {
  const [result, sortOptions, t, tCommon, locale] = await Promise.all([
    searchProviders(service.id, city.id, list, 1),
    getSortOptions("providerResults"),
    getTranslations("providers.results"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("tryAgain")} />;

  const values = { service: localizedName(service, locale), city: localizedName(city, locale) };
  const filtered = Boolean(list.search || list.sort);
  if (result.items.length === 0 && !filtered) {
    return <EmptyState icon={<SearchX />} title={t("emptyTitle", values)} text={t("emptyText")} />;
  }

  const total = Number(result.total);
  const toolbar = (
    <Card className="p-4">
      <ListToolbar
        key={JSON.stringify(list)}
        pathname={pathname}
        keep={{ city: city.id }}
        initial={list}
        sortOptions={sortOptions}
        defaultLabel={tCommon("sort.recommended")}
        searchHint={tCommon("searchHints.professionals")}
      />
    </Card>
  );
  if (result.items.length === 0) {
    return (
      <div className="flex flex-col gap-4">
        {toolbar}
        <EmptyState icon={<SearchX />} title={tCommon("noMatches")} />
      </div>
    );
  }
  return (
    <section aria-labelledby="provider-results" className="flex flex-col gap-4">
      <h2 id="provider-results" className="text-lg font-bold">
        {t("count", { count: total, ...values })}
      </h2>
      {toolbar}
      {result.items.some((p) => p.pmVishwakarma) && (
        <p className="text-sm text-muted-foreground">{t("pmNote")}</p>
      )}
      <InfiniteList
        key={`${service.id}-${city.id}-${JSON.stringify(list)}`}
        className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3"
        hasMore={hasMoreResults(result)}
        loadMore={loadProviderResults.bind(null, service.id, city.id, list)}
      >
        <ProviderResultItems items={result.items} />
      </InfiniteList>
    </section>
  );
}

/** One page of search results, as list items: the first page and each page loaded on scroll. */
export function ProviderResultItems({ items }: { items: ProviderSearchItem[] }) {
  return items.map((provider) => (
    <li key={provider.id}>
      <ProviderResultCard provider={provider} />
    </li>
  ));
}
