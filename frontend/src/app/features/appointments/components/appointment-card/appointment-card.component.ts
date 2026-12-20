import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
  output,
} from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { environment } from '../../../../../../environments/environments';

import {
  getAppointmentStatusVisual,
  resolveAppointmentVisualStatus,
} from '../../../../shared/appointments/appointment-status-visual';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

import {
  Appointment,
  getAppointmentStatus,
} from '../../models/appointment.model';

const STATUS_TONES = {
  pending: 'warning',
  confirmed: 'success',
  refused: 'danger',
  cancelled: 'neutral',
  unknown: 'neutral',
} as const;

const PROPERTY_TYPES = [
  'maison',
  'appartement',
  'terrain',
  'villa',
  'duplex',
  'studio',
  'penthouse',
];

@Component({
  selector: 'app-appointment-card',
  standalone: true,
  imports: [RouterLink, TranslatePipe, ActionButtonComponent],
  templateUrl: './appointment-card.component.html',
  styleUrl: './appointment-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppointmentCardComponent {
  readonly appointment = input.required<Appointment>();
  readonly showDetails = input(true);

  readonly detailsRequested = output<Appointment>();

  readonly status = computed(() => getAppointmentStatus(this.appointment().statut));

  readonly statusLabelKey = computed(() =>
    this.hasPendingModification()
      ? 'appointments.reschedule.pending'
      : `appointments.status.${this.status()}`,
  );

  readonly statusVisual = computed(() =>
    getAppointmentStatusVisual(
      resolveAppointmentVisualStatus(this.appointment().statut, this.hasPendingModification()),
    ),
  );

  readonly statusTone = computed(() =>
    this.hasPendingModification() ? 'warning' : STATUS_TONES[this.status()],
  );

  readonly detailsLabelKey = computed(() =>
    this.status() === 'pending'
      ? 'appointments.card.requestDetails'
      : 'appointments.card.viewAppointment',
  );

  readonly imageUrl = computed(() => {
    const path = this.appointment().imagePrincipale?.trim();

    if (!path) {
      return null;
    }

    if (/^https?:\/\//i.test(path)) {
      return path;
    }

    return `${environment.apiUrl}${path.startsWith('/') ? '' : '/'}${path}`;
  });

  readonly imageFailed = linkedSignal({
    source: this.imageUrl,
    computation: () => false,
  });

  readonly propertyTypeKey = computed(() => {
    const type = this.appointment().typeBien?.trim().toLowerCase();

    return type && PROPERTY_TYPES.includes(type)
      ? `appointments.propertyTypes.${type}`
      : 'appointments.card.property';
  });

  readonly location = computed(() => {
    const item = this.appointment();

    const locality = [item.codePostal, item.localite].filter(Boolean).join(' ');

    const street = [item.rue, item.numero].filter(Boolean).join(' ');

    return [locality, street].filter(Boolean).join(' · ');
  });

  readonly contactName = computed(() => {
    const item = this.appointment();

    const names =
      item.direction === 'sent'
        ? [item.prenomAnnonceur, item.nomAnnonceur]
        : [item.prenomDemandeur, item.nomDemandeur];

    return names
      .map((name) => name?.trim())
      .filter(Boolean)
      .join(' ');
  });

  readonly contactLabelKey = computed(() =>
    this.appointment().direction === 'sent'
      ? 'appointments.card.advertiser'
      : 'appointments.card.client',
  );

  readonly startDate = computed(() => new Date(this.appointment().dateHeureUtc));

  readonly endDate = computed(() => {
    const duration = this.appointment().dureeMinutes;

    if (!duration || duration <= 0) {
      return null;
    }

    return new Date(this.startDate().getTime() + duration * 60_000);
  });

  readonly hasPendingModification = computed(
    () => this.status() === 'confirmed' && this.appointment().modificationEnAttente,
  );

  formatDate(date: Date, locale: string): string {
    if (Number.isNaN(date.getTime())) {
      return '';
    }

    return new Intl.DateTimeFormat(locale, {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      timeZone: 'Europe/Brussels',
    }).format(date);
  }

  formatTime(date: Date, locale: string): string {
    if (Number.isNaN(date.getTime())) {
      return '';
    }

    return new Intl.DateTimeFormat(locale, {
      hour: '2-digit',
      minute: '2-digit',
      hourCycle: 'h23',
      timeZone: 'Europe/Brussels',
    }).format(date);
  }
}
