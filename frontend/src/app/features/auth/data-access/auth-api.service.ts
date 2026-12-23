import { Injectable, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../../../environments/environments';

import type { RegistrationFormValue } from '../pages/register/register.component';
import { LoginFormValue } from '../pages/login/login.component';

import type { AuthenticatedUser } from './auth-session.service';

export interface UpdateProfileRequest {
  givenName: string;
  name: string;
  email: string;
  phoneNumber: string | null;
  enterpriseNumber?: string | null;
  approvalNumber?: string | null;
  emailChangeCode?: string;
}

/** Changement de mot de passe depuis un profil (`POST /api/profile/password`). */
export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface LoginResponse {
  token: string;
}

export interface VerifyEmailRequest {
  email: string;
  code: string;
}

export interface ResetPassowrdConfirmationEmail {
  email: string;
  code: string;
}

export interface ResetPasswordRequest {
  email: string;
  code: string;
  newPassword: string;
}

@Injectable({
  providedIn: 'root',
})
export class AuthApiService {
  private readonly http = inject(HttpClient);
  private readonly translate = inject(TranslateService);

  // Création du compte
  postRegisterForm(data: RegistrationFormValue) {
    return this.http.post(`${environment.apiUrl}/api/auth/register`, data, {
      headers: { 'Accept-Language': this.translate.currentLang() ?? 'fr' },
    });
  }

  // Confirmation de l'adresse e-mail
  verifyEmail(data: VerifyEmailRequest) {
    return this.http.post<void>(`${environment.apiUrl}/api/auth/verify-email`, data, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  // Récupération de l'utilisateur connecté
  getCurrentUser() {
    return this.http.get<AuthenticatedUser>(`${environment.apiUrl}/api/auth/me`, {
      withCredentials: true,
    });
  }

  // Modification du profil
  updateProfile(data: UpdateProfileRequest) {
    return this.http.put<AuthenticatedUser>(`${environment.apiUrl}/api/profile/update`, data, {
      withCredentials: true,
    });
  }

  requestEmailChange(email: string) {
    return this.http.post<void>(`${environment.apiUrl}/api/profile/email-change`, { email }, {
      withCredentials: true,
    });
  }

  // Changement du mot de passe, en confirmant le mot de passe actuel
  changePassword(data: ChangePasswordRequest) {
    return this.http.post<void>(`${environment.apiUrl}/api/profile/password`, data, {
      withCredentials: true,
    });
  }

  logout() {
    return this.http.post<void>(`${environment.apiUrl}/api/auth/logout`, null, {
      withCredentials: true,
    });
  }

  postLoginForm(data: LoginFormValue) {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/api/auth/login`, data, {
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  resendConfirmation(email: string) {
    return this.http.post<{ message: string }>(
      `${environment.apiUrl}/api/auth/resend-confirmation`,
      { email },
      {
        headers: { 'Accept-Language': this.translate.currentLang() ?? 'fr' },
        withCredentials: true,
      },
    );
  }

  postForgotPassword(email: string) {
    return this.http.post<{ message: string }>(
      `${environment.apiUrl}/api/auth/verify-email-pswd`,
      { email },
      {
        headers: { 'Accept-Language': this.translate.currentLang() ?? 'fr' },
        withCredentials: true,
      },
    );
  }

  postForgotPasswordEmail(data: ResetPassowrdConfirmationEmail) {
    return this.http.post(`${environment.apiUrl}/api/auth/verify-reset-code`, data, {
      withCredentials: true,
    });
  }

  postResetPassword(data: ResetPasswordRequest) {
    return this.http.post(`${environment.apiUrl}/api/auth/reset-password`, data, {
      withCredentials: true,
    });
  }
}
