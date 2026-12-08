import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import { AgencyMemberProfile } from '../../models/agency-member-profile.model';
import { AgencyProfileBannerComponent, formatRating } from './agency-profile-banner.component';

const MEMBER: AgencyMemberProfile = {
  givenName: 'Claire',
  name: 'Renard',
  email: 'claire@horizon.be',
  emailVerified: true,
  phoneNumber: null,
  photoUrl: null,
  isManager: true,
  agency: { id: 3, name: 'Horizon Immo Liège', ipiNumber: null, logoUrl: null },
  stats: { activeListings: 0, visitsThisMonth: 0, averageRating: null, reviewCount: 0 },
};

describe('AgencyProfileBannerComponent', () => {
  let fixture: ComponentFixture<AgencyProfileBannerComponent>;

  const render = (member: AgencyMemberProfile): HTMLElement => {
    fixture.componentRef.setInput('member', member);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AgencyProfileBannerComponent],
      providers: [provideTranslateService()],
    });
    fixture = TestBed.createComponent(AgencyProfileBannerComponent);
  });

  it('affiche le rôle de gestionnaire, les initiales et un tiret sans avis noté', () => {
    const element = render(MEMBER);

    expect(element.querySelector('.agency-profile-banner__role')!.textContent).toContain(
      'management.roles.agencyManager',
    );
    expect(element.querySelector('app-avatar')!.textContent).toContain('CR');
    expect(element.querySelectorAll('dd')[2].textContent).toContain('—');
  });

  it('affiche le rôle d’agent pour un agent simple', () => {
    const element = render({ ...MEMBER, isManager: false });

    expect(element.querySelector('.agency-profile-banner__role')!.textContent).toContain(
      'management.roles.agencyAgent',
    );
  });

  it('masque le numéro IPI quand l’agence n’en a pas', () => {
    expect(render(MEMBER).textContent).not.toContain('agencyManagement.myProfile.banner.ipi');
    expect(
      render({ ...MEMBER, agency: { ...MEMBER.agency, ipiNumber: '508.214' } }).textContent,
    ).toContain('agencyManagement.myProfile.banner.ipi');
  });

  it('formate la note à une décimale selon la langue', () => {
    expect(formatRating(4.9, 'fr')).toBe('4,9');
    expect(formatRating(5, 'en')).toBe('5.0');
    expect(formatRating(null, 'fr')).toBe('—');
  });
});
