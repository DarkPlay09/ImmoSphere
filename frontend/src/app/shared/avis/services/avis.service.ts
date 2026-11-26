import { Injectable } from '@angular/core';
import { Observable, delay, of } from 'rxjs';

import { buildAvisPage } from '../data/avis-mock-page';
import { MOCK_AVIS_BY_AGENCE } from '../data/avis.mock';
import { AvisPage } from '../models/avis.model';

/** Nombre d'avis chargés par page (premier affichage et « Voir plus d'avis »). */
export const AVIS_PAGE_SIZE = 10;

/** Délai simulé d'un appel réseau. */
const MOCK_LATENCY_MS = 150;

/**
 * Accès aux avis. Lit pour l'instant les données factices ; la signature est celle du futur
 * client HTTP (`GET /api/agences/{agenceId}/avis?page=&pageSize=`).
 */
@Injectable({ providedIn: 'root' })
export class AvisService {
  /** Page d'avis d'une agence avec la note moyenne et la répartition de tous ses avis. */
  getByAgence(agenceId: number, page = 1, pageSize = AVIS_PAGE_SIZE): Observable<AvisPage> {
    const reviews = MOCK_AVIS_BY_AGENCE[agenceId] ?? [];
    return of(buildAvisPage(reviews, page, pageSize)).pipe(delay(MOCK_LATENCY_MS));
  }
}
