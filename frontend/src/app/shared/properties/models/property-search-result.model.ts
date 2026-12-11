import { Property } from './property.model';

import type { PropertyPosition } from './property-position.model';
import type { BelgiumRegion } from '../../notaries/models/property-map-tiem.model';

export interface PropertySearchResult extends Property {
  description?: string;

  photoCount?: number;
  photoIndex?: number;

  specialBadge?: string;

  extraFeatures?: string[];

  financialNote?: string;
  advertiserName?: string;

  province?: string | null;
  region?: BelgiumRegion | null;

  addressConfidential?: boolean;

  position?: PropertyPosition | null;
  positionApproximative?: PropertyPosition | null;
}
