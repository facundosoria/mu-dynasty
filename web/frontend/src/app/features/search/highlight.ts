import MiniSearch from 'minisearch';
import { normalizeTerm } from './search-documents';

export interface TitlePart {
  readonly text: string;
  readonly match: boolean;
}

const WORD = /[\p{L}\p{M}\p{N}]+/gu;

/** The words of a query, split and normalized as the index does. */
export function queryTerms(query: string): string[] {
  const tokenize = MiniSearch.getDefault('tokenize') as (text: string) => string[];
  return tokenize(query).flatMap((token) => normalizeTerm(token) ?? []);
}

/** How many characters at the start of `word` read as `term`; an accent counts with its letter. */
function lengthOf(word: string, term: string): number {
  let length = term.length;
  while (
    length < word.length &&
    (normalizeTerm(word.slice(0, length)) ?? '').length < term.length
  ) {
    length += 1;
  }
  return length;
}

/** The title cut in the parts that match one of the normalized terms and the parts that do not. */
export function highlight(title: string, terms: readonly string[]): TitlePart[] {
  const longestFirst = [...terms].sort((a, b) => b.length - a.length);
  const parts: TitlePart[] = [];
  let done = 0;
  for (const { 0: word, index } of title.matchAll(WORD)) {
    const normalized = normalizeTerm(word) ?? '';
    const term = longestFirst.find((candidate) => normalized.startsWith(candidate));
    if (!term) continue;
    const end = index + lengthOf(word, term);
    if (index > done) parts.push({ text: title.slice(done, index), match: false });
    parts.push({ text: title.slice(index, end), match: true });
    done = end;
  }
  if (done < title.length) parts.push({ text: title.slice(done), match: false });
  return parts;
}
