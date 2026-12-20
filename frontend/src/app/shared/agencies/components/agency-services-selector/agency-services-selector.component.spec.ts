import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { provideTranslateService } from '@ngx-translate/core';

import { AGENCY_SERVICES } from '../../../../features/agency-management/models/agency-profile.model';
import { AgencyServicesSelectorComponent } from './agency-services-selector.component';

describe('AgencyServicesSelectorComponent', () => {
  let fixture: ComponentFixture<AgencyServicesSelectorComponent>;
  let control: FormControl<string[]>;

  const el = (): HTMLElement => fixture.nativeElement as HTMLElement;
  const buttons = (): HTMLButtonElement[] =>
    Array.from(el().querySelectorAll<HTMLButtonElement>('.agency-services__card'));

  beforeEach(async () => {
    control = new FormControl<string[]>(['VENTE', 'LOCATION'], { nonNullable: true });

    await TestBed.configureTestingModule({
      imports: [AgencyServicesSelectorComponent],
      providers: [provideTranslateService()],
    }).compileComponents();

    fixture = TestBed.createComponent(AgencyServicesSelectorComponent);
    fixture.componentRef.setInput('control', control);
    fixture.detectChanges();
  });

  it('affiche le catalogue des 15 services et le compteur x / 10', () => {
    expect(buttons()).toHaveLength(AGENCY_SERVICES.length);
    expect(el().querySelector('.agency-services__counter')?.textContent?.trim()).toBe('2 / 10');
  });

  it('permet d’ajouter et retirer des services librement', () => {
    buttons()[2].click(); // ESTIMATION
    fixture.detectChanges();
    expect(control.value).toEqual(['VENTE', 'LOCATION', 'ESTIMATION']);
    expect(el().querySelector('.agency-services__counter')?.textContent?.trim()).toBe('3 / 10');

    buttons()[0].click(); // retire VENTE
    fixture.detectChanges();
    expect(control.value).toEqual(['LOCATION', 'ESTIMATION']);
  });

  it('bloque l’ajout au-delà de 10 services avec un message clair mais autorise le retrait', () => {
    const ten = AGENCY_SERVICES.slice(0, 10).map((s) => s.code);
    control.setValue(ten);
    fixture.componentRef.setInput('revision', 1);
    fixture.detectChanges();

    expect(el().querySelector('.agency-services__counter')?.textContent?.trim()).toBe('10 / 10');
    expect(el().querySelector('.agency-services__limit-notice')).not.toBeNull();
    expect(buttons()[10].getAttribute('aria-disabled')).toBe('true');

    // Tentative d'ajout d'un 11e service refusée
    buttons()[10].click();
    fixture.detectChanges();
    expect(control.value).toHaveLength(10);

    // Retrait d'un service existant toujours permis
    buttons()[0].click();
    fixture.detectChanges();
    expect(control.value).toHaveLength(9);
    expect(el().querySelector('.agency-services__limit-notice')).toBeNull();
  });
});
