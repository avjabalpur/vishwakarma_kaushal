import { cva, type VariantProps } from "class-variance-authority";
import type { HTMLAttributes } from "react";
import { cn } from "@/lib/cn";

const badgeVariants = cva("inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-semibold", {
  variants: {
    variant: {
      neutral: "bg-background text-muted-foreground ring-1 ring-border",
      accent: "bg-accent-soft text-navy-900 ring-1 ring-accent/40",
      success: "bg-success-soft text-success-strong ring-1 ring-success/30",
      danger: "bg-danger-soft text-danger-strong ring-1 ring-danger/30",
    },
  },
  defaultVariants: { variant: "neutral" },
});

type BadgeProps = HTMLAttributes<HTMLSpanElement> & VariantProps<typeof badgeVariants>;

export function Badge({ className, variant, ...props }: BadgeProps) {
  return <span className={cn(badgeVariants({ variant }), className)} {...props} />;
}
