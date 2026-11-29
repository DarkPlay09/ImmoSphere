import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';
import type { UiTone } from '../ui-tone.model';

@Component({
  selector: 'app-alert',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './alert.component.html',
  styleUrl: './alert.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertComponent {
  readonly titleKey = input.required<string>();
  readonly messageKey = input<string | null>(null);

  readonly titleParams = input<Record<string, string | number>>({});

  readonly messageParams = input<Record<string, string | number>>({});

  readonly tone = input<UiTone>('primary');
  readonly showIcon = input(true);
  readonly dismissible = input(false);

  readonly dismissed = output<void>();

  dismiss(): void {
    if (this.dismissible()) {
      this.dismissed.emit();
    }
  }
}
