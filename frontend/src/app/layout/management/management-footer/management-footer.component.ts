import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { MANAGEMENT_FOOTER_LINKS, type ManagementFooterLink } from '../models/management-footer-link.model';

@Component({
  selector: 'app-management-footer',

  standalone: true,

  imports: [RouterLink, TranslatePipe],

  templateUrl: './management-footer.component.html',
  styleUrl: './management-footer.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementFooterComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly year = input(new Date().getFullYear());

  readonly links = input<readonly ManagementFooterLink[]>(MANAGEMENT_FOOTER_LINKS);
}
