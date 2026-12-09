import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import type { PropertyAdvertiser } from '../../models/property-advertiser.model';

@Component({
  selector: 'app-property-advertiser',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './property-advertiser.component.html',

  styleUrl: './property-advertiser.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAdvertiserComponent {
  readonly keys = 'propertyAdvertiser';

  // ==========================================
  // DONNÉES FOURNIES PAR LA PAGE PARENTE
  // ==========================================

  readonly advertiser = input<PropertyAdvertiser | null>(null);

  // ==========================================
  // TYPE D'ANNONCEUR
  // ==========================================

  readonly kind = computed(() => this.advertiser()?.kind ?? 'unknown');

  readonly name = computed(() => this.advertiser()?.name ?? null);

  readonly labelKey = computed(() => `${this.keys}.${this.kind()}`);

  // ==========================================
  // ICÔNE ASSOCIÉE
  // ==========================================

  readonly icon = computed(() => {
    switch (this.kind()) {
      case 'agency':
        return 'apartment';

      case 'private':
        return 'person';

      default:
        return 'person_outline';
    }
  });
}
