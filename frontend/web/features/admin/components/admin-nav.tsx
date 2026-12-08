import { PanelNav } from "@/components/layout/panel-nav";
import { UserMenu } from "@/features/auth";
import { getCurrentUser } from "@/features/auth/server";
import { getTranslations } from "next-intl/server";
import { filterAdminNav, getAdminNav } from "../config/admin-nav";

/** The admin sidebar menu with only the pages this admin may open. Reads the session: render inside <Suspense>. */
export async function AdminNav() {
  const [{ entries }, user] = await Promise.all([getAdminNav(), getCurrentUser()]);
  return <PanelNav entries={filterAdminNav(entries, user?.permissions ?? [])} />;
}

/** The top bar account menu, with Settings and the audit log when this admin may open them. */
export async function AdminAccountMenu() {
  const [{ accountLinks }, user, t] = await Promise.all([
    getAdminNav(),
    getCurrentUser(),
    getTranslations("admin"),
  ]);
  const links = filterAdminNav(accountLinks, user?.permissions ?? []);
  return <UserMenu currentPanel="admin" panelLinks={links} panelLinksLabel={t("areaName")} />;
}
