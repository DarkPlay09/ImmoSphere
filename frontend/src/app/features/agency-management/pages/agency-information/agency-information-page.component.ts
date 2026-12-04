import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Observable, finalize } from 'rxjs';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { AgencyContactSectionComponent } from '../../components/agency-contact-section/agency-contact-section.component';
import { AgencyIdentitySectionComponent } from '../../components/agency-identity-section/agency-identity-section.component';
import { AgencyLogoSectionComponent } from '../../components/agency-logo-section/agency-logo-section.component';
import { AgencyPresentationSectionComponent } from '../../components/agency-presentation-section/agency-presentation-section.component';
import { AgencyManagementService } from '../../data-access/agency-management.service';
import { AgencyProfileStore } from '../../data-access/agency-profile.store';
import { apiErrorCode, globalErrorKey } from '../../forms/agency-api-errors';
import { createAgencyInformationForm, fieldOfErrorCode, toFormValue, toRequest } from '../../forms/agency-information.form';
import { AgencyProfile } from '../../models/agency-profile.model';

/**
 * « Informations de l'agence » (UC26, US 26.1) : le formulaire est directement éditable.
 * Le profil vient du store (chargé par la garde) ; en cas d'échec, la saisie est conservée.
 */
@Component({
  selector: 'app-agency-information-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    TranslatePipe,
    AlertComponent,
    AgencyIdentitySectionComponent,
    AgencyContactSectionComponent,
    AgencyPresentationSectionComponent,
    AgencyLogoSectionComponent,
  ],
  templateUrl: './agency-information-page.component.html',
  styleUrl: './agency-information-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyInformationPageComponent {
  private readonly api = inject(AgencyManagementService);
  private readonly store = inject(AgencyProfileStore);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly currentYear = new Date().getFullYear();
  readonly form = createAgencyInformationForm(this.currentYear);
  readonly profile = this.store.profile;

  readonly saving = signal(false);
  readonly saved = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly logoBusy = signal(false);
  readonly logoErrorKey = signal<string | null>(null);
  /** Force les sections (OnPush) à relire l'état du formulaire. */
  readonly revision = signal(0);

  constructor() {
    const profile = this.profile();
    if (profile) {
      this.form.reset(toFormValue(profile));
    }
  }

  clearFeedback(): void {
    this.saved.set(false);
    this.errorKey.set(null);
  }

  save(): void {
    if (this.saving()) {
      return;
    }

    this.clearFeedback();
    this.form.markAllAsTouched();
    this.refreshSections();
    if (this.form.invalid) {
      this.errorKey.set('agencyManagement.errors.invalidForm');
      return;
    }

    const request = toRequest(this.form.getRawValue());
    this.saving.set(true);
    this.form.disable();
    this.api
      .updateProfile(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.saving.set(false);
          this.refreshSections();
        }),
      )
      .subscribe({
        next: (profile) => {
          this.form.enable();
          this.applyProfile(profile);
          this.saved.set(true);
        },
        // Réactivé avant de poser les erreurs de l'API : enable() relance la validation et les effacerait.
        error: (error: unknown) => {
          this.form.enable();
          this.showSaveError(error);
        },
      });
  }

  /** « Annuler les modifications » : revient aux valeurs enregistrées, sans rien envoyer. */
  cancel(): void {
    const profile = this.profile();
    if (profile) {
      this.form.reset(toFormValue(profile));
    }
    this.clearFeedback();
    this.refreshSections();
  }

  replaceLogo(file: File): void {
    this.runLogoAction(this.api.replaceLogo(file));
  }

  removeLogo(): void {
    this.runLogoAction(this.api.deleteLogo());
  }

  private runLogoAction(request: Observable<AgencyProfile>): void {
    if (this.logoBusy()) {
      return;
    }
    this.logoBusy.set(true);
    this.logoErrorKey.set(null);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.logoBusy.set(false)),
      )
      .subscribe({
        // Seul le logo change : la saisie en cours du formulaire n'est pas touchée.
        next: (profile) => this.store.set({ ...this.profile()!, logoUrl: profile.logoUrl }),
        error: (error: unknown) => this.logoErrorKey.set(globalErrorKey(error)),
      });
  }

  private applyProfile(profile: AgencyProfile): void {
    this.store.set(profile);
    this.form.reset(toFormValue(profile));
  }

  private showSaveError(error: unknown): void {
    if (error instanceof HttpErrorResponse && error.status === 401) {
      void this.router.navigate(['/login']);
      return;
    }

    const code = apiErrorCode(error);
    const field = code ? fieldOfErrorCode(this.form, code) : null;
    if (field) {
      field.setErrors({ server: code });
      field.markAsTouched();
    }
    this.errorKey.set(field ? 'agencyManagement.errors.invalidForm' : globalErrorKey(error));
  }

  private refreshSections(): void {
    this.revision.update((value) => value + 1);
  }
}
