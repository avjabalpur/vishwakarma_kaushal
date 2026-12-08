/** Same alphabet as the API (no 0/O, 1/I/L): 6 characters, upper case. Null when it cannot be a code. */
export function normalizeReferralCode(value: string | null | undefined): string | null {
  const code = value?.trim().toUpperCase() ?? "";
  return /^[A-HJKMNP-Z2-9]{6}$/.test(code) ? code : null;
}
