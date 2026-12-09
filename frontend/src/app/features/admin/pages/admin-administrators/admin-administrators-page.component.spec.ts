import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AdminApiService } from '../../data-access/admin-api.service';
import type { AdminAccountsPage } from '../../models/admin.model';
import { AdminAdministratorsPageComponent } from './admin-administrators-page.component';

const PAGE: AdminAccountsPage = {
  items: [
    {
      id: 1,
      prenom: 'Camille',
      nom: 'Moreau',
      email: 'camille@example.test',
      dateAttribution: '2026-09-10T08:00:00Z',
      statut: 'active',
      estUtilisateurCourant: true,
    },
    {
      id: 2,
      prenom: 'Thomas',
      nom: 'Lambert',
      email: 'thomas@example.test',
      dateAttribution: '2026-09-15T08:00:00Z',
      statut: 'active',
      estUtilisateurCourant: false,
    },
  ],
  totalCount: 2,
  page: 1,
  pageSize: 20,
  totalPages: 1,
};

describe('AdminAdministratorsPageComponent', () => {
  let fixture: ComponentFixture<AdminAdministratorsPageComponent>;
  let api: {
    getAdministrators: ReturnType<typeof vi.fn>;
    revokeAdministrator: ReturnType<typeof vi.fn>;
  };

  const root = (): HTMLElement => fixture.nativeElement as HTMLElement;

  beforeEach(async () => {
    api = {
      getAdministrators: vi.fn(() => of(PAGE)),
      revokeAdministrator: vi.fn(() => of(void 0)),
    };

    await TestBed.configureTestingModule({
      imports: [AdminAdministratorsPageComponent],
      providers: [
        provideRouter([]),
        provideTranslateService(),
        { provide: AdminApiService, useValue: api },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AdminAdministratorsPageComponent);
    fixture.detectChanges();
  });

  it('affiche la liste avec badge Vous + Voir pour soi et Retirer les droits pour les autres', () => {
    expect(api.getAdministrators).toHaveBeenCalledWith({ query: '', page: 1, pageSize: 20 });
    expect(root().querySelectorAll('tbody tr').length).toBe(2);
    expect(root().querySelectorAll('.admin-list__you-badge').length).toBe(1);
    expect(root().querySelectorAll('.admin-list__view-btn').length).toBe(1);
    expect(root().querySelectorAll('.admin-list__revoke-btn').length).toBe(1);
  });

  it('demande confirmation avant de retirer les droits puis recharge la liste', () => {
    const revokeBtn = root().querySelector<HTMLButtonElement>('.admin-list__revoke-btn')!;
    revokeBtn.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.adminToRevoke()?.id).toBe(2);
    expect(api.revokeAdministrator).not.toHaveBeenCalled();

    fixture.componentInstance.confirmRevoke();
    fixture.detectChanges();

    expect(api.revokeAdministrator).toHaveBeenCalledWith(2);
    expect(fixture.componentInstance.adminToRevoke()).toBeNull();
    expect(api.getAdministrators).toHaveBeenCalledTimes(2);
  });

  it('affiche le message dédié si la suppression du dernier administrateur est refusée (409)', () => {
    api.revokeAdministrator.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { code: 'LAST_ADMIN_CANNOT_BE_REMOVED', message: '' },
          }),
      ),
    );

    fixture.componentInstance.askRevoke(PAGE.items[1]);
    fixture.componentInstance.confirmRevoke();
    fixture.detectChanges();

    expect(fixture.componentInstance.revokeErrorKey()).toBe(
      'admin.administrators.revokeDialog.errors.lastAdmin',
    );
  });
});
