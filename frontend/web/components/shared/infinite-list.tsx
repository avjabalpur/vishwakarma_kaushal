"use client";

import { Fragment, useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import { useTranslations } from "next-intl";
import { Button } from "@/components/ui/button";

/** One more page of a list: its rendered items and whether another page follows. */
export type MorePage = { items: ReactNode; hasMore: boolean };

type InfiniteListProps = {
  /** The first page's items (list items, or table rows with `table`), rendered on the server. */
  children: ReactNode;
  /** Whether a second page exists. */
  hasMore: boolean;
  /** Loads the given page (2, 3, …): usually a Server Action bound to the list's filters. Null means it failed. */
  loadMore: (page: number) => Promise<MorePage | null>;
  /** Classes for the list element (the table with `table`). */
  className?: string;
  /** Render a table: its head row group and classes for the body the rows go into. */
  table?: { head: ReactNode; bodyClassName?: string };
};

/**
 * A list that loads its next page when the user scrolls near its end. Give it a `key` that changes with the filters, so
 * a new search starts again from the first page. A "Load more" button does the same for keyboard and screen reader users.
 */
export function InfiniteList({
  children,
  hasMore: firstHasMore,
  loadMore,
  className,
  table,
}: InfiniteListProps) {
  const t = useTranslations("common.pagination");
  const [pages, setPages] = useState<ReactNode[]>([]);
  const [hasMore, setHasMore] = useState(firstHasMore);
  const [status, setStatus] = useState<"idle" | "loading" | "error">("idle");
  const loading = useRef(false);
  const sentinel = useRef<HTMLDivElement>(null);

  const load = useCallback(async () => {
    if (loading.current) return;
    loading.current = true;
    setStatus("loading");
    try {
      const next = await loadMore(pages.length + 2);
      if (!next) {
        setStatus("error");
        return;
      }
      setPages((current) => [...current, next.items]);
      setHasMore(next.hasMore);
      setStatus("idle");
    } catch {
      setStatus("error");
    } finally {
      loading.current = false;
    }
  }, [loadMore, pages.length]);

  // Watch the end of the list; observing again after each page loads more while the list is shorter than the screen.
  useEffect(() => {
    const target = sentinel.current;
    if (!target || !hasMore || status !== "idle") return;
    const observer = new IntersectionObserver(
      (entries) => entries.some((e) => e.isIntersecting) && void load(),
      {
        rootMargin: "400px 0px",
      },
    );
    observer.observe(target);
    return () => observer.disconnect();
  }, [hasMore, status, load]);

  const rows = (
    <>
      {children}
      {pages.map((items, index) => (
        <Fragment key={index}>{items}</Fragment>
      ))}
    </>
  );

  return (
    <>
      {table ? (
        <table className={className}>
          {table.head}
          <tbody className={table.bodyClassName}>{rows}</tbody>
        </table>
      ) : (
        <ul className={className}>{rows}</ul>
      )}
      {hasMore && (
        <div ref={sentinel} className="flex flex-col items-center gap-2 py-2">
          {status === "error" && (
            <p role="alert" className="text-sm text-danger-strong">
              {t("loadError")}
            </p>
          )}
          <Button variant="outline" size="sm" loading={status === "loading"} onClick={() => void load()}>
            {status === "error" ? t("retry") : t("loadMore")}
          </Button>
        </div>
      )}
      <p aria-live="polite" className="sr-only">
        {status === "loading" ? t("loading") : ""}
      </p>
    </>
  );
}
