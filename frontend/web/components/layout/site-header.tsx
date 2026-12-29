import { useTranslations } from "next-intl";
import { Suspense, type ReactNode } from "react";
import { Container } from "@/components/shared/container";
import { LanguageSwitcher } from "@/components/shared/language-switcher";
import { Wordmark } from "@/components/shared/wordmark";
import { mainNavigation } from "@/config/site";
import { Link } from "@/i18n/navigation";
import { MobileNavigation } from "./mobile-navigation";

type SiteHeaderProps = {
  /** The signed-in user's area (feature-owned). Rendered inside <Suspense> because it reads the session. */
  account: ReactNode;
  accountFallback: ReactNode;
};

/** Sticky site header. The account slot is passed in, so this layout component knows nothing about auth. */
export function SiteHeader({ account, accountFallback }: SiteHeaderProps) {
  const t = useTranslations("layout");

  return (
    <header className="sticky top-0 z-40 border-b border-border bg-surface/95 backdrop-blur supports-[backdrop-filter]:bg-surface/80">
      <Container className="relative flex h-16 items-center justify-between gap-2 sm:gap-3">
        <Wordmark />
        <nav aria-label={t("mainNavigation")} className="hidden lg:block">
          <ul className="flex items-center gap-1">
            {mainNavigation.map((item) => (
              <li key={item.href}>
                <Link
                  href={item.href}
                  className="inline-flex h-10 items-center rounded-lg px-3 text-sm font-medium whitespace-nowrap text-foreground hover:bg-primary/5"
                >
                  {t(`nav.${item.labelKey}`)}
                </Link>
              </li>
            ))}
          </ul>
        </nav>
        <div className="flex items-center gap-1">
          <LanguageSwitcher className="hidden lg:inline-flex" />
          <Suspense fallback={accountFallback}>{account}</Suspense>
          <MobileNavigation />
        </div>
      </Container>
    </header>
  );
}
