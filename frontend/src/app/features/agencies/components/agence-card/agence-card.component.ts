import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { stripRichTextFormatting } from '../../../../shared/rich-text/rich-text.parser';
import { formatRating } from '../../../../shared/utils/format-rating';
import { Agence } from '../../models/agence.model';
import { AgenceMailtoPipe } from '../../pipes/agence-mailto.pipe';
import { resolveAgenceTagKey } from '../../utils/agence-labels';

@Component({
  selector: 'app-agence-card',
  standalone: true,
  imports: [AgenceMailtoPipe, RouterLink, TranslatePipe],
  templateUrl: './agence-card.component.html',
  styleUrl: './agence-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceCardComponent {
  private readonly translate = inject(TranslateService);

  readonly agence = input.required<Agence>();

  readonly location = computed(() => {
    const { city, district } = this.agence();
    return district ? `${city} · ${district}` : city;
  });

  /**
   * Note et nombre d'avis, calculés en base à partir des avis (même source et même format que la page
   * de l'agence) ; `null` sans avis : la carte affiche alors « aucune note ».
   */
  readonly reviews = computed(() => {
    const { rating, reviewCount } = this.agence();
    if (rating == null || !reviewCount) {
      return null;
    }
    return {
      rating: formatRating(rating, this.translate.currentLang()),
      count: reviewCount,
      countKey: pluralKey('avis.badge.reviews', reviewCount),
    };
  });

  /** Première lettre du nom, affichée dans le placeholder du logo. */
  readonly initial = computed(() => this.agence().name.charAt(0).toUpperCase());

  /** URL complète du logo servi par l'API (ou null si absent). */
  readonly logoSrc = computed(() => resolveApiImageUrl(this.agence().logoUrl ?? null));

  /** Nombre de biens affiché seulement s'il est renseigné et non nul (l'API renvoie 0 sans bien). */
  readonly propertyCount = computed(() => this.agence().propertyCount || null);

  readonly tags = computed(() =>
    this.agence().tags.map((fallback) => ({ key: resolveAgenceTagKey(fallback), fallback })),
  );

  /** Extrait en texte brut sans marqueurs riches (`##`, `**`, `*`) pour la carte d'annuaire. */
  readonly plainDescription = computed(() => stripRichTextFormatting(this.agence().description ?? ''));
}
