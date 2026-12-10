import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AdminDashboardReportsComponent } from '../../components/admin-dashboard-reports/admin-dashboard-reports.component';
import { AdminDashboardRequestsComponent } from '../../components/admin-dashboard-requests/admin-dashboard-requests.component';
import { AdminProRequestDetailDialogComponent } from '../../components/admin-pro-request-detail-dialog/admin-pro-request-detail-dialog.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import type { AdminCounters, AdminDashboard, ProRequestSummary } from '../../models/admin-content.model';
import { adminContentErrorKey } from '../admin-content-view';
import { DASHBOARD_METRICS, DASHBOARD_PRIORITY_ACTIONS, DASHBOARD_SHORTCUTS } from './admin-dashboard.config';

/** Nombre total de signalements en attente (utilisateurs, annonces et avis). */
export function totalReports(counters: AdminCounters): number {
  return counters.utilisateursSignales + counters.annoncesSignalees + counters.avisSignales;
}

/**
 * Tableau de bord administrateur (maquettes 323:2597 et 377:3) : compteurs réels,
 * demandes à traiter, signalements récents, actions prioritaires et gestion de la plateforme.
 */
@Component({
  selector: 'app-admin-dashboard-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    LoadingStateComponent,
    AdminDashboardReportsComponent,
    AdminDashboardRequestsComponent,
    AdminProRequestDetailDialogComponent,
  ],
  templateUrl: './admin-dashboard-page.component.html',
  styleUrl: './admin-dashboard-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboardPageComponent implements OnInit {
  private readonly api = inject(AdminContentApiService);
  private readonly countersStore = inject(AdminCountersStore);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly metrics = DASHBOARD_METRICS;
  readonly priorityActions = DASHBOARD_PRIORITY_ACTIONS;
  readonly shortcuts = DASHBOARD_SHORTCUTS;

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly dashboard = signal<AdminDashboard | null>(null);
  readonly selected = signal<ProRequestSummary | null>(null);

  readonly currentLang = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly counters = computed(() => this.dashboard()?.compteurs ?? null);
  readonly reportsTotal = computed(() => {
    const counters = this.counters();
    return counters ? totalReports(counters) : 0;
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.errorKey.set(null);
    this.api
      .getDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dashboard) => {
          this.dashboard.set(dashboard);
          this.countersStore.set(dashboard.compteurs);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.errorKey.set(adminContentErrorKey(error));
        },
      });
  }

  counterValue(counter: keyof AdminCounters): number | null {
    return this.counters()?.[counter] ?? null;
  }

  onDecided(): void {
    this.selected.set(null);
    this.load();
  }
}
