import { BadgeCheck, Users } from "lucide-react";
import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";
import { isTeamSizeBand } from "@/lib/team-size";

/**
 * "Verified by us" for an individual professional; for a business, "Verified business" (the owner was verified, not
 * each worker) and its declared team size.
 */
export function VerifiedBadge({
  accountType,
  teamSizeBand,
}: {
  accountType: string;
  teamSizeBand?: string | null;
}) {
  const t = useTranslations("providers.result");
  const tCommon = useTranslations("common");
  if (accountType !== "business") {
    return (
      <Badge variant="success">
        <BadgeCheck className="size-3" aria-hidden="true" />
        {t("verified")}
      </Badge>
    );
  }
  return (
    <>
      <Badge variant="success">
        <BadgeCheck className="size-3" aria-hidden="true" />
        {t("verifiedBusiness")}
      </Badge>
      {isTeamSizeBand(teamSizeBand) && (
        <Badge>
          <Users className="size-3" aria-hidden="true" />
          {tCommon(`teamSize.${teamSizeBand}`)}
        </Badge>
      )}
    </>
  );
}
