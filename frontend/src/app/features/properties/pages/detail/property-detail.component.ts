import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { PropertyDetailApiService } from '../../data-access/property-detail-api.service';
import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyAgentComponent } from '../../components/property-agent/property-agent.component';
import { PropertyCharacteristicsComponent } from '../../components/property-characteristics/property-characteristics.component';
import { PropertyAppointmentCardComponent } from '../../components/property-appointment-card/property-appointment-card.component';
import { PropertyConnectivityComponent } from '../../components/property-connectivity/property-connectivity.component';
import { PropertyDescriptionComponent } from '../../components/property-description/property-description.component';
import { PropertyEnergyCertificateComponent } from '../../components/property-energy-certificate/property-energy-certificate.component';
import { PropertyLoanSimulationComponent } from '../../components/property-loan-simulation/property-loan-simulation.component';
import { PropertyLocationComponent } from '../../components/property-location/property-location.component';
import { PropertyReviewsComponent } from '../../components/property-reviews/property-reviews.component';
import { PropertySummaryComponent } from '../../components/property-summary/property-summary.component';
import { PropertyVirtualTourComponent } from '../../../../shared/properties/components/property-virtual-tour/property-virtual-tour.component';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';
import { PropertyGalleryComponent } from '../../components/property-gallery/property-gallery.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { PropertyViewHistoryService } from '../../data-access/property-view-history.service';

type PropertyDetailState =
  | { status: 'loading' }
  | { status: 'success'; property: BienDetailResponseDto }
  | { status: 'not-found' }
  | { status: 'error' };

const LOADING_STATE: PropertyDetailState = {
  status: 'loading',
};

@Component({
  selector: 'app-property-detail',
  imports: [
    RouterLink,
    TranslatePipe,
    PropertyAgentComponent,
    PropertyAppointmentCardComponent,
    PropertyCharacteristicsComponent,
    PropertyConnectivityComponent,
    PropertyDescriptionComponent,
    PropertyEnergyCertificateComponent,
    PropertyLoanSimulationComponent,
    PropertyLocationComponent,
    PropertyReviewsComponent,
    PropertySummaryComponent,
    PropertyVirtualTourComponent,
    PropertyGalleryComponent,
    AlertComponent,
  ],
  // Un chargement des avis du vendeur : partagé entre la note de « Agent du bien » et « Avis récents des acquéreurs ».
  providers: [AvisBienStore],
  templateUrl: './property-detail.component.html',
  styleUrl: './property-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly propertyDetailApi = inject(PropertyDetailApiService);
  private readonly history = inject(PropertyViewHistoryService);

  readonly state = toSignal(
    this.route.paramMap.pipe(
      map((parameters) => Number(parameters.get('id'))),

      switchMap((id) => {
        if (!Number.isInteger(id) || id <= 0) {
          return of<PropertyDetailState>({
            status: 'not-found',
          });
        }

        return this.propertyDetailApi.getById(id).pipe(
          map((property): PropertyDetailState => ({
            status: 'success',
            property,
          })),

          catchError((error: HttpErrorResponse) =>
            of<PropertyDetailState>(
              error.status === 404 ? { status: 'not-found' } : { status: 'error' },
            ),
          ),

          startWith<PropertyDetailState>(LOADING_STATE),
        );
      }),
    ),
    { initialValue: LOADING_STATE },
  );


  constructor() {
    effect(() => {
      const state = this.state();
      const userId = this.history.activeUserId();

      if (state.status === 'success' && userId) {
        this.history.record(state.property.id);
      }
    });
  }

}
