import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
  ViewChild,
} from '@angular/core';

import { ActivatedRoute, Params, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  Subscription, switchMap, from, mergeMap, map, catchError, forkJoin, of,
  debounceTime, fromEvent, merge, startWith, take,
} from 'rxjs';

import { PropertySearchCardComponent } from '../../../../shared/properties/components/property-search-card/property-search-card';
import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import { PropertySearchAdvancedFiltersComponent } from '../../../../shared/properties/components/property-search-advanced-filters/property-search-advanced-filters.component';

import { PropertySearchActiveFiltersComponent } from '../../../../shared/properties/components/property-search-active-filters/property-search-active-filters.component';

import { PropertyMapComponent } from '../../../../shared/properties/components/property-map/property-map.component';

import {
  readProvinceIds,
  searchByProvinces,
} from '../../../../shared/properties/utils/property-province-search';

import {
  createSearchArea,
  matchesSearchRadius,
  readSearchLocation,
  readSearchRadius,
} from '../../../../shared/properties/utils/property-radius-search';

import type {
  PropertySearchArea,
  SearchRadiusKm,
} from '../../../../shared/properties/utils/property-radius-search';

import { PropertySearchResultsToolbarComponent } from '../../../../shared/properties/components/property-search-results-toolbar/property-search-results-toolbar.component';

import { PropertySearchService } from '../../../../shared/properties/data-access/property-search.service';

import { PropertySearchOptionsService } from '../../../../shared/properties/data-access/property-search-options.service';

import { mapPropertySearchResult } from '../../../../shared/properties/mappers/property-search.mapper';

import { PropertySearchResult } from '../../../../shared/properties/models/property-search-result.model';

import type { PropertyDetailSearchContext, PropertySearchQuery } from '../../../../shared/properties/models/property-search-api.model';

import { PropertyMapItem } from '../../../../shared/notaries/models/property-map-tiem.model';

import { mapPropertyToMarker } from '../../../../shared/properties/mappers/property-map.mapper';

import { TranslatePipe } from '@ngx-translate/core';

import { PropertyDetailApiService } from '../../data-access/property-detail-api.service';

import { PropertyAdvertiserComponent } from '../../../../shared/properties/components/property-advertiser/property-advertiser.component';

import { mapPropertyAdvertiser } from '../../../../shared/properties/mappers/property-advertiser.mapper';

import type { PropertyAdvertiser } from '../../../../shared/properties/models/property-advertiser.model';

import {
  PropertySearchOption,
  PropertySearchOptionsResponse,
} from '../../../../shared/properties/models/property-search-options.model';

type SearchSort = NonNullable<PropertySearchQuery['tri']>;

@Component({
  selector: 'app-properties-search',
  standalone: true,
  imports: [
    TranslatePipe,
    PropertySearchCardComponent,
    PebBadgeComponent,
    PropertySearchAdvancedFiltersComponent,
    PropertySearchResultsToolbarComponent,
    PropertySearchActiveFiltersComponent,
    PropertyMapComponent,
    PropertyAdvertiserComponent,
  ],
  templateUrl: './properties-search.html',
  styleUrl: './properties-search.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertiesSearchComponent implements OnInit {
  private readonly searchService = inject(PropertySearchService);
  private readonly optionsService = inject(PropertySearchOptionsService);

  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly document = inject(DOCUMENT);

  @ViewChild(PropertySearchAdvancedFiltersComponent)
  private advancedFilters?: PropertySearchAdvancedFiltersComponent;

  private currentRequest?: Subscription;
  private listScrollRequest?: Subscription;
  private listHighlight?: Animation;
  readonly filtersOpen = signal(false);

  private readonly pageSize = 12;

  private readonly propertyDetailApi = inject(PropertyDetailApiService);

  readonly results = signal<PropertySearchResult[]>([]);
  readonly total = signal(0);

  // ==========================================
  // CRITÈRES EFFECTIVEMENT APPLIQUÉS
  // ==========================================

  readonly appliedSearchQuery = signal<Readonly<PropertySearchQuery>>({});

  readonly selectedSort = signal<SearchSort>('id-desc');
  readonly currentPage = signal(1);
  readonly totalPages = signal(0);

  readonly firstResultIndex = computed(() =>
    this.total() === 0 ? 0 : (this.currentPage() - 1) * this.pageSize + 1,
  );

  readonly lastResultIndex = computed(() =>
    Math.min(this.currentPage() * this.pageSize, this.total()),
  );

  readonly visiblePages = computed(() => {
    const total = this.totalPages();
    const current = this.currentPage();

    if (total <= 0) return [];

    const start = Math.max(1, Math.min(current - 2, total - 4));
    const end = Math.min(total, start + 4);

    return Array.from({ length: end - start + 1 }, (_, index) => start + index);
  });

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly selectedPropertyId = signal<number | null>(null);
  private readonly listJumpPropertyId = signal<number | null>(null);
  readonly selectedListPropertyId = computed(() => {
    const selected = this.selectedPropertyId();
    return selected === this.listJumpPropertyId() ? null : selected;
  });

  readonly appliedTransaction = signal<string | null>(null);
  readonly appliedLocation = signal('');

  readonly searchTitle = computed(() => {
    switch (this.appliedTransaction()) {
      case 'sale':
        return 'Biens immobiliers à vendre';
      case 'rent':
        return 'Biens immobiliers à louer';
      default:
        return 'Recherche immobilière';
    }
  });

  readonly viewMode = signal<'list' | 'grid'>('list');

  readonly filterOptions = signal<PropertySearchOptionsResponse | null>(null);

  readonly selectedProvinceIds = signal<readonly number[]>([]);

  // ==========================================
  // RECHERCHE PAR RAYON KILOMÉTRIQUE
  // ==========================================

  readonly selectedRadiusKm = signal<SearchRadiusKm | null>(null);

  readonly radiusValidationError = signal(false);

  readonly searchArea = signal<PropertySearchArea | null>(null);
  readonly appliedRadiusInvalid = signal(false);

  readonly selectedEtatId = signal<number | null>(null);
  readonly selectedDebitInternetMinMbps = signal<number | null>(null);

  readonly selectedGarage = signal(false);
  readonly selectedJardin = signal(false);
  readonly selectedTerrasse = signal(false);
  readonly selectedParking = signal(false);
  readonly selectedBalcon = signal(false);
  readonly selectedAscenseur = signal(false);
  readonly selectedPiscine = signal(false);

  readonly advancedFilterCount = computed(
    () =>
      [
        this.selectedProvinceIds().length > 0,
        this.selectedRadiusKm() !== null,
        this.selectedEtatId() !== null,
        this.selectedDebitInternetMinMbps() !== null,
        this.selectedGarage(),
        this.selectedParking(),
        this.selectedJardin(),
        this.selectedTerrasse(),
        this.selectedBalcon(),
        this.selectedAscenseur(),
        this.selectedPiscine(),
      ].filter(Boolean).length,
  );

  // ==========================================
  // IDENTIFICATION DES ANNONCEURS
  // ==========================================

  private advertiserRequest?: Subscription;

  readonly advertisers = signal<ReadonlyMap<number, PropertyAdvertiser>>(new Map());

  // ==========================================
  // MARQUEURS DES RÉSULTATS DE RECHERCHE
  // ==========================================

  readonly mapProperties = computed<readonly PropertyMapItem[]>(() =>
    this.results().flatMap((property) => {
      const marker = mapPropertyToMarker(
        property,

        {
          province: property.province,
          region: property.region,

          addressConfidential: property.addressConfidential,

          position: property.position,
          positionApproximative: property.positionApproximative,
        },
      );

      return marker ? [marker] : [];
    }),
  );

  readonly selectedMapProperty = computed<PropertySearchResult | null>(() => {
    const selectedId = this.selectedPropertyId();

    if (selectedId === null) {
      return null;
    }

    const hasMarker = this.mapProperties().some((property) => property.id === selectedId);

    if (!hasMarker) {
      return null;
    }

    return this.results().find((property) => property.id === selectedId) ?? null;
  });

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.currentPage.set(this.readPage(params.get('page')));
      this.appliedTransaction.set(params.get('transactionType'));
      this.appliedLocation.set(params.get('location')?.trim() ?? '');

      const sort = params.get('tri');

      this.selectedSort.set(this.isSort(sort) ? sort : 'id-desc');

      this.selectedProvinceIds.set(readProvinceIds(params.getAll('provinceId')));

      this.selectedRadiusKm.set(readSearchRadius(params.get('radiusKm')));
      this.radiusValidationError.set(false);

      this.selectedEtatId.set(this.readId(params.get('etatId')));
      this.selectedDebitInternetMinMbps.set(
        this.readNumber(params.get('debitInternetMinMbps')) ?? null,
      );

      this.selectedGarage.set(params.get('garage') === 'true');

      this.selectedJardin.set(params.get('jardin') === 'true');

      this.selectedTerrasse.set(params.get('terrasse') === 'true');

      this.selectedParking.set(params.get('parking') === 'true');

      this.selectedBalcon.set(params.get('balcon') === 'true');

      this.selectedAscenseur.set(params.get('ascenseur') === 'true');

      this.selectedPiscine.set(params.get('piscine') === 'true');

      this.loadResults();
    });
  }

  private readNumber(value: string | null): number | undefined {
    if (value === null || value.trim() === '') {
      return undefined;
    }

    const parsed = Number(value);

    return Number.isFinite(parsed) && parsed >= 0 ? parsed : undefined;
  }

  private readId(value: string | null): number | null {
    const id = this.readNumber(value);

    if (id === undefined || !Number.isInteger(id) || id <= 0) {
      return null;
    }

    return id;
  }

  private normalizeLabel(value: string): string {
    return value
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .trim()
      .toLowerCase();
  }

  private findOptionId(options: PropertySearchOption[], label: string): number {
    const normalizedLabel = this.normalizeLabel(label);

    const option = options.find((item) => this.normalizeLabel(item.libelle) === normalizedLabel);

    if (!option) {
      throw new Error(`Option de recherche introuvable : ${label}`);
    }

    return option.id;
  }

  private readPage(value: string | null): number {
    const page = this.readNumber(value);

    return page !== undefined && Number.isSafeInteger(page) && page >= 1 ? page : 1;
  }

  private isSort(value: string | null): value is SearchSort {
    return (
      value === 'id-desc' ||
      value === 'prix-asc' ||
      value === 'prix-desc' ||
      value === 'surface-desc'
    );
  }

  private buildSearchQuery(options: PropertySearchOptionsResponse): PropertySearchQuery {
    const params = this.route.snapshot.queryParamMap;

    const query: PropertySearchQuery = {
      page: this.readPage(params.get('page')),
      taillePage: this.pageSize,
      tri: this.selectedSort(),
      ...readSearchLocation(this.appliedLocation()),
    };

    const debitInternetMinMbps = this.selectedDebitInternetMinMbps();
    if (debitInternetMinMbps !== null) {
      query.debitInternetMinMbps = debitInternetMinMbps;
    }

    const budgetMax = this.readNumber(params.get('budgetMax'));

    if (budgetMax !== undefined) {
      query.prixMax = budgetMax;
    }

    const bedrooms = this.readNumber(params.get('bedrooms'));

    if (bedrooms !== undefined && Number.isInteger(bedrooms)) {
      query.nbChambresMin = bedrooms;
    }

    const minArea = this.readNumber(params.get('minArea'));

    if (minArea !== undefined) {
      query.surfaceMin = minArea;
    }

    const transactionType = params.get('transactionType');

    if (transactionType === 'sale') {
      query.typeTransactionId = this.findOptionId(options.typesTransactions, 'Vente');
    } else if (transactionType === 'rent') {
      query.typeTransactionId = this.findOptionId(options.typesTransactions, 'Location');
    } else if (transactionType) {
      throw new Error(`Type de transaction non pris en charge : ${transactionType}`);
    }

    const propertyType = params.get('propertyType');

    const propertyTypeLabels: Record<string, string> = {
      house: 'Maison',
      apartment: 'Appartement',
      land: 'Terrain',
    };

    if (propertyType && propertyType !== 'all') {
      const label = propertyTypeLabels[propertyType];

      if (!label) {
        throw new Error(`Type de bien non pris en charge : ${propertyType}`);
      }

      query.typeBienId = this.findOptionId(options.typesBiens, label);
    }

    const peb = params.get('peb');

    if (peb && peb !== 'any') {
      query.pebBienId = this.findOptionId(options.pebs, peb);
    }

    const etatId = this.readId(params.get('etatId'));

    if (etatId !== null) {
      query.etatId = etatId;
    }

    if (params.get('garage') === 'true') {
      query.garage = true;
    }

    if (params.get('jardin') === 'true') {
      query.jardin = true;
    }

    if (params.get('terrasse') === 'true') {
      query.terrasse = true;
    }

    if (params.get('parking') === 'true') {
      query.parking = true;
    }

    if (params.get('balcon') === 'true') {
      query.balcon = true;
    }

    if (params.get('ascenseur') === 'true') {
      query.ascenseur = true;
    }

    if (params.get('piscine') === 'true') {
      query.piscine = true;
    }

    return query;
  }

  loadResults(): void {
    this.currentRequest?.unsubscribe();
    this.listScrollRequest?.unsubscribe();
    this.listHighlight?.cancel();
    this.listHighlight = undefined;
    this.listJumpPropertyId.set(null);

    this.advertiserRequest?.unsubscribe();

    this.advertisers.set(new Map());

    this.loading.set(true);

    this.error.set(null);

    this.appliedRadiusInvalid.set(false);
    this.searchArea.set(null);

    const radius = this.selectedRadiusKm();
    this.currentRequest = forkJoin({
      options: this.optionsService.getOptions(),
      center: radius === null
        ? of(null)
        : this.searchService.findMunicipalityCenter(readSearchLocation(this.appliedLocation())),
    })
      .pipe(
        switchMap(({ options, center }) => {
          this.filterOptions.set(options);

          const query = this.buildSearchQuery(options);

          const provinceIds = this.selectedProvinceIds();
          const area = radius === null ? null : createSearchArea(center, radius);
          this.searchArea.set(area);

          if (radius !== null && area === null) {
            this.appliedRadiusInvalid.set(true);
            this.filtersOpen.set(true);
            return of({
              response: { biens: [], total: 0, page: 1, taillePage: this.pageSize, nombrePages: 0 },
              query: {},
            });
          }

          if (area) {
            delete query.localite;
            delete query.codePostal;
          }

          return searchByProvinces(
            query,

            provinceIds,

            options.provinces,

            (request) => this.searchService.search(request),

            area ? (property) => matchesSearchRadius(property, area) : undefined,
          ).pipe(
            map((response) => ({
              response,

              query,
            })),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ response, query }) => {
          this.appliedSearchQuery.set(query);
          this.results.set(response.biens.map(mapPropertySearchResult));

          this.total.set(response.total);

          this.currentPage.set(response.page);
          this.totalPages.set(response.nombrePages);

          this.selectedPropertyId.set(this.mapProperties()[0]?.id ?? null);

          this.loading.set(false);
          this.loadAdvertisers(this.results());
        },

        error: (error) => {
          console.error('Erreur lors de la recherche des biens :', error);

          this.results.set([]);
          this.total.set(0);
          this.totalPages.set(0);
          this.selectedPropertyId.set(null);
          this.appliedSearchQuery.set({});
          this.error.set('Impossible de charger les biens immobiliers. Veuillez réessayer.');

          this.loading.set(false);
        },
      });
  }

  onSearchRequested(params: Params): void {
    const debitInternet = this.advancedFilters?.form.controls.debitInternetMinMbps;
    if (debitInternet?.invalid) {
      debitInternet.markAsTouched();
      this.filtersOpen.set(true);
      return;
    }

    const filters = this.advancedFilters?.getFilters();
    const radiusKm = filters ? filters.radiusKm : this.selectedRadiusKm();
    const location = typeof params['location'] === 'string'
      ? params['location'].trim()
      : params['location'] === null ? '' : this.appliedLocation();

    if (radiusKm !== null && location === '') {
      this.radiusValidationError.set(true);
      this.filtersOpen.set(true);
      return;
    }

    this.radiusValidationError.set(false);

    const advancedParams: Params = filters
      ? {
          provinceId: filters.provinceIds.length > 0 ? filters.provinceIds : null,
          radiusKm: filters.radiusKm,
          etatId: filters.etatId,
          debitInternetMinMbps: filters.debitInternetMinMbps,
          garage: filters.garage ? 'true' : null,
          parking: filters.parking ? 'true' : null,
          jardin: filters.jardin ? 'true' : null,
          terrasse: filters.terrasse ? 'true' : null,
          balcon: filters.balcon ? 'true' : null,
          ascenseur: filters.ascenseur ? 'true' : null,
          piscine: filters.piscine ? 'true' : null,
        }
      : {};

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { ...params, ...advancedParams, radiusKm, page: null },
      queryParamsHandling: 'merge',
    });
  }

  toggleFilters(): void {
    this.filtersOpen.update((value) => !value);
  }

  clearSearch(toolbar: PropertySearchResultsToolbarComponent): void {
    this.radiusValidationError.set(false);
    toolbar.resetDraft();
    this.advancedFilters?.resetDraft();

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { tri: this.route.snapshot.queryParamMap.get('tri') },
      queryParamsHandling: 'replace',
    });
  }

  onDetailsRequested(propertyId: number): void {
    const query = this.appliedSearchQuery();
    void this.router.navigate(['/properties', propertyId], {
      state: {
        propertySearchContext: {
          propertyId,
          query,
          peb: query.pebBienId ? this.route.snapshot.queryParamMap.get('peb') : null,
        } satisfies PropertyDetailSearchContext,
      },
    });
  }

  selectPropertyFromMap(propertyId: number): void {
    this.listScrollRequest?.unsubscribe();
    this.listJumpPropertyId.set(null);
    this.selectedPropertyId.set(propertyId);
  }

  showPropertyInList(event: MouseEvent, propertyId: number): void {
    if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

    const item = this.document.getElementById(`property-result-${propertyId}`);
    if (!item) return;

    event.preventDefault();
    this.listJumpPropertyId.set(propertyId);
    this.listScrollRequest?.unsubscribe();
    this.listHighlight?.cancel();

    const reducedMotion = this.document.defaultView?.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false;
    if (!reducedMotion) {
      // L’absence de mouvement et les navigateurs sans scrollend passent par le délai d’inactivité.
      this.listScrollRequest = merge(
        fromEvent(this.document, 'scrollend'),
        fromEvent(this.document, 'scroll').pipe(startWith(null), debounceTime(120)),
      ).pipe(
        take(1),
        takeUntilDestroyed(this.destroyRef),
      ).subscribe(() => this.highlightListItem(item, false));
    }

    item.scrollIntoView({
      behavior: reducedMotion ? 'instant' : 'smooth',
      block: 'center',
      inline: 'nearest',
    });

    if (reducedMotion) this.highlightListItem(item, true);
  }

  private highlightListItem(item: HTMLElement, reducedMotion: boolean): void {
    item.focus({ preventScroll: true });

    const shadow = '0 0 0 3px #6c2d6b, 0 0 0 7px rgb(108 45 107 / 18%)';
    const clearShadow = '0 0 0 3px transparent, 0 0 0 7px transparent';
    this.listHighlight = item.animate?.([
      { boxShadow: shadow },
      { boxShadow: shadow, offset: reducedMotion ? 1 : 0.625 },
      ...(reducedMotion ? [] : [{ boxShadow: clearShadow }]),
    ], { duration: reducedMotion ? 500 : 800 });
  }

  onSortChange(value: string): void {
    if (!this.isSort(value)) return;

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        tri: value === 'id-desc' ? null : value,
        page: null,
      },
      queryParamsHandling: 'merge',
    });
  }

  goToPage(page: number): void {
    if (
      !Number.isSafeInteger(page) ||
      page < 1 ||
      page > this.totalPages() ||
      page === this.currentPage()
    )
      return;

    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        page: page === 1 ? null : page,
      },
      queryParamsHandling: 'merge',
    });
  }

  setViewMode(mode: 'list' | 'grid'): void {
    this.viewMode.set(mode);
  }

  // ==========================================
  // CHARGEMENT DES ANNONCEURS
  // ==========================================

  private loadAdvertisers(properties: readonly PropertySearchResult[]): void {
    this.advertiserRequest?.unsubscribe();

    this.advertisers.set(new Map());

    this.advertiserRequest = from(properties)
      .pipe(
        mergeMap(
          (property) =>
            this.propertyDetailApi.getById(property.id).pipe(
              map((detail) => ({
                propertyId: property.id,

                advertiser:
                  detail.id === property.id ? mapPropertyAdvertiser(detail.vendeur) : null,
              })),

              catchError(() =>
                of({
                  propertyId: property.id,

                  advertiser: null,
                }),
              ),
            ),

          4,
        ),

        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ propertyId, advertiser }) => {
        if (!advertiser) {
          return;
        }

        this.advertisers.update((current) => {
          const next = new Map(current);

          next.set(propertyId, advertiser);

          return next;
        });
      });
  }
}
