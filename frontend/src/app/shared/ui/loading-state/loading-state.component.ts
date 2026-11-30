import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-loading-state',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './loading-state.component.html',
  styleUrl: './loading-state.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoadingStateComponent {
  readonly labelKey = input('ui.loadingState.label');

  readonly labelParams = input<Record<string, string | number>>({});

  readonly compact = input(false);
  readonly showLabel = input(true);
}
