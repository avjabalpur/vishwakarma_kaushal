import { ChevronLeft, ChevronRight } from "lucide-react";
import { useTranslations } from "next-intl";
import { buttonVariants } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";

type PaginationProps = {
  page: number;
  pageSize: number;
  totalCount: number;
  pathname: string;
  /** Other query parameters to keep (filters). */
  query?: Record<string, string | undefined>;
};

/** Previous / next links that keep the current filters in the URL. */
export function Pagination({ page, pageSize, totalCount, pathname, query = {} }: PaginationProps) {
  const t = useTranslations("common.pagination");
  const pages = Math.max(1, Math.ceil(totalCount / pageSize));
  if (pages <= 1) return null;

  const href = (target: number) => ({
    pathname,
    query: Object.fromEntries(
      Object.entries({ ...query, page: String(target) }).filter(([, v]) => v !== undefined),
    ) as Record<string, string>,
  });

  return (
    <nav aria-label={t("label")} className="flex items-center justify-between gap-3">
      <span className="text-sm text-muted-foreground">{t("status", { page, pages, total: totalCount })}</span>
      <div className="flex gap-2">
        {page > 1 ? (
          <Link href={href(page - 1)} className={buttonVariants({ variant: "outline", size: "sm" })}>
            <ChevronLeft className="size-4" aria-hidden="true" />
            {t("previous")}
          </Link>
        ) : null}
        {page < pages ? (
          <Link href={href(page + 1)} className={buttonVariants({ variant: "outline", size: "sm" })}>
            {t("next")}
            <ChevronRight className="size-4" aria-hidden="true" />
          </Link>
        ) : null}
      </div>
    </nav>
  );
}
