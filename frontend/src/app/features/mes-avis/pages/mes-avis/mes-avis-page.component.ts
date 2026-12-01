import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  Injector,
  OnInit,
  afterNextRender,
  inject,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { pluralKey } from '../../../../shared/avis/utils/avis-format';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';
import { AchatAEvaluerCardComponent } from '../../components/achat-a-evaluer-card/achat-a-evaluer-card.component';
import { AvisPublieCardComponent } from '../../components/avis-publie-card/avis-publie-card.component';
import { MesAvisStore } from '../../data-access/mes-avis.store';
import { AchatAvis, PublierAvisRequest } from '../../models/achat-avis.model';

/** Icônes des cartes de synthèse, exportées de la maquette. */
const STAT_ICONS = {
  purchased: '/icons/mes-avis/biens-achetes.svg',
  toReview: '/icons/mes-avis/a-evaluer.svg',
  published: '/icons/mes-avis/avis-publies.svg',
} as const;

/**
 * Rubrique « Avis » de l'espace personnel (UC13) : les biens achetés par l'utilisateur connecté,
 * à évaluer (formulaire de publication) ou déjà évalués (avis affiché avec la poubelle).
 */
@Component({
  selector: 'app-mes-avis-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    StatCardComponent,
    AchatAEvaluerCardComponent,
    AvisPublieCardComponent,
  ],
  providers: [MesAvisStore],
  templateUrl: './mes-avis-page.component.html',
  styleUrl: './mes-avis-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MesAvisPageComponent implements OnInit {
  private readonly injector = inject(Injector);
  readonly store = inject(MesAvisStore);

  readonly statIcons = STAT_ICONS;
  readonly pluralKey = pluralKey;

  private readonly toReviewTitle = viewChild<ElementRef<HTMLElement>>('toReviewTitle');
  private readonly publishedTitle = viewChild<ElementRef<HTMLElement>>('publishedTitle');

  ngOnInit(): void {
    this.store.load();
  }

  /** Après publication, le focus va à la section « Mes avis publiés », où l'avis apparaît. */
  onPublish(achat: AchatAvis, request: PublierAvisRequest): void {
    this.store.publier(achat, request, () => this.focusAfterRender(() => this.publishedTitle()));
  }

  /** Après suppression, le focus va à la section « Biens à évaluer », où le bien revient. */
  onDelete(achat: AchatAvis): void {
    this.store.supprimer(achat, () => this.focusAfterRender(() => this.toReviewTitle()));
  }

  private focusAfterRender(target: () => ElementRef<HTMLElement> | undefined): void {
    afterNextRender(() => target()?.nativeElement.focus(), { injector: this.injector });
  }
}
