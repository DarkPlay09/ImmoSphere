import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { catchError, map, of, switchMap, tap } from 'rxjs';

import { PropertyVirtualTourComponent } from '../../../../shared/properties/components/property-virtual-tour/property-virtual-tour.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import { parsePebRating } from '../../../../shared/properties/models/peb-rating.model';

import { PropertyDetailApiService } from '../../../properties/data-access/property-detail-api.service';

import type { BienDetailResponseDto } from '../../../properties/data-access/property-detail-response.model';

import { HomePropertiesApiService } from '../../data-access/home-properties-api.service';

import { loadFeaturedVirtualTour } from './home-virtual-tour-view';

@Component({
  selector: 'app-home-virtual-tour',

  imports: [TranslatePipe, PropertyVirtualTourComponent, PebBadgeComponent],

  templateUrl: './home-virtual-tour.component.html',

  styleUrl: './home-virtual-tour.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeVirtualTourComponent {
  private readonly homePropertiesApi = inject(HomePropertiesApiService);

  private readonly propertyDetailApi = inject(PropertyDetailApiService);

  private readonly translate = inject(TranslateService);

  // ==========================================
  // CONFIGURATION
  // ==========================================

  readonly keys = 'home.virtualTour';

  // ==========================================
  // ÉTATS DE CHARGEMENT
  // ==========================================

  readonly loading = signal(true);

  readonly error = signal(false);

  // ==========================================
  // CHARGEMENT DU BIEN IMMOBILIER
  // ==========================================

  readonly property = toSignal(
    this.homePropertiesApi.getProperties().pipe(
      switchMap((properties) =>
        loadFeaturedVirtualTour(properties, (id) => this.propertyDetailApi.getById(id)),
      ),

      tap(() => {
        this.loading.set(false);
      }),

      catchError((error) => {
        console.error('Erreur lors du chargement de la visite 360° :', error);

        this.error.set(true);

        this.loading.set(false);

        return of(null);
      }),
    ),
    {
      initialValue: null as BienDetailResponseDto | null,
    },
  );

  // ==========================================
  // LANGUE ET FORMATAGE
  // ==========================================

  readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly locale = computed(() => {
    switch (this.language()) {
      case 'en':
        return 'en-GB';

      case 'nl':
        return 'nl-BE';

      case 'de':
        return 'de-BE';

      default:
        return 'fr-BE';
    }
  });

  // ==========================================
  // INFORMATIONS IMMOBILIÈRES
  // ==========================================

  readonly isRental = computed(
    () => this.property()?.typeTransaction.trim().toLowerCase() === 'location',
  );

  readonly transactionKey = computed(() =>
    this.isRental() ? `${this.keys}.rent` : `${this.keys}.sale`,
  );

  readonly formattedPrice = computed(() => {
    const price = this.property()?.prix;

    if (typeof price !== 'number' || !Number.isFinite(price) || price <= 0) {
      return null;
    }

    return new Intl.NumberFormat(this.locale(), {
      style: 'currency',

      currency: 'EUR',

      minimumFractionDigits: 0,

      maximumFractionDigits: 2,
    }).format(price);
  });

  readonly location = computed(() => {
    const property = this.property();

    if (!property) {
      return '';
    }

    const { localite, codePostal } = property;
    return localite && codePostal ? `${localite} (${codePostal})` : localite || String(codePostal || '');
  });

  readonly peb = computed(() => parsePebRating(this.property()?.peb));

  readonly characteristics = computed(() => this.property()?.caracteristiques ?? null);
}
