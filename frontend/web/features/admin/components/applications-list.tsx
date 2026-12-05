import { FileCheck2 } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { getApplications } from "../queries/admin-queries";
import { applicationStatusVariant } from "../lib/application-status";

const FILTERS = ["waiting", "changes_requested", "approved", "rejected", "draft"] as const;

/** Verification queue: waiting applications by default, other statuses through filter chips. */
export async function ApplicationsList({ status, page }: { status?: string; page?: number }) {
  const apiStatus = status && status !== "waiting" ? status : undefined;
  const [result, t, tCommon, locale] = await Promise.all([
    getApplications({ status: apiStatus, page }),
    getTranslations("admin.applications"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;
  const active = apiStatus ?? "waiting";

  return (
    <div className="flex flex-col gap-5">
      <nav aria-label={t("filterLabel")} className="flex flex-wrap gap-2">
        {FILTERS.map((filter) => (
          <Link
            key={filter}
            href={{ pathname: "/admin/applications", query: filter === "waiting" ? {} : { status: filter } }}
            aria-current={filter === active ? "page" : undefined}
            className={cn(
              "flex h-10 items-center rounded-full border px-4 text-sm font-medium",
              filter === active
                ? "border-primary bg-primary text-primary-foreground"
                : "border-border bg-surface hover:bg-background",
            )}
          >
            {t(`filters.${filter}`)}
          </Link>
        ))}
      </nav>

      {result.items.length === 0 ? (
        <EmptyState icon={<FileCheck2 />} title={t("empty")} />
      ) : (
        <ul className="flex flex-col gap-3">
          {result.items.map((item) => (
            <li key={item.id}>
              <Link href={`/admin/applications/${item.id}`} className="block rounded-(--radius-card)">
                <Card className="flex flex-col gap-2 p-4 transition hover:border-primary sm:flex-row sm:items-center sm:gap-4">
                  <div className="flex min-w-0 flex-1 flex-col">
                    <span className="truncate font-semibold">{item.displayName}</span>
                    <span className="text-sm text-muted-foreground">
                      {formatIndianPhone(item.phoneE164)}
                      {item.cityNameEn && ` · ${locale === "hi" ? item.cityNameHi : item.cityNameEn}`}
                    </span>
                  </div>
                  <span className="text-sm text-muted-foreground">
                    {t("documents")}: {item.documentCount}
                  </span>
                  {item.submittedAt && (
                    <span className="text-sm text-muted-foreground">
                      {t("submitted")}: {formatDate(item.submittedAt, locale)}
                    </span>
                  )}
                  <Badge
                    variant={applicationStatusVariant(item.status)}
                    className="self-start sm:self-center"
                  >
                    {t(`statuses.${item.status}` as never)}
                  </Badge>
                </Card>
              </Link>
            </li>
          ))}
        </ul>
      )}
      <Pagination
        page={Number(result.page)}
        pageSize={Number(result.pageSize)}
        totalCount={Number(result.totalCount)}
        pathname="/admin/applications"
        query={{ status: apiStatus }}
      />
    </div>
  );
}
