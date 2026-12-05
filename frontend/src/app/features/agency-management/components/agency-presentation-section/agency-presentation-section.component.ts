import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { AgencyInformationForm, controlErrorKey } from '../../forms/agency-information.form';
import { toggleValue } from '../../forms/agency-list-values';
import { AGENCY_LIMITS, AGENCY_PROPERTY_TYPES, AGENCY_SERVICES } from '../../models/agency-profile.model';
import { AgencyChipListComponent } from '../agency-chip-list/agency-chip-list.component';
import { AgencyFormSectionComponent } from '../agency-form-section/agency-form-section.component';
import { AgencyLanguagesComponent } from '../agency-languages/agency-languages.component';

/** Section 03 : description, périmètres, typologies d'actifs, langues et services de l'agence. */
@Component({
  selector: 'app-agency-presentation-section',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    AgencyFormSectionComponent,
    AgencyChipListComponent,
    AgencyLanguagesComponent,
  ],
  templateUrl: './agency-presentation-section.component.html',
  styleUrl: './agency-presentation-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyPresentationSectionComponent {
  readonly group = input.required<AgencyInformationForm['controls']['presentation']>();
  /** Incrémentée par la page pour réafficher les erreurs et les valeurs rétablies. */
  readonly revision = input(0);

  readonly limits = AGENCY_LIMITS;
  readonly propertyTypes = AGENCY_PROPERTY_TYPES;
  readonly services = AGENCY_SERVICES;
  readonly errorKey = controlErrorKey;

  toggle(control: FormControl<string[]>, code: string): void {
    control.setValue(toggleValue(control.value, code));
    control.markAsDirty();
  }
}
