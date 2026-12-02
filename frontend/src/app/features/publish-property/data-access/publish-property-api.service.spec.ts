import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { environment } from '../../../../../environments/environments';
import {
  CreatePropertyDraftResponse,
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
});
