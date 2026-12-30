/**
 * How a professional is called everywhere: a business by its business name with its owner below; a person by their own
 * name with their business name, if any, below.
 */
export function providerNames(provider: {
  accountType: string;
  businessName?: string | null;
  displayName?: string | null;
}): { title: string; owner: string | null; businessName: string | null } {
  const { businessName, displayName } = provider;
  if (provider.accountType === "business" && businessName) {
    return { title: businessName, owner: displayName ?? null, businessName: null };
  }
  return { title: displayName ?? businessName ?? "", owner: null, businessName: businessName ?? null };
}
