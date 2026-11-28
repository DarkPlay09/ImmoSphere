import { Location } from '@angular/common';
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
import { ResetPasswordComponent } from '../reset-password/reset-password.component';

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

  readonly email = typeof this.state?.email === 'string' ? this.state.email : '';

  private readonly codeInputs = viewChildren<ElementRef<HTMLInputElement>>('codeInput');

  readonly codeDigits = signal<string[]>(Array(6).fill(''));

  readonly isCodeComplete = computed(() =>
    this.codeDigits().every((digit) => /^[0-9]$/.test(digit)),
  );

  // readonly submitted = signal(false);

  // Récupérer le code complet
  readonly code = computed(() => this.codeDigits().join(''));

  // Gérer la saisie d'un chiffre
  onDigitInput(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '');

    if (!value) {
      this.updateDigit(index, '');
      return;
    }

    this.fillDigits(value, index);
  }

  // Gérer les touches du clavier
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

  // Autoriser le copier-coller du code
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
    // this.submitted.set(false);

    this.focusInput(Math.min(startIndex + digits.length, 5));
  }

  private updateDigit(index: number, value: string): void {
    const updated = [...this.codeDigits()];
    updated[index] = value;

    this.codeDigits.set(updated);
    // this.submitted.set(false);
  }

  private focusInput(index: number): void {
    this.codeInputs()[index]?.nativeElement.focus();
  }

  // Validation temporaire sans backend
  onSubmit(event: Event): void {
    event.preventDefault();

    if (!this.isCodeComplete()) {
      return;
    }

    const data: ResetPassowrdConfirmationEmail = {
      email: this.email.trim(),
      code: this.code(),
    };

    // Envoi au backend
    this.apiService.postForgotPasswordEmail(data).subscribe({
      next: () => {
        void this.router.navigate(['/reset-password'], {
          state: {
            email: data.email,
            code: data.code,
          },
        });
      },
      error: (error) => {
        // Todo afficher erreur une erreur
      },
    });

    // this.submitted.set(true);
  }
}
