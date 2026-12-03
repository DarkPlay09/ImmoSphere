import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';

import { environment } from '../../../../../../environments/environments';
import { AvisBienStore } from '../../../../shared/avis/services/avis-bien.store';
import { AvisService } from '../../../../shared/avis/services/avis.service';
import { VendeurBienResponseDto } from '../../data-access/property-detail-response.model';
import { PropertyAgentComponent } from './property-agent.component';

describe('PropertyAgentComponent', () => {
  let fixture: ComponentFixture<PropertyAgentComponent>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const text = (selector: string): string => element().querySelector(selector)?.textContent?.trim() ?? '';

  const seller = (overrides: Partial<VendeurBienResponseDto> = {}): VendeurBienResponseDto => ({
    nom: 'Noah L.',
    photoProfil: null,
    agenceId: 1,
    nomAgence: 'Immo Meuse (démo)',
    ...overrides,
  });

  const render = (inputs: {
    seller?: VendeurBienResponseDto | null;
    contactEmail?: string | null;
    contactPhone?: string | null;
  }): void => {
    TestBed.configureTestingModule({
      imports: [PropertyAgentComponent],
      providers: [
        provideTranslateService(),
        provideRouter([]),
        // La note du vendeur (UC9) lit le chargement de la page du bien : non déclenché ici.
        AvisBienStore,
        { provide: AvisService, useValue: {} },
      ],
    });
    fixture = TestBed.createComponent(PropertyAgentComponent);
    fixture.componentRef.setInput('seller', inputs.seller ?? null);
    fixture.componentRef.setInput('contactEmail', inputs.contactEmail ?? null);
    fixture.componentRef.setInput('contactPhone', inputs.contactPhone ?? null);
    fixture.detectChanges();
  };

  it('affiche le nom du vendeur, son agence avec un lien vers sa page et ses initiales', () => {
    render({ seller: seller() });

    expect(text('#agent-title')).toBe('Noah L.');
    const link = element().querySelector<HTMLAnchorElement>('.agent__agency-link');
    expect(link?.getAttribute('href')).toBe('/agences/1');
    expect(link?.textContent?.trim()).toBe('Immo Meuse (démo)');
    expect(text('.agent__avatar .avatar__initials')).toBe('NL');
    expect(element().querySelector('.agent__avatar')?.getAttribute('aria-hidden')).toBe('true');
  });

  it('présente un vendeur sans agence comme particulier, sans lien', () => {
    render({ seller: seller({ agenceId: null, nomAgence: null }) });

    expect(text('.agent__affiliation')).toBe('propertyDetail.agent.privateSeller');
    expect(element().querySelector('.agent__agency-link')).toBeNull();
  });

  it('affiche la photo du vendeur servie par l’API à la place des initiales', () => {
    render({ seller: seller({ photoProfil: '/images/profils/noah.jpg' }) });

    expect(element().querySelector('.agent__avatar img')?.getAttribute('src')).toBe(
      `${environment.apiUrl}/images/profils/noah.jpg`,
    );
    expect(element().querySelector('.avatar__initials')).toBeNull();
  });

  it('n’affiche plus l’état provisoire (badge, texte et tiret)', () => {
    render({ seller: seller() });

    expect(element().textContent).not.toContain('propertyDetail.common.comingSoon');
    expect(element().textContent).not.toContain('propertyDetail.agent.description');
    expect(element().textContent).not.toContain('—');
  });

  it('garde les boutons de contact quand le bien a des coordonnées', () => {
    render({ seller: seller(), contactEmail: 'contact@example.test', contactPhone: '+32 470 12 34 56' });

    expect(element().querySelector('.agent__phone-button')).not.toBeNull();
    expect(element().querySelector('.agent__contact-button')?.getAttribute('href')).toBe('mailto:contact@example.test');
  });

  it('n’affiche aucun contact quand le bien n’en a pas', () => {
    render({ seller: seller() });

    expect(element().querySelector('.agent__phone-button')).toBeNull();
    expect(element().querySelector('.agent__contact-button')).toBeNull();
  });

  it('garde le titre de la carte et aucun avatar quand le vendeur est inconnu', () => {
    render({ seller: null });

    expect(text('#agent-title')).toBe('propertyDetail.agent.title');
    expect(element().querySelector('app-avatar')).toBeNull();
    expect(element().querySelector('.agent__affiliation')).toBeNull();
  });
});
