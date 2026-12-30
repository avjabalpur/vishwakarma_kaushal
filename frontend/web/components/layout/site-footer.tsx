import { useTranslations } from "next-intl";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { Wordmark } from "@/components/shared/wordmark";
import { SignedOutOnly } from "@/features/auth/server";
import { PRIVACY_PATH, TERMS_PATH } from "@/features/legal";
import { SupportContact } from "@/features/settings/server";
import { Link } from "@/i18n/navigation";

export function SiteFooter() {
  const t = useTranslations("layout");
  const tCommon = useTranslations("common");

  return (
    <footer className="mt-auto bg-navy-950 text-white">
      <Container className="grid gap-10 py-12 sm:grid-cols-2 lg:grid-cols-6">
        <div className="flex flex-col gap-3 lg:col-span-2">
          <Wordmark tone="light" />
          <p className="text-sm text-white/70">{tCommon("tagline")}</p>
          <p className="max-w-md text-sm text-white/60">{t("footer.about")}</p>
        </div>
        <FooterColumn title={t("footer.explore")}>
          <FooterLink href="/">{t("nav.home")}</FooterLink>
          <FooterLink href="/services">{t("nav.services")}</FooterLink>
          <FooterLink href="/#how-it-works">{t("nav.howItWorks")}</FooterLink>
        </FooterColumn>
        <FooterColumn title={t("footer.professionals")}>
          <FooterLink href="/#join-as-professional">{t("footer.registerAsProfessional")}</FooterLink>
          <Suspense>
            <SignedOutOnly>
              <FooterLink href="/login">{t("signIn")}</FooterLink>
            </SignedOutOnly>
          </Suspense>
        </FooterColumn>
        <FooterColumn title={t("footer.legal")}>
          <FooterLink href={PRIVACY_PATH}>{t("footer.privacy")}</FooterLink>
          <FooterLink href={TERMS_PATH}>{t("footer.terms")}</FooterLink>
        </FooterColumn>
        <SupportContact />
      </Container>
      <div className="border-t border-white/10">
        <Container className="py-5 text-sm text-white/60">
          © {tCommon("brand")}. {t("footer.rights")}
        </Container>
      </div>
    </footer>
  );
}

function FooterColumn({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col gap-3">
      <p className="text-sm font-semibold text-white">{title}</p>
      <ul className="flex flex-col gap-2 pointer-coarse:gap-0">{children}</ul>
    </div>
  );
}

function FooterLink({ href, children }: { href: string; children: React.ReactNode }) {
  return (
    <li>
      <Link
        href={href}
        className="inline-flex items-center text-sm text-white/70 hover:text-white pointer-coarse:min-h-11 pointer-coarse:w-full"
      >
        {children}
      </Link>
    </li>
  );
}
