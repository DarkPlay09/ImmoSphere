import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';

/** Version publiée des conditions d'utilisation, dans la langue servie par l'API (repli sur le français). */
export interface PublishedTerms {
  readonly langue: string;
  readonly contenu: string;
  readonly datePublicationUtc: string;
}

const TERMS_URL = `${environment.apiUrl}/api/conditions-utilisation`;

/** Lecture publique des conditions d'utilisation (UC 36) ; un 404 TERMS_NOT_PUBLISHED est propagé. */
@Injectable({ providedIn: 'root' })
export class TermsService {
  private readonly http = inject(HttpClient);

  getPublished(lang: string): Observable<PublishedTerms> {
    const params = new HttpParams().set('lang', lang);
    return this.http.get<PublishedTerms>(TERMS_URL, { params });
  }
}
