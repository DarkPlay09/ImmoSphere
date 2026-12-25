import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { concatMap, defer, endWith, finalize, forkJoin, from, ignoreElements, map, Observable, of, switchMap, tap } from 'rxjs';
import type { LangueAdresse, AdresseBest } from '../../../shared/adresses/data-access/adresse-api.service';
import type { PhotoEditRequest, PhotoEditStatus } from './property-photo-edit.model';
import { AuthApiService } from '../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../auth/data-access/auth-session.service';
import { PUBLICATION_PHONE_PATTERN, PublicationReadinessError } from '../utils/publication-readiness';
import {
  PublishPropertyApiService, PropertyDraftCompleteness, PropertyDraftDetail, PropertyDraftDocument, PropertyDraftPhoto, PropertyDraftTour, UpdatePropertyDraftRequest,
} from './publish-property-api.service';

export const LOCAL_DRAFT_ID = -1;

type MediaChange =
  | { kind: 'photo' | 'tour' | 'peb' | 'document'; id: number; file: File; label: string }
  | { kind: 'deletePhoto' | 'deleteTour' | 'deleteDocument' | 'main'; id: number }
  | { kind: 'renamePhoto'; id: number; label: string }
  | { kind: 'ai'; id: number; sourceId: number; editId: string; file: File }
  | { kind: 'order'; ids: number[] };

interface LocalDraft {
  serverId?: number;
  fields?: UpdatePropertyDraftRequest;
  address?: { id: string; language: LangueAdresse; value: AdresseBest };
  phoneNumber?: string;
  media: MediaChange[];
  mediaIds: Record<number, number>;
}

@Injectable({ providedIn: 'root' })
export class PublicationWorkspaceApi extends PublishPropertyApiService {
  private readonly document = inject(DOCUMENT);
  private readonly authApi = inject(AuthApiService);
  private readonly session = inject(AuthSessionService);
  private readonly drafts = new Map<number, LocalDraft>();
  private readonly baseAddresses = new Map<number, AdresseBest>();
  private readonly previews = new Map<File, string>();
  private readonly tabKey = this.getTabKey();
  private owner = this.session.user()?.id ?? '';
  private readonly database = this.openDatabase();
  restored = this.restore().catch(() => undefined);
  private nextMediaId = -1;
  readonly pending = signal(false);
  readonly committing = signal(false);
  private readonly saveValidationState = signal<readonly string[]>([]);
  readonly saveValidationFields = this.saveValidationState.asReadonly();

  constructor() {
    super();
    inject(Router).events.subscribe((event) => {
      if (event instanceof NavigationEnd) this.saveValidationState.set([]);
    });
    this.document.defaultView?.addEventListener('beforeunload', (event) => {
      if (this.pending() || this.committing()) {
        event.preventDefault();
        event.returnValue = '';
      }
    });
  }

  override createDraft(request: { typeBienId: number; typeTransactionId: number }) {
    return this.whenRestored(() => {
      this.entry(LOCAL_DRAFT_ID).fields = request;
      this.changed(LOCAL_DRAFT_ID);
      return of({ id: LOCAL_DRAFT_ID, statutPublication: 'Brouillon' });
    });
  }

  override getDraft(id: number): Observable<PropertyDraftDetail> {
    return this.whenRestored<PropertyDraftDetail>(() => {
      const local = this.drafts.get(id);
      const serverId = this.serverId(id);
      const peb = local?.media.find((change) => change.kind === 'peb');
      const pebFileName = peb?.kind === 'peb' ? peb.file.name : undefined;
      if (serverId === LOCAL_DRAFT_ID && local?.fields) {
        return of({
          ...local.fields,
          cheminPeb: pebFileName,
          id,
          statutPublication: 'Brouillon',
          identifiantAdresseBest: local.address?.id,
          region: local.address?.value.region,
        });
      }
      return super.getDraft(serverId).pipe(map((draft) => {
        const fields = local?.fields;
        const adresseModifiee = (['rue', 'numero', 'boite', 'codePostal', 'localite'] as const)
          .some((key) => fields?.[key] !== undefined && draft[key] !== fields[key]);
        return {
          ...draft, ...fields, id,
          region: local?.address?.value.region ?? draft.region,
          cheminPeb: pebFileName ?? draft.cheminPeb,
          identifiantAdresseBest: local?.address?.id ?? (adresseModifiee ? null : draft.identifiantAdresseBest),
        };
      }));
    });
  }

  override updateDraft(id: number, request: UpdatePropertyDraftRequest): Observable<void> {
    return defer(() => {
      this.stageFields(id, request);
      return of(void 0);
    });
  }

  stageFields(id: number, fields: Partial<UpdatePropertyDraftRequest>): void {
    const local = this.entry(id);
    local.fields = { ...local.fields, ...fields } as UpdatePropertyDraftRequest;
    this.changed(id);
  }

  rememberAddress(id: number, address: AdresseBest): void {
    this.baseAddresses.set(id, address);
  }

  clearAddress(id: number): void {
    const local = this.drafts.get(id);
    if (local?.address) {
      local.address = undefined;
      this.changed(id);
    }
  }

  resumeLocalDraft(): Observable<PropertyDraftDetail | null> {
    return this.whenRestored(() => this.drafts.has(LOCAL_DRAFT_ID) ? this.getDraft(LOCAL_DRAFT_ID) : of(null));
  }

  stagePhone(id: number, phoneNumber: string): void {
    this.entry(id).phoneNumber = phoneNumber.trim();
    this.changed(id);
  }

  stagedPhone(id: number): string | undefined { return this.drafts.get(id)?.phoneNumber; }

  stagedAddress(id: number): AdresseBest | undefined { return this.drafts.get(id)?.address?.value; }

  override enregistrerAdresse(id: number, identifiantBest: string, langue: LangueAdresse): Observable<AdresseBest> {
    return defer(() => {
      const address = this.baseAddresses.get(id);
      if (!address || address.identifiantBest !== identifiantBest) {
        throw new Error('Adresse vérifiée indisponible');
      }
      this.entry(id).address = { id: identifiantBest, language: langue, value: address };
      this.changed(id);
      return of(address);
    });
  }

  override uploadPeb(id: number, file: File) {
    return defer(() => {
      const local = this.entry(id);
      local.media = local.media.filter((change) => change.kind !== 'peb');
      this.queue(id, { kind: 'peb', id: 0, file, label: file.name });
      return of({ url: file.name });
    });
  }

  override uploadPhoto(id: number, file: File, label = '') {
    return defer(() => {
      const mediaId = this.nextMediaId--;
      this.queue(id, { kind: 'photo', id: mediaId, file, label });
      return this.getPhotos(id).pipe(map((photos) => photos.find((photo) => photo.id === mediaId)!));
    });
  }

  override uploadTour(id: number, file: File, label: string) {
    return defer(() => {
      const mediaId = this.nextMediaId--;
      this.queue(id, { kind: 'tour', id: mediaId, file, label });
      return this.getTours(id).pipe(map((tours) => tours.find((tour) => tour.id === mediaId)!));
    });
  }

  override uploadAdditionalDocument(id: number, file: File) {
    return defer(() => {
      const mediaId = this.nextMediaId--;
      this.queue(id, { kind: 'document', id: mediaId, file, label: file.name });
      return this.getAdditionalDocuments(id).pipe(
        map((documents) => documents.find((document) => document.id === mediaId)!),
      );
    });
  }

  override deletePhoto(id: number, photoId: number) { return this.stageMedia(id, { kind: 'deletePhoto', id: photoId }); }
  override renamePhoto(id: number, photoId: number, alternativeText: string) {
    return defer(() => {
      const local = this.entry(id);
      local.media = local.media.filter((change) => change.kind !== 'renamePhoto' || change.id !== photoId);
      this.queue(id, { kind: 'renamePhoto', id: photoId, label: alternativeText });
      return of(void 0);
    });
  }
  override deleteTour(id: number, tourId: number) { return this.stageMedia(id, { kind: 'deleteTour', id: tourId }); }
  override renameTour(id: number, tourId: number, label: string) {
    if (tourId >= 0) return super.renameTour(this.serverId(id), tourId, label);
    return defer(() => {
      const local = this.entry(id);
      local.media = local.media.map((change) =>
        change.kind === 'tour' && change.id === tourId ? { ...change, label } : change);
      this.changed(id);
      return of(void 0);
    });
  }
  override deleteAdditionalDocument(id: number, documentId: number) {
    return defer(() => {
      const local = this.entry(id);
      if (documentId < 0) {
        local.media = local.media.filter((change) => !(change.kind === 'document' && change.id === documentId));
        this.changed(id);
        return of(void 0);
      }
      this.queue(id, { kind: 'deleteDocument', id: documentId });
      return of(void 0);
    });
  }
  override setMainPhoto(id: number, photoId: number) { return this.stageMedia(id, { kind: 'main', id: photoId }); }
  override reorderPhotos(id: number, ids: number[]) { return this.stageMedia(id, { kind: 'order', ids }); }

  override startPhotoEdit(id: number, photoId: number, request: PhotoEditRequest): Observable<PhotoEditStatus> {
    if (photoId < 0) {
      return defer(() => {
        const source = this.drafts.get(id)?.media.find((item) =>
          (item.kind === 'photo' || item.kind === 'ai') && item.id === photoId);
        if (!source || !('file' in source)) throw new Error('Photo locale introuvable');
        return this.generateLocalEdit(source.file, request).pipe(map(({ proof, content, contentType }) => ({
          id: proof,
          statut: 'Terminee' as const,
          apercuExpireLeUtc: null,
          apercuUrl: null,
          photoAccepteeId: null,
          localPreview: new Blob([Uint8Array.from(atob(content), (char) => char.charCodeAt(0))], { type: contentType }),
        })));
      });
    }
    return super.startPhotoEdit(this.serverId(id), photoId, request);
  }

  override getPhotoEdit(id: number, photoId: number, editId: string) {
    return super.getPhotoEdit(this.serverId(id), photoId, editId);
  }

  override getPhotoEditPreview(id: number, photoId: number, editId: string) {
    return super.getPhotoEditPreview(this.serverId(id), photoId, editId);
  }

  override acceptPhotoEdit(id: number, photoId: number, editId: string, preview?: Blob) {
    const image = preview ? of(preview) : this.getPhotoEditPreview(id, photoId, editId);
    return image.pipe(switchMap((blob) => {
      const mediaId = this.nextMediaId--;
      this.queue(id, { kind: 'ai', id: mediaId, sourceId: photoId, editId, file: new File([blob], 'retouche', { type: blob.type }) });
      return this.getPhotos(id).pipe(map((photos) => photos.find((photo) => photo.id === mediaId)!));
    }));
  }

  override getPhotos(id: number): Observable<PropertyDraftPhoto[]> {
    return this.whenRestored(() => {
      const serverId = this.serverId(id);
      return (serverId === LOCAL_DRAFT_ID ? of([]) : super.getPhotos(serverId)).pipe(map((saved) => {
        let photos = [...saved];
        for (const change of this.drafts.get(id)?.media ?? []) {
          if (change.kind === 'photo') photos.push({
            id: change.id, chemin: this.preview(change.file), ordre: photos.length, texteAlternatif: change.label,
          });
          else if (change.kind === 'ai') {
            const sourceIndex = photos.findIndex((photo) => photo.id === change.sourceId);
            const insertionIndex = sourceIndex < 0 ? photos.length : sourceIndex + 1;
            photos.splice(insertionIndex, 0, {
              id: change.id, chemin: this.preview(change.file), ordre: insertionIndex, texteAlternatif: '',
              estRetoucheeParIa: true,
            });
          }
          else if (change.kind === 'deletePhoto') photos = photos.filter((photo) => photo.id !== change.id);
          else if (change.kind === 'renamePhoto') photos = photos.map((photo) =>
            photo.id === change.id ? { ...photo, texteAlternatif: change.label } : photo);
          else if (change.kind === 'main') photos.sort((left, right) => Number(right.id === change.id) - Number(left.id === change.id));
          else if (change.kind === 'order') photos.sort((left, right) => change.ids.indexOf(left.id) - change.ids.indexOf(right.id));
        }
        return photos.map((photo, ordre) => ({ ...photo, ordre }));
      }));
    });
  }

  override getTours(id: number): Observable<PropertyDraftTour[]> {
    return this.whenRestored(() => {
      const serverId = this.serverId(id);
      return (serverId === LOCAL_DRAFT_ID ? of([]) : super.getTours(serverId)).pipe(map((saved) => {
        let tours = [...saved];
        for (const change of this.drafts.get(id)?.media ?? []) {
          if (change.kind === 'tour') tours.push({
            id: change.id, url: this.preview(change.file), ordre: tours.length,
            libelle: change.label, texteAlternatif: change.label,
          });
          else if (change.kind === 'deleteTour') tours = tours.filter((tour) => tour.id !== change.id);
        }
        return tours;
      }));
    });
  }

  override getAdditionalDocuments(id: number): Observable<PropertyDraftDocument[]> {
    return this.whenRestored(() => {
      const serverId = this.serverId(id);
      return (serverId === LOCAL_DRAFT_ID ? of([]) : super.getAdditionalDocuments(serverId)).pipe(
        map((saved) => {
          let documents = [...saved];
          for (const change of this.drafts.get(id)?.media ?? []) {
            if (change.kind === 'document') documents.push({
              id: change.id,
              nom: change.file.name,
              chemin: change.file.name,
              typeMime: change.file.type,
              tailleOctets: change.file.size,
              ordre: documents.length,
            });
            else if (change.kind === 'deleteDocument') {
              documents = documents.filter((document) => document.id !== change.id);
            }
          }
          return documents.map((document, ordre) => ({ ...document, ordre }));
        }),
      );
    });
  }

  override getCompleteness(id: number) {
    return this.whenRestored(() => {
      const serverId = this.serverId(id);
      if (serverId !== LOCAL_DRAFT_ID && !this.hasChanges(id)) return super.getCompleteness(serverId);

      return forkJoin({ draft: this.getDraft(id), photos: this.getPhotos(id) }).pipe(map(({ draft, photos }) => {
        const user = this.session.user();
        const isOwner = draft.estProprietaire !== false;
        const email = isOwner ? (draft.annonceurEmail ?? user?.email) : draft.annonceurEmail;
        const stagedPhone = this.stagedPhone(id);
        const phone = isOwner ? (stagedPhone ?? draft.annonceurTelephone ?? user?.phoneNumber) : draft.annonceurTelephone;
        const validEmail = /^[^@\s]+@[^@\s]+$/.test(email?.trim() ?? '');
        const validPhone = PUBLICATION_PHONE_PATTERN.test(phone?.trim() ?? '');
        const pebMentionne = draft.consommationEnergie != null
          || Boolean(draft.numeroPeb?.trim())
          || Boolean(draft.cheminPeb?.trim())
          || draft.pebBienId != null;
        const checks: [string, boolean][] = [
          ['typeBien', draft.typeBienId > 0],
          ['typeTransaction', draft.typeTransactionId > 0],
          ['titre', Boolean(draft.titre?.trim())],
          ['description', (draft.description?.trim().length ?? 0) >= 20],
          ['adresse.rue', Boolean(draft.rue?.trim())],
          ['adresse.numero', Boolean(draft.numero?.trim())],
          ['adresse.codePostal', Boolean(draft.codePostal?.trim())],
          ['adresse.localite', Boolean(draft.localite?.trim())],
          ['prix', Number.isFinite(draft.prix) && (draft.prix ?? 0) >= 1],
          ['surface', Math.max(draft.surfaceHabitable ?? 0, draft.surfaceTerrain ?? 0) > 0],
          ['typeChauffage', !pebMentionne || Boolean(draft.typeChauffageId)],
          ['contact.moyen', validEmail || validPhone],
          ['contact.telephone', !isOwner || !stagedPhone || validPhone],
          ['photos', photos.length > 0],
        ];
        const champsManquants = checks.filter(([, valid]) => !valid).map(([field]) => field);
        return { estComplet: champsManquants.length === 0, champsManquants };
      }));
    });
  }

  override publish(id: number) { return super.publish(this.serverId(id)); }

  save(id: number, status?: PropertyDraftDetail['statutPublication']): Observable<number> {
    return this.whenRestored(() => {
      if (this.committing()) throw new Error('Enregistrement en cours');
      this.saveValidationState.set([]);
      this.committing.set(true);
      const preflight: Observable<PropertyDraftCompleteness | null> =
        status === 'Publiee' ? this.getCompleteness(id) : of(null);
      return preflight.pipe(
        switchMap((readiness) => {
          if (readiness && !readiness.estComplet) {
            this.saveValidationState.set(readiness.champsManquants);
            throw new PublicationReadinessError(readiness.champsManquants);
          }
          return this.persist(id);
        }),
        finalize(() => this.committing.set(false)),
      );
    });
  }

  private persist(id: number): Observable<number> {
    const local = this.drafts.get(id);
    if (!local) return of(this.serverId(id));
    const fields = local.fields;
    const serverId = this.serverId(id);
    if (serverId === LOCAL_DRAFT_ID && !fields) throw new Error('Type de bien obligatoire');
    return (serverId === LOCAL_DRAFT_ID
      ? super.createDraft({ typeBienId: fields!.typeBienId, typeTransactionId: fields!.typeTransactionId }).pipe(
          map((created) => created.id),
          tap((createdId) => { local.serverId = createdId; this.changed(id); }),
        )
      : of(serverId)
    ).pipe(
      switchMap((target) => this.saveFields(id, target, local).pipe(
        switchMap(() => from([...local.media]).pipe(
          concatMap((change) => this.saveMedia(target, local, change).pipe(tap(() => {
            local.media = local.media.filter((item) => item !== change);
            this.changed(id);
          }))),
          ignoreElements(),
          endWith(target),
        )),
        switchMap(() => this.savePhone(id, local).pipe(map(() => target))),
      )),
    );
  }

  serverId(id: number): number { return this.drafts.get(id)?.serverId ?? id; }

  hasChanges(id: number): boolean {
    const local = this.drafts.get(id);
    return Boolean(local && (local.fields || local.address || local.media.length || local.phoneNumber !== undefined));
  }

  discard(id: number): void {
    const local = this.drafts.get(id);
    for (const change of local?.media ?? []) {
      if ('file' in change) this.releasePreview(change.file);
    }
    this.drafts.delete(id);
    this.baseAddresses.delete(id);
    this.changed(id);
  }

  private saveFields(id: number, target: number, local: LocalDraft): Observable<unknown> {
    const fields = local.fields;
    const address = local.address;
    return (fields ? super.getDraft(target).pipe(switchMap((draft) => {
      const {
        id: _id,
        statutPublication: _status,
        cheminPeb: _peb,
        identifiantAdresseBest: _address,
        region: _region,
        annonceurNom: _annonceurNom,
        annonceurEmail: _annonceurEmail,
        annonceurTelephone: _annonceurTelephone,
        estProprietaire: _estProprietaire,
        ...saved
      } = draft;
      return super.updateDraft(target, { ...saved, ...fields });
    }), tap(() => {
      if (local.fields === fields) local.fields = undefined;
      this.changed(id);
    })) : of(void 0)).pipe(
      switchMap(() => address && local.address === address
        ? super.enregistrerAdresse(target, address.id, address.language).pipe(
            tap(() => {
              if (local.address === address) local.address = undefined;
              this.changed(id);
            }),
          )
        : of(null)),
    );
  }

  private savePhone(id: number, local: LocalDraft): Observable<unknown> {
    const phoneNumber = local.phoneNumber;
    if (phoneNumber === undefined) return of(null);
    const user = this.session.user();
    if (!user) throw new Error('Session indisponible');
    return this.authApi.updateProfile({
      givenName: user.givenName?.trim() ?? '',
      name: user.name?.trim() ?? '',
      email: user.email,
      phoneNumber: phoneNumber || null,
    }).pipe(tap((updated) => {
      this.session.updateCurrentUser(updated);
      if (local.phoneNumber === phoneNumber) local.phoneNumber = undefined;
      this.changed(id);
    }));
  }

  private saveMedia(id: number, local: LocalDraft, change: MediaChange): Observable<unknown> {
    const mediaId = (id: number) => local.mediaIds[id] ?? id;
    switch (change.kind) {
      case 'photo': return super.uploadPhoto(id, change.file, change.label).pipe(tap((photo) => { local.mediaIds[change.id] = photo.id; }));
      case 'tour': return super.uploadTour(id, change.file, change.label, change.label).pipe(tap((tour) => { local.mediaIds[change.id] = tour.id; }));
      case 'ai': return super.acceptPhotoEdit(id, mediaId(change.sourceId), change.editId,
        change.sourceId < 0 ? change.file : undefined,
      ).pipe(tap((photo) => { local.mediaIds[change.id] = photo.id; }));
      case 'peb': return super.uploadPeb(id, change.file);
      case 'document': return super.uploadAdditionalDocument(id, change.file).pipe(
        tap((document) => { local.mediaIds[change.id] = document.id; }),
      );
      case 'deletePhoto': return super.deletePhoto(id, mediaId(change.id));
      case 'renamePhoto': return super.renamePhoto(id, mediaId(change.id), change.label);
      case 'deleteTour': return super.deleteTour(id, mediaId(change.id));
      case 'deleteDocument': return super.deleteAdditionalDocument(id, mediaId(change.id));
      case 'main': return super.setMainPhoto(id, mediaId(change.id));
      case 'order': return super.reorderPhotos(id, change.ids.map(mediaId));
    }
  }

  private entry(id: number): LocalDraft {
    let local = this.drafts.get(id);
    if (!local) {
      local = { media: [], mediaIds: {} };
      this.drafts.set(id, local);
    }
    return local;
  }

  private queue(id: number, change: MediaChange): void {
    this.entry(id).media.push(change);
    this.changed(id);
  }

  private stageMedia(id: number, change: MediaChange): Observable<void> {
    return defer(() => { this.queue(id, change); return of(void 0); });
  }

  private preview(file: File): string {
    const existing = this.previews.get(file);
    if (existing) return existing;
    const url = URL.createObjectURL(file);
    this.previews.set(file, url);
    return url;
  }

  private releasePreview(file: File): void {
    const url = this.previews.get(file);
    if (url) URL.revokeObjectURL(url);
    this.previews.delete(file);
  }

  private whenRestored<T>(action: () => Observable<T>): Observable<T> {
    return defer(() => {
      const owner = this.session.user()?.id ?? '';
      if (this.owner !== owner) {
        this.owner = owner;
        this.drafts.clear();
        this.baseAddresses.clear();
        for (const file of this.previews.keys()) this.releasePreview(file);
        this.pending.set(false);
        this.restored = this.restore().catch(() => undefined);
      }
      return from(this.restored).pipe(switchMap(action));
    });
  }

  private changed(id: number): void {
    if (this.saveValidationFields().length) this.saveValidationState.set([]);
    this.pending.set([...this.drafts.keys()].some((key) => this.hasChanges(key)));
    const snapshot = structuredClone(this.drafts.get(id));
    const key = [this.tabKey, this.owner, id];
    void this.database.then((db) => {
      if (db) {
        const store = db.transaction('drafts', 'readwrite').objectStore('drafts');
        if (snapshot) store.put(snapshot, key);
        else store.delete(key);
      }
    }).catch(() => undefined);
  }

  private getTabKey(): string {
    const key = Array.from(globalThis.crypto.getRandomValues(new Uint32Array(4))).join('-');
    try {
      const storage = this.document.defaultView?.sessionStorage;
      const existing = storage?.getItem('publication-tab');
      if (existing) return existing;
      storage?.setItem('publication-tab', key);
    } catch {
      return key;
    }
    return key;
  }

  private openDatabase(): Promise<IDBDatabase | null> {
    return new Promise((resolve) => {
      const factory = this.document.defaultView?.indexedDB;
      if (!factory) { resolve(null); return; }
      const request = factory.open('immosphere-publication', 1);
      request.onupgradeneeded = () => request.result.createObjectStore('drafts');
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => resolve(null);
    });
  }

  private async restore(): Promise<void> {
    const owner = this.owner;
    const db = await this.database;
    if (!db) return;
    await new Promise<void>((resolve) => {
      const cursor = db.transaction('drafts').objectStore('drafts').openCursor(
        IDBKeyRange.bound([this.tabKey, owner, Number.MIN_SAFE_INTEGER], [this.tabKey, owner, Number.MAX_SAFE_INTEGER]),
      );
      cursor.onerror = () => resolve();
      cursor.onsuccess = () => {
        const item = cursor.result;
        if (owner !== this.owner) { resolve(); return; }
        if (!item) { this.pending.set([...this.drafts.keys()].some((key) => this.hasChanges(key))); resolve(); return; }
        const draft = item.value as LocalDraft;
        const [, , id] = item.key as [string, string, number];
        this.drafts.set(id, draft);
        for (const change of draft.media) if ('id' in change) this.nextMediaId = Math.min(this.nextMediaId, change.id - 1);
        item.continue();
      };
    });
  }
}
