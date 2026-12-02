import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { AvisPage } from '../models/avis.model';
import { AvisPagedStore } from './avis-paged.store';

/** Avis d'une agence pour sa page détaillée (note d'en-tête et section « Avis »). */
@Injectable()
export class AvisAgenceStore extends AvisPagedStore {
  protected fetchPage(agenceId: number, page: number): Observable<AvisPage> {
    return this.avisService.getByAgence(agenceId, page);
  }
}
