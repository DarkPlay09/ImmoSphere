import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  PremiumFeatureLockComponent,
  PremiumLockRole,
} from '../../../../shared/subscription/components/premium-feature-lock/premium-feature-lock.component';
import { AgencySubscription } from '../../models/agency-subscription.model';
import {
  SUBSCRIPTION_KEYS,
  listingQuotaState,
  usagePercent,
} from '../../pages/agency-subscription/agency-subscription-view';

/**
 * Capacités réelles de l'abonnement (KAN-439) : annonces actives par rapport à la limite
 * (ou illimitées en Premium) et services inclus. Aucun compteur sans limite réelle (D3).
 */
@Component({
  selector: 'app-agency-subscription-capacities',
  standalone: true,
  imports: [TranslatePipe, PremiumFeatureLockComponent],
  templateUrl: './agency-subscription-capacities.component.html',
  styleUrl: './agency-subscription-capacities.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionCapacitiesComponent {
  readonly subscription = input.required<AgencySubscription>();
  readonly lockRole = input<PremiumLockRole>('manager');
  readonly upgradeRequested = output<void>();

  readonly isUnlimited = computed(() => this.subscription().listingLimit === null);
  readonly aiImageEditingIncluded = computed(
    () => this.subscription().features?.aiImageEditing ?? this.subscription().subscription?.status === 'ACTIVE',
  );
  readonly usagePercent = computed(() => usagePercent(this.subscription()));
  readonly quotaState = computed(() =>
    listingQuotaState(this.subscription().publishedListingsCount, this.subscription().listingLimit),
  );
  /** Message de limite atteinte ou dépassée ; `null` tant qu'une annonce de plus peut être publiée. */
  readonly quotaMessageKey = computed(() => {
    const state = this.quotaState();
    return state === 'ok' ? null : `${SUBSCRIPTION_KEYS}.listings.${state}`;
  });
  /** La barre ne peut pas annoncer plus que son maximum : le dépassement est dit dans le message. */
  readonly progressValue = computed(() => {
    const limit = this.subscription().listingLimit;
    return limit === null ? 0 : Math.min(this.subscription().publishedListingsCount, limit);
  });
}
