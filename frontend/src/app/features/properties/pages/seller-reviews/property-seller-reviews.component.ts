import { ChangeDetectionStrategy, Component, effect, inject, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';

import { AvisListComponent } from '../../../../shared/avis/components/avis-list/avis-list.component';
import { PublicAvisReportHostComponent } from '../../../../shared/avis/components/avis-report-dialog/public-avis-report-host.component';
import { AvisSummaryComponent } from '../../../../shared/avis/components/avis-summary/avis-summary.component';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';

/**
 * Page « tous les avis » du vendeur d'un bien (UC9) : note moyenne, répartition et liste paginée
 * avec « Voir plus d'avis ». Accessible sans connexion depuis « Voir les x avis » de la page du bien.
 */
@Component({
  selector: 'app-property-seller-reviews',
  standalone: true,
  imports: [AvisListComponent, AvisSummaryComponent, PublicAvisReportHostComponent, RouterLink, TranslatePipe],
  providers: [AvisBienStore],
  templateUrl: './property-seller-reviews.component.html',
  styleUrl: './property-seller-reviews.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertySellerReviewsComponent {
  private readonly route = inject(ActivatedRoute);

  readonly store = inject(AvisBienStore);

  /** Identifiant du bien lu dans l'URL (`/properties/:id/avis`). */
  readonly propertyId = toSignal(this.route.paramMap.pipe(map((params) => Number(params.get('id')))), {
    initialValue: Number.NaN,
  });

  constructor() {
    // Un identifiant invalide est envoyé tel quel : l'API répond 404 et la page affiche l'erreur avec « Réessayer ».
    effect(() => {
      const propertyId = this.propertyId();
      untracked(() => this.store.load(propertyId));
    });
  }
}
