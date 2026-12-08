import { cn } from "@/lib/cn";
import { providerPhotoUrl } from "../lib/provider-photo";

const SIZES = {
  md: "size-12 text-base",
  lg: "size-16 text-lg",
  xl: "size-24 text-2xl",
} as const;

function initialsOf(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  return ((parts[0]?.[0] ?? "") + (parts.length > 1 ? (parts.at(-1)?.[0] ?? "") : "")).toUpperCase() || "?";
}

/** A provider's round photo, or their initials when there is none. Decorative: the name is shown next to it. */
export function ProviderAvatar({
  providerId,
  photoId,
  name,
  size = "md",
  className,
}: {
  providerId: string;
  photoId?: string | null;
  name: string;
  size?: keyof typeof SIZES;
  className?: string;
}) {
  const box = cn(
    "shrink-0 overflow-hidden rounded-full bg-navy-900 font-bold text-white",
    SIZES[size],
    className,
  );
  if (!photoId) {
    return (
      <span aria-hidden="true" className={cn(box, "grid place-items-center")}>
        {initialsOf(name)}
      </span>
    );
  }
  return (
    // eslint-disable-next-line @next/next/no-img-element -- served by our API with its own access check; next/image would proxy it
    <img
      src={providerPhotoUrl(providerId, photoId)}
      alt=""
      className={cn(box, "object-cover")}
      loading="lazy"
      decoding="async"
    />
  );
}
