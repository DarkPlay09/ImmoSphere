import { authorInitials, formatReviewDate, pluralKey } from './avis-format';

describe('authorInitials', () => {
  it('prend l’initiale du prénom et celle du nom (« Marie D. » → « MD »)', () => {
    expect(authorInitials('Marie D.')).toBe('MD');
  });

  it('ne garde que la première lettre d’un prénom composé (« Jean-Marc V. » → « JV »)', () => {
    expect(authorInitials('Jean-Marc V.')).toBe('JV');
  });

  it('met en majuscules et conserve les accents (« élodie m. » → « ÉM »)', () => {
    expect(authorInitials('élodie m.')).toBe('ÉM');
  });

  it('ignore les espaces superflus', () => {
    expect(authorInitials('  Anne   Van   D.  ')).toBe('AD');
  });

  it('renvoie une seule initiale pour un nom d’un seul mot', () => {
    expect(authorInitials('Loïck')).toBe('L');
  });

  it('renvoie une chaîne vide pour un nom vide', () => {
    expect(authorInitials('   ')).toBe('');
  });
});

describe('formatReviewDate', () => {
  // Milieu de mois : le mois affiché ne dépend pas du fuseau horaire de la machine de test.
  const publishedAt = '2026-09-15T09:30:00Z';

  it.each([
    ['fr', 'septembre 2026'],
    ['nl', 'september 2026'],
    ['de', 'September 2026'],
    ['en', 'September 2026'],
  ])('affiche le mois et l’année dans la langue %s', (language, expected) => {
    expect(formatReviewDate(publishedAt, language)).toBe(expected);
  });

  it('utilise le français si la langue est inconnue ou absente', () => {
    expect(formatReviewDate(publishedAt, 'es')).toBe('septembre 2026');
    expect(formatReviewDate(publishedAt, null)).toBe('septembre 2026');
  });

  it('renvoie une chaîne vide pour une date invalide', () => {
    expect(formatReviewDate('pas une date', 'fr')).toBe('');
  });
});

describe('pluralKey', () => {
  it('choisit la clé au singulier pour 1', () => {
    expect(pluralKey('avis.summary.basedOn', 1)).toBe('avis.summary.basedOnOne');
  });

  it.each([0, 2, 48])('choisit la clé au pluriel pour %s', (count) => {
    expect(pluralKey('avis.summary.basedOn', count)).toBe('avis.summary.basedOn');
  });
});
