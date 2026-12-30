/** The team size bands a business account declares (docs/architecture/business-accounts.md). Labels: common.teamSize. */
export const TEAM_SIZE_BANDS = ["1_10", "11_25", "26_50", "51_100", "100_plus"] as const;
export type TeamSizeBand = (typeof TEAM_SIZE_BANDS)[number];

export function isTeamSizeBand(value: string | null | undefined): value is TeamSizeBand {
  return TEAM_SIZE_BANDS.includes(value as TeamSizeBand);
}
