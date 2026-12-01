import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AvisPage } from '../models/avis.model';

/** Nombre d'avis chargés par page (premier affichage et « Voir plus d'avis »). */
export const AVIS_PAGE_SIZE = 10;

/**
 * Accès aux avis via l'API (`GET /api/agences/{agenceId}/avis?page=&pageSize=`). La moyenne, la répartition,
 * le tri et la pagination sont calculés par le back. Les erreurs HTTP (400, 404, 500, réseau) sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AvisService {
  private readonly http = inject(HttpClient);

  /** Page d'avis d'une agence avec la note moyenne et la répartition de tous ses avis. */
  getByAgence(agenceId: number, page = 1, pageSize = AVIS_PAGE_SIZE): Observable<AvisPage> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<AvisPage>(`${environment.apiUrl}/api/agences/${agenceId}/avis`, { params });
  }
}
