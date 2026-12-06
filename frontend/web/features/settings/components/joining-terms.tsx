import { BadgeIndianRupee, Gift } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { formatPaise } from "@/lib/format-money";
import { getPublicSettings } from "../queries/get-public-settings";

/** Joining fee and welcome kit, as set by admins. Renders nothing while both are off. */
export async function JoiningTerms() {
  const [{ joiningFee, welcomeKitEnabled }, locale, t] = await Promise.all([
    getPublicSettings(),
    getLocale(),
    getTranslations("settings.joining"),
  ]);
  const showFee = joiningFee.enabled && joiningFee.amountPaise > 0;
  if (!showFee && !welcomeKitEnabled) return null;

  return (
    <div className="rounded-lg bg-accent-soft p-4">
      <p className="mb-2 font-semibold">{t("title")}</p>
      <ul className="flex flex-col gap-2 text-sm">
        {showFee && (
          <li className="flex items-center gap-2">
            <BadgeIndianRupee className="size-4 shrink-0" aria-hidden="true" />
            {t("fee", { amount: formatPaise(joiningFee.amountPaise, locale) })}
          </li>
        )}
        {welcomeKitEnabled && (
          <li className="flex items-center gap-2">
            <Gift className="size-4 shrink-0" aria-hidden="true" />
            {t("welcomeKit")}
          </li>
        )}
      </ul>
    </div>
  );
}
