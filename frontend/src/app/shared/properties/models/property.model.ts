import { PebRating } from './peb-rating.model';
import type { CommercialStatus } from './commercial-status.model';
import type { BelgiumRegion } from '../../notaries/models/property-map-tiem.model';

export interface Property {
  id: number;
  title: string;
  price: number;

  address?: string;
  city: string;
  postalCode: string;
  region?: BelgiumRegion | null;
  addressVisibility: AddressVisibility;

  imageUrl: string;
  transactionType: TransactionType;
  commercialStatus?: CommercialStatus | null;
  allowsVisits?: boolean;

  isVisit360: boolean;
  peb?: PebRating;

  bedrooms: number;
  bathrooms: number;
  areaM2: number;
}

export type AddressVisibility = 'full' | 'city-only';

export type TransactionType = 'sale' | 'rent';
