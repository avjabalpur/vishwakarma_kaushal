import type { ReactNode } from "react";
import { getCurrentUser } from "../queries/get-current-user";

/** Shows its content only to visitors who are not signed in. Reads the session: render inside <Suspense>. */
export async function SignedOutOnly({ children }: { children: ReactNode }) {
  return (await getCurrentUser()) ? null : children;
}
