import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../../../environments/environments';
import { NotaryRequestsService } from './notary-requests.service';
import type { NotaryRequests } from '../models/notary-requests.model';

describe('NotaryRequestsService', () => {
  const url = `${environment.apiUrl}/api/notaries/association-requests`;
  let service: NotaryRequestsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), NotaryRequestsService],
    });
    service = TestBed.inject(NotaryRequestsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('charge les demandes et partage le compteur sans doublonner un appel en cours', () => {
    const data: NotaryRequests = {
      counts: { pending: 1, accepted: 0, refused: 0 },
      requests: [{
        id: 'request-1', reference: 'request-1', status: 'pending',
        transactionType: 'purchase', receivedAt: '2026-12-09T10:00:00Z',
        client: { id: 'client-1', firstName: 'Jean', lastName: 'Dupont', avatarUrl: null },
        property: { id: '18', reference: '18', title: 'Maison', city: 'Liège',
          postalCode: '4000', locationLabel: null, imageUrl: 'images/maison.jpg', price: 250000, peb: 'B' },
      }],
    };
    service.load();
    service.load();
    expect(service.state().status).toBe('loading');
    const request = http.expectOne(url);
    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(true);
    request.flush(data);
    expect(service.pendingCount()).toBe(1);
    expect(service.data()?.requests[0].property.imageUrl).toBe(`${environment.apiUrl}/images/maison.jpg`);
    http.expectNone(url);
  });

  it('distingue une erreur de chargement d’une liste vide et permet de réessayer', () => {
    service.load();
    http.expectOne(url).flush({}, { status: 500, statusText: 'Server error' });
    expect(service.state().status).toBe('error');
    expect(service.pendingCount()).toBeNull();
    service.load();
    http.expectOne(url).flush({ counts: { pending: 0, accepted: 0, refused: 0 }, requests: [] });
    expect(service.state().status).toBe('loaded');
    expect(service.pendingCount()).toBe(0);
    expect(service.data()?.requests).toEqual([]);
  });
});
