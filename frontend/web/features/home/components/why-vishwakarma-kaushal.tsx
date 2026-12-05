import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { SectionHeading } from "@/components/shared/section-heading";
import { Card } from "@/components/ui/card";
import { VALUE_POINTS } from "../data/home-content";

export function WhyVishwakarmaKaushal() {
  const t = useTranslations("home.whyUs");

  return (
    <section aria-labelledby="why-us-title" className="py-14 sm:py-20">
      <Container className="flex flex-col gap-10">
        <SectionHeading
          id="why-us-title"
          eyebrow={t("eyebrow")}
          title={t("title")}
          description={t("description")}
        />
        <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {VALUE_POINTS.map((point) => {
            const Icon = point.icon;
            return (
              <li key={point.key}>
                <Card className="flex h-full flex-col gap-3 p-5">
                  <span className="grid size-11 place-items-center rounded-xl bg-accent-soft text-navy-900">
                    <Icon className="size-6" aria-hidden="true" />
                  </span>
                  <h3 className="font-bold">{t(`points.${point.key}.title`)}</h3>
                  <p className="text-sm text-muted-foreground">{t(`points.${point.key}.text`)}</p>
                </Card>
              </li>
            );
          })}
        </ul>
      </Container>
    </section>
  );
}
