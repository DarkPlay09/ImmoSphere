import {
  catchError,
  concatMap,
  defaultIfEmpty,
  defer,
  filter,
  from,
  map,
  Observable,
  of,
  take,
} from 'rxjs';

import type { HomeProperty } from '../../data-access/home-property.model';

import type { BienDetailResponseDto } from '../../../properties/data-access/property-detail-response.model';

// ==========================================
// MODÈLES DE SÉLECTION
// ==========================================

type TourCandidate = Pick<HomeProperty, 'id' | 'isVisit360' | 'commercialStatus'>;

type TourDetails = Pick<
  BienDetailResponseDto,
  'id' | 'vues360' | 'etatCommercial' | 'typeTransaction'
>;

// ==========================================
// DISPONIBILITÉ COMMERCIALE
// ==========================================

function isUnavailable(status: string | null | undefined): boolean {
  return status === 'Vendu' || status === 'Loué';
}

// ==========================================
// SÉLECTION DES CANDIDATS
// ==========================================

export function virtualTourCandidates(properties: readonly TourCandidate[]): TourCandidate[] {
  return properties.filter(
    (property) => property.isVisit360 && !isUnavailable(property.commercialStatus),
  );
}

// ==========================================
// CHARGEMENT DE LA VISITE VIRTUELLE
// ==========================================

export function loadFeaturedVirtualTour<T extends TourDetails>(
  properties: readonly TourCandidate[],
  getById: (id: number) => Observable<T>,
): Observable<T | null> {
  return defer(() => {
    let requestFailed = false;

    return from(virtualTourCandidates(properties)).pipe(
      concatMap((candidate) =>
        getById(candidate.id).pipe(
          map((property) => {
            const transaction = property.typeTransaction.trim().toLowerCase();

            if (
              property.id !== candidate.id ||
              isUnavailable(property.etatCommercial) ||
              property.vues360.length === 0 ||
              !['vente', 'location'].includes(transaction)
            ) {
              return null;
            }

            return property;
          }),

          catchError(() => {
            requestFailed = true;

            return of(null);
          }),
        ),
      ),

      filter((property): property is T => property !== null),

      take(1),

      defaultIfEmpty(null),

      map((property) => {
        if (!property && requestFailed) {
          throw new Error('Impossible de vérifier les visites virtuelles disponibles.');
        }

        return property;
      }),
    );
  });
}
