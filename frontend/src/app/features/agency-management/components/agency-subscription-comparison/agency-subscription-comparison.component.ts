import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencySubscription } from '../../models/agency-subscription.model';
import { freeListingLimitOf } from '../../pages/agency-subscription/agency-subscription-view';

/**
 * Comparatif « Sans abonnement / Premium » (KAN-439) : met en regard les limites réelles
 * (annonces publiées actives, modification d'images par IA et visites 360° gratuites pour tous).
 */
@Component({
  selector: 'app-agency-subscription-comparison',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-subscription-comparison.component.html',
  styleUrl: './agency-subscription-comparison.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionComparisonComponent {
  readonly subscription = input.required<AgencySubscription>();
  readonly upgradeRequested = output<void>();

  readonly isPremiumActive = computed(
    () => this.subscription().listingLimit === null || this.subscription().subscription?.status === 'ACTIVE',
  );
  readonly freeLimit = computed(() => freeListingLimitOf(this.subscription()));
}
