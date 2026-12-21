import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { AgencyMemberProfile } from '../models/agency-member-profile.model';
import { AgencyMemberService } from './agency-member.service';

/**
 * Agent connecté et son agence, partagés par l'espace agence : la garde d'accès le charge à l'entrée dans
 * l'espace, le menu (rôle, agence) et la page « Mon profil » le lisent sans nouvelle requête.
 */
@Injectable({ providedIn: 'root' })
export class AgencyMemberStore {
  private readonly api = inject(AgencyMemberService);

  private readonly memberState = signal<AgencyMemberProfile | null>(null);
  readonly member = this.memberState.asReadonly();
  readonly isManager = computed(() => this.memberState()?.isManager ?? false);

  /** Toujours redemandé à l'API : un changement de compte ne réutilise jamais le profil d'un autre agent. */
  load(): Observable<AgencyMemberProfile> {
    this.memberState.set(null);
    return this.api.getProfile().pipe(tap((member) => this.memberState.set(member)));
  }

  /** Reporte les coordonnées confirmées par l'API après un enregistrement du profil. */
  updateIdentity(
    identity: Pick<
      AgencyMemberProfile,
      'givenName' | 'name' | 'phoneNumber' | 'enterpriseNumber' | 'approvalNumber'
    >,
  ): void {
    this.memberState.update((member) => (member ? { ...member, ...identity } : member));
  }

  clear(): void {
    this.memberState.set(null);
  }
}
