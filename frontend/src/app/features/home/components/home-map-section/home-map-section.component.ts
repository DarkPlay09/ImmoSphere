import {
  ChangeDetectionStrategy,
  Component,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';

import { toSignal } from '@angular/core/rxjs-interop';

import { TranslatePipe } from '@ngx-translate/core';

import { catchError, from, map, mergeMap, of, switchMap, tap, toArray } from 'rxjs';

import { PropertyMapComponent } from '../../../../shared/properties/components/property-map/property-map.component';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import type { BelgiumRegion } from '../../../../shared/notaries/models/property-map-tiem.model';

import { mapPropertyToMarker } from '../../../../shared/properties/mappers/property-map.mapper';

import type { MappedProperty } from '../../../../shared/properties/mappers/property-map.mapper';

import { HomePropertiesApiService } from '../../data-access/home-properties-api.service';

import { PropertyDetailApiService } from '../../../properties/data-access/property-detail-api.service';

type RegionFilter = BelgiumRegion | 'all';

@Component({
  selector: 'app-home-map-section',

  standalone: true,

  imports: [TranslatePipe, PropertyMapComponent, PebBadgeComponent],

  templateUrl: './home-map-section.component.html',

  styleUrl: './home-map-section.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeMapSectionComponent {
  private readonly api = inject(HomePropertiesApiService);

  private readonly detailApi = inject(PropertyDetailApiService);

  @ViewChild(PropertyMapComponent)
  private propertyMap?: PropertyMapComponent;

  // ==========================================
  // ÉTATS DE CHARGEMENT
  // ==========================================

  readonly loading = signal(true);

  readonly error = signal(false);

  // ==========================================
  // FILTRAGE ET SÉLECTION
  // ==========================================

  readonly activeRegion = signal<RegionFilter>('all');

  readonly selectedPropertyId = signal<number | null>(null);

  readonly regions: readonly {
    value: RegionFilter;
    labelKey: string;
  }[] = [
    {
      value: 'all',
      labelKey: 'home.map.allBelgium',
    },
    {
      value: 'brussels',
      labelKey: 'home.map.brussels',
    },
    {
      value: 'flanders',
      labelKey: 'home.map.flanders',
    },
    {
      value: 'wallonia',
      labelKey: 'home.map.wallonia',
    },
  ];

  // ==========================================
  // CHARGEMENT DES LOCALISATIONS
  // ==========================================

  readonly properties = toSignal(
    this.api.getProperties().pipe(
      switchMap((properties) =>
        from(properties).pipe(
          mergeMap(
            (property, index) =>
              this.detailApi.getById(property.id).pipe(
                map((detail) => ({
                  index,

                  marker: mapPropertyToMarker(
                    property,

                    detail.id === property.id
                      ? {
                          province: detail.province,

                          addressConfidential: detail.adresseConfidentielle,

                          position: detail.position,
                        }
                      : {},
                  ),
                })),

                catchError(() =>
                  of({
                    index,

                    marker: mapPropertyToMarker(
                      property,

                      {},
                    ),
                  }),
                ),
              ),

            4,
          ),

          toArray(),

          map((items) =>
            items
              .sort((a, b) => a.index - b.index)
              .flatMap(({ marker }) => (marker ? [marker] : [])),
          ),
        ),
      ),

      tap((properties) => {
        this.selectedPropertyId.set(properties[0]?.id ?? null);

        this.loading.set(false);
      }),

      catchError((error) => {
        console.error(
          'Erreur lors du chargement de la carte :',

          error,
        );

        this.error.set(true);

        this.loading.set(false);

        return of([] as MappedProperty[]);
      }),
    ),
    {
      initialValue: [] as MappedProperty[],
    },
  );

  // ==========================================
  // BIENS VISIBLES
  // ==========================================

  readonly visibleProperties = computed(() => {
    const region = this.activeRegion();

    const properties = this.properties();

    if (region === 'all') {
      return properties;
    }

    return properties.filter((property) => property.region === region);
  });

  readonly selectedProperty = computed(() => {
    const selectedId = this.selectedPropertyId();

    return this.visibleProperties().find((property) => property.id === selectedId) ?? null;
  });

  // ==========================================
  // INTERACTIONS
  // ==========================================

  selectRegion(region: RegionFilter): void {
    this.activeRegion.set(region);

    const firstProperty = this.visibleProperties()[0];

    this.selectedPropertyId.set(firstProperty?.id ?? null);
  }

  selectProperty(propertyId: number): void {
    this.selectedPropertyId.set(propertyId);
  }

  focusMap(): void {
    this.propertyMap?.focus();
  }
}
