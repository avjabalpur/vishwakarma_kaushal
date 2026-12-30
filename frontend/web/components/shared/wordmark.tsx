import { useTranslations } from "next-intl";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";

/** Text wordmark used until a logo exists: the compact "VK" mark plus the full brand name. */
export function Wordmark({ tone = "dark", className }: { tone?: "dark" | "light"; className?: string }) {
  const t = useTranslations("common");
  return (
    <Link href="/" className={cn("tap-area flex items-center gap-2.5 rounded-md", className)}>
      <span
        aria-hidden="true"
        className="grid size-9 shrink-0 place-items-center rounded-lg bg-accent text-sm font-extrabold text-navy-900"
      >
        VK
      </span>
      <span
        className={cn(
          "text-base leading-tight font-bold sm:text-lg",
          tone === "dark" ? "text-primary" : "text-white",
        )}
      >
        {t("brand")}
      </span>
    </Link>
  );
}
