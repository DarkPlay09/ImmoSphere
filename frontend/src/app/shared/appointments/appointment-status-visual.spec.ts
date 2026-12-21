import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';

import {
  AGENCY_CALENDAR_LEGEND_STATUSES,
  APPOINTMENT_STATUS_VISUALS,
  DEFAULT_CALENDAR_LEGEND_STATUSES,
  getAppointmentStatusVisual,
  resolveAppointmentVisualStatus,
} from './appointment-status-visual';
import { AppointmentCalendarLegendComponent } from './components/appointment-calendar-legend/appointment-calendar-legend.component';

describe('appointment-status-visual', () => {
  it('résout chaque statut backend et la modification en attente vers le bon statut visuel', () => {
    expect(resolveAppointmentVisualStatus('Proposé')).toBe('pending');
    expect(resolveAppointmentVisualStatus('Accepté')).toBe('confirmed');
    expect(resolveAppointmentVisualStatus('Accepté', true)).toBe('modified');
    expect(resolveAppointmentVisualStatus('Proposé', true)).toBe('modified');
    expect(resolveAppointmentVisualStatus('Annulé')).toBe('cancelled');
    expect(resolveAppointmentVisualStatus('Refusé')).toBe('refused');
    expect(resolveAppointmentVisualStatus('Proposé', false, true)).toBe('past');
  });

  it('fournit une couleur, un symbole distinct et une clé traduite pour chaque statut', () => {
    const symbols = new Set<string>();
    for (const status of AGENCY_CALENDAR_LEGEND_STATUSES) {
      const visual = getAppointmentStatusVisual(status);
      expect(visual.background).toMatch(/^#/);
      expect(visual.text).toMatch(/^#/);
      expect(visual.labelKey).toContain('appointments.calendar.legend.');
      symbols.add(visual.symbol);
    }
    expect(symbols.size).toBe(AGENCY_CALENDAR_LEGEND_STATUSES.length);
  });

  it('affiche tous les statuts demandés dans la légende partagée avec libellé et symbole', () => {
    TestBed.configureTestingModule({
      imports: [AppointmentCalendarLegendComponent],
      providers: [provideTranslateService()],
    });

    const fixture = TestBed.createComponent(AppointmentCalendarLegendComponent);
    fixture.detectChanges();

    const items = fixture.nativeElement.querySelectorAll('.calendar-legend__item');
    expect(items.length).toBe(DEFAULT_CALENDAR_LEGEND_STATUSES.length);
    expect(fixture.nativeElement.textContent).toContain(APPOINTMENT_STATUS_VISUALS.pending.labelKey);
    expect(fixture.nativeElement.textContent).toContain(APPOINTMENT_STATUS_VISUALS.confirmed.labelKey);
    expect(fixture.nativeElement.textContent).toContain(APPOINTMENT_STATUS_VISUALS.modified.labelKey);
    expect(fixture.nativeElement.textContent).toContain(APPOINTMENT_STATUS_VISUALS.cancelled.labelKey);
  });
});
