import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';

import { AdminModerationApiService } from '../../data-access/admin-moderation-api.service';
import type { AdminUsersPage } from '../../models/admin-moderation.model';
import { AdminUsersPageComponent } from './admin-users-page.component';

const USERS_PAGE: AdminUsersPage = {
  items: [
    {
      id: 2,
      prenom: 'Lucas',
      nom: 'Martin',
      email: 'lucas@example.test',
      typeCompte: 'client',
      estVerifie: false,
      statutCompte: 'actif',
      dateFinSuspensionUtc: null,
      nombreSignalementsEnAttente: 2,
      nombreSignalementsTotal: 2,
      priorite: 'haute',
      dateInscriptionUtc: '2026-09-12T08:00:00Z',
    },
    {
      id: 3,
      prenom: 'Thomas',
      nom: 'Bernard',
      email: 'thomas@example.test',
      typeCompte: 'proprietaire',
      estVerifie: false,
      statutCompte: 'suspendu_temporairement',
      dateFinSuspensionUtc: '2026-12-20T08:00:00Z',
      nombreSignalementsEnAttente: 0,
      nombreSignalementsTotal: 1,
      priorite: 'normale',
      dateInscriptionUtc: '2026-07-29T08:00:00Z',
    },
  ],
  totalCount: 2,
  page: 1,
  pageSize: 10,
  totalPages: 1,
  compteurs: { total: 2, actifs: 1, suspendus: 1, signalesEnAttente: 1 },
};

describe('AdminUsersPageComponent', () => {
  let fixture: ComponentFixture<AdminUsersPageComponent>;
  let api: { getUsers: ReturnType<typeof vi.fn>; getUserDetail: ReturnType<typeof vi.fn> };

  const root = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    api = {
      getUsers: vi.fn(() => of(USERS_PAGE)),
      getUserDetail: vi.fn(() => of()),
    };

    await TestBed.configureTestingModule({
      imports: [AdminUsersPageComponent],
      providers: [
        provideTranslateService(),
        { provide: AdminModerationApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminUsersPageComponent);
    fixture.detectChanges();
  });

  it('charge et affiche les utilisateurs avec les filtres statut et réinitialisation', () => {
    expect(api.getUsers).toHaveBeenCalledTimes(1);
    expect(root().querySelectorAll('tbody tr').length).toBe(2);

    fixture.componentInstance.setStatusFilter('suspendus');
    fixture.detectChanges();
    expect(api.getUsers).toHaveBeenLastCalledWith(
      expect.objectContaining({ statut: 'suspendus', page: 1 }),
    );

    fixture.componentInstance.resetFilters();
    fixture.detectChanges();
    expect(api.getUsers).toHaveBeenLastCalledWith(
      expect.objectContaining({ statut: 'tous', signalements: 'tous', typeCompte: 'tous' }),
    );
  });
});
