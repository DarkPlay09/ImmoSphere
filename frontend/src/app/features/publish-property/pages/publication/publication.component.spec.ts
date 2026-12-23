import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { PropertyDeleteComponent } from '../../../properties/components/property-delete/property-delete.component';
import { PropertyCommercialStatusApiService } from '../../../properties/data-access/property-commercial-status-api.service';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import {
  AuthApiService,
  type UpdateProfileRequest,
} from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import {
  PropertyDraftCompleteness,
  PropertyDraftDetail,
  PublishPropertyApiService,
} from '../../data-access/publish-property-api.service';
import { PublicationComponent } from './publication.component';

describe('PublicationComponent', () => {
  let fixture: ComponentFixture<PublicationComponent>;
  let component: PublicationComponent;

  const draft: PropertyDraftDetail = {
    id: 42,
    statutPublication: 'Brouillon',
    typeBienId: 1,
    typeTransactionId: 2,
    titre: 'Maison lumineuse',
    description: 'Une maison lumineuse avec un grand jardin arboré.',
    prix: 395000,
  };
  const completeness: PropertyDraftCompleteness = { estComplet: true, champsManquants: [] };
  const publishApi = {
    getDraft: vi.fn(() => of(draft)),
    getCompleteness: vi.fn(() => of(completeness)),
    updateDraft: vi.fn(() => of(void 0)),
    publish: vi.fn(() => of({ statutPublication: 'Publiee' })),
  };
  const sessionUser = {
    id: 'user-1',
    givenName: 'Loick',
    name: 'Carlier',
    email: 'loick.carlier@exemple.be',
    phoneNumber: '+32 4 123 45 67',
    role: 'Agent gestionnaire' as string | null,
  };
  const session = {
    displayName: vi.fn(() => 'Loick Carlier'),
    updateCurrentUser: vi.fn(),
    user: vi.fn(() => sessionUser),
  };
  const authApi = {
    updateProfile: vi.fn((request: UpdateProfileRequest) =>
      of({
        id: 'user-1',
        givenName: request.givenName,
        name: request.name,
        email: request.email,
        phoneNumber: request.phoneNumber,
      }),
    ),
  };
  const router = { navigate: vi.fn(() => Promise.resolve(true)) };
  const deletionApi = { deleteProperty: vi.fn(() => of(void 0)) };

  beforeEach(async () => {
    vi.clearAllMocks();
    session.user.mockReturnValue(sessionUser);
    await TestBed.configureTestingModule({
      imports: [PublicationComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '42' }) } },
        },
        { provide: Router, useValue: router },
        { provide: PublishPropertyApiService, useValue: publishApi },
        { provide: PropertyCommercialStatusApiService, useValue: deletionApi },
        { provide: AuthApiService, useValue: authApi },
        { provide: AuthSessionService, useValue: session },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('charge le prix et la complétude du brouillon', () => {
    expect(component.form.controls.prix.value).toBe(395000);
    expect(component.form.controls.phoneNumber.value).toBe('+32 4 123 45 67');
    expect(component.completeness()).toEqual(completeness);
  });

  it('revient aux annonces après la suppression confirmée du brouillon', () => {
    const deletion = fixture.debugElement.query(By.directive(PropertyDeleteComponent))
      .componentInstance as PropertyDeleteComponent;
    deletion.show();
    deletion.confirm();

    expect(deletionApi.deleteProperty).toHaveBeenCalledExactlyOnceWith(42, true);
    expect(router.navigate).toHaveBeenCalledWith(['/account/properties'], { info: 'draft-deleted' });
  });

  it('enregistre le prix en conservant le reste du brouillon', () => {
    component.form.controls.prix.setValue(410000);
    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        typeBienId: 1,
        typeTransactionId: 2,
        titre: 'Maison lumineuse',
        prix: 410000,
      }),
    );
    expect(component.saveSucceeded()).toBe(true);
    expect(authApi.updateProfile).toHaveBeenCalledWith({
      givenName: 'Loick',
      name: 'Carlier',
      email: 'loick.carlier@exemple.be',
      phoneNumber: '+32 4 123 45 67',
    });
    expect(publishApi.publish).not.toHaveBeenCalled();
  });

  it('enregistre, vérifie puis publie une annonce complète', () => {
    component.publish();

    expect(publishApi.updateDraft).toHaveBeenCalled();
    expect(publishApi.getCompleteness).toHaveBeenCalledWith(42);
    expect(publishApi.publish).toHaveBeenCalledWith(42);
    expect(router.navigate).toHaveBeenCalledWith(['/properties', 42]);
  });

  it('enregistre le brouillon sans prix ni téléphone et demande uniquement le prix à la publication', () => {
    vi.useFakeTimers();
    component.form.patchValue({ prix: null, phoneNumber: '' });
    component.saveDraft();
    expect(publishApi.updateDraft).toHaveBeenCalledWith(42, expect.objectContaining({ prix: null }));
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.missing-fields')).toBeNull();
    vi.advanceTimersByTime(1200);
    vi.useRealTimers();

    publishApi.updateDraft.mockClear();
    component.publish();
    fixture.detectChanges();
    expect(publishApi.updateDraft).not.toHaveBeenCalled();
    expect(publishApi.publish).not.toHaveBeenCalled();
    expect(component.completeness()?.champsManquants).toEqual(['prix']);
    expect(fixture.nativeElement.querySelector('.missing-fields')).not.toBeNull();
  });

  it('publie avec une adresse e-mail même lorsque le téléphone est vide', () => {
    component.form.controls.phoneNumber.setValue('');

    component.publish();

    expect(publishApi.publish).toHaveBeenCalledWith(42);
    expect(component.completeness()?.champsManquants).not.toContain('contact.telephone');
  });

  it('exige un e-mail ou un téléphone et conserve la place du message d’erreur', () => {
    session.user.mockReturnValue({ ...sessionUser, email: '', phoneNumber: '' });
    component.form.controls.phoneNumber.setValue('');
    fixture.detectChanges();
    const messageSlot = fixture.nativeElement.querySelector('.contact-field__message');

    component.publish();
    fixture.detectChanges();

    expect(publishApi.publish).not.toHaveBeenCalled();
    expect(component.completeness()?.champsManquants).toContain('contact.moyen');
    expect(fixture.nativeElement.querySelector('.contact-field__message')).toBe(messageSlot);
    expect(messageSlot.textContent).toContain(
      'publishProperty.publicationStep.contact.contactRequired',
    );
  });

  it('confirme l’enregistrement d’une annonce publiée puis ouvre Mes annonces', () => {
    fixture.destroy();
    vi.clearAllMocks();
    publishApi.getDraft.mockReturnValueOnce(
      of({ ...draft, statutPublication: 'Publiee' as const }),
    );
    fixture = TestBed.createComponent(PublicationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    vi.useFakeTimers();
    component.publish();

    expect(publishApi.updateDraft).toHaveBeenCalled();
    expect(publishApi.publish).not.toHaveBeenCalled();
    expect(component.saveSucceeded()).toBe(true);
    expect(router.navigate).not.toHaveBeenCalled();
    vi.advanceTimersByTime(1200);
    vi.useRealTimers();
    expect(router.navigate).toHaveBeenCalledWith(['/account/properties']);
  });

  it('affiche le message gestionnaire avec lien vers /agency/subscription quand le quota est atteint', () => {
    publishApi.publish.mockReturnValueOnce(
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { code: 'advertisement_quota_reached', limite: 2, actuel: 2 } }),
      ),
    );

    component.publish();
    fixture.detectChanges();

    expect(component.quotaLimit()).toBe(2);
    expect(component.quotaCurrent()).toBe(2);
    expect(component.quotaGuidance().actionRoute).toBe('/agency/subscription');
    expect(component.publicationError()).toBe(false);
    expect(router.navigate).not.toHaveBeenCalledWith(['/properties', 42]);
    expect(fixture.nativeElement.textContent).toContain('publishProperty.publicationStep.states.quotaReachedManager');
    expect(fixture.nativeElement.querySelector('.feedback__action')?.textContent).toContain(
      'publishProperty.publicationStep.actions.manageSubscription',
    );
  });

  it('affiche le message agent simple sans lien vers l’abonnement quand le quota est atteint', () => {
    session.user.mockReturnValue({
      id: 'user-agent',
      givenName: 'Julien',
      name: 'Masset',
      email: 'agent3.demo@example.test',
      phoneNumber: '+32 4 123 45 67',
      role: 'Agent immobilier',
    });
    publishApi.publish.mockReturnValueOnce(
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { code: 'advertisement_quota_reached', limite: 2, actuel: 2 } }),
      ),
    );

    component.publish();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('publishProperty.publicationStep.states.quotaReachedAgent');
    expect(fixture.nativeElement.querySelector('.feedback__action')).toBeNull();
  });

  it('bloque la publication lorsque des champs sont manquants', () => {
    publishApi.getCompleteness.mockReturnValueOnce(
      of({ estComplet: false, champsManquants: ['photos'] }),
    );

    component.publish();

    expect(publishApi.publish).not.toHaveBeenCalled();
    expect(component.publicationError()).toBe(true);
    expect(component.completeness()?.champsManquants).toEqual(['photos']);
  });

  it('identifie le libellé et l’étape de chaque information manquante', () => {
    expect(component.missingFieldLabelKey('adresse.codePostal')).toBe(
      'publishProperty.publicationStep.readiness.fields.adresse.codePostal',
    );
    expect(component.missingFieldStepKey('adresse.codePostal')).toBe(
      'publishProperty.progress.location',
    );
    expect(component.missingFieldStepKey('photos')).toBe('publishProperty.progress.presentation');
  });

  it('revient à la présentation du même brouillon', () => {
    component.backToPresentation();
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'presentation']);
  });

  it("charge les coordonnées de l'agent propriétaire sans autocomplétion ni mise à jour du profil gestionnaire", () => {
    fixture.destroy();
    vi.clearAllMocks();
    publishApi.getDraft.mockReturnValueOnce(
      of({
        ...draft,
        statutPublication: 'Publiee' as const,
        annonceurNom: 'Claire Renard',
        annonceurEmail: 'claire.renard@agence.be',
        annonceurTelephone: '+32 4 987 65 43',
        estProprietaire: false,
      }),
    );

    fixture = TestBed.createComponent(PublicationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const phoneInput = el.querySelector<HTMLInputElement>('#publication-phone')!;
    const formEl = el.querySelector<HTMLFormElement>('form')!;

    expect(component.contactName()).toBe('Claire Renard');
    expect(component.contactEmail()).toBe('claire.renard@agence.be');
    expect(component.form.controls.phoneNumber.value).toBe('+32 4 987 65 43');
    expect(component.form.controls.phoneNumber.disabled).toBe(true);
    expect(phoneInput.getAttribute('autocomplete')).toBe('off');
    expect(formEl.getAttribute('autocomplete')).toBe('off');
    expect(el.textContent).toContain('Claire Renard');
    expect(el.textContent).toContain('claire.renard@agence.be');
    expect(el.textContent).not.toContain('Loick Carlier');
    expect(el.textContent).not.toContain('loick.carlier@exemple.be');

    component.form.controls.prix.setValue(425000);
    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({ prix: 425000 }),
    );
    const sentPayload = (publishApi.updateDraft.mock.calls[0] as unknown[])[1] as Record<string, unknown>;
    expect(sentPayload['annonceurNom']).toBeUndefined();
    expect(sentPayload['annonceurEmail']).toBeUndefined();
    expect(sentPayload['annonceurTelephone']).toBeUndefined();
    expect(sentPayload['estProprietaire']).toBeUndefined();
    expect(authApi.updateProfile).not.toHaveBeenCalled();
  });

  it("conserve l'autocomplétion des informations personnelles lors de la création d'un nouveau brouillon", () => {
    const el = fixture.nativeElement as HTMLElement;
    const phoneInput = el.querySelector<HTMLInputElement>('#publication-phone')!;

    expect(component.isEditingExisting()).toBe(false);
    expect(phoneInput.getAttribute('autocomplete')).toBe('tel');
    expect(component.form.controls.phoneNumber.enabled).toBe(true);
  });
});
