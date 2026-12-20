import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { FormControl } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import {
  AGENCY_LIMITS,
  AGENCY_SERVICES,
  type AgencyServiceOption,
} from '../../../../features/agency-management/models/agency-profile.model';

/**
 * Sélecteur réutilisable des services d'une agence (catalogue fixe, 10 au maximum).
 * Conçu pour servir à la fois dans « Informations de l'agence » et à la création d'agence.
 */
@Component({
  selector: 'app-agency-services-selector',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-services-selector.component.html',
  styleUrl: './agency-services-selector.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyServicesSelectorComponent {
  readonly control = input.required<FormControl<string[]>>();
  readonly maxCount = input<number>(AGENCY_LIMITS.servicesMax);
  readonly legendKey = input('agencyManagement.information.presentation.services');
  readonly revision = input(0);
  readonly options = input<readonly AgencyServiceOption[]>(AGENCY_SERVICES);

  private readonly localTick = signal(0);
  readonly limitWarningVisible = signal(false);

  readonly selectedValues = computed(() => {
    this.revision();
    this.localTick();
    return this.control().value ?? [];
  });

  readonly selectedCount = computed(() => this.selectedValues().length);
  readonly isAtLimit = computed(() => this.selectedCount() >= this.maxCount());
  readonly isDisabled = computed(() => {
    this.revision();
    this.localTick();
    return this.control().disabled;
  });

  isSelected(code: string): boolean {
    return this.selectedValues().includes(code);
  }

  isOptionBlocked(code: string): boolean {
    return this.isAtLimit() && !this.isSelected(code);
  }

  toggle(code: string): void {
    const ctrl = this.control();
    if (ctrl.disabled) {
      return;
    }

    const current = ctrl.value ?? [];
    if (current.includes(code)) {
      ctrl.setValue(current.filter((item) => item !== code));
      ctrl.markAsDirty();
      ctrl.markAsTouched();
      this.limitWarningVisible.set(false);
      this.localTick.update((n) => n + 1);
      return;
    }

    if (current.length >= this.maxCount()) {
      this.limitWarningVisible.set(true);
      this.localTick.update((n) => n + 1);
      return;
    }

    ctrl.setValue([...current, code]);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.limitWarningVisible.set(false);
    this.localTick.update((n) => n + 1);
  }
}
