import { ChangeDetectionStrategy, Component, input, model } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

export interface FilterTab {
  id: string;

  labelKey: string;

  count?: number | null;

  disabled?: boolean;
}

@Component({
  selector: 'app-filter-tabs',
  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './filter-tabs.component.html',
  styleUrl: './filter-tabs.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,

  host: {
    '[class.is-full-width]': 'fullWidth()',
  },
})
export class FilterTabsComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly tabs = input.required<readonly FilterTab[]>();

  readonly selected = model<string | null>(null);

  readonly labelKey = input('ui.filterTabs.label');

  readonly disabled = input(false);

  readonly fullWidth = input(false);

  // ==========================================
  // SÉLECTION
  // ==========================================

  select(tab: FilterTab): void {
    if (this.disabled() || tab.disabled || this.selected() === tab.id) {
      return;
    }

    const exists = this.tabs().some((item) => item.id === tab.id);

    if (!exists) {
      return;
    }

    this.selected.set(tab.id);
  }

  // ==========================================
  // COMPTEURS
  // ==========================================

  hasCount(tab: FilterTab): boolean {
    const count = tab.count;

    return typeof count === 'number' && Number.isSafeInteger(count) && count >= 0;
  }

  formatCount(count: number): string {
    return count > 99 ? '99+' : String(count);
  }
}
