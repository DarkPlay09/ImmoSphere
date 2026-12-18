import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { environment } from '../../../../../environments/environments';
import {
  CreatePropertyDraftResponse,
  PropertyDraftDetail,
  PublishPropertyApiService,
} from './publish-property-api.service';

describe('PublishPropertyApiService', () => {
  let service: PublishPropertyApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(PublishPropertyApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('crée un brouillon en transmettant les informations d’authentification', () => {
    const body = {
      typeBienId: 1,
      typeTransactionId: 2,
    };

    let response: CreatePropertyDraftResponse | undefined;

    service.createDraft(body).subscribe((result) => {
      response = result;
    });

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens`);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({
      id: 42,
      statutPublication: 'Brouillon',
    });

    expect(response).toEqual({
      id: 42,
      statutPublication: 'Brouillon',
    });
  });

  it('charge un brouillon en transmettant les informations d’authentification', () => {
    let response: PropertyDraftDetail | undefined;

    service.getDraft(42).subscribe((result) => {
      response = result;
    });

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon`);

    expect(request.request.method).toBe('GET');
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({
      id: 42,
      statutPublication: 'Brouillon',
      typeBienId: 1,
      typeTransactionId: 2,
    });
    expect(response?.id).toBe(42);
  });

  it('met à jour un brouillon en transmettant les informations d’authentification', () => {
    const body = {
      typeBienId: 1,
      typeTransactionId: 2,
      rue: 'Quai de la Meuse',
    };

    service.updateDraft(42, body).subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(body);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush(null);
  });

  it('dépose un certificat PEB dans un formulaire multipart', () => {
    const file = new File(['%PDF-1.7'], 'certificat.pdf', { type: 'application/pdf' });

    service.uploadPeb(42, file).subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/peb`);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toBeInstanceOf(FormData);
    expect((request.request.body as FormData).get('fichier')).toBe(file);
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);

    request.flush({ url: '/uploads/peb/certificat.pdf' });
  });

  it('charge, ajoute et supprime les documents additionnels', () => {
    service.getAdditionalDocuments(42).subscribe();
    httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/documents-additionnels`).flush([]);

    const file = new File(['%PDF-1.7'], 'plan.pdf', { type: 'application/pdf' });
    service.uploadAdditionalDocument(42, file).subscribe();
    const upload = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/documents-additionnels`,
    );
    expect(upload.request.method).toBe('POST');
    expect((upload.request.body as FormData).get('fichier')).toBe(file);
    upload.flush({ id: 1, nom: 'plan.pdf', chemin: '/documents/plan.pdf' });

    service.deleteAdditionalDocument(42, 1).subscribe();
    const deletion = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/documents-additionnels/1`,
    );
    expect(deletion.request.method).toBe('DELETE');
    deletion.flush(null);
  });

  it('enregistre l’adresse vérifiée avec son identifiant BeSt et la langue', () => {
    service.enregistrerAdresse(42, 'best/adresse/1', 'nl').subscribe();

    const request = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/adresse`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ identifiantBest: 'best/adresse/1', langue: 'nl' });
    expect(request.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    request.flush({ identifiantBest: 'best/adresse/1' });
  });

  it('charge et ajoute les photos du brouillon', () => {
    service.getPhotos(42).subscribe();
    const getRequest = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/photos`);
    expect(getRequest.request.method).toBe('GET');
    getRequest.flush([]);

    const file = new File(['photo'], 'facade.webp', { type: 'image/webp' });
    service.uploadPhoto(42, file, 'Façade').subscribe();
    const postRequest = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/photos`);
    expect(postRequest.request.method).toBe('POST');
    expect((postRequest.request.body as FormData).get('fichier')).toBe(file);
    expect((postRequest.request.body as FormData).get('texteAlternatif')).toBe('Façade');
    postRequest.flush({
      id: 1,
      chemin: '/photos/facade.webp',
      ordre: 0,
      texteAlternatif: 'Façade',
    });
  });

  it('lance, consulte et accepte la retouche d’une photo du brouillon', () => {
    const url = `${environment.apiUrl}/api/biens/42/brouillon/photos/3/retouches-ia`;
    const body = { mode: 'avance', prompt: 'Remplace le tapis par un tapis beige.' } as const;
    const status = { id: 'retouche-1', statut: 'EnAttente' };

    service.startPhotoEdit(42, 3, body).subscribe();
    const start = httpMock.expectOne({ method: 'POST', url });
    expect(start.request.body).toEqual(body);
    expect(start.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    start.flush(status);

    service.getPhotoEdit(42, 3, status.id).subscribe();
    httpMock.expectOne({ method: 'GET', url: `${url}/${status.id}` }).flush(status);

    service.getPhotoEditPreview(42, 3, status.id).subscribe();
    const preview = httpMock.expectOne({ method: 'GET', url: `${url}/${status.id}/apercu` });
    expect(preview.request.responseType).toBe('blob');
    expect(preview.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    preview.flush(new Blob([], { type: 'image/webp' }));

    service.acceptPhotoEdit(42, 3, status.id).subscribe();
    const accept = httpMock.expectOne({ method: 'POST', url: `${url}/${status.id}/accepter` });
    expect(accept.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    accept.flush({ id: 4, chemin: '/photos/variante.webp', ordre: 1, estRetoucheeParIa: true });
  });

  it('gère la photo principale, l’ordre et la suppression', () => {
    service.renamePhoto(42, 3, 'Salon rénové').subscribe();
    const renameRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/photos/3/texte-alternatif`,
    );
    expect(renameRequest.request.method).toBe('PUT');
    expect(renameRequest.request.body).toEqual({ texteAlternatif: 'Salon rénové' });
    renameRequest.flush(null);

    service.setMainPhoto(42, 3).subscribe();
    const mainRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/photos/3/principale`,
    );
    expect(mainRequest.request.method).toBe('PUT');
    mainRequest.flush(null);

    service.reorderPhotos(42, [3, 1, 2]).subscribe();
    const orderRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/photos/ordre`,
    );
    expect(orderRequest.request.body).toEqual({ photoIds: [3, 1, 2] });
    orderRequest.flush(null);

    service.deletePhoto(42, 2).subscribe();
    const deleteRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/photos/2`,
    );
    expect(deleteRequest.request.method).toBe('DELETE');
    deleteRequest.flush(null);
  });

  it('charge, ajoute, renomme et supprime les vues 360°', () => {
    service.getTours(42).subscribe();
    const getRequest = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/vues-360`);
    getRequest.flush([]);

    const file = new File(['panorama'], 'salon.jpg', { type: 'image/jpeg' });
    service.uploadTour(42, file, 'Salon', 'Salon à 360 degrés').subscribe();
    const postRequest = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/brouillon/vues-360`);
    expect((postRequest.request.body as FormData).get('libelle')).toBe('Salon');
    expect((postRequest.request.body as FormData).get('texteAlternatif')).toBe(
      'Salon à 360 degrés',
    );
    postRequest.flush({ id: 4, libelle: 'Salon', url: '/360/salon.jpg', ordre: 0 });

    service.renameTour(42, 4, 'Salon principal').subscribe();
    const renameRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/vues-360/4/libelle`,
    );
    expect(renameRequest.request.method).toBe('PUT');
    expect(renameRequest.request.body).toEqual({ libelle: 'Salon principal' });
    renameRequest.flush(null);

    service.deleteTour(42, 4).subscribe();
    const deleteRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/vues-360/4`,
    );
    expect(deleteRequest.request.method).toBe('DELETE');
    deleteRequest.flush(null);
  });

  it('vérifie la complétude puis publie le brouillon', () => {
    service.getCompleteness(42).subscribe();
    const completenessRequest = httpMock.expectOne(
      `${environment.apiUrl}/api/biens/42/brouillon/completude`,
    );
    expect(completenessRequest.request.method).toBe('GET');
    expect(completenessRequest.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    completenessRequest.flush({ estComplet: true, champsManquants: [] });

    service.publish(42).subscribe();
    const publishRequest = httpMock.expectOne(`${environment.apiUrl}/api/biens/42/publier`);
    expect(publishRequest.request.method).toBe('POST');
    expect(publishRequest.request.body).toEqual({});
    expect(publishRequest.request.withCredentials).toBe(environment.authSessionCookiesEnabled);
    publishRequest.flush({ statutPublication: 'Publiee' });
  });
});
