import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { AgenceAvailableProperty } from '../../models/agence.model';
import {
  AgenceAvailablePropertiesComponent,
  formatAvailablePropertyLocation,
  formatAvailablePropertyPrice,
} from './agence-available-properties.component';

const AVAILABLE_PROPERTIES: AgenceAvailableProperty[] = [
  {
    id: 42,
    title: 'Maison de caractère avec jardin',
    imageUrl: '/images/properties/demo/maison.png',
    price: 345000,
    propertyType: 'Maison',
    transactionType: 'sale',
    city: 'Liège',
    postalCode: '4000',
  },
  {
    id: 43,
    title: 'Studio lumineux',
    price: 750,
    propertyType: 'Studio',
    transactionType: 'rent',
    city: 'Namur',
  },
];

describe('AgenceAvailablePropertiesComponent', () => {
  let fixture: ComponentFixture<AgenceAvailablePropertiesComponent>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceAvailablePropertiesComponent],
      providers: [provideRouter([]), provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AgenceAvailablePropertiesComponent);
    fixture.componentRef.setInput('properties', AVAILABLE_PROPERTIES);
    fixture.detectChanges();
  });

  it('affiche photo, prix, type, titre, commune et lien vers la fiche de chaque bien disponible', () => {
    const cards = element().querySelectorAll('.agence-available__card');
    expect(cards.length).toBe(2);

    const saleCard = cards[0]!;
    expect(saleCard.querySelector<HTMLAnchorElement>('.agence-available__link')?.getAttribute('href')).toBe(
      '/properties/42',
    );
    expect(saleCard.querySelector('img')?.getAttribute('src')).toContain('/images/properties/demo/maison.png');
    expect(saleCard.querySelector('.agence-available__badge')?.textContent?.trim()).toBe(
      'agences.detail.availableProperties.forSaleBadge',
    );
    expect(saleCard.querySelector('.agence-available__price')?.textContent).toContain('345');
    expect(saleCard.querySelector('.agence-available__price')?.textContent).toContain('€');
    expect(saleCard.querySelector('.agence-available__period')).toBeNull();
    expect(saleCard.querySelector('.agence-available__type')?.textContent?.trim()).toBe(
      'agences.detail.soldProperties.types.house',
    );
    expect(saleCard.querySelector('.agence-available__city')?.textContent).toContain('Liège 4000');

    const rentCard = cards[1]!;
    expect(rentCard.querySelector<HTMLAnchorElement>('.agence-available__link')?.getAttribute('href')).toBe(
      '/properties/43',
    );
    expect(rentCard.querySelector('img')).toBeNull();
    expect(rentCard.querySelector('.agence-available__placeholder')).not.toBeNull();
    expect(rentCard.querySelector('.agence-available__badge--rent')?.textContent?.trim()).toBe(
      'agences.detail.availableProperties.forRentBadge',
    );
    expect(rentCard.querySelector('.agence-available__period')?.textContent?.trim()).toBe(
      'agences.detail.availableProperties.perMonth',
    );
  });

  it('formate le prix et la localisation proprement', () => {
    expect(formatAvailablePropertyPrice(285000)).toContain('285');
    expect(formatAvailablePropertyPrice(undefined)).toBeNull();
    expect(formatAvailablePropertyLocation('Liège', '4000')).toBe('Liège 4000');
    expect(formatAvailablePropertyLocation('Namur')).toBe('Namur');
  });
});
