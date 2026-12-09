import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  ElementRef,
  HostListener,
  effect,
  input,
  inject,
  viewChild,
} from '@angular/core';

import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { TranslatePipe } from '@ngx-translate/core';

import { PropertySearchOptionsResponse } from '../../models/property-search-options.model';

import { SEARCH_RADIUS_OPTIONS, readSearchRadius } from '../../utils/property-radius-search';
import type { SearchRadiusKm } from '../../utils/property-radius-search';

// ==========================================
// MODÈLE DES FILTRES AVANCÉS
// ==========================================

export interface PropertySearchAdvancedFilters {
  provinceIds: number[];

  radiusKm: SearchRadiusKm | null;

  etatId: number | null;

  debitInternetMinMbps: number | null;

  garage: boolean;
  jardin: boolean;
  terrasse: boolean;

  parking: boolean;
  balcon: boolean;
  ascenseur: boolean;
  piscine: boolean;
}

@Component({
  selector: 'app-property-search-advanced-filters',

  standalone: true,

  imports: [ReactiveFormsModule, TranslatePipe],

  templateUrl: './property-search-advanced-filters.component.html',

  styleUrl: './property-search-advanced-filters.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertySearchAdvancedFiltersComponent {
  // ==========================================
  // OPTIONS FOURNIES PAR LE BACKEND
  // ==========================================

  readonly options = input.required<PropertySearchOptionsResponse>();

  // ==========================================
  // VALEURS INITIALES
  // ==========================================

  readonly initialProvinceIds = input<readonly number[]>([]);

  readonly initialRadiusKm = input<SearchRadiusKm | null>(null);

  readonly radiusOptions = SEARCH_RADIUS_OPTIONS;

  private readonly changeDetectorRef = inject(ChangeDetectorRef);

  readonly initialEtatId = input<number | null>(null);

  readonly initialDebitInternetMinMbps = input<number | null>(null);

  readonly initialGarage = input(false);

  readonly initialJardin = input(false);

  readonly initialTerrasse = input(false);

  readonly initialParking = input(false);

  readonly initialBalcon = input(false);

  readonly initialAscenseur = input(false);

  readonly initialPiscine = input(false);

  // ==========================================
  // MENU DÉROULANT DES PROVINCES
  // ==========================================

  private readonly provinceMenu = viewChild<ElementRef<HTMLDetailsElement>>('provinceMenu');

  // ==========================================
  // FORMULAIRE
  // ==========================================

  readonly form = new FormGroup({
    provinceIds: new FormControl<number[]>([], {
      nonNullable: true,
    }),

    radiusKm: new FormControl<SearchRadiusKm | null>(null),

    etatId: new FormControl('', {
      nonNullable: true,
    }),

    debitInternetMinMbps: new FormControl<number | null>(
      null,

      Validators.min(0),
    ),

    garage: new FormControl(false, {
      nonNullable: true,
    }),

    jardin: new FormControl(false, {
      nonNullable: true,
    }),

    terrasse: new FormControl(false, {
      nonNullable: true,
    }),

    parking: new FormControl(false, {
      nonNullable: true,
    }),

    balcon: new FormControl(false, {
      nonNullable: true,
    }),

    ascenseur: new FormControl(false, {
      nonNullable: true,
    }),

    piscine: new FormControl(false, {
      nonNullable: true,
    }),
  });

  // ==========================================
  // SYNCHRONISATION DES VALEURS INITIALES
  // ==========================================

  constructor() {
    effect(() => {
      this.form.patchValue(
        {
          provinceIds: [...this.initialProvinceIds()],

          radiusKm: this.initialRadiusKm(),

          etatId: this.initialEtatId()?.toString() ?? '',

          debitInternetMinMbps: this.initialDebitInternetMinMbps(),

          garage: this.initialGarage(),

          jardin: this.initialJardin(),

          terrasse: this.initialTerrasse(),

          parking: this.initialParking(),

          balcon: this.initialBalcon(),

          ascenseur: this.initialAscenseur(),

          piscine: this.initialPiscine(),
        },

        {
          emitEvent: false,
        },
      );

      this.changeDetectorRef.markForCheck();
    });
  }

  // ==========================================
  // SÉLECTION DES PROVINCES
  // ==========================================

  isProvinceSelected(provinceId: number): boolean {
    return this.form.controls.provinceIds.value.includes(provinceId);
  }

  toggleProvince(provinceId: number): void {
    const control = this.form.controls.provinceIds;

    const current = control.value;

    const next = current.includes(provinceId)
      ? current.filter((id) => id !== provinceId)
      : [...current, provinceId];

    control.setValue(next);

    control.markAsDirty();
  }

  clearProvinces(): void {
    this.form.controls.provinceIds.setValue([]);

    this.form.controls.provinceIds.markAsDirty();
  }

  // ==========================================
  // INTERACTIONS DU MENU DÉROULANT
  // ==========================================

  closeProvinceMenu(restoreFocus = false): void {
    const menu = this.provinceMenu()?.nativeElement;

    if (!menu?.open) {
      return;
    }

    menu.open = false;

    if (restoreFocus) {
      menu.querySelector('summary')?.focus();
    }
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    const menu = this.provinceMenu()?.nativeElement;

    if (!menu?.open || !(event.target instanceof Node)) {
      return;
    }

    if (!menu.contains(event.target)) {
      this.closeProvinceMenu();
    }
  }

  // ==========================================
  // RÉCUPÉRATION DES FILTRES
  // ==========================================

  private parseId(value: string): number | null {
    if (!value) {
      return null;
    }

    const id = Number(value);

    if (!Number.isInteger(id) || id <= 0) {
      return null;
    }

    return id;
  }

  getFilters(): PropertySearchAdvancedFilters {
    const values = this.form.getRawValue();

    return {
      ...values,

      provinceIds: [...values.provinceIds],

      radiusKm: readSearchRadius(values.radiusKm),

      etatId: this.parseId(values.etatId),
    };
  }

  // ==========================================
  // RÉINITIALISATION
  // ==========================================

  resetDraft(): void {
    this.form.reset();
    this.closeProvinceMenu();
    this.changeDetectorRef.markForCheck();
  }
}
