import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { LANGUAGES } from '../../../../core/i18n/languages.data';
import { refreshOnFormEvents } from '../../../../shared/utils/form-events';
import {
  PersonalField,
  PersonalForm,
  personalFieldErrorKey,
} from '../../pages/agency-my-profile/agency-my-profile-form';

/**
 * Carte « Informations personnelles » de « Mon profil » : prénom, nom, e-mail (lecture seule, badge « Vérifiée »),
 * téléphone et langue d'interface. Le modèle ne contient qu'un seul numéro : un seul champ téléphone.
 */
@Component({
  selector: 'app-agency-profile-personal-section',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  templateUrl: './agency-profile-personal-section.component.html',
  styleUrl: './agency-profile-personal-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyProfilePersonalSectionComponent {
  readonly form = input.required<PersonalForm>();
  readonly email = input.required<string>();
  readonly emailVerified = input(false);

  readonly languages = LANGUAGES;

  constructor() {
    refreshOnFormEvents(this.form);
  }

  /** Message à afficher sous le champ une fois quitté (ou après un essai d'enregistrement). */
  errorKey(field: PersonalField): string | null {
    const control = this.form().controls[field];
    return control.touched ? personalFieldErrorKey(control) : null;
  }
}
