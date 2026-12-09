import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

interface DashboardMetricCard {
  readonly id: string;
  readonly labelKey: string;
  readonly linkLabelKey: string;
  readonly route: string;
  readonly iconSrc: string;
  readonly iconWidth: number;
  readonly iconHeight: number;
  readonly tone: 'lavender' | 'sand' | 'danger';
}

interface DashboardShortcutCard {
  readonly id: string;
  readonly titleKey: string;
  readonly descriptionKey: string;
  readonly actionKey: string;
  readonly route: string;
  readonly iconSrc: string;
  readonly iconWidth: number;
  readonly iconHeight: number;
}

/**
 * Ébauche du tableau de bord administrateur (Lot C, maquettes 323:2597 et 377:3).
 * Aucun compteur réel n'est calculé dans ce lot : la version complète est livrée au lot E.
 */
@Component({
  selector: 'app-admin-dashboard-page',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  templateUrl: './admin-dashboard-page.component.html',
  styleUrl: './admin-dashboard-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminDashboardPageComponent {
  readonly metrics: readonly DashboardMetricCard[] = [
    {
      id: 'pro-requests',
      labelKey: 'admin.dashboard.metrics.proRequests',
      linkLabelKey: 'admin.dashboard.links.proRequests',
      route: '/admin/pro-requests',
      iconSrc: 'icons/admin/stat-pro-requests.svg',
      iconWidth: 12,
      iconHeight: 15,
      tone: 'lavender',
    },
    {
      id: 'reported-users',
      labelKey: 'admin.dashboard.metrics.reportedUsers',
      linkLabelKey: 'admin.dashboard.links.reportedUsers',
      route: '/admin/users',
      iconSrc: 'icons/admin/stat-reported-users.svg',
      iconWidth: 15,
      iconHeight: 13,
      tone: 'sand',
    },
    {
      id: 'reported-listings',
      labelKey: 'admin.dashboard.metrics.reportedListings',
      linkLabelKey: 'admin.dashboard.links.reportedListings',
      route: '/admin/reported-listings',
      iconSrc: 'icons/admin/stat-reported-listings.svg',
      iconWidth: 11,
      iconHeight: 13,
      tone: 'danger',
    },
    {
      id: 'reported-reviews',
      labelKey: 'admin.dashboard.metrics.reportedReviews',
      linkLabelKey: 'admin.dashboard.links.reportedReviews',
      route: '/admin/reported-reviews',
      iconSrc: 'icons/admin/stat-reported-reviews.svg',
      iconWidth: 15,
      iconHeight: 15,
      tone: 'lavender',
    },
  ];

  readonly shortcuts: readonly DashboardShortcutCard[] = [
    {
      id: 'administrators',
      titleKey: 'admin.navigation.administrators',
      descriptionKey: 'admin.dashboard.shortcuts.administratorsDescription',
      actionKey: 'admin.dashboard.shortcuts.open',
      route: '/admin/administrators',
      iconSrc: 'icons/admin/nav-administrators.svg',
      iconWidth: 14,
      iconHeight: 17,
    },
    {
      id: 'faq',
      titleKey: 'admin.navigation.faq',
      descriptionKey: 'admin.dashboard.shortcuts.faqDescription',
      actionKey: 'admin.dashboard.shortcuts.manage',
      route: '/admin/faq',
      iconSrc: 'icons/admin/nav-faq.svg',
      iconWidth: 17,
      iconHeight: 17,
    },
    {
      id: 'terms',
      titleKey: 'admin.navigation.terms',
      descriptionKey: 'admin.dashboard.shortcuts.termsDescription',
      actionKey: 'admin.dashboard.shortcuts.edit',
      route: '/admin/terms',
      iconSrc: 'icons/admin/nav-terms.svg',
      iconWidth: 14,
      iconHeight: 17,
    },
  ];
}
