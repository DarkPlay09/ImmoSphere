import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencyAddAgentDialogComponent } from '../../components/agency-add-agent-dialog/agency-add-agent-dialog.component';
import { AgencyMemberPreviewDialogComponent } from '../../components/agency-member-preview-dialog/agency-member-preview-dialog.component';
import { AgencyPromoteManagerDialogComponent } from '../../components/agency-promote-manager-dialog/agency-promote-manager-dialog.component';
import { AgencyTeamRowComponent } from '../../components/agency-team-row/agency-team-row.component';
import { AgencyTeamToolbarComponent } from '../../components/agency-team-toolbar/agency-team-toolbar.component';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyTeamMembershipService } from '../../data-access/agency-team-membership.service';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import { AgencyTeamFilters, AgencyTeamMember, AgencyTeamRole } from '../../models/agency-team.model';
import {
  demoteErrorKey,
  isCurrentUser,
  listingsToReassignCount,
  reassignmentMessageKey,
  removeErrorKey,
} from './agency-team-membership-view';
import { emptyStateKeys, loadErrorKey, memberFullName } from './agency-team-view';

/** Délai après la dernière frappe avant d'interroger l'API. */
export const TEAM_SEARCH_DEBOUNCE_MS = 300;

type TeamResult = { members: AgencyTeamMember[] } | { errorKey: string };

/** Message annoncé aux lecteurs d'écran après un ajout, un retrait ou une promotion. */
interface TeamAnnouncement {
  key: string;
  params: Record<string, string>;
}

/**
 * Équipe de l'agence (UC26, US 26.2) : agents de l'agence du gestionnaire, recherche et filtre de rôle
 * traités par l'API. « Ajouter un agent », « Retirer de l'équipe » et « Définir comme gestionnaire » (UC27)
 * modifient l'équipe puis rechargent la liste.
 */
@Component({
  selector: 'app-agency-team-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    ConfirmDialogComponent,
    AgencyAddAgentDialogComponent,
    AgencyMemberPreviewDialogComponent,
    AgencyPromoteManagerDialogComponent,
    AgencyTeamRowComponent,
    AgencyTeamToolbarComponent,
  ],
  templateUrl: './agency-team-page.component.html',
  styleUrl: './agency-team-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyTeamPageComponent {
  private readonly api = inject(AgencyTeamService);
  private readonly profileStore = inject(AgencyProfileStore);
  private readonly membership = inject(AgencyTeamMembershipService);
  private readonly session = inject(AuthSessionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly agencyName = computed(() => this.profileStore.profile()?.name ?? '');
  readonly agencyServices = computed(() => this.profileStore.profile()?.services ?? []);

  /** Texte saisi, affiché tout de suite ; le filtre envoyé à l'API suit après le délai. */
  readonly queryText = signal('');
  readonly filters = signal<AgencyTeamFilters>({ query: '', role: null });
  readonly loading = signal(true);
  readonly members = signal<AgencyTeamMember[]>([]);
  readonly errorKey = signal<string | null>(null);
  readonly emptyKeys = computed(() => emptyStateKeys(this.filters()));

  readonly addDialogOpen = signal(false);
  readonly memberToPreview = signal<AgencyTeamMember | null>(null);
  readonly memberToRemove = signal<AgencyTeamMember | null>(null);
  readonly removing = signal(false);
  readonly removeErrorKey = signal<string | null>(null);
  readonly memberToPromote = signal<AgencyTeamMember | null>(null);
  readonly memberToDemote = signal<AgencyTeamMember | null>(null);
  readonly demoting = signal(false);
  readonly demoteErrorKey = signal<string | null>(null);
  readonly announcement = signal<TeamAnnouncement | null>(null);
  readonly removalParams = computed(() => {
    const member = this.memberToRemove();
    return { name: member ? memberFullName(member) : '', agency: this.agencyName() };
  });
  readonly demotionParams = computed(() => {
    const member = this.memberToDemote();
    return { name: member ? memberFullName(member) : '', agency: this.agencyName() };
  });
  readonly listingsToReassign = computed(() => listingsToReassignCount(this.memberToRemove()));
  readonly reassignmentKey = computed(() => reassignmentMessageKey(this.listingsToReassign()));
  readonly removalBlocked = computed(() => this.listingsToReassign() > 0);

  private readonly addButton = viewChild.required<ElementRef<HTMLButtonElement>>('addButton');

  private readonly typedQueries = new Subject<string>();
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({ filters: this.filters(), attempt: this.attempt() }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(TEAM_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.filters.update((filters) => ({ ...filters, query: query.trim() })));

    // switchMap : une recherche plus récente annule la requête précédente.
    toObservable(this.request)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(({ filters }) => this.load(filters)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showResult(result));
  }

  onQueryChange(query: string): void {
    this.queryText.set(query);
    this.typedQueries.next(query);
  }

  onRoleChange(role: AgencyTeamRole | null): void {
    this.filters.update((filters) => ({ ...filters, role }));
  }

  retry(): void {
    this.attempt.update((attempt) => attempt + 1);
  }

  isRemovable(member: AgencyTeamMember): boolean {
    return !isCurrentUser(member, this.session.user()?.email);
  }

  /** Vrai uniquement pour un autre gestionnaire de la même agence, vu par un gestionnaire (N4 / D1). */
  isDemotable(member: AgencyTeamMember): boolean {
    const currentRole = this.session.user()?.role;
    if (currentRole && currentRole !== 'Agent gestionnaire') {
      return false;
    }
    return member.role === 'AGENT_GESTIONNAIRE' && this.isRemovable(member);
  }

  openPreview(member: AgencyTeamMember): void {
    this.memberToPreview.set(member);
  }

  closePreview(): void {
    this.memberToPreview.set(null);
  }

  openAddDialog(): void {
    this.announcement.set(null);
    this.addDialogOpen.set(true);
  }

  closeAddDialog(): void {
    this.addDialogOpen.set(false);
    // La fenêtre est détruite (et non refermée) : le focus est rendu explicitement au bouton d'origine.
    this.addButton().nativeElement.focus();
  }

  onAgentAdded(member: AgencyTeamMember): void {
    this.closeAddDialog();
    this.announce('agencyManagement.addAgent.success', member);
    this.retry();
  }

  askRemoval(member: AgencyTeamMember): void {
    this.announcement.set(null);
    this.removeErrorKey.set(null);
    this.memberToRemove.set(member);
  }

  cancelRemoval(): void {
    this.memberToRemove.set(null);
  }

  confirmRemoval(): void {
    const member = this.memberToRemove();
    if (member === null || this.removalBlocked()) {
      return;
    }

    this.removing.set(true);
    this.removeErrorKey.set(null);
    this.membership
      .removeAgent(member.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.removing.set(false);
          this.memberToRemove.set(null);
          this.announce('agencyManagement.removeAgent.success', member);
          this.retry();
        },
        error: (error: unknown) => {
          this.removing.set(false);
          this.removeErrorKey.set(removeErrorKey(error));
        },
      });
  }

  askPromotion(member: AgencyTeamMember): void {
    this.announcement.set(null);
    this.memberToPromote.set(member);
  }

  cancelPromotion(): void {
    this.memberToPromote.set(null);
  }

  onManagerPromoted(member: AgencyTeamMember): void {
    this.memberToPromote.set(null);
    this.announce('agencyManagement.promoteManager.success', member);
    this.retry();
  }

  askDemotion(member: AgencyTeamMember): void {
    this.announcement.set(null);
    this.demoteErrorKey.set(null);
    this.memberToDemote.set(member);
  }

  cancelDemotion(): void {
    this.memberToDemote.set(null);
  }

  confirmDemotion(): void {
    const member = this.memberToDemote();
    if (member === null || this.demoting()) {
      return;
    }

    this.demoting.set(true);
    this.demoteErrorKey.set(null);
    this.membership
      .demoteManager(member.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.demoting.set(false);
          this.memberToDemote.set(null);
          this.announce('agencyManagement.demoteManager.success', member);
          this.retry();
        },
        error: (error: unknown) => {
          this.demoting.set(false);
          this.demoteErrorKey.set(demoteErrorKey(error));
        },
      });
  }

  private announce(key: string, member: AgencyTeamMember): void {
    this.announcement.set({ key, params: { name: memberFullName(member) } });
  }

  private load(filters: AgencyTeamFilters): Observable<TeamResult> {
    return this.api.getTeam(filters).pipe(
      map((members): TeamResult => ({ members })),
      catchError((error: unknown) => of<TeamResult>({ errorKey: loadErrorKey(error) })),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: TeamResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.members.set([]);
    } else {
      this.members.set(result.members);
    }
  }
}
