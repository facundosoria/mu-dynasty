import { slugify } from './slug';

describe('slugify', () => {
  it.each([
    ['Anunciamos la gran apertura', 'anunciamos-la-gran-apertura'],
    ['  Él pidió: ¡Más ítems!  ', 'el-pidio-mas-items'],
    ['Año 2027 / Ñandú', 'ano-2027-nandu'],
    ['---', ''],
    ['', ''],
  ])('turns «%s» into «%s»', (text, slug) => {
    expect(slugify(text)).toBe(slug);
  });
});
