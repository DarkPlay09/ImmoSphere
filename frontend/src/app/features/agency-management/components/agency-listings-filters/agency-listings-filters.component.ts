import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  AGENCY_LISTING_SORTS,
  AGENCY_LISTING_TABS,
  AgencyListingSort,
  AgencyListingTab,
  AgencyListingsCounts,
  AgencyListingsFilters,
  AgencyListingsOption,
} from '../../models/agency-listings.model';
import { parsePositiveId, tabCount } from '../../pages/agency-listings/agency-listings-view';

/** Les onglets de la maquette : « Toutes » (`null`) puis les statuts. */
const TABS: readonly (AgencyListingTab | null)[] = [null, ...AGENCY_LISTING_TABS];

/**
 * Onglets, recherche et listes déroulantes de la liste des annonces (maquette 336:466).
 * Le délai de recherche est géré par la page ; chaque changement est émis tel quel.
 */
@Component({
  selector: 'app-agency-listings-filters',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-listings-filters.component.html',
  styleUrl: './agency-listings-filters.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyListingsFiltersComponent {
  readonly filters = input.required<AgencyListingsFilters>();
  readonly query = input('');
  readonly counts = input.required<AgencyListingsCounts>();
  readonly agents = input<AgencyListingsOption[]>([]);
  readonly showAgentFilter = input(true);
  readonly transactionTypes = input<AgencyListingsOption[]>([]);
  readonly propertyTypes = input<AgencyListingsOption[]>([]);

  readonly queryChange = output<string>();
  readonly tabChange = output<AgencyListingTab | null>();
  readonly agentChange = output<number | null>();
  readonly transactionTypeChange = output<number | null>();
  readonly propertyTypeChange = output<number | null>();
  readonly sortChange = output<AgencyListingSort>();

  readonly tabs = TABS;
  readonly sorts = AGENCY_LISTING_SORTS;
  readonly countOf = tabCount;

  tabKey(tab: AgencyListingTab | null): string {
    return `agencyManagement.listings.tabs.${tab ?? 'ALL'}`;
  }

  onQueryInput(event: Event): void {
    this.queryChange.emit((event.target as HTMLInputElement).value);
  }

  onAgentChange(event: Event): void {
    this.agentChange.emit(selectedId(event));
  }

  onTransactionTypeChange(event: Event): void {
    this.transactionTypeChange.emit(selectedId(event));
  }

  onPropertyTypeChange(event: Event): void {
    this.propertyTypeChange.emit(selectedId(event));
  }

  onSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.sortChange.emit(AGENCY_LISTING_SORTS.find((sort) => sort === value) ?? 'RECENTES');
  }
}

function selectedId(event: Event): number | null {
  return parsePositiveId((event.target as HTMLSelectElement).value);
}
