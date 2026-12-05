/** The API returns RFC 9457 Problem Details with a stable errorCode (e.g. "auth.otp_invalid"). */
export type ApiProblem = {
  status?: number;
  detail?: string;
  errorCode?: string;
};

export function isApiProblem(value: unknown): value is ApiProblem {
  return typeof value === "object" && value !== null && ("errorCode" in value || "status" in value);
}

/** The errorCode of a failed API call, or undefined when the response carried none. */
export function errorCodeOf(error: unknown): string | undefined {
  return isApiProblem(error) && typeof error.errorCode === "string" ? error.errorCode : undefined;
}
