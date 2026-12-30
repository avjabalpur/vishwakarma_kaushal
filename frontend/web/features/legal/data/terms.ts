import type { LegalDocument } from "./types";

/**
 * Terms of use: DRAFT, pending legal review. They describe how the platform works today; rules that are not decided
 * yet (cancellation and refunds, fees, commission) are not stated. English only until a reviewed Hindi version exists.
 */
export const termsOfUse: LegalDocument = {
  updated: "2026-12-13",
  sections: [
    {
      title: "About these terms",
      paragraphs: [
        "These terms apply when you use Vishwakarma Kaushal (vishwakarmakaushal.com) as a customer or as a professional. By creating an account you agree to them.",
      ],
    },
    {
      title: "What the platform does",
      paragraphs: [
        "Vishwakarma Kaushal helps customers find and book professionals. The work itself is agreed and carried out between the customer and the professional; Vishwakarma Kaushal is not a party to that work.",
      ],
    },
    {
      title: "Your account",
      items: [
        "You sign in with your mobile number and a one-time code. Keep your phone secure and do not share the code.",
        "Give true information about yourself. One person, one account.",
        "We may block an account that breaks these terms or is used for fraud or abuse.",
      ],
    },
    {
      title: "Professionals",
      items: [
        "Only members of the Vishwakarma community who have been approved by our team can offer services. Approval needs the documents asked for during registration.",
        "Professionals keep their profile, services and prices accurate and do the work they accept with care.",
        "We may suspend a professional, with a reason, for example after serious complaints.",
      ],
    },
    {
      title: "Bookings and prices",
      items: [
        "Listed prices are a guide. Where the work needs a visit or an inspection, the professional sends a quotation in the app and the price is fixed when the customer accepts it.",
        "A visit charge, where the professional has one, is shown before booking, together with the work amount above which it is waived.",
        "The customer gives the professional a completion code only when the work is done. Entering it marks the booking as completed.",
        "A customer can cancel a booking before the work has started.",
      ],
    },
    {
      title: "Payments",
      paragraphs: [
        "At present customers pay the professional directly (for example in cash or by UPI). Payments are recorded in the app so both sides can see what has been paid. Vishwakarma Kaushal does not collect or hold these payments, and is not responsible for payments made outside the records in the app.",
      ],
    },
    {
      title: "Reviews, feedback and conduct",
      items: [
        "After a completed booking the customer and the professional may rate each other. Reviews must be honest and about the booking.",
        "Reviews are published at once. We may hide reviews that are abusive or misleading.",
        "Do not harass, threaten or cheat anyone, upload unlawful content, or use the platform to contact people for other purposes.",
      ],
    },
    {
      title: "Offers and referrals",
      paragraphs: [
        "Welcome offers and referral rewards follow the rules shown in the app at the time. We may change or end them for future bookings and referrals.",
      ],
    },
    {
      title: "Changes and contact",
      paragraphs: [
        "We may update these terms. The date of the latest version is shown at the top. For questions, use the contact details below.",
      ],
    },
  ],
};
