"use client";

import { useTranslations } from "next-intl";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { ONBOARDING_PATH } from "../lib/steps";
import type { OnboardingStep } from "../types/onboarding";

/** Lists any unfinished steps, otherwise submits the application for review. */
export function ReviewSubmit({ missing }: { missing: OnboardingStep[] }) {
  const t = useTranslations("providerOnboarding");
  const { run, pending, error } = useMutation();

  return (
    <div className="flex flex-col gap-4">
      {missing.length > 0 ? (
        <div className="flex flex-col gap-2">
          <p className="font-semibold">{t("review.incomplete")}</p>
          <ul className="list-inside list-disc text-sm">
            {missing.map((step) => (
              <li key={step}>
                <Link
                  href={{ pathname: ONBOARDING_PATH, query: { step } }}
                  className="text-primary underline"
                >
                  {t(`steps.${step}`)}
                </Link>
              </li>
            ))}
          </ul>
        </div>
      ) : (
        <FormMessage tone="success">{t("review.allSet")}</FormMessage>
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button
        size="lg"
        className="self-start"
        disabled={missing.length > 0}
        loading={pending}
        onClick={() => run(() => browserApi.POST("/api/v1/me/provider/application/submit"))}
      >
        {t("review.submit")}
      </Button>
    </div>
  );
}
