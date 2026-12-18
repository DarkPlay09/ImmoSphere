import { findPebStep, getPebScale, pebRegionFromProvince } from './peb-scale.model';

describe('regional PEB scales', () => {
  it('exposes the official number of residential classes for every region', () => {
    expect(getPebScale('wallonia')).toHaveLength(9);
    expect(getPebScale('brussels')).toHaveLength(18);
    expect(getPebScale('flanders')).toHaveLength(7);
  });

  it.each([
    { region: 'wallonia', consumption: 45, rating: 'A+' },
    { region: 'wallonia', consumption: 510, rating: 'F' },
    { region: 'brussels', consumption: -1, rating: 'A++' },
    { region: 'brussels', consumption: 0, rating: 'A+' },
    { region: 'brussels', consumption: 150, rating: 'C-' },
    { region: 'brussels', consumption: 346, rating: 'G' },
    { region: 'flanders', consumption: 0, rating: 'A+' },
    { region: 'flanders', consumption: 500, rating: 'E' },
    { region: 'flanders', consumption: 501, rating: 'F' },
  ] as const)('maps $consumption to $rating in $region', ({ region, consumption, rating }) => {
    expect(findPebStep(region, consumption)?.rating).toBe(rating);
  });

  it.each([
    ['Liège', 'wallonia'],
    ['Bruxelles-Capitale', 'brussels'],
    ['Flandre-Orientale', 'flanders'],
  ] as const)('maps the province %s to %s', (province, region) => {
    expect(pebRegionFromProvince(province)).toBe(region);
  });
});
