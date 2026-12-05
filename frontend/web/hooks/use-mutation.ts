import { useCallback, useState } from "react";
import { useRouter } from "@/i18n/navigation";
import { useApiErrorMessage } from "./use-api-error-message";

type MutationResult = { error?: unknown };

/**
 * Runs an API call from a Client Component and refreshes server-rendered data afterwards.
 * Exposes a pending flag and a translated error message (from the API's errorCode).
 */
export function useMutation() {
  const router = useRouter();
  const errorMessage = useApiErrorMessage();
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const run = useCallback(
    async (call: () => Promise<MutationResult>, options?: { onSuccess?: () => void }): Promise<boolean> => {
      setPending(true);
      setError(null);
      try {
        const result = await call();
        if (result.error !== undefined) {
          setError(errorMessage(result.error));
          return false;
        }
        options?.onSuccess?.();
        router.refresh();
        return true;
      } catch {
        setError(errorMessage(undefined));
        return false;
      } finally {
        setPending(false);
      }
    },
    [errorMessage, router],
  );

  return { run, pending, error, clearError: () => setError(null) };
}
