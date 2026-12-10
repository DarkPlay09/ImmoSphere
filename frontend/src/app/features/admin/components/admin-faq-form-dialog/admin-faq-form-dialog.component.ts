import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';

import type { LanguageCode } from '../../../../core/i18n/language.model';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ModalComponent } from '../../../../shared/ui/modal/modal.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { AdminFaqQuestion } from '../../models/admin-content.model';
import {
  ADMIN_CONTENT_LANGUAGES,
  adminContentErrorKey,
  emptyFaqForm,
  faqFormErrorKey,
  faqFormFromQuestion,
  faqPayloadFromForm,
  type FaqFormValue,
} from '../../pages/admin-content-view';

/** Longueurs maximales, identiques aux règles de l'API (ReglesFaqAdmin). */
export const FAQ_QUESTION_MAX_LENGTH = 500;
export const FAQ_ANSWER_MAX_LENGTH = 5000;

type FaqField = 'question' | 'reponse';

/**
 * Modale d'ajout ou de modification d'une question de FAQ (UC 38) :
 * catégorie et textes dans les quatre langues, le français étant obligatoire.
 */
@Component({
  selector: 'app-admin-faq-form-dialog',
  standalone: true,
  imports: [TranslatePipe, AlertComponent, ModalComponent],
  templateUrl: './admin-faq-form-dialog.component.html',
  styleUrl: './admin-faq-form-dialog.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminFaqFormDialogComponent implements OnInit {
  readonly question = input<AdminFaqQuestion | null>(null);
  readonly categories = input<readonly string[]>([]);
  readonly closed = output<void>();
  readonly saved = output<void>();

  private readonly api = inject(AdminContentApiService);
  private readonly destroyRef = inject(DestroyRef);

  readonly languages = ADMIN_CONTENT_LANGUAGES;
  readonly questionMaxLength = FAQ_QUESTION_MAX_LENGTH;
  readonly answerMaxLength = FAQ_ANSWER_MAX_LENGTH;
  readonly value = signal<FaqFormValue>(emptyFaqForm());
  readonly activeLanguage = signal<LanguageCode>('fr');
  readonly submitting = signal(false);
  readonly errorKey = signal<string | null>(null);

  readonly titleKey = computed(() => (this.question() ? 'admin.faq.form.editTitle' : 'admin.faq.form.createTitle'));
  readonly activeTexts = computed(() => this.value().textes[this.activeLanguage()]);
  readonly hintKey = computed(() =>
    this.activeLanguage() === 'fr' ? 'admin.faq.form.frenchHint' : 'admin.faq.form.translationHint',
  );
  readonly submitLabelKey = computed(() => (this.submitting() ? 'admin.faq.form.saving' : 'admin.faq.form.save'));

  ngOnInit(): void {
    const current = this.question();
    this.value.set(current ? faqFormFromQuestion(current) : emptyFaqForm());
  }

  requestClose(): void {
    if (!this.submitting()) {
      this.closed.emit();
    }
  }

  selectLanguage(language: LanguageCode): void {
    this.activeLanguage.set(language);
  }

  isFilled(language: LanguageCode): boolean {
    const texts = this.value().textes[language];
    return Boolean(texts.question.trim() && texts.reponse.trim());
  }

  onCategoryChange(event: Event): void {
    const categorie = (event.target as HTMLSelectElement).value;
    this.value.update((current) => ({ ...current, categorie }));
  }

  onTextInput(field: FaqField, event: Event): void {
    const text = (event.target as HTMLInputElement | HTMLTextAreaElement).value;
    const language = this.activeLanguage();
    this.value.update((current) => ({
      ...current,
      textes: { ...current.textes, [language]: { ...current.textes[language], [field]: text } },
    }));
    this.errorKey.set(null);
  }

  onSubmit(event: Event): void {
    event.preventDefault();
    this.submit();
  }

  submit(): void {
    if (this.submitting()) {
      return;
    }
    const validationKey = faqFormErrorKey(this.value());
    if (validationKey) {
      this.errorKey.set(validationKey);
      return;
    }
    const payload = faqPayloadFromForm(this.value());
    const current = this.question();
    const request = current ? this.api.updateFaq(current.id, payload) : this.api.createFaq(payload);
    this.submitting.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.submitting.set(false);
        this.saved.emit();
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.errorKey.set(adminContentErrorKey(error));
      },
    });
  }

  categoryKey(code: string): string {
    return `faq.categories.${code}`;
  }
}
