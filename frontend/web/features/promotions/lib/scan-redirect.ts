/**
 * Where a scanned QR code sends the visitor: the target page (in the visitor's language) with campaign tags, so visits
 * from print can be told apart. Existing tags in the target are kept. Without a target (unknown, paused or ended code),
 * the homepage.
 */
export function scanRedirectUrl({
  origin,
  locale,
  defaultLocale,
  code,
  targetPath,
}: {
  origin: string;
  locale: string;
  defaultLocale: string;
  code: string;
  targetPath: string | null;
}): URL {
  const prefix = locale === defaultLocale ? "" : `/${locale}`;
  if (!targetPath) return new URL(prefix || "/", origin);

  const url = new URL(targetPath, origin);
  // Only our own site: a target that resolves to another origin is ignored (the API already allows only paths).
  if (url.origin !== new URL(origin).origin) return new URL(prefix || "/", origin);

  url.pathname = prefix + (url.pathname === "/" && prefix ? "" : url.pathname);
  if (!url.searchParams.has("utm_source")) url.searchParams.set("utm_source", "qr");
  if (!url.searchParams.has("utm_medium")) url.searchParams.set("utm_medium", "print");
  if (!url.searchParams.has("utm_campaign")) url.searchParams.set("utm_campaign", code.toUpperCase());
  return url;
}
