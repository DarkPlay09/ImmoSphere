import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { environment } from '../../../../../environments/environments';
import {
  CreatePropertyDraftResponse,
  PropertyDraftDetail,
  PublishPropertyApiService,
} from './publish-property-api.service';

describe('PublishPropertyApiService', () => {
  let service: PublishPropertyApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PublishPropertyApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('crée un brouillon en transmettant les informations d’authentification', () => {
    const body = {
      typeBienId: 1,
      typeTransactionId: 2,
    };

    let response: CreatePropertyDraftResponse | undefined;

    service.createDraft(body).subscribe((result) => {
      response = result;
    });

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({
      id: 42,
      statutPublication: 'Brouillon',
    });

    expect(response).toEqual({
      id: 42,
      statutPublication: 'Brouillon',
    });
  });

  it('charge un brouillon en transmettant les informations d’authentification', () => {
    let response: PropertyDraftDetail | undefined;

    service.getDraft(42).subscribe((result) => {
      response = result;
    });

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon`);

    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({ id: 42, typeBienId: 1, typeTransactionId: 2 });
    expect(response?.id).toBe(42);
  });

  it('met à jour un brouillon en transmettant les informations d’authentification', () => {
    const body = {
      typeBienId: 1,
      typeTransactionId: 2,
      rue: 'Quai de la Meuse',
    };

    service.updateDraft(42, body).subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(body);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush(null);
  });

  it('dépose un certificat PEB dans un formulaire multipart', () => {
    const file = new File(['%PDF-1.7'], 'certificat.pdf', { type: 'application/pdf' });

    service.uploadPeb(42, file).subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/peb`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toBeInstanceOf(FormData);
    expect((request.request.body as FormData).get('fichier')).toBe(file);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({ url: '/uploads/peb/certificat.pdf' });
  });
});
