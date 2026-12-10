import { ExternalLink, ShieldAlert } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { FormMessage } from "@/components/shared/form-message";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { groupTrades, localizedName } from "@/features/catalog";
import { getCategories } from "@/features/catalog/server";
import { getProviderDashboard } from "@/features/provider-panel/server";
import { Link } from "@/i18n/navigation";
import { providerProfilePath } from "../lib/paths";
import { getOwnPortfolio } from "../queries/get-portfolio";
import { MAX_PROJECTS } from "../types/portfolio";
import { ProjectCard } from "./project-card";
import { ProjectControls, RemovePhotoButton } from "./project-controls";
import { ProjectForm, type ServiceOption } from "./project-form";

/**
 * The professional's portfolio: add projects of past work with photos, edit and delete them. Projects show on their
 * public page at once (once they are approved). Reads at request time: render inside <Suspense>.
 */
export async function PortfolioEditor() {
  const [t, locale, dashboard, projects, categories] = await Promise.all([
    getTranslations("portfolio.editor"),
    getLocale(),
    getProviderDashboard(),
    getOwnPortfolio(),
    getCategories(),
  ]);
  if (!dashboard || projects === null) return <FormMessage tone="error">{t("loadError")}</FormMessage>;

  const providerId = dashboard.profile.id;
  const approved = dashboard.profile.status === "approved";
  const services: ServiceOption[] = groupTrades(categories)
    .flatMap((trade) => trade.services)
    .map((s) => ({ id: s.id, name: localizedName(s, locale) }))
    .sort((a, b) => a.name.localeCompare(b.name, locale));

  return (
    <div className="flex flex-col gap-6">
      <Card className="flex flex-col gap-2 border-accent/40 bg-accent-soft/40 p-4 text-sm">
        <p className="flex items-center gap-2 font-medium">
          <ShieldAlert className="size-4 text-accent-hover" aria-hidden="true" />
          {t("privacyTitle")}
        </p>
        <p>{t("privacyTip")}</p>
      </Card>

      {approved ? (
        <Link
          href={providerProfilePath(providerId)}
          className={buttonVariants({ variant: "outline", size: "sm", className: "self-start" })}
        >
          <ExternalLink className="size-4" aria-hidden="true" />
          {t("viewPublic")}
        </Link>
      ) : (
        <p className="text-sm text-muted-foreground">{t("notApprovedYet")}</p>
      )}

      {projects.length < MAX_PROJECTS ? (
        <Card className="flex flex-col gap-4 p-5">
          <h2 className="font-semibold">{t("addTitle")}</h2>
          <ProjectForm services={services} />
        </Card>
      ) : (
        <p className="text-sm text-muted-foreground">{t("projectLimit", { max: MAX_PROJECTS })}</p>
      )}

      {projects.length === 0 ? (
        <EmptyState title={t("emptyTitle")} text={t("emptyDescription")} />
      ) : (
        <div className="flex flex-col gap-4">
          <h2 className="font-semibold">
            {t("yourProjects", { count: projects.length, max: MAX_PROJECTS })}
          </h2>
          {projects.map((project) => (
            <ProjectCard
              key={project.id}
              providerId={providerId}
              project={project}
              photoActions={(fileId) => <RemovePhotoButton projectId={project.id} fileId={fileId} />}
            >
              {project.status === "hidden" && (
                <FormMessage tone="error">
                  {t("hiddenNotice", { reason: project.hiddenReason ?? "" })}
                </FormMessage>
              )}
              <ProjectControls project={project} services={services} />
            </ProjectCard>
          ))}
        </div>
      )}
    </div>
  );
}
