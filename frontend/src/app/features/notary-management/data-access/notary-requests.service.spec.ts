import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../../../environments/environments';
import { NotaryRequestsService } from './notary-requests.service';
import type { NotaryRequestDetail, NotaryRequestDetailState } from '../models/notary-request-detail.model';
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

  const pending: NotaryRequests = {
    counts: { pending: 1, accepted: 0, refused: 0 },
    requests: [{
      id: 'request-1', reference: 'request-1', status: 'pending',
      transactionType: 'purchase', receivedAt: '2026-12-09T10:00:00Z',
      client: { id: 'client-1', firstName: 'Jean', lastName: 'Dupont', avatarUrl: null },
      property: { id: '18', reference: '18', title: 'Maison', city: 'Liège',
        postalCode: '4000', locationLabel: null, imageUrl: null, price: 250000, peb: 'B' },
    }],
  };

  it('charge le détail demandé et son message', () => {
    const item = pending.requests[0];
    const detail: NotaryRequestDetail = {
      ...item,
      client: { ...item.client, email: 'client@example.test', phone: null, roleLabel: null },
      property: { ...item.property, bedrooms: 2, livingArea: 94, energyConsumption: 148, agency: null },
      deedTypeLabel: null, message: { content: 'Bonjour', sentAt: item.receivedAt },
    };
    const states: NotaryRequestDetailState[] = [];
    service.getDetail(item.id).subscribe((state) => states.push(state));
    expect(states[0]).toEqual({ status: 'loading', requestId: item.id });
    const request = http.expectOne(`${url}/${item.id}`);
    expect(request.request.method).toBe('GET');
    request.flush(detail);
    expect(states[1]).toEqual({ status: 'loaded', detail });
  });

  it('signale une erreur de détail sans modifier la liste', () => {
    const states: NotaryRequestDetailState[] = [];
    service.getDetail('request-1').subscribe((state) => states.push(state));
    http.expectOne(`${url}/request-1`).flush({}, { status: 404, statusText: 'Not Found' });
    expect(states[1].status).toBe('error');
  });

  it.each(['accept', 'refuse'] as const)('actualise les compteurs après %s', (action) => {
    service.load();
    http.expectOne(url).flush(pending);
    const operationId = service.nextOperationId();
    service.submitDecision({ operationId, requestId: 'request-1', action });
    expect(service.decisionBusy()).toBe(true);
    const request = http.expectOne(`${url}/request-1/status`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ action });
    const status = action === 'accept' ? 'accepted' : 'refused';
    request.flush({ counts: { pending: 0, accepted: action === 'accept' ? 1 : 0, refused: action === 'refuse' ? 1 : 0 },
      requests: [{ ...pending.requests[0], status }] });
    expect(service.pendingCount()).toBe(0);
    expect(service.data()?.requests[0].status).toBe(status);
    expect(service.decisionState()).toEqual({ status: 'succeeded', operationId });
    http.expectNone(url);
  });

  it('rafraîchit les demandes si une décision a déjà été prise', () => {
    service.load();
    http.expectOne(url).flush(pending);
    service.submitDecision({ operationId: service.nextOperationId(), requestId: 'request-1', action: 'refuse' });
    http.expectOne(`${url}/request-1/status`).flush({}, { status: 409, statusText: 'Conflict' });
    expect(service.decisionState().status).toBe('error');
    http.expectOne(url).flush({ counts: { pending: 0, accepted: 1, refused: 0 },
      requests: [{ ...pending.requests[0], status: 'accepted' }] });
    expect(service.pendingCount()).toBe(0);
  });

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
