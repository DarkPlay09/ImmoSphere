import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';

import type { LanguageCode } from '../../../../core/i18n/language.model';
import { RichTextDisplayComponent } from '../../../../shared/rich-text/components/rich-text-display/rich-text-display.component';
import { RichTextEditorComponent } from '../../../../shared/rich-text/components/rich-text-editor/rich-text-editor.component';
import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { TermsState } from '../../models/admin-content.model';
import {
  ADMIN_CONTENT_LANGUAGES,
  adminContentErrorKey,
  isTermsFormPublishable,
  termsFormFrom,
  type TermsFormValue,
} from '../admin-content-view';
import { formatDateTime } from '../admin-moderation-view';

/** Longueur maximale d'un texte, identique à la règle de l'API (ReglesConditionsUtilisation). */
export const TERMS_MAX_LENGTH = 50000;

/**
 * Page « Conditions d'utilisation » (UC 36) : version publiée, brouillon modifiable
 * dans les quatre langues, enregistrement puis publication avec confirmation.
 */
@Component({
  selector: 'app-admin-terms-page',
  standalone: true,
  imports: [
    RouterLink,
    TranslatePipe,
    AlertComponent,
    ConfirmDialogComponent,
    LoadingStateComponent,
    RichTextEditorComponent,
    RichTextDisplayComponent,
  ],
  templateUrl: './admin-terms-page.component.html',
  styleUrl: './admin-terms-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminTermsPageComponent implements OnInit {
  private readonly api = inject(AdminContentApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly languages = ADMIN_CONTENT_LANGUAGES;
  readonly maxLength = TERMS_MAX_LENGTH;
  readonly loading = signal(true);
  readonly loadErrorKey = signal<string | null>(null);
  readonly state = signal<TermsState>({ publiee: null, brouillon: null });
  readonly form = signal<TermsFormValue>(termsFormFrom(null));
  readonly activeLanguage = signal<LanguageCode>('fr');
  readonly editing = signal(false);
  readonly dirty = signal(false);
  readonly saving = signal(false);
  readonly publishing = signal(false);
  readonly confirmPublishOpen = signal(false);
  readonly errorKey = signal<string | null>(null);
  readonly noticeKey = signal<string | null>(null);

  readonly currentLang = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly busy = computed(() => this.saving() || this.publishing());
  readonly canSave = computed(() => isTermsFormPublishable(this.form()) && !this.busy());
  readonly canPublish = computed(() => this.state().brouillon !== null && !this.dirty() && !this.busy());
  readonly activeText = computed(() => this.form()[this.activeLanguage()]);
  readonly publishedPreviewText = computed(() => {
    const published = this.state().publiee?.contenus;
    if (!published) {
      return '';
    }
    const lang = this.activeLanguage();
    return published[lang] ?? published.fr ?? '';
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadErrorKey.set(null);
    this.api
      .getTerms()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (state) => {
          this.applyState(state);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.loadErrorKey.set(adminContentErrorKey(error));
        },
      });
  }

  selectLanguage(language: LanguageCode): void {
    this.activeLanguage.set(language);
  }

  startEditing(): void {
    this.editing.set(true);
    this.errorKey.set(null);
    this.noticeKey.set(null);
  }

  isFilled(language: LanguageCode): boolean {
    return this.form()[language].trim().length > 0;
  }

  onTextInput(event: Event): void {
    this.onTextChange((event.target as HTMLTextAreaElement).value);
  }

  onTextChange(text: string): void {
    const language = this.activeLanguage();
    this.form.update((current) => ({ ...current, [language]: text }));
    this.dirty.set(true);
    this.errorKey.set(null);
    this.noticeKey.set(null);
  }

  saveDraft(): void {
    if (!isTermsFormPublishable(this.form())) {
      this.errorKey.set('admin.terms.errors.frenchRequired');
      return;
    }
    if (this.busy()) {
      return;
    }
    this.saving.set(true);
    this.api
      .saveTermsDraft(this.form())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (brouillon) => {
          this.saving.set(false);
          this.dirty.set(false);
          this.state.update((current) => ({ ...current, brouillon }));
          this.noticeKey.set('admin.terms.notices.draftSaved');
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  confirmPublish(): void {
    if (this.publishing()) {
      return;
    }
    this.publishing.set(true);
    this.api
      .publishTerms()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (publiee) => {
          this.publishing.set(false);
          this.confirmPublishOpen.set(false);
          this.applyState({ publiee, brouillon: null });
          this.noticeKey.set('admin.terms.notices.published');
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  dateTime(iso: string | null | undefined): string | null {
    return formatDateTime(iso ?? null, this.currentLang());
  }

  private applyState(state: TermsState): void {
    this.state.set(state);
    this.form.set(termsFormFrom(state.brouillon?.contenus ?? state.publiee?.contenus));
    this.dirty.set(false);
    this.editing.set(state.brouillon !== null || state.publiee === null);
  }

  private fail(error: unknown): void {
    this.saving.set(false);
    this.publishing.set(false);
    this.confirmPublishOpen.set(false);
    this.errorKey.set(adminContentErrorKey(error));
  }
}
