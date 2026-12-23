import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe, Location, ViewportScroller } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { catchError, distinctUntilChanged, EMPTY, filter, map, of, startWith, Subject, switchMap, tap } from 'rxjs';

import { AdminListingsApiService } from '../../../admin/data-access/admin-listings-api.service';
import { moderationErrorKey } from '../../../admin/pages/admin-moderation-view';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import { PropertyDetailApiService } from '../../data-access/property-detail-api.service';
import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyAgentComponent } from '../../components/property-agent/property-agent.component';
import { PropertyCharacteristicsComponent } from '../../components/property-characteristics/property-characteristics.component';
import { PropertyAdditionalDocumentsComponent } from '../../components/property-additional-documents/property-additional-documents.component';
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
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import type { PropertyDetailSearchContext, PropertySearchApiItem } from '../../../../shared/properties/models/property-search-api.model';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { isPropertyDetailUrl, propertyBreadcrumbLabel } from './property-detail-breadcrumb';

type PropertyDetailState =
  | { status: 'loading' }
  | { status: 'success'; property: BienDetailResponseDto; similar: PropertySearchApiItem[];
      fallback: boolean; page: number; hasNext: boolean }
  | { status: 'not-found' }
  | { status: 'error' };

const LOADING_STATE: PropertyDetailState = {
  status: 'loading',
};
const DEFAULT_BREADCRUMB = { url: '/properties', label: 'propertyDetail.page.properties' };

@Component({
  selector: 'app-property-detail',
  imports: [
    RouterLink,
    CurrencyPipe,
    TranslatePipe,
    PropertyAgentComponent,
    PropertyAppointmentCardComponent,
    PropertyCharacteristicsComponent,
    PropertyAdditionalDocumentsComponent,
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
    ConfirmDialogComponent,
  ],
  // Un chargement des avis du vendeur : partagé entre la note de « Agent du bien » et « Avis récents des acquéreurs ».
  providers: [AvisBienStore],
  templateUrl: './property-detail.component.html',
  styleUrl: './property-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyDetailComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly location = inject(Location);
  private readonly propertyDetailApi = inject(PropertyDetailApiService);
  private readonly viewportScroller = inject(ViewportScroller);
  protected readonly resolveApiImageUrl = resolveApiImageUrl;
  protected readonly recommendationPage = new Subject<{ page: number; fallback?: boolean }>();
  private readonly session = inject(AuthSessionService, { optional: true });
  private readonly adminListingsApi = inject(AdminListingsApiService, { optional: true });

  readonly isAdmin = computed(() => this.session?.user()?.role === 'Administrateur');
  readonly deleteDialogOpen = signal(false);
  readonly deleteReason = signal('');
  readonly deleting = signal(false);
  readonly deleteErrorKey = signal<string | null>(null);

  protected readonly breadcrumb = signal(DEFAULT_BREADCRUMB);
  protected readonly breadcrumbLink = computed(() => this.router.parseUrl(this.breadcrumb().url));
  protected readonly searchContext = signal<PropertyDetailSearchContext | null>(null);

  private readonly history = inject(PropertyViewHistoryService);
  private readonly viewedId = computed(() => {
    const state = this.state();
    return state.status === 'success' ? state.property.id : null;
  });

  constructor() {
    effect(() => {
      const id = this.viewedId();
      const user = this.history.activeUserId();
      if (user && id !== null) this.history.record(id);
    });

    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      takeUntilDestroyed(),
    ).subscribe((event) => {
      const state = this.location.getState() as {
        propertyOrigin?: string;
        propertySearchContext?: PropertyDetailSearchContext;
      } | null;
      this.searchContext.set(state?.propertySearchContext ?? null);
      const stored = state?.propertyOrigin;
      const previous = this.router.lastSuccessfulNavigation()?.previousNavigation?.finalUrl;
      const source = typeof stored === 'string' && stored.startsWith('/') && !stored.startsWith('//')
        ? this.router.parseUrl(stored)
        : previous;

      const label = source ? propertyBreadcrumbLabel(source) : null;
      const origin = source && label
        ? { url: this.router.serializeUrl(source), label }
        : source && isPropertyDetailUrl(source) ? this.breadcrumb() : DEFAULT_BREADCRUMB;

      this.breadcrumb.set(origin);
      if (stored !== origin.url) {
        this.location.replaceState(event.urlAfterRedirects, '', { ...state, propertyOrigin: origin.url });
      }
    });
  }

  readonly state = toSignal(
    this.route.paramMap.pipe(
      map((parameters) => Number(parameters.get('id'))),
      distinctUntilChanged(),
      tap(() => this.viewportScroller.scrollToPosition([0, 0])),

      switchMap((id) => {
        if (!Number.isInteger(id) || id <= 0) {
          return of<PropertyDetailState>({
            status: 'not-found',
          });
        }

        return this.propertyDetailApi.getById(id).pipe(
          switchMap((property) => this.recommendationPage.pipe(
            startWith({ page: 1, fallback: undefined }),
            switchMap(({ page, fallback }) =>
              this.propertyDetailApi.getRecommendations(id, page, fallback).pipe(
                map(({ properties, fallback, hasNext }): PropertyDetailState => ({
                  status: 'success', property, similar: properties, fallback, page, hasNext,
                })),
                catchError(() => EMPTY),
              ),
            ),
            startWith<PropertyDetailState>({
              status: 'success', property, similar: [], fallback: false, page: 1, hasNext: false,
            }),
          )),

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

  askAdminDelete(): void {
    this.deleteErrorKey.set(null);
    this.deleteReason.set('');
    this.deleteDialogOpen.set(true);
  }

  cancelAdminDelete(): void {
    if (this.deleting()) {
      return;
    }
    this.deleteDialogOpen.set(false);
    this.deleteReason.set('');
    this.deleteErrorKey.set(null);
  }

  onDeleteReasonInput(event: Event): void {
    this.deleteReason.set((event.target as HTMLTextAreaElement).value);
    this.deleteErrorKey.set(null);
  }

  confirmAdminDelete(propertyId: number): void {
    if (!this.adminListingsApi || this.deleting()) {
      return;
    }

    this.deleting.set(true);
    this.deleteErrorKey.set(null);
    this.adminListingsApi
      .deleteListing(propertyId, this.deleteReason())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleting.set(false);
          this.deleteDialogOpen.set(false);
          void this.router.navigate(['/admin/listings']);
        },
        error: (error: unknown) => {
          this.deleting.set(false);
          this.deleteErrorKey.set(moderationErrorKey(error));
        },
      });
  }
}
