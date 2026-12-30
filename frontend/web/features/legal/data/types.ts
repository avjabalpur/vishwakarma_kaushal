/** A legal document as content: plain sections of paragraphs and bullet points. */
export type LegalSection = { title: string; paragraphs?: string[]; items?: string[] };
export type LegalDocument = { updated: string; sections: LegalSection[] };
