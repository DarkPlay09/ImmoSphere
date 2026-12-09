import { ChangeDetectionStrategy, Component } from '@angular/core';

import { SUBSCRIPTION_API } from '../../../agency-management/data-access/agency-subscription.service';
import { AgencySubscriptionPageComponent } from '../../../agency-management/pages/agency-subscription/agency-subscription-page.component';
import { PersonalSubscriptionService } from '../../data-access/personal-subscription.service';

/**
 * Page « Mon abonnement » dans l'espace personnel du propriétaire particulier (A5) :
 * réutilise la page et les modales d'abonnement de l'agence en pointant vers `/api/abonnement`.
 */
@Component({
  selector: 'app-account-subscription-page',
  standalone: true,
  imports: [AgencySubscriptionPageComponent],
  providers: [{ provide: SUBSCRIPTION_API, useExisting: PersonalSubscriptionService }],
  template: `<app-agency-subscription-page scope="personal" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountSubscriptionPageComponent {}
