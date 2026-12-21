import { Injectable, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { Observable, concat, map, tap } from 'rxjs';

import type { LanguageCode } from '../../../../core/i18n/language.model';
import { AuthApiService } from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { PasswordValue, PersonalValue, personalRequest } from './agency-my-profile-form';

/** Ce qui a changé depuis le dernier enregistrement ; `null` : partie inchangée. */
export interface ProfileChanges {
  email: string;
  identity: PersonalValue | null;
  language: LanguageCode | null;
  password: PasswordValue | null;
}

/** Partie enregistrée, émise dès que l'API (ou la langue) l'a confirmée. */
export type SavedPart = 'identity' | 'language' | 'password';

/**
 * Enregistrement de « Mon profil » en étapes successives : coordonnées (endpoint de l'UC 15), langue
 * d'interface (réglage du navigateur, sans donnée côté API), puis mot de passe. Une étape en échec arrête
 * les suivantes ; celles déjà émises restent enregistrées.
 */
@Injectable()
export class AgencyMyProfileSaver {
  private readonly api = inject(AuthApiService);
  private readonly session = inject(AuthSessionService);
  private readonly memberStore = inject(AgencyMemberStore);
  private readonly translate = inject(TranslateService);

  save(changes: ProfileChanges): Observable<SavedPart> {
    const steps: Observable<SavedPart>[] = [];
    if (changes.identity) {
      steps.push(this.saveIdentity(changes.identity, changes.email));
    }
    if (changes.language) {
      steps.push(this.translate.use(changes.language).pipe(map((): SavedPart => 'language')));
    }
    if (changes.password) {
      const { currentPassword, newPassword } = changes.password;
      steps.push(
        this.api
          .changePassword({ currentPassword, newPassword })
          .pipe(map((): SavedPart => 'password')),
      );
    }
    return concat(...steps);
  }

  private saveIdentity(identity: PersonalValue, email: string): Observable<SavedPart> {
    return this.api.updateProfile(personalRequest(identity, email)).pipe(
      tap((user) => {
        this.session.updateCurrentUser(user);
        this.memberStore.updateIdentity({
          givenName: user.givenName ?? identity.givenName,
          name: user.name ?? identity.name,
          phoneNumber: user.phoneNumber ?? null,
          enterpriseNumber: user.enterpriseNumber ?? identity.enterpriseNumber,
          approvalNumber: user.approvalNumber ?? identity.approvalNumber,
        });
      }),
      map((): SavedPart => 'identity'),
    );
  }
}
