"use client";

import { Globe, Lock, RotateCcw } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { refreshPublicSettings } from "@/features/settings/actions";
import { useMutation } from "@/hooks/use-mutation";
import { cn } from "@/lib/cn";
import { formatPaise } from "@/lib/format-money";
import { browserApi } from "@/services/api/browser-client";
import type { AdminSetting } from "../types/admin";

const GROUPS = ["provider", "customer", "booking", "support", "platform"] as const;
type Group = (typeof GROUPS)[number];

/** Platform settings grouped by area. Admins change values only; settings themselves come from migrations. */
export function SettingsManager({ settings, canManage }: { settings: AdminSetting[]; canManage: boolean }) {
  const t = useTranslations("admin.settings");
  return (
    <div className="flex flex-col gap-6">
      {!canManage && <p className="text-sm text-muted-foreground">{t("readOnly")}</p>}
      {GROUPS.map((group) => {
        const items = settings.filter((s) => s.groupCode === group);
        if (items.length === 0) return null;
        return (
          <section key={group} aria-labelledby={`settings-${group}`} className="flex flex-col gap-3">
            <h2 id={`settings-${group}`} className="text-lg font-bold">
              {t(`groups.${group satisfies Group}`)}
            </h2>
            <Card className="divide-y divide-border">
              {items.map((setting) => (
                <SettingRow key={setting.key} setting={setting} canManage={canManage} />
              ))}
            </Card>
          </section>
        );
      })}
    </div>
  );
}

function SettingRow({ setting, canManage }: { setting: AdminSetting; canManage: boolean }) {
  const t = useTranslations("admin.settings");
  const locale = useLocale();
  const label = locale === "hi" ? setting.labelHi : setting.labelEn;
  const description = locale === "hi" ? setting.descriptionHi : setting.descriptionEn;
  const isDefault = JSON.stringify(setting.value) === JSON.stringify(setting.defaultValue);

  return (
    <div className="flex flex-col gap-3 p-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <h3 className="font-semibold">{label}</h3>
          {description && <p className="text-sm text-muted-foreground">{description}</p>}
        </div>
        <Badge variant={setting.isPublic ? "accent" : "neutral"} className="[&>svg]:size-3">
          {setting.isPublic ? <Globe aria-hidden="true" /> : <Lock aria-hidden="true" />}
          {setting.isPublic ? t("public") : t("internal")}
        </Badge>
      </div>

      {setting.valueType === "boolean" ? (
        <BooleanEditor setting={setting} label={label} canManage={canManage} />
      ) : (
        <ValueEditor setting={setting} label={label} canManage={canManage} />
      )}

      <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-muted-foreground">
        <p>
          {setting.updatedByName
            ? t("lastChanged", {
                name: setting.updatedByName,
                date: new Date(setting.updatedAt).toLocaleString(locale === "hi" ? "hi-IN" : "en-IN", {
                  dateStyle: "medium",
                  timeStyle: "short",
                }),
              })
            : t("neverChanged")}
        </p>
        {canManage && !isDefault && <ResetButton setting={setting} />}
      </div>
    </div>
  );
}

/** Saves the value, then clears the website's cached public settings so the change shows at once. */
function useSaveSetting(setting: AdminSetting) {
  const mutation = useMutation();
  const save = (value: unknown, onSuccess?: () => void) =>
    mutation.run(
      async () => {
        const result = await browserApi.PUT("/api/v1/admin/settings/{key}", {
          params: { path: { key: setting.key } },
          body: { value: value as never, version: Number(setting.version) },
        });
        if (!result.error) await refreshPublicSettings();
        return result;
      },
      { onSuccess },
    );
  return { ...mutation, save };
}

function BooleanEditor({
  setting,
  label,
  canManage,
}: {
  setting: AdminSetting;
  label: string;
  canManage: boolean;
}) {
  const t = useTranslations("admin.settings");
  const { save, pending, error } = useSaveSetting(setting);
  const on = (setting.value as unknown) === true;

  return (
    <div className="flex flex-col gap-2">
      <button
        type="button"
        role="switch"
        aria-checked={on}
        aria-label={label}
        disabled={!canManage || pending}
        onClick={() => save(!on)}
        className="flex min-h-11 w-fit items-center gap-3 rounded-full focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-60"
      >
        <span
          aria-hidden="true"
          className={cn(
            "relative h-7 w-12 rounded-full transition-colors motion-reduce:transition-none",
            on ? "bg-success" : "bg-border",
          )}
        >
          <span
            className={cn(
              "absolute top-1 left-1 size-5 rounded-full bg-surface shadow transition-transform motion-reduce:transition-none",
              on && "translate-x-5",
            )}
          />
        </span>
        <span className="text-sm font-semibold">{on ? t("on") : t("off")}</span>
      </button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}

function ValueEditor({
  setting,
  label,
  canManage,
}: {
  setting: AdminSetting;
  label: string;
  canManage: boolean;
}) {
  const t = useTranslations("admin.settings");
  const locale = useLocale();
  const isMoney = setting.valueType === "money";
  const isPercent = isPercentSetting(setting);
  const isNumber = isMoney || setting.valueType === "integer";
  const current = toInput(setting);
  const [draft, setDraft] = useState(current);
  const [confirming, setConfirming] = useState(false);
  const [saved, setSaved] = useState(false);
  const { save, pending, error, clearError } = useSaveSetting(setting);

  const value = fromInput(setting, draft);
  const min = setting.minValue === null ? null : Number(setting.minValue);
  const max = setting.maxValue === null ? null : Number(setting.maxValue);
  const valid =
    value !== null &&
    (!isNumber ||
      (Number.isInteger(value) &&
        (min === null || Number(value) >= min) &&
        (max === null || Number(value) <= max)));
  const changed = draft !== current;

  const hint = isMoney
    ? t("rangeHint", { min: formatPaise(min ?? 0, locale), max: formatPaise(max ?? 0, locale) })
    : isPercent
      ? t("rangeHint", { min: percentText(min ?? 0), max: percentText(max ?? 0) })
      : isNumber
        ? t("rangeHint", { min: String(min ?? ""), max: String(max ?? "") })
        : t("maxLengthHint", { max: Number(setting.maxLength ?? 2000) });

  function submit() {
    if (!valid) return;
    if ((isMoney || isPercent) && !confirming) {
      setConfirming(true);
      return;
    }
    void save(value, () => {
      setConfirming(false);
      setSaved(true);
    });
  }

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="sm:w-72">
          <Input
            label={t("value")}
            aria-label={label}
            prefix={isMoney ? "₹" : undefined}
            type={isNumber ? "number" : "text"}
            inputMode={isMoney || isPercent ? "decimal" : isNumber ? "numeric" : undefined}
            step={isMoney || isPercent ? "0.01" : isNumber ? "1" : undefined}
            maxLength={isNumber ? undefined : Number(setting.maxLength ?? 2000)}
            value={draft}
            disabled={!canManage || pending}
            hint={hint}
            error={changed && !valid ? t("invalid") : undefined}
            onChange={(event) => {
              setDraft(event.target.value);
              setConfirming(false);
              setSaved(false);
              clearError();
            }}
          />
        </div>
        {canManage && !confirming && (
          <Button type="submit" disabled={!changed || !valid || pending} className="sm:mb-6">
            {t("save")}
          </Button>
        )}
      </div>

      {confirming && value !== null && (
        <div
          className="flex flex-col gap-3 rounded-lg border border-accent/40 bg-accent-soft p-4"
          role="alert"
        >
          <p className="text-sm font-medium">
            {t("confirmMoney", {
              from: isPercent
                ? percentText(Number(setting.value))
                : formatPaise(Number(setting.value), locale),
              to: isPercent ? percentText(Number(value)) : formatPaise(Number(value), locale),
            })}
          </p>
          <div className="flex flex-wrap gap-2">
            <Button type="submit" disabled={pending}>
              {t("confirm")}
            </Button>
            <Button type="button" variant="ghost" onClick={() => setConfirming(false)}>
              {t("cancel")}
            </Button>
          </div>
        </div>
      )}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      {saved && !changed && <FormMessage tone="success">{t("saved")}</FormMessage>}
    </form>
  );
}

function ResetButton({ setting }: { setting: AdminSetting }) {
  const t = useTranslations("admin.settings");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const defaultText =
    setting.valueType === "money"
      ? formatPaise(Number(setting.defaultValue), locale)
      : isPercentSetting(setting)
        ? percentText(Number(setting.defaultValue))
        : setting.valueType === "boolean"
          ? (setting.defaultValue as unknown) === true
            ? t("on")
            : t("off")
          : String(setting.defaultValue) || t("empty");

  return (
    <div className="flex flex-col items-end gap-1">
      <button
        type="button"
        disabled={pending}
        onClick={() =>
          run(async () => {
            const result = await browserApi.POST("/api/v1/admin/settings/{key}/reset", {
              params: { path: { key: setting.key } },
              body: { version: Number(setting.version) },
            });
            if (!result.error) await refreshPublicSettings();
            return result;
          })
        }
        className="inline-flex min-h-11 items-center gap-1.5 rounded-lg px-2 font-semibold text-primary hover:underline focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none disabled:opacity-60"
      >
        <RotateCcw className="size-3.5" aria-hidden="true" />
        {t("reset", { value: defaultText })}
      </button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </div>
  );
}

/** Rates are stored in hundredths of a percent (key ending in _bps: 500 = 5%) and shown in percent. */
const isPercentSetting = (setting: AdminSetting) => setting.key.endsWith("_bps");
const percentText = (bps: number) => `${bps / 100}%`;

/** The stored value as the text field shows it (money in rupees, rates in percent). */
function toInput(setting: AdminSetting): string {
  const value = setting.value as unknown;
  if (setting.valueType === "money" || isPercentSetting(setting)) return String(Number(value) / 100);
  return value === null || value === undefined ? "" : String(value);
}

/** The text field's content as the value to send, or null when it is not a valid number. */
function fromInput(setting: AdminSetting, input: string): number | string | null {
  if (setting.valueType === "text") return input.trim();
  const trimmed = input.trim();
  if (!trimmed) return null;
  const number = Number(trimmed);
  if (!Number.isFinite(number)) return null;
  return setting.valueType === "money" || isPercentSetting(setting) ? Math.round(number * 100) : number;
}
