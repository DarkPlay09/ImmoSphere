import { ChangeDetectionStrategy, Component } from '@angular/core';

import { AgencySectionPlaceholderComponent } from '../../components/agency-section-placeholder/agency-section-placeholder.component';

/** Partie « Abonnement » de l'espace de gestion (UC26) : route et menu en place, contenu dans une prochaine US. */
@Component({
  selector: 'app-agency-subscription-page',
  standalone: true,
  imports: [AgencySectionPlaceholderComponent],
  template: `
    <app-agency-section-placeholder
      titleKey="agencyManagement.navigation.subscription"
      descriptionKey="agencyManagement.placeholder.subscription"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySubscriptionPageComponent {}
