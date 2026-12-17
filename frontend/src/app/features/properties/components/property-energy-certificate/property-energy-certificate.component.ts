import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import { PebRating, parsePebRating } from '../../../../shared/properties/models/peb-rating.model';
import {
  findPebStep,
  getPebScale,
  pebRegionFromProvince,
} from '../../../../shared/properties/models/peb-scale.model';

import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';

// ==========================================
// MODÈLES DE PRÉSENTATION
// ==========================================

interface EnergyScaleMarker {
  readonly rating: PebRating;
  readonly position: number;
}

@Component({
  selector: 'app-property-energy-certificate',

  imports: [PebBadgeComponent, TranslatePipe],

  templateUrl: './property-energy-certificate.component.html',

  styleUrl: './property-energy-certificate.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyEnergyCertificateComponent {
  readonly property = input.required<BienDetailResponseDto>();

  readonly region = computed(() =>
    this.property().region ?? pebRegionFromProvince(this.property().province));

  readonly scale = computed(() => getPebScale(this.region()));

  readonly titleKey = computed(() => {
    const region = this.region();
    return region
      ? `propertyDetail.energyCertificate.titles.${region}`
      : 'propertyDetail.energyCertificate.title';
  });

  // ==========================================
  // DONNÉES DU CERTIFICAT
  // ==========================================

  readonly certificateNumber = computed(
    () => this.property().caracteristiques.numeroPeb?.trim() ?? '',
  );

  readonly consumption = computed(() => this.property().caracteristiques.consommationEnergie);

  private readonly storedRating = computed(() => parsePebRating(this.property().peb));

  readonly consumptionStep = computed(() => {
    const consumption = this.consumption();
    return typeof consumption === 'number' && Number.isFinite(consumption)
      ? findPebStep(this.region(), consumption)
      : undefined;
  });

  readonly hasConsumption = computed(() => {
    const consumption = this.consumption();
    if (typeof consumption !== 'number' || !Number.isFinite(consumption)) {
      return false;
    }
    return consumption !== 0
      || this.consumptionStep()?.rating === this.storedRating();
  });

  readonly rating = computed(() =>
    this.hasConsumption()
      ? this.consumptionStep()?.rating ?? this.storedRating()
      : this.storedRating());

  readonly hasPebInformation = computed(() =>
    Boolean(this.rating())
      || this.hasConsumption()
      || this.certificateNumber().length > 0
      || Boolean(this.property().documentPeb));

  // ==========================================
  // VALIDATION GÉOGRAPHIQUE
  // ==========================================

  readonly canDisplayScale = computed(() => {
    const property = this.property();
    return this.region() !== null
      && property.codePostal > 0
      && property.localite.trim().length > 0;
  });

  // ==========================================
  // POSITION DU REPÈRE
  // ==========================================

  readonly marker = computed<EnergyScaleMarker | null>(() => {
    if (!this.hasConsumption() || !this.canDisplayScale()) {
      return null;
    }

    const consumption = this.consumption();
    if (typeof consumption !== 'number') {
      return null;
    }

    const step = this.consumptionStep();

    if (!step) {
      return null;
    }

    if (step.min === null || step.max === null) {
      return {
        rating: step.rating,
        position: 50,
      };
    }

    return {
      rating: step.rating,

      position: ((consumption - step.min) / (step.max - step.min)) * 100,
    };
  });

  // ==========================================
  // REPÈRE DE CLASSE SANS CONSOMMATION
  // ==========================================

  readonly classMarker = computed<PebRating | null>(() => {
    if (!this.canDisplayScale() || this.hasConsumption()) {
      return null;
    }

    const rating = this.rating();

    if (!rating) {
      return null;
    }

    return this.scale().some((step) => step.rating === rating) ? rating : null;
  });

  // ==========================================
  // CLASSE ÉNERGÉTIQUE ACTIVE
  // ==========================================

  isActive(rating: PebRating): boolean {
    return this.rating() === rating;
  }
}
