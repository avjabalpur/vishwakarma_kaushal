import { CalendarDays, MapPin } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import type { ReactNode } from "react";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { portfolioPhotoUrl } from "../lib/portfolio-photos";
import type { PortfolioProject } from "../types/portfolio";

/**
 * One portfolio project: title, service, where and when, description and photos (each opens full size). children: the
 * actions of the page showing it (edit, hide…); photoActions: a control under each photo (remove).
 */
export function ProjectCard({
  providerId,
  project,
  children,
  photoActions,
}: {
  providerId: string;
  project: PortfolioProject;
  children?: ReactNode;
  photoActions?: (fileId: string) => ReactNode;
}) {
  const t = useTranslations("portfolio");
  const locale = useLocale();
  const service = locale === "hi" ? project.categoryNameHi : project.categoryNameEn;
  const year = project.year == null ? null : Number(project.year);

  return (
    <Card className="flex flex-col gap-3 p-5">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex flex-col gap-1">
          <h3 className="font-semibold">{project.title}</h3>
          {service && <p className="text-sm text-muted-foreground">{service}</p>}
        </div>
        {project.status === "hidden" && <Badge variant="danger">{t("hiddenBadge")}</Badge>}
      </div>
      {(project.place || year != null) && (
        <p className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground">
          {project.place && (
            <span className="flex items-center gap-1">
              <MapPin className="size-4" aria-hidden="true" />
              {project.place}
            </span>
          )}
          {year != null && (
            <span className="flex items-center gap-1">
              <CalendarDays className="size-4" aria-hidden="true" />
              {year}
            </span>
          )}
        </p>
      )}
      {project.description && <p className="text-sm whitespace-pre-line">{project.description}</p>}
      {project.photos.length > 0 && (
        <ul className="grid grid-cols-2 gap-2 sm:grid-cols-3">
          {project.photos.map((photo, index) => (
            <li key={photo.fileId} className="flex flex-col gap-1">
              <a
                href={portfolioPhotoUrl(providerId, photo.fileId)}
                target="_blank"
                rel="noopener noreferrer"
                className="block rounded-lg focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              >
                {/* eslint-disable-next-line @next/next/no-img-element -- served by the API (public or with the sign-in cookie) */}
                <img
                  src={portfolioPhotoUrl(providerId, photo.fileId)}
                  alt={photo.caption ?? t("photoAlt", { title: project.title, number: index + 1 })}
                  loading="lazy"
                  className="aspect-square w-full rounded-lg border border-border object-cover"
                />
              </a>
              {photo.caption && <span className="text-xs text-muted-foreground">{photo.caption}</span>}
              {photoActions?.(photo.fileId)}
            </li>
          ))}
        </ul>
      )}
      {children}
    </Card>
  );
}
