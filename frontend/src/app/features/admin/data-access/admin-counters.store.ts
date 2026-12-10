import { Injectable, inject, signal } from '@angular/core';

import type { AdminCounters } from '../models/admin-content.model';
import { AdminContentApiService } from './admin-content-api.service';

/**
 * Compteurs des éléments à traiter, partagés par les badges du menu et le tableau de bord.
 * Rechargés à chaque navigation dans l'espace admin et après une décision.
 */
@Injectable({ providedIn: 'root' })
export class AdminCountersStore {
  private readonly api = inject(AdminContentApiService);

  private readonly countersState = signal<AdminCounters | null>(null);
  readonly counters = this.countersState.asReadonly();

  refresh(): void {
    this.api.getCounters().subscribe({
      next: (counters) => this.countersState.set(counters),
      // Un badge absent n'empêche pas d'utiliser l'espace admin : on garde les dernières valeurs.
      error: () => undefined,
    });
  }

  set(counters: AdminCounters): void {
    this.countersState.set(counters);
  }
}
