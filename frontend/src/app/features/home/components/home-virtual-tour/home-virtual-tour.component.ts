import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, map, of, switchMap, tap } from 'rxjs';

import { PropertyVirtualTourComponent } from '../../../../shared/properties/components/property-virtual-tour/property-virtual-tour.component';
import { PropertyDetailApiService } from '../../../properties/data-access/property-detail-api.service';
import type { BienDetailResponseDto } from '../../../properties/data-access/property-detail-response.model';
import { HomePropertiesApiService } from '../../data-access/home-properties-api.service';

const FEATURED_PROPERTY_TITLE = 'Villa de prestige au bord de l’eau à Liège (démo)';

@Component({
  selector: 'app-home-virtual-tour',
  imports: [TranslatePipe, PropertyVirtualTourComponent],
  templateUrl: './home-virtual-tour.component.html',
  styleUrl: './home-virtual-tour.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomeVirtualTourComponent {
  private readonly homePropertiesApi = inject(HomePropertiesApiService);
  private readonly propertyDetailApi = inject(PropertyDetailApiService);

  readonly loading = signal(true);
  readonly error = signal(false);

  readonly property = toSignal(
    this.homePropertiesApi.getProperties().pipe(
      map(
        (properties) =>
          properties.find((property) => property.title === FEATURED_PROPERTY_TITLE) ??
          properties.find((property) => property.isVisit360) ??
          null,
      ),
      switchMap((property) =>
        property ? this.propertyDetailApi.getById(property.id) : of(null),
      ),
      tap(() => this.loading.set(false)),
      catchError((error) => {
        console.error('Erreur lors du chargement de la visite 360 mise en avant :', error);
        this.error.set(true);
        this.loading.set(false);
        return of(null as BienDetailResponseDto | null);
      }),
    ),
    { initialValue: null as BienDetailResponseDto | null },
  );
}
