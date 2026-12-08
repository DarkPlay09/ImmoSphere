import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AgencyAccessDeniedPageComponent } from './agency-access-denied-page.component';

describe('AgencyAccessDeniedPageComponent', () => {
  const render = (reason: string | null): HTMLElement => {
    TestBed.configureTestingModule({
      imports: [AgencyAccessDeniedPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: ActivatedRoute, useValue: { queryParamMap: of(convertToParamMap(reason ? { reason } : {})) } },
      ],
    });
    const fixture = TestBed.createComponent(AgencyAccessDeniedPageComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  };

  it('annonce le refus avec un titre de page et un lien stylé vers le site public', () => {
    const element = render('no-agency');

    const section = element.querySelector('section.access-denied')!;
    expect(section.getAttribute('role')).toBe('alert');
    expect(section.getAttribute('aria-labelledby')).toBe('access-denied-title');
    expect(element.querySelector('h1.access-denied__title')?.id).toBe('access-denied-title');
    expect(element.querySelector('.access-denied__message')?.textContent).toContain(
      'agencyManagement.accessDenied.no-agency',
    );
    const link = element.querySelector<HTMLAnchorElement>('a.access-denied__home')!;
    expect(link.getAttribute('href')).toBe('/');
    expect(link.textContent).toContain('management.sidebar.backToPublic');
  });

  it('retombe sur le motif « forbidden » quand le motif est absent ou inconnu', () => {
    expect(render('inconnu').querySelector('.access-denied__message')?.textContent).toContain(
      'agencyManagement.accessDenied.forbidden',
    );
    TestBed.resetTestingModule();
    expect(render(null).querySelector('.access-denied__message')?.textContent).toContain(
      'agencyManagement.accessDenied.forbidden',
    );
  });
});
