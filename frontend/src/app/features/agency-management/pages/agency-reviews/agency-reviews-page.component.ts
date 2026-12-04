import { ChangeDetectionStrategy, Component } from '@angular/core';

import { AgencySectionPlaceholderComponent } from '../../components/agency-section-placeholder/agency-section-placeholder.component';

/** Partie « Avis clients » de l'espace de gestion (UC26) : route et menu en place, contenu dans une prochaine US. */
@Component({
  selector: 'app-agency-reviews-page',
  standalone: true,
  imports: [AgencySectionPlaceholderComponent],
  template: `
    <app-agency-section-placeholder
      titleKey="agencyManagement.navigation.reviews"
      descriptionKey="agencyManagement.placeholder.reviews"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyReviewsPageComponent {}
