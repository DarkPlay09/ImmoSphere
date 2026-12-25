import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencySubscriptionService } from '../../data-access/agency-subscription.service';
import {
  AgencyAvailablePlan,
  AgencyPlansCatalogue,
  AgencySubscription,
  AgencySubscriptionPlan,
} from '../../models/agency-subscription.model';
import { AgencySubscriptionPageComponent } from './agency-subscription-page.component';
import {
  cancelErrorKey,
  commitmentText,
  formatPlanDate,
  freeListingLimitOf,
  listingQuotaState,
  planDurationText,
  renewalText,
  usagePercent,
} from './agency-subscription-view';

const PLAN: AgencySubscriptionPlan = {
  status: 'ACTIVE',
  planName: 'Premium',
  durationDays: 30,
  startDate: '2026-01-15',
  endDate: '2026-02-15',
};

const CANCELLED_PLAN: AgencySubscriptionPlan = {
  ...PLAN,
  status: 'CANCELLED',
};

const SUBSCRIPTION: AgencySubscription = {
  subscription: PLAN,
  listingLimit: null,
  publishedListingsCount: 6,
  agentsCount: 3,
  features: { unlimitedListings: true, aiImageEditing: true, virtualTour360: true },
};

const CANCELLED_SUBSCRIPTION: AgencySubscription = {
  ...SUBSCRIPTION,
  subscription: CANCELLED_PLAN,
  listingLimit: 2,
  features: { unlimitedListings: false, aiImageEditing: false, virtualTour360: true },
};

const AVAILABLE_PLANS: AgencyAvailablePlan[] = [
  {
    id: 2,
    name: 'Premium',
    durationDays: 30,
    listingLimit: null,
    isCurrent: true,
    price: 10,
    features: { unlimitedListings: true, aiImageEditing: true, virtualTour360: true },
  },
];

const CATALOGUE: AgencyPlansCatalogue = { plans: AVAILABLE_PLANS, paymentSimulationEnabled: true };

describe('AgencySubscriptionPageComponent', () => {
  let fixture: ComponentFixture<AgencySubscriptionPageComponent>;
  let api: {
    getSubscription: ReturnType<typeof vi.fn>;
    getPlans: ReturnType<typeof vi.fn>;
    cancelSubscription: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = {
      getSubscription: vi.fn(() => of(SUBSCRIPTION)),
      getPlans: vi.fn(() => of(CATALOGUE)),
      cancelSubscription: vi.fn(() => of(CANCELLED_SUBSCRIPTION)),
    };
    TestBed.configureTestingModule({
      imports: [AgencySubscriptionPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideTranslateService(), { provide: AgencySubscriptionService, useValue: api }],
    });
    fixture = TestBed.createComponent(AgencySubscriptionPageComponent);
  });

  it('affiche la formule active, son engagement et son échéance', async () => {
    await render();

    expect(element().querySelector('.agency-subscription__plan-name')?.textContent).toContain(
      'Premium',
    );
    expect(element().querySelector('.agency-subscription__status')).not.toBeNull();
    expect(element().querySelectorAll('.agency-subscription__fact').length).toBe(2);
    expect(element().textContent).toContain('agencyManagement.subscription.plan.monthlySince');
    expect(element().textContent).toContain('agencyManagement.subscription.plan.endsOn');
  });

  it('affiche les annonces illimitées en Premium, les services inclus et masque la carte Équipe (D3)', async () => {
    await render();

    expect(element().querySelector('[role="progressbar"]')).toBeNull();
    expect(element().textContent).toContain(
      'agencyManagement.subscription.listings.activeUnlimited',
    );
    expect(element().textContent).toContain('agencyManagement.subscription.listings.unlimited');
    expect(element().querySelectorAll('.subscription-capacities__card').length).toBe(2);
    expect(element().textContent).not.toContain('agencyManagement.subscription.team.value');
    expect(element().textContent).toContain('agencyManagement.subscription.services.aiIncluded');
    expect(element().textContent).toContain(
      'agencyManagement.subscription.services.virtualTourFree',
    );
    expect(element().querySelector('.subscription-comparison')).not.toBeNull();
    expect(element().querySelector('.subscription-comparison__cta')).toBeNull();
  });

  it('affiche le comparatif Sans abonnement / Premium et propose de passer à Premium lorsque la limite est atteinte', async () => {
    api.getSubscription.mockReturnValue(
      of({
        ...CANCELLED_SUBSCRIPTION,
        subscription: null,
        publishedListingsCount: 2,
        listingLimit: 2,
        freeListingLimit: 2,
      }),
    );
    await render();

    expect(element().textContent).toContain(
      'agencyManagement.subscription.listings.activeWithLimit',
    );
    expect(element().querySelector('.subscription-capacities__quota-callout')).not.toBeNull();
    expect(
      element().querySelector('.subscription-capacities__quota-message')?.textContent,
    ).toContain('agencyManagement.subscription.listings.full');
    const upgradeButton = element().querySelector<HTMLButtonElement>(
      '.subscription-capacities__upgrade-btn',
    )!;
    expect(upgradeButton).not.toBeNull();
    expect(element().querySelector('.subscription-comparison__cta')).not.toBeNull();

    upgradeButton.click();
    await render();
    expect(fixture.componentInstance.plansDialogOpen()).toBe(true);
  });

  it('signale une limite dépassée en gratuit : barre pleine en alerte, valeur bornée et message explicatif', async () => {
    api.getSubscription.mockReturnValue(
      of({ ...CANCELLED_SUBSCRIPTION, publishedListingsCount: 4, listingLimit: 2 }),
    );
    await render();
    const progress = element().querySelector<HTMLElement>('[role="progressbar"]')!;

    expect(progress.getAttribute('aria-valuenow')).toBe('2');
    expect(progress.getAttribute('aria-valuemax')).toBe('2');
    expect(progress.querySelector('.subscription-capacities__progress-fill--over')).not.toBeNull();
    expect(element().querySelector('.subscription-capacities__quota-callout--over')).not.toBeNull();
    expect(
      element().querySelector('.subscription-capacities__quota-message')?.textContent,
    ).toContain('agencyManagement.subscription.listings.over');
  });

  it('n’affiche aucun message de limite tant qu’une annonce de plus peut être publiée', async () => {
    await render();

    expect(element().querySelector('.subscription-capacities__quota-message')).toBeNull();
  });

  it('distingue Plus de Premium pour les particuliers et conserve le quota gratuit', async () => {
    fixture.componentRef.setInput('scope', 'personal');
    const plus = {
      ...AVAILABLE_PLANS[0],
      id: 3,
      name: 'Plus',
      price: 9.99,
      listingLimit: 10,
      features: { unlimitedListings: false, aiImageEditing: false, virtualTour360: true },
    };
    api.getSubscription.mockReturnValue(
      of({
        ...SUBSCRIPTION,
        subscription: { ...PLAN, planName: 'Plus' },
        listingLimit: 10,
        freeListingLimit: 3,
        features: plus.features,
      }),
    );
    api.getPlans.mockReturnValue(
      of({ ...CATALOGUE, plans: [plus, { ...AVAILABLE_PLANS[0], isCurrent: false }] }),
    );
    await render();
    const cards = element().querySelectorAll('.plans-dialog__card');
    expect(cards.length).toBe(3);
    expect(cards[1].getAttribute('aria-current')).toBe('true');
    expect(cards[1].querySelector('.excluded')).not.toBeNull();
    expect(cards[2].querySelector('.excluded')).toBeNull();
    expect(element().querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe(
      '10',
    );
    expect(element().querySelector('.plans-dialog__subscribe')).toBeNull();
  });

  it('ouvre le catalogue avec le compte gratuit, Premium et ses services inclus', async () => {
    await render();
    const plansButton = element().querySelector<HTMLButtonElement>(
      '.agency-subscription__actions > button',
    )!;
    plansButton.click();
    await render();

    expect(api.getPlans).toHaveBeenCalledTimes(1);
    const cards = element().querySelectorAll('app-modal .plans-dialog__card');
    expect(cards.length).toBe(2);
    expect(element().querySelector('.plans-dialog__card--current')?.textContent).toContain(
      'Premium',
    );
    expect(element().textContent).toContain(
      'agencyManagement.subscription.plansDialog.features.unlimitedListings',
    );
    expect(element().textContent).toContain(
      'agencyManagement.subscription.plansDialog.features.aiImageEditing',
    );
    expect(element().textContent).toContain(
      'agencyManagement.subscription.plansDialog.features.virtualTour360Free',
    );
    expect(element().querySelector('.plans-dialog__badge')).not.toBeNull();
  });

  it('demande confirmation avant de résilier puis met la page à jour à l’état résilié', async () => {
    await render();

    // Ouvre le menu « Gérer mon abonnement » et clique « Résilier l'abonnement ».
    element().querySelector<HTMLButtonElement>('.manage-menu__trigger')!.click();
    await render();
    const menuItems = element().querySelectorAll<HTMLButtonElement>('[role="menuitem"]');
    // Renouveler, Résilier, puis Changer de formule (inactif).
    expect(menuItems.length).toBe(3);
    expect(menuItems[2].getAttribute('aria-disabled')).toBe('true');

    menuItems[1].click();
    await render();

    // Aucun appel tant que l'utilisateur n'a pas confirmé.
    expect(api.cancelSubscription).not.toHaveBeenCalled();
    expect(fixture.componentInstance.cancelDialogOpen()).toBe(true);

    // Confirmation : l'API est appelée et la page affiche l'état résilié.
    fixture.componentInstance.confirmCancellation();
    await render();

    expect(api.cancelSubscription).toHaveBeenCalledTimes(1);
    expect(fixture.componentInstance.cancelDialogOpen()).toBe(false);
    expect(element().querySelector('.agency-subscription__status--cancelled')).not.toBeNull();
    expect(element().textContent).toContain('agencyManagement.subscription.plan.statusCancelled');
    expect(element().textContent).toContain('agencyManagement.subscription.plan.cancelledEndsOn');
    expect(element().querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe(
      '2',
    );
    expect(element().textContent).toContain('agencyManagement.subscription.cancelSuccess.title');
  });

  it('affiche le conflit 409 dans la confirmation et recharge l’abonnement', async () => {
    const conflict = new HttpErrorResponse({
      status: 409,
      error: { code: 'SUBSCRIPTION_ALREADY_CANCELLED' },
    });
    api.cancelSubscription.mockReturnValueOnce(throwError(() => conflict));
    await render();

    fixture.componentInstance.askCancellation();
    await render();
    fixture.componentInstance.confirmCancellation();
    await render();

    expect(fixture.componentInstance.cancelDialogOpen()).toBe(true);
    expect(element().textContent).toContain(
      'agencyManagement.subscription.cancelDialog.errors.SUBSCRIPTION_ALREADY_CANCELLED',
    );
    expect(api.getSubscription).toHaveBeenCalledTimes(2);
  });

  it('indique l’absence de formule active avec la limite gratuite de 2 annonces', async () => {
    api.getSubscription.mockReturnValue(
      of({
        ...CANCELLED_SUBSCRIPTION,
        subscription: null,
        publishedListingsCount: 1,
        listingLimit: 2,
      }),
    );

    await render();

    expect(element().textContent).toContain('agencyManagement.subscription.noPlan.title');
    expect(element().querySelector('.agency-subscription__status')).toBeNull();
    expect(element().querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe(
      '2',
    );
  });

  it('sans abonnement actif, propose « Souscrire » puis ouvre le parcours de la formule Premium', async () => {
    api.getSubscription.mockReturnValue(
      of({ ...CANCELLED_SUBSCRIPTION, subscription: null, listingLimit: 2 }),
    );
    api.getPlans.mockReturnValue(
      of({ ...CATALOGUE, plans: AVAILABLE_PLANS.map((plan) => ({ ...plan, isCurrent: false })) }),
    );
    await render();

    element().querySelector<HTMLButtonElement>('.agency-subscription__subscribe')!.click();
    await render();
    const subscribeButtons = element().querySelectorAll<HTMLButtonElement>(
      'app-modal .plans-dialog__subscribe',
    );
    expect(subscribeButtons.length).toBe(1);

    subscribeButtons[0].click();
    await render();

    expect(fixture.componentInstance.plansDialogOpen()).toBe(false);
    expect(fixture.componentInstance.checkout()).toEqual({
      mode: 'subscribe',
      plan: { ...AVAILABLE_PLANS[0], isCurrent: false },
      paymentSimulationEnabled: true,
    });
    expect(
      element().querySelector('app-agency-subscription-checkout-dialog .subscription-summary'),
    ).not.toBeNull();
  });

  it('avec un abonnement actif, le catalogue ne propose pas de souscrire', async () => {
    await render();

    fixture.componentInstance.openPlansDialog();
    await render();

    expect(element().querySelectorAll('.plans-dialog__subscribe').length).toBe(0);
    expect(element().querySelector('.agency-subscription__subscribe')).toBeNull();
    expect(element().textContent).toContain('agencyManagement.subscription.plansDialog.noteActive');
  });

  it('« Renouveler l’abonnement » ouvre le parcours de renouvellement et la page reprend l’abonnement renvoyé', async () => {
    await render();

    element().querySelector<HTMLButtonElement>('.manage-menu__trigger')!.click();
    await render();
    element().querySelectorAll<HTMLButtonElement>('[role="menuitem"]')[0].click();
    await render();

    expect(fixture.componentInstance.checkout()).toEqual({ mode: 'renew' });
    const renewed = { ...SUBSCRIPTION, subscription: { ...PLAN, endDate: '2028-01-15' } };
    fixture.componentInstance.onCheckoutCompleted(renewed);
    fixture.componentInstance.closeCheckout('unchanged');
    await render();

    expect(fixture.componentInstance.checkout()).toBeNull();
    expect(fixture.componentInstance.data()).toEqual(renewed);
    expect(api.getSubscription).toHaveBeenCalledTimes(1);
  });

  it('relit l’abonnement quand le parcours se ferme sur un conflit ou une erreur', async () => {
    await render();
    fixture.componentInstance.startRenewal();

    fixture.componentInstance.closeCheckout('refresh');
    await render();

    expect(api.getSubscription).toHaveBeenCalledTimes(2);
  });

  it('affiche l’erreur de l’espace de gestion puis recharge avec « Réessayer »', async () => {
    const forbidden = new HttpErrorResponse({
      status: 403,
      error: { code: 'AGENCE_MANAGER_REQUIRED' },
    });
    api.getSubscription.mockReturnValueOnce(throwError(() => forbidden));

    await render();
    expect(element().textContent).toContain('agencyManagement.errors.AGENCE_MANAGER_REQUIRED');

    element().querySelector<HTMLButtonElement>('.agency-subscription__error button')!.click();
    await render();

    expect(api.getSubscription).toHaveBeenCalledTimes(2);
    expect(element().querySelector('.agency-subscription__plan-name')?.textContent).toContain(
      'Premium',
    );
  });
});

describe('agency-subscription-view', () => {
  it('écrit la date ISO en toutes lettres selon la langue, sans décalage de fuseau', () => {
    expect(formatPlanDate('2026-01-15', 'fr')).toBe('15 janvier 2026');
    expect(formatPlanDate('2026-01-15', 'en')).toContain('January');
    expect(formatPlanDate('15/01/2026', 'fr')).toBe('');
  });

  it('décrit l’engagement selon la durée et la date de début renseignées', () => {
    expect(commitmentText(PLAN, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.monthlySince',
      params: { date: '15 janvier 2026' },
    });
    expect(commitmentText({ ...PLAN, durationDays: 1, startDate: null }, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.durationOne',
      params: { count: 1 },
    });
    expect(commitmentText({ ...PLAN, durationDays: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.since',
    );
    expect(commitmentText({ ...PLAN, durationDays: null, startDate: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.noDuration',
    );
  });

  it('décrit le renouvellement selon le statut actif ou résilié', () => {
    expect(renewalText(PLAN, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.endsOn',
      params: { date: '15 février 2026' },
    });
    expect(renewalText({ ...PLAN, endDate: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.noEnd',
    );
    expect(renewalText(CANCELLED_PLAN, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.cancelledEndsOn',
      params: { date: '15 février 2026' },
    });
    expect(renewalText({ ...CANCELLED_PLAN, endDate: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.cancelledNoEnd',
    );
  });

  it('traduit la durée d’une formule et les erreurs de résiliation', () => {
    expect(planDurationText(30)).toEqual({
      key: 'agencyManagement.subscription.plan.monthly',
    });
    expect(planDurationText(null).key).toBe('agencyManagement.subscription.plan.noDuration');
    expect(
      cancelErrorKey(
        new HttpErrorResponse({ status: 409, error: { code: 'NO_ACTIVE_SUBSCRIPTION' } }),
      ),
    ).toBe('agencyManagement.subscription.cancelDialog.errors.NO_ACTIVE_SUBSCRIPTION');
    expect(cancelErrorKey(new HttpErrorResponse({ status: 0 }))).toBe(
      'agencyManagement.subscription.cancelDialog.errors.network',
    );
  });

  it('situe les annonces publiées par rapport à la limite', () => {
    expect(listingQuotaState(1, 2)).toBe('ok');
    expect(listingQuotaState(2, 2)).toBe('full');
    expect(listingQuotaState(4, 2)).toBe('over');
    expect(listingQuotaState(10, null)).toBe('ok');
  });

  it('borne la part utilisée de la limite entre 0 et 100', () => {
    expect(
      usagePercent({ ...CANCELLED_SUBSCRIPTION, publishedListingsCount: 1, listingLimit: 2 }),
    ).toBe(50);
    expect(
      usagePercent({ ...CANCELLED_SUBSCRIPTION, publishedListingsCount: 8, listingLimit: 2 }),
    ).toBe(100);
    expect(usagePercent({ ...SUBSCRIPTION, listingLimit: null })).toBe(0);
  });

  it('résout la limite gratuite depuis les données backend sans valeur codée dans le template', () => {
    expect(freeListingLimitOf({ ...SUBSCRIPTION, freeListingLimit: 3 })).toBe(3);
    expect(freeListingLimitOf({ ...CANCELLED_SUBSCRIPTION, listingLimit: 2 })).toBe(2);
    expect(freeListingLimitOf({ ...SUBSCRIPTION, listingLimit: null })).toBe(2);
  });
});
