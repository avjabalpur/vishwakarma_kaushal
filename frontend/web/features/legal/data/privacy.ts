import type { LegalDocument } from "./types";

/**
 * Privacy policy: DRAFT, pending legal review (DPDP Act 2023, UIDAI guidance on Aadhaar). It describes only what the
 * product does today. English only until a reviewed Hindi version exists.
 */
export const privacyPolicy: LegalDocument = {
  updated: "2026-12-13",
  sections: [
    {
      title: "Who we are",
      paragraphs: [
        "Vishwakarma Kaushal (vishwakarmakaushal.com) is a marketplace where customers find and book skilled professionals from the Vishwakarma community. This policy explains what personal data we collect, why, who can see it and what you can do about it.",
      ],
    },
    {
      title: "What we collect",
      items: [
        "Everyone: your mobile number (to sign you in with a one-time code), your name, preferred language and city.",
        "Customers: the addresses you save for bookings, and your bookings, ratings, reviews and feedback.",
        "Professionals: your profile (name, business name, experience, services, prices, working area), profile photo, portfolio photos, community details and verification documents, including the full Aadhaar card.",
        "Bookings: dates and times, the work described, photos added to the booking, quotations, payments recorded by you and the professional, completion details and reviews.",
        "Technical: cookies that keep you signed in and remember your language. Sign-in cookies cannot be read by scripts on the page.",
      ],
    },
    {
      title: "How we use it",
      items: [
        "To sign you in and keep your account secure.",
        "To show customers suitable professionals near them, and to run bookings, quotations, payments records and reviews.",
        "To check that professionals are approved members of the Vishwakarma community before they can take work.",
        "To send you notifications in the app about your bookings, verification and account.",
        "To answer feedback and complaints, prevent misuse and improve the platform.",
      ],
    },
    {
      title: "Who can see what",
      items: [
        "A professional's public page shows their name, business name, photo, services, prices, portfolio and reviews. It never shows their phone number or address.",
        "The customer and the professional see each other's phone number and the exact address only after a booking is confirmed.",
        "Customers' reviews of professionals are public with the customer's first name only.",
        "Verification documents are private. Only authorised members of our team who review registrations can open them, and every opening is recorded. They are never available through a public link.",
        "We do not sell your personal data.",
      ],
    },
    {
      title: "Aadhaar",
      paragraphs: [
        "Professionals upload their Aadhaar card only to verify their identity for registration, and only after agreeing to this use. We do not extract, store separately or display the Aadhaar number, and we do not use the card for any other purpose.",
      ],
    },
    {
      title: "How long we keep data",
      items: [
        "Account and booking information: while your account is active, and afterwards as long as needed for records, disputes and the law.",
        "Verification documents: kept as the record of how a registration was checked, including after a decision or when an account is closed.",
        "The record of actions taken by our team (audit log): 3 years.",
      ],
    },
    {
      title: "Your choices",
      items: [
        "You can change your name and language in Settings, and sign out of all devices at any time.",
        "You can ask us to see, correct or delete your personal data, or withdraw a consent you gave, using the contact details below. Some records may have to be kept, as described above.",
      ],
    },
    {
      title: "Changes to this policy",
      paragraphs: [
        "We will update this page when our practices change and show the date of the latest version at the top.",
      ],
    },
  ],
};
