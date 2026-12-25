import { NgTemplateOutlet } from '@angular/common';
import { AgencySubscriptionComparisonComponent } from '../agency-subscription-comparison/agency-subscription-comparison.component';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { SUBSCRIPTION_API } from '../../data-access/agency-subscription.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import {
  AgencyAvailablePlan,
  AgencyPlansCatalogue,
  AgencySubscription,
} from '../../models/agency-subscription.model';
import {
  formatPrice,
  isPlanSubscribable,
} from '../../pages/agency-subscription/agency-subscription-checkout';
import {
  SUBSCRIPTION_KEYS,
  TranslatedText,
  planDurationText,
  planLimitKey,
} from '../../pages/agency-subscription/agency-subscription-view';

type PlansResult = { catalogue: AgencyPlansCatalogue } | { errorKey: string };

/** Formule choisie dans le catalogue pour la souscrire, avec la disponibilité du refus simulé. */
export interface PlanSubscriptionRequest {
  plan: AgencyAvailablePlan;
  paymentSimulationEnabled: boolean;
}

export interface PlanCardView {
  plan: AgencyAvailablePlan;
  id: number;
  name: string;
  isCurrent: boolean;
  /** Prix formaté en euros, `null` s'il n'est pas renseigné. */
  price: string | null;
  canSubscribe: boolean;
  duration: TranslatedText;
  limitKey: string;
  listingLimit: number | null;
  aiImageEditing: boolean;
  virtualTour360: boolean;
}

@Component({
  selector: 'app-agency-subscription-plans-dialog',
  standalone: true,
  imports: [
    NgTemplateOutlet,
    AgencySubscriptionComparisonComponent,
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    ModalComponent,
  ],
  templateUrl: './agency-subscription-plans-dialog.component.html',
  styleUrl: './agency-subscription-plans-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionPlansDialogComponent {
  private readonly api = inject(SUBSCRIPTION_API);
  private readonly translate = inject(TranslateService);

  readonly subscription = input.required<AgencySubscription>();
  readonly open = input(false);
  readonly subscriptionAllowed = computed(
    () => this.subscription().subscription?.status !== 'ACTIVE',
  );

  readonly closed = output<void>();
  readonly subscribeRequested = output<PlanSubscriptionRequest>();

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly catalogue = signal<AgencyPlansCatalogue>({ plans: [], paymentSimulationEnabled: false });

  readonly cards = computed<PlanCardView[]>(() => {
    const language = this.translate.currentLang();
    const plans = this.catalogue().plans;
    const active = this.subscription().subscription?.planName;
    const current =
      plans.find((plan) => plan.name === active) ?? plans.find((plan) => plan.isCurrent);
    return plans.map((plan) => ({
      plan,
      id: plan.id,
      name: plan.name,
      isCurrent: !this.subscriptionAllowed() && plan.id === current?.id,
      price: plan.price === null ? null : formatPrice(plan.price, language),
      canSubscribe: this.subscriptionAllowed() && isPlanSubscribable(plan),
      duration: planDurationText(plan.durationDays),
      limitKey: planLimitKey(plan.listingLimit),
      listingLimit: plan.listingLimit,
      aiImageEditing: plan.features?.aiImageEditing ?? false,
      virtualTour360: plan.features?.virtualTour360 ?? true,
    }));
  });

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

  subscribe(plan: AgencyAvailablePlan): void {
    this.subscribeRequested.emit({
      plan,
      paymentSimulationEnabled: this.catalogue().paymentSimulationEnabled,
    });
  }

  private load(): Observable<PlansResult> {
    return this.api.getPlans().pipe(
      map((catalogue): PlansResult => ({ catalogue })),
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
      this.catalogue.set(result.catalogue);
    }
  }
}
