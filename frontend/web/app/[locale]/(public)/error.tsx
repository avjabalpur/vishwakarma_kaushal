"use client";

import { Container } from "@/components/shared/container";
import { ErrorMessage } from "@/components/shared/error-message";

/** A public or customer page that could not be loaded; the header and footer stay. */
export default function PublicError({ error, retry }: { error: unknown; retry: () => void }) {
  return (
    <Container className="py-16">
      <ErrorMessage error={error} retry={retry} />
    </Container>
  );
}
