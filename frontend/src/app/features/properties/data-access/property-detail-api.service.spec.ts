import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { environment } from '../../../../../environments/environments';
import { PropertyDetailApiService } from './property-detail-api.service';
import { BienDetailResponseDto } from './property-detail-response.model';

describe('PropertyDetailApiService', () => {
  let service: PropertyDetailApiService;
  let httpTestingController: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PropertyDetailApiService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('demande les autres biens uniquement quand la liste des biens similaires est vide', () => {
    const alternative = { id: 22, titre: 'Autre bien' };
    service.getRecommendations(12).subscribe((result) =>
      expect(result).toEqual({ properties: [alternative], fallback: true, hasNext: true }),
    );

    httpTestingController.expectOne(`${environment.apiUrl}/api/biens/12/similaires?page=1`)
      .flush({ biens: [], aUnePageSuivante: false });
    httpTestingController.expectOne(`${environment.apiUrl}/api/biens/12/autres-biens?page=1`)
      .flush({ biens: [alternative], aUnePageSuivante: true });

    service.getRecommendations(12, 2, true).subscribe((result) => expect(result.hasNext).toBe(false));
    httpTestingController.expectOne(`${environment.apiUrl}/api/biens/12/autres-biens?page=2`)
      .flush({ biens: [], aUnePageSuivante: false });
    httpTestingController.expectNone(`${environment.apiUrl}/api/biens/12/similaires?page=2`);
  });

  it('charge les suggestions depuis le bien consulté', () => {
    service.getSimilar(12).subscribe((similar) => expect(similar).toEqual([]));

    const request = httpTestingController.expectOne(`${environment.apiUrl}/api/biens/12/similaires`);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('récupère le détail d’un bien par son identifiant', () => {
    const expectedResponse: BienDetailResponseDto = {
      id: 12,
      titre: 'Appartement lumineux',
      description: 'Un appartement proche du centre.',
      prix: 285000,
      codePostal: 4000,
      localite: 'Liège',
      province: 'Liège',
      adresseConfidentielle: false,
      rue: 'Rue des Guillemins',
      numero: 12,
      boite: '3B',
      typeBien: 'Appartement',
      typeTransaction: 'Vente',
      emailContact: null,
      telephoneContact: null,
      peb: 'B',
      documentPeb: '/uploads/peb/12/certificat.pdf',
      images: [
        {
          url: '/images/properties/12/facade.webp',
          ordre: 1,
          texteAlternatif: 'Façade du bien',
        },
      ],
      vues360: [
        {
          libelle: 'Séjour',
          url: '/images/properties/12/360/sejour.jpg',
          ordre: 1,
          texteAlternatif: 'Vue panoramique du séjour',
        },
      ],
      documentsAdditionnels: [
        {
          id: 8,
          nom: 'Plan du bien.pdf',
          chemin: '/uploads/documents-biens/12/plan.pdf',
          typeMime: 'application/pdf',
          tailleOctets: 2048,
          ordre: 0,
        },
      ],
      caracteristiques: {
        anneeConstruction: 2018,
        surfaceHabitable: 95,
        surfaceTerrain: 0,
        surfaceJardin: 0,
        surfaceTerrasse: 12,
        etage: 3,
        nombreEtages: 6,
        nombreChambres: 2,
        nombreSallesDeBain: 1,
        nombreToilettes: 1,
        consommationEnergie: 112,
        numeroPeb: 'PEB-12',
        etat: 'Bon état',
        etatVente: 'Disponible',
        typeConfiguration: 'Traversant',
        typeChauffage: 'Gaz',
      },
      equipements: {
        garage: false,
        parking: true,
        jardin: false,
        balcon: true,
        cave: true,
        terrasse: true,
        grenier: false,
        ascenseur: true,
        piscine: false,
        cheminee: false,
      },
      nombreFavoris: 4,
      informationsAnnexes: ['Libre à l’acte'],
    };

    service.getById(12).subscribe((response) => {
      expect(response).toEqual({
        ...expectedResponse,
        documentPeb: `${environment.apiUrl}/uploads/peb/12/certificat.pdf`,
        images: [
          {
            ...expectedResponse.images[0],
            url: `${environment.apiUrl}/images/properties/12/facade.webp`,
          },
        ],
        vues360: [
          {
            ...expectedResponse.vues360[0],
            url: `${environment.apiUrl}/images/properties/12/360/sejour.jpg`,
          },
        ],
        documentsAdditionnels: [
          {
            ...expectedResponse.documentsAdditionnels![0],
            chemin: `${environment.apiUrl}/uploads/documents-biens/12/plan.pdf`,
          },
        ],
      });
    });

    const request = httpTestingController.expectOne(`${environment.apiUrl}/api/biens/12`);

    expect(request.request.method).toBe('GET');

    request.flush(expectedResponse);
  });
});
