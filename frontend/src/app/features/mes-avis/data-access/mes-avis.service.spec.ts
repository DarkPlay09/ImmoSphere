import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';

import { environment } from '../../../../../environments/environments';
import { buildAchat, buildAvis } from '../data/achat-avis.mock';
import { MesAvisService } from './mes-avis.service';

describe('MesAvisService', () => {
  const apiUrl = `${environment.apiUrl}/api`;
  let service: MesAvisService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(MesAvisService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lit les achats de l’utilisateur connecté avec GET /api/mes-achats-avis, sans identifiant', async () => {
    const achats = [buildAchat(1)];
    const result = firstValueFrom(service.getMesAchats());

    const request = http.expectOne(`${apiUrl}/mes-achats-avis`);
    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    request.flush(achats);

    expect(await result).toEqual(achats);
  });

  it('publie l’avis avec POST /api/ventes/{venteId}/avis', async () => {
    const avis = buildAvis();
    const result = firstValueFrom(service.publier(7, { rating: 4, comment: 'Vendeur réactif.' }));

    const request = http.expectOne(`${apiUrl}/ventes/7/avis`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ rating: 4, comment: 'Vendeur réactif.' });
    request.flush(avis, { status: 201, statusText: 'Created' });

    expect(await result).toEqual(avis);
  });

  it('supprime l’avis avec DELETE /api/ventes/{venteId}/avis', async () => {
    const result = firstValueFrom(service.supprimer(7));

    const request = http.expectOne(`${apiUrl}/ventes/7/avis`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });

    await expect(result).resolves.toBeNull();
  });

  it('propage l’erreur de l’API avec son code', async () => {
    const result = firstValueFrom(service.publier(7, { rating: 4, comment: 'Encore' }));

    http
      .expectOne(`${apiUrl}/ventes/7/avis`)
      .flush({ code: 'AVIS_ALREADY_EXISTS', message: 'déjà publié' }, { status: 409, statusText: 'Conflict' });

    const error = await result.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(HttpErrorResponse);
    expect((error as HttpErrorResponse).status).toBe(409);
    expect((error as HttpErrorResponse).error.code).toBe('AVIS_ALREADY_EXISTS');
  });
});
