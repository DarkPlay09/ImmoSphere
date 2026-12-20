import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable, of, switchMap } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { BienDetailResponseDto } from './property-detail-response.model';
import type { PropertySearchApiItem } from '../../../shared/properties/models/property-search-api.model';

const BIENS_API_URL = `${environment.apiUrl}/api/biens`;

interface RecommendationPageResponse {
  biens: PropertySearchApiItem[];
  aUnePageSuivante: boolean;
}

export interface PropertyRecommendations {
  properties: PropertySearchApiItem[];
  fallback: boolean;
  hasNext: boolean;
}

@Injectable({
  providedIn: 'root',
})
export class PropertyDetailApiService {
  private readonly http = inject(HttpClient);

  getSimilar(id: number): Observable<PropertySearchApiItem[]> {
    return this.http.get<PropertySearchApiItem[]>(`${BIENS_API_URL}/${id}/similaires`);
  }

  getRecommendations(id: number, page = 1, fallback?: boolean): Observable<PropertyRecommendations> {
    const loadPage = (other: boolean) => this.http.get<RecommendationPageResponse>(
      `${BIENS_API_URL}/${id}/${other ? 'autres-biens' : 'similaires'}`, { params: { page } },
    ).pipe(map(({ biens, aUnePageSuivante }) => ({
      properties: biens, fallback: other, hasNext: aUnePageSuivante,
    })));

    return loadPage(fallback ?? false).pipe(switchMap((result) =>
      fallback === undefined && result.properties.length === 0 ? loadPage(true) : of(result),
    ));
  }

  getById(id: number): Observable<BienDetailResponseDto> {
    return this.http.get<BienDetailResponseDto>(`${BIENS_API_URL}/${id}`).pipe(
      map((property) => ({
        ...property,
        documentPeb: property.documentPeb
          ? this.toAbsoluteImageUrl(property.documentPeb)
          : null,
        images: property.images.map((image) => ({
          ...image,
          url: this.toAbsoluteImageUrl(image.url),
        })),
        vues360: property.vues360.map((view) => ({
          ...view,
          url: this.toAbsoluteImageUrl(view.url),
        })),
        documentsAdditionnels: (property.documentsAdditionnels ?? []).map((document) => ({
          ...document,
          chemin: this.toAbsoluteImageUrl(document.chemin),
        })),
      })),
    );
  }

  private toAbsoluteImageUrl(url: string): string {
    if (/^https?:\/\//i.test(url)) {
      return url;
    }

    return `${environment.apiUrl}${url.startsWith('/') ? '' : '/'}${url}`;
  }
}
