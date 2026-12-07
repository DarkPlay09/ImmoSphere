import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
} from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { SelectComponent } from '../../../../shared/ui/select/select.component';
import { toLocale } from '../../../../shared/utils/format-rating';
import type { CouvertureInternetBienResponseDto } from '../../data-access/property-detail-response.model';

const CONNECTIVITY = 'propertyDetail.connectivity';

@Component({
  selector: 'app-property-connectivity',
  imports: [SelectComponent, TranslatePipe],
  templateUrl: './property-connectivity.component.html',
  styleUrl: './property-connectivity.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyConnectivityComponent {
  private readonly translate = inject(TranslateService);
  private readonly numberFormat = computed(
    () =>
      new Intl.NumberFormat(toLocale(this.translate.currentLang()), { maximumFractionDigits: 3 }),
  );

  readonly coverage = input<readonly CouvertureInternetBienResponseDto[]>();
  readonly networks = computed(() =>
    (this.coverage() ?? [])
      .filter((network) =>
        [
          network.descendantMinMbps,
          network.descendantMaxMbps,
          network.montantMinMbps,
          network.montantMaxMbps,
        ].some((bound) => Number.isFinite(bound)),
      )
      .sort((a, b) => (b.descendantMinMbps ?? -1) - (a.descendantMinMbps ?? -1)),
  );
  readonly selectedOperator = linkedSignal(() => this.networks()[0]?.operateur ?? null);
  readonly options = computed(() =>
    this.networks().map(({ operateur }) => ({ value: operateur, label: operateur })),
  );
  readonly selectedNetwork = computed(() =>
    this.networks().find(({ operateur }) => operateur === this.selectedOperator()),
  );

  readonly speeds = computed(() => {
    const network = this.selectedNetwork();
    if (!network) return [];

    return [
      {
        label: `${CONNECTIVITY}.download`,
        arrow: '↓',
        ...this.formatSpeed(network.descendantMinMbps, network.descendantMaxMbps),
      },
      {
        label: `${CONNECTIVITY}.upload`,
        arrow: '↑',
        ...this.formatSpeed(network.montantMinMbps, network.montantMaxMbps),
      },
    ];
  });

  private formatSpeed(min: number | null, max: number | null) {
    const format = this.numberFormat();
    if (min !== null && max !== null && min !== max) {
      return {
        key: `${CONNECTIVITY}.range`,
        params: { min: format.format(min), max: format.format(max) },
      };
    }
    if (min !== null) {
      return {
        key: `${CONNECTIVITY}.${max === null ? 'atLeast' : 'speed'}`,
        params: { value: format.format(min) },
      };
    }
    if (max !== null) {
      return { key: `${CONNECTIVITY}.upTo`, params: { value: format.format(max) } };
    }
    return { key: `${CONNECTIVITY}.unknown`, params: {} };
  }
}
