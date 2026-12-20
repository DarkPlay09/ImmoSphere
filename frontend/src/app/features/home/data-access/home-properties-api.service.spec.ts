import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import { environment } from '../../../../../environments/environments';

import { BienAccueilResponseDto } from './home-property.model';
import { HomePropertiesApiService } from './home-properties-api.service';

describe('HomePropertiesApiService', () => {
  const url = `${environment.apiUrl}/api/accueil/biens`;
  const bien: BienAccueilResponseDto = {
    id: 12,
    titre: 'Maison avec jardin',
    prix: 325_000,
    localite: 'Liège',
    codePostal: '4000',
    region: 'wallonia',
    typeBien: 'Maison',
    typeTransaction: 'Vente',
    imagePrincipale: '/uploads/biens/12/facade.jpg',
    peb: 'B',
    nombreChambres: 3,
    nombreSallesDeBain: 1,
    surfaceHabitable: 145,
    visite360: false,
    etatCommercial: null,
    autoriseVisites: true,
  };

  let service: HomePropertiesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(HomePropertiesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('affiche la photo principale réellement renvoyée par l’API', async () => {
    const result = firstValueFrom(service.getProperties());

    http.expectOne(url).flush([bien]);

    expect((await result)[0]?.imageUrl).toBe(
      `${environment.apiUrl}/uploads/biens/12/facade.jpg`,
    );
  });

  it('utilise le logo uniquement lorsque le bien ne possède aucune photo', async () => {
    const result = firstValueFrom(service.getProperties());

    http.expectOne(url).flush([{ ...bien, imagePrincipale: null }]);

    expect((await result)[0]?.imageUrl).toBe('/logo/logo-immosphere.png');
  });
});
