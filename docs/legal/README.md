# Legal texts

Status: **drafts, pending legal review** (DPDP Act 2023; UIDAI guidance on Aadhaar). Do not treat them as final.

| Page | Content |
|---|---|
| `/privacy` Privacy policy | `frontend/web/features/legal/data/privacy.ts` |
| `/terms` Terms of use | `frontend/web/features/legal/data/terms.ts` |

- The drafts describe only what the product does today. Rules that are not decided yet (cancellation and refunds,
  fees, commission, eligibility beyond the evidence rules) are deliberately not stated.
- English only: Hindi pages show the English text with a note until a reviewed Hindi version exists (legal text is
  never machine-translated).
- When the reviewed text arrives, replace the data files, update `updated`, and remove the draft notice
  (`legal.draft` in `features/legal/i18n`).
- Customers accept both during onboarding (links in the checkbox); both are linked from the site footer.
