import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';

export interface CreatePropertyDraftRequest {
  typeBienId: number;
  typeTransactionId: number;
}

export interface CreatePropertyDraftResponse {
  id: number;
  statutPublication: string;
}

export interface UpdatePropertyDraftRequest {
  titre?: string | null;
  description?: string | null;
  rue?: string | null;
  numero?: string | null;
  boite?: string | null;
  codePostal?: string | null;
  localite?: string | null;
  anneeConstruction?: number | null;
  consommationEnergie?: number | null;
  numeroPeb?: string | null;
  prix?: number | null;
  etage?: number | null;
  surfaceHabitable?: number | null;
  surfaceJardin?: number | null;
  surfaceTerrain?: number | null;
  surfaceTerrasse?: number | null;
  nombreChambres?: number | null;
  nombreSallesDeBain?: number | null;
  nombreToilettes?: number | null;
  nombreEtages?: number | null;
  garage?: boolean | null;
  parking?: boolean | null;
  jardin?: boolean | null;
  terrasse?: boolean | null;
  balcon?: boolean | null;
  cave?: boolean | null;
  grenier?: boolean | null;
  ascenseur?: boolean | null;
  piscine?: boolean | null;
  cheminee?: boolean | null;
  adresseConfidentielle?: boolean | null;
  typeBienId: number;
  typeTransactionId: number;
  pebBienId?: number | null;
  etatId?: number | null;
  etatVenteId?: number | null;
  typeConfigurationId?: number | null;
  provinceId?: number | null;
  typeChauffageId?: number | null;
}

export interface PropertyDraftDetail extends UpdatePropertyDraftRequest {
  id: number;
  cheminPeb?: string | null;
}

export interface PebUploadResponse {
  url: string;
}

@Injectable({ providedIn: 'root' })
export class PublishPropertyApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/biens`;

  createDraft(request: CreatePropertyDraftRequest): Observable<CreatePropertyDraftResponse> {
    return this.http.post<CreatePropertyDraftResponse>(this.apiUrl, request, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  getDraft(id: number): Observable<PropertyDraftDetail> {
    return this.http.get<PropertyDraftDetail>(`${this.apiUrl}/${id}/brouillon`, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  updateDraft(id: number, request: UpdatePropertyDraftRequest): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}/brouillon`, request, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  uploadPeb(id: number, file: File): Observable<PebUploadResponse> {
    const formData = new FormData();
    formData.append('fichier', file);

    return this.http.put<PebUploadResponse>(`${this.apiUrl}/${id}/brouillon/peb`, formData, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}
