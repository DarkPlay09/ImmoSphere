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

@Injectable({ providedIn: 'root' })
export class PublishPropertyApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/biens`;

  createDraft(request: CreatePropertyDraftRequest): Observable<CreatePropertyDraftResponse> {
    return this.http.post<CreatePropertyDraftResponse>(this.apiUrl, request, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}
