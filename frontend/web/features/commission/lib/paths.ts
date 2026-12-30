/** The professional's page for what they owe the platform. */
export const PROVIDER_PAYMENTS_PATH = "/provider/payments";

/** The admin commission list, and one professional's ledger. */
export const ADMIN_COMMISSION_PATH = "/admin/commission";
export const adminCommissionPath = (providerId: string) => `${ADMIN_COMMISSION_PATH}/${providerId}`;
