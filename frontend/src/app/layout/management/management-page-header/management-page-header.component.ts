import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import type { ManagementBreadcrumb } from '../models/management-breadcrumb.model';

@Component({
  selector: 'app-management-page-header',

  standalone: true,

  imports: [RouterLink, TranslatePipe],

  templateUrl: './management-page-header.component.html',
  styleUrl: './management-page-header.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementPageHeaderComponent {
  // ==========================================
  // INFORMATIONS DE LA PAGE
  // ==========================================

  readonly titleKey = input.required<string>();

  readonly descriptionKey = input<string | null>(null);

  readonly descriptionParams = input<Record<string, string | number>>({});

  // ==========================================
  // NAVIGATION
  // ==========================================

  readonly breadcrumbs = input<readonly ManagementBreadcrumb[]>([]);
}
