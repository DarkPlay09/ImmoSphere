import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';

/** Valeur affichée pour une statistique sans donnée (aucun avis noté). */
export const MISSING_STAT = '—';

/** Note sur 5 à une décimale, au format de la langue affichée (« 4,9 » en français) ; `—` sans avis. */
export function formatRating(rating: number | null, language: string): string {
  return rating === null
    ? MISSING_STAT
    : new Intl.NumberFormat(language, {
        minimumFractionDigits: 1,
        maximumFractionDigits: 1,
      }).format(rating);
}

/**
 * Bandeau de la page « Mon profil » (maquette 336:6774) : photo ou initiales, nom, rôle, agence et numéro IPI
 * de l'agence, puis les trois chiffres de l'agent. « Membre depuis » n'est pas affiché : la date de création
 * du compte n'existe pas dans le modèle.
 */
@Component({
  selector: 'app-agency-profile-banner',
  standalone: true,
  imports: [TranslatePipe, AvatarComponent],
  templateUrl: './agency-profile-banner.component.html',
  styleUrl: './agency-profile-banner.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyProfileBannerComponent {
  private readonly translate = inject(TranslateService);

  readonly member = input.required<AgencyMemberProfile>();

  readonly fullName = computed(() => `${this.member().givenName} ${this.member().name}`.trim());
  readonly photoSrc = computed(() => resolveApiImageUrl(this.member().photoUrl));
  readonly roleKey = computed(() =>
    this.member().isManager ? 'management.roles.agencyManager' : 'management.roles.agencyAgent',
  );
  readonly rating = computed(() =>
    formatRating(this.member().stats.averageRating, this.translate.currentLang() ?? 'fr'),
  );
  readonly hasRating = computed(() => this.member().stats.averageRating !== null);
}
