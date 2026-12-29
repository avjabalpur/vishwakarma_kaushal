import { Container } from "@/components/shared/container";
import { NotFoundMessage } from "@/components/shared/not-found-message";

export default function PublicNotFound() {
  return (
    <Container className="py-16">
      <NotFoundMessage homeHref="/" />
    </Container>
  );
}
