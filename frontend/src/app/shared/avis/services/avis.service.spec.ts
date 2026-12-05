import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { AvisPage } from '../models/avis.model';
import { AVIS_PAGE_SIZE, AvisService } from './avis.service';

describe('AvisService', () => {
  const url = `${environment.apiUrl}/api/agences/33/avis`;
  let service: AvisService;
  let http: HttpTestingController;

  const page: AvisPage = {
    averageRating: 4.7,
    reviewCount: 3,
    ratingDistribution: [
      { rating: 5, count: 2 },
      { rating: 4, count: 1 },
      { rating: 3, count: 0 },
      { rating: 2, count: 0 },
      { rating: 1, count: 0 },
    ],
    page: 1,
    pageSize: AVIS_PAGE_SIZE,
    reviews: [
      { id: 12, authorName: 'Karim E.', rating: 5, comment: 'Excellent.', publishedAt: '2026-10-25T10:40:00Z' },
    ],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(AvisService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('appelle GET /api/agences/{agenceId}/avis avec la première page de 10 avis par défaut', async () => {
    const result = firstValueFrom(service.getByAgence(33));

    const request = http.expectOne((req) => req.url === url);
    expect(request.request.method).toBe('GET');
    expect(AVIS_PAGE_SIZE).toBe(10);
    expect(request.request.params.get('page')).toBe('1');
    expect(request.request.params.get('pageSize')).toBe('10');
    request.flush(page);

    expect(await result).toEqual(page);
  });

  it('envoie la page et la taille demandées', () => {
    service.getByAgence(33, 2, 5).subscribe();

    const params = http.expectOne((req) => req.url === url).request.params;
    expect(params.keys()).toEqual(['page', 'pageSize']);
    expect(params.get('page')).toBe('2');
    expect(params.get('pageSize')).toBe('5');
  });

  it('appelle GET /api/biens/{bienId}/avis pour les avis du vendeur d’un bien', () => {
    service.getByBien(2, 3).subscribe();

    const request = http.expectOne((req) => req.url === `${environment.apiUrl}/api/biens/2/avis`);
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('page')).toBe('3');
    expect(request.request.params.get('pageSize')).toBe(String(AVIS_PAGE_SIZE));
  });

  it('transmet une agence sans avis telle quelle (note `null`)', async () => {
    const empty: AvisPage = { ...page, averageRating: null, reviewCount: 0, reviews: [] };
    const result = firstValueFrom(service.getByAgence(33));

    http.expectOne((req) => req.url === url).flush(empty);

    expect(await result).toEqual(empty);
  });

  it('propage les erreurs de pagination, d’agence inconnue, serveur et réseau', async () => {
    const invalidPage = firstValueFrom(service.getByAgence(33, 0));
    http
      .expectOne((req) => req.url === url)
      .flush({ code: 'INVALID_PAGE', message: 'Page' }, { status: 400, statusText: 'Bad Request' });
    await expect(invalidPage).rejects.toMatchObject({ status: 400 });

    const unknown = firstValueFrom(service.getByAgence(33));
    http
      .expectOne((req) => req.url === url)
      .flush({ code: 'AGENCE_NOT_FOUND', message: 'Inconnue' }, { status: 404, statusText: 'Not Found' });
    await expect(unknown).rejects.toMatchObject({ status: 404 });

    const serverError = firstValueFrom(service.getByAgence(33));
    http.expectOne((req) => req.url === url).flush(null, { status: 500, statusText: 'Server Error' });
    await expect(serverError).rejects.toMatchObject({ status: 500 });

    const networkError = firstValueFrom(service.getByAgence(33));
    http.expectOne((req) => req.url === url).error(new ProgressEvent('error'));
    await expect(networkError).rejects.toMatchObject({ status: 0 });
  });

  it('envoie POST /api/avis/{avisId}/signalement pour signaler un avis public', async () => {
    const response = {
      id: 4,
      avisId: 12,
      motif: 'SPAM' as const,
      commentaire: 'Pub',
      reportedAt: '2026-12-05T20:00:00Z',
      status: 'EN_ATTENTE',
    };
    const result = firstValueFrom(service.reportReview(12, { motif: 'SPAM', commentaire: 'Pub' }));

    const request = http.expectOne(`${environment.apiUrl}/api/avis/12/signalement`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ motif: 'SPAM', commentaire: 'Pub' });
    request.flush(response);

    expect(await result).toEqual(response);
  });
});
