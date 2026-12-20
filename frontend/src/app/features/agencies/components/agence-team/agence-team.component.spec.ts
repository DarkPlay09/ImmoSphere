import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { AgenceTeamMember } from '../../models/agence.model';
import { AgenceTeamComponent, buildPhoneHref } from './agence-team.component';

const TEAM_MEMBERS: AgenceTeamMember[] = [
  {
    id: 1,
    firstName: 'Noah',
    lastName: 'Lambert',
    photoUrl: '/images/agents/noah.jpg',
    phone: '+32 4 220 58 70',
  },
  {
    id: 2,
    firstName: 'Claire',
    lastName: 'Renard',
  },
];

describe('AgenceTeamComponent', () => {
  let fixture: ComponentFixture<AgenceTeamComponent>;

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AgenceTeamComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AgenceTeamComponent);
    fixture.componentRef.setInput('agencyName', 'Horizon Immo Liège');
    fixture.componentRef.setInput('members', TEAM_MEMBERS);
    fixture.detectChanges();
  });

  it('affiche photo ou initiales, nom et téléphone professionnel sans e-mail ni lien de profil', () => {
    const cards = element().querySelectorAll('.agence-team__card');
    expect(cards.length).toBe(2);

    const first = cards[0]!;
    expect(first.querySelector('img')?.getAttribute('src')).toContain('/images/agents/noah.jpg');
    expect(first.querySelector('.agence-team__name')?.textContent?.trim()).toBe('Noah Lambert');
    const phoneLink = first.querySelector<HTMLAnchorElement>('.agence-team__phone')!;
    expect(phoneLink.getAttribute('href')).toBe('tel:+3242205870');
    expect(phoneLink.textContent).toContain('+32 4 220 58 70');

    const second = cards[1]!;
    expect(second.querySelector('img')).toBeNull();
    expect(second.querySelector('.agence-team__initials')?.textContent?.trim()).toBe('CR');
    expect(second.querySelector('.agence-team__name')?.textContent?.trim()).toBe('Claire Renard');
    expect(second.querySelector('.agence-team__phone')).toBeNull();

    // Aucun lien mailto ni lien vers un profil d'agent.
    expect(element().querySelector('a[href^="mailto:"]')).toBeNull();
    expect(element().querySelectorAll('a').length).toBe(1);
  });

  it('bascule sur les initiales si la photo échoue au chargement', () => {
    const img = element().querySelector<HTMLImageElement>('.agence-team__photo')!;
    img.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    const first = element().querySelector('.agence-team__card')!;
    expect(first.querySelector('img')).toBeNull();
    expect(first.querySelector('.agence-team__initials')?.textContent?.trim()).toBe('NL');
  });

  it('construit un lien tel: propre à partir du numéro professionnel', () => {
    expect(buildPhoneHref('+32 4 220 58 70')).toBe('tel:+3242205870');
    expect(buildPhoneHref('  ')).toBeNull();
    expect(buildPhoneHref(undefined)).toBeNull();
  });
});
