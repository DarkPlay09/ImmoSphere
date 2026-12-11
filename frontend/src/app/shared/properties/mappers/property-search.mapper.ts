import { environment } from '../../../../../environments/environments';

import { PropertySearchApiItem } from '../models/property-search-api.model';
import { PropertySearchResult } from '../models/property-search-result.model';
import { parsePebRating } from '../models/peb-rating.model';
import { publicMapPosition } from './property-map.mapper';

function mapTransactionType(type: string): 'sale' | 'rent' {
  const normalized = type.trim().toLowerCase();

  return normalized.includes('location') ? 'rent' : 'sale';
}

/** Convertit le chemin d'image renvoyé par l'API (servi par l'API) en URL complète, ou null s'il est vide. */
export function resolveApiImageUrl(path: string | null): string | null {
  const normalizedPath = path?.trim();

  if (!normalizedPath) {
    return null;
  }

  if (/^https?:\/\//i.test(normalizedPath)) {
    return normalizedPath;
  }

  return `${environment.apiUrl}/${normalizedPath.replace(/^\/+/, '')}`;
}

function mapImageUrl(path: string | null): string {
  return resolveApiImageUrl(path) ?? '/logo/logo-immosphere.png';
}

export function mapPropertySearchResult(item: PropertySearchApiItem): PropertySearchResult {
  return {
    id: item.id,

    title: item.titre,
    description: item.description ?? undefined,

    price: item.prix ?? 0,

    city: item.localite,
    postalCode: item.codePostal,

    addressVisibility: item.adresseConfidentielle === false ? 'full' : 'city-only',

    addressConfidential: item.adresseConfidentielle,

    province: item.province,
    region: item.region,

    position: publicMapPosition(
      item.adresseConfidentielle,

      item.position,
    ),
    positionApproximative: item.positionApproximative,

    imageUrl: mapImageUrl(item.imagePrincipale),

    transactionType: mapTransactionType(item.typeTransaction),

    commercialStatus: item.etatCommercial ?? null,
    allowsVisits: item.autoriseVisites === true,

    isVisit360: false,

    peb: parsePebRating(item.peb),

    bedrooms: item.nombreChambres ?? 0,
    bathrooms: item.nombreSallesDeBain ?? 0,
    areaM2: item.surfaceHabitable ?? 0,

    photoCount: item.nombrePhotos,
  };
}
