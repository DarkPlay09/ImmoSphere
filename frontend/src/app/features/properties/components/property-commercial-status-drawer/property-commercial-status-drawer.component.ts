import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { DrawerComponent } from '../../../../shared/ui/drawer/drawer.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';

import { PropertyCommercialStatusApiService } from '../../data-access/property-commercial-status-api.service';

import {
  COMMERCIAL_STATUS_KEYS,
  getCommercialStatusLabelKey,
  getCommercialStatusTone,
} from '../../data-access/property-commercial-status.model';

import type {
  CommercialStatus,
  CommercialStatusResponse,
  ChangeCommercialStatusResponse,
} from '../../data-access/property-commercial-status.model';

type DrawerView = 'selection' | 'confirmation' | 'success';

@Component({
  selector: 'app-property-commercial-status-drawer',
  standalone: true,
  imports: [
    TranslatePipe,
    DrawerComponent,
    ActionButtonComponent,
    StatusBadgeComponent,
    AlertComponent,
  ],
  templateUrl: './property-commercial-status-drawer.component.html',
  styleUrl: './property-commercial-status-drawer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyCommercialStatusDrawerComponent implements OnInit {
  private readonly api = inject(PropertyCommercialStatusApiService);

  private readonly destroyRef = inject(DestroyRef);

  readonly propertyId = input.required<number>();

  readonly closeRequested = output<void>();

  readonly changed = output<ChangeCommercialStatusResponse>();

  readonly data = signal<CommercialStatusResponse | null>(null);

  readonly result = signal<ChangeCommercialStatusResponse | null>(null);

  readonly view = signal<DrawerView>('selection');

  readonly loading = signal(false);

  readonly submitting = signal(false);

  readonly refreshRequired = signal(false);

  readonly errorKey = signal<string | null>(null);

  readonly selectedStatus = signal<CommercialStatus | null>(null);

  readonly optionEndDate = signal('');

  readonly getStatusLabelKey = getCommercialStatusLabelKey;

  readonly getStatusTone = getCommercialStatusTone;

  readonly titleKey = computed(() => {
    switch (this.view()) {
      case 'confirmation':
        return 'propertyCommercialStatus.confirmation.title';

      case 'success':
        return 'propertyCommercialStatus.success.title';

      default:
        return 'propertyCommercialStatus.title';
    }
  });

  readonly isClosingProperty = computed(() => {
    const status = this.selectedStatus();

    return status === 'Vendu' || status === 'Loué';
  });

  readonly hasChanges = computed(() => {
    const data = this.data();
    const status = this.selectedStatus();

    return data !== null && status !== null && status !== data.etatActuel;
  });

  readonly optionDateValid = computed(() => {
    if (this.selectedStatus() !== 'Sous option') {
      return true;
    }

    const date = this.optionEndDate();

    return !date || (/^\d{4}-\d{2}-\d{2}$/.test(date) && date > this.getTodayInBelgium());
  });

  readonly canContinue = computed(() => {
    const data = this.data();
    const status = this.selectedStatus();

    return (
      data !== null &&
      status !== null &&
      data.etatsAutorises.includes(status) &&
      this.hasChanges() &&
      this.optionDateValid() &&
      !this.loading() &&
      !this.submitting() &&
      !this.refreshRequired()
    );
  });

  readonly minOptionDate = this.getTomorrowInBelgium();

  ngOnInit(): void {
    this.loadStatus();
  }

  loadStatus(): void {
    if (this.loading() || this.submitting()) {
      return;
    }

    this.loading.set(true);
    this.errorKey.set(null);
    this.data.set(null);
    this.result.set(null);
    this.selectedStatus.set(null);
    this.optionEndDate.set('');
    this.view.set('selection');

    this.api
      .getStatus(this.propertyId())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (data) => {
          this.data.set(data);
          this.selectedStatus.set(data.etatActuel);
          this.optionEndDate.set(data.dateFinOption ?? '');
          this.refreshRequired.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.errorKey.set(this.resolveErrorKey(error));
        },
      });
  }

  selectStatus(status: CommercialStatus): void {
    const data = this.data();

    if (
      !data ||
      !data.etatsAutorises.includes(status) ||
      this.submitting() ||
      this.refreshRequired()
    ) {
      return;
    }

    this.selectedStatus.set(status);
    this.errorKey.set(null);

    this.optionEndDate.set(
      status === 'Sous option' && data.etatActuel === 'Sous option'
        ? (data.dateFinOption ?? '')
        : '',
    );
  }

  updateOptionDate(value: string): void {
    if (!this.submitting()) {
      this.optionEndDate.set(value);
      this.errorKey.set(null);
    }
  }

  getDescriptionKey(status: CommercialStatus): string {
    return `propertyCommercialStatus.descriptions.${COMMERCIAL_STATUS_KEYS[status]}`;
  }

  openConfirmation(): void {
    if (!this.canContinue()) {
      return;
    }

    this.errorKey.set(null);
    this.view.set('confirmation');
  }

  backToSelection(): void {
    if (this.submitting()) {
      return;
    }

    this.errorKey.set(null);
    this.view.set('selection');
  }

  submit(): void {
    const status = this.selectedStatus();

    if (this.view() !== 'confirmation' || !status || !this.canContinue()) {
      return;
    }

    const date = this.optionEndDate();

    if (status === 'Sous option' && date && date <= this.getTodayInBelgium()) {
      this.errorKey.set('propertyCommercialStatus.errors.invalidDate');

      this.view.set('selection');
      return;
    }

    this.submitting.set(true);
    this.errorKey.set(null);

    this.api
      .updateStatus(this.propertyId(), {
        nouvelEtat: status,
        dateFinOption: status === 'Sous option' ? date || null : null,
      })
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false)),
      )
      .subscribe({
        next: (result) => {
          this.data.set(result.bien);
          this.result.set(result);
          this.selectedStatus.set(result.bien.etatActuel);
          this.view.set('success');
          this.changed.emit(result);
        },
        error: (error: HttpErrorResponse) => {
          this.errorKey.set(this.resolveErrorKey(error));

          if (
            error.status === 0 ||
            error.status === 404 ||
            error.status === 409 ||
            error.status >= 500
          ) {
            this.refreshRequired.set(true);
            this.view.set('selection');
          }
        },
      });
  }

  close(): void {
    if (!this.submitting()) {
      this.closeRequested.emit();
    }
  }

  private resolveErrorKey(error: HttpErrorResponse): string {
    const prefix = 'propertyCommercialStatus.errors';

    switch (error.error?.code) {
      case 'invalid_option_end_date':
      case 'option_end_date_not_allowed':
        return `${prefix}.invalidDate`;

      case 'incompatible_commercial_status':
      case 'invalid_commercial_status':
      case 'invalid_transaction_type':
        return `${prefix}.incompatible`;

      case 'same_commercial_status':
        return `${prefix}.sameStatus`;

      case 'listing_not_eligible':
        return `${prefix}.notEligible`;

      case 'commercial_closure_conflict':
        return `${prefix}.closureConflict`;

      case 'property_not_found':
        return `${prefix}.notFound`;

      case 'access_denied':
      case 'user_profile_not_found':
        return `${prefix}.accessDenied`;
    }

    switch (error.status) {
      case 401:
        return `${prefix}.sessionExpired`;

      case 403:
        return `${prefix}.accessDenied`;

      case 404:
        return `${prefix}.notFound`;

      default:
        if (error.status === 0 || error.status >= 500) {
          return `${prefix}.uncertain`;
        }

        return `${prefix}.generic`;
    }
  }

  private getTodayInBelgium(): string {
    const parts = new Intl.DateTimeFormat('en-GB', {
      timeZone: 'Europe/Brussels',
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
    }).formatToParts(new Date());

    const get = (type: string) => parts.find((part) => part.type === type)?.value ?? '';

    return `${get('year')}-${get('month')}-${get('day')}`;
  }

  private getTomorrowInBelgium(): string {
    const date = new Date(`${this.getTodayInBelgium()}T00:00:00Z`);

    date.setUTCDate(date.getUTCDate() + 1);

    return date.toISOString().slice(0, 10);
  }
}
