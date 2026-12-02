import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { AchatAvis, PublierAvisRequest } from '../../models/achat-avis.model';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { formatLongDate } from '../../utils/mes-avis.utils';
import { AvisVenteFormComponent } from '../avis-vente-form/avis-vente-form.component';

/** Vignette d'un bien acheté sans avis : « Donner mon avis » ouvre le formulaire de publication. */
@Component({
  selector: 'app-achat-a-evaluer-card',
  standalone: true,
  imports: [TranslatePipe, AvisVenteFormComponent],
  templateUrl: './achat-a-evaluer-card.component.html',
  styleUrl: './achat-a-evaluer-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AchatAEvaluerCardComponent {
  private readonly translate = inject(TranslateService);

  readonly achat = input.required<AchatAvis>();
  readonly pending = input(false);
  readonly errorKey = input<string | null>(null);

  readonly publish = output<PublierAvisRequest>();

  readonly formOpen = signal(false);

  /** Passe à vrai si la photo ne se charge pas : le visuel de remplacement prend sa place. */
  readonly imageFailed = signal(false);

  readonly imageSrc = computed(() => resolveApiImageUrl(this.achat().bien.imageUrl));
  readonly purchasedOn = computed(() => formatLongDate(this.achat().purchasedAt, this.translate.currentLang()));
  readonly formId = computed(() => `achat-${this.achat().venteId}-form`);

  toggleForm(): void {
    this.formOpen.update((open) => !open);
  }
}
