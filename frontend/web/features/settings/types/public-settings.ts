/** Platform settings admins control that are safe for everyone (GET /api/v1/settings), in a typed shape. */
export type PublicSettings = {
  joiningFee: { enabled: boolean; amountPaise: number };
  welcomeKitEnabled: boolean;
  support: { phone: string; email: string };
};

/** Cache tag for the public settings; cleared when an admin saves a setting. */
export const PUBLIC_SETTINGS_TAG = "app-settings";
