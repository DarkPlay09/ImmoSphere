import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

export type ActionButtonVariant = 'primary' | 'secondary' | 'ghost' | 'danger';

export type ActionButtonSize = 'sm' | 'md' | 'lg';

@Component({
  selector: 'app-action-button',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './action-button.component.html',
  styleUrl: './action-button.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,

  host: {
    '[class.is-full-width]': 'fullWidth()',
  },
})
export class ActionButtonComponent {
  // ==========================================
  // LIBELLÉ
  // ==========================================

  readonly labelKey = input.required<string>();

  readonly labelParams = input<Record<string, string | number>>({});

  readonly loadingLabelKey = input<string | null>(null);

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly variant = input<ActionButtonVariant>('primary');

  readonly size = input<ActionButtonSize>('md');

  readonly fullWidth = input(false);

  // ==========================================
  // ICÔNE
  // ==========================================

  readonly iconSrc = input<string | null>(null);

  readonly iconPosition = input<'start' | 'end'>('start');

  // ==========================================
  // COMPORTEMENT
  // ==========================================

  readonly type = input<'button' | 'submit' | 'reset'>('button');

  readonly disabled = input(false);

  readonly loading = input(false);

  readonly actionRequested = output<void>();

  // ==========================================
  // ÉTAT DU BOUTON
  // ==========================================

  readonly isDisabled = computed(() => this.disabled() || this.loading());

  readonly displayedLabelKey = computed(() => {
    if (this.loading() && this.loadingLabelKey()) {
      return this.loadingLabelKey()!;
    }

    return this.labelKey();
  });

  // ==========================================
  // ACTION
  // ==========================================

  onClick(): void {
    if (this.isDisabled()) {
      return;
    }

    this.actionRequested.emit();
  }
}
