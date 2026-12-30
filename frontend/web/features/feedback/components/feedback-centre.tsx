import { MessageSquareText, SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { LOGIN_PATH } from "@/features/auth";
import { requireSession } from "@/features/auth/server";
import { redirect } from "@/i18n/navigation";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { hasNextPage } from "@/lib/paging";
import { ListToolbar } from "@/components/shared/list-toolbar";
import type { ListParams } from "@/lib/list-query";
import { getSortOptions } from "@/lib/sort-options";
import { loadMyFeedback } from "../actions/load-feedback";
import { FEEDBACK_PATHS } from "../lib/paths";
import { getMyFeedback } from "../queries/get-feedback";
import { isFeedbackKind, type FeedbackSource, type MyFeedback } from "../types/feedback";
import { FeedbackForm } from "./feedback-form";
import { FeedbackReply } from "./feedback-reply";
import { FeedbackStatusBadge } from "./feedback-status-badge";

/**
 * Send feedback, a suggestion or a complaint about the platform, and read what you sent with our answers.
 * Used on the website account area and in the professional panel. Search and sort are in the URL. Reads the session: render
 * inside <Suspense>.
 */
export async function FeedbackCentre({ source, list }: { source: FeedbackSource; list: ListParams }) {
  const pathname = FEEDBACK_PATHS[source];
  const [user, result, sortOptions, t, tCommon, locale] = await Promise.all([
    requireSession(),
    getMyFeedback(list),
    getSortOptions("myFeedback"),
    getTranslations("feedback"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: pathname } }, locale });
    return null;
  }
  if (!result) return <EmptyState title={tCommon("tryAgain")} />;
  const filtered = Boolean(list.search || list.sort);

  return (
    <div className="flex flex-col gap-8">
      <Card className="flex flex-col gap-5 p-5 sm:p-6">
        <div className="flex flex-col gap-1">
          <h2 className="text-lg font-bold">{t("form.title")}</h2>
          <p className="text-sm text-muted-foreground">{t("form.intro")}</p>
        </div>
        <FeedbackForm source={source} />
      </Card>

      <section aria-labelledby="my-feedback" className="flex flex-col gap-3">
        <h2 id="my-feedback" className="text-lg font-bold">
          {t("mine.title")}
        </h2>
        {(result.totalCount > 0 || filtered) && (
          <ListToolbar
            pathname={pathname}
            initial={list}
            sortOptions={sortOptions}
            defaultLabel={tCommon("sort.newest")}
            searchHint={tCommon("searchHints.myFeedback")}
          />
        )}
        {result.items.length === 0 && filtered ? (
          <EmptyState icon={<SearchX />} title={tCommon("noMatches")} />
        ) : result.items.length === 0 ? (
          <EmptyState icon={<MessageSquareText />} title={t("mine.empty")} text={t("mine.emptyText")} />
        ) : (
          <InfiniteList
            key={JSON.stringify(list)}
            className="flex flex-col gap-3"
            hasMore={hasNextPage(result)}
            loadMore={loadMyFeedback.bind(null, list)}
          >
            <MyFeedbackItems items={result.items} />
          </InfiniteList>
        )}
      </section>
    </div>
  );
}

/** One page of the signed-in person's feedback, as list items: the first page and each page loaded on scroll. */
export async function MyFeedbackItems({ items }: { items: MyFeedback[] }) {
  const [t, locale] = await Promise.all([getTranslations("feedback"), getLocale()]);
  return items.map((item) => (
    <li key={item.id}>
      <Card className="flex flex-col gap-3 p-4">
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <FeedbackStatusBadge status={item.status} />
          <Badge>{t(`kind.${isFeedbackKind(item.kind) ? item.kind : "feedback"}.label`)}</Badge>
          <span className="text-muted-foreground">{formatDate(item.createdAt, locale)}</span>
        </div>
        <p className="whitespace-pre-line">{item.message}</p>
        {item.adminReply ? (
          <FeedbackReply
            reply={item.adminReply}
            meta={t("repliedOn", { date: formatDateTime(item.repliedAt, locale) })}
          />
        ) : (
          <p className="text-sm text-muted-foreground">{t("mine.noReply")}</p>
        )}
      </Card>
    </li>
  ));
}
