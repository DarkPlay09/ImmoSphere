import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';

import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, finalize, forkJoin, of, throwError } from 'rxjs';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';
import { FilterTabsComponent } from '../../../../shared/ui/filter-tabs/filter-tabs.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AppointmentDetailsDrawerComponent } from '../../components/appointment-details-drawer/appointment-details-drawer.component';

import { AppointmentCardComponent } from '../../components/appointment-card/appointment-card.component';
import { AppointmentCalendarComponent } from '../../components/appointment-calendar/appointment-calendar.component';
import { AppointmentsApiService } from '../../data-access/appointments-api.service';

import { AuthSessionService } from '../../../auth/data-access/auth-session.service';

import type { ManagementBreadcrumb } from '../../../../layout/management/models/management-breadcrumb.model';

import {
  Appointment,
  AppointmentResponse,
  getAppointmentDayKey,
  getAppointmentStatus,
} from '../../models/appointment.model';

type AppointmentView = 'list' | 'calendar';

@Component({
  selector: 'app-my-appointments',
  standalone: true,
  imports: [
    TranslatePipe,
    ManagementPageHeaderComponent,
    StatCardComponent,
    SectionCardComponent,
    FilterTabsComponent,
    AlertComponent,
    ActionButtonComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    AppointmentDetailsDrawerComponent,
    AppointmentCardComponent,
    AppointmentCalendarComponent,
  ],
  templateUrl: './my-appointments.component.html',
  styleUrl: './my-appointments.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyAppointmentsComponent {
  private readonly api = inject(AppointmentsApiService);
  private readonly session = inject(AuthSessionService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly breadcrumbs: readonly ManagementBreadcrumb[] = [
    {
      id: 'account',
      label: 'account.space',
      translate: true,
    },
    {
      id: 'appointments',
      label: 'appointments.title',
      translate: true,
    },
  ];

  readonly appointments = signal<Appointment[]>([]);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly cancellationSuccess = signal(false);

  private refreshPending = false;

  readonly selectedFilter = signal('all');
  readonly view = signal<AppointmentView>('list');
  readonly selectedDay = signal<string | null>(null);
  readonly selectedAppointment = signal<Appointment | null>(null);

  readonly upcomingAppointments = computed(() => {
    const now = Date.now();

    return this.appointments().filter((appointment) => {
      const status = getAppointmentStatus(appointment.statut);

      return (
        Date.parse(appointment.dateHeureUtc) > now &&
        (status === 'pending' || status === 'confirmed')
      );
    });
  });

  readonly upcomingCount = computed(() => this.upcomingAppointments().length);

  readonly confirmedCount = computed(
    () =>
      this.upcomingAppointments().filter(
        (appointment) => getAppointmentStatus(appointment.statut) === 'confirmed',
      ).length,
  );

  readonly pendingCount = computed(
    () =>
      this.upcomingAppointments().filter(
        (appointment) => getAppointmentStatus(appointment.statut) === 'pending',
      ).length,
  );

  readonly tabs = computed(() => [
    {
      id: 'all',
      labelKey: 'appointments.filters.all',
      count: this.upcomingCount(),
    },
    {
      id: 'confirmed',
      labelKey: 'appointments.filters.confirmed',
      count: this.confirmedCount(),
    },
    {
      id: 'pending',
      labelKey: 'appointments.filters.pending',
      count: this.pendingCount(),
    },
  ]);

  readonly filteredAppointments = computed(() => {
    const filter = this.selectedFilter();

    return this.upcomingAppointments().filter(
      (appointment) => filter === 'all' || getAppointmentStatus(appointment.statut) === filter,
    );
  });

  readonly visibleAppointments = computed(() => {
    const selectedDay = this.selectedDay();

    if (this.view() === 'list' || !selectedDay) {
      return this.filteredAppointments();
    }

    return this.filteredAppointments().filter(
      (appointment) => getAppointmentDayKey(appointment.dateHeureUtc) === selectedDay,
    );
  });

  constructor() {
    this.loadAppointments();
  }

  setView(view: AppointmentView): void {
    this.view.set(view);
    this.selectedDay.set(null);
  }

  selectFilter(value: string | null): void {
    this.selectedFilter.set(value ?? 'all');
    this.selectedDay.set(null);
  }

  openDetails(appointment: Appointment): void {
    this.selectedAppointment.set(appointment);
  }

  closeDetails(): void {
    this.selectedAppointment.set(null);
  }

  loadAppointments(): void {
    if (this.loading()) {
      return;
    }

    this.loading.set(true);
    this.error.set(false);

    forkJoin({
      sent: this.api.getMyAppointments(true),
      received: this.api.getReceivedAppointments(true).pipe(
        catchError((error: HttpErrorResponse) => {
          if (error.status === 403) {
            return of<AppointmentResponse[]>([]);
          }

          return throwError(() => error);
        }),
      ),
    })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.loading.set(false);

          if (this.refreshPending && !this.destroyRef.destroyed) {
            this.refreshPending = false;
            this.loadAppointments();
          }
        }),
      )
      .subscribe({
        next: ({ sent, received }) => {
          if (this.refreshPending) {
            return;
          }

          const appointments: Appointment[] = [
            ...sent.map((item): Appointment => ({
              ...item,
              direction: 'sent',
            })),
            ...received.map((item): Appointment => ({
              ...item,
              direction: 'received',
            })),
          ];

          const uniqueAppointments = [
            ...new Map(appointments.map((item) => [item.id, item])).values(),
          ];

          const sortedAppointments = uniqueAppointments.sort(
            (first, second) =>
              Date.parse(first.dateHeureUtc) - Date.parse(second.dateHeureUtc) ||
              first.id - second.id,
          );

          this.appointments.set(sortedAppointments);

          this.selectedAppointment.update((selected) => {
            if (!selected) {
              return null;
            }

            return sortedAppointments.find((appointment) => appointment.id === selected.id) ?? null;
          });
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 401) {
            this.refreshPending = false;
            this.session.clear();
            void this.router.navigate(['/login']);
            return;
          }

          this.error.set(true);
        },
      });
  }

  onAppointmentChanged(): void {
    this.selectedDay.set(null);

    if (this.loading()) {
      this.refreshPending = true;
      return;
    }

    this.loadAppointments();
  }

  onAppointmentCancelled(appointmentId: number): void {
    this.closeDetails();

    this.appointments.update((appointments) =>
      appointments.filter((appointment) => appointment.id !== appointmentId),
    );

    this.cancellationSuccess.set(true);
    this.onAppointmentChanged();
  }
}
