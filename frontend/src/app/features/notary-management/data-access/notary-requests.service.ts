import { HttpClient } from '@angular/common/http';
import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { environment } from '../../../../../environments/environments';
import { resolveApiImageUrl } from '../../../shared/properties/mappers/property-search.mapper';
import type { NotaryRequests, NotaryRequestsState } from '../models/notary-requests.model';

@Injectable()
export class NotaryRequestsService {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private readonly requestsState = signal<NotaryRequestsState>({ status: 'unavailable' });

  readonly state = this.requestsState.asReadonly();
  readonly data = computed(() => {
    const state = this.state();
    return state.status === 'loaded' ? state.data : null;
  });
  readonly pendingCount = computed(() => this.data()?.counts.pending ?? null);

  load(): void {
    if (this.state().status === 'loading') {
      return;
    }

    this.requestsState.set({ status: 'loading' });
    this.http.get<NotaryRequests>(`${environment.apiUrl}/api/notaries/association-requests`, {
      withCredentials: true,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (data) => this.requestsState.set({
        status: 'loaded',
        data: {
          ...data,
          requests: data.requests.map((request) => ({
            ...request,
            client: { ...request.client, avatarUrl: resolveApiImageUrl(request.client.avatarUrl) },
            property: { ...request.property, imageUrl: resolveApiImageUrl(request.property.imageUrl) },
          })),
        },
      }),
      error: () => this.requestsState.set({
        status: 'error',
        errorKey: 'notaryManagement.requests.errorTitle',
      }),
    });
  }
}
