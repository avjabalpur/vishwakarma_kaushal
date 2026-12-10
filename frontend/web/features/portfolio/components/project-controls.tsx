"use client";

import { Camera, Pencil, Trash2, X } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { uploadPortfolioPhoto } from "../lib/portfolio-photos";
import { MAX_PHOTOS_PER_PROJECT, type PortfolioProject } from "../types/portfolio";
import { ProjectForm, type ServiceOption } from "./project-form";

/** The professional's controls on one of their projects: add a photo, edit the details, delete. */
export function ProjectControls({
  project,
  services,
}: {
  project: PortfolioProject;
  services: ServiceOption[];
}) {
  const t = useTranslations("portfolio.editor");
  const [editing, setEditing] = useState(false);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [caption, setCaption] = useState("");
  const upload = useMutation();
  const remove = useMutation();
  const inputId = useId();
  const canAddPhoto = project.photos.length < MAX_PHOTOS_PER_PROJECT;

  if (editing) {
    return (
      <div className="border-t border-border pt-4">
        <ProjectForm project={project} services={services} onDone={() => setEditing(false)} />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-3 border-t border-border pt-4">
      {canAddPhoto ? (
        <div className="flex flex-col gap-2 sm:flex-row sm:items-end">
          <Input
            label={t("caption")}
            maxLength={200}
            value={caption}
            onChange={(e) => setCaption(e.target.value)}
            className="sm:max-w-xs"
          />
          <label
            htmlFor={inputId}
            className="inline-flex h-11 cursor-pointer items-center gap-2 self-start rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium hover:bg-background has-focus-visible:ring-2 has-focus-visible:ring-ring sm:self-end"
          >
            <Camera className="size-4" aria-hidden="true" />
            {upload.pending
              ? t("uploading")
              : t("addPhoto", { count: project.photos.length, max: MAX_PHOTOS_PER_PROJECT })}
            <input
              id={inputId}
              type="file"
              accept="image/*"
              className="sr-only"
              disabled={upload.pending}
              onChange={(event) => {
                const file = event.target.files?.[0];
                event.target.value = "";
                if (file)
                  void upload.run(() => uploadPortfolioPhoto(project.id, file, caption), {
                    onSuccess: () => setCaption(""),
                  });
              }}
            />
          </label>
        </div>
      ) : (
        <p className="text-sm text-muted-foreground">{t("photoLimit", { max: MAX_PHOTOS_PER_PROJECT })}</p>
      )}
      {upload.error && <FormMessage tone="error">{upload.error}</FormMessage>}

      <div className="flex flex-wrap gap-2">
        <Button variant="outline" size="sm" onClick={() => setEditing(true)}>
          <Pencil className="size-4" aria-hidden="true" />
          {t("edit")}
        </Button>
        {confirmDelete ? (
          <>
            <Button
              variant="primary"
              size="sm"
              loading={remove.pending}
              onClick={() =>
                void remove.run(() =>
                  browserApi.DELETE("/api/v1/me/provider/portfolio/{projectId}", {
                    params: { path: { projectId: project.id } },
                  }),
                )
              }
            >
              {t("confirmDelete")}
            </Button>
            <Button variant="ghost" size="sm" onClick={() => setConfirmDelete(false)}>
              {t("keep")}
            </Button>
          </>
        ) : (
          <Button variant="ghost" size="sm" onClick={() => setConfirmDelete(true)}>
            <Trash2 className="size-4" aria-hidden="true" />
            {t("delete")}
          </Button>
        )}
      </div>
      {remove.error && <FormMessage tone="error">{remove.error}</FormMessage>}
    </div>
  );
}

/** Removes one photo from the professional's project. */
export function RemovePhotoButton({ projectId, fileId }: { projectId: string; fileId: string }) {
  const t = useTranslations("portfolio.editor");
  const { run, pending, error } = useMutation();
  return (
    <>
      <Button
        variant="ghost"
        size="sm"
        loading={pending}
        className="self-start"
        onClick={() =>
          void run(() =>
            browserApi.DELETE("/api/v1/me/provider/portfolio/{projectId}/photos/{fileId}", {
              params: { path: { projectId, fileId } },
            }),
          )
        }
      >
        <X className="size-4" aria-hidden="true" />
        {t("removePhoto")}
      </Button>
      {error && <FormMessage tone="error">{error}</FormMessage>}
    </>
  );
}

/** Admins hide an unsuitable project (with a reason the professional sees) or show it again. */
export function ModerateProject({ project }: { project: PortfolioProject }) {
  const t = useTranslations("portfolio.admin");
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");

  if (project.status === "hidden") {
    return (
      <div className="flex flex-col gap-2 border-t border-border pt-3">
        <p className="text-sm">{t("hiddenReason", { reason: project.hiddenReason ?? "" })}</p>
        <Button
          variant="outline"
          size="sm"
          loading={pending}
          className="self-start"
          onClick={() =>
            void run(() =>
              browserApi.POST("/api/v1/admin/portfolio/{projectId}/restore", {
                params: { path: { projectId: project.id } },
              }),
            )
          }
        >
          {t("restore")}
        </Button>
        {error && <FormMessage tone="error">{error}</FormMessage>}
      </div>
    );
  }

  if (!open) {
    return (
      <Button variant="outline" size="sm" className="self-start" onClick={() => setOpen(true)}>
        {t("hide")}
      </Button>
    );
  }

  return (
    <form
      className="flex flex-col gap-2 border-t border-border pt-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.POST("/api/v1/admin/portfolio/{projectId}/hide", {
              params: { path: { projectId: project.id } },
              body: { reason: reason.trim() },
            }),
          { onSuccess: () => setOpen(false) },
        );
      }}
    >
      <Input
        label={t("reason")}
        hint={t("reasonHint")}
        required
        maxLength={500}
        value={reason}
        onChange={(e) => setReason(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" size="sm" loading={pending} disabled={!reason.trim()}>
          {t("confirmHide")}
        </Button>
        <Button type="button" variant="ghost" size="sm" onClick={() => setOpen(false)}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
