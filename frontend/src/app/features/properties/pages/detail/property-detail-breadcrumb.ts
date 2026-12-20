import { PRIMARY_OUTLET, type UrlTree } from '@angular/router';

const SOURCE_LABELS: Readonly<Record<string, string>> = {
  '/account/favorites': 'myFavorites.title',
  '/account/properties': 'myProperties.title',
  '/account/appointments': 'appointments.title',
  '/account/reviews': 'mesAvis.title',
  '/agency': 'agencyManagement.navigation.dashboard',
  '/agency/properties': 'agencyManagement.navigation.listings',
  '/agency/appointments': 'agencyManagement.navigation.appointments',
  '/notary/cases': 'notaryManagement.navigation.cases',
  '/notary/cases/detail': 'notaryManagement.navigation.cases',
  '/agences': 'navbar.agencies',
};

export function propertyBreadcrumbLabel(url: UrlTree): string | null {
  const path = '/' + (url.root.children[PRIMARY_OUTLET]?.segments.map(segment => segment.path).join('/') ?? '');

  if (path === '/') return 'propertyDetail.page.home';
  if (path === '/properties') {
    switch (url.queryParams['transactionType']) {
      case 'sale': return 'navbar.buy';
      case 'rent': return 'navbar.rent';
      default: return 'propertyDetail.page.properties';
    }
  }
  if (/^\/agences\/[^/]+$/.test(path)) return 'navbar.agencies';
  if (/^\/properties\/\d+\/avis$/.test(path)) return 'avis.seller.pageTitle';
  if (/^\/account\/properties\/\d+\/disponibilites$/.test(path)) return 'propertyAvailability.title';
  if (/^\/publier-un-bien(?:\/|$)/.test(path)) return 'navbar.publish';

  return SOURCE_LABELS[path] ?? null;
}

export function isPropertyDetailUrl(url: UrlTree): boolean {
  const segments = url.root.children[PRIMARY_OUTLET]?.segments ?? [];
  return segments.length === 2 && segments[0].path === 'properties' && /^\d+$/.test(segments[1].path);
}
