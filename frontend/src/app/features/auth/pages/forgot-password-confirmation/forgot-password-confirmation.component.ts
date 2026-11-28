import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';

import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  inject,
  signal,
  viewChildren,
} from '@angular/core';

import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AuthApiService, ResetPassowrdConfirmationEmail } from '../../data-access/auth-api.service';

import { AuthShellComponent } from '../../../../shared/auth/components/auth-shell/auth-shell.component';

@Component({
  selector: 'app-forgot-password-confirmation',
  standalone: true,
  imports: [AuthShellComponent, RouterLink, TranslatePipe],
  templateUrl: './forgot-password-confirmation.component.html',
  styleUrl: './forgot-password-confirmation.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForgotPasswordConfirmationComponent {
  private readonly apiService = inject(AuthApiService);
  private readonly router = inject(Router);
  private readonly location = inject(Location);

  private readonly state = (this.router.currentNavigation()?.extras.state ??
    this.location.getState()) as { email?: unknown } | null;

  readonly email = typeof this.state?.email === 'string' ? this.state.email.trim() : '';

  private readonly codeInputs = viewChildren<ElementRef<HTMLInputElement>>('codeInput');

  readonly codeDigits = signal<string[]>(Array(6).fill(''));

  readonly code = computed(() => this.codeDigits().join(''));

  readonly isCodeComplete = computed(() =>
    this.codeDigits().every((digit) => /^[0-9]$/.test(digit)),
  );

  // Gestion des erreurs et du chargement
  readonly isSubmitting = signal(false);
  readonly errorKey = signal<string | null>(null);

  readonly isCodeError = computed(
    () =>
      this.errorKey() === 'auth.passwordConfirmation.errors.invalidCode' ||
      this.errorKey() === 'auth.passwordConfirmation.errors.invalidData',
  );

  // Saisie des chiffres
  onDigitInput(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '');

    if (!value) {
      this.updateDigit(index, '');
      input.value = '';
      return;
    }

    this.fillDigits(value, index);
  }

  // Gestion du clavier
  onDigitKeydown(event: KeyboardEvent, index: number): void {
    if (event.key === 'Backspace' && !this.codeDigits()[index]) {
      event.preventDefault();

      if (index > 0) {
        this.updateDigit(index - 1, '');
        this.focusInput(index - 1);
      }
    }

    if (event.key === 'ArrowLeft' && index > 0) {
      event.preventDefault();
      this.focusInput(index - 1);
    }

    if (event.key === 'ArrowRight' && index < 5) {
      event.preventDefault();
      this.focusInput(index + 1);
    }
  }

  // Copier-coller du code
  onPaste(event: ClipboardEvent, index: number): void {
    event.preventDefault();

    const value = event.clipboardData?.getData('text') ?? '';
    this.fillDigits(value, index);
  }

  private fillDigits(value: string, index: number): void {
    const digits = value.replace(/\D/g, '');

    if (!digits) {
      return;
    }

    const startIndex = digits.length === 6 ? 0 : index;
    const updated = [...this.codeDigits()];

    for (let i = 0; i < digits.length && startIndex + i < 6; i++) {
      updated[startIndex + i] = digits[i];
    }

    this.codeDigits.set(updated);
    this.errorKey.set(null);

    this.focusInput(Math.min(startIndex + digits.length, 5));
  }

  private updateDigit(index: number, value: string): void {
    const updated = [...this.codeDigits()];
    updated[index] = value;

    this.codeDigits.set(updated);
    this.errorKey.set(null);
  }

  private focusInput(index: number): void {
    this.codeInputs()[index]?.nativeElement.focus();
  }

  // Vérification du code auprès du backend
  onSubmit(event: Event): void {
    event.preventDefault();

    if (!this.isCodeComplete() || !this.email || this.isSubmitting()) {
      return;
    }

    this.errorKey.set(null);
    this.isSubmitting.set(true);

    const data: ResetPassowrdConfirmationEmail = {
      email: this.email,
      code: this.code(),
    };

    // Envoie au backend
    this.apiService.postForgotPasswordEmail(data).subscribe({
      next: () => {
        this.isSubmitting.set(false);

        void this.router.navigate(['/reset-password'], {
          state: {
            email: data.email,
            code: data.code,
          },
        });
      },

      error: (error: HttpErrorResponse) => {
        this.isSubmitting.set(false);

        const message = error.error?.message;

        if (error.status === 400) {
          if (message === 'Code invalide ou expiré.') {
            this.errorKey.set('auth.passwordConfirmation.errors.invalidCode');
          } else if (message === 'Données invalides.') {
            this.errorKey.set('auth.passwordConfirmation.errors.invalidData');
          } else {
            this.errorKey.set('auth.passwordConfirmation.errors.server');
          }
        } else if (error.status === 0) {
          this.errorKey.set('auth.passwordConfirmation.errors.network');
        } else {
          this.errorKey.set('auth.passwordConfirmation.errors.server');
        }
      },
    });
  }
}
