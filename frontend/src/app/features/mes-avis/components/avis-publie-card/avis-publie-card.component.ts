import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { AvisStarsComponent } from '../../../../shared/avis/components/avis-stars/avis-stars.component';
import { MAX_RATING } from '../../../../shared/avis/utils/avis-rating';
import { AchatAvecAvis } from '../../models/achat-avis.model';
import { formatLongDate } from '../../utils/mes-avis.utils';

/** Vignette d'un bien acheté avec l'avis publié (note et message) et la poubelle pour le supprimer (US 13.2). */
@Component({
  selector: 'app-avis-publie-card',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvisStarsComponent],
  templateUrl: './avis-publie-card.component.html',
  styleUrl: './avis-publie-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisPublieCardComponent {
  private readonly translate = inject(TranslateService);

  readonly achat = input.required<AchatAvecAvis>();
  readonly pending = input(false);
  readonly errorKey = input<string | null>(null);

  readonly delete = output<void>();

  readonly maxRating = MAX_RATING;
  readonly publishedOn = computed(() => formatLongDate(this.achat().review.publishedAt, this.translate.currentLang()));

  requestDelete(): void {
    if (!this.pending()) {
      this.delete.emit();
    }
  }
}
