import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';

import { HttpErrorResponse } from '@angular/common/http';
import { catchError, forkJoin, map, of, throwError } from 'rxjs';
import type { Observable } from 'rxjs';

import { AuthSessionService } from '../../auth/data-access/auth-session.service';

import { AppointmentsApiService } from '../../appointments/data-access/appointments-api.service';

import {
  getAppointmentStatus,
  type Appointment,
  type AppointmentResponse,
} from '../../appointments/models/appointment.model';

import { PropertyCommercialStatusApiService } from '../../properties/data-access/property-commercial-status-api.service';

import type { MyCommercialProperty } from '../../properties/data-access/property-commercial-status.model';

export type DashboardSectionStatus = 'idle' | 'loading' | 'ready' | 'error';

interface DashboardSection<T> {
  status: DashboardSectionStatus;
  items: T[];
}

interface DashboardSectionResult<T> extends DashboardSection<T> {
  userId: string;
}

@Injectable()
export class AccountDashboardStore {
  private readonly session = inject(AuthSessionService);
  private readonly appointmentsApi = inject(AppointmentsApiService);
  private readonly propertiesApi = inject(PropertyCommercialStatusApiService);

  private readonly userId = computed(() =>
    this.session.isAuthenticated() ? (this.session.user()?.id ?? null) : null,
  );

  readonly firstName = computed(() => this.session.user()?.givenName?.trim() || null);

  private readonly appointmentsSection = this.createSection(() => this.fetchAppointments());

  private readonly propertiesSection = this.createSection(() =>
    this.propertiesApi.getMyProperties(),
  );

  readonly appointmentsStatus = computed(() => this.appointmentsSection.state().status);

  readonly propertiesStatus = computed(() => this.propertiesSection.state().status);

  readonly appointments = computed(() => this.appointmentsSection.state().items);

  readonly properties = computed(() => this.propertiesSection.state().items);

  readonly upcomingAppointments = computed(() => {
    const now = Date.now();

    return this.appointments()
      .filter((appointment) => {
        const status = getAppointmentStatus(appointment.statut);

        return (
          Date.parse(appointment.dateHeureUtc) > now &&
          (status === 'pending' || status === 'confirmed')
        );
      })
      .sort(
        (first, second) =>
          Date.parse(first.dateHeureUtc) - Date.parse(second.dateHeureUtc) || first.id - second.id,
      );
  });

  readonly nextAppointments = computed(() => this.upcomingAppointments().slice(0, 2));

  readonly upcomingCount = computed(() => this.upcomingAppointments().length);

  readonly receivedCount = computed(
    () =>
      this.upcomingAppointments().filter((appointment) => appointment.direction === 'received')
        .length,
  );

  readonly sentCount = computed(
    () =>
      this.upcomingAppointments().filter((appointment) => appointment.direction === 'sent').length,
  );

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

  readonly totalPropertiesCount = computed(() => this.properties().length);

  readonly publishedCount = computed(
    () => this.properties().filter((property) => property.statutPublication === 'Publiee').length,
  );

  readonly draftCount = computed(
    () => this.properties().filter((property) => property.statutPublication === 'Brouillon').length,
  );

  readonly withdrawnCount = computed(
    () =>
      this.properties().filter(
        (property) =>
          property.statutPublication === 'Retiree' ||
          property.statutPublication === 'RetireeParModeration',
      ).length,
  );

  refreshAppointments(): void {
    this.appointmentsSection.reload();
  }

  refreshProperties(): void {
    this.propertiesSection.reload();
  }

  private fetchAppointments(): Observable<Appointment[]> {
    return forkJoin({
      sent: this.appointmentsApi.getMyAppointments(true),

      received: this.appointmentsApi.getReceivedAppointments(true).pipe(
        catchError((error: HttpErrorResponse) => {
          if (error.status === 403) {
            return of<AppointmentResponse[]>([]);
          }

          return throwError(() => error);
        }),
      ),
    }).pipe(
      map(({ sent, received }) => {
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

        return [...new Map(appointments.map((item) => [item.id, item])).values()];
      }),
    );
  }

  private createSection<T>(load: () => Observable<T[]>) {
    const result = signal<DashboardSectionResult<T> | null>(null);
    const reloadVersion = signal(0);

    const state = computed<DashboardSection<T>>(() => {
      const userId = this.userId();
      const current = result();

      if (userId === null) {
        return {
          status: 'idle',
          items: [],
        };
      }

      if (current?.userId !== userId) {
        return {
          status: 'loading',
          items: [],
        };
      }

      return current;
    });

    effect((onCleanup) => {
      const userId = this.userId();
      const version = reloadVersion();

      if (userId === null) {
        result.set(null);
        return;
      }

      result.set({
        userId,
        status: 'loading',
        items: [],
      });

      const isCurrentRequest = () => this.userId() === userId && reloadVersion() === version;

      const subscription = untracked(() =>
        load().subscribe({
          next: (items) => {
            if (!isCurrentRequest()) {
              return;
            }

            result.set({
              userId,
              status: 'ready',
              items,
            });
          },

          error: () => {
            if (!isCurrentRequest()) {
              return;
            }

            result.set({
              userId,
              status: 'error',
              items: [],
            });
          },
        }),
      );

      onCleanup(() => subscription.unsubscribe());
    });

    return {
      state,
      reload: () => {
        reloadVersion.update((version) => version + 1);
      },
    };
  }
}
