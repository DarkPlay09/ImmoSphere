import { ChangeDetectionStrategy, Component, input, linkedSignal, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  DEFAULT_NOTARY_SEARCH,
  NOTARY_MAX_SEARCH_LENGTH,
  normalizeSearchText,
} from '../../models/notary-search.model';

import type { PropertySearchOption } from '../../../../shared/properties/models/property-search-options.model';
import type { NotarySearchCriteria } from '../../models/notary-search.model';

@Component({
  selector: 'app-notaries-search-form',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './notaries-search-form.component.html',
  styleUrl: './notaries-search-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotariesSearchFormComponent {
  readonly criteria = input.required<NotarySearchCriteria>();

  readonly priceFilterEnabled = input(false);

  readonly searched = output<NotarySearchCriteria>();

  readonly resetRequested = output<void>();

  readonly provinces = input<readonly PropertySearchOption[]>([]);

  readonly maxSearchLength = NOTARY_MAX_SEARCH_LENGTH;

  readonly draft = linkedSignal<NotarySearchCriteria>(() => ({ ...this.criteria() }));

  updateName(value: string): void {
    this.draft.update((criteria) => ({
      ...criteria,
      name: value,
    }));
  }

  updateCity(value: string): void {
    this.draft.update((criteria) => ({
      ...criteria,
      city: value,
    }));
  }

  updateProvince(value: string): void {
    this.draft.update((criteria) => ({
      ...criteria,
      province: value,
    }));
  }

  updateMaximumPrice(value: string): void {
    const price = value.trim() === '' ? null : Number(value);

    this.draft.update((criteria) => ({
      ...criteria,
      maximumPrice: price !== null && Number.isFinite(price) && price >= 0 ? price : null,
    }));
  }

  submit(event: Event): void {
    event.preventDefault();

    const criteria = this.draft();

    this.searched.emit({
      name: normalizeSearchText(criteria.name),
      city: normalizeSearchText(criteria.city),
      province: criteria.province,
      maximumPrice: this.priceFilterEnabled() ? criteria.maximumPrice : null,
    });
  }

  reset(): void {
    this.draft.set({ ...DEFAULT_NOTARY_SEARCH });
    this.resetRequested.emit();
  }
}
