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
  planDurationText,
  renewalText,
  usagePercent,
} from './agency-subscription-view';

const PLAN: AgencySubscriptionPlan = {
  status: 'ACTIVE',
  planName: 'Premium',
  durationDays: 365,
  startDate: '2026-01-15',
  endDate: '2027-01-15',
};

const CANCELLED_PLAN: AgencySubscriptionPlan = {
  ...PLAN,
  status: 'CANCELLED',
};

const SUBSCRIPTION: AgencySubscription = {
  subscription: PLAN,
  listingLimit: 50,
  publishedListingsCount: 6,
  agentsCount: 3,
};

const CANCELLED_SUBSCRIPTION: AgencySubscription = {
  ...SUBSCRIPTION,
  subscription: CANCELLED_PLAN,
  listingLimit: 20,
};

const AVAILABLE_PLANS: AgencyAvailablePlan[] = [
  { id: 1, name: 'Découverte (démo)', durationDays: 30, listingLimit: 5, isCurrent: false, price: 0 },
  { id: 2, name: 'Premium', durationDays: 365, listingLimit: 50, isCurrent: true, price: 19.99 },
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
      providers: [provideTranslateService(), { provide: AgencySubscriptionService, useValue: api }],
    });
    fixture = TestBed.createComponent(AgencySubscriptionPageComponent);
  });

  it('affiche la formule active, son engagement et son échéance', async () => {
    await render();

    expect(element().querySelector('.agency-subscription__plan-name')?.textContent).toContain('Premium');
    expect(element().querySelector('.agency-subscription__status')).not.toBeNull();
    expect(element().querySelectorAll('.agency-subscription__fact').length).toBe(2);
    expect(element().textContent).toContain('agencyManagement.subscription.plan.durationSince');
    expect(element().textContent).toContain('agencyManagement.subscription.plan.endsOn');
  });

  it('affiche les annonces publiées par rapport à la limite et le nombre d’agents', async () => {
    await render();
    const progress = element().querySelector<HTMLElement>('[role="progressbar"]')!;

    expect(progress.getAttribute('aria-valuenow')).toBe('6');
    expect(progress.getAttribute('aria-valuemax')).toBe('50');
    expect(progress.querySelector<HTMLElement>('.subscription-capacities__progress-fill')!.style.width).toBe('12%');
    expect(element().querySelectorAll('.subscription-capacities__card').length).toBe(2);
    expect(element().textContent).toContain('agencyManagement.subscription.team.value');
  });

  it('garde « Modifier les options de formule » visible mais inactif', async () => {
    await render();
    const optionsButton = element().querySelector<HTMLButtonElement>('.agency-subscription__plan-action button')!;

    expect(optionsButton.getAttribute('aria-disabled')).toBe('true');
    expect(optionsButton.getAttribute('aria-describedby')).toBe('agency-subscription-options-unavailable');
  });

  it('ouvre le catalogue des formules et repère la formule actuelle', async () => {
    await render();
    const plansButton = element().querySelector<HTMLButtonElement>('.agency-subscription__actions > button')!;
    plansButton.click();
    await render();

    expect(api.getPlans).toHaveBeenCalledTimes(1);
    const cards = element().querySelectorAll('.plans-dialog__card');
    expect(cards.length).toBe(2);
    expect(element().querySelector('.plans-dialog__card--current')?.textContent).toContain('Premium');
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
    expect(element().querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe('20');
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

  it('indique l’absence de formule active sans masquer les capacités', async () => {
    api.getSubscription.mockReturnValue(of({ ...SUBSCRIPTION, subscription: null, listingLimit: 10 }));

    await render();

    expect(element().textContent).toContain('agencyManagement.subscription.noPlan.title');
    expect(element().querySelector('.agency-subscription__status')).toBeNull();
    expect(element().querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe('10');
  });

  it('affiche l’erreur de l’espace de gestion puis recharge avec « Réessayer »', async () => {
    const forbidden = new HttpErrorResponse({ status: 403, error: { code: 'AGENCE_MANAGER_REQUIRED' } });
    api.getSubscription.mockReturnValueOnce(throwError(() => forbidden));

    await render();
    expect(element().textContent).toContain('agencyManagement.errors.AGENCE_MANAGER_REQUIRED');

    element().querySelector<HTMLButtonElement>('.agency-subscription__error button')!.click();
    await render();

    expect(api.getSubscription).toHaveBeenCalledTimes(2);
    expect(element().querySelector('.agency-subscription__plan-name')?.textContent).toContain('Premium');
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
      key: 'agencyManagement.subscription.plan.durationSince',
      params: { count: 365, date: '15 janvier 2026' },
    });
    expect(commitmentText({ ...PLAN, durationDays: 1, startDate: null }, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.durationOne',
      params: { count: 1 },
    });
    expect(commitmentText({ ...PLAN, durationDays: null }, 'fr').key).toBe('agencyManagement.subscription.plan.since');
    expect(commitmentText({ ...PLAN, durationDays: null, startDate: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.noDuration',
    );
  });

  it('décrit le renouvellement selon le statut actif ou résilié', () => {
    expect(renewalText(PLAN, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.endsOn',
      params: { date: '15 janvier 2027' },
    });
    expect(renewalText({ ...PLAN, endDate: null }, 'fr').key).toBe('agencyManagement.subscription.plan.noEnd');
    expect(renewalText(CANCELLED_PLAN, 'fr')).toEqual({
      key: 'agencyManagement.subscription.plan.cancelledEndsOn',
      params: { date: '15 janvier 2027' },
    });
    expect(renewalText({ ...CANCELLED_PLAN, endDate: null }, 'fr').key).toBe(
      'agencyManagement.subscription.plan.cancelledNoEnd',
    );
  });

  it('traduit la durée d’une formule et les erreurs de résiliation', () => {
    expect(planDurationText(30)).toEqual({
      key: 'agencyManagement.subscription.plan.duration',
      params: { count: 30 },
    });
    expect(planDurationText(null).key).toBe('agencyManagement.subscription.plan.noDuration');
    expect(
      cancelErrorKey(new HttpErrorResponse({ status: 409, error: { code: 'NO_ACTIVE_SUBSCRIPTION' } })),
    ).toBe('agencyManagement.subscription.cancelDialog.errors.NO_ACTIVE_SUBSCRIPTION');
    expect(cancelErrorKey(new HttpErrorResponse({ status: 0 }))).toBe(
      'agencyManagement.subscription.cancelDialog.errors.network',
    );
  });

  it('borne la part utilisée de la limite entre 0 et 100', () => {
    expect(usagePercent(SUBSCRIPTION)).toBe(12);
    expect(usagePercent({ ...SUBSCRIPTION, publishedListingsCount: 80 })).toBe(100);
    expect(usagePercent({ ...SUBSCRIPTION, listingLimit: 0 })).toBe(0);
  });
});
