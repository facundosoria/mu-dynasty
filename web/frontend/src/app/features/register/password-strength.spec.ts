import { passwordStrength } from './password-strength';

describe('passwordStrength', () => {
  it.each([
    ['', 0, 'Muy débil'],
    ['aaaa', 0, 'Muy débil'],
    ['perro', 1, 'Débil'],
    ['perro-azul', 2, 'Aceptable'],
    ['perroazules', 2, 'Aceptable'],
    ['Perro-1', 2, 'Aceptable'],
    ['Perro-azul-9', 3, 'Buena'],
    ['Perro-azul-90x', 4, 'Muy buena'],
    // Three equal characters, or a run of four, lose the point.
    ['kkk9Z', 1, 'Débil'],
    ['xabcdx', 0, 'Muy débil'],
    ['x4321x', 0, 'Muy débil'],
    ['xQWERx', 0, 'Muy débil'],
    ['xfdsax', 0, 'Muy débil'],
    ['xabcx', 1, 'Débil'],
  ])('scores %o with %i', (password, score, label) => {
    expect(passwordStrength(password, [])).toEqual({ score, label });
  });

  it.each([
    ['the login name', 'Zz-9-Korven-largo', ['korven', '']],
    ['the local part of the email', 'Zz-9-ALDARA-largo', ['x', 'aldara']],
    ['the name of the site', 'Zz-9-MuDynasty-largo', []],
  ])('gives nothing to a password with %s', (_what, password, context) => {
    expect(passwordStrength(password, context).score).toBe(0);
  });

  it('ignores context texts shorter than three characters', () => {
    expect(passwordStrength('Perro-azul-90x', ['pe', '']).score).toBe(4);
  });
});
