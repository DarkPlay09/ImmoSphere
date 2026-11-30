import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

export type SectionCardPadding = 'none' | 'compact' | 'normal';

@Component({
  selector: 'app-section-card',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './section-card.component.html',
  styleUrl: './section-card.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SectionCardComponent {
  // ==========================================
  // INFORMATIONS DE LA SECTION
  // ==========================================

  readonly titleKey = input<string | null>(null);

  readonly descriptionKey = input<string | null>(null);

  readonly titleParams = input<Record<string, string | number>>({});

  readonly descriptionParams = input<Record<string, string | number>>({});

  // ==========================================
  // ICÔNE
  // ==========================================

  readonly iconSrc = input<string | null>(null);

  // ==========================================
  // APPARENCE
  // ==========================================

  readonly padding = input<SectionCardPadding>('normal');

  readonly bordered = input(false);

  readonly divided = input(false);
}
