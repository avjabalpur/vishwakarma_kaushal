import { getTranslations } from "next-intl/server";
import { FormMessage } from "@/components/shared/form-message";
import { getAdminPortfolio } from "../queries/get-portfolio";
import { ProjectCard } from "./project-card";
import { ModerateProject } from "./project-controls";

/** Admins: a professional's portfolio, hidden projects included, with hide/restore when allowed. */
export async function AdminPortfolio({
  providerId,
  canModerate,
}: {
  providerId: string;
  canModerate: boolean;
}) {
  const [t, projects] = await Promise.all([
    getTranslations("portfolio.admin"),
    getAdminPortfolio(providerId),
  ]);
  if (projects === null) return <FormMessage tone="error">{t("loadError")}</FormMessage>;

  return (
    <section className="flex flex-col gap-3" aria-labelledby="admin-portfolio-title">
      <h2 id="admin-portfolio-title" className="font-semibold">
        {t("title", { count: projects.length })}
      </h2>
      {projects.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("empty")}</p>
      ) : (
        <div className="grid gap-4 lg:grid-cols-2">
          {projects.map((project) => (
            <ProjectCard key={project.id} providerId={providerId} project={project}>
              {canModerate && <ModerateProject project={project} />}
            </ProjectCard>
          ))}
        </div>
      )}
    </section>
  );
}
