"use client";

import { Container } from "@/components/shared/container";
import { ErrorMessage } from "@/components/shared/error-message";

/** Anything that fails outside an area's own error page, for example the sign-in check of a panel. */
export default function LocaleError({ error, retry }: { error: unknown; retry: () => void }) {
  return (
    <Container className="py-16">
      <ErrorMessage error={error} retry={retry} />
    </Container>
  );
}
