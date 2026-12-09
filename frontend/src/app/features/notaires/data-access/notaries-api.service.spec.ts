import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { environment } from '../../../../../environments/environments';
import { NotariesApiService } from './notaries-api.service';

describe('NotariesApiService', () => {
  let service: NotariesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(NotariesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('transmet les trois critères à la route de recherche', () => {
    service.search({ name: 'Jean Dubois', city: 'Liège', province: 'Liège' }).subscribe();

    const request = http.expectOne((req) => req.url === `${environment.apiUrl}/api/notaries/search`);
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('name')).toBe('Jean Dubois');
    expect(request.request.params.get('city')).toBe('Liège');
    expect(request.request.params.get('province')).toBe('Liège');
    request.flush([]);
  });

  it('omet les critères vides', () => {
    service.search({ name: null, city: null, province: 'Anvers' }).subscribe();

    const request = http.expectOne((req) => req.url === `${environment.apiUrl}/api/notaries/search`);
    expect(request.request.params.keys()).toEqual(['province']);
    expect(request.request.params.get('province')).toBe('Anvers');
    request.flush([]);
  });

  it('recherche tous les notaires sans filtre', () => {
    service.search({ name: null, city: null, province: null }).subscribe();
    http.expectOne(`${environment.apiUrl}/api/notaries/search`).flush([]);
  });

  it('récupère uniquement les favoris éligibles et les adapte à la sélection du bien', () => {
    service.getFavoriteProperty().subscribe((result) => {
      expect(result).toEqual([
        {
          id: '18',
          title: 'Maison à Liège',
          location: '4000 Liège',
          imageUrl: `${environment.apiUrl}/images/maison.jpg`,
          price: 250000,
          transactionType: 'purchase',
          statusLabel: null,
        },
      ]);
    });

    const request = http.expectOne(`${environment.apiUrl}/api/biens/favoris?withoutActiveNotaryAssociation=true`);
    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(true);
    request.flush([
      {
        id: 18,
        titre: 'Maison à Liège',
        codePostal: '4000',
        localite: 'Liège',
        imagePrincipale: '/images/maison.jpg',
        prix: 250000,
        typeTransaction: 'Vente',
      },
    ]);
  });

  it('retourne une liste vide si aucun favori n’est éligible', () => {
    service.getFavoriteProperty().subscribe((result) => expect(result).toEqual([]));
    http.expectOne(`${environment.apiUrl}/api/biens/favoris?withoutActiveNotaryAssociation=true`).flush([]);
  });

  it('envoie une demande avec le bien sélectionné et retourne le reçu', () => {
    const receipt = {
      requestId: 'request-1', notaryId: 'notary-1', fileId: '18',
      notaryName: 'Claire Dubois', officeName: null, fileTitle: 'Maison',
      fileLocation: '4000 Liège', submittedAtUtc: '2026-12-08T10:00:00Z', status: 'pending',
    };
    service.createAssociationRequest({ notaryId: 'notary-1', fileId: '18', message: 'Bonjour' })
      .subscribe((result) => expect(result).toEqual(receipt));

    const request = http.expectOne(`${environment.apiUrl}/api/notaries/association-requests`);
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.body).toEqual({ notaryId: 'notary-1', bienId: 18, message: 'Bonjour' });
    request.flush(receipt);
  });

  it('récupère les provinces du référentiel sans les filtrer', () => {
    const provinces = [
      { id: 1, libelle: 'Liège' },
      { id: 2, libelle: 'Anvers' },
      { id: 3, libelle: 'Bruxelles-Capitale' },
    ];
    service.getProvinces().subscribe((result) => expect(result).toEqual(provinces));

    const request = http.expectOne(`${environment.apiUrl}/api/biens/filtres`);
    expect(request.request.method).toBe('GET');
    request.flush({ provinces });
  });
});
