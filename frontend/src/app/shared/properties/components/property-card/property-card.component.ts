import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';

import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { toLocale } from '../../../utils/format-rating';

import { Property } from '../../models/property.model';
import { Router, RouterLink } from '@angular/router';
import { PropertyFavoriteButtonComponent } from '../property-favorite-button/property-favorite-button.component';
import { PebBadgeComponent } from '../peb-badge/peb-badge.component';
import { PropertyCommercialStatusBadgeComponent } from '../property-commercial-status-badge/property-commercial-status-badge.component';

@Component({
  selector: 'app-property-card',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    PropertyFavoriteButtonComponent,
    PebBadgeComponent,
    PropertyCommercialStatusBadgeComponent,
  ],
  templateUrl: './property-card.component.html',
  styleUrl: './property-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyCardComponent {
  readonly property = input.required<Property>();

  private readonly router = inject(Router);

  readonly favoritesEnabled = input(false);

  private readonly translate = inject(TranslateService);

  readonly formattedPrice = computed(() =>
    this.property().price.toLocaleString(toLocale(this.translate.currentLang()), {
      style: 'currency',
      currency: 'EUR',
      minimumFractionDigits: Number.isInteger(this.property().price) ? 0 : 2,
      maximumFractionDigits: 2,
    }),
  );

  onLoginRequested(): void {
    void this.router.navigate(['/login']);
  }
}
