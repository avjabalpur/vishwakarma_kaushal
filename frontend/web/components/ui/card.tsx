import type { HTMLAttributes } from "react";
import { cn } from "@/lib/cn";

/** Surface container. Compose content inside; it carries no page-specific layout. */
export function Card({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={cn(
        "rounded-(--radius-card) border border-border bg-surface shadow-(--shadow-card)",
        className,
      )}
      {...props}
    />
  );
}
