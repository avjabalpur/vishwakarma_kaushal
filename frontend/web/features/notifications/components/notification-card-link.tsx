"use client";

import type { ReactNode } from "react";
import { Link, useRouter } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { browserApi } from "@/services/api/browser-client";

const cardClass =
  "block w-full rounded-(--radius-card) border border-border bg-surface p-4 text-left shadow-(--shadow-card) transition-colors hover:bg-background focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring";

/**
 * A whole notification as one link (or a button when it leads nowhere). Opening an unread notification marks it read;
 * the page is then refreshed so the bell count drops.
 */
export function NotificationCardLink({
  id,
  unread,
  href,
  children,
}: {
  id: string;
  unread: boolean;
  href?: string;
  children: ReactNode;
}) {
  const router = useRouter();
  const markRead = () => {
    if (!unread) return;
    void browserApi
      .POST("/api/v1/me/notifications/{id}/read", { params: { path: { id } } })
      .then(() => router.refresh())
      .catch(() => undefined); // still unread; it can be opened again
  };
  const className = cn(cardClass, unread && "border-accent/60 bg-accent-soft/40");

  return href ? (
    <Link href={href} onClick={markRead} className={className}>
      {children}
    </Link>
  ) : (
    <button type="button" onClick={markRead} className={className}>
      {children}
    </button>
  );
}
