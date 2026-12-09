import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { RouterLink } from '@angular/router';

import { TranslatePipe } from '@ngx-translate/core';

import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';

import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';

import type { NotaryCaseDetail } from '../../models/notary-case-detail.model';

import { formatClientAssociationDate } from '../../pages/notary-clients/notary-clients-view';

import {
  NOTARY_CASE_INFORMATION_KEYS,
  NOTARY_CASE_INFORMATION_ICONS,
  formatCaseInformationNumber,
  formatCaseAgreedPrice,
  resolveCaseProgress,
} from './notary-case-information-view';

// ==========================================
// CARACTÉRISTIQUES AFFICHÉES
// ==========================================

interface InformationFeature {
  id: string;

  labelKey: string;

  value: string;

  valueKey?: string;

  valueParams?: Record<string, string | number>;

  iconSrc?: string;

  wide?: boolean;

  accent?: boolean;

  large?: boolean;

  dot?: boolean;
}

@Component({
  selector: 'app-notary-case-information',

  standalone: true,

  imports: [RouterLink, TranslatePipe, SectionCardComponent, AvatarComponent, StatusBadgeComponent],

  templateUrl: './notary-case-information.component.html',

  styleUrl: './notary-case-information.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryCaseInformationComponent {
  readonly keys = NOTARY_CASE_INFORMATION_KEYS;

  readonly icons = NOTARY_CASE_INFORMATION_ICONS;

  // ==========================================
  // DONNÉES FOURNIES PAR LA PAGE PARENTE
  // ==========================================

  readonly caseData = input<NotaryCaseDetail | null>(null);

  readonly preview = input(false);

  readonly locale = input('fr-BE');

  readonly detailRoute = input.required<string>();

  readonly documentsQueryParams = input.required<Record<string, string | null>>();

  // ==========================================
  // DONNÉES AFFICHÉES
  // ==========================================

  readonly information = computed(() =>
    this.preview() ? null : (this.caseData()?.information ?? null),
  );

  readonly property = computed(() => this.information()?.property ?? null);

  readonly legal = computed(() => this.information()?.legal ?? null);

  readonly reference = computed(() =>
    this.preview() ? '—' : this.legal()?.internalReference || this.caseData()?.reference || '—',
  );

  readonly openedAt = computed(() =>
    formatClientAssociationDate(
      this.legal()?.openedAt ?? null,

      this.locale(),
    ),
  );

  // ==========================================
  // FORMATAGE
  // ==========================================

  readonly number = (value: number | null | undefined): string =>
    formatCaseInformationNumber(
      value,

      this.locale(),
    );

  readonly price = (value: number | null | undefined): string =>
    formatCaseAgreedPrice(
      value,

      this.locale(),
    );

  // ==========================================
  // CARACTÉRISTIQUES DU BIEN
  // ==========================================

  readonly features = computed<readonly InformationFeature[]>(() => {
    const property = this.property();

    const floor = this.preview() ? null : (this.caseData()?.property.floor ?? null);

    const area = this.number(property?.livingArea);

    const bedrooms = this.number(property?.bedrooms);

    const bathrooms = this.number(property?.bathrooms);

    const toilets = this.number(property?.toilets);

    const terrace = this.number(property?.terraceArea);

    const items: InformationFeature[] = [
      {
        id: 'propertyType',

        labelKey: `${this.keys}.features.propertyType`,

        value: property?.propertyTypeLabel || '—',
      },
      {
        id: 'actNature',

        labelKey: `${this.keys}.features.actNature`,

        value: property?.actNatureLabel || '—',

        accent: true,
      },
      {
        id: 'price',

        labelKey: `${this.keys}.features.${property?.agreedPrice != null ? 'price' : 'listedPrice'}`,

        value: this.price(property?.agreedPrice ?? this.caseData()?.property.price),

        large: true,
      },
      {
        id: 'livingArea',

        labelKey: `${this.keys}.features.livingArea`,

        value: area,

        valueKey: area !== '—' ? `${this.keys}.values.area` : undefined,

        valueParams: {
          value: area,
        },
      },
      {
        id: 'bedrooms',

        labelKey: `${this.keys}.features.bedrooms`,

        value: bedrooms,

        valueKey:
          bedrooms !== '—'
            ? `${this.keys}.values.${
                property?.bedrooms === 1 ? 'bedroomSingle' : 'bedroomMultiple'
              }`
            : undefined,

        valueParams: {
          value: bedrooms,
        },

        iconSrc: `${this.icons}/bedroom.svg`,
      },
      {
        id: 'bathrooms',

        labelKey: `${this.keys}.features.bathrooms`,

        value: '—',

        valueKey:
          bathrooms !== '—' || toilets !== '—' ? `${this.keys}.values.bathrooms` : undefined,

        valueParams: {
          bathrooms,

          toilets,
        },

        iconSrc: `${this.icons}/bathroom.svg`,
      },
      {
        id: 'floor',

        labelKey: `${this.keys}.features.floor`,

        value: this.number(floor),

        valueKey: floor !== null ? `${this.keys}.values.floor` : undefined,

        valueParams: {
          floor: this.number(floor),

          total: this.number(property?.totalFloors),
        },

        iconSrc: `${this.icons}/floor.svg`,
      },
      {
        id: 'terrace',

        labelKey: `${this.keys}.features.terrace`,

        value: terrace,

        valueKey: terrace !== '—' ? `${this.keys}.values.area` : undefined,

        valueParams: {
          value: terrace,
        },

        iconSrc: `${this.icons}/terrace.svg`,
      },
      {
        id: 'constructionYear',

        labelKey: `${this.keys}.features.constructionYear`,

        value:
          typeof property?.constructionYear === 'number' &&
          Number.isSafeInteger(property.constructionYear)
            ? String(property.constructionYear)
            : '—',
      },
      {
        id: 'availability',

        labelKey: `${this.keys}.features.availability`,

        value: property?.availabilityLabel || '—',

        wide: true,

        dot: Boolean(property?.availabilityLabel),
      },
      {
        id: 'parking',

        labelKey: `${this.keys}.features.parking`,

        value: property?.parkingLabel || '—',
      },
    ];

    if (property?.conditionLabel) {
      items.push({
        id: 'condition',

        labelKey: `${this.keys}.features.condition`,

        value: property.conditionLabel,
      });
    }

    return items;
  });

  // ==========================================
  // DESCRIPTION ET ÉQUIPEMENTS
  // ==========================================

  readonly equipment = computed(() => this.property()?.equipment ?? null);

  readonly publicListingId = computed(() => this.property()?.publicListingId?.trim() || null);

  // ==========================================
  // DOCUMENTS DISPONIBLES
  // ==========================================

  readonly documentCount = computed(() =>
    this.preview() ? null : (this.caseData()?.documentCount ?? null),
  );

  // ==========================================
  // PROGRESSION DE L'ACTE
  // ==========================================

  readonly progress = computed(() => resolveCaseProgress(this.legal()?.progress?.percentage));

  readonly nextStep = computed(() => this.legal()?.progress?.nextStepLabel || null);
}
