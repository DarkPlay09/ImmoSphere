import { ChangeDetectionStrategy, Component, computed, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AgencySubscriptionService } from '../../data-access/agency-subscription.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import { AgencyAvailablePlan } from '../../models/agency-subscription.model';
import {
  SUBSCRIPTION_KEYS,
  TranslatedText,
  planDurationText,
  planLimitKey,
} from '../../pages/agency-subscription/agency-subscription-view';

type PlansResult = { plans: AgencyAvailablePlan[] } | { errorKey: string };

interface PlanCardView {
  id: number;
  name: string;
  isCurrent: boolean;
  duration: TranslatedText;
  limitKey: string;
  listingLimit: number;
}

/**
 * Fenêtre « Consulter les formules » (UC24) : liste les formules disponibles en base dans le même style
 * que la modale de l'UC27 (pas d'écran dédié dans la maquette Figma). Souscription et changement de formule
 * restent hors périmètre (pas de paiement en ligne).
 */
@Component({
  selector: 'app-agency-subscription-plans-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, EmptyStateComponent, LoadingStateComponent, ModalComponent],
  templateUrl: './agency-subscription-plans-dialog.component.html',
  styleUrl: './agency-subscription-plans-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionPlansDialogComponent {
  private readonly api = inject(AgencySubscriptionService);

  readonly closed = output<void>();

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly plans = signal<AgencyAvailablePlan[]>([]);

  readonly cards = computed<PlanCardView[]>(() =>
    this.plans().map((plan) => ({
      id: plan.id,
      name: plan.name,
      isCurrent: plan.isCurrent,
      duration: planDurationText(plan.durationDays),
      limitKey: planLimitKey(plan.listingLimit),
      listingLimit: plan.listingLimit,
    })),
  );

  private readonly attempt = signal(0);

  constructor() {
    toObservable(this.attempt)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(() => this.load()),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showResult(result));
  }

  retry(): void {
    this.attempt.update((value) => value + 1);
  }

  close(): void {
    this.closed.emit();
  }

  private load(): Observable<PlansResult> {
    return this.api.getPlans().pipe(
      map((plans): PlansResult => ({ plans })),
      catchError((error: unknown) =>
        of<PlansResult>({ errorKey: loadErrorKey(error, `${SUBSCRIPTION_KEYS}.plansDialog`) }),
      ),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: PlansResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
    } else {
      this.plans.set(result.plans);
    }
  }
}
