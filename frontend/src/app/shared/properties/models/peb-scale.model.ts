import type { BelgiumRegion } from '../../notaries/models/property-map-tiem.model';
import type { PebRating } from './peb-rating.model';

export interface PebScaleStep {
  readonly rating: PebRating;
  readonly range: string;
  readonly color: string;
  readonly min: number | null;
  readonly max: number | null;
  readonly minInclusive?: boolean;
  readonly maxInclusive?: boolean;
}

const WALLONIA_SCALE: readonly PebScaleStep[] = [
  step('A++', '≤ 0', '#006b2e', null, 0),
  step('A+', '0–45', '#00823b', 0, 45),
  step('A', '45–85', '#059669', 45, 85),
  step('B', '85–170', '#65a30d', 85, 170),
  step('C', '170–255', '#a3b800', 170, 255),
  step('D', '255–340', '#eab308', 255, 340),
  step('E', '340–425', '#f97316', 340, 425),
  step('F', '425–510', '#dc2626', 425, 510),
  step('G', '> 510', '#991b1b', 510, null),
];

const BRUSSELS_SCALE: readonly PebScaleStep[] = [
  step('A++', '< 0', '#006b2e', null, 0, false, false),
  step('A+', '0–15', '#00823b', 0, 15, true),
  step('A', '16–30', '#059669', 15, 30),
  step('A-', '31–45', '#35a853', 30, 45),
  step('B+', '46–62', '#55a51d', 45, 62),
  step('B', '63–78', '#65a30d', 62, 78),
  step('B-', '79–95', '#83aa0a', 78, 95),
  step('C+', '96–113', '#a3b800', 95, 113),
  step('C', '114–132', '#beb600', 113, 132),
  step('C-', '133–150', '#d2ad00', 132, 150),
  step('D+', '151–170', '#dfa600', 150, 170),
  step('D', '171–190', '#eab308', 170, 190),
  step('D-', '191–210', '#ef9b0f', 190, 210),
  step('E+', '211–232', '#f58b13', 210, 232),
  step('E', '233–253', '#f97316', 232, 253),
  step('E-', '254–275', '#eb5a1d', 253, 275),
  step('F', '276–345', '#dc2626', 275, 345),
  step('G', '> 345', '#991b1b', 345, null),
];

const FLANDERS_SCALE: readonly PebScaleStep[] = [
  step('A+', '≤ 0', '#006b2e', null, 0),
  step('A', '0–100', '#059669', 0, 100),
  step('B', '100–200', '#65a30d', 100, 200),
  step('C', '200–300', '#eab308', 200, 300),
  step('D', '300–400', '#f59e0b', 300, 400),
  step('E', '400–500', '#f97316', 400, 500),
  step('F', '> 500', '#dc2626', 500, null),
];

const SCALES: Readonly<Record<BelgiumRegion, readonly PebScaleStep[]>> = {
  wallonia: WALLONIA_SCALE,
  brussels: BRUSSELS_SCALE,
  flanders: FLANDERS_SCALE,
};

export function getPebScale(region: BelgiumRegion | null | undefined): readonly PebScaleStep[] {
  return region ? SCALES[region] : [];
}

export function findPebStep(
  region: BelgiumRegion | null | undefined,
  consumption: number,
): PebScaleStep | undefined {
  return getPebScale(region).find((item) => {
    const aboveMinimum = item.min === null
      || (item.minInclusive ? consumption >= item.min : consumption > item.min);
    const belowMaximum = item.max === null
      || (item.maxInclusive === false ? consumption < item.max : consumption <= item.max);
    return aboveMinimum && belowMaximum;
  });
}

export function pebRegionFromProvince(
  province: string | null | undefined,
): BelgiumRegion | null {
  const value = (province ?? '')
    .trim()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase();

  if (['brabant wallon', 'hainaut', 'liege', 'luxembourg', 'namur'].includes(value)) {
    return 'wallonia';
  }
  if ([
    'anvers', 'antwerpen', 'limbourg', 'limburg', 'brabant flamand', 'vlaams-brabant',
    'flandre occidentale', 'flandre-occidentale', 'flandre orientale', 'flandre-orientale',
    'west-vlaanderen', 'oost-vlaanderen',
  ].includes(value)) {
    return 'flanders';
  }
  if ([
    'bruxelles', 'brussel', 'bruxelles-capitale', 'region de bruxelles-capitale',
  ].includes(value)) {
    return 'brussels';
  }
  return null;
}

function step(
  rating: PebRating,
  range: string,
  color: string,
  min: number | null,
  max: number | null,
  minInclusive = false,
  maxInclusive = true,
): PebScaleStep {
  return { rating, range, color, min, max, minInclusive, maxInclusive };
}
