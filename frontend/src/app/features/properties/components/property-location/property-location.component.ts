import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { PropertyMapComponent } from '../../../../shared/properties/components/property-map/property-map.component';
import { mapPropertyToMarker } from '../../../../shared/properties/mappers/property-map.mapper';
import type { BienDetailResponseDto } from '../../data-access/property-detail-response.model';

@Component({
  selector: 'app-property-location',
  imports: [PropertyMapComponent, TranslatePipe],
  templateUrl: './property-location.component.html',
  styleUrl: './property-location.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyLocationComponent {
  readonly property = input.required<Pick<BienDetailResponseDto,
    'id' | 'titre' | 'prix' | 'localite' | 'codePostal' | 'images' | 'province' | 'region'
    | 'adresseConfidentielle' | 'position' | 'positionApproximative'>>();

  readonly markers = computed(() => {
    const property = this.property();
    const marker = mapPropertyToMarker({
      id: property.id,
      title: property.titre,
      price: property.prix,
      city: property.localite,
      postalCode: String(property.codePostal),
      imageUrl: property.images[0]?.url ?? '',
    }, {
      province: property.province,
      region: property.region,
      addressConfidential: property.adresseConfidentielle,
      position: property.position,
      positionApproximative: property.positionApproximative,
    });

    return marker ? [marker] : [];
  });
}
