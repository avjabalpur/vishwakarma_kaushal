import { SearchX } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { buttonVariants } from "@/components/ui/button";
import { Link } from "@/i18n/navigation";

/** An address or record that does not exist, shown inside the area's own header and menu. */
export async function NotFoundMessage({ homeHref }: { homeHref: string }) {
  const t = await getTranslations("common.notFound");
  return (
    <EmptyState
      icon={<SearchX />}
      title={t("title")}
      titleAs="h1"
      text={t("text")}
      action={
        <Link href={homeHref} className={buttonVariants({ size: "sm" })}>
          {t("home")}
        </Link>
      }
    />
  );
}
