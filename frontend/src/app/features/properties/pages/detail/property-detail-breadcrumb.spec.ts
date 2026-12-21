import { DefaultUrlSerializer } from '@angular/router';

import { isPropertyDetailUrl, propertyBreadcrumbLabel } from './property-detail-breadcrumb';

const serializer = new DefaultUrlSerializer();

describe('fil d’Ariane de la fiche du bien', () => {
  it.each([
    ['/', 'propertyDetail.page.home'],
    ['/properties?transactionType=sale&page=2', 'navbar.buy'],
    ['/properties?transactionType=rent&page=2', 'navbar.rent'],
    ['/account/favorites', 'myFavorites.title'],
    ['/account/properties', 'myProperties.title'],
    ['/agences/12', 'navbar.agencies'],
  ])('identifie la page d’origine %s', (url, label) => {
    expect(propertyBreadcrumbLabel(serializer.parse(url))).toBe(label);
  });

  it('distingue une fiche de bien de la recherche et des avis', () => {
    expect(isPropertyDetailUrl(serializer.parse('/properties/34'))).toBe(true);
    expect(isPropertyDetailUrl(serializer.parse('/properties/34/avis'))).toBe(false);
    expect(isPropertyDetailUrl(serializer.parse('/properties?transactionType=rent'))).toBe(false);
  });
});
