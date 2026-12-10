import { Images } from "lucide-react";
import { useTranslations } from "next-intl";
import type { PortfolioProject } from "../types/portfolio";
import { ProjectCard } from "./project-card";

/** A professional's published work on their public page, labelled as shared by them (not checked by us). */
export function PortfolioGallery({
  providerId,
  projects,
}: {
  providerId: string;
  projects: PortfolioProject[];
}) {
  const t = useTranslations("portfolio.public");
  return (
    <section className="flex flex-col gap-3" aria-labelledby="portfolio-title">
      <div className="flex flex-col gap-1">
        <h2 id="portfolio-title" className="flex items-center gap-2 text-lg font-semibold">
          <Images className="size-5 text-primary" aria-hidden="true" />
          {t("title")}
        </h2>
        <p className="text-sm text-muted-foreground">{t("disclaimer")}</p>
      </div>
      {projects.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("empty")}</p>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {projects.map((project) => (
            <ProjectCard key={project.id} providerId={providerId} project={project} />
          ))}
        </div>
      )}
    </section>
  );
}
