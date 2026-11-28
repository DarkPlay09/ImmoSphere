import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import type { Property360View } from '../../models/property-360-view.model';

@Component({
  selector: 'app-property-virtual-tour',
  imports: [TranslatePipe],
  templateUrl: './property-virtual-tour.component.html',
  styleUrl: './property-virtual-tour.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyVirtualTourComponent {
  readonly views = input.required<readonly Property360View[]>();
}
