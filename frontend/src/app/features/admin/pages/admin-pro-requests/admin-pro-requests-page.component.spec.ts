import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import type { ProRequestsPage } from '../../models/admin-content.model';
import { AdminProRequestsPageComponent } from './admin-pro-requests-page.component';

const PAGE: ProRequestsPage = {
  elements: [
    {
      type: 'agence',
      reference: '12',
      demandeurPrenom: 'Antoine',
      demandeurNom: 'Laurent',
      entiteNom: 'Agence Les Jardins',
      localite: 'Liège',
      codePostal: '4000',
      dateDemandeUtc: '2026-10-18T08:42:00Z',
      statut: 'en_attente',
    },
  ],
  total: 1,
  page: 1,
  taillePage: 10,
  totalPages: 1,
  compteurs: { enAttente: 1, acceptees: 2, refusees: 1 },
};

describe('AdminProRequestsPageComponent', () => {
  let fixture: ComponentFixture<AdminProRequestsPageComponent>;
  let api: { getProRequests: ReturnType<typeof vi.fn>; getCounters: ReturnType<typeof vi.fn> };
  let countersStore: { refresh: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = {
      getProRequests: vi.fn(() => of(PAGE)),
      getCounters: vi.fn(() => of({ demandesPro: 1, utilisateursSignales: 0, annoncesSignalees: 0, avisSignales: 0 })),
    };
    countersStore = { refresh: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AdminProRequestsPageComponent],
      providers: [
        provideTranslateService(),
        { provide: AdminContentApiService, useValue: api },
        { provide: AdminCountersStore, useValue: countersStore },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminProRequestsPageComponent);
    fixture.detectChanges();
  });

  it('charge les demandes en attente, change d’onglet et rafraîchit après une décision', () => {
    expect(api.getProRequests).toHaveBeenCalledWith(expect.objectContaining({ statut: 'en_attente', page: 1 }));
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr').length).toBe(1);

    fixture.componentInstance.setTab('acceptees');
    fixture.detectChanges();
    expect(api.getProRequests).toHaveBeenLastCalledWith(expect.objectContaining({ statut: 'acceptees', page: 1 }));

    fixture.componentInstance.onDecided('acceptee');
    fixture.detectChanges();
    expect(fixture.componentInstance.noticeKey()).toBe('admin.proRequests.notices.accepted');
    expect(countersStore.refresh).toHaveBeenCalledTimes(1);
  });
});
