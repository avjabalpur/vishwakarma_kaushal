import { SEARCH_WORDS } from "../data/search-words";

type Named = { slug: string; nameEn: string; nameHi: string };
type WordMatch = (word: string, typed: string) => boolean;

/** Words that say nothing about the kind of work. Used only when nothing else was typed. */
const FILLER = new Set(
  "a an and at for i in me my near need nearby of service services some someone the to want with work wala ka ke ki का के की काम चाहिए वाला".split(
    " ",
  ),
);

/**
 * The trades and services for what someone typed. A trade that matches keeps all its services; otherwise only the
 * services that match (their trade's words count too, so "fridge repair" works). Understands who does the work
 * ("plumber") and Hindi in both scripts, and tries again allowing small typing mistakes when nothing matches exactly.
 */
export function matchTrades<S extends Named, T extends Named & { services: S[] }>(
  trades: T[],
  query: string | undefined,
): T[] {
  const words = toWords(query ?? "");
  const meaningful = words.filter((word) => !FILLER.has(word));
  const typed = meaningful.length > 0 ? meaningful : words;
  if (typed.length === 0) return trades;

  const exact = select(trades, typed, startsOrContains);
  return exact.length > 0 ? exact : select(trades, typed, almostSame);
}

function select<S extends Named, T extends Named & { services: S[] }>(
  trades: T[],
  typed: string[],
  match: WordMatch,
): T[] {
  return trades.flatMap((trade) => {
    const inTrade = typed.map((t) => wordsOf(trade).some((word) => match(word, t)));
    if (inTrade.every(Boolean)) return [trade];
    const services = trade.services.filter((service) => {
      const inService = typed.map((t) => wordsOf(service).some((word) => match(word, t)));
      return inService.some(Boolean) && inService.every((found, i) => found || inTrade[i]);
    });
    return services.length > 0 ? [{ ...trade, services }] : [];
  });
}

function wordsOf(item: Named): string[] {
  return toWords([item.nameEn, item.nameHi, ...(SEARCH_WORDS[item.slug] ?? [])].join(" "));
}

/** Lower-case words without punctuation. The dot under Hindi letters (फ़ / फ) is ignored: many people leave it out. */
function toWords(text: string): string[] {
  return text
    .normalize("NFD")
    .replaceAll("\u093c", "")
    .toLowerCase()
    .split(/[^\p{L}\p{M}\p{N}]+/u)
    .filter(Boolean);
}

/** The start of a word; from four letters on, also inside it ("proofing" in "waterproofing"). */
function startsOrContains(word: string, typed: string): boolean {
  return word.startsWith(typed) || (typed.length >= 4 && word.includes(typed));
}

/** The same word with one mistake from five letters on, or two from eight. The first letter must be right. */
function almostSame(word: string, typed: string): boolean {
  const allowed = typed.length >= 8 ? 2 : typed.length >= 5 ? 1 : 0;
  return word[0] === typed[0] && editDistance(word, typed) <= allowed;
}

/** How many letters must be added, removed or changed to turn one word into the other (Levenshtein). */
function editDistance(a: string, b: string): number {
  let row = Array.from({ length: b.length + 1 }, (_, i) => i);
  for (let i = 1; i <= a.length; i++) {
    const next = [i];
    for (let j = 1; j <= b.length; j++) {
      next[j] = Math.min(row[j] + 1, next[j - 1] + 1, row[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1));
    }
    row = next;
  }
  return row[b.length];
}
