import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencyInformationForm, controlErrorKey } from '../../forms/agency-information.form';
import { AGENCY_LEGAL_FORMS, AgencyProfile } from '../../models/agency-profile.model';
import { AgencyFormSectionComponent } from '../agency-form-section/agency-form-section.component';

/** Section 01 : nom, numéros BCE et IPI en lecture seule (jamais envoyés à l'API), forme juridique, fondation. */
@Component({
  selector: 'app-agency-identity-section',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe, AgencyFormSectionComponent],
  templateUrl: './agency-identity-section.component.html',
  styleUrl: './agency-identity-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyIdentitySectionComponent {
  readonly group = input.required<AgencyInformationForm['controls']['identity']>();
  readonly profile = input.required<AgencyProfile>();
  readonly currentYear = input.required<number>();
  /** Incrémentée par la page (enregistrement, erreurs de l'API, annulation) pour réafficher les erreurs. */
  readonly revision = input(0);

  readonly legalForms = AGENCY_LEGAL_FORMS;
  readonly errorKey = controlErrorKey;

  /** Badge du numéro IPI : la région de l'agence si elle est connue. */
  readonly ipiBadgeKey = computed(() => {
    const region = this.profile().region;
    return region ? `agencyManagement.regionsShort.${region}` : null;
  });
}
