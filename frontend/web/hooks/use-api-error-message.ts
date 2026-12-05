import { useTranslations } from "next-intl";
import { useCallback } from "react";
import { errorCodeOf } from "@/services/api/errors";

/** Turns an API problem (errorCode) into a translated message, with a generic fallback. */
export function useApiErrorMessage() {
  const t = useTranslations("errors");
  return useCallback(
    (error: unknown): string => {
      const code = errorCodeOf(error);
      return code && t.has(code as never) ? t(code as never) : t("generic");
    },
    [t],
  );
}
