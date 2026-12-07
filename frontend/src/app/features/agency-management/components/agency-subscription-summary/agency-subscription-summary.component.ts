import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { CheckoutOffer, formatPrice } from '../../pages/agency-subscription/agency-subscription-checkout';
import { formatPlanDate, planDurationText } from '../../pages/agency-subscription/agency-subscription-view';

/**
 * Récapitulatif commun à la souscription et au renouvellement (UC24, US 24.2 et 24.4) : formule, durée,
 * prix en euros et dates de validité ; pour un renouvellement, l'échéance actuelle et la nouvelle échéance.
 */
@Component({
  selector: 'app-agency-subscription-summary',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-subscription-summary.component.html',
  styleUrl: './agency-subscription-summary.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionSummaryComponent {
  private readonly translate = inject(TranslateService);

  readonly offer = input.required<CheckoutOffer>();

  readonly view = computed(() => {
    const language = this.translate.currentLang();
    const { planName, durationDays, price, period } = this.offer();
    return {
      planName,
      duration: planDurationText(durationDays),
      price: formatPrice(price, language),
      startDate: formatPlanDate(period.startDate, language),
      endDate: formatPlanDate(period.endDate, language),
      previousEndDate: period.previousEndDate ? formatPlanDate(period.previousEndDate, language) : null,
    };
  });
}
