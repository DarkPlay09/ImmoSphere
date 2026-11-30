import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import type { UiTone } from '../ui-tone.model';

@Component({
  selector: 'app-status-badge',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './status-badge.component.html',
  styleUrl: './status-badge.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StatusBadgeComponent {
  // ==========================================
  // LIBELLÉ
  // ==========================================

  readonly labelKey = input.required<string>();

  readonly labelParams = input<Record<string, string | number>>({});

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly tone = input<UiTone>('neutral');

  readonly size = input<'sm' | 'md'>('sm');

  readonly showDot = input(true);

  readonly iconSrc = input<string | null>(null);
}
