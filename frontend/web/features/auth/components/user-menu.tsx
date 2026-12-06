import { BriefcaseBusiness, CircleUserRound, ShieldCheck } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { buttonVariants } from "@/components/ui/button";
import { hasAdminAccess, isProvider } from "@/config/permissions";
import { Link } from "@/i18n/navigation";
import { formatIndianPhone } from "@/lib/format-phone";
import { LOGIN_PATH } from "../config/routes";
import { getCurrentUser } from "../queries/get-current-user";
import { SignOutButton } from "./sign-out-button";

/** Header account area. Reads the session, so it must be rendered inside <Suspense>. */
export async function UserMenu() {
  const [user, t] = await Promise.all([getCurrentUser(), getTranslations("layout")]);

  if (!user) {
    return (
      <Link href={LOGIN_PATH} className={buttonVariants({ variant: "primary", size: "sm" })}>
        {t("signIn")}
      </Link>
    );
  }

  return (
    <div className="flex items-center gap-1">
      {hasAdminAccess(user.permissions) && (
        <Link
          href="/admin"
          className="inline-flex h-9 items-center gap-1.5 rounded-(--radius-control) px-2 text-sm font-semibold text-foreground hover:bg-primary/5"
        >
          <ShieldCheck className="size-4 text-primary" aria-hidden="true" />
          <span className="hidden lg:inline">{t("adminPanel")}</span>
          <span className="sr-only lg:hidden">{t("adminPanel")}</span>
        </Link>
      )}
      {isProvider(user.roles) && (
        <Link
          href="/provider"
          className="inline-flex h-9 items-center gap-1.5 rounded-(--radius-control) px-2 text-sm font-semibold text-foreground hover:bg-primary/5"
        >
          <BriefcaseBusiness className="size-4 text-primary" aria-hidden="true" />
          <span className="hidden lg:inline">{t("providerPanel")}</span>
          <span className="sr-only lg:hidden">{t("providerPanel")}</span>
        </Link>
      )}
      <Link
        href="/account"
        className="inline-flex h-9 max-w-44 items-center gap-2 rounded-(--radius-control) px-2 text-sm font-semibold text-foreground hover:bg-primary/5"
      >
        <CircleUserRound className="size-5 shrink-0 text-primary" aria-hidden="true" />
        <span className="truncate">{user.displayName ?? formatIndianPhone(user.phone)}</span>
      </Link>
      <span className="hidden sm:inline-flex">
        <SignOutButton />
      </span>
    </div>
  );
}

export function UserMenuSkeleton() {
  return (
    <div className="h-9 w-24 animate-pulse rounded-(--radius-control) bg-border/70" aria-hidden="true" />
  );
}
