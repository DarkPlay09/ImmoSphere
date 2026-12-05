import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { Avis } from '../../models/avis.model';
import { authorInitials, formatReviewDate } from '../../utils/avis-format';
import { AvisStarsComponent } from '../avis-stars/avis-stars.component';

/**
 * Un avis : auteur, mois de publication, note, commentaire et bouton « Signaler » (US 9.3).
 */
@Component({
  selector: 'app-avis-card',
  standalone: true,
  imports: [AvisStarsComponent, TranslatePipe],
  templateUrl: './avis-card.component.html',
  styleUrl: './avis-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisCardComponent {
  private readonly translate = inject(TranslateService);

  readonly avis = input.required<Avis>();
  readonly reportRequested = output<Avis>();

  /** Préfixe des identifiants HTML de la carte, unique grâce à l'identifiant de l'avis. */
  readonly idPrefix = computed(() => `avis-card-${this.avis().id}`);

  readonly initials = computed(() => authorInitials(this.avis().authorName));

  readonly date = computed(() => formatReviewDate(this.avis().publishedAt, this.translate.currentLang()));

  readonly isReported = computed(() => this.avis().reportedByCurrentUser === true);

  requestReport(): void {
    if (!this.isReported()) {
      this.reportRequested.emit(this.avis());
    }
  }
}
