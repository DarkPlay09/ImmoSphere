import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, catchError, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencySubscriptionCapacitiesComponent } from '../../components/agency-subscription-capacities/agency-subscription-capacities.component';
import { AgencySubscriptionService } from '../../data-access/agency-subscription.service';
import { loadErrorKey } from '../../forms/agency-api-errors';
import { AgencySubscription } from '../../models/agency-subscription.model';
import { SUBSCRIPTION_KEYS, commitmentText, renewalText } from './agency-subscription-view';

type SubscriptionResult = { subscription: AgencySubscription } | { errorKey: string };

/**
 * Abonnement de l'agence (UC26, US 26.7, maquette 336:6406), en consultation seule : formule active,
 * annonces publiées par rapport à la limite et agents rattachés. Souscrire, changer de formule et la
 * facturation relèvent de l'UC24 : boutons visibles mais inactifs, facturation et support non affichés.
 */
@Component({
  selector: 'app-agency-subscription-page',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, LoadingStateComponent, AgencySubscriptionCapacitiesComponent],
  templateUrl: './agency-subscription-page.component.html',
  styleUrl: './agency-subscription-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionPageComponent {
  private readonly api = inject(AgencySubscriptionService);
  private readonly translate = inject(TranslateService);

  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly data = signal<AgencySubscription | null>(null);

  /** Formule active et ses textes ; `null` sans souscription active. */
  readonly plan = computed(() => {
    const plan = this.data()?.subscription;
    const language = this.translate.currentLang();
    return plan ? { ...plan, commitment: commitmentText(plan, language), renewal: renewalText(plan, language) } : null;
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
    this.attempt.update((attempt) => attempt + 1);
  }

  private load(): Observable<SubscriptionResult> {
    return this.api.getSubscription().pipe(
      map((subscription): SubscriptionResult => ({ subscription })),
      catchError((error: unknown) => of<SubscriptionResult>({ errorKey: loadErrorKey(error, SUBSCRIPTION_KEYS) })),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: SubscriptionResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
    } else {
      this.data.set(result.subscription);
    }
  }
}
