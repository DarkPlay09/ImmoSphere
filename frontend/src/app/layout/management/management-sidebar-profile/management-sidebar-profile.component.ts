import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { getProfileInitials } from '../../../shared/utils/profile-initials';

@Component({
  selector: 'app-management-sidebar-profile',

  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './management-sidebar-profile.component.html',
  styleUrl: './management-sidebar-profile.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementSidebarProfileComponent {
  // ==========================================
  // IDENTITÉ DU PROFIL
  // ==========================================

  readonly name = input.required<string>();

  readonly roleKey = input.required<string>();

  readonly subtitleKey = input<string | null>(null);

  // ==========================================
  // AVATAR
  // ==========================================

  readonly imageSrc = input<string | null>(null);

  readonly avatarShape = input<'circle' | 'square'>('circle');

  // ==========================================
  // PROFIL VÉRIFIÉ
  // ==========================================

  readonly verified = input(false);

  // ==========================================
  // INITIALES
  // ==========================================

  readonly initials = computed(() => getProfileInitials(this.name()));

  // ==========================================
  // GESTION DES IMAGES
  // ==========================================

  private readonly failedImageSrc = signal<string | null>(null);

  readonly avatarImage = computed(() => {
    const src = this.imageSrc()?.trim();

    if (!src || src === this.failedImageSrc()) {
      return null;
    }

    return src;
  });

  onImageError(src: string): void {
    this.failedImageSrc.set(src);
  }
}
