import { ChangeDetectionStrategy, Component } from '@angular/core';

import { AgencySectionPlaceholderComponent } from '../../components/agency-section-placeholder/agency-section-placeholder.component';

/** Partie « Équipe » de l'espace de gestion (UC26) : route et menu en place, contenu dans une prochaine US. */
@Component({
  selector: 'app-agency-team-page',
  standalone: true,
  imports: [AgencySectionPlaceholderComponent],
  template: `
    <app-agency-section-placeholder
      titleKey="agencyManagement.navigation.team"
      descriptionKey="agencyManagement.placeholder.team"
    />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyTeamPageComponent {}
