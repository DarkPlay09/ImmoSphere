import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../../environments/environments';

export interface AgencyRequestStatus {
  agency?: string | null;
  reference?: number | null;
  sentAt?: string | null;
  duplicateBce?: boolean;
  emailSent?: boolean | null;
}

@Injectable({ providedIn: 'root' })
export class AgencyRequestService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/api/profile/agency-request`;
  private readonly options = { withCredentials: environment.authSessionCookiesEnabled };

  getStatus() {
    return this.http.get<AgencyRequestStatus>(this.url, this.options);
  }

  submit(data: FormData) {
    return this.http.post<AgencyRequestStatus>(this.url, data, this.options);
  }
}
