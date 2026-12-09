import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, concat, debounceTime, map, of, switchMap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AdminApiService } from '../../data-access/admin-api.service';
import type { AdminAccount, AdminCandidate } from '../../models/admin.model';
import {
  adminFullName,
  adminInitials,
  candidateRoleKey,
  grantAdminErrorKey,
  ineligibilityLabelKey,
} from '../../pages/admin-administrators/admin-administrators-view';

export const ADMIN_CANDIDATE_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_CANDIDATE_MIN_CHARS = 2;

type SearchState =
  | { kind: 'idle' }
  | { kind: 'loading' }
  | { kind: 'results'; items: readonly AdminCandidate[] }
  | { kind: 'error'; messageKey: string };

/**
 * Fenêtre « Ajouter un administrateur » (UC35, US 35.2) :
 * recherche un utilisateur par nom ou e-mail, affiche son éligibilité (règle 5a),
 * puis demande une confirmation explicite avant d'attribuer le rôle.
 */
@Component({
  selector: 'app-admin-add-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, AvatarComponent, LoadingStateComponent, ModalComponent],
  templateUrl: './admin-add-dialog.component.html',
  styleUrl: './admin-add-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminAddDialogComponent {
  private readonly api = inject(AdminApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly closed = output<void>();
  readonly added = output<AdminAccount>();

  readonly query = signal('');
  readonly search = signal<SearchState>({ kind: 'idle' });
  readonly selected = signal<AdminCandidate | null>(null);
  readonly confirming = signal(false);
  readonly submitting = signal(false);
  readonly submitErrorKey = signal<string | null>(null);

  readonly results = computed(() => {
    const state = this.search();
    return state.kind === 'results' ? state.items : [];
  });

  readonly selectedName = computed(() => {
    const candidate = this.selected();
    return candidate ? adminFullName(candidate) : '';
  });

  readonly canProceedToConfirm = computed(() => this.selected() !== null && !this.submitting());

  private readonly typedQueries = new Subject<string>();

  constructor() {
    this.typedQueries
      .pipe(
        debounceTime(ADMIN_CANDIDATE_SEARCH_DEBOUNCE_MS),
        switchMap((text) => this.runSearch(text)),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this.search.set(state));
  }

  onQueryInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.query.set(value);
    this.selected.set(null);
    this.confirming.set(false);
    this.submitErrorKey.set(null);
    this.typedQueries.next(value);
  }

  selectCandidate(candidate: AdminCandidate): void {
    if (!candidate.estEligible || this.submitting()) {
      return;
    }
    this.selected.set(candidate);
    this.confirming.set(false);
    this.submitErrorKey.set(null);
  }

  askConfirmation(): void {
    if (!this.canProceedToConfirm()) {
      return;
    }
    this.submitErrorKey.set(null);
    this.confirming.set(true);
  }

  backToSelection(): void {
    if (this.submitting()) {
      return;
    }
    this.confirming.set(false);
    this.submitErrorKey.set(null);
  }

  confirmGrant(): void {
    const candidate = this.selected();
    if (!candidate || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.submitErrorKey.set(null);
    this.api
      .grantAdministrator(candidate.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (account) => this.added.emit(account),
        error: (error: unknown) => {
          this.submitting.set(false);
          this.submitErrorKey.set(grantAdminErrorKey(error));
        },
      });
  }

  close(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  fullName(candidate: AdminCandidate): string {
    return adminFullName(candidate);
  }

  initials(candidate: AdminCandidate): string {
    return adminInitials(candidate);
  }

  roleKey(candidate: AdminCandidate): string {
    return candidateRoleKey(candidate);
  }

  ineligibilityKey(candidate: AdminCandidate): string | null {
    return ineligibilityLabelKey(candidate.raisonIneligibilite);
  }

  private runSearch(raw: string): Observable<SearchState> {
    const trimmed = raw.trim();
    if (trimmed.length < ADMIN_CANDIDATE_MIN_CHARS) {
      return of<SearchState>({ kind: 'idle' });
    }

    return concat(
      of<SearchState>({ kind: 'loading' }),
      this.api.searchCandidates(trimmed).pipe(
        map((items): SearchState => ({ kind: 'results', items })),
        catchError(() => of<SearchState>({ kind: 'error', messageKey: 'admin.errors.loadFailed' })),
      ),
    );
  }
}
