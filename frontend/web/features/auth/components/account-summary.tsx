import { ShieldCheck } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { redirect } from "@/i18n/navigation";
import { formatIndianPhone } from "@/lib/format-phone";
import { CUSTOMER_ONBOARDING_PATH, LOGIN_PATH } from "../config/routes";
import { getCurrentUser } from "../queries/get-current-user";
import { SignOutButton } from "./sign-out-button";

const knownRoles = ["customer", "provider", "admin"] as const;

/** The signed-in user's account overview. Reads the session, so render inside <Suspense>. */
export async function AccountSummary() {
  const [user, t, locale] = await Promise.all([
    getCurrentUser(),
    getTranslations("auth.account"),
    getLocale(),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: "/account" } }, locale });
    return null;
  }
  if (user.needsOnboarding) {
    redirect({ href: CUSTOMER_ONBOARDING_PATH, locale });
    return null;
  }

  return (
    <div className="flex flex-col gap-6">
      <Card className="flex flex-col gap-5 p-6">
        <div>
          <p className="text-sm text-muted-foreground">{t("welcome")}</p>
          <p className="text-xl font-bold">{user.displayName ?? formatIndianPhone(user.phone)}</p>
        </div>
        <dl className="grid gap-4 sm:grid-cols-3">
          <div>
            <dt className="text-sm text-muted-foreground">{t("phone")}</dt>
            <dd className="font-semibold">{formatIndianPhone(user.phone)}</dd>
          </div>
          <div>
            <dt className="text-sm text-muted-foreground">{t("roles")}</dt>
            <dd className="mt-1 flex flex-wrap gap-1.5">
              {user.roles.map((role) => (
                <Badge key={role} variant={role === "admin" ? "accent" : "neutral"}>
                  {role === "admin" && <ShieldCheck className="size-3" aria-hidden="true" />}
                  {(knownRoles as readonly string[]).includes(role)
                    ? t(`role.${role as (typeof knownRoles)[number]}`)
                    : role}
                </Badge>
              ))}
            </dd>
          </div>
          <div>
            <dt className="text-sm text-muted-foreground">{t("permissions")}</dt>
            <dd className="font-semibold">{user.permissions.length}</dd>
          </div>
        </dl>
      </Card>

      <Card className="flex flex-col gap-2 p-6">
        <h2 className="text-lg font-bold">{t("nextSteps")}</h2>
        <p className="text-muted-foreground">{t("nextStepsText")}</p>
      </Card>

      <div className="flex flex-wrap gap-3">
        <SignOutButton variant="outline" />
      </div>
    </div>
  );
}
