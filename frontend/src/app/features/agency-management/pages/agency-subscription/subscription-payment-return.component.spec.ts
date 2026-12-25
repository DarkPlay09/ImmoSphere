import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { SubscriptionPaymentReturnComponent } from './subscription-payment-return.component';

describe('SubscriptionPaymentReturnComponent', () => {
  const id = 'a'.repeat(32);
  const waiting = { id, etat: 'attente', peutFermer: true, renouvellement: false };
  function render(params: Record<string, string>, agency = false) {
    const navigate = vi.fn();
    TestBed.configureTestingModule({
      imports: [SubscriptionPaymentReturnComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: Router, useValue: { navigate } },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(params) } },
        },
      ],
    });
    const fixture = TestBed.createComponent(SubscriptionPaymentReturnComponent);
    fixture.componentRef.setInput('agency', agency);
    const component = fixture.componentInstance;
    const confirmed = vi.fn();
    component.confirmed.subscribe(confirmed);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    const read = () =>
      http.expectOne((r) => r.method === 'GET' && r.url.endsWith('/stripe/tentatives'));
    return { fixture, component, confirmed, navigate, http, read };
  }
  afterEach(() => {
    vi.useRealTimers();
    TestBed.inject(HttpTestingController).verify();
  });

  it('ne confirme rien à partir du seul paramètre de retour', () => {
    const { component, confirmed, navigate } = render({ stripe: 'retour' });
    expect(component.notice()).toBe('unavailable');
    expect(confirmed).not.toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ replaceUrl: true, queryParamsHandling: 'merge' }),
    );
  });

  it('attend la confirmation et actualise une seule fois après renouvellement', () => {
    vi.useFakeTimers();
    const { component, confirmed, read } = render({ stripe: 'retour', tentative: id }, true);
    const req = read();
    expect(req.request.params.get('agence')).toBe('true');
    expect(req.request.params.get('tentative')).toBe(id);
    req.flush(waiting);
    expect(confirmed).not.toHaveBeenCalled();
    vi.advanceTimersByTime(2000);
    read().flush({ ...waiting, etat: 'paye', renouvellement: true });
    expect(component.notice()).toBe('renewed');
    expect(confirmed).toHaveBeenCalledTimes(1);
    vi.advanceTimersByTime(30000);
  });

  it('ferme uniquement sur demande explicite et attend la réponse du serveur', () => {
    const { component, confirmed, read, http } = render({ stripe: 'annule', tentative: id });
    read().flush(waiting);
    expect(component.notice()).toBe('cancelled');
    component.closeSession();
    component.closeSession();
    http
      .expectOne((r) => r.method === 'POST' && r.url.endsWith('/' + id + '/fermer'))
      .flush({ ...waiting, etat: 'expire' });
    expect(component.notice()).toBe('expired');
    expect(confirmed).not.toHaveBeenCalled();
  });

  it('recherche une session abandonnée et accepte une confirmation tardive', () => {
    const { component, confirmed, read } = render({});
    const req = read();
    expect(req.request.params.has('tentative')).toBe(false);
    req.flush(waiting);
    component.check();
    read().flush({ ...waiting, etat: 'paye' });
    expect(component.notice()).toBe('activated');
    expect(confirmed).toHaveBeenCalledOnce();
  });

  it('arrête les vérifications automatiques après huit réponses', () => {
    vi.useFakeTimers();
    const { component, read, confirmed } = render({ stripe: 'retour', tentative: id });
    for (let i = 0; i < 8; i++) {
      read().flush(waiting);
      vi.advanceTimersByTime(2000);
    }
    expect(component.busy()).toBe(false);
    expect(confirmed).not.toHaveBeenCalled();
  });
});
