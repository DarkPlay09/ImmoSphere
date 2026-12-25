import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PersonalSubscriptionService } from '../../data-access/personal-subscription.service';
import { AccountSubscriptionPageComponent } from './account-subscription-page.component';

describe('AccountSubscriptionPageComponent', () => {
  let fixture: ComponentFixture<AccountSubscriptionPageComponent>;

  const api = {
    getSubscription: vi.fn(() =>
      of({
        subscription: null,
        listingLimit: 2,
        publishedListingsCount: 1,
        agentsCount: 0,
        features: { unlimitedListings: false, aiImageEditing: false, virtualTour360: true },
      }),
    ),
    getPlans: vi.fn(() =>
      of({
        plans: [
          {
            id: 1,
            name: 'Premium',
            durationDays: 30,
            listingLimit: null,
            isCurrent: false,
            price: 10,
            features: { unlimitedListings: true, aiImageEditing: true, virtualTour360: true },
          },
        ],
        paymentSimulationEnabled: true,
      }),
    ),
    cancelSubscription: vi.fn(),
    subscribe: vi.fn(),
    renew: vi.fn(),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [AccountSubscriptionPageComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideTranslateService(), { provide: PersonalSubscriptionService, useValue: api }],
    }).compileComponents();

    fixture = TestBed.createComponent(AccountSubscriptionPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('charge l’abonnement personnel du particulier et masque la carte Équipe', () => {
    const html = fixture.nativeElement as HTMLElement;
    expect(api.getSubscription).toHaveBeenCalledTimes(1);
    expect(html.textContent).toContain('agencyManagement.subscription.personalDescription');
    expect(html.querySelector('[role="progressbar"]')?.getAttribute('aria-valuemax')).toBe('2');
    expect(html.textContent).not.toContain('agencyManagement.subscription.team.label');
    expect(html.textContent).toContain('agencyManagement.subscription.services.aiLocked');
    expect(html.textContent).toContain('agencyManagement.subscription.services.virtualTourFree');
  });
});
