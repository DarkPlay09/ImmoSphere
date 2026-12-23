import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { EMPTY, AsyncSubject, Observable, Subject, catchError, concatMap, defer, filter, map, take, tap } from 'rxjs';

import { environment } from '../../../../environments/environments';
import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';
import type { LanguageCode } from './language.model';
import { storeLanguage } from './languages.data';

interface LanguageChange {
  code: LanguageCode;
  userId?: string;
  result: AsyncSubject<void>;
}

@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly http = inject(HttpClient);
  private readonly session = inject(AuthSessionService);
  private readonly translate = inject(TranslateService);

  private readonly sessionStatus = toObservable(this.session.status);
  private readonly changes = new Subject<LanguageChange>();

  constructor() {
    // Une seule sauvegarde à la fois pour respecter l'ordre des choix.
    this.changes.pipe(concatMap((change) => this.processChange(change))).subscribe();
  }

  change(code: LanguageCode): Observable<void> {
    // Attendre la fin de la vérification de session avant de décider où enregistrer la langue.
    if (this.session.status() === 'loading') {
      return this.sessionStatus.pipe(
        filter(() => this.session.status() !== 'loading'),
        take(1),
        concatMap(() => this.queueChange(code)),
      );
    }

    return this.queueChange(code);
  }

  private updateLanguage(lang: LanguageCode): Observable<void> {
    return this.http.patch<void>(`${environment.apiUrl}/api/language`, null, {
      params: { lang },
      withCredentials: environment.authSessionCookiesEnabled,
    });
  }

  private saveLanguage(code: LanguageCode, userId?: string): Observable<void> {
    const user = this.session.user();

    // Ne jamais appliquer le choix d'un autre compte.
    if (user?.id !== userId) return EMPTY;

    // Visiteur ou préférence déjà enregistrée en base de données.
    if (!user || user.language === code) {
      return this.applyLanguage(code, userId);
    }

    // Enregistrer la langue du compte avant de modifier la session et l'affichage.
    return this.updateLanguage(code).pipe(
      concatMap(() => {
        const currentUser = this.session.user();
        if (!currentUser || currentUser.id !== userId) return EMPTY;

        this.session.updateCurrentUser({ ...currentUser, language: code });
        return this.applyLanguage(code, userId);
      }),
    );
  }

  private applyLanguage(code: LanguageCode, userId?: string): Observable<void> {
    return this.translate.use(code).pipe(
      map(() => {
        if (this.session.user()?.id === userId) storeLanguage(code);
      }),
    );
  }

  // Le formulaire du profil attend le résultat de son propre changement de langue.
  private queueChange(code: LanguageCode): Observable<void> {
    return defer(() => {
      const result = new AsyncSubject<void>();
      this.changes.next({ code, userId: this.session.user()?.id, result });
      return result;
    });
  }

  private processChange(change: LanguageChange): Observable<void> {
    return this.saveLanguage(change.code, change.userId).pipe(
      // Transmettre le succès ou l'erreur au composant sans bloquer la file.
      tap({
        next: () => change.result.next(),
        error: (error: unknown) => change.result.error(error),
        complete: () => change.result.complete(),
      }),
      catchError(() => EMPTY),
    );
  }
}
