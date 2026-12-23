import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import type { BienDetailResponseDto } from '../../data-access/property-detail-response.model';
import { PropertySummaryComponent } from './property-summary.component';

const PROPERTY: BienDetailResponseDto = {
  id: 8,
  titre: 'Villa', description: 'Villa avec piscine', prix: 300000,
  codePostal: 4000, localite: 'Liège', province: 'Liège', adresseConfidentielle: true,
  rue: null, numero: null, boite: null, emailContact: null, telephoneContact: null,
  typeBien: 'Villa', typeTransaction: 'Vente', peb: 'C', images: [], vues360: [],
  nombreFavoris: 0, informationsAnnexes: [],
  caracteristiques: {
    anneeConstruction: 2010, surfaceHabitable: 180, surfaceTerrain: 400,
    surfaceJardin: 0, surfaceTerrasse: 0, etage: 0, nombreEtages: 0,
    nombreChambres: 4, nombreSallesDeBain: 2, nombreToilettes: 2,
    consommationEnergie: 190, numeroPeb: '', etat: '', etatVente: '',
    typeConfiguration: '', typeChauffage: '',
  },
  equipements: {
    garage: true, parking: true, jardin: false, balcon: false, cave: false,
    terrasse: false, grenier: false, ascenseur: false, piscine: true, cheminee: false,
  },
};

describe('PropertySummaryComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PropertySummaryComponent],
      providers: [provideTranslateService()],
    });
  });

  it('ajoute les caractéristiques filtrées au-delà de la limite habituelle et préserve l’ordre des autres', () => {
    const fixture = TestBed.createComponent(PropertySummaryComponent);
    fixture.componentRef.setInput('property', PROPERTY);
    fixture.detectChanges();
    const labels = () => fixture.componentInstance.facts().map((fact) => fact.labelKey);
    const original = labels();

    fixture.componentRef.setInput('searchContext', {
      propertyId: PROPERTY.id,
      query: { nbChambresMin: 3, surfaceMin: 200, piscine: true, garage: true, parking: true, pebBienId: 3 },
      peb: 'C',
    });
    fixture.detectChanges();
    const highlighted = [original[1], original[4], original[5], 'propertyDetail.characteristics.equipment.parking', original[6]];
    expect(labels()).toEqual([...highlighted, original[0], original[2], original[3]]);
    expect(fixture.nativeElement.querySelectorAll('.summary__fact--highlighted')).toHaveLength(5);
    expect(fixture.nativeElement.querySelector('.summary__fact--peb')).toBeNull();
    expect(fixture.nativeElement.querySelectorAll('.summary__fact--equipment.summary__fact--highlighted')).toHaveLength(3);
    expect(fixture.nativeElement.querySelector('.summary__fact--equipment .summary__fact-value')).toBeNull();

    fixture.componentRef.setInput('searchContext', { propertyId: 9, query: { piscine: true }, peb: null });
    fixture.detectChanges();
    expect(labels()).toEqual(original);
    expect(fixture.nativeElement.querySelectorAll('.summary__fact--highlighted')).toHaveLength(0);
  });

  it('affiche chambres, parking et jardin même lorsque la surface du jardin est inconnue', () => {
    const fixture = TestBed.createComponent(PropertySummaryComponent);
    const property = { ...PROPERTY, equipements: { ...PROPERTY.equipements, jardin: true } };
    fixture.componentRef.setInput('property', property);
    fixture.componentRef.setInput('searchContext', {
      propertyId: property.id, query: { nbChambresMin: 4, parking: true, jardin: true }, peb: null,
    });
    fixture.detectChanges();

    const facts = fixture.componentInstance.facts();
    expect(facts.filter((fact) => fact.highlighted).map((fact) => fact.labelKey)).toEqual([
      'propertyDetail.summary.facts.bedrooms',
      'propertyDetail.characteristics.equipment.parking',
      'propertyDetail.characteristics.equipment.garden',
    ]);
    expect(facts.find((fact) => fact.labelKey.endsWith('.garden'))?.valueKey).toBeUndefined();
    expect(facts).toHaveLength(9);
  });
});
