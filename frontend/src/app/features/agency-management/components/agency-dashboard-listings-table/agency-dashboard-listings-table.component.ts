import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import { resolveApiImageUrl } from '../../../../shared/properties/mappers/property-search.mapper';
import { AgencyListing } from '../../models/agency-listings.model';
import {
  ListingBadge,
  agentFullName,
  canManageListing,
  formatPrice,
  isRental,
  isSoldListing,
  publicationBadge,
} from '../../pages/agency-listings/agency-listings-view';
import { shortPersonName } from '../../pages/agency-dashboard/agency-dashboard-view';

/** Ligne du tableau préparée une fois par changement de données (aucun calcul dans le gabarit). */
interface DashboardListingRow {
  listing: AgencyListing;
  imageSrc: string | null;
  price: string | null;
  rental: boolean;
  sold: boolean;
  canManage: boolean;
  publication: ListingBadge;
  agentShortName: string;
  agentFullName: string;
}

/**
 * Aperçu des dernières annonces de l'agence (maquette 336:211) : bien, prix, statut, agent et actions.
 * Le gestionnaire peut modifier toute annonce non vendue de son agence ; l'agent simple uniquement les siennes.
 */
@Component({
  selector: 'app-agency-dashboard-listings-table',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './agency-dashboard-listings-table.component.html',
  styleUrl: './agency-dashboard-listings-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyDashboardListingsTableComponent {
  private readonly translate = inject(TranslateService);
  private readonly language = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly listings = input.required<AgencyListing[]>();
  readonly isManager = input(false);

  readonly rows = computed(() =>
    this.listings().map(
      (listing): DashboardListingRow => ({
        listing,
        imageSrc: resolveApiImageUrl(listing.imageUrl),
        price: listing.price === null ? null : formatPrice(listing.price, this.language()),
        rental: isRental(listing),
        sold: isSoldListing(listing),
        canManage: canManageListing(listing, this.isManager()),
        publication: publicationBadge(listing),
        agentShortName: shortPersonName(listing.agent.firstName, listing.agent.lastName),
        agentFullName: agentFullName(listing.agent),
      }),
    ),
  );
}
