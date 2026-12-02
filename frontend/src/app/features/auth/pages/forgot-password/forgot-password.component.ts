import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';

import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';

import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AuthApiService } from '../../data-access/auth-api.service';
import { AuthShellComponent } from '../../components/auth-shell/auth-shell.component';


@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [AuthShellComponent, ReactiveFormsModule, RouterLink, TranslatePipe],
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordComponent {
  private readonly apiService = inject(AuthApiService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  private readonly state = (this.router.currentNavigation()?.extras.state ??
    this.location.getState()) as { email?: unknown } | null;

  private readonly initialEmail = typeof this.state?.email === 'string'
    ? this.state.email.trim()
    : '';

  readonly attemptedSubmit = signal(false);
  readonly isSubmitting = signal(false);

  // Clé de traduction du message d'erreur serveur
  readonly serverErrorKey = signal<string | null>(null);

  readonly form = new FormGroup({
    email: new FormControl(this.initialEmail, {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
  });

  // Afficher les erreurs de validation
  showError(): boolean {
    const control = this.form.controls.email;

    return control.invalid && (control.touched || this.attemptedSubmit());
  }

  // Envoyer la demande de réinitialisation
  submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.attemptedSubmit.set(true);
    this.serverErrorKey.set(null);

    const email = this.form.controls.email.value.trim();

    this.form.controls.email.setValue(email);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);

    this.apiService.postForgotPassword(email).subscribe({
      next: () => {
        this.isSubmitting.set(false);

        void this.router.navigate(['/forgot-password/confirmation'], {
          state: { email },
        });
      },

      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);

        if (error.status === 429) {
          this.serverErrorKey.set('auth.forgotPassword.errors.rateLimit');
        } else if (error.status === 0) {
          this.serverErrorKey.set('auth.forgotPassword.errors.network');
        } else {
          this.serverErrorKey.set('auth.forgotPassword.errors.server');
        }
      },
    });
  }
}
