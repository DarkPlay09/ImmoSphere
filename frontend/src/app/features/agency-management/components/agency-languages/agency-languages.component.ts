import { ChangeDetectionStrategy, Component, ElementRef, computed, input, signal, viewChild } from '@angular/core';
import { FormControl } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { removeValue } from '../../forms/agency-list-values';
import { AGENCY_LANGUAGES } from '../../models/agency-profile.model';

/**
 * Langues de l'agence : puces (la première, langue principale, a une pastille violette) et bouton « Ajouter »
 * qui propose les langues restantes de la liste fermée.
 */
@Component({
  selector: 'app-agency-languages',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-languages.component.html',
  styleUrl: './agency-languages.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyLanguagesComponent {
  readonly control = input.required<FormControl<string[]>>();
  readonly labelId = input.required<string>();
  /** Incrémentée par le parent quand la valeur change hors de ce composant. */
  readonly revision = input(0);

  private readonly picker = viewChild<ElementRef<HTMLSelectElement>>('picker');

  readonly maxLanguages = AGENCY_LANGUAGES.length;
  readonly picking = signal(false);
  private readonly selected = signal<readonly string[]>([]);

  /** Langues encore disponibles ; recalculées à chaque ouverture du choix. */
  readonly available = computed(() => AGENCY_LANGUAGES.filter((code) => !this.selected().includes(code)));

  openPicker(): void {
    this.selected.set(this.control().value);
    this.picking.set(true);
    queueMicrotask(() => this.picker()?.nativeElement.focus());
  }

  add(code: string): void {
    if (code) {
      this.update([...this.control().value, code]);
    }
    this.picking.set(false);
  }

  remove(code: string): void {
    this.update(removeValue(this.control().value, code));
  }

  private update(values: string[]): void {
    this.control().setValue(values);
    this.control().markAsDirty();
  }
}
