"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useSearchParams } from "next/navigation";
import { useLocale, useTranslations } from "next-intl";
import { useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { getPathname } from "@/i18n/navigation";
import { formatIndianPhone } from "@/lib/format-phone";
import { browserApi } from "@/services/api/browser-client";
import { safeNextPath } from "../config/routes";
import { useApiErrorMessage } from "@/hooks/use-api-error-message";
import {
  otpStepSchema,
  phoneStepSchema,
  type OtpStepInput,
  type PhoneStepInput,
} from "../schemas/login-schemas";

const showDevHint = process.env.NODE_ENV === "development";

/**
 * Two-step login: mobile number, then the 6-digit code. The API sets httpOnly token cookies on success;
 * this component never sees or stores a token. An optional referral code (from an invite link, ?ref= or typed in)
 * goes with the code; the API uses it only when this sign-in creates the account.
 */
export function LoginForm({ initialReferralCode }: { initialReferralCode?: string | null }) {
  const t = useTranslations("auth.login");
  const tRoot = useTranslations();
  const errorMessage = useApiErrorMessage();
  const locale = useLocale();
  const searchParams = useSearchParams();
  const next = safeNextPath(searchParams.get("next"));
  const presetReferral = initialReferralCode ?? searchParams.get("ref")?.trim().toUpperCase() ?? "";
  const [referralCode, setReferralCode] = useState(presetReferral);
  const [showReferral, setShowReferral] = useState(presetReferral !== "");

  const [phone, setPhone] = useState<string | null>(null);
  const [resendIn, setResendIn] = useState(0);
  const [formError, setFormError] = useState<string | null>(null);
  const [leaving, setLeaving] = useState(false);

  const phoneForm = useForm<PhoneStepInput, unknown, { phone: string }>({
    resolver: zodResolver(phoneStepSchema),
    defaultValues: { phone: "" },
  });
  const otpForm = useForm<OtpStepInput>({
    resolver: zodResolver(otpStepSchema),
    defaultValues: { code: "" },
  });

  useEffect(() => {
    if (resendIn <= 0) return;
    const timer = setTimeout(() => setResendIn((s) => s - 1), 1000);
    return () => clearTimeout(timer);
  }, [resendIn]);

  async function requestCode(phoneDigits: string) {
    setFormError(null);
    try {
      const { data, error } = await browserApi.POST("/api/v1/auth/otp/request", {
        // Checked before the account exists, so a mistyped code can be corrected.
        body: { phone: phoneDigits, referralCode: referralCode.trim().toUpperCase() || null },
      });
      if (error || !data) {
        setFormError(errorMessage(error));
        return false;
      }
      setPhone(phoneDigits);
      setResendIn(Number(data.resendAfterSeconds));
      return true;
    } catch {
      setFormError(tRoot("errors.network"));
      return false;
    }
  }

  async function verifyCode({ code }: OtpStepInput) {
    if (!phone) return;
    setFormError(null);
    try {
      const referral = referralCode.trim().toUpperCase();
      const { error } = await browserApi.POST("/api/v1/auth/otp/verify", {
        body: { phone, code, referralCode: referral || null },
      });
      if (error) {
        setFormError(errorMessage(error));
        otpForm.setFocus("code");
        return;
      }
      // A full page load, not router.replace: the router still remembers "that page redirects to sign-in" from before
      // and would come back here to a blank page.
      setLeaving(true);
      window.location.replace(getPathname({ href: next, locale }));
    } catch {
      setFormError(tRoot("errors.network"));
    }
  }

  const fieldError = (message: string | undefined) => (message ? tRoot(message as never) : undefined);

  if (!phone) {
    return (
      // The keys keep the two steps apart; otherwise React reuses the referral box as the code box, without focus.
      <form
        key="phone"
        noValidate
        onSubmit={phoneForm.handleSubmit(({ phone: digits }) => requestCode(digits))}
        className="flex flex-col gap-5"
      >
        <Input
          label={t("phoneLabel")}
          hint={t("phoneHint")}
          prefix="+91"
          type="tel"
          inputMode="tel"
          autoComplete="tel-national"
          required
          autoFocus
          error={fieldError(phoneForm.formState.errors.phone?.message)}
          {...phoneForm.register("phone")}
        />
        {showReferral ? (
          <Input
            label={t("referralLabel")}
            hint={t("referralHint")}
            autoComplete="off"
            autoCapitalize="characters"
            maxLength={6}
            className="tracking-[0.2em] uppercase"
            value={referralCode}
            onChange={(e) => setReferralCode(e.target.value)}
          />
        ) : (
          <button
            type="button"
            className="tap-area self-start rounded text-sm font-semibold text-primary underline-offset-4 hover:underline"
            onClick={() => setShowReferral(true)}
          >
            {t("referralToggle")}
          </button>
        )}
        {formError && <FormError message={formError} />}
        <Button type="submit" size="lg" width="full" loading={phoneForm.formState.isSubmitting}>
          {t("sendCode")}
        </Button>
      </form>
    );
  }

  return (
    <form key="code" noValidate onSubmit={otpForm.handleSubmit(verifyCode)} className="flex flex-col gap-5">
      <p className="text-sm text-muted-foreground">
        {t("codeSentTo", { phone: formatIndianPhone(`+91${phone}`) })}
      </p>
      <Input
        label={t("codeLabel")}
        inputMode="numeric"
        autoComplete="one-time-code"
        maxLength={6}
        required
        autoFocus
        className="tracking-[0.4em]"
        error={fieldError(otpForm.formState.errors.code?.message)}
        {...otpForm.register("code")}
      />
      {showDevHint && (
        <p className="rounded-lg bg-accent-soft px-3 py-2 text-sm text-navy-900">{t("devHint")}</p>
      )}
      {formError && <FormError message={formError} />}
      <Button type="submit" size="lg" width="full" loading={otpForm.formState.isSubmitting || leaving}>
        {t("verify")}
      </Button>
      <div className="flex flex-wrap items-center justify-between gap-2 text-sm">
        <button
          type="button"
          className="tap-area rounded font-semibold text-primary underline-offset-4 hover:underline"
          onClick={() => {
            setPhone(null);
            setFormError(null);
            otpForm.reset();
          }}
        >
          {t("changeNumber")}
        </button>
        <button
          type="button"
          disabled={resendIn > 0}
          className="tap-area rounded font-semibold text-primary underline-offset-4 hover:underline disabled:text-muted-foreground disabled:no-underline"
          onClick={() => requestCode(phone)}
        >
          {resendIn > 0 ? t("resendIn", { seconds: resendIn }) : t("resend")}
        </button>
      </div>
    </form>
  );
}

function FormError({ message }: { message: string }) {
  return (
    <p role="alert" className="rounded-lg bg-danger-soft px-3 py-2 text-sm text-danger-strong">
      {message}
    </p>
  );
}
