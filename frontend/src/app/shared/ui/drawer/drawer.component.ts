import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';
import { ModalComponent } from '../modal/modal.component';
import type { ModalPosition } from '../modal/modal.model';

export type DrawerSide = 'start' | 'end';

@Component({
  selector: 'app-drawer',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: '../modal/modal.component.html',
  styleUrl: '../modal/modal.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DrawerComponent extends ModalComponent {
  readonly side = input<DrawerSide>('end');

  override get panelPosition(): ModalPosition {
    return this.side();
  }
}
