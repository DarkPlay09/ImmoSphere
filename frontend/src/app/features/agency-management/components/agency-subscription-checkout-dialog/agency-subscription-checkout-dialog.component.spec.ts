import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { Subject, of, throwError } from 'rxjs';

import { AgencySubscriptionService } from '../../data-access/agency-subscription.service';
import {
  AgencyAvailablePlan,
  AgencySubscription,
  AgencySubscriptionPlan,
} from '../../models/agency-subscription.model';
import {
  addDays,
  checkoutFailure,
  formatPrice,
  isPlanSubscribable,
  renewOffer,
  subscribeOffer,
  todayIso,
} from '../../pages/agency-subscription/agency-subscription-checkout';
import {
  AgencySubscriptionCheckoutDialogComponent,
  CheckoutCloseResult,
} from './agency-subscription-checkout-dialog.component';

const PREMIUM: AgencyAvailablePlan = {
  id: 2,
  name: 'Premium',
  durationDays: 30,
  listingLimit: null,
  isCurrent: true,
  price: 10,
  features: { unlimitedListings: true, aiImageEditing: true, virtualTour360: true },
};

const CURRENT: AgencySubscriptionPlan = {
  status: 'ACTIVE',
  planName: 'Premium',
  durationDays: 30,
  startDate: '2026-11-05',
  endDate: '2027-11-05',
};

const UPDATED: AgencySubscription = {
  subscription: { ...CURRENT, startDate: '2026-12-04', endDate: '2027-01-04' },
  listingLimit: null,
  publishedListingsCount: 6,
  agentsCount: 3,
  features: { unlimitedListings: true, aiImageEditing: true, virtualTour360: true },
};

const httpError = (status: number, code?: string): HttpErrorResponse =>
  new HttpErrorResponse({ status, error: code ? { code } : null });

describe('agency-subscription-checkout (fonctions pures)', () => {
  it('ajoute des jours sans décalage de fuseau, y compris en fin de mois et d’année', () => {
    expect(addDays('2026-12-04', 30)).toBe('2027-01-03');
    expect(addDays('2027-02-27', 2)).toBe('2027-03-01');
    expect(addDays('2026-03-28', 2)).toBe('2026-03-30');
    expect(todayIso(new Date(Date.UTC(2026, 11, 4, 23, 30)))).toBe('2026-12-04');
  });

  it('calcule l’offre de souscription d’un mois et refuse une formule gratuite ou incomplète', () => {
    expect(subscribeOffer(PREMIUM, '2026-12-04')).toEqual({
      planName: 'Premium',
      durationDays: 30,
      price: 10,
      period: { startDate: '2026-12-04', endDate: '2027-01-04', previousEndDate: null },
    });
    expect(subscribeOffer({ ...PREMIUM, price: null }, '2026-12-04')).toBeNull();
    expect(isPlanSubscribable({ ...PREMIUM, durationDays: 0 })).toBe(false);
    expect(isPlanSubscribable({ ...PREMIUM, price: 0 })).toBe(false);
  });

  it('prolonge le renouvellement d’un mois à partir de l’échéance actuelle', () => {
    expect(renewOffer(CURRENT, PREMIUM)?.period).toEqual({
      startDate: '2027-11-05',
      endDate: '2027-12-05',
      previousEndDate: '2027-11-05',
    });
    expect(renewOffer({ ...CURRENT, startDate: null }, PREMIUM)?.period.startDate).toBe(
      '2027-11-05',
    );
    expect(renewOffer({ ...CURRENT, endDate: null }, PREMIUM)).toBeNull();
    expect(renewOffer(CURRENT, { ...PREMIUM, durationDays: null })).toBeNull();
  });

  it('formate le prix en euros selon la langue', () => {
    expect(formatPrice(19.99, 'fr')).toMatch(/19,99\s€/);
    expect(formatPrice(19.99, 'en')).toContain('€19.99');
  });

  it('classe les échecs : refus, conflit, erreur de l’espace, réseau et erreur technique', () => {
    expect(checkoutFailure(httpError(409, 'CHECKOUT_PENDING')).kind).toBe('conflict');
    expect(checkoutFailure(httpError(503, 'CHECKOUT_UNAVAILABLE')).key).toContain(
      'CHECKOUT_UNAVAILABLE',
    );
    expect(checkoutFailure(httpError(402, 'PAYMENT_DECLINED')).kind).toBe('declined');
    expect(checkoutFailure(httpError(409, 'SUBSCRIPTION_ALREADY_ACTIVE'))).toEqual({
      kind: 'conflict',
      key: 'agencyManagement.subscription.checkout.errors.SUBSCRIPTION_ALREADY_ACTIVE',
    });
    expect(checkoutFailure(httpError(404, 'AGENCE_NOT_FOUND')).key).toBe(
      'agencyManagement.errors.AGENCE_NOT_FOUND',
    );
    expect(checkoutFailure(httpError(0)).key).toBe(
      'agencyManagement.subscription.checkout.errors.network',
    );
    expect(checkoutFailure(httpError(500))).toEqual({
      kind: 'error',
      key: 'agencyManagement.subscription.checkout.errors.failed',
    });
  });
});

describe('AgencySubscriptionCheckoutDialogComponent', () => {
  let fixture: ComponentFixture<AgencySubscriptionCheckoutDialogComponent>;
  let api: {
    getPlans: ReturnType<typeof vi.fn>;
    subscribe: ReturnType<typeof vi.fn>;
    renew: ReturnType<typeof vi.fn>;
  };
  let closed: CheckoutCloseResult[];
  let completed: AgencySubscription[];

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const component = (): AgencySubscriptionCheckoutDialogComponent => fixture.componentInstance;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };
  const create = async (inputs: Record<string, unknown>): Promise<void> => {
    fixture = TestBed.createComponent(AgencySubscriptionCheckoutDialogComponent);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    component().closed.subscribe((result) => closed.push(result));
    component().completed.subscribe((result) => completed.push(result));
    await render();
  };
  const pay = async (): Promise<void> => {
    component().goToPayment();
    await render();
    component().confirmPayment();
    await render();
  };

  beforeEach(() => {
    closed = [];
    completed = [];
    api = {
      getPlans: vi.fn(() => of({ plans: [PREMIUM], paymentSimulationEnabled: true })),
      subscribe: vi.fn(() => of(UPDATED)),
      renew: vi.fn(() => of(UPDATED)),
    };
    TestBed.configureTestingModule({
      imports: [AgencySubscriptionCheckoutDialogComponent],
      providers: [provideTranslateService(), { provide: AgencySubscriptionService, useValue: api }],
    });
  });

  it('affiche le récapitulatif puis l’encart de paiement simulé sans aucun champ bancaire', async () => {
    await create({
      mode: 'subscribe',
      plan: { ...PREMIUM, isCurrent: false },
      paymentSimulationEnabled: true,
    });

    expect(element().querySelector('.subscription-summary')?.textContent).toContain('Premium');
    expect(element().querySelector('.checkout-dialog__simulation')).toBeNull();

    component().goToPayment();
    await render();

    expect(element().querySelector('.checkout-dialog__simulation')).not.toBeNull();
    expect(element().querySelectorAll('input[type="radio"]').length).toBe(2);
    expect(element().querySelectorAll('input:not([type="radio"])').length).toBe(0);
  });

  it('masque le choix du résultat quand le serveur n’autorise pas la simulation', async () => {
    await create({ mode: 'subscribe', plan: PREMIUM, paymentSimulationEnabled: false });
    component().goToPayment();
    await render();

    expect(element().querySelector('.checkout-dialog__choices')).toBeNull();
  });

  it('avertit sans bloquer quand la formule choisie compte moins d’annonces que celles en ligne (I2)', async () => {
    await create({
      mode: 'subscribe',
      plan: { ...PREMIUM, listingLimit: 5 },
      publishedListingsCount: 7,
    });

    const warning = element().querySelector('.checkout-dialog__over-limit');
    expect(warning?.textContent).toContain(
      'agencyManagement.subscription.checkout.overLimit.title',
    );
    expect(component().overLimitParams()).toEqual({ count: 7, limit: 5, plan: PREMIUM.name });

    component().goToPayment();
    await render();
    expect(component().step()).toBe('payment');
  });

  it('refuse l’ouverture d’une formule à 0 € (le gratuit n’est pas une souscription)', async () => {
    await create({
      mode: 'subscribe',
      plan: { ...PREMIUM, price: 0 },
      paymentSimulationEnabled: true,
    });

    expect(component().step()).toBe('conflict');
    expect(api.subscribe).not.toHaveBeenCalled();
  });

  it('garde l’étape de paiement simulé pour une formule payante', async () => {
    await create({ mode: 'subscribe', plan: PREMIUM, paymentSimulationEnabled: true });

    component().continueFromSummary();
    await render();

    expect(api.subscribe).not.toHaveBeenCalled();
    expect(component().step()).toBe('payment');
  });

  it('n’avertit pas quand la formule choisie suffit', async () => {
    await create({ mode: 'subscribe', plan: PREMIUM, publishedListingsCount: 50 });

    expect(element().querySelector('.checkout-dialog__over-limit')).toBeNull();
  });

  it('envoie le choix à Stripe en un clic depuis le récapitulatif', async () => {
    api.subscribe.mockReturnValueOnce(throwError(() => httpError(503)));
    await create({ mode: 'subscribe', plan: PREMIUM, paymentSimulationEnabled: false });
    component().continueFromSummary();
    await render();
    expect(api.subscribe).toHaveBeenCalledWith(PREMIUM.id, false);
    expect(component().step()).toBe('error');
  });

  it('bloque une redirection externe sans activer la formule', async () => {
    api.subscribe.mockReturnValueOnce(
      of({ checkoutUrl: 'https://checkout.stripe.com.example.org/' }),
    );
    await create({ mode: 'subscribe', plan: PREMIUM });
    await pay();
    expect(completed).toEqual([]);
    expect(component().step()).toBe('error');
  });

  it('souscrit, affiche le succès avec les dates et transmet l’abonnement à la page', async () => {
    await create({ mode: 'subscribe', plan: PREMIUM, paymentSimulationEnabled: true });

    await pay();

    expect(api.subscribe).toHaveBeenCalledWith(2, false);
    expect(completed).toEqual([UPDATED]);
    expect(component().step()).toBe('success');
    expect(element().querySelector('[role="status"]')?.textContent).toContain(
      'agencyManagement.subscription.checkout.subscribe.success.title',
    );
  });

  it('affiche le refus de paiement, ne transmet rien et permet de réessayer', async () => {
    api.subscribe.mockReturnValueOnce(throwError(() => httpError(402, 'PAYMENT_DECLINED')));
    await create({ mode: 'subscribe', plan: PREMIUM, paymentSimulationEnabled: true });
    component().onSimulationChange(true);

    await pay();

    expect(api.subscribe).toHaveBeenCalledWith(2, true);
    expect(component().step()).toBe('declined');
    expect(completed).toEqual([]);
    expect(element().textContent).toContain(
      'agencyManagement.subscription.checkout.subscribe.declined.title',
    );

    component().retryPayment();
    await render();
    expect(component().step()).toBe('payment');
  });

  it('erreur technique : message et fermeture qui demande de relire l’état de l’abonnement', async () => {
    api.subscribe.mockReturnValueOnce(throwError(() => httpError(500)));
    await create({ mode: 'subscribe', plan: PREMIUM });

    await pay();

    expect(component().step()).toBe('error');
    expect(element().textContent).toContain('agencyManagement.subscription.checkout.errors.failed');
    component().close();
    expect(closed).toEqual(['refresh']);
  });

  it('conflit 409 : message du code et relecture à la fermeture', async () => {
    api.subscribe.mockReturnValueOnce(
      throwError(() => httpError(409, 'SUBSCRIPTION_ALREADY_ACTIVE')),
    );
    await create({ mode: 'subscribe', plan: PREMIUM });

    await pay();

    expect(component().step()).toBe('conflict');
    expect(element().textContent).toContain(
      'agencyManagement.subscription.checkout.errors.SUBSCRIPTION_ALREADY_ACTIVE',
    );
    component().close();
    expect(closed).toEqual(['refresh']);
  });

  it('annuler ferme sans appeler l’API et conserve l’abonnement', async () => {
    await create({ mode: 'subscribe', plan: PREMIUM });

    component().close();

    expect(closed).toEqual(['unchanged']);
    expect(api.subscribe).not.toHaveBeenCalled();
    expect(api.renew).not.toHaveBeenCalled();
  });

  it('empêche la fermeture et un second envoi pendant le paiement', async () => {
    const pending = new Subject<AgencySubscription>();
    api.subscribe.mockReturnValueOnce(pending);
    await create({ mode: 'subscribe', plan: PREMIUM });

    await pay();
    component().confirmPayment();
    component().close();

    expect(api.subscribe).toHaveBeenCalledTimes(1);
    expect(closed).toEqual([]);
    expect(element().textContent).toContain(
      'agencyManagement.subscription.checkout.actions.paying',
    );
  });

  it('renouvellement : lit la formule actuelle, montre l’échéance actuelle et prolonge', async () => {
    await create({ mode: 'renew', currentPlan: CURRENT });

    expect(api.getPlans).toHaveBeenCalledTimes(1);
    expect(element().querySelector('.subscription-summary')?.textContent).toContain(
      'agencyManagement.subscription.checkout.summary.currentEnd',
    );
    expect(component().offer()?.period.endDate).toBe('2027-12-05');

    await pay();

    expect(api.renew).toHaveBeenCalledWith(false);
    expect(component().step()).toBe('success');
  });

  it('renouvellement impossible sans formule actuelle souscriptible', async () => {
    api.getPlans.mockReturnValueOnce(
      of({ plans: [{ ...PREMIUM, isCurrent: false }], paymentSimulationEnabled: false }),
    );

    await create({ mode: 'renew', currentPlan: CURRENT });

    expect(component().step()).toBe('conflict');
    expect(api.renew).not.toHaveBeenCalled();
  });
});
