import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { getProfileInitials } from '../../../../shared/utils/profile-initials';
import { AgenceTeamMember } from '../../models/agence.model';

export interface PublicTeamMemberCardView {
  readonly id: number;
  readonly fullName: string;
  readonly initials: string;
  readonly photoSrc: string | null;
  readonly phone: string | null;
  readonly phoneHref: string | null;
  readonly roleKey: string;
}

export function buildPhoneHref(phone: string | undefined): string | null {
  const trimmed = phone?.trim();
  if (!trimmed) {
    return null;
  }

  const dialable = trimmed.replace(/[^\d+]/g, '').replace(/(?!^)\+/g, '');
  return dialable ? `tel:${dialable}` : null;
}

/**
 * Section « Équipe de l'agence » sur la fiche publique (UC37, KAN-447).
 * Affiche uniquement photo (ou initiales par défaut), nom et téléphone professionnel, sans e-mail ni lien de profil.
 */
@Component({
  selector: 'app-agence-team',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agence-team.component.html',
  styleUrl: './agence-team.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceTeamComponent {
  readonly agencyName = input.required<string>();
  readonly members = input.required<readonly AgenceTeamMember[]>();

  private readonly failedPhotoIds = signal<ReadonlySet<number>>(new Set());

  readonly cards = computed<PublicTeamMemberCardView[]>(() => {
    const failed = this.failedPhotoIds();
    return this.members().map((member) => {
      const fullName = `${member.firstName} ${member.lastName}`.trim();
      const phone = member.phone?.trim() || null;
      return {
        id: member.id,
        fullName,
        initials: getProfileInitials(fullName),
        photoSrc: failed.has(member.id) ? null : resolveApiImageUrl(member.photoUrl ?? null),
        phone,
        phoneHref: buildPhoneHref(phone ?? undefined),
        roleKey: member.isManager
          ? 'management.roles.agencyManager'
          : 'management.roles.agencyAgent',
      };
    });
  });

  onPhotoError(memberId: number): void {
    this.failedPhotoIds.update((current) => {
      const next = new Set(current);
      next.add(memberId);
      return next;
    });
  }
}
