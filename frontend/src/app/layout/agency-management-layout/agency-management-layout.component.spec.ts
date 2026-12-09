import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AgencyMemberService } from '../../features/agency-management/data-access/agency-member.service';
import { AgencyMemberStore } from '../../features/agency-management/data-access/agency-member.store';
import { AgencyProfileStore } from '../../features/agency-management/data-access/agency-profile.store';
import { AgencyMemberProfile } from '../../features/agency-management/models/agency-member-profile.model';
import { AgencyProfile } from '../../features/agency-management/models/agency-profile.model';
import { AuthSessionService } from '../../features/auth/data-access/auth-session.service';
import { AgencyManagementLayoutComponent } from './agency-management-layout.component';

const AGENT = {
  givenName: 'Thomas',
  name: 'Dupont',
  isManager: false,
  agency: { id: 3, name: 'Horizon Immo Liège', ipiNumber: null, logoUrl: null },
} as AgencyMemberProfile;

describe('AgencyManagementLayoutComponent', () => {
  const create = (member: AgencyMemberProfile) => {
    TestBed.configureTestingModule({
      imports: [AgencyManagementLayoutComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AgencyMemberService, useValue: { getProfile: () => of(member) } },
        {
          provide: AuthSessionService,
          useValue: { displayName: signal('Thomas Dupont'), user: signal(null) },
        },
      ],
    });
    TestBed.inject(AgencyMemberStore).load().subscribe();
    const fixture = TestBed.createComponent(AgencyManagementLayoutComponent);
    fixture.detectChanges();
    return fixture;
  };

  it('présente l’agent simple avec le badge « Agent » dans la barre latérale et l’en-tête, sans les pages gestionnaire', () => {
    const fixture = create(AGENT);
    const layout = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;

    expect(layout.agencyCard().name).toBe('Horizon Immo Liège');
    expect(layout.agencyCard().roleKey).toBe('management.roles.agencyAgent');
    expect(layout.roleKey()).toBe('management.roles.agencyAgent');
    expect(host.querySelector('.management-header__profile-role')?.textContent?.trim()).toBe(
      'management.roles.agencyAgent',
    );
    expect(host.querySelector('.management-sidebar-profile__role')?.textContent?.trim()).toBe(
      'management.roles.agencyAgent',
    );
    expect(layout.sections().flatMap((section) => section.links.map((link) => link.id))).toEqual([
      'dashboard',
      'listings',
      'appointments',
      'profile',
    ]);
  });

  it('reprend le nom modifié par le gestionnaire, jamais celui d’une autre agence', () => {
    const fixture = create({ ...AGENT, isManager: true });
    const layout = fixture.componentInstance;
    const host = fixture.nativeElement as HTMLElement;
    const store = TestBed.inject(AgencyProfileStore);

    store.set({ id: 3, name: 'Horizon Immo', logoUrl: null } as AgencyProfile);
    fixture.detectChanges();
    expect(layout.agencyCard().name).toBe('Horizon Immo');
    expect(layout.agencyCard().roleKey).toBe('management.roles.agencyManager');
    expect(host.querySelector('.management-header__profile-role')?.textContent?.trim()).toBe(
      'management.roles.agencyManager',
    );

    store.set({ id: 9, name: 'Autre agence', logoUrl: null } as AgencyProfile);
    expect(layout.agencyCard().name).toBe('Horizon Immo Liège');
  });
});
