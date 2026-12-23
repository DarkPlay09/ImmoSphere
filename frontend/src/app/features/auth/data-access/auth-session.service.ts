import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';

import { TranslateService } from '@ngx-translate/core';
import { storeLanguage, supportedLanguage } from '../../../core/i18n/languages.data';
import type { LanguageCode } from '../../../core/i18n/language.model';
import { of, tap } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AuthApiService } from './auth-api.service';
import { AuthTokenService } from './auth-token.service';

export interface AuthenticatedUser {
  id: string;
  language?: LanguageCode;
  email: string;
  givenName?: string | null;
  name?: string | null;
  phoneNumber?: string | null;
  role?: string | null;
  isVerified?: boolean;
  photoUrl?: string | null;
  hasAgency?: boolean;
  enterpriseNumber?: string | null;
  approvalNumber?: string | null;
}

export type AuthSessionStatus = 'idle' | 'loading' | 'authenticated' | 'anonymous' | 'error';

@Injectable({
  providedIn: 'root',
})
export class AuthSessionService {
  private readonly api = inject(AuthApiService);
  private readonly translate = inject(TranslateService);
  private readonly tokenService = inject(AuthTokenService);

  private readonly userState = signal<AuthenticatedUser | null>(null);
  private readonly statusState = signal<AuthSessionStatus>('idle');

  readonly user = this.userState.asReadonly();
  readonly status = this.statusState.asReadonly();

  readonly isAuthenticated = computed(() => this.status() === 'authenticated');

  readonly displayName = computed(() => {
    const user = this.user();

    if (!user) {
      return null;
    }

    return (
      [user.givenName, user.name]
        .map((value) => value?.trim())
        .filter(Boolean)
        .join(' ') || null
    );
  });

  constructor() {
    // Vérifier la session au chargement de l'application.
    this.refresh();
  }

  // Appeler cette méthode après une connexion réussie.
  completeLogin(token: string, rememberMe: boolean): void {
    if (!environment.authSessionCookiesEnabled) {
      this.tokenService.saveToken(token, rememberMe);
    }

    this.statusState.set('idle');
    this.refresh();
  }

  // Vérifier la session auprès du backend.
  refresh(): void {
    // Production JWT : ne pas appeler /me sans token.
    if (!environment.authSessionCookiesEnabled && !this.tokenService.getToken()) {
      this.userState.set(null);
      this.statusState.set('anonymous');
      return;
    }

    if (this.status() === 'loading') {
      return;
    }

    this.statusState.set('loading');

    this.api.getCurrentUser().subscribe({
      next: (user) => {
        this.userState.set(user);
        this.statusState.set('authenticated');
        const language = supportedLanguage(user.language);
        if (language) {
          this.translate.use(language).subscribe({
            next: () => storeLanguage(language),
            error: (error: unknown) => console.error('Impossible de charger la langue', error),
          });
        }
      },

      error: (error: HttpErrorResponse) => {
        this.userState.set(null);

        if (error.status === 401) {
          if (!environment.authSessionCookiesEnabled) {
            this.tokenService.clearToken();
          }

          this.statusState.set('anonymous');
        } else {
          this.statusState.set('error');
        }
      },
    });
  }

  // Synchroniser les données de session après une sauvegarde confirmée par l’API.
  updateCurrentUser(user: AuthenticatedUser): void {
    if (this.isAuthenticated() && this.user()?.id === user.id) {
      this.userState.update((current) => ({ ...current, ...user }));
    }
  }

  clear(): void {
    this.tokenService.clearToken();
    this.userState.set(null);
    this.statusState.set('anonymous');
  }

  logout() {
    // En mode JWT, déconnexion locale : suppression du token.
    if (!environment.authSessionCookiesEnabled) {
      this.clear();
      return of(void 0);
    }

    // En mode cookie, demander au backend de supprimer la session.
    return this.api.logout().pipe(
      tap(() => {
        this.clear();
      }),
    );
  }
}
