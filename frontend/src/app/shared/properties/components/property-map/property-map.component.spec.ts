import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';

import type { PropertyMapItem } from '../../../notaries/models/property-map-tiem.model';
import { PropertyMapComponent } from './property-map.component';

describe('PropertyMapComponent', () => {
  const property: PropertyMapItem = {
    id: 1,
    title: 'Maison à Namur',
    price: 250000,
    city: 'Namur',
    postalCode: '5000',
    region: 'wallonia',
    latitude: 50.4669,
    longitude: 4.8675,
    kind: 'house',
    imageUrl: '/test/maison.png',
    locationPrecision: 'confidential',
  };

  it('groupe les annonces confidentielles du même repère et sélectionne le bien choisi', async () => {
    TestBed.configureTestingModule({
      imports: [PropertyMapComponent],
      providers: [provideTranslateService()],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      propertyMap: {
        confidential: 'Adresse confidentielle',
        exact: 'Position exacte',
        propertyCount: '{{count}} biens',
      },
    });
    await firstValueFrom(translate.use('fr'));

    const fixture = TestBed.createComponent(PropertyMapComponent);
    const selected = vi.fn();
    fixture.componentInstance.propertySelected.subscribe(selected);
    const second = { ...property, id: 2, title: 'Appartement à Namur' };
    const exact: PropertyMapItem = { ...property, id: 3, locationPrecision: 'exact' };
    fixture.componentRef.setInput('properties', [property, second, exact]);
    fixture.componentRef.setInput('groupConfidentialProperties', true);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    const markers = element.querySelectorAll<HTMLElement>('.leaflet-marker-icon');
    expect(markers).toHaveLength(2);
    expect(markers[0].textContent).toContain('2 biens');
    markers[0].click();
    expect(selected).not.toHaveBeenCalled();

    const choices = element.querySelectorAll<HTMLButtonElement>('.property-map__group-popup button');
    expect(choices).toHaveLength(2);
    expect(choices[1].textContent).toContain('Appartement à Namur');
    expect(choices[1].querySelector('img')?.getAttribute('src')).toBe(second.imageUrl);
    choices[1].click();
    expect(selected).toHaveBeenCalledWith(second.id);

    fixture.componentRef.setInput('properties', [exact]);
    fixture.detectChanges();
    expect(element.querySelectorAll('.leaflet-marker-icon')).toHaveLength(1);
    expect(element.querySelector('.property-map__group-popup')).toBeNull();
  });
});
