import { PLATFORM_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';

import { PropertyMapComponent } from '../../../../shared/properties/components/property-map/property-map.component';
import { PropertyLocationComponent } from './property-location.component';

describe('PropertyLocationComponent', () => {
  const exact = { latitude: 50.72, longitude: 5.57 };
  const approximate = { latitude: 50.71535, longitude: 5.54627 };
  const property = {
    id: 8,
    titre: 'Maison à Slins',
    prix: 250000,
    localite: 'Slins',
    codePostal: 4450,
    province: 'Liège',
    images: [],
    adresseConfidentielle: false,
    position: exact,
    positionApproximative: approximate,
  };
  let fixture: ComponentFixture<PropertyLocationComponent>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PropertyLocationComponent],
      providers: [provideTranslateService(), { provide: PLATFORM_ID, useValue: 'server' }],
    });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      propertyDetail: { location: { unavailable: 'La localisation de ce bien est indisponible.' } },
      propertyMap: {
        exact: 'Position exacte',
        confidential: 'Adresse confidentielle',
        approximate: 'Position approximative',
      },
    });
    translate.use('fr');
    fixture = TestBed.createComponent(PropertyLocationComponent);
  });

  it('affiche la position exacte lorsque l’adresse est publique', () => {
    fixture.componentRef.setInput('property', property);
    fixture.detectChanges();

    const map: PropertyMapComponent = fixture.debugElement.query(By.directive(PropertyMapComponent)).componentInstance;
    expect(map.properties()).toMatchObject([{ ...exact, locationPrecision: 'exact' }]);
  });

  it('n’envoie que le repère communal à la carte pour une adresse confidentielle', () => {
    fixture.componentRef.setInput('property', { ...property, adresseConfidentielle: true });
    fixture.detectChanges();

    const map: PropertyMapComponent = fixture.debugElement.query(By.directive(PropertyMapComponent)).componentInstance;
    expect(map.properties()).toMatchObject([{ ...approximate, locationPrecision: 'confidential' }]);
    expect(fixture.nativeElement.textContent).toContain('Adresse confidentielle');
  });

  it('affiche le repère communal si la position d’une adresse publique est indisponible', () => {
    fixture.componentRef.setInput('property', { ...property, position: null });
    fixture.detectChanges();

    const map: PropertyMapComponent = fixture.debugElement.query(By.directive(PropertyMapComponent)).componentInstance;
    expect(map.properties()).toMatchObject([{ ...approximate, locationPrecision: 'approximate' }]);
    expect(fixture.nativeElement.textContent).toContain('Position approximative');
  });

  it('affiche un message à la place de la carte quand aucun repère public n’est disponible', () => {
    fixture.componentRef.setInput('property', {
      ...property,
      adresseConfidentielle: true,
      positionApproximative: null,
    });
    fixture.detectChanges();

    expect(fixture.debugElement.query(By.directive(PropertyMapComponent))).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('La localisation de ce bien est indisponible.');
  });
});
