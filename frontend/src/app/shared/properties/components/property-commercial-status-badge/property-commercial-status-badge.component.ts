import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { StatusBadgeComponent } from '../../../ui/status-badge/status-badge.component';

import {
  getCommercialStatusLabelKey,
  getCommercialStatusTone,
} from '../../models/commercial-status.model';

import type { CommercialStatus } from '../../models/commercial-status.model';

@Component({
  selector: 'app-property-commercial-status-badge',
  standalone: true,
  imports: [StatusBadgeComponent],
  templateUrl: './property-commercial-status-badge.component.html',
  styleUrl: './property-commercial-status-badge.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyCommercialStatusBadgeComponent {
  readonly status = input<CommercialStatus | null | undefined>(undefined);

  readonly size = input<'sm' | 'md'>('sm');

  readonly labelKey = computed(() => getCommercialStatusLabelKey(this.status()));

  readonly tone = computed(() => getCommercialStatusTone(this.status()));
}
