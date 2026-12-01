import { RatingCount } from '../models/avis.model';
import { reputationKey, toDistributionRows, toStarFills } from './avis-rating';

describe('toStarFills', () => {
  it('remplit toutes les étoiles pour une note de 5', () => {
    expect(toStarFills(5)).toEqual(['full', 'full', 'full', 'full', 'full']);
  });

  it('ne remplit aucune étoile pour une note de 0', () => {
    expect(toStarFills(0)).toEqual(['empty', 'empty', 'empty', 'empty', 'empty']);
  });

  it('ajoute une demi-étoile à partir d’un quart (4,3 → 4 pleines et une demie)', () => {
    expect(toStarFills(4.3)).toEqual(['full', 'full', 'full', 'full', 'half']);
  });

  it('arrondit à l’étoile pleine à partir de trois quarts (3,8 → 4 pleines)', () => {
    expect(toStarFills(3.8)).toEqual(['full', 'full', 'full', 'full', 'empty']);
  });

  it('laisse l’étoile vide sous un quart (2,2 → 2 pleines)', () => {
    expect(toStarFills(2.2)).toEqual(['full', 'full', 'empty', 'empty', 'empty']);
  });

  it('borne une note hors limites entre 0 et 5', () => {
    expect(toStarFills(7)).toEqual(['full', 'full', 'full', 'full', 'full']);
    expect(toStarFills(-1)).toEqual(['empty', 'empty', 'empty', 'empty', 'empty']);
  });
});

describe('toDistributionRows', () => {
  const distribution: RatingCount[] = [
    { rating: 5, count: 6 },
    { rating: 4, count: 3 },
    { rating: 3, count: 0 },
    { rating: 2, count: 1 },
    { rating: 1, count: 0 },
  ];

  it('calcule le pourcentage arrondi de chaque niveau sur le nombre total d’avis', () => {
    expect(toDistributionRows(distribution, 10)).toEqual([
      { rating: 5, count: 6, percent: 60 },
      { rating: 4, count: 3, percent: 30 },
      { rating: 3, count: 0, percent: 0 },
      { rating: 2, count: 1, percent: 10 },
      { rating: 1, count: 0, percent: 0 },
    ]);
  });

  it('arrondit au pourcentage entier le plus proche (2 sur 3 → 67 %)', () => {
    const rows = toDistributionRows(
      [
        { rating: 5, count: 2 },
        { rating: 4, count: 1 },
      ],
      3,
    );

    expect(rows.map((row) => row.percent)).toEqual([67, 33, 0, 0, 0]);
  });

  it('trie les niveaux de 5 à 1 quel que soit l’ordre reçu', () => {
    const rows = toDistributionRows([...distribution].reverse(), 10);

    expect(rows.map((row) => row.rating)).toEqual([5, 4, 3, 2, 1]);
  });

  it('complète les niveaux absents avec 0 avis', () => {
    const rows = toDistributionRows([{ rating: 4, count: 2 }], 2);

    expect(rows).toEqual([
      { rating: 5, count: 0, percent: 0 },
      { rating: 4, count: 2, percent: 100 },
      { rating: 3, count: 0, percent: 0 },
      { rating: 2, count: 0, percent: 0 },
      { rating: 1, count: 0, percent: 0 },
    ]);
  });

  it('renvoie 0 % partout sans avis, sans division par zéro', () => {
    const rows = toDistributionRows([], 0);

    expect(rows.map((row) => row.percent)).toEqual([0, 0, 0, 0, 0]);
  });
});

describe('reputationKey', () => {
  it.each([
    [5, 'excellent'],
    [4.5, 'excellent'],
    [4.4, 'veryGood'],
    [4, 'veryGood'],
    [3.9, 'good'],
    [3, 'good'],
    [2.9, 'average'],
    [2, 'average'],
    [1.9, 'poor'],
    [1, 'poor'],
  ])('associe la note %s à la réputation « %s »', (rating, reputation) => {
    expect(reputationKey(rating)).toBe(`avis.summary.reputation.${reputation}`);
  });
});
