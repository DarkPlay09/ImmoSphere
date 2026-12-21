import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../../../environments/environments';
import { map, Observable } from 'rxjs';
import { PropertySearchOptionsService } from '../../../shared/properties/data-access/property-search-options.service';
import type { PropertySearchOption } from '../../../shared/properties/models/property-search-options.model';
import type { NotaryDirectoryState } from '../models/notary-directory.model';
import type { NotaryApiSearchCriteria } from '../models/notary-search.model';
import type { NotaryDetail } from '../models/notary-detail.model';
import type { Avis, AvisReply } from '../../../shared/avis/models/avis.model';
import type { NotaryAssociationReceipt, NotaryAssociationRequest, NotaryEligibleFile } from '../models/notary-association.model';
import type { PropertySearchApiItem } from '../../../shared/properties/models/property-search-api.model';
import { resolveApiImageUrl } from '../../../shared/properties/mappers/property-search.mapper';

@Injectable({
  providedIn: 'root',
})
export class NotariesApiService {
  private readonly http = inject(HttpClient);

  private readonly optionsService = inject(PropertySearchOptionsService);

  // Récupération de tous les notaires
  getAllNotaries() {
    return this.http
      .get<NotaryDirectoryState['items']>(`${environment.apiUrl}/api/notaries`)
      .pipe(map((items) => items.map((item) => this.normalizeMedia(item))));
  }

  /** Recherche les notaires vérifiés selon les critères renseignés. */
  search(criteria: NotaryApiSearchCriteria): Observable<NotaryDirectoryState['items']> {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(criteria)) {
      if (value) {
        params = params.set(key, value);
      }
    }

    return this.http
      .get<NotaryDirectoryState['items']>(`${environment.apiUrl}/api/notaries/search`, {
        params,
      })
      .pipe(map((items) => items.map((item) => this.normalizeMedia(item))));
  }

  /** Récupère toutes les provinces du référentiel partagé. */
  getProvinces(): Observable<PropertySearchOption[]> {
    return this.optionsService.getOptions().pipe(map((options) => options.provinces));
  }

  // Récupération d'un notaire par son identifiant
  getNotaryById(id: string): Observable<NotaryDetail> {
    return this.http
      .get<NotaryDetail>(`${environment.apiUrl}/api/notaries/${id}`, { withCredentials: true })
      .pipe(map((item) => this.normalizeMedia(item)));
  }

  getReviewEligibility(notaryId: string): Observable<{ canReview: boolean; alreadyReviewed: boolean }> {
    return this.http.get<{ canReview: boolean; alreadyReviewed: boolean }>(
      `${environment.apiUrl}/api/notaries/${notaryId}/avis/eligibilite`,
      { withCredentials: true },
    );
  }

  createNotaryReview(notaryId: string, rating: number, comment: string): Observable<Avis> {
    return this.http.post<Avis>(
      `${environment.apiUrl}/api/notaries/${notaryId}/avis`,
      { rating, comment },
      { withCredentials: true },
    );
  }

  replyToNotaryReview(avisId: number, text: string, isUpdate: boolean): Observable<AvisReply> {
    const url = `${environment.apiUrl}/api/notaries/me/avis/${avisId}/reponse`;
    return isUpdate
      ? this.http.put<AvisReply>(url, { text }, { withCredentials: true })
      : this.http.post<AvisReply>(url, { text }, { withCredentials: true });
  }

  private normalizeMedia<T extends { imageUrl?: string | null }>(item: T): T {
    return {
      ...item,
      imageUrl: resolveApiImageUrl(item.imageUrl ?? null),
    };
  }

  // Envoi d'une demande d'association au notaire.
  createAssociationRequest(request: NotaryAssociationRequest): Observable<NotaryAssociationReceipt> {
    return this.http.post<NotaryAssociationReceipt>(`${environment.apiUrl}/api/notaries/association-requests`, {
      notaryId: request.notaryId,
      bienId: Number(request.fileId),
      message: request.message,
    }, { withCredentials: true });
  }

  // Récupération des biens favoris sans association notariale active.
  getFavoriteProperty(): Observable<NotaryEligibleFile[]> {
    return this.http.get<PropertySearchApiItem[]>(`${environment.apiUrl}/api/biens/favoris`, {
      params: { withoutActiveNotaryAssociation: true },
      withCredentials: true,
    }).pipe(
      map((properties) => properties.map((property): NotaryEligibleFile => {
        const transaction = property.typeTransaction.trim().toLowerCase();

        return {
          id: String(property.id),
          title: property.titre,
          location: [property.codePostal, property.localite].filter(Boolean).join(' ') || null,
          imageUrl: resolveApiImageUrl(property.imagePrincipale),
          price: property.prix,
          transactionType: transaction.includes('location') ? 'rental'
            : transaction.includes('vente') ? 'purchase' : 'other',
          statusLabel: null,
        };
      })),
    );
  }
}
