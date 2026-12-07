import { highlight, queryTerms, type TitlePart } from './highlight';

const marked = (parts: readonly TitlePart[]): string[] =>
  parts.filter((part) => part.match).map((part) => part.text);

describe('queryTerms', () => {
  it('splits and normalizes as the index does', () => {
    expect(queryTerms('  Dragón, ARMOR! ')).toEqual(['dragon', 'armor']);
    expect(queryTerms('  ¿? ')).toEqual([]);
  });
});

describe('highlight', () => {
  it('cuts the title in the parts that match and the parts that do not', () => {
    expect(highlight('Black Dragon Armor', ['drag'])).toEqual([
      { text: 'Black ', match: false },
      { text: 'Drag', match: true },
      { text: 'on Armor', match: false },
    ]);
  });

  it('ignores accents and case, and keeps the letters of the title', () => {
    const decomposed = 'Dragón'.normalize('NFD');

    expect(marked(highlight('Información del servidor', ['informacion']))).toEqual(['Información']);
    expect(marked(highlight('Dragón', ['dragon']))).toEqual(['Dragón']);
    // The same title written with combining marks.
    expect(marked(highlight(decomposed, ['dragon']))).toEqual([decomposed]);
  });

  it('takes the longest term that starts a word, and never the middle of one', () => {
    expect(marked(highlight('Dragon Armor', ['d', 'dragon', 'ragon']))).toEqual(['Dragon']);
    expect(marked(highlight('Pandragon', ['dragon']))).toEqual([]);
  });

  it('returns the whole title when nothing matches', () => {
    expect(highlight('Wiki', [])).toEqual([{ text: 'Wiki', match: false }]);
    expect(highlight('', ['a'])).toEqual([]);
  });

  it('never loses a character', () => {
    const title = '¿Cómo me descargo el juego?';
    const parts = highlight(title, ['como', 'juego']);

    expect(parts.map((part) => part.text).join('')).toBe(title);
  });
});
