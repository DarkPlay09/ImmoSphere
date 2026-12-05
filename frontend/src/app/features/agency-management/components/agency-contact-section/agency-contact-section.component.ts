import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencyInformationForm, controlErrorKey } from '../../forms/agency-information.form';
import { AGENCY_REGIONS } from '../../models/agency-profile.model';
import { AgencyFormSectionComponent } from '../agency-form-section/agency-form-section.component';

/** Section 02 : adresse du siège, région, téléphone, e-mail, site web et horaires d'accueil. */
@Component({
  selector: 'app-agency-contact-section',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe, AgencyFormSectionComponent],
  templateUrl: './agency-contact-section.component.html',
  styleUrl: './agency-contact-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyContactSectionComponent {
  readonly group = input.required<AgencyInformationForm['controls']['contact']>();
  /** Incrémentée par la page pour réafficher les erreurs. */
  readonly revision = input(0);

  readonly regions = AGENCY_REGIONS;
  readonly errorKey = controlErrorKey;
}
