import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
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

  onLoginRequested(): void {
    void this.router.navigate(['/login']);
  }
}
