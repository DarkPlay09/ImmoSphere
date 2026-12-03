import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { PropertyAvailabilityApiService } from '../../data-access/property-availability-api.service';

import { formatSlotTime, parseCalendarDate } from '../../data-access/property-availability.model';

import type {
  AvailabilitySlot,
  PropertyAvailability,
} from '../../data-access/property-availability.model';

@Component({
  selector: 'app-availability-delete-drawer',
  standalone: true,
  imports: [TranslatePipe, DrawerComponent, ActionButtonComponent, AlertComponent],
  templateUrl: './availability-delete-drawer.component.html',
  styleUrl: './availability-delete-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvailabilityDeleteDrawerComponent {
  private readonly api = inject(PropertyAvailabilityApiService);

  private readonly destroyRef = inject(DestroyRef);

  private readonly translate = inject(TranslateService);

  readonly property = input.required<PropertyAvailability>();

  readonly slot = input.required<AvailabilitySlot>();

  readonly imageUrl = input<string | null>(null);

  readonly closeRequested = output<void>();

  readonly deleted = output<void>();

  readonly refreshRequested = output<void>();

  readonly submitting = signal(false);

  readonly imageFailed = signal(false);

  readonly refreshRequired = signal(false);

  readonly errorKey = signal<string | null>(null);

  readonly formatTime = formatSlotTime;

  readonly dateLabel = computed(() =>
    new Intl.DateTimeFormat(this.translate.currentLang() ?? 'fr-BE', {
      dateStyle: 'full',
      timeZone: 'UTC',
    }).format(parseCalendarDate(this.slot().date)),
  );

  readonly address = computed(() => {
    const property = this.property();

    const street = [property.rue, property.numero].filter(Boolean).join(' ');

    const city = [property.codePostal, property.localite].filter(Boolean).join(' ');

    return [street, city].filter(Boolean).join(', ');
  });

  readonly canDelete = computed(
    () =>
      this.property().peutAjouter &&
      this.slot().etat === 'Libre' &&
      this.slot().peutSupprimer &&
      !this.submitting() &&
      !this.refreshRequired(),
  );

  submit(): void {
    if (!this.canDelete()) {
      return;
    }

    this.submitting.set(true);
    this.errorKey.set(null);

    this.api
      .deleteSlot(this.property().bienId, this.slot().id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: () => {
          this.deleted.emit();
        },
        error: (error: HttpErrorResponse) => {
          this.errorKey.set(this.resolveErrorKey(error));
          this.refreshRequired.set(true);
        },
      });
  }

  close(): void {
    if (this.submitting()) {
      return;
    }

    if (this.refreshRequired()) {
      this.refreshRequested.emit();

      return;
    }

    this.closeRequested.emit();
  }

  private resolveErrorKey(error: HttpErrorResponse): string {
    const formPrefix = 'propertyAvailability.form.errors';
    const deletePrefix = 'propertyAvailability.deletion.errors';

    switch (error.error?.code) {
      case 'slot_not_available':
        return `${formPrefix}.slotUnavailable`;

      case 'slot_not_found':
        return `${formPrefix}.slotNotFound`;

      case 'slot_in_past':
        return `${formPrefix}.past`;

      case 'invalid_local_time':
        return `${formPrefix}.localTime`;

      case 'property_unavailable':
      case 'listing_not_eligible':
        return 'propertyAvailability.errors.unavailable';

      case 'availability_state_conflict':
        return `${formPrefix}.conflict`;
    }

    switch (error.status) {
      case 401:
        return 'propertyCommercialStatus.errors.sessionExpired';

      case 403:
        return 'propertyCommercialStatus.errors.accessDenied';

      case 404:
        return 'propertyAvailability.errors.notFound';

      default:
        return error.status === 0 || error.status >= 500
          ? `${deletePrefix}.uncertain`
          : `${deletePrefix}.generic`;
    }
  }
}
