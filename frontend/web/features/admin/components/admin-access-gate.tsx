import { ShieldAlert } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { getCurrentUser } from "@/features/auth/server";
import { redirect } from "@/i18n/navigation";
import { hasAdminAccess } from "../lib/access";

/**
 * Shows the admin area only to users holding at least one admin permission. This is for the UI;
 * every admin API call is authorized again by the API.
 */
export async function AdminAccessGate({ children }: { children: ReactNode }) {
  const [user, locale] = await Promise.all([getCurrentUser(), getLocale()]);
  if (!user) {
    redirect({ href: { pathname: "/login", query: { next: "/admin" } }, locale });
    return null;
  }

  if (!hasAdminAccess(user.permissions)) {
    const t = await getTranslations("admin.gate");
    return <EmptyState icon={<ShieldAlert />} title={t("title")} text={t("text")} />;
  }

  return children;
}
