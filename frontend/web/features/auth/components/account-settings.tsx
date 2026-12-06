import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { redirect } from "@/i18n/navigation";
import { LOGIN_PATH } from "../config/routes";
import { getCurrentUser } from "../queries/get-current-user";
import { SettingsForm } from "./settings-form";
import { SignOutButton } from "./sign-out-button";

/** Account settings: profile, language and sign-out everywhere. Reads the session: render inside <Suspense>. */
export async function AccountSettings() {
  const [user, t, locale] = await Promise.all([
    getCurrentUser(),
    getTranslations("auth.settings"),
    getLocale(),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: "/account/settings" } }, locale });
    return null;
  }

  return (
    <div className="flex flex-col gap-6">
      <Card className="p-6">
        <SettingsForm displayName={user.displayName ?? ""} preferredLocale={user.preferredLocale} />
      </Card>
      <Card className="flex flex-col gap-3 p-6">
        <div>
          <h2 className="text-lg font-bold">{t("securityTitle")}</h2>
          <p className="text-sm text-muted-foreground">{t("securityHelp")}</p>
        </div>
        <div>
          <SignOutButton variant="outline" scope="everywhere" />
        </div>
      </Card>
    </div>
  );
}
