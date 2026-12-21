import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AgenceSpecifications } from '../../models/agence.model';
import {
  parseSpecItems,
  resolveLanguageKey,
  resolvePropertyTypeKey,
  resolveServiceKey,
} from '../../utils/agence-labels';

/** Carte « Services de l’agence » : zone d’activité, types de biens, transactions et langues. */
@Component({
  selector: 'app-agence-specs',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agence-specs.component.html',
  styleUrl: './agence-specs.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceSpecsComponent {
  readonly specifications = input.required<AgenceSpecifications>();

  readonly zone = computed(() => this.specifications().zone.trim());

  readonly propertyTypes = computed(() =>
    parseSpecItems(this.specifications().propertyTypes, resolvePropertyTypeKey),
  );

  readonly transactionPoles = computed(() =>
    parseSpecItems(this.specifications().transactionPoles, resolveServiceKey),
  );

  readonly languages = computed(() =>
    this.specifications().languages.map((language) => ({
      code: language.code,
      labelKey: resolveLanguageKey(language.code),
      fallback: language.code.toUpperCase(),
      native: Boolean(language.native),
    })),
  );
}
