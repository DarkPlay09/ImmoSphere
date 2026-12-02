import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { AvisPage } from '../models/avis.model';
import { AvisPagedStore } from './avis-paged.store';

/** Avis du vendeur d'un bien (page du bien et page « tous les avis »). */
@Injectable()
export class AvisBienStore extends AvisPagedStore {
  protected fetchPage(bienId: number, page: number): Observable<AvisPage> {
    return this.avisService.getByBien(bienId, page);
  }
}
