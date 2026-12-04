import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import { AgencyProfile } from '../models/agency-profile.model';
import { AgencyManagementService } from './agency-management.service';

/**
 * Profil de l'agence partagé par l'espace de gestion : la garde d'accès le charge à l'entrée dans l'espace,
 * le menu et l'écran « Informations de l'agence » le lisent sans nouvelle requête.
 */
@Injectable({ providedIn: 'root' })
export class AgencyProfileStore {
  private readonly api = inject(AgencyManagementService);

  private readonly profileState = signal<AgencyProfile | null>(null);
  readonly profile = this.profileState.asReadonly();

  /**
   * Toujours redemandé à l'API (jamais de cache entre deux entrées dans l'espace) :
   * un changement de compte ne peut pas réutiliser le profil d'une autre agence.
   */
  load(): Observable<AgencyProfile> {
    this.profileState.set(null);
    return this.api.getProfile().pipe(tap((profile) => this.profileState.set(profile)));
  }

  /** Remplace le profil après un enregistrement confirmé par l'API. */
  set(profile: AgencyProfile): void {
    this.profileState.set(profile);
  }

  clear(): void {
    this.profileState.set(null);
  }
}
