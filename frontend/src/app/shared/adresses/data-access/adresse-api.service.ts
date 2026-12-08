import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';

export type LangueAdresse = 'fr' | 'nl' | 'de';

export interface SuggestionRue {
  identifiantRueBest: string;
  rue: string;
  codePostal: string;
  commune: string | null;
}

@Injectable({ providedIn: 'root' })
export class AdresseApiService {
  private readonly http = inject(HttpClient);

  suggererRues(
    codePostal: string,
    rue: string,
    langue: LangueAdresse,
  ): Observable<SuggestionRue[]> {
    return this.http.get<SuggestionRue[]>(`${environment.apiUrl}/api/adresses/suggestions`, {
      params: { codePostal, rue, langue },
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }
}
