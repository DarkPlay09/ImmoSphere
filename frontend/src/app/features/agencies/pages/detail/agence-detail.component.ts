import { ChangeDetectionStrategy, Component, computed, effect, inject, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, catchError, map, of, startWith, switchMap } from 'rxjs';

import { AvisAgenceStore } from '../../../../shared/avis/services/avis-agence.store';
import { AgenceAboutComponent, hasAgenceAboutContent } from '../../components/agence-about/agence-about.component';
import { AgenceAvailablePropertiesComponent } from '../../components/agence-available-properties/agence-available-properties.component';
import { AgenceAvisComponent } from '../../components/agence-avis/agence-avis.component';
import { AgenceHeaderComponent } from '../../components/agence-header/agence-header.component';
import { AgenceSoldPropertiesComponent } from '../../components/agence-sold-properties/agence-sold-properties.component';
import { AgenceSpecsComponent } from '../../components/agence-specs/agence-specs.component';
import { AgenceTeamComponent } from '../../components/agence-team/agence-team.component';
import { AgencesService } from '../../data-access/agences.service';
import { Agence } from '../../models/agence.model';
import { hasAgenceSpecifications } from '../../utils/agence-labels';

type AgenceDetailState =
  | { status: 'loading' }
  | { status: 'found'; agence: Agence }
  | { status: 'not-found' }
  | { status: 'error' };

@Component({
  selector: 'app-agence-detail',
  standalone: true,
  imports: [
    AgenceAboutComponent,
    AgenceAvailablePropertiesComponent,
    AgenceAvisComponent,
    AgenceHeaderComponent,
    AgenceSoldPropertiesComponent,
    AgenceSpecsComponent,
    AgenceTeamComponent,
    RouterLink,
    TranslatePipe,
  ],
  // Un chargement des avis par page : partagé entre la note d'en-tête et la section « Avis ».
  providers: [AvisAgenceStore],
  templateUrl: './agence-detail.component.html',
  styleUrl: './agence-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly agencesService = inject(AgencesService);
  readonly avisStore = inject(AvisAgenceStore);

  readonly state = toSignal(
    this.route.paramMap.pipe(
      map((params) => Number(params.get('id'))),
      switchMap((id): Observable<AgenceDetailState> => {
        // Identifiant absent, non numérique ou négatif : inutile d'interroger le service.
        if (!Number.isInteger(id) || id <= 0) {
          return of({ status: 'not-found' });
        }

        return this.agencesService.getById(id).pipe(
          map((agence): AgenceDetailState => (agence ? { status: 'found', agence } : { status: 'not-found' })),
          // Erreur réseau, 400, 500… (la 404 AGENCE_NOT_FOUND est déjà convertie en `null` par le service).
          catchError(() => of<AgenceDetailState>({ status: 'error' })),
          startWith<AgenceDetailState>({ status: 'loading' }),
        );
      }),
    ),
    { initialValue: { status: 'loading' } as AgenceDetailState },
  );

  readonly agence = computed(() => {
    const state = this.state();
    return state.status === 'found' ? state.agence : null;
  });

  readonly hasAbout = computed(() => {
    const agence = this.agence();
    return agence ? hasAgenceAboutContent(agence) : false;
  });

  readonly hasSpecs = computed(() => {
    const agence = this.agence();
    return agence ? hasAgenceSpecifications(agence.specifications) : false;
  });

  readonly soldProperties = computed(() => this.agence()?.recentSoldProperties ?? []);

  readonly availableProperties = computed(() => this.agence()?.availableProperties ?? []);

  readonly teamMembers = computed(() => this.agence()?.team ?? []);

  constructor() {
    // Charge les avis dès que l'agence est trouvée, et à nouveau si l'identifiant de la route change.
    effect(() => {
      const agence = this.agence();
      if (agence) {
        untracked(() => this.avisStore.load(agence.id));
      }
    });
  }
}
