import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';

import { toObservable, toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { distinctUntilChanged, map, of, switchMap } from 'rxjs';

import { SelectComponent, type SelectOption } from '../select/select.component';

import type { FilterToolbarChange, FilterToolbarSelect } from './filter-toolbar.model';

// ==========================================
// CONFIGURATION DESTINÉE AU TEMPLATE
// ==========================================

interface FilterToolbarControl extends FilterToolbarSelect {
  translatedOptions: readonly SelectOption<string>[];

  selectedLabel: string | null;
}

@Component({
  selector: 'app-filter-toolbar',
  standalone: true,

  imports: [TranslatePipe, SelectComponent],

  templateUrl: './filter-toolbar.component.html',
  styleUrl: './filter-toolbar.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilterToolbarComponent {
  private readonly translate = inject(TranslateService);

  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly filters = input<readonly FilterToolbarSelect[]>([]);

  readonly sort = input<FilterToolbarSelect | null>(null);

  readonly showReset = input(false);

  readonly resetDisabled = input(false);

  readonly divided = input(true);

  readonly labelKey = input('ui.filterToolbar.label');

  // ==========================================
  // ÉVÉNEMENTS
  // ==========================================

  readonly filterChange = output<FilterToolbarChange>();

  readonly sortChange = output<string>();

  readonly resetRequested = output<void>();

  // ==========================================
  // CLÉS DE TRADUCTION DES OPTIONS
  // ==========================================

  private readonly optionKeys = computed(() => {
    const sort = this.sort();

    const controls = sort ? [...this.filters(), sort] : this.filters();

    return [
      ...new Set(controls.flatMap((control) => control.options.map((option) => option.labelKey))),
    ].sort();
  });

  // ==========================================
  // TRADUCTIONS RÉACTIVES
  // ==========================================

  private readonly optionTranslations = toSignal(
    toObservable(this.optionKeys).pipe(
      distinctUntilChanged(
        (previous, current) =>
          previous.length === current.length &&
          previous.every((key, index) => key === current[index]),
      ),

      switchMap((keys) => {
        if (keys.length === 0) {
          return of<Record<string, string>>({});
        }

        return this.translate
          .stream(keys)
          .pipe(map((translations) => translations as Record<string, string>));
      }),
    ),

    {
      initialValue: {} as Record<string, string>,
    },
  );

  // ==========================================
  // CONTRÔLES DESTINÉS AU TEMPLATE
  // ==========================================

  readonly filterControls = computed(() =>
    this.filters().map((filter) => this.createControl(filter)),
  );

  readonly sortControl = computed(() => {
    const sort = this.sort();

    return sort ? this.createControl(sort) : null;
  });

  readonly hasSecondaryRow = computed(
    () => this.filters().length > 0 || this.sort() !== null || this.showReset(),
  );

  // ==========================================
  // TRANSFORMATION DES OPTIONS
  // ==========================================

  private createControl(control: FilterToolbarSelect): FilterToolbarControl {
    const translations = this.optionTranslations();

    const translatedOptions = control.options.map((option) => ({
      value: option.value,

      label: translations[option.labelKey] ?? option.labelKey,
    }));

    const selectedOption = translatedOptions.find((option) => option.value === control.value);

    return {
      ...control,

      translatedOptions,

      selectedLabel: selectedOption?.label ?? null,
    };
  }

  // ==========================================
  // MODIFICATION D'UN FILTRE
  // ==========================================

  selectFilter(id: string, value: string): void {
    const filter = this.filters().find((item) => item.id === id);

    if (
      !filter ||
      filter.value === value ||
      !filter.options.some((option) => option.value === value)
    ) {
      return;
    }

    this.filterChange.emit({
      id,
      value,
    });
  }

  // ==========================================
  // MODIFICATION DU TRI
  // ==========================================

  selectSort(value: string): void {
    const sort = this.sort();

    if (!sort || sort.value === value || !sort.options.some((option) => option.value === value)) {
      return;
    }

    this.sortChange.emit(value);
  }

  // ==========================================
  // RÉINITIALISATION
  // ==========================================

  requestReset(): void {
    if (!this.showReset() || this.resetDisabled()) {
      return;
    }

    this.resetRequested.emit();
  }
}
