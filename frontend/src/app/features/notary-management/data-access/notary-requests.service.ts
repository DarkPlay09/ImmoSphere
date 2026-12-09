import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { environment } from '../../../../../environments/environments';
import { resolveApiImageUrl } from '../../../shared/properties/mappers/property-search.mapper';
import { catchError, map, of, startWith } from 'rxjs';
import type { Observable } from 'rxjs';
import type { NotaryRequestDetail, NotaryRequestDetailState } from '../models/notary-request-detail.model';
import type { NotaryRequestDecisionCommand, NotaryRequestDecisionState } from '../models/notary-request-decision.model';
import type { NotaryRequests, NotaryRequestsState } from '../models/notary-requests.model';

@Injectable()
export class NotaryRequestsService {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private readonly url = `${environment.apiUrl}/api/notaries/association-requests`;
  private readonly decision = signal<NotaryRequestDecisionState>({ status: 'idle' });
  private operationId = 0;
  readonly decisionState = this.decision.asReadonly();
  readonly decisionBusy = computed(() => this.decisionState().status === 'submitting');
  private readonly requestsState = signal<NotaryRequestsState>({ status: 'unavailable' });

  readonly state = this.requestsState.asReadonly();
  readonly data = computed(() => {
    const state = this.state();
    return state.status === 'loaded' ? state.data : null;
  });
  readonly pendingCount = computed(() => this.data()?.counts.pending ?? null);

  load(): void {
    if (this.state().status === 'loading' || this.decisionBusy()) {
      return;
    }

    this.requestsState.set({ status: 'loading' });
    this.http.get<NotaryRequests>(this.url, {
      withCredentials: true,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (data) => this.setRequests(data),
      error: () => this.requestsState.set({
        status: 'error',
        errorKey: 'notaryManagement.requests.errorTitle',
      }),
    });
  }

  private setRequests(data: NotaryRequests): void {
    this.requestsState.set({
      status: 'loaded',
      data: {
        ...data,
        requests: data.requests.map((request) => ({
          ...request,
          client: { ...request.client, avatarUrl: resolveApiImageUrl(request.client.avatarUrl) },
          property: { ...request.property, imageUrl: resolveApiImageUrl(request.property.imageUrl) },
        })),
      },
    });
  }

  getDetail(requestId: string | null): Observable<NotaryRequestDetailState> {
    if (!requestId) {
      return of({ status: 'unavailable' });
    }

    return this.http.get<NotaryRequestDetail>(`${this.url}/${encodeURIComponent(requestId)}`, {
      withCredentials: true,
    }).pipe(
      map((detail): NotaryRequestDetailState => ({
        status: 'loaded',
        detail: {
          ...detail,
          client: { ...detail.client, avatarUrl: resolveApiImageUrl(detail.client.avatarUrl) },
          property: {
            ...detail.property,
            imageUrl: resolveApiImageUrl(detail.property.imageUrl),
            agency: detail.property.agency ? {
              ...detail.property.agency,
              logoUrl: resolveApiImageUrl(detail.property.agency.logoUrl),
            } : null,
          },
        },
      })),
      startWith({ status: 'loading', requestId } as NotaryRequestDetailState),
      catchError(() => of<NotaryRequestDetailState>({
        status: 'error', requestId, errorKey: 'notaryManagement.requests.drawer.errorDescription',
      })),
    );
  }

  nextOperationId(): number {
    return ++this.operationId;
  }

  submitDecision(command: NotaryRequestDecisionCommand): void {
    if (this.decisionBusy() || this.state().status !== 'loaded') {
      return;
    }

    const { requestId, action, operationId } = command;
    this.decision.set({ status: 'submitting', operationId });
    this.http.put<NotaryRequests>(`${this.url}/${encodeURIComponent(requestId)}/status`, { action }, {
      withCredentials: true,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (data) => {
        this.setRequests(data);
        this.decision.set({ status: 'succeeded', operationId });
      },
      error: (error: HttpErrorResponse) => {
        this.decision.set({
          status: 'error', operationId,
          errorKey: error.status === 409
            ? 'notaryManagement.requests.decision.conflictDescription'
            : 'notaryManagement.requests.decision.errorDescription',
        });
        // La demande a pu être traitée depuis un autre onglet.
        this.load();
      },
    });
  }
}
