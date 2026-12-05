import { FlaskConical } from "lucide-react";
import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";

/** Marks fictional preview content. Demo content never shows a "Verified" badge. */
export function DemoBadge() {
  const t = useTranslations("common");
  return (
    <Badge variant="accent">
      <FlaskConical className="size-3" aria-hidden="true" />
      {t("demoProfile")}
    </Badge>
  );
}
