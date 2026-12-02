import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';

import { PublierAvisRequest } from '../../models/achat-avis.model';
import { COMMENT_MAX_LENGTH, RATING_OPTIONS, notBlank, trimmedMaxLength } from '../../utils/mes-avis.utils';

type FormField = 'comment' | 'rating';

/**
 * Formulaire de publication d'un avis : message et note de 1 à 5, tous deux obligatoires (US 13.1).
 * Tant qu'il est incomplet ou pendant l'envoi, le bouton « Publier » est inactif (`aria-disabled`)
 * et rien n'est émis ; une tentative affiche les erreurs à côté des champs.
 */
@Component({
  selector: 'app-avis-vente-form',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  templateUrl: './avis-vente-form.component.html',
  styleUrl: './avis-vente-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AvisVenteFormComponent {
  /** Identifiant de la vente, pour des `id` HTML uniques sur la page. */
  readonly venteId = input.required<number>();
  readonly pending = input(false);
  /** Clé de traduction de l'erreur renvoyée par l'API, s'il y en a une. */
  readonly errorKey = input<string | null>(null);

  readonly submitted = output<PublierAvisRequest>();

  readonly ratingOptions = RATING_OPTIONS;
  readonly maxLength = COMMENT_MAX_LENGTH;

  readonly form = new FormGroup({
    comment: new FormControl('', { nonNullable: true, validators: [notBlank, trimmedMaxLength] }),
    rating: new FormControl<number | null>(null, { validators: [Validators.required] }),
  });

  private readonly attemptedSubmit = signal(false);
  private readonly formStatus = toSignal(this.form.statusChanges, { initialValue: this.form.status });

  readonly canSubmit = computed(() => this.formStatus() === 'VALID' && !this.pending());

  fieldId(field: FormField): string {
    return `avis-vente-${this.venteId()}-${field}`;
  }

  showError(field: FormField): boolean {
    const control = this.form.controls[field];
    return control.invalid && (control.touched || this.attemptedSubmit());
  }

  commentErrorKey(): string {
    return this.form.controls.comment.hasError('maxlength')
      ? 'mesAvis.form.errors.commentTooLong'
      : 'mesAvis.form.errors.commentRequired';
  }

  submit(): void {
    this.attemptedSubmit.set(true);
    this.form.markAllAsTouched();

    const { comment, rating } = this.form.getRawValue();
    if (!this.canSubmit() || rating === null) {
      return;
    }

    this.submitted.emit({ rating, comment: comment.trim() });
  }
}
