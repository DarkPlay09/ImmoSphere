import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { FaqSearchResult } from '../models/faq.model';

const FAQ_URL = `${environment.apiUrl}/api/faq`;

/** Critères de consultation de la FAQ ; une valeur vide n'est pas envoyée. */
export interface FaqSearchCriteria {
  term: string;
  /** Code de la catégorie choisie, ou `null` pour toutes les catégories. */
  category: string | null;
  /** Code de langue active (fr, en, de, nl), facultatif (repli sur le français côté API). */
  lang?: string;
}

/**
 * Accès à la FAQ via l'API (`GET /api/faq`). La recherche (question et réponse dans la langue active,
 * sans tenir compte de la casse ni des accents), le filtre par catégorie, les compteurs et le tri sont faits par le back.
 */
@Injectable({ providedIn: 'root' })
export class FaqService {
  private readonly http = inject(HttpClient);

  /** Sans critère, renvoie toute la FAQ ; les erreurs HTTP (400, 500, réseau) sont propagées. */
  search({ term, category, lang }: FaqSearchCriteria): Observable<FaqSearchResult> {
    let params = new HttpParams();
    const search = term.trim();
    if (search) params = params.set('search', search);
    if (category) params = params.set('category', category);
    const normalizedLang = lang?.trim();
    if (normalizedLang) params = params.set('lang', normalizedLang);
    return this.http.get<FaqSearchResult>(FAQ_URL, { params });
  }
}
