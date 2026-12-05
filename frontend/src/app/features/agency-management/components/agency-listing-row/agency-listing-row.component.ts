import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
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

/**
 * Ligne d'une annonce de l'agence (maquette 336:549). « Gérer » ouvre la modification d'une annonce du gestionnaire ;
 * pour l'annonce d'un autre agent, l'action reste visible mais inactive (les autorisations existantes
 * ne permettent qu'à l'annonceur de la modifier). « Voir le bien » ouvre la page publique d'une annonce publiée.
 */
@Component({
  selector: 'tr[app-agency-listing-row]',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent],
  templateUrl: './agency-listing-row.component.html',
  styleUrl: './agency-listing-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingRowComponent {
  private readonly translate = inject(TranslateService);

  readonly listing = input.required<AgencyListing>();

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
  readonly published = computed(() => this.listing().publicationStatus === 'Publiee');
}
