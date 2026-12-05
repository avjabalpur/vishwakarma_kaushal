import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { buttonVariants } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";
import { PROVIDER_BENEFITS } from "../data/home-content";

/** Invites Vishwakarma professionals to register (onboarding starts after sign-in). */
export function ProviderCta() {
  const t = useTranslations("home.providerCta");

  return (
    <section
      id="join-as-professional"
      aria-labelledby="provider-cta-title"
      className="scroll-mt-20 py-14 sm:py-20"
    >
      <Container>
        <div className="grid gap-8 rounded-3xl bg-navy-950 p-6 text-white sm:p-10 lg:grid-cols-[1.2fr_1fr] lg:items-center">
          <div className="flex flex-col gap-4">
            <p className="text-sm font-semibold tracking-wide text-accent uppercase">{t("eyebrow")}</p>
            <h2 id="provider-cta-title" className="text-2xl font-bold sm:text-3xl">
              {t("title")}
            </h2>
            <p className="text-white/80">{t("description")}</p>
            <div className="flex flex-wrap gap-3 pt-2">
              <Link
                href={{ pathname: "/login", query: { next: "/account" } }}
                className={buttonVariants({ variant: "accent", size: "lg" })}
              >
                {t("register")}
              </Link>
            </div>
          </div>
          <ul className="flex flex-col gap-4">
            {PROVIDER_BENEFITS.map((benefit) => {
              const Icon = benefit.icon;
              return (
                <li key={benefit.key} className="flex gap-3 rounded-2xl bg-white/5 p-4">
                  <Icon className="mt-0.5 size-5 shrink-0 text-accent" aria-hidden="true" />
                  <div>
                    <p className="font-semibold">{t(`benefits.${benefit.key}.title`)}</p>
                    <p className="text-sm text-white/75">{t(`benefits.${benefit.key}.text`)}</p>
                  </div>
                </li>
              );
            })}
          </ul>
        </div>
      </Container>
    </section>
  );
}
