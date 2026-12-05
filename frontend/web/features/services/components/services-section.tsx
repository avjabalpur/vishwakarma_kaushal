import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { SectionHeading } from "@/components/shared/section-heading";
import { buttonVariants } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";
import { CategoryGrid } from "./category-grid";

/** Homepage section with the most requested trades. */
export function ServicesSection() {
  const t = useTranslations("services.section");
  return (
    <section aria-labelledby="services-title" className="py-14 sm:py-20">
      <Container className="flex flex-col gap-8">
        <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
          <SectionHeading
            id="services-title"
            eyebrow={t("eyebrow")}
            title={t("title")}
            description={t("description")}
          />
          <Link href="/services" className={buttonVariants({ variant: "outline", className: "shrink-0" })}>
            {t("viewAll")}
          </Link>
        </div>
        <CategoryGrid show="popular" />
      </Container>
    </section>
  );
}
