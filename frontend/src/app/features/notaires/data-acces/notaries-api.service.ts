import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environments';
import { NotaryDirectoryState } from '../models/notary-directory.model';

@Injectable({
  providedIn: 'root',
})
export class NotariesApiService {
  private readonly http = inject(HttpClient);

  // Récupération de tous les notaires
  getAllNotaries() {
    return this.http.get<NotaryDirectoryState['items']>(`${environment.apiUrl}/api/notaries`);
  }
}
