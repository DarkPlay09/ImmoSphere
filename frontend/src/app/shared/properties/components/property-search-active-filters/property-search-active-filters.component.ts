import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';

import { ActivatedRoute, Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';

import { PropertySearchOptionsResponse } from '../../models/property-search-options.model';

import { readProvinceIds } from '../../utils/property-province-search';
import { readSearchRadius } from '../../utils/property-radius-search';
import { TranslatePipe } from '@ngx-translate/core';

type FilterKey =
  | 'transactionType'
  | 'location'
  | 'radiusKm'
  | 'propertyType'
  | 'budgetMax'
  | 'bedrooms'
  | 'minArea'
  | 'peb'
  | 'provinceId'
  | 'etatId'
  | 'debitInternetMinMbps'
  | 'garage'
  | 'jardin'
  | 'terrasse'
  | 'parking'
  | 'balcon'
  | 'ascenseur'
  | 'piscine';

interface SearchFilterChip {
  key: FilterKey;
  label: string;
  provinceId?: number;
  labelKey?: string;
  labelParams?: Record<string, number>;
}

@Component({
  selector: 'app-property-search-active-filters',
  standalone: true,

  imports: [TranslatePipe],

  templateUrl: './property-search-active-filters.component.html',
  styleUrl: './property-search-active-filters.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertySearchActiveFiltersComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly options = input<PropertySearchOptionsResponse | null>(null);

  private readonly queryParams = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  private readNumber(value: string | null): number | null {
    if (value === null || value.trim() === '') {
      return null;
    }

    const number = Number(value);

    if (!Number.isFinite(number) || number < 0) {
      return null;
    }

    return number;
  }

  private readId(value: string | null): number | null {
    const id = this.readNumber(value);

    if (id === null || !Number.isInteger(id) || id <= 0) {
      return null;
    }

    return id;
  }

  readonly chips = computed<SearchFilterChip[]>(() => {
    const params = this.queryParams();

    const chips: SearchFilterChip[] = [];

    const transaction = params.get('transactionType');

    if (transaction === 'sale') {
      chips.push({
        key: 'transactionType',
        label: 'À vendre',
      });
    } else if (transaction === 'rent') {
      chips.push({
        key: 'transactionType',
        label: 'À louer',
      });
    }

    const location = params.get('location')?.trim();

    if (location) {
      chips.push({
        key: 'location',
        label: `Localité : ${location}`,
      });
    }

    const radiusKm = readSearchRadius(params.get('radiusKm'));

    if (radiusKm !== null) {
      chips.push({
        key: 'radiusKm',
        label: `${radiusKm} km`,
        labelKey: 'propertyRadiusFilter.chip',
        labelParams: { radius: radiusKm },
      });
    }

    const propertyType = params.get('propertyType');

    const propertyLabels: Record<string, string> = {
      house: 'Maison',
      apartment: 'Appartement',
      land: 'Terrain',
    };

    if (propertyType && propertyType !== 'all') {
      chips.push({
        key: 'propertyType',
        label: propertyLabels[propertyType] ?? propertyType,
      });
    }

    const budgetMax = this.readNumber(params.get('budgetMax'));

    if (budgetMax !== null) {
      chips.push({
        key: 'budgetMax',
        label: `Max. ${budgetMax.toLocaleString('fr-BE')} €`,
      });
    }

    const bedrooms = this.readNumber(params.get('bedrooms'));

    if (bedrooms !== null && Number.isInteger(bedrooms)) {
      chips.push({
        key: 'bedrooms',
        label: `${bedrooms}+ chambres`,
      });
    }

    const minArea = this.readNumber(params.get('minArea'));

    if (minArea !== null) {
      chips.push({
        key: 'minArea',
        label: `Surface min. ${minArea} m²`,
      });
    }

    const peb = params.get('peb');

    if (peb && peb !== 'any') {
      chips.push({
        key: 'peb',
        label: `PEB ${peb}`,
      });
    }

    const provinceIds = readProvinceIds(params.getAll('provinceId'));

    for (const provinceId of provinceIds) {
      const province = this.options()?.provinces.find((option) => option.id === provinceId);

      if (!province) {
        continue;
      }

      chips.push({
        key: 'provinceId',

        label: province.libelle,

        provinceId,
      });
    }

    const etatId = this.readId(params.get('etatId'));

    if (etatId !== null) {
      const etat = this.options()?.etats.find((option) => option.id === etatId);

      chips.push({
        key: 'etatId',
        label: `État : ${etat?.libelle ?? etatId}`,
      });
    }

    const debitInternetMinMbps = this.readNumber(params.get('debitInternetMinMbps'));
    if (debitInternetMinMbps !== null) {
      chips.push({
        key: 'debitInternetMinMbps',
        label: `Internet ≥ ${debitInternetMinMbps.toLocaleString('fr-BE', { maximumFractionDigits: 20 })} Mbit/s`,
      });
    }

    const equipment: { key: FilterKey; label: string }[] = [
      { key: 'garage', label: 'Garage' },
      { key: 'parking', label: 'Parking' },
      { key: 'jardin', label: 'Jardin' },
      { key: 'terrasse', label: 'Terrasse' },
      { key: 'balcon', label: 'Balcon' },
      { key: 'ascenseur', label: 'Ascenseur' },
      { key: 'piscine', label: 'Piscine' },
    ];

    for (const filter of equipment) {
      if (params.get(filter.key) === 'true') {
        chips.push(filter);
      }
    }

    return chips;
  });

  // ==========================================
  // SUPPRESSION D'UN FILTRE
  // ==========================================

  removeFilter(
    key: FilterKey,

    provinceId?: number,
  ): void {
    if (key === 'location') {
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { location: null, radiusKm: null, page: null },
        queryParamsHandling: 'merge',
      });

      return;
    }

    if (key === 'provinceId' && provinceId !== undefined) {
      const remaining = readProvinceIds(this.queryParams().getAll('provinceId')).filter(
        (id) => id !== provinceId,
      );

      void this.router.navigate([], {
        relativeTo: this.route,

        queryParams: {
          provinceId: remaining.length > 0 ? remaining : null,

          page: null,
        },

        queryParamsHandling: 'merge',
      });

      return;
    }

    void this.router.navigate([], {
      relativeTo: this.route,

      queryParams: {
        [key]: null,

        page: null,
      },

      queryParamsHandling: 'merge',
    });
  }
}
