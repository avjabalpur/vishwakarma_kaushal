import { useTranslations } from "next-intl";
import { Select } from "@/components/ui/select";
import type { SortOption } from "@/lib/list-query";

type SortSelectProps = {
  value: string;
  onChange: (value: string) => void;
  options: SortOption[];
  /** Extra classes for the select, e.g. to match a form's field height. */
  className?: string;
  /** The name of the list's own order (the first choice); "Default order" when not given. */
  defaultLabel?: string;
};

/** A labelled "Sort by" menu for list filters (use inside a client component). The first choice is the list's own order. */
export function SortSelect({ value, onChange, options, className, defaultLabel }: SortSelectProps) {
  const t = useTranslations("common.sort");
  return (
    <Select label={t("label")} value={value} onChange={(e) => onChange(e.target.value)} className={className}>
      <option value="">{defaultLabel ?? t("default")}</option>
      {options.map((option) => (
        <option key={option.value} value={option.value}>
          {option.label}
        </option>
      ))}
    </Select>
  );
}
