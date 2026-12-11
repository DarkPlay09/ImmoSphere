import { PebRating } from '../../properties/models/peb-rating.model';

import type { PropertyLocationPrecision } from '../../properties/models/property-position.model';

export type BelgiumRegion = 'brussels' | 'flanders' | 'wallonia';

export type PropertyMapKind = 'penthouse' | 'apartment' | 'villa' | 'house';

export interface PropertyMapItem {
  id: number;
  title?: string;
  price: number;

  city: string;
  postalCode: string;

  region: BelgiumRegion | null;

  latitude: number;
  longitude: number;

  kind: PropertyMapKind;
  imageUrl: string;
  peb?: PebRating;

  locationPrecision?: PropertyLocationPrecision;
}
