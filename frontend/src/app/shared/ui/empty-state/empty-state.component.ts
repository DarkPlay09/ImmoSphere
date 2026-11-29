import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyStateComponent {
  readonly titleKey = input('ui.emptyState.title');

  readonly descriptionKey = input<string | null>('ui.emptyState.description');

  readonly titleParams = input<Record<string, string | number>>({});

  readonly descriptionParams = input<Record<string, string | number>>({});

  readonly iconSrc = input<string | null>(null);
  readonly showIcon = input(true);
  readonly compact = input(false);
}
