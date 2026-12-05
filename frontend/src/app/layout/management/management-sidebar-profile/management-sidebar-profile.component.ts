import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../shared/ui/avatar/avatar.component';

import type { AvatarShape } from '../../../shared/ui/avatar/avatar.component';

@Component({
  selector: 'app-management-sidebar-profile',

  standalone: true,

  imports: [TranslatePipe, AvatarComponent],

  templateUrl: './management-sidebar-profile.component.html',
  styleUrl: './management-sidebar-profile.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementSidebarProfileComponent {
  // ==========================================
  // IDENTITÉ
  // ==========================================

  readonly name = input.required<string>();

  readonly roleKey = input.required<string>();

  readonly subtitleKey = input<string | null>(null);

  // ==========================================
  // AVATAR
  // ==========================================

  readonly imageSrc = input<string | null>(null);

  readonly avatarShape = input<AvatarShape>('circle');

  /** Initiales imposées ('' : avatar sans texte) ; par défaut, celles du nom. */
  readonly avatarInitials = input<string | null>(null);

  // ==========================================
  // VÉRIFICATION
  // ==========================================

  readonly verified = input(false);
}
