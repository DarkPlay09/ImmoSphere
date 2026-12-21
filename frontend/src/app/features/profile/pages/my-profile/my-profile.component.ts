import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { finalize } from 'rxjs';
import type { Observable } from 'rxjs';

import { AuthApiService } from '../../../auth/data-access/auth-api.service';
import type { UpdateProfileRequest } from '../../../auth/data-access/auth-api.service';
import { AuthSessionService } from '../../../auth/data-access/auth-session.service';
import type { AuthenticatedUser } from '../../../auth/data-access/auth-session.service';
import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { ActionButtonComponent } from '../../../../shared/ui/action-button/action-button.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { FilterTabsComponent } from '../../../../shared/ui/filter-tabs/filter-tabs.component';
import { SectionCardComponent } from '../../../../shared/ui/section-card/section-card.component';

import { NotaryProfileComponent } from '../../components/notary-profile/notary-profile.component';

type ProfileField =
  | 'givenName'
  | 'name'
  | 'email'
  | 'phoneNumber'
  | 'enterpriseNumber'
  | 'approvalNumber';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [
    RouterLink,
    ReactiveFormsModule,
    TranslatePipe,
    ManagementPageHeaderComponent,
    ActionButtonComponent,
    AlertComponent,
    FilterTabsComponent,
    SectionCardComponent,
    NotaryProfileComponent,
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
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly currentUser = this.session.user;
  readonly isAdmin = computed(() => this.currentUser()?.role === 'Administrateur');
  readonly isAgent = computed(() => {
    const role = this.currentUser()?.role;
    return role === 'Agent immobilier' || role === 'Agent gestionnaire';
  });

  readonly saving = signal(false);
  readonly saved = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly pendingEmail = signal<string | null>(null);
  readonly emailChangeCode = new FormControl('', { nonNullable: true });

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
    enterpriseNumber: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    approvalNumber: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
  });

  constructor() {
    const user = this.session.user();
    if (user) {
      this.configureAgentValidators(user.role);
      this.fillForm(user);
    }
  }

  private configureAgentValidators(role: string | null | undefined): void {
    const isAgent = role === 'Agent immobilier' || role === 'Agent gestionnaire';
    const phoneValidators = [
      ...(isAgent ? [Validators.required, Validators.pattern(/\S/)] : []),
      Validators.pattern(/^\+?(?:[\s().-]*\d){7,15}[\s().-]*$/),
    ];
    this.form.controls.phoneNumber.setValidators(phoneValidators);
    this.form.controls.phoneNumber.updateValueAndValidity({ emitEvent: false });

    if (isAgent) {
      this.form.controls.enterpriseNumber.enable({ emitEvent: false });
      this.form.controls.approvalNumber.enable({ emitEvent: false });
      this.form.controls.approvalNumber.setValidators([Validators.required, Validators.pattern(/\S/)]);
    } else {
      this.form.controls.enterpriseNumber.clearValidators();
      this.form.controls.enterpriseNumber.disable({ emitEvent: false });
      this.form.controls.approvalNumber.clearValidators();
      this.form.controls.approvalNumber.disable({ emitEvent: false });
    }
    this.form.controls.enterpriseNumber.updateValueAndValidity({ emitEvent: false });
    this.form.controls.approvalNumber.updateValueAndValidity({ emitEvent: false });
  }

  private fillForm(user: AuthenticatedUser): void {
    this.form.reset({
      givenName: user.givenName ?? '',
      name: user.name ?? '',
      email: user.email,
      phoneNumber: user.phoneNumber ?? '',
      enterpriseNumber: user.enterpriseNumber ?? '',
      approvalNumber: user.approvalNumber ?? '',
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

  resetEmailConfirmation(): void {
    this.pendingEmail.set(null);
    this.emailChangeCode.reset();
  }

  save(resend = false): void {
    if (this.saving()) {
      return;
    }

    this.clearFeedback();
    const values = this.form.getRawValue();
    this.form.patchValue({
      givenName: values.givenName.trim(),
      name: values.name.trim(),
      email: values.email.trim(),
      phoneNumber: values.phoneNumber.trim(),
      ...(this.isAgent()
        ? {
            enterpriseNumber: values.enterpriseNumber.trim(),
            approvalNumber: values.approvalNumber.trim(),
          }
        : {}),
    });
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      queueMicrotask(() => {
        this.element.nativeElement
          .querySelector<HTMLElement>('[aria-invalid="true"], input.ng-invalid')
          ?.focus();
      });
      return;
    }

    const data = this.form.getRawValue();
    const user = this.currentUser();
    if (!user) {
      return;
    }
    const emailChanged = data.email.toLowerCase() !== user.email.toLowerCase();
    const shouldSendCode = emailChanged && (resend || this.pendingEmail() !== data.email);
    const emailChangeCode = this.emailChangeCode.value.trim();
    if (emailChanged && !shouldSendCode && !/^[0-9]{6}$/.test(emailChangeCode)) {
      this.errorKey.set('profile.emailChange.required');
      this.element.nativeElement.querySelector<HTMLInputElement>('#profile-email-code')?.focus();
      return;
    }

    const request: UpdateProfileRequest = {
      givenName: data.givenName,
      name: data.name,
      email: data.email,
      phoneNumber: data.phoneNumber || null,
      ...(emailChanged && !shouldSendCode ? { emailChangeCode } : {}),
      ...(this.isAgent()
        ? {
            enterpriseNumber: data.enterpriseNumber || null,
            approvalNumber: data.approvalNumber || null,
          }
        : {}),
    };
    this.saving.set(true);
    this.form.disable();
    this.emailChangeCode.disable();

    const operation: Observable<AuthenticatedUser | void> = shouldSendCode
      ? this.api.requestEmailChange(data.email)
      : this.api.updateProfile(request);
    operation
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.form.enable();
          this.emailChangeCode.enable();
          this.configureAgentValidators(this.session.user()?.role);
          this.saving.set(false);
        }),
      )
      .subscribe({
        next: (updatedUser) => {
          if (shouldSendCode) {
            this.emailChangeCode.reset();
            this.pendingEmail.set(data.email);
            return;
          }
          if (!updatedUser || updatedUser.id !== user.id || typeof updatedUser.email !== 'string') {
            this.errorKey.set('profile.errors.server');
            return;
          }
          this.session.updateCurrentUser(updatedUser);
          this.fillForm(updatedUser);
          this.resetEmailConfirmation();
          this.saved.set(true);
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 401) {
            this.session.clear();
            void this.router.navigate(['/login']);
          } else if (error.status === 409) {
            this.errorKey.set(error.error?.code === 'profile_conflict' ? 'profile.errors.server' : 'profile.errors.emailExists');
          } else if (error.status === 429 && shouldSendCode) {
            this.errorKey.set('profile.emailChange.rateLimited');
          } else if (error.error?.code === 'EMAIL_CHANGE_INVALID_TOKEN') {
            this.errorKey.set('profile.emailChange.invalidCode');
          } else if (error.status === 400 || error.status === 422) {
            this.errorKey.set('profile.errors.invalid');
          } else if (error.status === 404 || error.status === 405) {
            this.errorKey.set('profile.errors.unavailable');
          } else if (error.status === 0) {
            this.errorKey.set('profile.errors.network');
          } else if (shouldSendCode) {
            this.errorKey.set('profile.emailChange.sendFailed');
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
