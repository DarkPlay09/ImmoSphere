import { ChangeDetectionStrategy, Component, computed, input, model, output } from '@angular/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { TranslatePipe } from '@ngx-translate/core';

import { filter, map, of, Subject, switchMap, timer } from 'rxjs';

interface SearchRequest {
  value: string;
  immediate: boolean;
}

@Component({
  selector: 'app-search-input',
  standalone: true,
  imports: [TranslatePipe],

  templateUrl: './search-input.component.html',
  styleUrl: './search-input.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchInputComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly value = model('');

  readonly placeholderKey = input('ui.search.placeholder');

  readonly labelKey = input('ui.search.label');

  readonly debounceMs = input(300);

  readonly disabled = input(false);

  readonly loading = input(false);

  readonly clearable = input(true);

  readonly iconSrc = input<string | null>(null);

  // ==========================================
  // ÉVÉNEMENTS
  // ==========================================

  readonly searchRequested = output<string>();

  private readonly requests = new Subject<SearchRequest>();

  // ==========================================
  // ÉTATS
  // ==========================================

  readonly canClear = computed(
    () => this.clearable() && !this.disabled() && this.value().length > 0,
  );

  private readonly safeDebounce = computed(() => {
    const delay = this.debounceMs();

    return Number.isFinite(delay) ? Math.max(0, delay) : 300;
  });

  // ==========================================
  // INITIALISATION DU DEBOUNCE
  // ==========================================

  constructor() {
    this.requests
      .pipe(
        switchMap(({ value, immediate }) => {
          if (immediate || this.safeDebounce() === 0) {
            return of(value);
          }

          return timer(this.safeDebounce()).pipe(map(() => value));
        }),

        filter((value) => !this.disabled() && value === this.value()),

        takeUntilDestroyed(),
      )
      .subscribe((value) => {
        this.searchRequested.emit(value.trim());
      });
  }

  // ==========================================
  // SAISIE UTILISATEUR
  // ==========================================

  onInput(event: Event): void {
    if ((event as InputEvent).isComposing) {
      return;
    }

    const element = event.target as HTMLInputElement;

    this.updateValue(element.value);
  }

  onCompositionEnd(event: CompositionEvent): void {
    const element = event.target as HTMLInputElement;

    this.updateValue(element.value);
  }

  private updateValue(value: string): void {
    if (this.disabled() || value === this.value()) {
      return;
    }

    this.value.set(value);

    this.requests.next({
      value,
      immediate: value.length === 0,
    });
  }

  // ==========================================
  // RECHERCHE IMMÉDIATE
  // ==========================================

  submitSearch(event: Event): void {
    if (this.disabled() || !(event instanceof KeyboardEvent) || event.isComposing) {
      return;
    }

    event.preventDefault();

    this.requests.next({
      value: this.value(),
      immediate: true,
    });
  }

  // ==========================================
  // EFFACEMENT
  // ==========================================

  clear(inputElement: HTMLInputElement): void {
    if (!this.canClear()) {
      return;
    }

    this.updateValue('');

    inputElement.focus();
  }
}
