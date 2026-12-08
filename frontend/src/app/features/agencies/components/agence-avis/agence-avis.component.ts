import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { AvisListComponent } from '../../../../shared/avis/components/avis-list/avis-list.component';
import { PublicAvisReportHostComponent } from '../../../../shared/avis/components/avis-report-dialog/public-avis-report-host.component';
import { AvisSummaryComponent } from '../../../../shared/avis/components/avis-summary/avis-summary.component';
import { AvisAgenceStore } from '../../../../shared/avis/services/avis-agence.store';

/**
 * Section « Avis sur l'agence » (UC9) : résumé de la note et liste paginée des avis des agents.
 * Lit le chargement partagé fourni par la page (`AvisAgenceStore`).
 * « Donner mon avis » et « Votre avis publié » relèvent de l'UC13 et ne sont pas affichés.
 */
@Component({
  selector: 'app-agence-avis',
  standalone: true,
  imports: [AvisListComponent, AvisSummaryComponent, PublicAvisReportHostComponent, TranslatePipe],
  templateUrl: './agence-avis.component.html',
  styleUrl: './agence-avis.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceAvisComponent {
  readonly store = inject(AvisAgenceStore);
}
