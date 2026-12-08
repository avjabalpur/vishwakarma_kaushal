"use client";

import { Camera, Trash2 } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId, type ReactNode } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button, buttonVariants } from "@/components/ui/button";
import { useMutation } from "@/hooks/use-mutation";
import { removeProfilePhoto, uploadProfilePhoto } from "../lib/upload-photo";

/**
 * Profile photo: pick a picture from the phone or computer (it is shrunk before upload), change or remove it.
 * The current photo is rendered on the server and passed in as `preview`; it refreshes after each change.
 */
export function ProfilePhotoField({ preview, hasPhoto }: { preview: ReactNode; hasPhoto: boolean }) {
  const t = useTranslations("providerOnboarding.photo");
  const inputId = useId();
  const hintId = useId();
  const upload = useMutation();
  const remove = useMutation();
  const pending = upload.pending || remove.pending;
  const error = upload.error ?? remove.error;

  return (
    <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
      {preview}
      <div className="flex flex-col gap-2">
        <div>
          <p className="font-semibold">{t("label")}</p>
          <p id={hintId} className="text-sm text-muted-foreground">
            {t("hint")}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <label
            htmlFor={inputId}
            aria-disabled={pending}
            className={buttonVariants({
              variant: hasPhoto ? "outline" : "primary",
              size: "sm",
              className: pending ? "pointer-events-none opacity-60" : "cursor-pointer",
            })}
          >
            <Camera className="size-4" aria-hidden="true" />
            {upload.pending ? t("uploading") : hasPhoto ? t("change") : t("choose")}
          </label>
          <input
            id={inputId}
            type="file"
            accept="image/*"
            aria-describedby={hintId}
            className="sr-only"
            disabled={pending}
            onChange={(e) => {
              const file = e.target.files?.[0];
              e.target.value = "";
              if (file) void upload.run(() => uploadProfilePhoto(file));
            }}
          />
          {hasPhoto && (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              disabled={pending}
              onClick={() => void remove.run(removeProfilePhoto)}
            >
              <Trash2 className="size-4" aria-hidden="true" />
              {remove.pending ? t("removing") : t("remove")}
            </Button>
          )}
        </div>
        {error && <FormMessage tone="error">{error}</FormMessage>}
      </div>
    </div>
  );
}
