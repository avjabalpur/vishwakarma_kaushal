import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { SectionHeading } from "@/components/shared/section-heading";
import { HOW_IT_WORKS_STEPS } from "../data/home-content";

export function HowItWorks() {
  const t = useTranslations("home.howItWorks");

  return (
    <section
      id="how-it-works"
      aria-labelledby="how-it-works-title"
      className="scroll-mt-20 bg-surface py-14 sm:py-20"
    >
      <Container className="flex flex-col gap-10">
        <SectionHeading
          id="how-it-works-title"
          eyebrow={t("eyebrow")}
          title={t("title")}
          description={t("description")}
          align="center"
        />
        <ol className="grid gap-6 md:grid-cols-3">
          {HOW_IT_WORKS_STEPS.map((step, index) => {
            const Icon = step.icon;
            return (
              <li key={step.key} className="flex flex-col items-center gap-3 text-center">
                <span className="relative grid size-16 place-items-center rounded-2xl bg-primary text-primary-foreground">
                  <Icon className="size-7" aria-hidden="true" />
                  <span className="absolute -top-2 -right-2 grid size-7 place-items-center rounded-full bg-accent text-sm font-bold text-navy-900">
                    {index + 1}
                  </span>
                </span>
                <h3 className="text-lg font-bold">{t(`steps.${step.key}.title`)}</h3>
                <p className="max-w-xs text-muted-foreground">{t(`steps.${step.key}.text`)}</p>
              </li>
            );
          })}
        </ol>
      </Container>
    </section>
  );
}
