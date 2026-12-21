import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import {
  PremiumFeatureLockComponent,
  PremiumLockRole,
  resolvePremiumLockRole,
} from './premium-feature-lock.component';

describe('PremiumFeatureLockComponent', () => {
  let fixture: ComponentFixture<PremiumFeatureLockComponent>;

  const create = (role: PremiumLockRole, useActionEvent = false): HTMLElement => {
    TestBed.configureTestingModule({
      imports: [PremiumFeatureLockComponent],
      providers: [provideRouter([]), provideTranslateService()],
    });
    fixture = TestBed.createComponent(PremiumFeatureLockComponent);
    fixture.componentRef.setInput('role', role);
    fixture.componentRef.setInput('useActionEvent', useActionEvent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  afterEach(() => TestBed.resetTestingModule());

  it('ouvre l’explication au clic et propose « Découvrir Premium » vers /agency/subscription pour le gestionnaire', () => {
    const el = create('manager');
    const trigger = el.querySelector<HTMLButtonElement>('.premium-lock__trigger')!;
    const popover = el.querySelector<HTMLElement>('.premium-lock__popover')!;

    expect(trigger.getAttribute('aria-expanded')).toBe('false');
    expect(trigger.getAttribute('aria-describedby')).toBe(fixture.componentInstance.descriptionId);
    expect(popover.hidden).toBe(true);

    trigger.click();
    fixture.detectChanges();

    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    expect(popover.hidden).toBe(false);
    expect(popover.textContent).toContain('subscriptionLock.explanation');
    const link = popover.querySelector<HTMLAnchorElement>('.premium-lock__cta');
    expect(link?.getAttribute('href')).toContain('/agency/subscription');
    expect(link?.textContent).toContain('subscriptionLock.discoverPremium');
  });

  it('affiche la consigne pour le gestionnaire sans aucun lien pour un agent simple (D4)', () => {
    const el = create('agent');
    const trigger = el.querySelector<HTMLButtonElement>('.premium-lock__trigger')!;

    trigger.dispatchEvent(new FocusEvent('focus'));
    fixture.detectChanges();

    const popover = el.querySelector<HTMLElement>('.premium-lock__popover')!;
    expect(popover.hidden).toBe(false);
    expect(popover.textContent).toContain('subscriptionLock.explanation');
    expect(popover.textContent).toContain('subscriptionLock.askManager');
    expect(popover.querySelector('.premium-lock__cta')).toBeNull();
    expect(popover.querySelector('a')).toBeNull();
  });

  it('pointe vers /account/subscription pour un particulier et se ferme sur Échap', () => {
    const el = create('personal');
    const trigger = el.querySelector<HTMLButtonElement>('.premium-lock__trigger')!;

    trigger.click();
    fixture.detectChanges();
    expect(el.querySelector<HTMLAnchorElement>('.premium-lock__cta')?.getAttribute('href')).toContain(
      '/account/subscription',
    );

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(el.querySelector<HTMLElement>('.premium-lock__popover')!.hidden).toBe(true);
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
  });

  it('émet discoverClicked en mode événement (page Abonnement)', () => {
    const el = create('manager', true);
    const spy = vi.fn();
    fixture.componentInstance.discoverClicked.subscribe(spy);

    el.querySelector<HTMLButtonElement>('.premium-lock__trigger')!.click();
    fixture.detectChanges();

    const button = el.querySelector<HTMLButtonElement>('.premium-lock__cta')!;
    button.click();
    fixture.detectChanges();

    expect(spy).toHaveBeenCalledTimes(1);
    expect(el.querySelector<HTMLElement>('.premium-lock__popover')!.hidden).toBe(true);
  });

  it('résout le rôle du cadenas depuis le statut d’abonnement', () => {
    const features = { unlimitedListings: false, aiImageEditing: false, virtualTour360: true };
    expect(
      resolvePremiumLockRole({
        isPremium: false,
        planName: null,
        features,
        isAgencyMember: true,
        isAgencyManager: true,
      }),
    ).toBe('manager');
    expect(
      resolvePremiumLockRole({
        isPremium: false,
        planName: null,
        features,
        isAgencyMember: true,
        isAgencyManager: false,
      }),
    ).toBe('agent');
    expect(resolvePremiumLockRole(null)).toBe('personal');
  });
});
