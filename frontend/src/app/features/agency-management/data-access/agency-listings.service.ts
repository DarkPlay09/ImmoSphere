import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AgencyListingsFilters, AgencyListingsPage } from '../models/agency-listings.model';

/** Nombre d'annonces par page (l'API accepte 50 au plus). */
export const AGENCY_LISTINGS_PAGE_SIZE = 10;
const OWN_LISTINGS_MAX_PAGE_SIZE = 50;

/**
 * Annonces de l'agence du gestionnaire connecté (UC26, US 26.3). Aucun identifiant d'agence n'est envoyé :
 * l'API la déduit de la session. Les erreurs HTTP sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class AgencyListingsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/gestion/agence/annonces`;

  getListings(filters: AgencyListingsFilters): Observable<AgencyListingsPage> {
    return this.http.get<AgencyListingsPage>(this.apiUrl, {
      params: toParams(filters),
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  /** Charge les annonces récentes (jusqu'à 50) afin de sélectionner ses propres biens éligibles. */
  getOwnListings(): Observable<AgencyListingsPage> {
    const params = new HttpParams().set('page', 1).set('pageSize', OWN_LISTINGS_MAX_PAGE_SIZE);
    return this.http.get<AgencyListingsPage>(this.apiUrl, {
      params,
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  reassignAgent(listingId: number, agentId: number): Observable<void> {
    return this.http.put<void>(
      `${this.apiUrl}/${listingId}/agent`,
      { agentId },
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }

  cancelSale(listingId: number): Observable<void> {
    return this.http.post<void>(
      `${this.apiUrl}/${listingId}/annuler-vente`,
      {},
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }

  /** Retire une annonce publiée de la publication via l'endpoint existant POST /api/biens/{id}/retirer (N5 / D2). */
  unpublishListing(listingId: number): Observable<void> {
    return this.http.post<void>(
      `${environment.apiUrl}/api/biens/${listingId}/retirer`,
      {},
      { withCredentials: environment.authSessionCookiesEnabled },
    );
  }
}

function toParams(filters: AgencyListingsFilters): HttpParams {
  const values: Record<string, string | number | null> = {
    q: filters.query.trim() || null,
    statut: filters.tab,
    agent: filters.agentId,
    transaction: filters.transactionTypeId,
    type: filters.propertyTypeId,
    tri: filters.sort,
    page: filters.page,
    pageSize: AGENCY_LISTINGS_PAGE_SIZE,
  };

  return Object.entries(values).reduce(
    (params, [key, value]) => (value === null ? params : params.set(key, value)),
    new HttpParams(),
  );
}
