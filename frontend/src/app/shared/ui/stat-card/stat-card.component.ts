import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

export type StatCardTone = 'primary' | 'neutral' | 'success' | 'warning' | 'danger';

@Component({
  selector: 'app-stat-card',

  standalone: true,

  imports: [RouterLink, TranslatePipe, NgTemplateOutlet],

  host: {
    '[class.is-summary]': 'summary()',
  },

  templateUrl: './stat-card.component.html',
  styleUrl: './stat-card.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatCardComponent {
  // ==========================================
  // STATISTIQUE
  // ==========================================

  readonly labelKey = input.required<string>();

  readonly value = input.required<string | number>();

  // ==========================================
  // ICÔNE
  // ==========================================

  readonly iconSrc = input<string | null>(null);

  readonly iconTone = input<StatCardTone>('primary');

  // ==========================================
  // INFORMATION COMPLÉMENTAIRE
  // ==========================================

  readonly detailKey = input<string | null>(null);

  readonly detailParams = input<Record<string, string | number>>({});

  readonly detailTone = input<StatCardTone>('neutral');

  // ==========================================
  // ACTION
  // ==========================================

  readonly actionLabelKey = input<string | null>(null);

  readonly actionRoute = input<string | null>(null);

  readonly actionRequested = output<void>();

  readonly actionDisabled = input(false);

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly summary = input(false);
}
