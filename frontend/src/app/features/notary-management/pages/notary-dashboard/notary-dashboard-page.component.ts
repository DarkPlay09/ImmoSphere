import { ChangeDetectionStrategy, Component } from '@angular/core';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-notary-dashboard-page',

  standalone: true,

  imports: [ManagementPageHeaderComponent, EmptyStateComponent],

  templateUrl: './notary-dashboard-page.component.html',
  styleUrl: './notary-dashboard-page.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryDashboardPageComponent {}
