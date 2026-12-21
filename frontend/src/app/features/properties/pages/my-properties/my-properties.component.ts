import { CurrencyPipe, NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { StatusBadgeComponent } from '../../../../shared/ui/status-badge/status-badge.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';

import { PropertyCommercialStatusDrawerComponent } from '../../components/property-commercial-status-drawer/property-commercial-status-drawer.component';
import { PropertyDeleteComponent } from '../../components/property-delete/property-delete.component';
import { PropertyCommercialStatusApiService } from '../../data-access/property-commercial-status-api.service';

import {
  getCommercialStatusLabelKey,
  getCommercialStatusTone,
  COMMERCIAL_STATUS_KEYS,
} from '../../data-access/property-commercial-status.model';

import type {
  MyCommercialProperty,
  ChangeCommercialStatusResponse,
  CommercialStatus,
} from '../../data-access/property-commercial-status.model';

type PublicationFilter = 'all' | 'Brouillon' | 'Publiee' | 'Retiree';

@Component({
  selector: 'app-my-properties',
  standalone: true,
  imports: [
    CurrencyPipe,
    NgTemplateOutlet,
    RouterLink,
    TranslatePipe,
    ManagementPageHeaderComponent,
    ActionButtonComponent,
    StatusBadgeComponent,
    AlertComponent,
    PropertyCommercialStatusDrawerComponent,
    PropertyDeleteComponent,
  ],
  templateUrl: './my-properties.component.html',
  styleUrl: './my-properties.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyPropertiesComponent implements OnInit {
  private readonly api = inject(PropertyCommercialStatusApiService);

  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  readonly deletedMessage = signal<string | null>(null);

  readonly properties = signal<MyCommercialProperty[]>([]);

  readonly loading = signal(false);

  readonly errorKey = signal<string | null>(null);

  readonly selectedFilter = signal<PublicationFilter>('all');

  readonly selectedCommercialPropertyId = signal<number | null>(null);
  readonly expandedActionsId = signal<number | null>(null);

  readonly failedImageIds = signal<ReadonlySet<number>>(new Set());

  readonly getStatusLabelKey = getCommercialStatusLabelKey;

  readonly getStatusTone = getCommercialStatusTone;

  statusDescriptionKey(status: CommercialStatus | null): string | null {
    const key = status ? COMMERCIAL_STATUS_KEYS[status] : undefined;
    return key ? `propertyCommercialStatus.descriptions.${key}` : null;
  }

  readonly totalCount = computed(() => this.properties().length);

  readonly publishedCount = computed(
    () => this.properties().filter((p) => p.statutPublication === 'Publiee').length,
  );

  readonly draftCount = computed(
    () => this.properties().filter((p) => p.statutPublication === 'Brouillon').length,
  );

  readonly withdrawnCount = computed(
    () => this.properties().filter((p) => this.isWithdrawn(p)).length,
  );

  readonly filteredProperties = computed(() => {
    const filter = this.selectedFilter();

    if (filter === 'all') {
      return this.properties();
    }

    return this.properties().filter((property) =>
      filter === 'Retiree' ? this.isWithdrawn(property) : property.statutPublication === filter,
    );
  });

  ngOnInit(): void {
    if (this.router.currentNavigation()?.extras.info === 'draft-deleted') {
      this.deletedMessage.set('propertyDeletion.draft.success');
    }
    this.loadProperties();
  }

  onPropertyDeleted(property: MyCommercialProperty): void {
    this.properties.update((properties) => properties.filter(({ id }) => id !== property.id));
    this.deletedMessage.set(property.statutPublication === 'Brouillon'
      ? 'propertyDeletion.draft.success'
      : 'propertyDeletion.listing.success');
  }

  loadProperties(): void {
    if (this.loading()) {
      return;
    }

    this.loading.set(true);
    this.errorKey.set(null);

    this.api
      .getMyProperties()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (properties) => {
          this.failedImageIds.set(new Set());
          this.properties.set(properties);
        },
        error: (error: HttpErrorResponse) => {
          this.properties.set([]);

          if (error.status === 401) {
            this.errorKey.set('propertyCommercialStatus.errors.sessionExpired');
          } else if (error.status === 403) {
            this.errorKey.set('propertyCommercialStatus.errors.accessDenied');
          } else {
            this.errorKey.set('myProperties.errors.loading');
          }
        },
      });
  }

  selectFilter(filter: PublicationFilter): void {
    this.expandedActionsId.set(null);
    this.selectedFilter.set(filter);
  }

  toggleActions(propertyId: number): void {
    this.expandedActionsId.update((current) => current === propertyId ? null : propertyId);
  }

  closeActions(event: Event, propertyId: number, trigger: HTMLButtonElement): void {
    if (this.expandedActionsId() !== propertyId ||
        (event.target instanceof Element && event.target.closest('dialog'))) return;

    this.expandedActionsId.set(null);
    trigger.focus();
  }

  imageUrl(property: MyCommercialProperty): string | null {
    return resolveApiImageUrl(property.imagePrincipale);
  }

  markImageAsFailed(propertyId: number): void {
    this.failedImageIds.update((ids) => new Set(ids).add(propertyId));
  }

  publicationLabelKey(property: MyCommercialProperty): string {
    if (property.statutPublication === 'Brouillon') {
      return 'myProperties.publication.draft';
    }
    if (property.statutPublication === 'Publiee') {
      return 'myProperties.publication.published';
    }
    return 'myProperties.publication.withdrawn';
  }

  openCommercialStatus(propertyId: number): void {
    if (!this.loading()) {
      this.selectedCommercialPropertyId.set(propertyId);
    }
  }

  closeCommercialStatus(): void {
    this.selectedCommercialPropertyId.set(null);
  }

  onCommercialStatusChanged(result: ChangeCommercialStatusResponse): void {
    this.properties.update((properties) =>
      properties.map((property) =>
        property.id === result.bien.bienId
          ? {
              ...property,
              etatCommercial: result.bien.etatActuel,
              dateFinOption: result.bien.dateFinOption,
            }
          : property,
      ),
    );
  }

  private isWithdrawn(property: MyCommercialProperty): boolean {
    return (
      property.statutPublication === 'Retiree' ||
      property.statutPublication === 'RetireeParModeration'
    );
  }
}
