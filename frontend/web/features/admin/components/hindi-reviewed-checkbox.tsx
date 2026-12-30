import { useTranslations } from "next-intl";

/** Confirms draft Hindi as correct without changing it. Show it only while the Hindi is a draft. */
export function HindiReviewedCheckbox({
  checked,
  onChange,
}: {
  checked: boolean;
  onChange: (checked: boolean) => void;
}) {
  const t = useTranslations("admin.hindiReview");
  return (
    <label className="flex min-h-11 items-start gap-2 text-sm font-medium">
      <input
        type="checkbox"
        className="mt-0.5 size-4 shrink-0"
        checked={checked}
        onChange={(event) => onChange(event.target.checked)}
      />
      <span className="flex flex-col">
        {t("label")}
        <span className="text-xs font-normal text-muted-foreground">{t("hint")}</span>
      </span>
    </label>
  );
}
