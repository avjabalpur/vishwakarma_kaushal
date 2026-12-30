import "server-only";

/** The API could not answer (it is down, overloaded or failing). The nearest error.tsx shows "try again". */
export class ApiUnavailableError extends Error {
  constructor(cause?: unknown) {
    super("The API is unavailable", { cause });
    this.name = "ApiUnavailableError";
  }
}

/** True for answers that say nothing about the record or the session: a failing or overloaded API. */
export function isUnavailable(response: Response): boolean {
  return response.status >= 500 || response.status === 429;
}

/**
 * The data, or null when the API answered that there is none for this visitor (not found, not theirs, signed out).
 * Throws ApiUnavailableError when it could not answer, so "not found" is never shown for a record that exists.
 */
export async function readOrThrow<T>(
  request: () => Promise<{ data?: T; response: Response }>,
): Promise<T | null> {
  let result: { data?: T; response: Response };
  try {
    result = await request();
  } catch (error) {
    throw new ApiUnavailableError(error);
  }
  if (isUnavailable(result.response)) throw new ApiUnavailableError();
  return result.data ?? null;
}
