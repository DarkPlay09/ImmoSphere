import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { Router, RouterLink } from '@angular/router';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';

import { PropertyFavoritesStore } from '../../../../shared/properties/data-access/property-favorites.store';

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
import { RecentPropertyViewsComponent } from '../../components/recent-property-views/recent-property-views.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

@Component({
  selector: 'app-account-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AppointmentCardComponent,
    AppointmentDetailsDrawerComponent,
    SectionCardComponent,
    StatCardComponent,
    AlertComponent,
    ActionButtonComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    ManagementPageHeaderComponent,
    RecentPropertyViewsComponent,
  ],
  providers: [AccountDashboardStore],
  templateUrl: './account-dashboard.component.html',
  styleUrl: './account-dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountDashboardComponent {
  readonly store = inject(AccountDashboardStore);

  private readonly favorites = inject(PropertyFavoritesStore);
  private readonly router = inject(Router);

  readonly cards = [
    {
      label: 'myFavorites.title',
      icon: 'icons/property-detail/favorite.svg',
      tone: 'primary',
      status: this.favorites.status,
      count: this.favorites.count,
      action: 'accountDashboard.stats.viewFavorites',
      route: '/account/favorites',
      retry: () => this.favorites.retryLoad(),
    },
    {
      label: 'accountDashboard.appointments.title',
      icon: 'icons/agency-management/nav-appointments.svg',
      tone: 'warning',
      status: this.store.appointmentsStatus,
      count: this.store.upcomingCount,
      action: 'accountDashboard.appointments.viewAll',
      route: '/account/appointments',
      retry: () => this.store.refreshAppointments(),
    },
    {
      label: 'myProperties.title',
      icon: 'icons/agency-management/nav-listings.svg',
      tone: 'success',
      status: this.store.propertiesStatus,
      count: this.store.totalPropertiesCount,
      action: 'accountDashboard.properties.viewAll',
      route: '/account/properties',
      retry: () => this.store.refreshProperties(),
    },
  ] as const;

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

  searchProperties(): void {
    void this.router.navigate(['/properties']);
  }
}
