import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';

import type { AuthenticatedUser } from '../../../../features/auth/data-access/auth-session.service';
import { AccountMenuComponent } from './account-menu.component';

describe('AccountMenuComponent', () => {
  let fixture: ComponentFixture<AccountMenuComponent>;
  let router: Router;

  const adminUser: AuthenticatedUser = {
    id: 'admin-1',
    email: 'admin@example.test',
    givenName: 'Alex',
    name: 'Admin',
    role: 'Administrateur',
    isVerified: false,
    hasAgency: false,
  };

  const el = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const trigger = (): HTMLButtonElement => el().querySelector<HTMLButtonElement>('.account-menu__trigger')!;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountMenuComponent],
      providers: [provideRouter([]), provideTranslateService()],
    }).compileComponents();

    router = TestBed.inject(Router);
    vi.spyOn(router, 'url', 'get').mockReturnValue('/admin/listings');

    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('fr', {
      navbar: {
        account: 'Mon compte',
        logout: 'Se déconnecter',
        loggingOut: 'Déconnexion...',
        logoutError: 'Erreur',
        userMenu: {
          openLabel: 'Ouvrir le menu utilisateur',
          menuLabel: 'Menu utilisateur',
          profile: 'Mon profil',
          personalSpace: 'Mon espace personnel',
          professionalSpace: 'Mon espace professionnel',
          currentSpace: 'Actuel',
        },
      },
    });
    translate.use('fr');

    fixture = TestBed.createComponent(AccountMenuComponent);
    fixture.componentRef.setInput('user', adminUser);
    fixture.componentRef.setInput('email', adminUser.email);
    fixture.componentRef.setInput('displayName', 'Alex Admin');
    fixture.detectChanges();
  });

  it('ouvre le menu au clic et affiche profil, espace personnel, espace pro courant et déconnexion', () => {
    trigger().click();
    fixture.detectChanges();

    const items = Array.from(el().querySelectorAll<HTMLElement>('[role="menuitem"]'));
    expect(items.map((item) => item.textContent?.replace(/\s+/g, ' ').trim())).toEqual([
      'person Mon profil',
      'home Mon espace personnel',
      'work Mon espace professionnel check Actuel',
      'logout Se déconnecter',
    ]);

    expect(items[2].getAttribute('aria-current')).toBe('true');
  });

  it('ferme le menu avec Échap et remet le focus sur le déclencheur', () => {
    trigger().click();
    fixture.detectChanges();

    const focusSpy = vi.spyOn(trigger(), 'focus');
    const menuContainer = el().querySelector('.account-menu')!;
    menuContainer.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(fixture.componentInstance.isOpen()).toBe(false);
    expect(focusSpy).toHaveBeenCalled();
  });

  it('émet logoutRequested au clic sur Se déconnecter', () => {
    let emitted = false;
    fixture.componentInstance.logoutRequested.subscribe(() => {
      emitted = true;
    });

    trigger().click();
    fixture.detectChanges();

    const logoutButton = el().querySelector<HTMLButtonElement>('.account-menu__item--danger')!;
    logoutButton.click();

    expect(emitted).toBe(true);
  });
});
