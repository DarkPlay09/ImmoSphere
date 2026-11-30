import { ChangeDetectionStrategy, Component } from '@angular/core';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import type { ManagementBreadcrumb } from '../../../../layout/management/models/management-breadcrumb.model';

@Component({
  selector: 'app-my-appointments',
  standalone: true,
  imports: [ManagementPageHeaderComponent, SectionCardComponent],
  templateUrl: './my-appointments.component.html',
  styleUrl: './my-appointments.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyAppointmentsComponent {
  readonly breadcrumbs: readonly ManagementBreadcrumb[] = [
    {
      id: 'account',
      label: 'account.space',
      translate: true,
    },
    {
      id: 'appointments',
      label: 'appointments.title',
      translate: true,
    },
  ];
}
