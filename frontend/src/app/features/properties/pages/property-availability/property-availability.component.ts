import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { environment } from '../../../../../../environments/environments';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { PropertyCommercialStatusBadgeComponent } from '../../../../shared/properties/components/property-commercial-status-badge/property-commercial-status-badge.component';

import { AvailabilityCalendarComponent } from '../../components/availability-calendar/availability-calendar.component';
import { AvailabilitySlotDrawerComponent } from '../../components/availability-slot-drawer/availability-slot-drawer.component';
import { PropertyAvailabilityApiService } from '../../data-access/property-availability-api.service';
import { AvailabilityDeleteDrawerComponent } from '../../components/availability-delete-drawer/availability-delete-drawer.component';

import {
  addCalendarDays,
  formatSlotTime,
  getAvailabilityStatusKey,
  getCalendarRange,
  getTodayKey,
  parseCalendarDate,
  toCalendarKey,
} from '../../data-access/property-availability.model';

import type {
  AvailabilityCalendarView,
  AvailabilitySlot,
  PropertyAvailability,
} from '../../data-access/property-availability.model';

@Component({
  selector: 'app-property-availability',
  standalone: true,
  imports: [
    CurrencyPipe,
    RouterLink,
    TranslatePipe,
    ManagementPageHeaderComponent,
    ActionButtonComponent,
    AlertComponent,
    PropertyCommercialStatusBadgeComponent,
    AvailabilityCalendarComponent,
    AvailabilitySlotDrawerComponent,
    AvailabilityDeleteDrawerComponent,
  ],
  templateUrl: './property-availability.component.html',
  styleUrl: './property-availability.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAvailabilityComponent {
  private readonly api = inject(PropertyAvailabilityApiService);

  private readonly route = inject(ActivatedRoute);

  private readonly translate = inject(TranslateService);

  private readonly refreshVersion = signal(0);

  private readonly routeParams = toSignal(this.route.paramMap, {
    initialValue: this.route.snapshot.paramMap,
  });

  private readonly language = toSignal(
    this.translate.onLangChange.pipe(map((event) => event.lang)),
    {
      initialValue: this.translate.currentLang() ?? 'fr',
    },
  );

  readonly locale = computed(() => this.language() || 'fr-BE');

  readonly propertyId = computed(() => Number(this.routeParams().get('id')));

  readonly property = signal<PropertyAvailability | null>(null);

  readonly loading = signal(true);

  readonly errorKey = signal<string | null>(null);

  readonly anchor = signal(getTodayKey());

  readonly view = signal<AvailabilityCalendarView>('week');

  readonly selectedSlotId = signal<number | null>(null);

  readonly drawerOpen = signal(false);

  readonly editingSlot = signal<AvailabilitySlot | null>(null);

  readonly slotToDelete = signal<AvailabilitySlot | null>(null);

  readonly saveSuccess = signal<'created' | 'updated' | 'deleted' | null>(null);

  readonly successTitleKey = computed(() => {
    switch (this.saveSuccess()) {
      case 'created':
        return 'propertyAvailability.form.successTitle';

      case 'updated':
        return 'propertyAvailability.form.editSuccessTitle';

      case 'deleted':
        return 'propertyAvailability.deletion.successTitle';

      default:
        return '';
    }
  });

  private slotToSelectAfterReload: number | null = null;

  readonly range = computed(() => getCalendarRange(this.anchor(), this.view()));

  readonly getStatusKey = getAvailabilityStatusKey;

  readonly formatTime = formatSlotTime;

  readonly breadcrumbs = computed(() => [
    {
      id: 'properties',
      label: 'myProperties.title',
      translate: true,
      route: '/account/properties',
    },
    {
      id: 'property',
      label: this.property()?.titre || `#${this.propertyId()}`,
      translate: false,
    },
    {
      id: 'availability',
      label: 'propertyAvailability.title',
      translate: true,
    },
  ]);

  readonly slots = computed(
    () => this.property()?.creneaux.filter((slot) => slot.etat !== 'Retire') ?? [],
  );

  readonly periodSlots = computed(() => {
    const slots = this.slots();

    if (this.view() === 'week') {
      return slots;
    }

    const month = this.anchor().slice(0, 7);

    return slots.filter((slot) => slot.date.startsWith(month));
  });

  readonly freeCount = computed(
    () => this.periodSlots().filter((slot) => slot.etat === 'Libre').length,
  );

  readonly pendingCount = computed(
    () => this.periodSlots().filter((slot) => slot.etat === 'ReserveProvisoirement').length,
  );

  readonly confirmedCount = computed(
    () => this.periodSlots().filter((slot) => slot.etat === 'Confirme').length,
  );

  readonly appointments = computed(() =>
    this.periodSlots().filter(
      (slot) => slot.etat === 'ReserveProvisoirement' || slot.etat === 'Confirme',
    ),
  );

  readonly selectedSlot = computed(
    () => this.slots().find((slot) => slot.id === this.selectedSlotId()) ?? null,
  );

  readonly periodLabel = computed(() => {
    if (this.view() === 'month') {
      return new Intl.DateTimeFormat(this.locale(), {
        month: 'long',
        year: 'numeric',
        timeZone: 'UTC',
      }).format(parseCalendarDate(this.anchor()));
    }

    const formatter = new Intl.DateTimeFormat(this.locale(), {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    });

    return formatter.formatRange(
      parseCalendarDate(this.range().start),
      parseCalendarDate(this.range().end),
    );
  });

  readonly imageUrl = computed(() => {
    const path = this.property()?.imagePrincipale;

    if (!path) {
      return null;
    }

    try {
      const url = new URL(path, `${environment.apiUrl.replace(/\/+$/, '')}/`);

      return ['http:', 'https:'].includes(url.protocol) ? url.href : null;
    } catch {
      return null;
    }
  });

  readonly imageFailed = signal(false);

  constructor() {
    effect((onCleanup) => {
      const id = this.propertyId();
      const range = this.range();

      this.refreshVersion();

      this.loading.set(true);
      this.errorKey.set(null);
      this.property.set(null);
      this.selectedSlotId.set(null);
      this.imageFailed.set(false);

      if (!Number.isInteger(id) || id <= 0) {
        this.errorKey.set('propertyAvailability.errors.notFound');

        this.loading.set(false);

        return;
      }

      const subscription = this.api.getCalendar(id, range.start, range.end).subscribe({
        next: (property) => {
          this.property.set(property);

          const slotId = this.slotToSelectAfterReload;

          this.slotToSelectAfterReload = null;

          if (
            slotId !== null &&
            property.creneaux.some((slot) => slot.id === slotId && slot.etat !== 'Retire')
          ) {
            this.selectedSlotId.set(slotId);
          }

          this.loading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.errorKey.set(this.resolveErrorKey(error));
          this.loading.set(false);
          this.slotToSelectAfterReload = null;
        },
      });

      onCleanup(() => subscription.unsubscribe());
    });
  }

  reload(): void {
    this.refreshVersion.update((version) => version + 1);
  }

  changeView(view: AvailabilityCalendarView): void {
    this.view.set(view);
  }

  navigatePeriod(direction: -1 | 1): void {
    if (this.view() === 'week') {
      this.anchor.update((date) => addCalendarDays(date, direction * 7));

      return;
    }

    this.anchor.update((key) => {
      const date = parseCalendarDate(key);

      date.setUTCDate(1);
      date.setUTCMonth(date.getUTCMonth() + direction);

      return toCalendarKey(date);
    });
  }

  goToToday(): void {
    this.anchor.set(getTodayKey());
  }

  selectDay(date: string): void {
    this.anchor.set(date);
    this.view.set('week');
  }

  selectSlot(id: number): void {
    this.selectedSlotId.set(id);
  }

  formatDate(date: string): string {
    return new Intl.DateTimeFormat(this.locale(), {
      dateStyle: 'full',
      timeZone: 'UTC',
    }).format(parseCalendarDate(date));
  }

  getStatusClass(slot: AvailabilitySlot): string {
    switch (slot.etat) {
      case 'Libre':
        return 'free';

      case 'ReserveProvisoirement':
        return 'pending';

      case 'Confirme':
        return 'confirmed';

      default:
        return 'inconsistent';
    }
  }

  openCreateDrawer(): void {
    if (this.loading() || !this.property()?.peutAjouter) {
      return;
    }

    this.saveSuccess.set(null);
    this.editingSlot.set(null);
    this.drawerOpen.set(true);
  }

  openEditDrawer(slot: AvailabilitySlot): void {
    if (
      this.loading() ||
      !this.property()?.peutAjouter ||
      !slot.peutModifier ||
      slot.etat !== 'Libre'
    ) {
      return;
    }

    this.saveSuccess.set(null);
    this.editingSlot.set(slot);
    this.drawerOpen.set(true);
  }

  closeCreateDrawer(): void {
    this.drawerOpen.set(false);
    this.editingSlot.set(null);
  }

  onSlotCreated(slot: AvailabilitySlot): void {
    this.onSlotSaved(slot, 'created');
  }

  onSlotUpdated(slot: AvailabilitySlot): void {
    this.onSlotSaved(slot, 'updated');
  }

  openDeleteDrawer(slot: AvailabilitySlot): void {
    if (
      this.loading() ||
      this.drawerOpen() ||
      !this.property()?.peutAjouter ||
      !slot.peutSupprimer ||
      slot.etat !== 'Libre'
    ) {
      return;
    }

    const currentSlot = this.slots().find((item) => item.id === slot.id);

    if (!currentSlot || !currentSlot.peutSupprimer || currentSlot.etat !== 'Libre') {
      return;
    }

    this.saveSuccess.set(null);
    this.slotToDelete.set(currentSlot);
  }

  closeDeleteDrawer(): void {
    this.slotToDelete.set(null);
  }

  onSlotDeleted(): void {
    this.closeDeleteDrawer();

    this.selectedSlotId.set(null);
    this.slotToSelectAfterReload = null;
    this.saveSuccess.set('deleted');

    this.reload();
  }

  onDeleteRefreshRequested(): void {
    this.closeDeleteDrawer();

    this.selectedSlotId.set(null);
    this.saveSuccess.set(null);

    this.reload();
  }

  onDrawerRefreshRequested(): void {
    this.closeCreateDrawer();
    this.saveSuccess.set(null);
    this.reload();
  }

  private onSlotSaved(slot: AvailabilitySlot, operation: 'created' | 'updated'): void {
    this.closeCreateDrawer();

    this.slotToSelectAfterReload = slot.id;

    this.anchor.set(slot.date);
    this.saveSuccess.set(operation);

    this.reload();
  }

  private resolveErrorKey(error: HttpErrorResponse): string {
    switch (error.status) {
      case 401:
        return 'propertyCommercialStatus.errors.sessionExpired';

      case 403:
        return 'propertyCommercialStatus.errors.accessDenied';

      case 404:
        return 'propertyAvailability.errors.notFound';

      case 409:
        return 'propertyCommercialStatus.errors.notEligible';

      default:
        return 'propertyAvailability.errors.loading';
    }
  }
}
