import { CheckCircle2, Circle } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { ONBOARDING_PATH, stepDone } from "../lib/steps";
import { ONBOARDING_STEPS, type OnboardingState, type OnboardingStep } from "../types/onboarding";

/** Step list with completion ticks. Every step stays reachable so providers can go back and edit. */
export async function OnboardingStepper({
  state,
  current,
}: {
  state: OnboardingState;
  current: OnboardingStep;
}) {
  const t = await getTranslations("providerOnboarding.steps");

  return (
    <nav aria-label={t("label")}>
      <ol className="flex gap-2 overflow-x-auto pb-1 lg:flex-col lg:overflow-visible">
        {ONBOARDING_STEPS.map((step, index) => {
          const done = stepDone(state, step);
          const active = step === current;
          return (
            <li key={step} className="relative shrink-0">
              <Link
                href={{ pathname: ONBOARDING_PATH, query: { step } }}
                aria-current={active ? "step" : undefined}
                className={cn(
                  "flex h-11 items-center gap-2 rounded-lg px-3 text-sm font-medium whitespace-nowrap",
                  active ? "bg-primary text-primary-foreground" : "text-foreground hover:bg-primary/5",
                )}
              >
                {done ? (
                  <CheckCircle2
                    className={cn("size-5", active ? "text-accent" : "text-success-strong")}
                    aria-hidden="true"
                  />
                ) : (
                  <Circle className="size-5 opacity-60" aria-hidden="true" />
                )}
                <span>
                  {index + 1}. {t(step)}
                </span>
                <span className="sr-only">({done ? t("done") : t("todo")})</span>
              </Link>
            </li>
          );
        })}
      </ol>
    </nav>
  );
}
