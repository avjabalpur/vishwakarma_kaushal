import { useId, type InputHTMLAttributes, type ReactNode } from "react";
import { cn } from "@/lib/cn";

type InputProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string;
  hint?: string;
  error?: string;
  /** Content shown inside the field before the text, e.g. "+91". */
  prefix?: ReactNode;
};

/** Text input with a visible label; hint and error are linked to the field for screen readers. */
export function Input({ label, hint, error, prefix, id, className, required, ...props }: InputProps) {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const hintId = hint ? `${inputId}-hint` : undefined;
  const errorId = error ? `${inputId}-error` : undefined;

  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={inputId} className="text-sm font-medium text-foreground">
        {label}
        {required && (
          <span className="text-danger-strong" aria-hidden="true">
            {" "}
            *
          </span>
        )}
      </label>
      <div
        className={cn(
          "flex h-12 items-center rounded-(--radius-control) border bg-surface focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-ring",
          error ? "border-danger" : "border-border",
        )}
      >
        {prefix && <span className="pl-4 text-base text-muted-foreground">{prefix}</span>}
        <input
          id={inputId}
          required={required}
          aria-invalid={error ? true : undefined}
          aria-describedby={[hintId, errorId].filter(Boolean).join(" ") || undefined}
          className={cn(
            "h-full w-full min-w-0 rounded-(--radius-control) bg-transparent px-4 text-base text-foreground placeholder:text-muted-foreground focus:outline-none",
            prefix && "pl-2",
            className,
          )}
          {...props}
        />
      </div>
      {hint && !error && (
        <p id={hintId} className="text-sm text-muted-foreground">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} role="alert" className="text-sm text-danger-strong">
          {error}
        </p>
      )}
    </div>
  );
}
