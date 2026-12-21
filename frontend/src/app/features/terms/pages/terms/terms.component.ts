import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { Observable, catchError, map, of, startWith, switchMap } from 'rxjs';

import { RichTextDisplayComponent } from '../../../../shared/rich-text/components/rich-text-display/rich-text-display.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';
import { PublishedTerms, TermsService } from '../../data-access/terms.service';

const NOT_FOUND_STATUS = 404;

type TermsView =
  | { readonly status: 'loading' }
  | { readonly status: 'ready'; readonly terms: PublishedTerms }
  | { readonly status: 'error'; readonly messageKey: string };

/** Clé du message d'erreur : aucune version publiée (404) ou chargement impossible. */
export function termsErrorKey(error: unknown): string {
  return error instanceof HttpErrorResponse && error.status === NOT_FOUND_STATUS
    ? 'terms.notPublished'
    : 'terms.loadFailed';
}

/** Découpe le texte en paragraphes (lignes vides) pour un affichage lisible, sans interpréter de HTML. */
export function termsParagraphs(content: string): readonly string[] {
  return content
    .split(/\r?\n\s*\r?\n/)
    .map((paragraph) => paragraph.trim())
    .filter((paragraph) => paragraph.length > 0);
}

/**
 * Page publique « Conditions d'utilisation » (UC 36), accessible depuis le pied de page.
 * Affiche la dernière version publiée dans la langue active ; le texte est rechargé au changement de langue.
 */
@Component({
  selector: 'app-terms',
  standalone: true,
  imports: [RouterLink, TranslatePipe, LoadingStateComponent, RichTextDisplayComponent],
  templateUrl: './terms.component.html',
  styleUrl: './terms.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TermsComponent {
  private readonly termsService = inject(TermsService);
  private readonly translate = inject(TranslateService);

  readonly view = toSignal(
    this.translate.onLangChange.pipe(
      map((event) => event.lang),
      startWith(this.translate.getCurrentLang() || 'fr'),
      switchMap((lang) => this.load(lang)),
    ),
    { initialValue: { status: 'loading' } as TermsView },
  );

  readonly paragraphs = computed(() => {
    const current = this.view();
    return current.status === 'ready' ? termsParagraphs(current.terms.contenu) : [];
  });

  readonly content = computed(() => {
    const current = this.view();
    return current.status === 'ready' ? current.terms.contenu : '';
  });

  readonly errorKey = computed(() => {
    const current = this.view();
    return current.status === 'error' ? current.messageKey : '';
  });

  readonly publicationDate = computed(() => {
    const current = this.view();
    if (current.status !== 'ready') {
      return null;
    }
    return new Intl.DateTimeFormat(this.translate.getCurrentLang() || 'fr', { dateStyle: 'long' }).format(
      new Date(current.terms.datePublicationUtc),
    );
  });

  private load(lang: string): Observable<TermsView> {
    return this.termsService.getPublished(lang).pipe(
      map((terms): TermsView => ({ status: 'ready', terms })),
      catchError((error: unknown) => of<TermsView>({ status: 'error', messageKey: termsErrorKey(error) })),
      startWith<TermsView>({ status: 'loading' }),
    );
  }
}
