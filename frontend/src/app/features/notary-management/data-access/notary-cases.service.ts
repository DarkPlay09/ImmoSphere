import { HttpClient, HttpParams } from '@angular/common/http';
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith } from 'rxjs';
import type { Observable } from 'rxjs';
import { environment } from '../../../../../environments/environments';
import { resolveApiImageUrl } from '../../../shared/properties/mappers/property-search.mapper';
import type { NotaryClients, NotaryClientsState } from '../models/notary-clients.model';
import type { NotaryClientDetail, NotaryClientDetailState } from '../models/notary-client-detail.model';
import type { NotaryCases, NotaryCasesState } from '../models/notary-cases.model';
import type { NotaryCaseDetail, NotaryCaseDetailState } from '../models/notary-case-detail.model';

@Injectable()
export class NotaryCasesService {
  private readonly http = inject(HttpClient);
  private readonly destroyRef = inject(DestroyRef);
  private readonly url = `${environment.apiUrl}/api/notaries`;
  readonly downloadPending = signal(false);
  readonly downloadError = signal(false);

  getClients(): Observable<NotaryClientsState> {
    return this.http.get<NotaryClients>(`${this.url}/clients`, { withCredentials: true }).pipe(
      map((data): NotaryClientsState => ({ status: 'loaded', data: {
        ...data, clients: data.clients.map(client => ({ ...client, avatarUrl: resolveApiImageUrl(client.avatarUrl) })),
      } })),
      startWith({ status: 'loading' } as NotaryClientsState),
      catchError(() => of<NotaryClientsState>({ status: 'error', errorKey: 'notaryManagement.clients.errorTitle' })),
    );
  }

  getClient(clientId: string | null): Observable<NotaryClientDetailState> {
    if (!clientId) return of({ status: 'unavailable' });
    return this.http.get<NotaryClientDetail>(`${this.url}/clients/${encodeURIComponent(clientId)}`, { withCredentials: true }).pipe(
      map((data): NotaryClientDetailState => ({ status: 'loaded', data: {
        ...data, avatarUrl: resolveApiImageUrl(data.avatarUrl),
        cases: data.cases.map(item => ({ ...item,
          client: { ...item.client, avatarUrl: resolveApiImageUrl(item.client.avatarUrl) },
          property: { ...item.property, imageUrl: resolveApiImageUrl(item.property.imageUrl),
            agency: item.property.agency ? { ...item.property.agency, logoUrl: resolveApiImageUrl(item.property.agency.logoUrl) } : null },
        })),
      } })),
      startWith({ status: 'loading', clientId } as NotaryClientDetailState),
      catchError(() => of<NotaryClientDetailState>({ status: 'error', clientId, errorKey: 'notaryManagement.clients.detail.errorTitle' })),
    );
  }

  getCases(): Observable<NotaryCasesState> {
    return this.http.get<NotaryCases>(`${this.url}/cases`, { withCredentials: true }).pipe(
      map((data): NotaryCasesState => ({ status: 'loaded', data: { ...data,
        cases: data.cases.map(item => ({ ...item, client: { ...item.client, avatarUrl: resolveApiImageUrl(item.client.avatarUrl) } })),
      } })),
      startWith({ status: 'loading' } as NotaryCasesState),
      catchError(() => of<NotaryCasesState>({ status: 'error', errorKey: 'notaryManagement.cases.errorTitle' })),
    );
  }

  getCase(caseId: string | null): Observable<NotaryCaseDetailState> {
    if (!caseId) return of({ status: 'unavailable' });
    return this.http.get<NotaryCaseDetail>(`${this.url}/cases/${encodeURIComponent(caseId)}`, { withCredentials: true }).pipe(
      map((data): NotaryCaseDetailState => ({ status: 'loaded', data: {
        ...data,
        client: { ...data.client, avatarUrl: resolveApiImageUrl(data.client.avatarUrl) },
        property: { ...data.property, imageUrl: resolveApiImageUrl(data.property.imageUrl) },
        information: data.information ? { ...data.information,
          property: data.information.property ? { ...data.information.property,
            secondaryImageUrl: resolveApiImageUrl(data.information.property.secondaryImageUrl) } : null,
          legal: data.information.legal ? { ...data.information.legal,
            actingNotary: data.information.legal.actingNotary ? { ...data.information.legal.actingNotary,
              avatarUrl: resolveApiImageUrl(data.information.legal.actingNotary.avatarUrl) } : null } : null,
        } : null,
        parties: data.parties ? {
          client: data.parties.client ? { ...data.parties.client, avatarUrl: resolveApiImageUrl(data.parties.client.avatarUrl) } : null,
          owner: data.parties.owner ? { ...data.parties.owner, avatarUrl: resolveApiImageUrl(data.parties.owner.avatarUrl) } : null,
          agency: data.parties.agency ? { ...data.parties.agency, avatarUrl: resolveApiImageUrl(data.parties.agency.avatarUrl) } : null,
        } : null,
      } })),
      startWith({ status: 'loading', caseId } as NotaryCaseDetailState),
      catchError(() => of<NotaryCaseDetailState>({ status: 'error', caseId, errorKey: 'notaryManagement.cases.detail.errorTitle' })),
    );
  }

  sendDocuments(caseId: string, documentIds: readonly string[], recipients: readonly string[],
                subject: string, message: string): Observable<void> {
    return this.http.post<void>(`${this.url}/cases/${encodeURIComponent(caseId)}/documents/email`, {
      documentIds, recipients, subject, message,
    }, { withCredentials: true });
  }

  download(caseId: string, documentIds: readonly string[], archive = false): void {
    if (this.downloadPending() || documentIds.length === 0) return;
    this.downloadPending.set(true);
    this.downloadError.set(false);
    let params = new HttpParams().set('archive', archive);
    for (const id of documentIds) params = params.append('documentIds', id);
    this.http.get(`${this.url}/cases/${encodeURIComponent(caseId)}/documents/download`, {
      withCredentials: true, params, responseType: 'blob',
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = archive || documentIds.length > 1 ? `dossier-${caseId}.zip` : 'Certificat PEB.pdf';
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
        this.downloadPending.set(false);
      },
      error: () => { this.downloadPending.set(false); this.downloadError.set(true); },
    });
  }
}
