import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Observable, Subscription, finalize } from 'rxjs';

import { AchatAvis, PublierAvisRequest } from '../models/achat-avis.model';
import { errorKey, groupAchats, isUnauthorized } from '../utils/mes-avis.utils';
import { MesAvisService } from './mes-avis.service';

export type MesAvisStatus = 'loading' | 'ready' | 'error' | 'unauthenticated';

/** Message annoncé aux lecteurs d'écran après une publication ou une suppression. */
export interface MesAvisAnnouncement {
  key: string;
  params: Record<string, string>;
}

/**
 * État de la page « Mes avis » (UC13) : les achats, les envois en cours et leurs erreurs.
 * Après chaque publication ou suppression, la liste est rechargée depuis l'API (« la page est actualisée »).
 * À fournir au niveau de la page (`providers`) : les requêtes sont abandonnées quand elle est détruite.
 */
@Injectable()
export class MesAvisStore {
  private readonly service = inject(MesAvisService);
  private readonly subscriptions = new Subscription();

  readonly status = signal<MesAvisStatus>('loading');
  readonly achats = signal<AchatAvis[]>([]);
  readonly groupes = computed(() => groupAchats(this.achats()));

  /** Ventes dont une publication ou une suppression est en cours : leur bouton est inactif. */
  readonly pendingVenteIds = signal<ReadonlySet<number>>(new Set());

  /** Clé de traduction de la dernière erreur d'envoi, par vente. */
  readonly actionErrors = signal<ReadonlyMap<number, string>>(new Map());

  readonly announcement = signal<MesAvisAnnouncement | null>(null);

  constructor() {
    inject(DestroyRef).onDestroy(() => this.subscriptions.unsubscribe());
  }

  /** Premier chargement, et « Réessayer » après un échec. */
  load(): void {
    this.status.set('loading');
    this.refresh();
  }

  isPending(venteId: number): boolean {
    return this.pendingVenteIds().has(venteId);
  }

  publier(achat: AchatAvis, request: PublierAvisRequest, onSuccess: () => void): void {
    this.send(achat, this.service.publier(achat.venteId, request), 'mesAvis.announce.published', onSuccess);
  }

  supprimer(achat: AchatAvis, onSuccess: () => void): void {
    this.send(achat, this.service.supprimer(achat.venteId), 'mesAvis.announce.deleted', onSuccess);
  }

  /** Recharge la liste sans repasser par l'état de chargement : la page reste affichée. */
  private refresh(): void {
    this.subscriptions.add(
      this.service.getMesAchats().subscribe({
        next: (achats) => {
          this.achats.set(achats);
          this.status.set('ready');
        },
        error: (error: unknown) => this.status.set(isUnauthorized(error) ? 'unauthenticated' : 'error'),
      }),
    );
  }

  /** Un seul envoi à la fois par vente : un double clic n'envoie pas de seconde requête. */
  private send(achat: AchatAvis, request: Observable<unknown>, announceKey: string, onSuccess: () => void): void {
    const venteId = achat.venteId;
    if (this.isPending(venteId)) {
      return;
    }

    this.setPending(venteId, true);
    this.setError(venteId, null);
    this.announcement.set(null);

    this.subscriptions.add(
      request.pipe(finalize(() => this.setPending(venteId, false))).subscribe({
        next: () => {
          this.announcement.set({ key: announceKey, params: { title: achat.bien.title } });
          this.refresh();
          onSuccess();
        },
        error: (error: unknown) => this.setError(venteId, errorKey(error)),
      }),
    );
  }

  private setPending(venteId: number, pending: boolean): void {
    this.pendingVenteIds.update((ids) => {
      const next = new Set(ids);
      if (pending) {
        next.add(venteId);
      } else {
        next.delete(venteId);
      }
      return next;
    });
  }

  private setError(venteId: number, key: string | null): void {
    this.actionErrors.update((errors) => {
      const next = new Map(errors);
      if (key === null) {
        next.delete(venteId);
      } else {
        next.set(venteId, key);
      }
      return next;
    });
  }
}
