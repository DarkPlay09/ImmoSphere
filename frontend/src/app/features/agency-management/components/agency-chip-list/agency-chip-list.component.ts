import { ChangeDetectionStrategy, Component, ElementRef, input, signal, viewChild } from '@angular/core';
import { FormControl } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { addValue, removeValue } from '../../forms/agency-list-values';

/**
 * Puces supprimables et champ d'ajout (périmètres d'intervention). Tout se fait au clavier :
 * Entrée ajoute la saisie, chaque puce a son bouton de suppression avec un nom accessible.
 */
@Component({
  selector: 'app-agency-chip-list',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-chip-list.component.html',
  styleUrl: './agency-chip-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyChipListComponent {
  readonly control = input.required<FormControl<string[]>>();
  readonly labelId = input.required<string>();
  readonly maxCount = input.required<number>();
  readonly maxLength = input.required<number>();
  /** Incrémentée par le parent quand la valeur change hors de ce composant (annulation, rechargement). */
  readonly revision = input(0);

  private readonly field = viewChild.required<ElementRef<HTMLInputElement>>('field');

  readonly draft = signal('');

  add(event?: Event): void {
    event?.preventDefault();
    const values = addValue(this.control().value, this.draft(), this.maxCount());
    if (values.length !== this.control().value.length) {
      this.update(values);
    }
    this.draft.set('');
    this.field().nativeElement.value = '';
  }

  remove(value: string): void {
    this.update(removeValue(this.control().value, value));
    this.field().nativeElement.focus();
  }

  private update(values: string[]): void {
    this.control().setValue(values);
    this.control().markAsDirty();
  }
}
