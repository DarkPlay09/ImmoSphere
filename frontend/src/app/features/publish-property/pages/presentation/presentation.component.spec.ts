import { Component, input, output } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, Subject } from 'rxjs';

import { PropertyVirtualTourComponent } from '../../../../shared/properties/components/property-virtual-tour/property-virtual-tour.component';
import { PersonalSubscriptionService } from '../../../profile/data-access/personal-subscription.service';
import { PhotoEditorComponent } from '../../components/photo-editor/photo-editor.component';
import type { PhotoEditStatus } from '../../data-access/property-photo-edit.model';
import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { PresentationComponent } from './presentation.component';

@Component({
  selector: 'app-property-virtual-tour',
  standalone: true,
  template: '',
})
class PropertyVirtualTourStubComponent {
  readonly views = input.required<readonly unknown[]>();
  readonly variant = input<'detail' | 'showcase' | 'editor'>('detail');
  readonly savingViewOrders = input<ReadonlySet<number>>(new Set<number>());
  readonly viewRenamed = output<{ ordre: number; libelle: string }>();
}

describe('PresentationComponent', () => {
  let fixture: ComponentFixture<PresentationComponent>;
  let component: PresentationComponent;

  const draft = {
    id: 42,
    statutPublication: 'Brouillon' as const,
    typeBienId: 1,
    typeTransactionId: 2,
    titre: 'Maison lumineuse',
    description: 'Une maison lumineuse avec un grand jardin arboré.',
    rue: 'Rue des Prés',
  };
  const photos = [
    { id: 1, chemin: '/photos/facade.webp', ordre: 0, texteAlternatif: 'Façade' },
    { id: 2, chemin: '/photos/salon.webp', ordre: 1, texteAlternatif: 'Salon' },
  ];
  const tours = [
    { id: 8, libelle: 'Salon', url: '/360/salon.jpg', ordre: 0, texteAlternatif: 'Salon' },
  ];
  const publishApi = {
    getDraft: vi.fn<PublishPropertyApiService['getDraft']>(() => of(draft)),
    getPhotos: vi.fn(() => of(photos)),
    getTours: vi.fn(() => of(tours)),
    startPhotoEdit: vi.fn(),
    getPhotoEdit: vi.fn(),
    getPhotoEditPreview: vi.fn(),
    acceptPhotoEdit: vi.fn(),
    updateDraft: vi.fn(() => of(void 0)),
    uploadPhoto: vi.fn((_id: number, _file: File, alternativeText: string) =>
      of({ id: 3, chemin: '/photos/jardin.webp', ordre: 2, texteAlternatif: alternativeText }),
    ),
    deletePhoto: vi.fn(() => of(void 0)),
    renamePhoto: vi.fn(() => of(void 0)),
    setMainPhoto: vi.fn(() => of(void 0)),
    reorderPhotos: vi.fn(() => of(void 0)),
    uploadTour: vi.fn(() =>
      of({
        id: 9,
        libelle: 'Cuisine',
        url: '/360/cuisine.jpg',
        ordre: 1,
        texteAlternatif: 'Cuisine',
      }),
    ),
    deleteTour: vi.fn(() => of(void 0)),
    renameTour: vi.fn(() => of(void 0)),
  };
  const router = { navigate: vi.fn(() => Promise.resolve(true)) };

  beforeEach(async () => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      imports: [PresentationComponent],
      providers: [
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '42' }) } },
        },
        { provide: Router, useValue: router },
        { provide: PersonalSubscriptionService, useValue: {
          getAccountStatus: () => of({ isPremium: true, features: { aiImageEditing: true } }),
        } },
        { provide: PublishPropertyApiService, useValue: publishApi },
      ],
    });
    TestBed.overrideComponent(PresentationComponent, {
      remove: { imports: [PropertyVirtualTourComponent] },
      add: { imports: [PropertyVirtualTourStubComponent] },
    });
    await TestBed.compileComponents();

    fixture = TestBed.createComponent(PresentationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('charge le texte, les photos et les vues 360° du brouillon', () => {
    expect(component.form.getRawValue()).toEqual({
      titre: 'Maison lumineuse',
      description: 'Une maison lumineuse avec un grand jardin arboré.',
    });
    expect(component.photos()).toEqual(photos);
    expect(component.tours()).toEqual(tours);
    expect(
      fixture.debugElement.query(By.directive(PropertyVirtualTourStubComponent)),
    ).not.toBeNull();
    expect(component.tourViews()).toEqual([
      {
        libelle: 'Salon',
        url: expect.stringContaining('/360/salon.jpg'),
        ordre: 0,
        texteAlternatif: 'Salon',
      },
    ]);
    const exclusiveBadge = fixture.debugElement.query(By.css('.exclusive-badge'));
    const exclusiveTooltip = fixture.debugElement.query(By.css('.exclusive-badge__tooltip'));
    expect(exclusiveBadge.attributes['tabindex']).toBe('0');
    expect(exclusiveBadge.attributes['aria-describedby']).toBe('virtual-tour-exclusive-tooltip');
    expect(exclusiveTooltip.attributes['role']).toBe('tooltip');
    expect(exclusiveTooltip.nativeElement.textContent).toContain(
      'publishProperty.presentationStep.tour.exclusiveTooltip',
    );
  });

  it('ouvre le studio Premium sur une photo locale et insère la variante juste après', () => {
    const source = { ...photos[0], id: -1, chemin: 'blob:source' };
    component.photos.set([source, photos[1]]);
    fixture.detectChanges();
    const button = fixture.debugElement.query(By.css('.icon-action--edit')).nativeElement;
    expect(button.textContent).toContain('auto_fix_high');
    button.click();
    expect(component.photoEditor()?.photo.id).toBe(-1);
    component.onPhotoEditAccepted({ ...source, id: -2, ordre: 1, estRetoucheeParIa: true });
    expect(component.photos().map(p => p.id)).toEqual([-1, -2, photos[1].id]);
  });

  it.each(['Brouillon', 'Publiee'] as const)('retouche une photo pour le statut %s', async (statutPublication) => {
    fixture.destroy();
    publishApi.getDraft.mockReturnValueOnce(of({ ...draft, statutPublication }));
    fixture = TestBed.createComponent(PresentationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();

    const creation = new Subject<PhotoEditStatus>();
    const task = {
      id: 'retouche-1',
      statut: 'EnAttente',
      apercuExpireLeUtc: null,
      apercuUrl: null,
      photoAccepteeId: null,
    } as const;
    const variant = {
      id: 3,
      chemin: '/photos/variante.webp',
      ordre: 2,
      texteAlternatif: 'Salon',
      estRetoucheeParIa: true,
    };
    const revokeObjectURL = vi.fn();
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = () => 'blob:retouche';
        static override revokeObjectURL = revokeObjectURL;
      },
    );
    publishApi.startPhotoEdit.mockReturnValueOnce(creation);
    publishApi.getPhotoEdit.mockReturnValueOnce(
      of({ ...task, statut: 'Terminee', apercuUrl: '/apercu' }),
    );
    publishApi.getPhotoEditPreview.mockReturnValueOnce(of(new Blob()));
    publishApi.acceptPhotoEdit.mockReturnValueOnce(of(variant));

    try {
      const buttons = fixture.debugElement.queryAll(By.css('.icon-action--edit'));
      expect(buttons).toHaveLength(2);
      buttons[1].nativeElement.click();
      fixture.detectChanges();

      const editor: PhotoEditorComponent = fixture.debugElement.query(
        By.directive(PhotoEditorComponent),
      ).componentInstance;
      editor.action.set('remplacer');
      expect(editor.request()).toBeNull();
      editor.target.set(' canapé ');
      editor.replacement.set(' fauteuil ');
      editor.generate();
      expect(publishApi.startPhotoEdit).toHaveBeenCalledWith(42, 2, {
        mode: 'guide',
        action: 'remplacer',
        cible: 'canapé',
        remplacement: 'fauteuil',
      });
      expect(component.photos()).toEqual(photos);

      creation.next(task);
      creation.complete();
      await vi.waitFor(() => expect(editor.previewUrl()).toBe('blob:retouche'), { timeout: 3500 });
      expect(publishApi.getPhotoEdit).toHaveBeenCalledWith(42, 2, task.id);
      expect(publishApi.getPhotoEditPreview).toHaveBeenCalledWith(42, 2, task.id);
      expect(component.photos()).toEqual(photos);

      editor.accept();
      fixture.detectChanges();
      expect(publishApi.acceptPhotoEdit).toHaveBeenCalledWith(42, 2, task.id);
      expect(component.photos()).toEqual([...photos, variant]);
      expect(component.regularPhotoCount()).toBe(2);
      expect(component.photoEditor()).toBeNull();
      expect(revokeObjectURL).toHaveBeenCalledWith('blob:retouche');
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('enregistre la présentation en conservant les données des étapes précédentes', () => {
    component.form.setValue({
      titre: '  Maison familiale avec jardin  ',
      description: '  Une description suffisamment détaillée du bien immobilier.  ',
    });

    component.saveDraft();

    expect(publishApi.updateDraft).toHaveBeenCalledWith(
      42,
      expect.objectContaining({
        typeBienId: 1,
        typeTransactionId: 2,
        rue: 'Rue des Prés',
        titre: 'Maison familiale avec jardin',
        description: 'Une description suffisamment détaillée du bien immobilier.',
      }),
    );
    expect(component.saveSucceeded()).toBe(true);
  });

  it('ajoute plusieurs photos valides et utilise leur nom comme texte alternatif', () => {
    const first = new File(['photo'], 'jardin-arriere.webp', { type: 'image/webp' });
    const second = new File(['photo'], 'cuisine.png', { type: 'image/png' });

    component.uploadPhotos([first, second]);

    expect(publishApi.uploadPhoto).toHaveBeenNthCalledWith(1, 42, first, 'jardin arriere');
    expect(publishApi.uploadPhoto).toHaveBeenNthCalledWith(2, 42, second, 'cuisine');
    expect(component.photos()).toHaveLength(4);
  });

  it('compte seulement les photos hors IA pour les places restantes', () => {
    component.photos.set([
      ...Array.from({ length: 19 }, (_, i) => ({ ...photos[0], id: i + 10, ordre: i })),
      { ...photos[1], ordre: 19, estRetoucheeParIa: true },
    ]);

    const file = new File(['photo'], 'jardin.webp', { type: 'image/webp' });
    component.uploadPhotos([file]);

    expect(publishApi.uploadPhoto).toHaveBeenCalledTimes(1);
    expect(component.photos()).toHaveLength(21);
    expect(component.regularPhotoCount()).toBe(20);

    component.uploadPhotos([file]);

    expect(publishApi.uploadPhoto).toHaveBeenCalledTimes(1);
    expect(component.mediaErrorKey()).toBe('publishProperty.presentationStep.errors.photoLimit');
  });

  it('refuse un format de photo non pris en charge', () => {
    component.uploadPhotos([new File(['gif'], 'animation.gif', { type: 'image/gif' })]);

    expect(publishApi.uploadPhoto).not.toHaveBeenCalled();
    expect(component.mediaErrorKey()).toBe('publishProperty.presentationStep.errors.photoFormat');
  });

  it('réordonne les photos par glisser-déposer', () => {
    component.startPhotoDrag(2);
    component.dropPhoto(1);

    expect(component.photos().map((photo) => photo.id)).toEqual([2, 1]);
    expect(publishApi.reorderPhotos).toHaveBeenCalledWith(42, [2, 1]);
  });

  it('renomme une photo depuis son libellé', () => {
    const label = (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.media-card__label');
    label?.click();
    fixture.detectChanges();

    const input = (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLInputElement>('.media-card__label-input');
    expect(input).not.toBeNull();
    input!.value = '  Façade avant  ';
    input!.dispatchEvent(new Event('input'));
    input!.dispatchEvent(new Event('blur'));
    fixture.detectChanges();

    expect(publishApi.renamePhoto).toHaveBeenCalledWith(42, 1, 'Façade avant');
    expect(component.photos()[0].texteAlternatif).toBe('Façade avant');
    expect(component.editingPhotoId()).toBeNull();
  });

  it('importe puis supprime une vue 360°', () => {
    const panorama = new File(['panorama'], 'cuisine.jpg', { type: 'image/jpeg' });

    component.uploadTour(panorama);
    expect(publishApi.uploadTour).toHaveBeenCalledWith(42, panorama, 'cuisine', 'cuisine');
    expect(component.tours()).toHaveLength(2);
    expect(component.tourViews().map((view) => view.libelle)).toEqual(['Salon', 'Cuisine']);

    component.deleteTour(9);
    expect(publishApi.deleteTour).toHaveBeenCalledWith(42, 9);
    expect(component.tours()).toHaveLength(1);
  });

  it('renomme automatiquement une pièce de la visite 360°', () => {
    component.renameTour({ ordre: 0, libelle: '  Séjour principal  ' });

    expect(publishApi.renameTour).toHaveBeenCalledWith(42, 8, 'Séjour principal');
    expect(component.tours()[0]).toMatchObject({
      libelle: 'Séjour principal',
      texteAlternatif: 'Séjour principal',
    });
  });

  it('verrouille la retouche photo IA pour un compte gratuit et affiche le renvoi vers l’abonnement', async () => {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      imports: [PresentationComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '42' }) } },
        },
        { provide: PublishPropertyApiService, useValue: publishApi },
        {
          provide: PersonalSubscriptionService,
          useValue: {
            getAccountStatus: () =>
              of({
                isPremium: false,
                planName: null,
                features: { unlimitedListings: false, aiImageEditing: false, virtualTour360: true },
                isAgencyMember: false,
                isAgencyManager: false,
              }),
          },
        },
      ],
    });
    TestBed.overrideComponent(PresentationComponent, {
      remove: { imports: [PropertyVirtualTourComponent] },
      add: { imports: [PropertyVirtualTourStubComponent] },
    });
    await TestBed.compileComponents();

    const freeFixture = TestBed.createComponent(PresentationComponent);
    freeFixture.detectChanges();

    const lockTrigger = freeFixture.debugElement.query(By.css('.premium-lock__trigger'));
    expect(lockTrigger).not.toBeNull();
    lockTrigger.nativeElement.click();
    freeFixture.detectChanges();

    expect(freeFixture.componentInstance.photoEditor()).toBeNull();
    const popover = freeFixture.nativeElement.querySelector('.premium-lock__popover') as HTMLElement;
    expect(popover.hidden).toBe(false);
    expect(popover.textContent).toContain('subscriptionLock.explanation');
    expect(popover.querySelector('.premium-lock__cta')?.getAttribute('href')).toContain(
      '/account/subscription',
    );
  });

  it('revient aux caractéristiques avec le même brouillon', () => {
    component.backToCharacteristics();
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'caracteristiques']);
  });

  it('enregistre puis ouvre l’étape de publication', () => {
    component.saveDraft(true);

    expect(publishApi.updateDraft).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/publier-un-bien', 42, 'publication']);
  });
});
