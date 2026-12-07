import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyManagementService } from '../../data-access/agency-management.service';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { AgencyProfile, AgencyProfileRequest } from '../../models/agency-profile.model';
import { AgencyInformationPageComponent } from './agency-information-page.component';

const PROFILE: AgencyProfile = {
  id: 1,
  name: 'Immo Meuse',
  bce: 'BE 0824.512.908',
  ipiNumber: 'IPI 508.214',
  logoUrl: null,
  legalForm: 'SRL',
  foundedYear: 2018,
  streetAndNumber: 'Rue des Guillemins, 24',
  postalCode: '4000',
  city: 'Liège',
  region: 'WALLONIE',
  phone: '+32 4 220 58 70',
  email: 'contact@immo-meuse.be',
  website: 'https://www.immo-meuse.be',
  openingHours: 'Du lundi au vendredi',
  description: 'Agence liégeoise.',
  serviceAreas: ['Liège Centre', 'Guillemins'],
  propertyTypes: ['APPARTEMENTS'],
  languages: ['fr'],
  services: ['VENTE'],
};

describe('AgencyInformationPageComponent', () => {
  let fixture: ComponentFixture<AgencyInformationPageComponent>;
  let api: { updateProfile: ReturnType<typeof vi.fn> };

  const element = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const input = (id: string): HTMLInputElement => element().querySelector<HTMLInputElement>(`#${id}`)!;
  const type = (id: string, value: string): void => {
    input(id).value = value;
    input(id).dispatchEvent(new Event('input', { bubbles: true }));
    fixture.detectChanges();
  };
  const click = (selector: string): void => {
    element().querySelector<HTMLButtonElement>(selector)!.click();
    fixture.detectChanges();
  };

  beforeEach(() => {
    api = {
      updateProfile: vi.fn((request: AgencyProfileRequest) => of({ ...PROFILE, ...request })),
    };
    TestBed.configureTestingModule({
      imports: [AgencyInformationPageComponent],
      providers: [provideTranslateService(), provideRouter([]), { provide: AgencyManagementService, useValue: api }],
    });
    TestBed.inject(AgencyProfileStore).set(PROFILE);
    fixture = TestBed.createComponent(AgencyInformationPageComponent);
    fixture.detectChanges();
  });

  // US 26.1 : l'agent gestionnaire consulte le profil actuel de son agence.
  it('préremplit le formulaire avec les valeurs enregistrées et montre BCE et IPI en lecture seule', () => {
    expect(input('agency-name').value).toBe('Immo Meuse');
    expect(input('agency-postal-code').value).toBe('4000');
    expect(input('agency-email').value).toBe('contact@immo-meuse.be');
    const readonly = Array.from(element().querySelectorAll<HTMLInputElement>('input[readonly]'));
    expect(readonly.map((field) => field.value)).toEqual(['BE 0824.512.908', 'IPI 508.214']);
    expect(Array.from(element().querySelectorAll('.chip-list__chip')).map((chip) => chip.textContent?.trim())).toEqual([
      'Liège Centre',
      'Guillemins',
    ]);
  });

  it('affiche l’erreur sous le champ et n’envoie rien quand l’e-mail est invalide', () => {
    type('agency-email', 'pas-un-mail');
    click('.agency-information__button--save');

    expect(element().querySelector('#agency-email-error')?.textContent?.trim()).toBe('agencyManagement.errors.format');
    expect(input('agency-email').getAttribute('aria-invalid')).toBe('true');
    expect(api.updateProfile).not.toHaveBeenCalled();
  });

  // US 26.1 : enregistrer envoie les champs modifiables (jamais BCE ni IPI) et confirme.
  it('enregistre les modifications et affiche la confirmation', () => {
    type('agency-name', '  Immo Meuse Liège  ');
    click('.agency-information__button--save');

    const request = api.updateProfile.mock.calls[0][0] as AgencyProfileRequest;
    expect(request.name).toBe('Immo Meuse Liège');
    expect(request.serviceAreas).toEqual(['Liège Centre', 'Guillemins']);
    expect(request).not.toHaveProperty('bce');
    expect(request).not.toHaveProperty('ipiNumber');
    expect(element().querySelector('app-alert')?.textContent).toContain('agencyManagement.information.saved');
    expect(TestBed.inject(AgencyProfileStore).profile()?.name).toBe('Immo Meuse Liège');
  });

  // B5 : l'année de fondation est facultative.
  it('enregistre sans année de fondation et l’envoie à null', () => {
    type('agency-founded-year', '');
    click('.agency-information__button--save');

    expect(element().querySelector('#agency-founded-year-error')).toBeNull();
    const request = api.updateProfile.mock.calls[0][0] as AgencyProfileRequest;
    expect(request.foundedYear).toBeNull();
  });

  it('refuse une année de fondation antérieure à 1800 sans rien envoyer', () => {
    type('agency-founded-year', '1799');
    click('.agency-information__button--save');

    expect(element().querySelector('#agency-founded-year-error')).not.toBeNull();
    expect(input('agency-founded-year').getAttribute('aria-invalid')).toBe('true');
    expect(api.updateProfile).not.toHaveBeenCalled();
  });

  it('affiche l’erreur de l’API sous le champ concerné et conserve la saisie', () => {
    api.updateProfile.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'AGENCE_PHONE_INVALID' } })),
    );
    type('agency-phone', '+32 4 000 00 00');
    click('.agency-information__button--save');

    expect(element().querySelector('#agency-phone-error')?.textContent?.trim()).toBe(
      'agencyManagement.errors.AGENCE_PHONE_INVALID',
    );
    expect(input('agency-phone').value).toBe('+32 4 000 00 00');
  });

  it('« Annuler les modifications » rétablit les valeurs enregistrées sans rien envoyer', () => {
    type('agency-name', 'Autre nom');
    type('agency-city', 'Namur');
    click('.agency-information__cancel');

    expect(input('agency-name').value).toBe('Immo Meuse');
    expect(input('agency-city').value).toBe('Liège');
    expect(api.updateProfile).not.toHaveBeenCalled();
  });
});
