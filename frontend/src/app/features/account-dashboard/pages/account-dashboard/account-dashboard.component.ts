import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AppointmentCardComponent } from '../../../appointments/components/appointment-card/appointment-card.component';

import { AppointmentDetailsDrawerComponent } from '../../../appointments/components/appointment-details-drawer/appointment-details-drawer.component';

import type { Appointment } from '../../../appointments/models/appointment.model';

import { StatCardComponent } from '../../../../shared/ui/stat-card/stat-card.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { AccountDashboardStore } from '../../data-access/account-dashboard.store';

@Component({
  selector: 'app-account-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AppointmentCardComponent,
    AppointmentDetailsDrawerComponent,
    StatCardComponent,
    AlertComponent,
    ActionButtonComponent,
    EmptyStateComponent,
    LoadingStateComponent,
  ],
  providers: [AccountDashboardStore],
  templateUrl: './account-dashboard.component.html',
  styleUrl: './account-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountDashboardComponent {
  readonly store = inject(AccountDashboardStore);

  readonly selectedAppointment = signal<Appointment | null>(null);

  readonly cancellationSuccess = signal(false);

  openAppointment(appointment: Appointment): void {
    this.selectedAppointment.set(appointment);
  }

  closeAppointment(): void {
    this.selectedAppointment.set(null);
  }

  onAppointmentChanged(): void {
    this.closeAppointment();
    this.store.refreshAppointments();
  }

  onAppointmentCancelled(): void {
    this.closeAppointment();
    this.cancellationSuccess.set(true);
    this.store.refreshAppointments();
  }
}
