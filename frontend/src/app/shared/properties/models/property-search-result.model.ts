import { Property } from './property.model';

import type { PropertyPosition } from './property-position.model';

export interface PropertySearchResult extends Property {
  description?: string;

  photoCount?: number;
  photoIndex?: number;

  specialBadge?: string;

  extraFeatures?: string[];

  financialNote?: string;
  advertiserName?: string;

  province?: string | null;

  addressConfidential?: boolean;

  position?: PropertyPosition | null;
  positionApproximative?: PropertyPosition | null;
}
