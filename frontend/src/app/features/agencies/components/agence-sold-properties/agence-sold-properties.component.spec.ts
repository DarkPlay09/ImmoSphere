import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { AgenceSoldProperty } from '../../models/agence.model';
import { AgenceSoldPropertiesComponent, resolveSoldPropertyTypeKey } from './agence-sold-properties.component';

const SOLD_PROPERTIES: AgenceSoldProperty[] = [
  {
    id: 10,
    title: 'Penthouse vue Meuse',
    imageUrl: '/images/properties/demo/penthouse.png',
    propertyType: 'Appartement',
    city: 'Liège',
  },
  {
    id: 11,
    title: 'Loft contemporain',
    propertyType: 'Loft',
    city: 'Namur',
  },
];

describe('AgenceSoldPropertiesComponent', () => {
  let fixture: ComponentFixture<AgenceSoldPropertiesComponent>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceSoldPropertiesComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AgenceSoldPropertiesComponent);
    fixture.componentRef.setInput('properties', SOLD_PROPERTIES);
    fixture.detectChanges();
  });

  it('affiche la photo, le titre, le type et la commune de chaque bien vendu sans prix ni adresse', () => {
    const cards = element().querySelectorAll('.agence-sold__card');
    expect(cards.length).toBe(2);

    const first = cards[0]!;
    expect(first.querySelector('img')?.getAttribute('src')).toContain('/images/properties/demo/penthouse.png');
    expect(first.querySelector('.agence-sold__badge')?.textContent?.trim()).toBe('agences.detail.soldProperties.soldBadge');
    expect(first.querySelector('.agence-sold__type')?.textContent?.trim()).toBe(
      'agences.detail.soldProperties.types.apartment',
    );
    expect(first.querySelector('.agence-sold__card-title')?.textContent?.trim()).toBe('Penthouse vue Meuse');
    expect(first.querySelector('.agence-sold__city')?.textContent).toContain('Liège');
    expect(first.textContent).not.toContain('€');

    const second = cards[1]!;
    expect(second.querySelector('img')).toBeNull();
    expect(second.querySelector('.agence-sold__placeholder')).not.toBeNull();
    expect(second.querySelector('.agence-sold__type')?.textContent?.trim()).toBe('Loft');
  });

  it('traduit les types de biens connus et retombe sur le libellé brut pour les autres', () => {
    expect(resolveSoldPropertyTypeKey('Maison')).toBe('agences.detail.soldProperties.types.house');
    expect(resolveSoldPropertyTypeKey('Commerce / Bureau')).toBe('agences.detail.soldProperties.types.commercial');
    expect(resolveSoldPropertyTypeKey('Château')).toBeNull();
  });
});
