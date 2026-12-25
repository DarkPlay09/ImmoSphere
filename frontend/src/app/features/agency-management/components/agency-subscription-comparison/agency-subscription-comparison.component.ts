import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { AgencyAvailablePlan, AgencySubscription } from '../../models/agency-subscription.model';
import {
  freeListingLimitOf,
  planLimitKey,
} from '../../pages/agency-subscription/agency-subscription-view';
import { formatPrice } from '../../pages/agency-subscription/agency-subscription-checkout';
import type { PlanCardView } from '../agency-subscription-plans-dialog/agency-subscription-plans-dialog.component';

@Component({
  selector: 'app-agency-subscription-comparison',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-subscription-comparison.component.html',
  styleUrl: './agency-subscription-comparison.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionComparisonComponent {
  private readonly translate = inject(TranslateService);
  readonly subscription = input.required<AgencySubscription>();
  readonly cards = input.required<PlanCardView[]>();
  readonly selected = output<AgencyAvailablePlan>();
  readonly key = 'agencyManagement.subscription.plansDialog.';
  readonly offers = computed(() => {
    const limit = freeListingLimitOf(this.subscription());
    return [
      {
        id: 'free',
        plan: null,
        name: '',
        price: formatPrice(0, this.translate.currentLang()),
        listingLimit: limit,
        limitKey: planLimitKey(limit),
        aiImageEditing: false,
        virtualTour360: true,
        isCurrent: this.subscription().subscription?.status !== 'ACTIVE',
        canSubscribe: false,
        duration: null,
      },
      ...this.cards(),
    ];
  });
}
