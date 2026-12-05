import { BadgeCheck } from "lucide-react";
import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { SearchForm } from "@/features/search";

/** Homepage hero: headline, search, and trust signals. */
export function HeroSection() {
  const t = useTranslations("home.hero");
  const highlights = ["verified", "local", "fair"] as const;

  return (
    <section
      aria-labelledby="hero-title"
      className="relative overflow-hidden bg-primary text-primary-foreground"
    >
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-32 -right-32 size-96 rounded-full bg-accent/20 blur-3xl"
      />
      <Container className="relative flex flex-col gap-8 py-14 sm:py-20 lg:py-24">
        <div className="flex max-w-3xl flex-col gap-4">
          <p className="w-fit rounded-full bg-white/10 px-3 py-1 text-sm font-medium text-accent">
            {t("eyebrow")}
          </p>
          <h1 id="hero-title" className="text-3xl leading-tight font-extrabold tracking-tight sm:text-5xl">
            {t("title")}
          </h1>
          <p className="max-w-2xl text-base text-white/80 sm:text-lg">{t("description")}</p>
        </div>
        <div className="max-w-4xl">
          <SearchForm />
        </div>
        <ul className="flex flex-wrap gap-x-6 gap-y-2 text-sm text-white/85">
          {highlights.map((key) => (
            <li key={key} className="flex items-center gap-2">
              <BadgeCheck className="size-4 text-accent" aria-hidden="true" />
              {t(`highlights.${key}`)}
            </li>
          ))}
        </ul>
      </Container>
    </section>
  );
}
