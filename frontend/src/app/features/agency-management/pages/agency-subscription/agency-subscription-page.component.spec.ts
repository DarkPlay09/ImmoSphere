import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencySubscriptionService } from '../../data-access/agency-subscription.service';
import { AgencySubscription, AgencySubscriptionPlan } from '../../models/agency-subscription.model';
import { AgencySubscriptionPageComponent } from './agency-subscription-page.component';
import { commitmentText, formatPlanDate, renewalText, usagePercent } from './agency-subscription-view';

const PLAN: AgencySubscriptionPlan = {
  status: 'ACTIVE',
  planName: 'Premium',
  durationDays: 365,
  startDate: '2026-01-15',
  endDate: '2027-01-15',
};

const SUBSCRIPTION: AgencySubscription = {
  subscription: PLAN,
  listingLimit: 50,
  publishedListingsCount: 6,
  agentsCount: 3,
};

describe('AgencySubscriptionPageComponent', () => {
  let fixture: ComponentFixture<AgencySubscriptionPageComponent>;
  let api: { getSubscription: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const render = async (): Promise<void> => {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = { getSubscription: vi.fn(() => of(SUBSCRIPTION)) };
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

  it('laisse les actions de l’UC24 visibles mais inactives', async () => {
    await render();
    const buttons = Array.from(element().querySelectorAll<HTMLButtonElement>('.agency-subscription__button'));

    expect(buttons.length).toBe(3);
    for (const button of buttons) {
      expect(button.getAttribute('aria-disabled')).toBe('true');
      expect(button.getAttribute('aria-describedby')).toBe('agency-subscription-unavailable');
    }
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

  it('décrit le renouvellement par l’échéance, ou son absence', () => {
    expect(renewalText(PLAN, 'fr')).toEqual({ key: 'agencyManagement.subscription.plan.endsOn', params: { date: '15 janvier 2027' } });
    expect(renewalText({ ...PLAN, endDate: null }, 'fr').key).toBe('agencyManagement.subscription.plan.noEnd');
  });

  it('borne la part utilisée de la limite entre 0 et 100', () => {
    expect(usagePercent(SUBSCRIPTION)).toBe(12);
    expect(usagePercent({ ...SUBSCRIPTION, publishedListingsCount: 80 })).toBe(100);
    expect(usagePercent({ ...SUBSCRIPTION, listingLimit: 0 })).toBe(0);
  });
});
