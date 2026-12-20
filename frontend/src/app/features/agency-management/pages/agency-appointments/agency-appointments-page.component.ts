import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, forkJoin, map, of, switchMap, tap } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AgencyAppointmentDrawerComponent } from '../../components/agency-appointment-drawer/agency-appointment-drawer.component';
import { AgencyAppointmentRequestCardComponent } from '../../components/agency-appointment-request-card/agency-appointment-request-card.component';
import { AgencyAppointmentRowComponent } from '../../components/agency-appointment-row/agency-appointment-row.component';
import { AgencyAppointmentsCalendarComponent } from '../../components/agency-appointments-calendar/agency-appointments-calendar.component';
import { AgencyAppointmentsFiltersComponent } from '../../components/agency-appointments-filters/agency-appointments-filters.component';
import { AgencyAvailabilityDrawerComponent } from '../../components/agency-availability-drawer/agency-availability-drawer.component';
import { AgencyRefuseAppointmentDialogComponent } from '../../components/agency-refuse-appointment-dialog/agency-refuse-appointment-dialog.component';
import {
  AGENCY_APPOINTMENTS_PAGE_SIZE,
  AGENCY_APPOINTMENTS_PENDING_LIMIT,
  AgencyAppointmentsService,
} from '../../data-access/agency-appointments.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import {
  AgencyAppointmentItem,
  AgencyAppointmentPeriod,
  AgencyAppointmentTab,
  AgencyAppointmentsCounts,
  AgencyAppointmentsFilters,
  AgencyAppointmentsOption,
  AgencyAppointmentsPage,
  DEFAULT_AGENCY_APPOINTMENTS_FILTERS,
} from '../../models/agency-appointments.model';
import { pageCount, parsePositiveId } from '../agency-listings/agency-listings-view';
import { memberFullName } from '../agency-team/agency-team-view';
import {
  APPOINTMENT_REQUEST_QUERY_PARAM,
  appointmentRoleCopy,
  canTreatAppointment,
  hasActiveAppointmentFilters,
  loadErrorKey,
  tableSectionTitleKey,
  treatmentErrorKey,
} from './agency-appointments-view';

/** Délai après la dernière frappe avant d'interroger l'API. */
export const APPOINTMENTS_SEARCH_DEBOUNCE_MS = 300;

interface LoadedAppointments {
  pendingItems: AgencyAppointmentItem[];
  tablePage: AgencyAppointmentsPage;
}

type AppointmentsResult = { data: LoadedAppointments } | { errorKey: string };

const NO_COUNTS: AgencyAppointmentsCounts = {
  pending: 0,
  upcoming: 0,
  past: 0,
  cancelled: 0,
  refused: 0,
  upcomingThisWeek: 0,
};

/**
 * Demandes de visite et rendez-vous de l'agence (UC26, US 26.4 et 26.5, maquettes 336:3735 et 392:8403).
 * L'onglet « À traiter » affiche les demandes prioritaires en cartes et les visites confirmées dans le tableau ;
 * les autres onglets filtrent le tableau côté API.
 */
@Component({
  selector: 'app-agency-appointments-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AgencyAppointmentsFiltersComponent,
    AgencyAppointmentRequestCardComponent,
    AgencyAppointmentRowComponent,
    AgencyAppointmentsCalendarComponent,
    AgencyAppointmentDrawerComponent,
    AgencyAvailabilityDrawerComponent,
    AgencyRefuseAppointmentDialogComponent,
  ],
  templateUrl: './agency-appointments-page.component.html',
  styleUrl: './agency-appointments-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAppointmentsPageComponent {
  private readonly api = inject(AgencyAppointmentsService);
  private readonly memberStore = inject(AgencyMemberStore);
  private readonly team = inject(AgencyTeamService);
  private readonly destroyRef = inject(DestroyRef);
  /** Demande à ouvrir au premier chargement (« Traiter la demande » du tableau de bord), lue une seule fois. */
  private requestedAppointmentId = parsePositiveId(
    inject(ActivatedRoute).snapshot.queryParamMap.get(APPOINTMENT_REQUEST_QUERY_PARAM),
  );

  readonly pageSize = AGENCY_APPOINTMENTS_PAGE_SIZE;
  readonly isSimpleAgent = computed(() => this.memberStore.member() !== null && !this.memberStore.isManager());
  readonly showAgentFilter = computed(() => !this.isSimpleAgent());
  readonly copy = computed(() => appointmentRoleCopy(this.isSimpleAgent()));
  readonly agents = toSignal(
    this.showAgentFilter()
      ? this.team.getTeam({ query: '', role: null }).pipe(
          map((members): AgencyAppointmentsOption[] =>
            members.map((member) => ({ id: member.id, label: memberFullName(member) })),
          ),
          catchError(() => of<AgencyAppointmentsOption[]>([])),
        )
      : of<AgencyAppointmentsOption[]>([]),
    { initialValue: [] },
  );

  readonly queryText = signal('');
  readonly filters = signal<AgencyAppointmentsFilters>(DEFAULT_AGENCY_APPOINTMENTS_FILTERS);
  readonly loading = signal(true);
  readonly loaded = signal<LoadedAppointments | null>(null);
  readonly errorKey = signal<string | null>(null);

  readonly selectedAppointment = signal<AgencyAppointmentItem | null>(null);
  readonly actionBusyId = signal<number | null>(null);
  readonly actionSuccessKey = signal<string | null>(null);
  readonly actionErrorKey = signal<string | null>(null);
  /** Demande dont le refus attend la confirmation du gestionnaire (I1). */
  readonly refusalCandidate = signal<AgencyAppointmentItem | null>(null);
  readonly availabilityDrawerOpen = signal(false);
  readonly viewMode = signal<'list' | 'calendar'>('list');

  readonly pendingItems = computed(() => this.loaded()?.pendingItems ?? []);
  readonly tableItems = computed(() => this.loaded()?.tablePage.items ?? []);
  readonly tableTotal = computed(() => this.loaded()?.tablePage.total ?? 0);
  readonly totalPages = computed(() => pageCount(this.tableTotal(), this.pageSize));
  readonly counts = computed(() => this.loaded()?.tablePage.counts ?? NO_COUNTS);
  readonly properties = computed(() => this.loaded()?.tablePage.properties ?? []);
  readonly showPrioritySection = computed(() => this.filters().tab === 'A_TRAITER');
  readonly showWeekBadge = computed(() => this.filters().tab === 'A_TRAITER' || this.filters().tab === 'A_VENIR');
  readonly tableTitleKey = computed(() => tableSectionTitleKey(this.filters().tab));
  readonly filtered = computed(() => hasActiveAppointmentFilters(this.filters()));
  readonly isCompletelyEmpty = computed(
    () =>
      !this.loading() &&
      this.errorKey() === null &&
      this.tableItems().length === 0 &&
      (!this.showPrioritySection() || this.pendingItems().length === 0),
  );

  private readonly typedQueries = new Subject<string>();
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({
    filters: this.filters(),
    viewMode: this.viewMode(),
    attempt: this.attempt(),
  }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(APPOINTMENTS_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.updateFilters({ query: query.trim() }));

    toObservable(this.request)
      .pipe(
        tap(() => this.startLoading()),
        switchMap(({ filters, viewMode }) => this.load(filters, viewMode)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.showResult(result));
  }

  setViewMode(mode: 'list' | 'calendar'): void {
    if (this.viewMode() !== mode) {
      this.viewMode.set(mode);
    }
  }

  onTabChange(tab: AgencyAppointmentTab): void {
    this.updateFilters({ tab });
  }

  onPropertyChange(propertyId: number | null): void {
    this.updateFilters({ propertyId });
  }

  onAgentChange(agentId: number | null): void {
    this.updateFilters({ agentId });
  }

  onPeriodChange(period: AgencyAppointmentPeriod | null): void {
    this.updateFilters({ period });
  }

  onQueryChange(query: string): void {
    this.queryText.set(query);
    this.typedQueries.next(query);
  }

  onResetFilters(): void {
    this.queryText.set('');
    this.filters.update((current) => ({ ...DEFAULT_AGENCY_APPOINTMENTS_FILTERS, tab: current.tab }));
  }

  goToPage(page: number): void {
    if (page >= 1 && page <= this.totalPages() && page !== this.filters().page) {
      this.filters.update((current) => ({ ...current, page }));
    }
  }

  retry(): void {
    this.attempt.update((value) => value + 1);
  }

  openAvailabilityDrawer(): void {
    this.availabilityDrawerOpen.set(true);
  }

  closeAvailabilityDrawer(): void {
    this.availabilityDrawerOpen.set(false);
  }

  openDrawer(appointment: AgencyAppointmentItem): void {
    this.actionErrorKey.set(null);
    this.selectedAppointment.set(appointment);
  }

  closeDrawer(): void {
    if (this.actionBusyId() === null) {
      this.selectedAppointment.set(null);
      this.actionErrorKey.set(null);
    }
  }

  onConfirmAppointment(appointment: AgencyAppointmentItem): void {
    this.treatAppointment(appointment, true);
  }

  /** Le refus est définitif : il est d'abord confirmé dans une fenêtre (I1). */
  onRefuseAppointment(appointment: AgencyAppointmentItem): void {
    if (this.actionBusyId() === null && canTreatAppointment(appointment)) {
      this.refusalCandidate.set(appointment);
    }
  }

  onRefusalConfirmed(appointment: AgencyAppointmentItem): void {
    this.refusalCandidate.set(null);
    this.treatAppointment(appointment, false);
  }

  private treatAppointment(appointment: AgencyAppointmentItem, accept: boolean): void {
    if (this.actionBusyId() !== null || !canTreatAppointment(appointment)) {
      return;
    }

    this.actionBusyId.set(appointment.id);
    this.actionErrorKey.set(null);
    this.actionSuccessKey.set(null);

    const call$ = accept
      ? this.api.acceptAppointment(appointment.id)
      : this.api.refuseAppointment(appointment.id);

    call$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.actionBusyId.set(null);
        this.selectedAppointment.set(null);
        this.actionSuccessKey.set(
          accept
            ? 'agencyManagement.appointments.feedback.confirmed'
            : 'agencyManagement.appointments.feedback.refused',
        );
        this.retry();
      },
      error: (error: unknown) => {
        this.actionBusyId.set(null);
        this.actionErrorKey.set(treatmentErrorKey(error));
      },
    });
  }

  private updateFilters(change: Partial<AgencyAppointmentsFilters>): void {
    this.filters.update((current) => ({ ...current, ...change, page: 1 }));
  }

  private load(filters: AgencyAppointmentsFilters, viewMode: 'list' | 'calendar'): Observable<AppointmentsResult> {
    if (viewMode === 'calendar') {
      return this.api
        .getAppointments(filters, { tab: null, page: 1, pageSize: AGENCY_APPOINTMENTS_PENDING_LIMIT })
        .pipe(
          map((tablePage): AppointmentsResult => ({ data: { pendingItems: [], tablePage } })),
          catchError((error: unknown) => of<AppointmentsResult>({ errorKey: loadErrorKey(error) })),
        );
    }

    const request$ =
      filters.tab === 'A_TRAITER'
        ? forkJoin({
            pending: this.api.getAppointments(filters, {
              tab: 'A_TRAITER',
              page: 1,
              pageSize: AGENCY_APPOINTMENTS_PENDING_LIMIT,
            }),
            tablePage: this.api.getAppointments(filters, {
              tab: 'A_VENIR',
              page: filters.page,
              pageSize: this.pageSize,
            }),
          }).pipe(map(({ pending, tablePage }): LoadedAppointments => ({ pendingItems: pending.items, tablePage })))
        : this.api
            .getAppointments(filters)
            .pipe(map((tablePage): LoadedAppointments => ({ pendingItems: [], tablePage })));

    return request$.pipe(
      map((data): AppointmentsResult => ({ data })),
      catchError((error: unknown) => of<AppointmentsResult>({ errorKey: loadErrorKey(error) })),
    );
  }

  private startLoading(): void {
    this.loading.set(true);
    this.errorKey.set(null);
  }

  private showResult(result: AppointmentsResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.loaded.set(null);
    } else {
      this.loaded.set(result.data);
      this.openRequestedAppointment(result.data.pendingItems);
    }
  }

  private openRequestedAppointment(pendingItems: AgencyAppointmentItem[]): void {
    const requested = pendingItems.find((item) => item.id === this.requestedAppointmentId);
    this.requestedAppointmentId = null;
    if (requested) {
      this.openDrawer(requested);
    }
  }
}
