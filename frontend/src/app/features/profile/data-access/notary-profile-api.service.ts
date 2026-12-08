import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../../../../../environments/environments';

export interface NotaryProfile {
  provinceId: number;
  street: string;
  number: string;
  box: string | null;
  postalCode: string;
  city: string;
  description: string | null;
  languages: string[];
}

export interface NotaryProfileState {
  profile: NotaryProfile;
  isVerified: boolean;
  verificationRequestId: string | null;
}

export interface NotaryVerificationRequest {
  requestId: string;
  notaryId: number;
  fullName: string;
  email: string;
  phoneNumber: string | null;
  province: string;
  profile: NotaryProfile;
}

export interface NotaryProvince { id: number; name: string; }

@Injectable({ providedIn: 'root' })
export class NotaryProfileApiService {
  private readonly http = inject(HttpClient);
  private readonly adminUrl = `${environment.apiUrl}/api/admin/notaries/verification`;
  private readonly url = `${environment.apiUrl}/api/profile/notary`;

  getProfile() {
    return this.http.get<NotaryProfileState | null>(this.url, { withCredentials: true });
  }

  getProvinces() {
    return this.http.get<NotaryProvince[]>(`${this.url}/provinces`, { withCredentials: true });
  }

  saveProfile(profile: NotaryProfile) {
    return this.http.put<NotaryProfileState>(this.url, profile, { withCredentials: true });
  }

  getVerificationRequests() {
    return this.http.get<NotaryVerificationRequest[]>(this.adminUrl, { withCredentials: true });
  }

  decide(request: NotaryVerificationRequest, approved: boolean, directoryChecked: boolean, identityChecked: boolean) {
    return this.http.put<void>(`${this.adminUrl}/${request.notaryId}`, {
      requestId: request.requestId, approved, directoryChecked, identityChecked,
    }, { withCredentials: true });
  }

}
