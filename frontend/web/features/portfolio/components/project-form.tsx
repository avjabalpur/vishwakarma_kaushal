"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { MIN_YEAR, type PortfolioProject } from "../types/portfolio";

export type ServiceOption = { id: string; name: string };

/** Add a project, or edit one (project given). Place is a town or area only, never a customer's address. */
export function ProjectForm({
  project,
  services,
  onDone,
}: {
  project?: PortfolioProject;
  services: ServiceOption[];
  onDone?: () => void;
}) {
  const t = useTranslations("portfolio.form");
  const { run, pending, error } = useMutation();
  const thisYear = new Date().getFullYear();
  const [title, setTitle] = useState(project?.title ?? "");
  const [categoryId, setCategoryId] = useState(project?.categoryId ?? "");
  const [description, setDescription] = useState(project?.description ?? "");
  const [place, setPlace] = useState(project?.place ?? "");
  const [year, setYear] = useState(project?.year == null ? "" : String(project.year));

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        const body = {
          title: title.trim(),
          categoryId: categoryId || null,
          description: description.trim() || null,
          place: place.trim() || null,
          year: year ? Number(year) : null,
        };
        void run(
          () =>
            project
              ? browserApi.PUT("/api/v1/me/provider/portfolio/{projectId}", {
                  params: { path: { projectId: project.id } },
                  body,
                })
              : browserApi.POST("/api/v1/me/provider/portfolio", { body }),
          {
            onSuccess: () => {
              if (!project) {
                setTitle("");
                setCategoryId("");
                setDescription("");
                setPlace("");
                setYear("");
              }
              onDone?.();
            },
          },
        );
      }}
    >
      <Input
        label={t("title")}
        hint={t("titleHint")}
        required
        minLength={3}
        maxLength={100}
        value={title}
        onChange={(e) => setTitle(e.target.value)}
      />
      <Select label={t("service")} value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
        <option value="">{t("noService")}</option>
        {services.map((s) => (
          <option key={s.id} value={s.id}>
            {s.name}
          </option>
        ))}
      </Select>
      <Textarea
        label={t("description")}
        hint={t("descriptionHint")}
        maxLength={1000}
        rows={3}
        value={description}
        onChange={(e) => setDescription(e.target.value)}
      />
      <div className="grid gap-4 sm:grid-cols-2">
        <Input
          label={t("place")}
          hint={t("placeHint")}
          maxLength={80}
          value={place}
          onChange={(e) => setPlace(e.target.value)}
        />
        <Input
          label={t("year")}
          type="number"
          inputMode="numeric"
          min={MIN_YEAR}
          max={thisYear}
          value={year}
          onChange={(e) => setYear(e.target.value)}
        />
      </div>
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={pending} disabled={title.trim().length < 3}>
          {project ? t("save") : t("add")}
        </Button>
        {project && onDone && (
          <Button type="button" variant="ghost" onClick={onDone}>
            {t("cancel")}
          </Button>
        )}
      </div>
    </form>
  );
}
