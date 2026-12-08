import { publicEnv } from "@/config/env";
import { getMyReferral } from "../queries/referral-queries";
import { REFERRAL_PATH } from "../types/referral";
import { ReferralCard } from "./referral-card";

/**
 * The invite card for the signed-in user. Shown only while a reward rule for their side is on, or once someone has
 * joined with their code, so nobody is promised rewards that are not running.
 */
export async function MyReferral() {
  const referral = await getMyReferral();
  if (!referral || (referral.offers.length === 0 && Number(referral.invited) === 0)) return null;
  const inviteUrl = `${publicEnv.NEXT_PUBLIC_SITE_URL.replace(/\/$/, "")}${REFERRAL_PATH}/${referral.code}`;
  return <ReferralCard referral={referral} inviteUrl={inviteUrl} />;
}
