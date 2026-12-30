import { Check } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { cn } from "@/lib/cn";
import { CUSTOMER_ONBOARDING_STEPS, type CustomerOnboardingStep } from "../lib/steps";

/** Three small steps: about you, address, ready. */
export async function OnboardingProgress({ current }: { current: CustomerOnboardingStep }) {
  const t = await getTranslations("customerOnboarding.steps");
  const currentIndex = CUSTOMER_ONBOARDING_STEPS.indexOf(current);
  return (
    <ol className="grid grid-cols-3 gap-2" aria-label={t("label")}>
      {CUSTOMER_ONBOARDING_STEPS.map((step, index) => {
        const done = index < currentIndex;
        const active = index === currentIndex;
        return (
          <li key={step} aria-current={active ? "step" : undefined} className="flex flex-col gap-2">
            <span
              className={cn("h-1.5 rounded-full", done || active ? "bg-primary" : "bg-border")}
              aria-hidden="true"
            />
            <span
              className={cn(
                "flex items-center gap-1 text-xs font-semibold sm:text-sm",
                active ? "text-foreground" : "text-muted-foreground",
              )}
            >
              {done && <Check className="size-3.5 text-success-strong" aria-hidden="true" />}
              {t(step)}
            </span>
          </li>
        );
      })}
    </ol>
  );
}
