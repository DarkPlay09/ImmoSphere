import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AvisRatingBadgeComponent } from '../../../../shared/avis/components/avis-rating-badge/avis-rating-badge.component';
import { AvisSummary } from '../../../../shared/avis/models/avis.model';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { Agence } from '../../models/agence.model';
import { AgenceMailtoPipe } from '../../pipes/agence-mailto.pipe';
import { resolveAgenceTagKey } from '../../utils/agence-labels';
import { AgenceContactComponent } from '../agence-contact/agence-contact.component';

/** En-tête du profil : logo, badges, nom, localisation, tags, note et coordonnées. */
@Component({
  selector: 'app-agence-header',
  standalone: true,
  imports: [AgenceContactComponent, AgenceMailtoPipe, AvisRatingBadgeComponent, TranslatePipe],
  templateUrl: './agence-header.component.html',
  styleUrl: './agence-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceHeaderComponent {
  readonly agence = input.required<Agence>();

  /** Résumé des avis (UC9) : la note n'est affichée qu'une fois les avis chargés. */
  readonly reviewSummary = input<AvisSummary | null>(null);

  readonly initial = computed(() => this.agence().name.charAt(0).toUpperCase());

  readonly logoSrc = computed(() => resolveApiImageUrl(this.agence().logoUrl ?? null));

  readonly hasBadges = computed(() => {
    const { ipiNumber, federiaMember, bce, foundedYear, legalForm } = this.agence();
    return Boolean(ipiNumber || federiaMember || bce || foundedYear || legalForm);
  });

  readonly tags = computed(() =>
    this.agence().tags.map((fallback) => ({ key: resolveAgenceTagKey(fallback), fallback })),
  );

  /** Favori local, comme sur la carte d'un bien : non persisté tant que les favoris ne sont pas branchés. */
  readonly isFavorite = signal(false);

  toggleFavorite(): void {
    this.isFavorite.update((value) => !value);
  }
}
