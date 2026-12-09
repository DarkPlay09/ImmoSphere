import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

import type { AdminAccessProfile } from '../models/admin.model';
import { AdminApiService } from './admin-api.service';

/** Conserve le profil de l'administrateur vérifié par `adminGuard`. */
@Injectable({ providedIn: 'root' })
export class AdminAccessStore {
  private readonly api = inject(AdminApiService);

  private readonly profileState = signal<AdminAccessProfile | null>(null);
  readonly profile = this.profileState.asReadonly();

  load(): Observable<AdminAccessProfile> {
    return this.api.getAccess().pipe(tap((profile) => this.profileState.set(profile)));
  }

  clear(): void {
    this.profileState.set(null);
  }
}
