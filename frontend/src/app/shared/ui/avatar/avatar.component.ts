import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';

import { getProfileInitials } from '../../utils/profile-initials';

export type AvatarSize = 'sm' | 'md' | 'lg' | 'xl';

export type AvatarShape = 'circle' | 'square';

@Component({
  selector: 'app-avatar',

  standalone: true,

  templateUrl: './avatar.component.html',
  styleUrl: './avatar.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,

  host: {
    '[attr.data-size]': 'size()',

    '[class.is-square]': "shape() === 'square'",

    '[attr.aria-hidden]': "decorative() ? 'true' : null",

    '[attr.role]': "decorative() ? null : 'img'",

    '[attr.aria-label]': 'decorative() ? null : name()',
  },
})
export class AvatarComponent {
  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly name = input.required<string>();

  readonly imageSrc = input<string | null>(null);

  readonly size = input<AvatarSize>('md');

  readonly shape = input<AvatarShape>('circle');

  readonly decorative = input(true);

  /** Initiales imposées (monogramme d'une agence, ou '' pour un avatar sans texte) ; sinon tirées du nom. */
  readonly initials = input<string | null>(null);

  // ==========================================
  // INITIALES
  // ==========================================

  readonly displayedInitials = computed(() => this.initials() ?? getProfileInitials(this.name()));

  // ==========================================
  // IMAGE DU PROFIL
  // ==========================================

  private readonly normalizedImageSrc = computed(() => this.imageSrc()?.trim() || null);

  private readonly imageFailed = linkedSignal({
    source: this.normalizedImageSrc,

    computation: () => false,
  });

  readonly avatarImage = computed(() => (this.imageFailed() ? null : this.normalizedImageSrc()));

  // ==========================================
  // ERREUR DE CHARGEMENT
  // ==========================================

  onImageError(src: string): void {
    if (src === this.normalizedImageSrc()) {
      this.imageFailed.set(true);
    }
  }
}
