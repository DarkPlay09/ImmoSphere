import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import type { BelgiumRegion } from '../../notaries/models/property-map-tiem.model';

export type LangueAdresse = 'fr' | 'nl' | 'de';

export interface SuggestionRue {
  identifiantRueBest: string;
  rue: string;
  codePostal: string;
  commune: string | null;
  province?: string | null;
}

export interface AdresseBest {
  identifiantBest: string;
  rue: string;
  numero: string;
  boite: string | null;
  codePostal: string;
  localite: string;
  commune: string | null;
  province?: string | null;
  region?: BelgiumRegion | null;
  coordonnees: { latitude: number; longitude: number } | null;
}

export interface DemandeConfirmationAdresse {
  rue: string | null;
  identifiantRueBest: string | null;
  numero: string;
  boite: string | null;
  codePostal: string;
  langue: LangueAdresse;
}

export type ResultatConfirmationAdresse =
  | { statut: 'confirmee'; adresse: AdresseBest }
  | { statut: 'ambigue'; correspondances: AdresseBest[] }
  | { statut: 'introuvable' | 'coordonneesIndisponibles' | 'indisponible' };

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

  confirmerAdresse(demande: DemandeConfirmationAdresse): Observable<ResultatConfirmationAdresse> {
    return this.envoyerConfirmation('confirmer', demande);
  }

  confirmerParIdentifiant(
    identifiantBest: string,
    langue: LangueAdresse,
  ): Observable<ResultatConfirmationAdresse> {
    return this.envoyerConfirmation('confirmer-par-identifiant', { identifiantBest, langue });
  }

  private envoyerConfirmation(
    action: 'confirmer' | 'confirmer-par-identifiant',
    demande: DemandeConfirmationAdresse | { identifiantBest: string; langue: LangueAdresse },
  ): Observable<ResultatConfirmationAdresse> {
    return this.http
      .post<AdresseBest>(`${environment.apiUrl}/api/adresses/${action}`, demande, {
        withCredentials: environment.authSessionCookiesEnabled,
      })
      .pipe(
        map((adresse): ResultatConfirmationAdresse => ({ statut: 'confirmee', adresse })),
        catchError((erreur: HttpErrorResponse) => {
          const corps: { code?: string; correspondances?: AdresseBest[] } | null = erreur.error;
          if (erreur.status === 409 && corps?.code === 'adresse_ambigue' && corps.correspondances?.length) {
            return of<ResultatConfirmationAdresse>({
              statut: 'ambigue',
              correspondances: corps.correspondances,
            });
          }
          if (erreur.status === 422 && corps?.code === 'adresse_introuvable') {
            return of<ResultatConfirmationAdresse>({ statut: 'introuvable' });
          }
          if (erreur.status === 422 && corps?.code === 'coordonnees_indisponibles') {
            return of<ResultatConfirmationAdresse>({ statut: 'coordonneesIndisponibles' });
          }
          return of<ResultatConfirmationAdresse>({ statut: 'indisponible' });
        }),
      );
  }
}
