import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AchatAvis, AvisVente, PublierAvisRequest } from '../models/achat-avis.model';

/**
 * Achats de l'utilisateur connecté et ses avis sur les vendeurs (UC13). L'utilisateur est celui de la session :
 * aucun identifiant n'est envoyé. Les erreurs HTTP (400, 401, 404, 409, réseau) sont propagées.
 */
@Injectable({ providedIn: 'root' })
export class MesAvisService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  /** Biens achetés, de la vente la plus récente à la plus ancienne, avec l'avis publié s'il existe. */
  getMesAchats(): Observable<AchatAvis[]> {
    return this.http.get<AchatAvis[]>(`${this.apiUrl}/mes-achats-avis`, this.options);
  }

  publier(venteId: number, request: PublierAvisRequest): Observable<AvisVente> {
    return this.http.post<AvisVente>(`${this.apiUrl}/ventes/${venteId}/avis`, request, this.options);
  }

  supprimer(venteId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/ventes/${venteId}/avis`, this.options);
  }
}
