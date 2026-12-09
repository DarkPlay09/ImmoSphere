import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { TranslatePipe } from '@ngx-translate/core';

import { PebBadgeComponent } from '../../../../shared/properties/components/peb-badge/peb-badge.component';

import { PebRating, parsePebRating } from '../../../../shared/properties/models/peb-rating.model';

import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';

// ==========================================
// MODÈLES DE PRÉSENTATION
// ==========================================

interface EnergyScaleStep {
  readonly label: string;
  readonly range: string;
  readonly color: string;
  readonly rating: PebRating;
  readonly min: number | null;
  readonly max: number | null;
}

interface EnergyScaleMarker {
  readonly rating: PebRating;
  readonly position: number;
}

// ==========================================
// CONFIGURATION GÉOGRAPHIQUE
// ==========================================

const WALLONIAN_PROVINCES = new Set([
  'brabant wallon',
  'waals-brabant',
  'waals brabant',
  'hainaut',
  'henegouwen',
  'liege',
  'luik',
  'luttich',
  'luxembourg',
  'luxemburg',
  'namur',
  'namen',
]);

// ==========================================
// ÉCHELLE ÉNERGÉTIQUE WALLONNE
// ==========================================

const ENERGY_SCALE: readonly EnergyScaleStep[] = [
  {
    label: 'A++',
    range: '≤ 0',
    color: '#006b2e',
    rating: 'A++',
    min: null,
    max: 0,
  },
  {
    label: 'A+',
    range: '0–45',
    color: '#00823b',
    rating: 'A+',
    min: 0,
    max: 45,
  },
  {
    label: 'A',
    range: '45–85',
    color: '#059669',
    rating: 'A',
    min: 45,
    max: 85,
  },
  {
    label: 'B',
    range: '85–170',
    color: '#65a30d',
    rating: 'B',
    min: 85,
    max: 170,
  },
  {
    label: 'C',
    range: '170–255',
    color: '#a3b800',
    rating: 'C',
    min: 170,
    max: 255,
  },
  {
    label: 'D',
    range: '255–340',
    color: '#eab308',
    rating: 'D',
    min: 255,
    max: 340,
  },
  {
    label: 'E',
    range: '340–425',
    color: '#f97316',
    rating: 'E',
    min: 340,
    max: 425,
  },
  {
    label: 'F',
    range: '425–510',
    color: '#dc2626',
    rating: 'F',
    min: 425,
    max: 510,
  },
  {
    label: 'G',
    range: '> 510',
    color: '#991b1b',
    rating: 'G',
    min: 510,
    max: null,
  },
];

@Component({
  selector: 'app-property-energy-certificate',

  imports: [PebBadgeComponent, TranslatePipe],

  templateUrl: './property-energy-certificate.component.html',

  styleUrl: './property-energy-certificate.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyEnergyCertificateComponent {
  readonly property = input.required<BienDetailResponseDto>();

  readonly scale = ENERGY_SCALE;

  // ==========================================
  // DONNÉES DU CERTIFICAT
  // ==========================================

  readonly certificateNumber = computed(
    () => this.property().caracteristiques.numeroPeb?.trim() ?? '',
  );

  readonly consumption = computed(() => this.property().caracteristiques.consommationEnergie);

  readonly rating = computed(() => parsePebRating(this.property().peb));

  readonly hasConsumption = computed(() => {
    const consumption = this.consumption();

    return Number.isFinite(consumption) && consumption > 0;
  });

  // ==========================================
  // VALIDATION GÉOGRAPHIQUE
  // ==========================================

  readonly canDisplayScale = computed(() => {
    const province = this.property()
      .province?.trim()
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '');

    return WALLONIAN_PROVINCES.has(province ?? '');
  });

  // ==========================================
  // POSITION DU REPÈRE
  // ==========================================

  readonly marker = computed<EnergyScaleMarker | null>(() => {
    if (!this.hasConsumption() || !this.canDisplayScale()) {
      return null;
    }

    const consumption = this.consumption();

    const step = this.scale.find(
      (item) =>
        (item.min === null || consumption > item.min) &&
        (item.max === null || consumption <= item.max),
    );

    if (!step || step.rating !== this.rating()) {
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

    return this.scale.some((step) => step.rating === rating) ? rating : null;
  });

  // ==========================================
  // CLASSE ÉNERGÉTIQUE ACTIVE
  // ==========================================

  isActive(rating: PebRating): boolean {
    return this.rating() === rating;
  }
}
