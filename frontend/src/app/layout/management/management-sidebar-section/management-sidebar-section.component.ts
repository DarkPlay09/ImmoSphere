import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-management-sidebar-section',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './management-sidebar-section.component.html',
  styleUrl: './management-sidebar-section.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementSidebarSectionComponent {
  readonly titleKey = input.required<string>();
}
