import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';

import { Router } from '@angular/router';

import { PropertySearchResult } from '../../models/property-search-result.model';

import type { PropertyAdvertiser } from '../../models/property-advertiser.model';

import { PropertyFavoriteButtonComponent } from '../property-favorite-button/property-favorite-button.component';

import { PebBadgeComponent } from '../peb-badge/peb-badge.component';

import { PropertyCommercialStatusBadgeComponent } from '../property-commercial-status-badge/property-commercial-status-badge.component';

import { PropertyAdvertiserComponent } from '../property-advertiser/property-advertiser.component';

import { TranslatePipe } from '@ngx-translate/core';

import type { PropertySearchQuery } from '../../models/property-search-api.model';

import { buildPropertySearchFeatures } from '../../utils/property-search-features';

@Component({
  selector: 'app-property-search-card',

  standalone: true,

  imports: [
    TranslatePipe,
    PropertyFavoriteButtonComponent,
    PebBadgeComponent,
    PropertyCommercialStatusBadgeComponent,
    PropertyAdvertiserComponent,
  ],

  templateUrl: './property-search-card.html',

  styleUrl: './property-search-card.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertySearchCardComponent {
  private readonly router = inject(Router);

  // ==========================================
  // DONNÉES FOURNIES PAR LA PAGE PARENTE
  // ==========================================

  readonly property = input.required<PropertySearchResult>();

  // ==========================================
  // CRITÈRES DE RECHERCHE
  // ==========================================

  readonly searchQuery = input<Readonly<PropertySearchQuery>>({});

  // ==========================================
  // CARACTÉRISTIQUES PERSONNALISÉES
  // ==========================================

  readonly features = computed(() =>
    buildPropertySearchFeatures(
      this.property(),

      this.searchQuery(),
    ),
  );

  readonly advertiser = input<PropertyAdvertiser | null>(null);

  readonly selected = input(false);

  readonly detailsRequested = output<number>();

  // ==========================================
  // NAVIGATION
  // ==========================================

  onLoginRequested(): void {
    void this.router.navigate(['/login']);
  }

  openDetails(): void {
    this.detailsRequested.emit(this.property().id);
  }
}
