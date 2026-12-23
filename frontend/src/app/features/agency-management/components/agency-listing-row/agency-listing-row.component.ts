import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { AgencyListing } from '../../models/agency-listings.model';
import {
  agentFullName,
  agentInitials,
  commercialBadge,
  formatPrice,
  formatShortDate,
  isRental,
  listingLocation,
  pricePerSquareMeter,
  publicationBadge,
} from '../../pages/agency-listings/agency-listings-view';
import { AgencyDashboardListingMenuComponent } from '../agency-dashboard-listing-menu/agency-dashboard-listing-menu.component';
import { DashboardListingActionId } from '../agency-dashboard-listing-menu/agency-dashboard-listing-menu.utils';

/**
 * Ligne d'une annonce de l'agence (maquette 336:549). Les actions disponibles sont regroupées
 * dans le menu à trois points « ⋮ » réutilisé du tableau de bord (KAN-520).
 */
@Component({
  selector: 'tr[app-agency-listing-row]',
  standalone: true,
  imports: [TranslatePipe, AvatarComponent, AgencyDashboardListingMenuComponent],
  templateUrl: './agency-listing-row.component.html',
  styleUrl: './agency-listing-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingRowComponent {
  private readonly translate = inject(TranslateService);

  readonly listing = input.required<AgencyListing>();
  readonly isManager = input(false);
  readonly canReassign = input(false);

  readonly reassignRequested = output<AgencyListing>();
  readonly cancelSaleRequested = output<AgencyListing>();

  readonly imageSrc = computed(() => resolveApiImageUrl(this.listing().imageUrl));
  readonly location = computed(() => listingLocation(this.listing()));
  readonly rental = computed(() => isRental(this.listing()));
  readonly price = computed(() => {
    const price = this.listing().price;
    return price === null ? null : formatPrice(price, this.translate.currentLang());
  });
  readonly squareMeterPrice = computed(() => {
    const value = pricePerSquareMeter(this.listing());
    return value === null ? null : formatPrice(value, this.translate.currentLang());
  });
  readonly lastModified = computed(() => formatShortDate(this.listing().lastModifiedUtc, this.translate.currentLang()));
  readonly publication = computed(() => publicationBadge(this.listing()));
  readonly commercial = computed(() => commercialBadge(this.listing()));
  readonly agentName = computed(() => agentFullName(this.listing().agent));
  readonly agentInitials = computed(() => agentInitials(this.listing().agent));
  readonly agentPhoto = computed(() => resolveApiImageUrl(this.listing().agent.photoUrl));

  onMenuAction(action: DashboardListingActionId): void {
    if (action === 'reassign') {
      this.reassignRequested.emit(this.listing());
    } else if (action === 'cancelSale') {
      this.cancelSaleRequested.emit(this.listing());
    }
  }
}
