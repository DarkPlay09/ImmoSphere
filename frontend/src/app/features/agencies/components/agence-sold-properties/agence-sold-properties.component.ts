import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgenceSoldProperty } from '../../models/agence.model';

const PROPERTY_TYPE_KEYS: Record<string, string> = {
  maison: 'agences.detail.soldProperties.types.house',
  appartement: 'agences.detail.soldProperties.types.apartment',
  studio: 'agences.detail.soldProperties.types.studio',
  villa: 'agences.detail.soldProperties.types.villa',
  terrain: 'agences.detail.soldProperties.types.land',
  commercebureau: 'agences.detail.soldProperties.types.commercial',
};

export interface SoldPropertyCardView {
  readonly id: number;
  readonly title: string;
  readonly imageSrc: string | null;
  readonly propertyType: string;
  readonly typeKey: string | null;
  readonly city: string;
}

export function resolveSoldPropertyTypeKey(propertyType: string): string | null {
  const normalized = propertyType
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-zA-Z0-9]/g, '')
    .toLowerCase();
  return PROPERTY_TYPE_KEYS[normalized] ?? null;
}

/**
 * Section « Biens vendus récemment » de la fiche publique d'une agence (UC37, US 37.2).
 * Affiche photo, titre, type et commune des derniers biens vendus, sans prix ni adresse exacte.
 */
@Component({
  selector: 'app-agence-sold-properties',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agence-sold-properties.component.html',
  styleUrl: './agence-sold-properties.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceSoldPropertiesComponent {
  readonly properties = input.required<readonly AgenceSoldProperty[]>();

  readonly cards = computed<SoldPropertyCardView[]>(() =>
    this.properties().map((property) => ({
      id: property.id,
      title: property.title,
      imageSrc: resolveApiImageUrl(property.imageUrl ?? null),
      propertyType: property.propertyType,
      typeKey: resolveSoldPropertyTypeKey(property.propertyType),
      city: property.city,
    })),
  );
}
