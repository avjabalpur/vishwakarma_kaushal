"use client";

import { ErrorMessage } from "@/components/shared/error-message";

/** A page of this panel that could not be loaded; the menu stays. */
export default function AdminError({ error, retry }: { error: unknown; retry: () => void }) {
  return <ErrorMessage error={error} retry={retry} />;
}
