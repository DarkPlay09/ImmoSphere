import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, map, of, switchMap, tap } from 'rxjs';

import type { LanguageCode } from '../../../../core/i18n/language.model';

import { AlertComponent } from '../../../../shared/ui/alert/alert.component';
import { ConfirmDialogComponent } from '../../../../shared/ui/confirm-dialog/confirm-dialog.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PaginationComponent } from '../../../../shared/ui/pagination/pagination.component';
import type { PaginationState } from '../../../../shared/ui/pagination/pagination.model';
import { AdminFaqFormDialogComponent } from '../../components/admin-faq-form-dialog/admin-faq-form-dialog.component';
import { AdminContentApiService } from '../../data-access/admin-content-api.service';
import type { AdminFaqFilters, AdminFaqPage, AdminFaqQuestion } from '../../models/admin-content.model';
import { adminContentErrorKey, filledLanguages } from '../admin-content-view';

export const ADMIN_FAQ_SEARCH_DEBOUNCE_MS = 300;
export const ADMIN_FAQ_PAGE_SIZE = 10;

type LoadResult = { page: AdminFaqPage } | { errorKey: string };

/** Formulaire ouvert : création (question null) ou modification d'une question existante. */
interface FormState {
  readonly question: AdminFaqQuestion | null;
}

/**
 * Page « FAQ » de l'espace administrateur (UC 38) : recherche, filtre par catégorie,
 * ajout, modification et suppression des questions dans les quatre langues.
 */
@Component({
  selector: 'app-admin-faq-page',
  standalone: true,
  imports: [
    TranslatePipe,
    AlertComponent,
    ConfirmDialogComponent,
    EmptyStateComponent,
    LoadingStateComponent,
    PaginationComponent,
    AdminFaqFormDialogComponent,
  ],
  templateUrl: './admin-faq-page.component.html',
  styleUrl: './admin-faq-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminFaqPageComponent {
  private readonly api = inject(AdminContentApiService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly currentLang = toSignal(this.translate.onLangChange.pipe(map((event) => event.lang)), {
    initialValue: this.translate.getCurrentLang() || 'fr',
  });

  readonly queryText = signal('');
  readonly filters = signal<AdminFaqFilters>({ query: '', categorie: '', page: 1, pageSize: ADMIN_FAQ_PAGE_SIZE });
  readonly loading = signal(true);
  readonly errorKey = signal<string | null>(null);
  readonly noticeKey = signal<string | null>(null);
  readonly pageData = signal<AdminFaqPage>({
    elements: [],
    total: 0,
    page: 1,
    taillePage: ADMIN_FAQ_PAGE_SIZE,
    totalPages: 1,
    categories: [],
  });

  readonly form = signal<FormState | null>(null);
  readonly toDelete = signal<AdminFaqQuestion | null>(null);
  readonly deleting = signal(false);
  readonly deleteErrorKey = signal<string | null>(null);

  readonly questions = computed(() => this.pageData().elements);
  readonly deleteQuestionText = computed(() => {
    const question = this.toDelete();
    return question ? this.questionText(question) : '';
  });

  private readonly typedQueries = new Subject<string>();
  private readonly reloadCounter = signal(0);
  private readonly request = computed(() => ({ filters: this.filters(), attempt: this.reloadCounter() }));

  constructor() {
    this.typedQueries
      .pipe(debounceTime(ADMIN_FAQ_SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((query) => this.filters.update((current) => ({ ...current, query: query.trim(), page: 1 })));

    toObservable(this.request)
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.errorKey.set(null);
        }),
        switchMap(({ filters }) => this.load(filters)),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.applyResult(result));
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.queryText.set(value);
    this.typedQueries.next(value);
  }

  onCategoryChange(event: Event): void {
    const categorie = (event.target as HTMLSelectElement).value;
    this.filters.update((current) => ({ ...current, categorie, page: 1 }));
  }

  onPaginationChange(state: PaginationState): void {
    this.filters.update((current) => ({ ...current, page: state.page, pageSize: state.pageSize }));
  }

  retry(): void {
    this.reloadCounter.update((n) => n + 1);
  }

  openCreate(): void {
    this.noticeKey.set(null);
    this.form.set({ question: null });
  }

  openEdit(question: AdminFaqQuestion): void {
    this.noticeKey.set(null);
    this.form.set({ question });
  }

  onSaved(): void {
    const created = this.form()?.question === null;
    this.form.set(null);
    this.noticeKey.set(created ? 'admin.faq.notices.created' : 'admin.faq.notices.updated');
    this.retry();
  }

  askDelete(question: AdminFaqQuestion): void {
    this.noticeKey.set(null);
    this.deleteErrorKey.set(null);
    this.toDelete.set(question);
  }

  confirmDelete(): void {
    const question = this.toDelete();
    if (!question || this.deleting()) {
      return;
    }
    this.deleting.set(true);
    this.api
      .deleteFaq(question.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.afterDelete('admin.faq.notices.deleted'),
        error: (error: unknown) => {
          this.afterDelete(null);
          this.deleteErrorKey.set(adminContentErrorKey(error));
        },
      });
  }

  questionText(question: AdminFaqQuestion): string {
    return this.localizedText(question)?.question ?? '';
  }

  answerText(question: AdminFaqQuestion): string {
    return this.localizedText(question)?.reponse ?? '';
  }

  private localizedText(question: AdminFaqQuestion) {
    const lang = this.currentLang() as LanguageCode;
    return question.textes[lang] ?? question.textes.fr;
  }

  categoryKey(code: string | null): string {
    return code ? `faq.categories.${code}` : 'faq.otherCategory';
  }

  languages(question: AdminFaqQuestion): readonly string[] {
    return filledLanguages(question.textes);
  }

  private afterDelete(noticeKey: string | null): void {
    this.deleting.set(false);
    this.toDelete.set(null);
    this.noticeKey.set(noticeKey);
    this.retry();
  }

  private load(filters: AdminFaqFilters): Observable<LoadResult> {
    return this.api.getFaq(filters).pipe(
      map((page): LoadResult => ({ page })),
      catchError((error: unknown) => of<LoadResult>({ errorKey: adminContentErrorKey(error) })),
    );
  }

  private applyResult(result: LoadResult): void {
    this.loading.set(false);
    if ('errorKey' in result) {
      this.errorKey.set(result.errorKey);
      this.pageData.update((current) => ({ ...current, elements: [], total: 0, totalPages: 1 }));
    } else {
      this.pageData.set(result.page);
    }
  }
}
