import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';

import { AuthApiService } from '../../../auth/data-access/auth-api.service';
import type { UpdateProfileRequest } from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import type { AuthenticatedUser } from '../../../auth/data-access/auth-session.service';
import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { FilterTabsComponent } from '../../../../shared/ui/filter-tabs/filter-tabs.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { NotaryVerificationComponent } from '../../components/notary-verification/notary-verification.component';
import { NotaryProfileComponent } from '../../components/notary-profile/notary-profile.component';

type ProfileField = 'givenName' | 'name' | 'email' | 'phoneNumber';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ManagementPageHeaderComponent,
    ActionButtonComponent,
    AlertComponent,
    FilterTabsComponent,
    SectionCardComponent,
    NotaryProfileComponent,
    NotaryVerificationComponent,
  ],
  templateUrl: './my-profile.component.html',
  styleUrl: './my-profile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyProfileComponent {
  private readonly api = inject(AuthApiService);
  private readonly session = inject(AuthSessionService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly currentUser = this.session.user;

  readonly saving = signal(false);
  readonly saved = signal(false);
  readonly errorKey = signal<string | null>(null);

  readonly tabs = [
    { id: 'personal', labelKey: 'profile.tabs.personal' },
    { id: 'alerts', labelKey: 'profile.tabs.alerts', disabled: true },
  ];

  readonly form = new FormGroup({
    givenName: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    name: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    // Le numéro n’est pas obligatoire lors de l’inscription actuelle.
    // S’il est renseigné, accepter 7 à 15 chiffres et les séparateurs usuels.
    phoneNumber: new FormControl('', {
      nonNullable: true,
      validators: [Validators.pattern(/^\+?(?:[\s().-]*\d){7,15}[\s().-]*$/)],
    }),
  });

  constructor() {
    const user = this.session.user();
    if (user) {
      this.fillForm(user);
    }
  }

  private fillForm(user: AuthenticatedUser): void {
    this.form.reset({
      givenName: user.givenName ?? '',
      name: user.name ?? '',
      email: user.email,
      phoneNumber: user.phoneNumber ?? '',
    });
  }

  showError(field: ProfileField): boolean {
    const control = this.form.controls[field];
    return control.invalid && control.touched;
  }

  validationError(field: ProfileField): string {
    const control = this.form.controls[field];
    if (control.hasError('required')) {
      return 'profile.errors.required';
    }
    return field === 'email' ? 'profile.errors.email' : 'profile.errors.phone';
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
    const values = this.form.getRawValue();
    this.form.setValue({
      givenName: values.givenName.trim(),
      name: values.name.trim(),
      email: values.email.trim(),
      phoneNumber: values.phoneNumber.trim(),
    });
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    const data = this.form.getRawValue();
    const request: UpdateProfileRequest = {
      ...data,
      phoneNumber: data.phoneNumber || null,
    };
    const userId = this.session.user()?.id;
    this.saving.set(true);
    this.form.disable();

    this.api
      .updateProfile(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.form.enable();
          this.saving.set(false);
        }),
      )
      .subscribe({
        next: (user) => {
          if (!user || user.id !== userId || typeof user.email !== 'string') {
            this.errorKey.set('profile.errors.server');
            return;
          }
          this.session.updateCurrentUser(user);
          this.fillForm(user);
          this.saved.set(true);
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 401) {
            this.session.clear();
            void this.router.navigate(['/login']);
          } else if (error.status === 409) {
            this.errorKey.set(error.error?.code === 'profile_conflict' ? 'profile.errors.server' : 'profile.errors.emailExists');
          } else if (error.status === 400 || error.status === 422) {
            this.errorKey.set('profile.errors.invalid');
          } else if (error.status === 404 || error.status === 405) {
            this.errorKey.set('profile.errors.unavailable');
          } else if (error.status === 0) {
            this.errorKey.set('profile.errors.network');
          } else {
            this.errorKey.set('profile.errors.server');
          }
        },
      });
  }

  changePassword(): void {
    // Utiliser l’adresse enregistrée, et non une modification non sauvegardée.
    const email = this.session.user()?.email;
    if (email) {
      void this.router.navigate(['/forgot-password'], { state: { email } });
    }
  }
}
