import { provideTranslateService } from '@ngx-translate/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { BienDetailResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyEnergyCertificateComponent } from './property-energy-certificate.component';

const PROPERTY: BienDetailResponseDto = {
  id: 1,
  titre: 'Appartement',
  description: 'Description',
  prix: 200000,
  codePostal: 4000,
  localite: 'Liège',
  province: 'Liège',
  adresseConfidentielle: false,
  rue: 'Rue Saint-Gilles',
  numero: 1,
  boite: null,
  typeBien: 'Appartement',
  typeTransaction: 'Vente',
  emailContact: null,
  telephoneContact: null,
  peb: 'B',
  images: [],
  vues360: [],
  caracteristiques: {
    anneeConstruction: 2000,
    surfaceHabitable: 90,
    surfaceTerrain: 0,
    surfaceJardin: 0,
    surfaceTerrasse: 0,
    etage: 2,
    nombreEtages: 4,
    nombreChambres: 2,
    nombreSallesDeBain: 1,
    nombreToilettes: 1,
    consommationEnergie: 142,
    numeroPeb: '20231108018942',
    etat: 'Bon état',
    etatVente: 'Disponible',
    typeConfiguration: 'Traversant',
    typeChauffage: 'Gaz',
  },
  equipements: {
    garage: false,
    parking: false,
    jardin: false,
    balcon: false,
    cave: false,
    terrasse: false,
    grenier: false,
    ascenseur: true,
    piscine: false,
    cheminee: false,
  },
  nombreFavoris: 0,
  informationsAnnexes: [],
};

describe('PropertyEnergyCertificateComponent', () => {
  let fixture: ComponentFixture<PropertyEnergyCertificateComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertyEnergyCertificateComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(PropertyEnergyCertificateComponent);
  });

  it('affiche les informations énergétiques fournies par le bien', () => {
    fixture.componentRef.setInput('property', PROPERTY);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;

    expect(fixture.componentInstance.certificateNumber()).toBe(PROPERTY.caracteristiques.numeroPeb);
    expect(fixture.componentInstance.consumption()).toBe(
      PROPERTY.caracteristiques.consommationEnergie,
    );
    expect(element.querySelectorAll('.energy-certificate__scale-step--active')).toHaveLength(1);
  });

  it('masque les informations absentes au lieu de les inventer', () => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,
      caracteristiques: {
        ...PROPERTY.caracteristiques,
        numeroPeb: '',
        consommationEnergie: 0,
      },
    });
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('.energy-certificate__header p')).toBeNull();
    expect(element.querySelector('.energy-certificate__metrics')).toBeNull();
  });

  // ==========================================
  // POSITION DU REPÈRE
  // ==========================================

  it('positionne le repère dans le segment énergétique correspondant', () => {
    fixture.componentRef.setInput('property', PROPERTY);

    fixture.detectChanges();

    const marker = fixture.componentInstance.marker();

    expect(marker?.rating).toBe('B');

    expect(marker?.position).toBeCloseTo(((142 - 85) / (170 - 85)) * 100);

    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelectorAll('.energy-certificate__marker')).toHaveLength(1);
  });

  it.each([
    { consumption: 45, rating: 'A+' },
    { consumption: 85, rating: 'A' },
    { consumption: 170, rating: 'B' },
    { consumption: 255, rating: 'C' },
    { consumption: 340, rating: 'D' },
    { consumption: 425, rating: 'E' },
    { consumption: 510, rating: 'F' },
  ])('respecte la limite supérieure de la classe $rating', ({ consumption, rating }) => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,

      peb: rating,

      caracteristiques: {
        ...PROPERTY.caracteristiques,

        consommationEnergie: consumption,
      },
    });

    fixture.detectChanges();

    const marker = fixture.componentInstance.marker();

    expect(marker?.rating).toBe(rating);

    expect(marker?.position).toBe(100);
  });

  // ==========================================
  // CLASSE ÉNERGÉTIQUE OUVERTE
  // ==========================================

  it('centre le repère dans la classe G', () => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,

      peb: 'G',

      caracteristiques: {
        ...PROPERTY.caracteristiques,

        consommationEnergie: 600,
      },
    });

    fixture.detectChanges();

    expect(fixture.componentInstance.marker()).toEqual({
      rating: 'G',
      position: 50,
    });
  });

  // ==========================================
  // DONNÉES INDISPONIBLES
  // ==========================================

  it.each([0, -1, Number.NaN, Number.POSITIVE_INFINITY])(
    'masque le repère pour une consommation non exploitable : %s',
    (consumption) => {
      fixture.componentRef.setInput('property', {
        ...PROPERTY,

        caracteristiques: {
          ...PROPERTY.caracteristiques,

          consommationEnergie: consumption,
        },
      });

      fixture.detectChanges();

      expect(fixture.componentInstance.marker()).toBeNull();

      const element = fixture.nativeElement as HTMLElement;

      expect(element.querySelector('.energy-certificate__marker')).toBeNull();
    },
  );

  // ==========================================
  // COHÉRENCE DU CERTIFICAT
  // ==========================================

  it('masque le repère lorsque la consommation et la classe diffèrent', () => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,

      peb: 'D',
    });

    fixture.detectChanges();

    expect(fixture.componentInstance.marker()).toBeNull();
  });

  // ==========================================
  // VALIDATION GÉOGRAPHIQUE
  // ==========================================

  it.each(['Liège', 'Hainaut', 'Namur', 'Luxembourg', 'Brabant wallon'])(
    'affiche l’échelle pour la province %s',
    (province) => {
      fixture.componentRef.setInput('property', {
        ...PROPERTY,

        province,
      });

      fixture.detectChanges();

      expect(fixture.componentInstance.canDisplayScale()).toBe(true);
    },
  );

  it.each(['Anvers', 'Limbourg', 'Bruxelles', ''])(
    'masque l’échelle wallonne pour la province %s',
    (province) => {
      fixture.componentRef.setInput('property', {
        ...PROPERTY,

        province,
      });

      fixture.detectChanges();

      expect(fixture.componentInstance.canDisplayScale()).toBe(false);

      expect(fixture.componentInstance.marker()).toBeNull();

      const element = fixture.nativeElement as HTMLElement;

      expect(element.querySelector('.energy-certificate__scale')).toBeNull();

      expect(element.querySelector('.energy-certificate__metrics')).not.toBeNull();
    },
  );

  // ==========================================
  // REPÈRE SANS CONSOMMATION ÉNERGÉTIQUE
  // ==========================================

  it('affiche la classe énergétique sans consommation exacte', () => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,

      province: 'Namur',

      peb: 'C',

      caracteristiques: {
        ...PROPERTY.caracteristiques,

        consommationEnergie: 0,
      },
    });

    fixture.detectChanges();

    const component = fixture.componentInstance;

    const element = fixture.nativeElement as HTMLElement;

    expect(component.marker()).toBeNull();

    expect(component.classMarker()).toBe('C');

    expect(element.querySelector('.energy-certificate__class-marker')).not.toBeNull();

    expect(
      element.querySelector('.energy-certificate__segment-container--highlighted'),
    ).not.toBeNull();
  });

  it('privilégie le repère exact lorsque la consommation est disponible', () => {
    fixture.componentRef.setInput('property', {
      ...PROPERTY,

      province: 'Namur',

      peb: 'C',

      caracteristiques: {
        ...PROPERTY.caracteristiques,

        consommationEnergie: 210,
      },
    });

    fixture.detectChanges();

    const component = fixture.componentInstance;

    expect(component.marker()?.rating).toBe('C');

    expect(component.classMarker()).toBeNull();
  });
});
