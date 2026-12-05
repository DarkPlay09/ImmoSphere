import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { PublishPropertyApiService } from '../../data-access/publish-property-api.service';
import { PresentationComponent } from './presentation.component';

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
    getDraft: vi.fn(() => of(draft)),
    getPhotos: vi.fn(() => of(photos)),
    getTours: vi.fn(() => of(tours)),
    updateDraft: vi.fn(() => of(void 0)),
    uploadPhoto: vi.fn((_id: number, _file: File, alternativeText: string) =>
      of({ id: 3, chemin: '/photos/jardin.webp', ordre: 2, texteAlternatif: alternativeText }),
    ),
    deletePhoto: vi.fn(() => of(void 0)),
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
  };
  const router = { navigate: vi.fn(() => Promise.resolve(true)) };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [PresentationComponent],
      providers: [
        provideTranslateService(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '42' }) } },
        },
        { provide: Router, useValue: router },
        { provide: PublishPropertyApiService, useValue: publishApi },
      ],
    }).compileComponents();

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

  it('importe puis supprime une vue 360°', () => {
    const panorama = new File(['panorama'], 'cuisine.jpg', { type: 'image/jpeg' });

    component.uploadTour(panorama);
    expect(publishApi.uploadTour).toHaveBeenCalledWith(42, panorama, 'cuisine', 'cuisine');
    expect(component.tours()).toHaveLength(2);

    component.deleteTour(9);
    expect(publishApi.deleteTour).toHaveBeenCalledWith(42, 9);
    expect(component.tours()).toHaveLength(1);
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
