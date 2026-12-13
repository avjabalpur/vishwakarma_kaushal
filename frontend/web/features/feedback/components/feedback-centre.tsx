import { MessageSquareText } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { LOGIN_PATH } from "@/features/auth";
import { redirect } from "@/i18n/navigation";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { FEEDBACK_PATHS } from "../lib/paths";
import { getMyFeedback } from "../queries/get-feedback";
import { isFeedbackKind, type FeedbackSource } from "../types/feedback";
import { FeedbackForm } from "./feedback-form";
import { FeedbackReply } from "./feedback-reply";
import { FeedbackStatusBadge } from "./feedback-status-badge";

/**
 * Send feedback, a suggestion or a complaint about the platform, and read what you sent with our answers.
 * Used on the website account area and in the professional panel. Reads the session: render inside <Suspense>.
 */
export async function FeedbackCentre({ source, page }: { source: FeedbackSource; page?: number }) {
  const pathname = FEEDBACK_PATHS[source];
  const [result, t, locale] = await Promise.all([
    getMyFeedback(page),
    getTranslations("feedback"),
    getLocale(),
  ]);
  if (!result) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: pathname } }, locale });
    return null;
  }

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
        {result.items.length === 0 ? (
          <EmptyState icon={<MessageSquareText />} title={t("mine.empty")} text={t("mine.emptyText")} />
        ) : (
          <ul className="flex flex-col gap-3">
            {result.items.map((item) => (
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
            ))}
          </ul>
        )}
        <Pagination
          page={result.page}
          pageSize={result.pageSize}
          totalCount={result.totalCount}
          pathname={pathname}
        />
      </section>
    </div>
  );
}
