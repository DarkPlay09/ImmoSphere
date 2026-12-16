import { provideHttpClient } from '@angular/common/http';

import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { TestBed } from '@angular/core/testing';

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { environment } from '../../../../../environments/environments';

import { PropertyViewHistoryApiService } from './property-view-history-api.service';

describe('PropertyViewHistoryApiService', () => {
  let service: PropertyViewHistoryApiService;
  let http: HttpTestingController;

  const apiUrl = `${environment.apiUrl}/api/property-view-history`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PropertyViewHistoryApiService);

    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  it('récupère l’historique du compte connecté', () => {
    const expected = [
      {
        propertyId: 5,
        viewedAt: '2026-12-16T10:00:00Z',
      },
    ];

    const next = vi.fn();

    service.getHistory().subscribe(next);

    const request = http.expectOne(apiUrl);

    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(true);

    request.flush(expected);

    expect(next).toHaveBeenCalledWith(expected);
  });

  it('enregistre une consultation', () => {
    service.record(5).subscribe();

    const request = http.expectOne(`${apiUrl}/5`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toBeNull();
    expect(request.request.withCredentials).toBe(true);

    request.flush(null, {
      status: 204,
      statusText: 'No Content',
    });
  });

  it('efface l’historique', () => {
    service.clear().subscribe();

    const request = http.expectOne(apiUrl);

    expect(request.request.method).toBe('DELETE');
    expect(request.request.withCredentials).toBe(true);

    request.flush(null, {
      status: 204,
      statusText: 'No Content',
    });
  });

  it('propage une erreur d’authentification', () => {
    const error = vi.fn();

    service.getHistory().subscribe({ error });

    const request = http.expectOne(apiUrl);

    request.flush(null, {
      status: 401,
      statusText: 'Unauthorized',
    });

    expect(error.mock.calls[0][0].status).toBe(401);
  });
});
