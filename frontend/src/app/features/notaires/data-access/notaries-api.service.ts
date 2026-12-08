import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../../../environments/environments';
import { map, Observable } from 'rxjs';
import { PropertySearchOptionsService } from '../../../shared/properties/data-access/property-search-options.service';
import type { PropertySearchOption } from '../../../shared/properties/models/property-search-options.model';
import type { NotaryDirectoryState } from '../models/notary-directory.model';
import type { NotaryApiSearchCriteria } from '../models/notary-search.model';
import type { NotaryDetail } from '../models/notary-detail.model';

@Injectable({
  providedIn: 'root',
})
export class NotariesApiService {
  private readonly http = inject(HttpClient);

  private readonly optionsService = inject(PropertySearchOptionsService);

  // Récupération de tous les notaires
  getAllNotaries() {
    return this.http.get<NotaryDirectoryState['items']>(`${environment.apiUrl}/api/notaries`);
  }

  /** Recherche les notaires vérifiés selon les critères renseignés. */
  search(criteria: NotaryApiSearchCriteria): Observable<NotaryDirectoryState['items']> {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(criteria)) {
      if (value) {
        params = params.set(key, value);
      }
    }

    return this.http.get<NotaryDirectoryState['items']>(`${environment.apiUrl}/api/notaries/search`, {
      params,
    });
  }

  /** Récupère toutes les provinces du référentiel partagé. */
  getProvinces(): Observable<PropertySearchOption[]> {
    return this.optionsService.getOptions().pipe(map((options) => options.provinces));
  }

  // Récupération d'un notaire par son identifiant
  getNotaryById(id: string): Observable<NotaryDetail> {
    return this.http.get<NotaryDetail>(
      `${environment.apiUrl}/api/notaries/${id}`
    );
  }

  getFavoriteProperty() {
    return this.http.get(`${environment.apiUrl}/api/biens/favoris`);
  }
}
