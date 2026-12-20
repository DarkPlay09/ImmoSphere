import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { of, throwError } from 'rxjs';

import { AgencyRefuseAppointmentDialogComponent } from '../../components/agency-refuse-appointment-dialog/agency-refuse-appointment-dialog.component';
import { AgencyAppointmentsService } from '../../data-access/agency-appointments.service';
import { AgencyMemberStore } from '../../data-access/agency-member.store';
import { AgencyTeamService } from '../../data-access/agency-team.service';
import {
  AgencyAppointmentItem,
  AgencyAppointmentsCounts,
  AgencyAppointmentsPage,
} from '../../models/agency-appointments.model';
import { AgencyMemberProfile } from '../../models/agency-member-profile.model';
import { AgencyAppointmentsPageComponent } from './agency-appointments-page.component';
import {
  APPOINTMENT_STATUS,
  appointmentStatusBadge,
  canTreatAppointment,
  cardPropertyLocation,
  drawerPropertyAddress,
} from './agency-appointments-view';

const FUTURE_ISO = new Date(Date.now() + 3 * 86_400_000).toISOString();
const PAST_ISO = new Date(Date.now() - 5 * 86_400_000).toISOString();

const OWN_PENDING: AgencyAppointmentItem = {
  id: 84,
  dateTimeUtc: FUTURE_ISO,
  durationMinutes: 30,
  status: APPOINTMENT_STATUS.pending,
  hasPendingModification: false,
  isOwnListing: true,
  property: {
    id: 10,
    title: 'Appartement lumineux avec grande terrasse',
    imageUrl: null,
    street: 'Quai de la Meuse',
    number: '48',
    postalCode: '4000',
    city: 'Liège',
    price: 285000,
    livingArea: 94,
    peb: 'B',
    transactionType: 'Vente',
  },
  client: {
    firstName: 'Loick',
    lastName: 'Carlier',
    phone: '+32 471 63 35 47',
    email: 'loick@example.test',
  },
  agent: {
    id: 8,
    firstName: 'Noah',
    lastName: 'Lambert',
    photoUrl: null,
  },
};

const COLLEAGUE_PENDING: AgencyAppointmentItem = {
  ...OWN_PENDING,
  id: 85,
  isOwnListing: false,
  property: {
    ...OWN_PENDING.property,
    id: 11,
    title: 'Maison familiale avec jardin',
    street: null,
    number: null,
    price: 385000,
  },
  client: {
    firstName: 'Marie',
    lastName: 'Delvaux',
    phone: '+32 498 12 44 80',
    email: 'marie@example.test',
  },
  agent: {
    id: 11,
    firstName: 'Claire',
    lastName: 'Renard',
    photoUrl: null,
  },
};

const CONFIRMED_UPCOMING: AgencyAppointmentItem = {
  ...OWN_PENDING,
  id: 90,
  status: APPOINTMENT_STATUS.confirmed,
  isOwnListing: false,
  property: {
    ...OWN_PENDING.property,
    id: 12,
    title: 'Penthouse vue Meuse',
    price: 490000,
  },
  client: {
    firstName: 'Marc',
    lastName: 'Dupont',
    phone: null,
    email: 'marc@example.test',
  },
  agent: {
    id: 11,
    firstName: 'Claire',
    lastName: 'Renard',
    photoUrl: null,
  },
};

const COUNTS: AgencyAppointmentsCounts = {
  pending: 2,
  upcoming: 1,
  past: 4,
  cancelled: 1,
  refused: 1,
  upcomingThisWeek: 1,
};

const PENDING_PAGE: AgencyAppointmentsPage = {
  items: [OWN_PENDING, COLLEAGUE_PENDING],
  total: 2,
  page: 1,
  pageSize: 50,
  counts: COUNTS,
  properties: [
    { id: 10, title: 'Appartement lumineux avec grande terrasse' },
    { id: 12, title: 'Penthouse vue Meuse' },
  ],
};

const UPCOMING_PAGE: AgencyAppointmentsPage = {
  items: [CONFIRMED_UPCOMING],
  total: 1,
  page: 1,
  pageSize: 10,
  counts: COUNTS,
  properties: PENDING_PAGE.properties,
};

const EMPTY_PAGE: AgencyAppointmentsPage = {
  items: [],
  total: 0,
  page: 1,
  pageSize: 10,
  counts: { pending: 0, upcoming: 0, past: 0, cancelled: 0, refused: 0, upcomingThisWeek: 0 },
  properties: [],
};

describe('AgencyAppointmentsPageComponent', () => {
  let harness: RouterTestingHarness;
  let api: {
    getAppointments: ReturnType<typeof vi.fn>;
    acceptAppointment: ReturnType<typeof vi.fn>;
    refuseAppointment: ReturnType<typeof vi.fn>;
  };

  const element = (): HTMLElement => harness.routeNativeElement as HTMLElement;
  const open = async (url = '/agency/appointments'): Promise<void> => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url, AgencyAppointmentsPageComponent);
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();
  };

  beforeEach(() => {
    api = {
      getAppointments: vi.fn((_filters, overrides) =>
        of(overrides?.tab === 'A_TRAITER' ? PENDING_PAGE : UPCOMING_PAGE),
      ),
      acceptAppointment: vi.fn(() => of(void 0)),
      refuseAppointment: vi.fn(() => of(void 0)),
    };
    const team = {
      getTeam: vi.fn(() =>
        of([
          { id: 8, firstName: 'Noah', lastName: 'Lambert', role: 'MANAGER', listingsCount: 4, photoUrl: null, isCurrentUser: true },
          { id: 11, firstName: 'Claire', lastName: 'Renard', role: 'AGENT', listingsCount: 2, photoUrl: null, isCurrentUser: false },
        ]),
      ),
    };

    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/appointments', component: AgencyAppointmentsPageComponent }]),
        { provide: AgencyAppointmentsService, useValue: api },
        { provide: AgencyTeamService, useValue: team },
      ],
    });
  });

  it('affiche les demandes prioritaires et les rendez-vous confirmés de l’agence avec leur agent', async () => {
    await open();

    const cards = element().querySelectorAll('app-agency-appointment-request-card');
    const rows = element().querySelectorAll('tbody tr');
    expect(cards.length).toBe(2);
    expect(rows.length).toBe(1);
    expect(cards[0].textContent).toContain('Loick Carlier');
    expect(cards[0].textContent).toContain('Noah Lambert');
    expect(cards[1].textContent).toContain('Marie Delvaux');
    expect(cards[1].textContent).toContain('Claire Renard');
    expect(rows[0].textContent).toContain('Penthouse vue Meuse');
    expect(rows[0].textContent).toContain('Claire Renard');
  });

  it('ouvre le tiroir de la demande indiquée par le tableau de bord (?demande=)', async () => {
    await open('/agency/appointments?demande=85');

    const drawer = element().querySelector('app-agency-appointment-drawer');
    expect(drawer?.textContent).toContain('Marie Delvaux');
  });

  it('n’ouvre aucun tiroir pour une demande absente des demandes à traiter', async () => {
    await open('/agency/appointments?demande=999');

    expect(element().querySelector('app-agency-appointment-drawer')).toBeNull();
  });

  it('n’affiche Confirmer et Refuser que pour les biens du gestionnaire et appelle l’API existante', async () => {
    await open();

    const cards = element().querySelectorAll('app-agency-appointment-request-card');
    const ownConfirm = cards[0].querySelector<HTMLButtonElement>('.request-card__btn--confirm')!;
    const colleagueConfirm = cards[1].querySelector<HTMLButtonElement>('.request-card__btn--confirm');

    expect(ownConfirm.getAttribute('aria-disabled')).toBeNull();
    expect(colleagueConfirm).toBeNull();
    expect(cards[1].querySelector('.request-card__readonly')).not.toBeNull();

    ownConfirm.click();
    harness.detectChanges();
    expect(api.acceptAppointment).toHaveBeenCalledWith(84);
  });

  // I1 : le refus, définitif, passe par une fenêtre de confirmation.
  describe('refus d’une demande', () => {
    const refuseDialog = (): AgencyRefuseAppointmentDialogComponent =>
      harness.fixture.debugElement.query(By.directive(AgencyRefuseAppointmentDialogComponent)).componentInstance;
    const clickOwnRefuse = (): void => {
      const card = element().querySelectorAll('app-agency-appointment-request-card')[0];
      card.querySelector<HTMLButtonElement>('.request-card__btn--refuse')!.click();
      harness.detectChanges();
    };

    it('demande une confirmation avant d’appeler l’API', async () => {
      await open();
      clickOwnRefuse();

      expect(api.refuseAppointment).not.toHaveBeenCalled();
      expect(refuseDialog().appointment()?.id).toBe(84);
      expect(refuseDialog().descriptionParams()).toEqual({ client: 'Loick Carlier', property: expect.any(String) });

      refuseDialog().confirm();
      harness.detectChanges();

      expect(api.refuseAppointment).toHaveBeenCalledWith(84);
      expect(refuseDialog().appointment()).toBeNull();
    });

    it('ne refuse rien quand le gestionnaire garde la demande', async () => {
      await open();
      clickOwnRefuse();

      refuseDialog().cancelled.emit();
      harness.detectChanges();

      expect(refuseDialog().appointment()).toBeNull();
      expect(api.refuseAppointment).not.toHaveBeenCalled();
    });

    it('n’affiche aucun bouton de refus pour la demande d’un collègue (lecture seule)', async () => {
      await open();
      const card = element().querySelectorAll('app-agency-appointment-request-card')[1];
      expect(card.querySelector('.request-card__btn--refuse')).toBeNull();
      expect(refuseDialog().appointment()).toBeNull();
    });
  });

  it('filtre par agent et bascule vers les autres onglets', async () => {
    await open();

    const agentSelect = element().querySelector<HTMLSelectElement>('#agency-appointments-agent')!;
    agentSelect.value = '11';
    agentSelect.dispatchEvent(new Event('change'));
    harness.detectChanges();
    await harness.fixture.whenStable();

    const lastCall = api.getAppointments.mock.calls.at(-1)!;
    expect(lastCall[0]).toEqual(expect.objectContaining({ agentId: 11, page: 1 }));

    const tabs = element().querySelectorAll<HTMLButtonElement>('.appointments-filters__tab');
    tabs[2].click(); // Passés
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(element().querySelectorAll('app-agency-appointment-request-card').length).toBe(0);
    expect(api.getAppointments.mock.calls.at(-1)![0]).toEqual(expect.objectContaining({ tab: 'PASSES' }));
  });

  it('ouvre le tiroir de détail en lecture seule (sans boutons d’action) pour un autre agent', async () => {
    await open();

    const cards = element().querySelectorAll('app-agency-appointment-request-card');
    cards[1].querySelector<HTMLButtonElement>('.request-card__detail-btn')!.click();
    harness.detectChanges();

    const drawer = element().querySelector('app-agency-appointment-drawer');
    expect(drawer).not.toBeNull();
    expect(drawer?.textContent).toContain('Marie Delvaux');
    expect(drawer?.querySelector('.appointment-drawer__btn--confirm')).toBeNull();
    expect(drawer?.querySelector('.appointment-drawer__btn--refuse')).toBeNull();
    expect(drawer?.querySelector('.appointment-drawer__consequences-notice')).not.toBeNull();
  });

  it('permet de basculer vers la vue calendrier des rendez-vous', async () => {
    await open();

    const viewButtons = element().querySelectorAll<HTMLButtonElement>('.agency-appointments__view-btn');
    viewButtons[1].click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(element().querySelector('app-agency-appointments-calendar')).not.toBeNull();
    expect(api.getAppointments.mock.calls.at(-1)![1]).toEqual(expect.objectContaining({ tab: null }));
  });

  it('affiche l’état vide quand l’agence n’a aucun rendez-vous, puis recharge après une erreur', async () => {
    api.getAppointments.mockReturnValue(of(EMPTY_PAGE));
    await open();

    expect(element().querySelector('table')).toBeNull();
    expect(element().textContent).toContain('agencyManagement.appointments.empty.title');

    api.getAppointments.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));
    const tabs = element().querySelectorAll<HTMLButtonElement>('.appointments-filters__tab');
    tabs[1].click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(element().textContent).toContain('agencyManagement.appointments.errors.load');

    api.getAppointments.mockReturnValue(of(UPCOMING_PAGE));
    element().querySelector<HTMLButtonElement>('.agency-appointments__retry')!.click();
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(element().querySelectorAll('tbody tr').length).toBe(1);
  });

  it('adapte le texte et n’appelle pas l’API équipe pour un agent simple', async () => {
    const team = { getTeam: vi.fn(() => of([])) };
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService(),
        provideRouter([{ path: 'agency/appointments', component: AgencyAppointmentsPageComponent }]),
        { provide: AgencyAppointmentsService, useValue: api },
        { provide: AgencyTeamService, useValue: team },
        {
          provide: AgencyMemberStore,
          useValue: {
            member: signal({ isManager: false, agency: { id: 1, name: 'Immo Meuse' } } as AgencyMemberProfile),
            isManager: signal(false),
          },
        },
      ],
    });

    await open();

    expect(team.getTeam).not.toHaveBeenCalled();
    expect(element().querySelector('.agency-appointments__intro p')?.textContent).toContain(
      'agencyManagement.appointments.descriptionAgent',
    );
    expect(element().querySelector('#agency-appointments-agent')).toBeNull();
  });
});

describe('agency-appointments-view', () => {
  it('masque la rue si l’adresse est confidentielle', () => {
    expect(cardPropertyLocation(OWN_PENDING.property)).toBe('Liège 4000 · Quai de la Meuse');
    expect(cardPropertyLocation(COLLEAGUE_PENDING.property)).toBe('Liège 4000');
    expect(drawerPropertyAddress(OWN_PENDING.property)).toBe('Quai de la Meuse 48, 4000 Liège');
    expect(drawerPropertyAddress(COLLEAGUE_PENDING.property)).toBe('4000 Liège');
  });

  it('n’autorise le traitement que pour une demande future du gestionnaire', () => {
    expect(canTreatAppointment(OWN_PENDING)).toBe(true);
    expect(canTreatAppointment(COLLEAGUE_PENDING)).toBe(false);
    expect(canTreatAppointment({ ...OWN_PENDING, dateTimeUtc: PAST_ISO })).toBe(false);
    expect(canTreatAppointment(CONFIRMED_UPCOMING)).toBe(false);
  });

  it('détermine le badge d’une demande expirée et d’une visite confirmée', () => {
    expect(appointmentStatusBadge({ ...OWN_PENDING, dateTimeUtc: PAST_ISO }).modifier).toBe('past');
    expect(appointmentStatusBadge(CONFIRMED_UPCOMING).modifier).toBe('confirmed');
  });
});
