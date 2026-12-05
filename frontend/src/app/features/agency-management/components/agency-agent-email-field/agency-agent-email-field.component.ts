import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { MAX_EMAIL_LENGTH } from '../agency-add-agent-dialog/agency-add-agent-view';

let nextFieldId = 0;

/**
 * Champ « Adresse e-mail du professionnel » de la fenêtre « Ajouter un agent » (maquette 336:4736) :
 * loupe, aide permanente et message d'adresse invalide reliés au champ.
 */
@Component({
  selector: 'app-agency-agent-email-field',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-agent-email-field.component.html',
  styleUrl: './agency-agent-email-field.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAgentEmailFieldComponent {
  readonly value = input('');
  readonly invalid = input(false);
  readonly valueChange = output<string>();

  private readonly fieldId = ++nextFieldId;
  readonly inputId = `agency-agent-email-${this.fieldId}`;
  readonly hintId = `${this.inputId}-hint`;
  readonly errorId = `${this.inputId}-error`;
  readonly maxLength = MAX_EMAIL_LENGTH;

  readonly describedBy = computed(() => (this.invalid() ? `${this.hintId} ${this.errorId}` : this.hintId));

  onInput(event: Event): void {
    this.valueChange.emit((event.target as HTMLInputElement).value);
  }
}
