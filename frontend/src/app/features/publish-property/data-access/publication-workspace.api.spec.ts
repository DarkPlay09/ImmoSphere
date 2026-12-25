import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, convertToParamMap, provideRouter, Router, RouterStateSnapshot } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../../../environments/environments';
import { AuthSessionService } from '../../auth/data-access/auth-session.service';
import { confirmPublicationExit, PublicationExit } from '../utils/publication-exit.guard';
import { LOCAL_DRAFT_ID, PublicationWorkspaceApi } from './publication-workspace.api';
import { PublicationReadinessError } from '../utils/publication-readiness';

describe('PublicationWorkspaceApi', () => {
  const url = `${environment.apiUrl}/api/biens`;
  let workspace: PublicationWorkspaceApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        provideTranslateService(),
        { provide: AuthSessionService, useValue: { user: () => null } },
      ],
    });
    workspace = TestBed.inject(PublicationWorkspaceApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('refuse une modification publiée incomplète avant toute écriture et conserve les changements', async () => {
    workspace.stageFields(42, { prix: null });
    await firstValueFrom(workspace.deletePhoto(42, 17));
    const savedDraft = {
      id: 42, statutPublication: 'Publiee', typeBienId: 1, typeTransactionId: 2,
      titre: 'Maison', description: 'Maison lumineuse avec jardin',
      rue: 'Rue de Fer', numero: '8', codePostal: '5000', localite: 'Namur',
      surfaceHabitable: 90, prix: 200000, annonceurEmail: 'contact@example.be',
    };
    const photo = { id: 17, chemin: 'salon.jpg', ordre: 0 };

    const invalidSave = firstValueFrom(workspace.save(42, 'Publiee'));
    const rejection = expect(invalidSave).rejects.toBeInstanceOf(PublicationReadinessError);
    await vi.waitFor(() => http.expectOne({ method: 'GET', url: `${url}/42/brouillon` }))
      .then((request) => request.flush(savedDraft));
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon/photos` }).flush([photo]);
    await rejection;

    expect(workspace.saveValidationFields()).toEqual(['prix', 'photos']);
    expect(workspace.hasChanges(42)).toBe(true);
    expect(workspace.committing()).toBe(false);
    http.expectNone((request) => request.method !== 'GET');

    workspace.stageFields(42, { prix: 210000 });
    const validSave = firstValueFrom(workspace.save(42, 'Publiee'));
    await vi.waitFor(() => http.expectOne({ method: 'GET', url: `${url}/42/brouillon` }))
      .then((request) => request.flush(savedDraft));
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon/photos` }).flush([photo, { ...photo, id: 18 }]);
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon` }).flush(savedDraft);
    const update = http.expectOne({ method: 'PUT', url: `${url}/42/brouillon` });
    expect(update.request.body.prix).toBe(210000);
    update.flush(null);
    http.expectOne({ method: 'DELETE', url: `${url}/42/brouillon/photos/17` }).flush(null);

    expect(await validSave).toBe(42);
    expect(workspace.saveValidationFields()).toEqual([]);
    expect(workspace.hasChanges(42)).toBe(false);
  });

  it('conserve le bien en local et crée le brouillon uniquement au moment de l’enregistrement', async () => {
    const local = await firstValueFrom(workspace.createDraft({ typeBienId: 1, typeTransactionId: 2 }));
    workspace.stageFields(local.id, { rue: 'Rue de Fer', numero: '8' });
    workspace.stageFields(local.id, { surfaceHabitable: 90, prix: 200000 });
    await firstValueFrom(workspace.updateDraft(local.id, { typeBienId: 1, typeTransactionId: 2, titre: 'Maison' }));
    expect(await firstValueFrom(workspace.getDraft(local.id))).toMatchObject({ id: LOCAL_DRAFT_ID, titre: 'Maison' });
    http.expectNone(() => true);

    const saving = firstValueFrom(workspace.save(local.id));
    await Promise.resolve();
    http.expectOne({ method: 'POST', url }).flush({ id: 42 });
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon` }).flush({
      id: 42, statutPublication: 'Brouillon', typeBienId: 1, typeTransactionId: 2,
    });
    const update = http.expectOne({ method: 'PUT', url: `${url}/42/brouillon` });
    expect(update.request.body).toMatchObject({
      titre: 'Maison', rue: 'Rue de Fer', numero: '8', surfaceHabitable: 90, prix: 200000,
    });
    update.flush(null);

    expect(await saving).toBe(42);
    expect(workspace.hasChanges(local.id)).toBe(false);
  });

  it('propage immédiatement la région de la nouvelle adresse au reste du parcours', async () => {
    const local = await firstValueFrom(workspace.createDraft({ typeBienId: 1, typeTransactionId: 2 }));
    const address = {
      identifiantBest: 'best/address/antwerpen',
      rue: 'Meir',
      numero: '1',
      boite: null,
      codePostal: '2000',
      localite: 'Antwerpen',
      commune: 'Antwerpen',
      region: 'flanders' as const,
      coordonnees: { latitude: 51.2194, longitude: 4.4025 },
    };
    workspace.stageFields(local.id, {
      rue: address.rue,
      numero: address.numero,
      codePostal: address.codePostal,
      localite: address.localite,
      typeBienId: 1,
      typeTransactionId: 2,
    });
    workspace.rememberAddress(local.id, address);
    await firstValueFrom(workspace.enregistrerAdresse(local.id, address.identifiantBest, 'fr'));

    expect(await firstValueFrom(workspace.getDraft(local.id))).toMatchObject({
      codePostal: '2000',
      localite: 'Antwerpen',
      region: 'flanders',
    });
    http.expectNone(() => true);
  });

  it('diffère la suppression d’une photo jusqu’à l’enregistrement', async () => {
    await firstValueFrom(workspace.deletePhoto(42, 17));
    http.expectNone(() => true);
    const saving = firstValueFrom(workspace.save(42));
    await workspace.restored;
    http.expectOne({ method: 'DELETE', url: `${url}/42/brouillon/photos/17` }).flush(null);
    expect(await saving).toBe(42);
  });

  it('diffère le renommage d’une photo jusqu’à l’enregistrement', async () => {
    await firstValueFrom(workspace.renamePhoto(42, 17, 'Salon rénové'));
    http.expectNone(() => true);

    const saving = firstValueFrom(workspace.save(42));
    await workspace.restored;
    const rename = http.expectOne({
      method: 'PUT',
      url: `${url}/42/brouillon/photos/17/texte-alternatif`,
    });
    expect(rename.request.body).toEqual({ texteAlternatif: 'Salon rénové' });
    rename.flush(null);

    expect(await saving).toBe(42);
  });

  it('retouche une source locale puis rattache sa variante à la photo enregistrée', async () => {
    const { id } = await firstValueFrom(workspace.createDraft({ typeBienId: 1, typeTransactionId: 2 }));
    const file = new File(['image'], 'salon.jpg', { type: 'image/jpeg' });
    const source = await firstValueFrom(workspace.uploadPhoto(id, file));
    const generation = firstValueFrom(workspace.startPhotoEdit(id, source.id, { mode: 'guide', action: 'ameliorer' }));
    const request = http.expectOne(`${url}/retouches-ia/locales`);
    expect(request.request.body.get('fichier')).toEqual(file);
    expect(request.request.body.get('action')).toBe('ameliorer');
    request.flush({ proof: 'preuve', content: btoa('variante'), contentType: 'image/webp' });
    const task = await generation;
    const variant = await firstValueFrom(workspace.acceptPhotoEdit(id, source.id, task.id, task.localPreview));
    expect(variant.estRetoucheeParIa).toBe(true);
    http.expectNone(() => true);

    const saving = firstValueFrom(workspace.save(id));
    await workspace.restored;
    http.expectOne(url).flush({ id: 42 });
    http.expectOne(`${url}/42/brouillon`).flush({ id: 42, statutPublication: 'Brouillon' });
    http.expectOne(`${url}/42/brouillon`).flush(null);
    http.expectOne(`${url}/42/brouillon/photos`).flush({ id: 17 });
    const upload = http.expectOne(`${url}/42/brouillon/photos/17/retouches-ia/accepter-locale`);
    expect(upload.request.body.get('proof')).toBe('preuve');
    expect(upload.request.body.get('fichier').type).toBe('image/webp');
    upload.flush({ id: 18 });
    expect(await saving).toBe(42);
  });

  it('place une variante IA juste après sa photo source lors de son ajout', async () => {
    const acceptance = firstValueFrom(workspace.acceptPhotoEdit(42, 2, 'retouche-1'));
    await workspace.restored;
    http.expectOne((request) =>
      request.method === 'GET'
      && request.url.endsWith('/42/brouillon/photos/2/retouches-ia/retouche-1/apercu'))
      .flush(new Blob(['variante'], { type: 'image/webp' }));
    await Promise.resolve();
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon/photos` }).flush([
      { id: 1, chemin: '/photos/facade.webp', ordre: 0, texteAlternatif: 'Façade' },
      { id: 2, chemin: '/photos/salon.webp', ordre: 1, texteAlternatif: 'Salon' },
      { id: 3, chemin: '/photos/cuisine.webp', ordre: 2, texteAlternatif: 'Cuisine' },
    ]);

    const variant = await acceptance;
    expect(variant.estRetoucheeParIa).toBe(true);
    const photosAfterAddition = firstValueFrom(workspace.getPhotos(42));
    await Promise.resolve();
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon/photos` }).flush([
      { id: 1, chemin: '/photos/facade.webp', ordre: 0, texteAlternatif: 'Façade' },
      { id: 2, chemin: '/photos/salon.webp', ordre: 1, texteAlternatif: 'Salon' },
      { id: 3, chemin: '/photos/cuisine.webp', ordre: 2, texteAlternatif: 'Cuisine' },
    ]);
    expect((await photosAfterAddition).map((photo) => photo.id))
      .toEqual([1, 2, variant.id, 3]);

    await firstValueFrom(workspace.reorderPhotos(42, [1, 2, 3, variant.id]));
    const photosAfterReorder = firstValueFrom(workspace.getPhotos(42));
    await Promise.resolve();
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon/photos` }).flush([
      { id: 1, chemin: '/photos/facade.webp', ordre: 0, texteAlternatif: 'Façade' },
      { id: 2, chemin: '/photos/salon.webp', ordre: 1, texteAlternatif: 'Salon' },
      { id: 3, chemin: '/photos/cuisine.webp', ordre: 2, texteAlternatif: 'Cuisine' },
    ]);
    expect((await photosAfterReorder).map((photo) => photo.id))
      .toEqual([1, 2, 3, variant.id]);
  });

  it('conserve les documents additionnels localement jusqu’à l’enregistrement', async () => {
    const file = new File(['%PDF-1.7'], 'plan.pdf', { type: 'application/pdf' });
    const addition = firstValueFrom(workspace.uploadAdditionalDocument(42, file));
    await workspace.restored;
    http.expectOne({
      method: 'GET',
      url: `${url}/42/brouillon/documents-additionnels`,
    }).flush([]);
    const document = await addition;
    expect(document.nom).toBe('plan.pdf');
    expect(document.id).toBeLessThan(0);
    http.expectNone((request) => request.method === 'POST');

    const saving = firstValueFrom(workspace.save(42));
    await workspace.restored;
    const upload = http.expectOne({
      method: 'POST',
      url: `${url}/42/brouillon/documents-additionnels`,
    });
    expect((upload.request.body as FormData).get('fichier')).toEqual(file);
    upload.flush({ id: 7, nom: 'plan.pdf', chemin: '/documents/plan.pdf', typeMime: 'application/pdf', tailleOctets: file.size, ordre: 0 });
    expect(await saving).toBe(42);
  });

  it('exige le chauffage uniquement lorsqu’un PEB est renseigné localement', async () => {
    const local = await firstValueFrom(workspace.createDraft({ typeBienId: 1, typeTransactionId: 2 }));
    workspace.stageFields(local.id, {
      titre: 'Maison',
      description: 'Maison lumineuse avec un grand jardin.',
      rue: 'Rue de Fer',
      numero: '8',
      codePostal: '5000',
      localite: 'Namur',
      prix: 250000,
      surfaceHabitable: 120,
      consommationEnergie: 180,
      typeChauffageId: null,
    });

    const avecPeb = await firstValueFrom(workspace.getCompleteness(local.id));
    expect(avecPeb.champsManquants).toContain('typeChauffage');

    workspace.stageFields(local.id, { consommationEnergie: null });
    const sansPeb = await firstValueFrom(workspace.getCompleteness(local.id));
    expect(sansPeb.champsManquants).not.toContain('typeChauffage');

    await firstValueFrom(workspace.uploadPeb(local.id, new File(['%PDF'], 'certificat.pdf')));
    const avecDocument = await firstValueFrom(workspace.getCompleteness(local.id));
    expect(avecDocument.champsManquants).toContain('typeChauffage');

    workspace.stageFields(local.id, { consommationEnergie: 180, typeChauffageId: 3 });
    const avecChauffage = await firstValueFrom(workspace.getCompleteness(local.id));
    expect(avecChauffage.champsManquants).not.toContain('typeChauffage');
    http.expectNone(() => true);
  });

  it('protège la sortie du parcours et autorise la navigation entre les étapes', async () => {
    workspace.stageFields(42, { titre: 'Maison' });
    const route = { paramMap: convertToParamMap({ id: 42 }), queryParamMap: convertToParamMap({}) } as ActivatedRouteSnapshot;
    const state = { url: '/publier-un-bien/42/presentation' } as RouterStateSnapshot;
    const navigate = (url: string) => TestBed.runInInjectionContext(() =>
      confirmPublicationExit({}, route, state, { url } as RouterStateSnapshot));

    expect(await navigate('/publier-un-bien/42/publication')).toBe(true);
    const navigation = navigate('/');
    await workspace.restored;
    await Promise.resolve();
    http.expectOne({ method: 'GET', url: `${url}/42/brouillon` }).flush({
      id: 42, statutPublication: 'Brouillon', typeBienId: 1, typeTransactionId: 2, titre: 'Maison',
    });
    await Promise.resolve();
    const exit = TestBed.inject(PublicationExit);
    expect(exit.open()).toBe(true);
    expect(exit.titleRequired()).toBe(false);
    exit.discard();
    expect(await navigation).toBe(true);
    expect(workspace.hasChanges(42)).toBe(false);
    http.expectNone(() => true);
  });
});

describe('PublicationExit', () => {
  it('affiche la confirmation avant de rediriger vers Mes annonces après la sauvegarde', async () => {
    vi.useFakeTimers();
    try {
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({ providers: [provideRouter([])] });
      const exit = new PublicationExit();
      const destination = TestBed.inject(Router).createUrlTree(['/account/properties']);
      const navigation = exit.confirm(async () => undefined, () => undefined, destination, 'Maison');
      const saving = exit.save();
      await Promise.resolve();

      expect(exit.saved()).toBe(true);
      expect(exit.open()).toBe(true);
      await vi.advanceTimersByTimeAsync(1200);
      await saving;
      expect(await navigation).toBe(destination);
    } finally {
      vi.useRealTimers();
    }
  });

  it('exige un titre avant d’enregistrer un brouillon qui n’en a pas', async () => {
    const exit = new PublicationExit();
    const save = vi.fn().mockResolvedValue(undefined);
    const navigation = exit.confirm(save, () => undefined, undefined, '   ');

    expect(exit.titleRequired()).toBe(true);
    expect(exit.canSave()).toBe(false);
    await exit.save();
    expect(save).not.toHaveBeenCalled();

    exit.setDraftTitle('  Maison lumineuse  ');
    expect(exit.canSave()).toBe(true);
    await exit.save();

    expect(save).toHaveBeenCalledWith('Maison lumineuse');
    expect(await navigation).toBe(true);
  });

  it('reste sur la page après une erreur et permet de réessayer l’enregistrement', async () => {
    const exit = new PublicationExit();
    const save = vi.fn().mockRejectedValueOnce(new Error('Échec')).mockResolvedValueOnce(undefined);
    const discard = vi.fn();
    const navigation = exit.confirm(save, discard, undefined, 'Maison');

    await exit.save();
    expect(exit.open()).toBe(true);
    expect(exit.failed()).toBe(true);
    expect(discard).not.toHaveBeenCalled();

    await exit.save();
    expect(await navigation).toBe(true);
    expect(discard).toHaveBeenCalledOnce();
  });
});
