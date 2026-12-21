import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

import { environment } from '../../../../../environments/environments';

export interface PropertyViewHistoryEntry {
  propertyId: number;
  viewedAt: string;
}

@Injectable({
  providedIn: 'root',
})
export class PropertyViewHistoryApiService {
  private readonly http = inject(HttpClient);

  private readonly baseUrl = `${environment.apiUrl}/api/property-view-history`;

  getHistory() {
    return this.http.get<PropertyViewHistoryEntry[]>(this.baseUrl, {
      withCredentials: true,
    });
  }

  record(propertyId: number) {
    return this.http.post<void>(`${this.baseUrl}/${propertyId}`, null, {
      withCredentials: true,
    });
  }

  clear() {
    return this.http.delete<void>(this.baseUrl, {
      withCredentials: true,
    });
  }
}
