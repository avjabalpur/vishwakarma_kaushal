import { getTranslations } from "next-intl/server";
import { buttonVariants } from "@/components/ui/button";
import { hasAdminAccess, isProvider } from "@/config/permissions";
import { Link } from "@/i18n/navigation";
import { formatIndianPhone } from "@/lib/format-phone";
import { LOGIN_PATH } from "../config/routes";
import { getCurrentUser } from "../queries/get-current-user";
import { UserMenuDropdown, type UserMenuLink } from "./user-menu-dropdown";

/**
 * Header account area: a sign-in button, or the account dropdown. Reads the session: render inside <Suspense>.
 * A work area can add its own links (panelLinks), shown first.
 */
export async function UserMenu({
  currentPanel,
  panelLinks,
  panelLinksLabel,
}: { currentPanel?: "admin" | "provider"; panelLinks?: UserMenuLink[]; panelLinksLabel?: string } = {}) {
  const [user, t] = await Promise.all([getCurrentUser(), getTranslations("layout")]);

  if (!user) {
    return (
      <Link href={LOGIN_PATH} className={buttonVariants({ variant: "primary", size: "sm" })}>
        {t("signIn")}
      </Link>
    );
  }

  const phone = formatIndianPhone(user.phone);
  return (
    <UserMenuDropdown
      name={user.displayName ?? phone}
      phone={phone}
      showAdminPanel={hasAdminAccess(user.permissions)}
      professional={isProvider(user.roles) ? "panel" : "register"}
      currentPanel={currentPanel}
      panelLinks={panelLinks}
      panelLinksLabel={panelLinksLabel}
    />
  );
}

export function UserMenuSkeleton() {
  return <div className="h-11 w-11 animate-pulse rounded-full bg-border/70 sm:w-40" aria-hidden="true" />;
}
