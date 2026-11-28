import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';

import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AuthApiService, ResetPasswordRequest } from '../../data-access/auth-api.service';

import { AuthShellComponent } from '../../../../shared/auth/components/auth-shell/auth-shell.component';

function samePasswordValidator(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value ?? '';
  const confirmation = control.get('confirmPassword')?.value ?? '';

  return password && confirmation && password !== confirmation ? { passwordMismatch: true } : null;
}

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [AuthShellComponent, ReactiveFormsModule, RouterLink, TranslatePipe],
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResetPasswordComponent {
  private readonly apiService = inject(AuthApiService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  // Informations reçues depuis la page de confirmation
  private readonly state = (this.router.currentNavigation()?.extras.state ??
    this.location.getState()) as { email?: unknown; code?: unknown } | null;

  readonly email = typeof this.state?.email === 'string' ? this.state.email.trim() : '';

  readonly code = typeof this.state?.code === 'string' ? this.state.code : '';

  readonly hasResetCode = Boolean(this.email) && /^\d{6}$/.test(this.code);

  // États du formulaire
  readonly attemptedSubmit = signal(false);
  readonly isPasswordVisible = signal(false);
  readonly isConfirmationVisible = signal(false);
  readonly isSubmitting = signal(false);

  // Message d'erreur provenant du backend
  readonly serverErrorKey = signal<string | null>(null);

  readonly form = new FormGroup(
    {
      password: new FormControl('', {
        nonNullable: true,
        validators: [
          Validators.required,
          Validators.minLength(8),
          Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$/),
        ],
      }),

      confirmPassword: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required],
      }),
    },
    {
      validators: samePasswordValidator,
    },
  );

  constructor() {
    // Effacer les erreurs serveur lorsqu'un champ est modifié
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.serverErrorKey.set(null);
    });
  }

  // Règles de sécurité du mot de passe
  get passwordRules() {
    const value = this.form.controls.password.value;

    return {
      minLength: value.length >= 8,
      upper: /[A-Z]/.test(value),
      lower: /[a-z]/.test(value),
      digit: /\d/.test(value),
    };
  }

  // Erreurs des champs
  showError(field: 'password' | 'confirmPassword'): boolean {
    const control = this.form.controls[field];

    return control.invalid && (control.touched || this.attemptedSubmit());
  }

  showPasswordMismatch(): boolean {
    return (
      this.form.hasError('passwordMismatch') &&
      (this.form.controls.confirmPassword.touched || this.attemptedSubmit())
    );
  }

  // Visibilité des mots de passe
  togglePasswordVisibility(): void {
    this.isPasswordVisible.update((visible) => !visible);
  }

  toggleConfirmationVisibility(): void {
    this.isConfirmationVisible.update((visible) => !visible);
  }

  // Réinitialisation du mot de passe
  submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.attemptedSubmit.set(true);
    this.serverErrorKey.set(null);

    if (!this.hasResetCode) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const data: ResetPasswordRequest = {
      email: this.email,
      code: this.code,
      newPassword: this.form.controls.password.value,
    };

    this.isSubmitting.set(true);

    this.apiService.postResetPassword(data).subscribe({
      next: () => {
        this.isSubmitting.set(false);

        // Réinitialisation réussie : retour à la connexion
        void this.router.navigate(['/login']);
      },

      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);

        const message = error.error?.message;

        if (error.status === 400) {
          if (message === 'Code invalide ou expiré.') {
            this.serverErrorKey.set('auth.resetPassword.errors.invalidCode');
          } else if (
            message === 'Le nouveau mot de passe ne respecte pas les règles de sécurité.'
          ) {
            this.serverErrorKey.set('auth.resetPassword.errors.invalidPassword');
          } else if (message === 'Données invalides.') {
            this.serverErrorKey.set('auth.resetPassword.errors.invalidData');
          } else {
            this.serverErrorKey.set('auth.resetPassword.errors.server');
          }
        } else if (error.status === 0) {
          this.serverErrorKey.set('auth.resetPassword.errors.network');
        } else if (error.status === 429) {
          this.serverErrorKey.set('auth.resetPassword.errors.rateLimit');
        } else {
          this.serverErrorKey.set('auth.resetPassword.errors.server');
        }
      },
    });
  }
}
