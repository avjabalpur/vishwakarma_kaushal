import { Mail, Phone } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { getPublicSettings } from "../queries/get-public-settings";

/** Footer column with the support phone and email set by admins; renders nothing while both are empty. */
export async function SupportContact() {
  const [{ support }, t] = await Promise.all([getPublicSettings(), getTranslations("settings.support")]);
  if (!support.phone && !support.email) return null;

  const linkClass =
    "inline-flex items-center gap-2 text-sm text-white/70 hover:text-white pointer-coarse:min-h-11";
  return (
    <div className="flex flex-col gap-3">
      <p className="text-sm font-semibold text-white">{t("title")}</p>
      <ul className="flex flex-col gap-2 pointer-coarse:gap-0">
        {support.phone && (
          <li>
            <a href={`tel:${support.phone.replace(/[^\d+]/g, "")}`} className={linkClass}>
              <Phone className="size-4" aria-hidden="true" />
              {t("call", { phone: support.phone })}
            </a>
          </li>
        )}
        {support.email && (
          <li>
            <a href={`mailto:${support.email}`} className={`${linkClass} break-all`}>
              <Mail className="size-4 shrink-0" aria-hidden="true" />
              {t("email", { email: support.email })}
            </a>
          </li>
        )}
      </ul>
    </div>
  );
}
