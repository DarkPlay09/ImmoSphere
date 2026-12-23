import { AgencyListing } from '../../models/agency-listings.model';
import { canManageListing, isSoldListing } from '../../pages/agency-listings/agency-listings-view';

export type DashboardListingActionId = 'view' | 'edit' | 'reassign' | 'unpublish' | 'cancelSale';

export interface DashboardListingAction {
  readonly id: DashboardListingActionId;
  readonly labelKey: string;
  readonly danger?: boolean;
  readonly routerLink?: string | readonly (string | number)[];
  readonly queryParams?: Record<string, string | number>;
}

export interface DashboardListingMenuOptions {
  readonly canReassign?: boolean;
  readonly showUnpublish?: boolean;
}

/**
 * Calcule les actions existantes visibles dans le menu « ⋮ » d'une annonce de l'agence,
 * en fonction du rôle (gestionnaire vs agent simple), de l'état de l'annonce et des options.
 */
export function visibleDashboardListingActions(
  listing: AgencyListing,
  isManager: boolean,
  options?: DashboardListingMenuOptions,
): readonly DashboardListingAction[] {
  const actions: DashboardListingAction[] = [];
  const published = listing.publicationStatus === 'Publiee';
  const manageable = canManageListing(listing, isManager);
  const sold = isSoldListing(listing);
  const allowReassign = options?.canReassign ?? isManager;
  const showUnpublish = options?.showUnpublish ?? true;

  if (published) {
    actions.push({
      id: 'view',
      labelKey: 'agencyManagement.dashboard.listings.menu.view',
      routerLink: ['/properties', listing.id],
    });
  }

  if (manageable) {
    actions.push({
      id: 'edit',
      labelKey: 'agencyManagement.dashboard.listings.menu.edit',
      routerLink: '/publier-un-bien',
      queryParams: { draftId: listing.id },
    });
  }

  if (allowReassign) {
    actions.push({
      id: 'reassign',
      labelKey: 'agencyManagement.dashboard.listings.menu.reassign',
    });
  }

  if (showUnpublish && published && manageable) {
    actions.push({
      id: 'unpublish',
      labelKey: 'agencyManagement.dashboard.listings.menu.unpublish',
      danger: true,
    });
  }

  if (isManager && sold) {
    actions.push({
      id: 'cancelSale',
      labelKey: 'agencyManagement.dashboard.listings.menu.cancelSale',
      danger: true,
    });
  }

  return actions;
}
