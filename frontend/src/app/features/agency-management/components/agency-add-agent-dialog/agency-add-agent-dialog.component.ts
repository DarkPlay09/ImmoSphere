import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, concat, debounceTime, map, merge, of, switchMap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamMember } from '../../models/agency-team.model';
import { AgencyAddAgentNoteComponent } from '../agency-add-agent-note/agency-add-agent-note.component';
import { AgencyAgentEmailFieldComponent } from '../agency-agent-email-field/agency-agent-email-field.component';
import { AgencyCandidateCardComponent } from '../agency-candidate-card/agency-candidate-card.component';
import {
  CandidateSearchState,
  addErrorKey,
  canBeAdded,
  searchFailureState,
  stateBeforeSearch,
} from './agency-add-agent-view';

/** Délai après la dernière frappe avant de chercher l'adresse. */
export const CANDIDATE_SEARCH_DEBOUNCE_MS = 400;

/**
 * Fenêtre « Ajouter un agent » (UC27, maquette 336:4532, mobile 392:9191) : recherche d'un professionnel existant
 * par son adresse e-mail exacte, sélection, puis rattachement à l'agence. Le parent la crée à l'ouverture
 * et la détruit à la fermeture : chaque ouverture repart d'un formulaire vide.
 */
@Component({
  selector: 'app-agency-add-agent-dialog',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    LoadingStateComponent,
    ModalComponent,
    AgencyAddAgentNoteComponent,
    AgencyAgentEmailFieldComponent,
    AgencyCandidateCardComponent,
  ],
  templateUrl: './agency-add-agent-dialog.component.html',
  styleUrl: './agency-add-agent-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAddAgentDialogComponent {
  private readonly api = inject(AgencyTeamMembershipService);
  private readonly destroyRef = inject(DestroyRef);

  readonly agencyName = input.required<string>();
  readonly closed = output<void>();
  readonly added = output<AgencyTeamMember>();

  readonly email = signal('');
  readonly search = signal<CandidateSearchState>({ kind: 'idle' });
  readonly selected = signal(false);
  readonly submitting = signal(false);
  readonly submitErrorKey = signal<string | null>(null);

  readonly candidate = computed(() => {
    const state = this.search();
    return state.kind === 'found' ? state.candidate : null;
  });
  readonly searchErrorKey = computed(() => {
    const state = this.search();
    return state.kind === 'error' ? state.messageKey : null;
  });
  readonly canAdd = computed(() => {
    const candidate = this.candidate();
    return candidate !== null && canBeAdded(candidate);
  });
  readonly canSubmit = computed(() => this.canAdd() && this.selected() && !this.submitting());

  private readonly typedEmails = new Subject<string>();
  private readonly retries = new Subject<void>();

  constructor() {
    // switchMap : une adresse plus récente annule la recherche précédente.
    merge(
      this.typedEmails.pipe(debounceTime(CANDIDATE_SEARCH_DEBOUNCE_MS)),
      this.retries.pipe(map(() => this.email())),
    )
      .pipe(
        switchMap((text) => this.searchFor(text)),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this.showSearch(state));
  }

  onEmailChange(text: string): void {
    this.email.set(text);
    this.submitErrorKey.set(null);
    // Le résultat affiché ne correspond plus à la saisie : il disparaît jusqu'à la nouvelle recherche.
    this.showSearch({ kind: 'idle' });
    this.typedEmails.next(text);
  }

  onSelectedChange(selected: boolean): void {
    this.selected.set(selected);
  }

  retry(): void {
    this.retries.next();
  }

  submit(): void {
    const candidate = this.candidate();
    if (!this.canSubmit() || candidate === null) {
      return;
    }

    this.submitting.set(true);
    this.submitErrorKey.set(null);
    this.api
      .addAgent(candidate.email)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (member) => this.added.emit(member),
        error: (error: unknown) => this.showSubmitError(error),
      });
  }

  close(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  private searchFor(text: string): Observable<CandidateSearchState> {
    const before = stateBeforeSearch(text);
    if (before.kind !== 'loading') {
      return of(before);
    }

    return concat(
      of(before),
      this.api.findCandidate(text.trim()).pipe(
        map((candidate): CandidateSearchState => ({ kind: 'found', candidate })),
        catchError((error: unknown) => of(searchFailureState(error))),
      ),
    );
  }

  private showSearch(state: CandidateSearchState): void {
    this.search.set(state);
    // Le seul résultat possible est présélectionné, comme sur la maquette, s'il peut être ajouté.
    this.selected.set(state.kind === 'found' && canBeAdded(state.candidate));
  }

  private showSubmitError(error: unknown): void {
    this.submitting.set(false);
    this.submitErrorKey.set(addErrorKey(error));
    // Un 409 signifie que la situation a changé (par exemple un autre gestionnaire a été plus rapide) : on relit.
    this.retry();
  }
}
