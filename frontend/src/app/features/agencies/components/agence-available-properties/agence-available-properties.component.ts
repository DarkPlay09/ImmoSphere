import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgenceAvailableProperty } from '../../models/agence.model';
import { resolveListedPropertyTypeKey } from '../../utils/agence-labels';

const PRICE_FORMATTER = new Intl.NumberFormat('fr-BE', { maximumFractionDigits: 0 });

export interface AvailablePropertyCardView {
  readonly id: number;
  readonly title: string;
  readonly imageSrc: string | null;
  readonly formattedPrice: string | null;
  readonly isRent: boolean;
  readonly propertyType: string;
  readonly typeKey: string | null;
  readonly location: string;
}

export function formatAvailablePropertyPrice(price: number | undefined): string | null {
  if (price === undefined || price === null || !Number.isFinite(price)) {
    return null;
  }
  return `${PRICE_FORMATTER.format(price)} €`;
}

export function formatAvailablePropertyLocation(city: string, postalCode?: string): string {
  return [city.trim(), postalCode?.trim()].filter(Boolean).join(' ');
}

/**
 * Section « Biens en vente » de la fiche publique d'une agence (UC37, KAN-454).
 * Imite visuellement `property-card` et redirige vers la fiche détaillée de chaque bien.
 */
@Component({
  selector: 'app-agence-available-properties',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './agence-available-properties.component.html',
  styleUrl: './agence-available-properties.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceAvailablePropertiesComponent {
  readonly properties = input.required<readonly AgenceAvailableProperty[]>();

  readonly cards = computed<AvailablePropertyCardView[]>(() =>
    this.properties().map((property) => ({
      id: property.id,
      title: property.title,
      imageSrc: resolveApiImageUrl(property.imageUrl ?? null),
      formattedPrice: formatAvailablePropertyPrice(property.price),
      isRent: property.transactionType === 'rent',
      propertyType: property.propertyType,
      typeKey: resolveListedPropertyTypeKey(property.propertyType),
      location: formatAvailablePropertyLocation(property.city, property.postalCode),
    })),
  );
}
