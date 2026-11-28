import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';

import { Location } from '@angular/common';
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
  private readonly apiService = inject(AuthApiService)
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  // Récupérer les informations de la page précédente
  private readonly state = (this.router.currentNavigation()?.extras.state ??
    this.location.getState()) as { email?: unknown; code?: unknown } | null;

  readonly email = typeof this.state?.email === 'string' ? this.state.email : '';

  readonly code = typeof this.state?.code === 'string' ? this.state.code : '';

  // Vérifier que les informations nécessaires sont présentes
  readonly hasResetCode = Boolean(this.email.trim()) && /^\d{6}$/.test(this.code);

  readonly attemptedSubmit = signal(false);
  readonly isPasswordVisible = signal(false);
  readonly isConfirmationVisible = signal(false);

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

  get passwordRules() {
    const value = this.form.controls.password.value;

    return {
      minLength: value.length >= 8,
      upper: /[A-Z]/.test(value),
      lower: /[a-z]/.test(value),
      digit: /\d/.test(value),
    };
  }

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

  togglePasswordVisibility(): void {
    this.isPasswordVisible.update((visible) => !visible);
  }

  toggleConfirmationVisibility(): void {
    this.isConfirmationVisible.update((visible) => !visible);
  }

  submit(): void {
    this.attemptedSubmit.set(true);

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

    // Envoyer au backend
    this.apiService.postResetPassword(data).subscribe({
      next: () => {
        // Rediriger vers la page login
        this.router.navigate(['/login']);
      }, error: err => {
        // Afficher un message d'erreur
      }
    })
  }
}
