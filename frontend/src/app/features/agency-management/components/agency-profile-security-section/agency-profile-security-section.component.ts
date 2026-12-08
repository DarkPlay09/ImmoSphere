import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { refreshOnFormEvents } from '../../../../shared/utils/form-events';
import {
  PASSWORD_RULES,
  PasswordRule,
  passwordRuleStatus,
} from '../../../../shared/utils/password-rules';
import {
  PasswordField,
  PasswordForm,
  PasswordServerError,
  PasswordValue,
  passwordFieldErrorKey,
} from '../../pages/agency-my-profile/agency-my-profile-form';

/** Identifiant de la liste des règles, lue avec le champ « Nouveau mot de passe ». */
const RULES_ID = 'agency-profile-password-rules';

interface PasswordFieldView {
  field: PasswordField;
  id: string;
  labelKey: string;
  placeholderKey: string | null;
  autocomplete: 'current-password' | 'new-password';
}

/**
 * Carte « Sécurité du compte » de « Mon profil » : changement de mot de passe avec l'indicateur des règles.
 * La double authentification et la date du dernier changement n'existent pas dans le modèle : non affichées.
 */
@Component({
  selector: 'app-agency-profile-security-section',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  templateUrl: './agency-profile-security-section.component.html',
  styleUrl: './agency-profile-security-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyProfileSecuritySectionComponent {
  readonly form = input.required<PasswordForm>();
  /** Refus de l'API (mot de passe actuel incorrect…), affiché sous le champ concerné. */
  readonly serverError = input<PasswordServerError | null>(null);

  readonly rules = PASSWORD_RULES;
  readonly rulesId = RULES_ID;
  readonly fields: readonly PasswordFieldView[] = [
    this.fieldView('currentPassword', 'current-password', null),
    this.fieldView('newPassword', 'new-password', 'newPasswordPlaceholder'),
    this.fieldView('confirmation', 'new-password', 'confirmationPlaceholder'),
  ];

  private readonly visibleFields = signal<ReadonlySet<PasswordField>>(new Set());

  constructor() {
    refreshOnFormEvents(this.form);
  }

  isVisible(field: PasswordField): boolean {
    return this.visibleFields().has(field);
  }

  toggleVisibility(field: PasswordField): void {
    this.visibleFields.update((visible) => {
      const next = new Set(visible);
      if (!next.delete(field)) {
        next.add(field);
      }
      return next;
    });
  }

  /** Erreur de l'API en priorité, sinon erreur de saisie une fois le champ quitté. */
  errorKey(field: PasswordField): string | null {
    const server = this.serverError();
    if (server?.field === field) {
      return server.key;
    }
    return this.form().controls[field].touched ? passwordFieldErrorKey(this.value(), field) : null;
  }

  /** Message d'erreur du champ et, pour le nouveau mot de passe, la liste des règles ; `null` sinon. */
  describedBy(view: PasswordFieldView): string | null {
    const ids = [
      this.errorKey(view.field) ? `${view.id}-error` : null,
      view.field === 'newPassword' ? RULES_ID : null,
    ].filter((id) => id !== null);
    return ids.length > 0 ? ids.join(' ') : null;
  }

  ruleMet(rule: PasswordRule): boolean {
    return passwordRuleStatus(this.value().newPassword)[rule];
  }

  metRulesCount(): number {
    return this.rules.filter((rule) => this.ruleMet(rule)).length;
  }

  private value(): PasswordValue {
    return this.form().getRawValue();
  }

  private fieldView(
    field: PasswordField,
    autocomplete: PasswordFieldView['autocomplete'],
    placeholder: string | null,
  ): PasswordFieldView {
    return {
      field,
      id: `agency-profile-${field}`,
      labelKey: `agencyManagement.myProfile.security.${field}`,
      placeholderKey: placeholder ? `agencyManagement.myProfile.security.${placeholder}` : null,
      autocomplete,
    };
  }
}
