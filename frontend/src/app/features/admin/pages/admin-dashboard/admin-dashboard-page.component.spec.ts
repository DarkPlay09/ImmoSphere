import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import { AdminCountersStore } from '../../data-access/admin-counters.store';
import type { AdminDashboard } from '../../models/admin-content.model';
import { AdminDashboardPageComponent, totalReports } from './admin-dashboard-page.component';

const DASHBOARD: AdminDashboard = {
  compteurs: { demandesPro: 3, utilisateursSignales: 2, annoncesSignalees: 4, avisSignales: 1 },
  demandesRecentes: [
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
  signalementsRecents: [
    {
      type: 'annonce',
      cibleId: 100,
      titre: 'Maison Liège',
      motif: 'MISLEADING_CONTENT',
      commentaire: 'Photos fausses',
      dateSignalementUtc: '2026-10-19T14:15:00Z',
      nombreSignalements: 2,
      priorite: 'haute',
    },
  ],
};

describe('AdminDashboardPageComponent', () => {
  let fixture: ComponentFixture<AdminDashboardPageComponent>;
  let api: { getDashboard: ReturnType<typeof vi.fn>; getCounters: ReturnType<typeof vi.fn> };
  let countersStore: { set: ReturnType<typeof vi.fn>; refresh: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    api = {
      getDashboard: vi.fn(() => of(DASHBOARD)),
      getCounters: vi.fn(() => of(DASHBOARD.compteurs)),
    };
    countersStore = { set: vi.fn(), refresh: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [AdminDashboardPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AdminContentApiService, useValue: api },
        { provide: AdminCountersStore, useValue: countersStore },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminDashboardPageComponent);
    fixture.detectChanges();
  });

  it('affiche les compteurs, synchronise le store des badges et calcule le total des signalements', () => {
    expect(totalReports(DASHBOARD.compteurs)).toBe(7);
    expect(countersStore.set).toHaveBeenCalledWith(DASHBOARD.compteurs);
    expect(fixture.componentInstance.counterValue('demandesPro')).toBe(3);
    expect(fixture.componentInstance.reportsTotal()).toBe(7);
    expect((fixture.nativeElement as HTMLElement).querySelectorAll('.admin-dashboard__metric-card').length).toBe(4);
  });
});
