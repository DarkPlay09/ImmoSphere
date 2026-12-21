import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { toObservable, toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { PropertyCardComponent } from '../../../../shared/properties/components/property-card/property-card.component';

import { mapPropertySearchResult } from '../../../../shared/properties/mappers/property-search.mapper';

import { toLocale } from '../../../../shared/utils/format-rating';

import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { catchError, forkJoin, map, of, switchMap } from 'rxjs';

import { PropertyDetailApiService } from '../../../properties/data-access/property-detail-api.service';

import type { BienDetailResponseDto } from '../../../properties/data-access/property-detail-response.model';

import {
  PropertyViewHistoryService,
  type PropertyViewHistoryEntry,
} from '../../../properties/data-access/property-view-history.service';

import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';

interface RecentPropertyView {
  entry: PropertyViewHistoryEntry;
  property: BienDetailResponseDto | null;
  failed: boolean;
}

@Component({
  selector: 'app-recent-property-views',
  standalone: true,
  imports: [
    SectionCardComponent,
    PropertyCardComponent,
    TranslatePipe,
    EmptyStateComponent,
    LoadingStateComponent,
    AlertComponent,
    ActionButtonComponent,
  ],
  templateUrl: './recent-property-views.component.html',
  styleUrl: './recent-property-views.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RecentPropertyViewsComponent {
  private readonly api = inject(PropertyDetailApiService);

  readonly history = inject(PropertyViewHistoryService);

  private readonly reloadVersion = signal(0);

  private readonly request = computed(() => ({
    entries: this.history.entries().slice(0, 3),
    version: this.reloadVersion(),
  }));

  private readonly response = toSignal(
    toObservable(this.request).pipe(
      switchMap((request) => {
        if (request.entries.length === 0) {
          return of({
            request,
            items: [] as RecentPropertyView[],
          });
        }

        return forkJoin(
          request.entries.map((entry) =>
            this.api.getById(entry.propertyId).pipe(
              map((property): RecentPropertyView => ({
                entry,
                property,
                failed: false,
              })),
              catchError((error) =>
                of<RecentPropertyView>({
                  entry,
                  property: null,
                  failed: error.status !== 404 && error.status !== 410,
                }),
              ),
            ),
          ),
        ).pipe(
          map((items) => ({
            request,
            items,
          })),
        );
      }),
    ),
    { initialValue: null },
  );

  readonly result = computed(() => {
    const response = this.response();

    return response?.request === this.request() ? response : null;
  });

  readonly items = computed(() =>
    (this.result()?.items ?? []).flatMap((item) =>
      item.property
        ? [
            {
              entry: item.entry,
              property: toCard(item.property),
            },
          ]
        : [],
    ),
  );

  readonly hasDetailsError = computed(
    () => this.result()?.items.some((item) => item.failed) ?? false,
  );

  readonly hasError = computed(() => this.history.status() === 'error' || this.hasDetailsError());

  readonly detailsLoading = computed(() => this.history.count() > 0 && this.result() === null);

  readonly loading = computed(() => this.history.status() === 'loading' || this.detailsLoading());

  private readonly translate = inject(TranslateService);

  readonly dateFormatter = computed(
    () =>
      new Intl.DateTimeFormat(toLocale(this.translate.currentLang()), {
        day: 'numeric',
        month: 'short',
        year: 'numeric',
        timeZone: 'Europe/Brussels',
      }),
  );

  constructor() {
    this.history.refresh();
  }

  retry(): void {
    if (this.history.status() === 'error') {
      this.history.refresh();
      return;
    }

    this.reloadVersion.update((version) => version + 1);
  }

  clear(): void {
    this.history.clear();
  }

  imageUrl(property: BienDetailResponseDto): string {
    return property.images[0]?.url ?? '/logo/logo-immosphere.png';
  }

  formatPrice(price: number, locale: string): string {
    return new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: 'EUR',
      maximumFractionDigits: 0,
    }).format(price);
  }

  formatDate(value: string): string {
    return this.dateFormatter().format(new Date(value));
  }

  isRental(property: BienDetailResponseDto): boolean {
    return property.typeTransaction.trim().toLowerCase().includes('location');
  }
}

function toCard(property: BienDetailResponseDto) {
  return mapPropertySearchResult({
    ...property,
    codePostal: String(property.codePostal),
    imagePrincipale: property.images[0]?.url ?? null,
    nombrePhotos: property.images.length,
    nombreChambres: property.caracteristiques.nombreChambres,
    nombreSallesDeBain: property.caracteristiques.nombreSallesDeBain,
    surfaceHabitable: property.caracteristiques.surfaceHabitable,
  });
}
