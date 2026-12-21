import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import {
  RICH_TEXT_COLORS,
  type RichTextBlockStyle,
  type RichTextColorCode,
  type RichTextInlineStyle,
} from '../../rich-text.model';
import {
  applyBlockStyleToSelection,
  applyColorToSelection,
  detectActiveBlockStyle,
  detectActiveInlineStyles,
  insertLinkAtSelection,
  toggleInlineStyleOnSelection,
} from '../../rich-text.parser';
import { RichTextDisplayComponent } from '../rich-text-display/rich-text-display.component';

/**
 * Éditeur de texte riche maison sans dépendance externe (M6 / D3 / D4) :
 * - Barre d'outils fixe (clavier & mobile) + barre flottante contextuelle sur sélection ;
 * - Styles Normal / Titre / Sous-titre, insertion de lien et palette de couleurs (CGU uniquement) ;
 * - Aperçu en direct synchronisé (y compris vignettes YouTube et cartes d'aperçu de liens).
 */
@Component({
  selector: 'app-rich-text-editor',
  standalone: true,
  imports: [TranslatePipe, RichTextDisplayComponent],
  templateUrl: './rich-text-editor.component.html',
  styleUrl: './rich-text-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RichTextEditorComponent {
  private readonly textareaRef = viewChild<ElementRef<HTMLTextAreaElement>>('editorTextarea');

  readonly value = input<string>('');
  readonly inputId = input<string>('rich-text-editor-input');
  readonly rows = input<number>(6);
  readonly maxLength = input<number>(2000);
  readonly placeholder = input<string>('');
  readonly allowColors = input<boolean>(false);
  readonly disabled = input<boolean>(false);
  readonly invalid = input<boolean>(false);
  readonly describedBy = input<string | null>(null);

  readonly valueChange = output<string>();
  readonly blurred = output<void>();

  readonly colors = RICH_TEXT_COLORS;
  readonly activeStyle = signal<RichTextBlockStyle>('normal');
  readonly activeBold = signal(false);
  readonly activeItalic = signal(false);
  readonly hasSelection = signal(false);
  readonly colorMenuOpen = signal(false);
  readonly linkBarOpen = signal(false);
  readonly linkUrl = signal('');
  readonly linkLabel = signal('');
  readonly linkErrorKey = signal<string | null>(null);

  readonly hasContent = computed(() => (this.value() ?? '').trim().length > 0);
  readonly charCount = computed(() => (this.value() ?? '').length);

  onInput(event: Event): void {
    const next = (event.target as HTMLTextAreaElement).value;
    this.valueChange.emit(next);
    this.syncSelectionState();
  }

  onSelectionChange(): void {
    this.syncSelectionState();
  }

  onKeydown(event: KeyboardEvent): void {
    if (this.disabled()) {
      return;
    }

    if ((event.ctrlKey || event.metaKey) && !event.altKey) {
      const key = event.key.toLowerCase();
      if (key === 'b') {
        event.preventDefault();
        this.toggleInline('bold');
        return;
      }
      if (key === 'i') {
        event.preventDefault();
        this.toggleInline('italic');
        return;
      }
      if (key === 'k') {
        event.preventDefault();
        this.openLinkBar();
        return;
      }
    }

    if ((event.ctrlKey || event.metaKey) && event.altKey) {
      if (event.key === '0') {
        event.preventDefault();
        this.applyStyle('normal');
      } else if (event.key === '1') {
        event.preventDefault();
        this.applyStyle('heading');
      } else if (event.key === '2') {
        event.preventDefault();
        this.applyStyle('subheading');
      }
    }
  }

  applyStyle(style: RichTextBlockStyle): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area || this.disabled()) {
      return;
    }

    const res = applyBlockStyleToSelection(
      this.value(),
      area.selectionStart,
      area.selectionEnd,
      style,
    );
    this.commitEdit(res.value, res.selectionStart, res.selectionEnd);
    this.activeStyle.set(style);
  }

  toggleInline(style: RichTextInlineStyle): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area || this.disabled()) {
      return;
    }

    const res = toggleInlineStyleOnSelection(
      this.value(),
      area.selectionStart,
      area.selectionEnd,
      style,
    );
    this.commitEdit(res.value, res.selectionStart, res.selectionEnd);
  }

  toggleColorMenu(): void {
    if (this.disabled() || !this.allowColors()) {
      return;
    }
    this.linkBarOpen.set(false);
    this.colorMenuOpen.update((open) => !open);
  }

  applyColor(color: RichTextColorCode): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area || this.disabled() || !this.allowColors()) {
      return;
    }

    const res = applyColorToSelection(
      this.value(),
      area.selectionStart,
      area.selectionEnd,
      color,
    );
    this.colorMenuOpen.set(false);
    this.commitEdit(res.value, res.selectionStart, res.selectionEnd);
  }

  openLinkBar(): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area || this.disabled()) {
      return;
    }

    this.colorMenuOpen.set(false);
    const selected = this.value().slice(area.selectionStart, area.selectionEnd).trim();
    this.linkLabel.set(/^https?:\/\//i.test(selected) ? '' : selected);
    this.linkUrl.set(/^https?:\/\//i.test(selected) ? selected : '');
    this.linkErrorKey.set(null);
    this.linkBarOpen.set(true);
  }

  closeLinkBar(): void {
    this.linkBarOpen.set(false);
    this.linkErrorKey.set(null);
  }

  onLinkUrlInput(event: Event): void {
    this.linkUrl.set((event.target as HTMLInputElement).value);
    this.linkErrorKey.set(null);
  }

  onLinkLabelInput(event: Event): void {
    this.linkLabel.set((event.target as HTMLInputElement).value);
  }

  confirmLink(): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area || this.disabled()) {
      return;
    }

    const result = insertLinkAtSelection(
      this.value(),
      area.selectionStart,
      area.selectionEnd,
      this.linkUrl(),
      this.linkLabel(),
    );

    if (!result) {
      this.linkErrorKey.set('richText.editor.invalidLink');
      return;
    }

    this.linkBarOpen.set(false);
    this.linkUrl.set('');
    this.linkLabel.set('');
    this.linkErrorKey.set(null);
    this.commitEdit(result.value, result.selectionStart, result.selectionEnd);
  }

  private commitEdit(nextValue: string, selectionStart: number, selectionEnd: number): void {
    const clamped = nextValue.slice(0, this.maxLength());
    this.valueChange.emit(clamped);

    queueMicrotask(() => {
      const area = this.textareaRef()?.nativeElement;
      if (!area) {
        return;
      }
      area.focus();
      area.setSelectionRange(
        Math.min(selectionStart, clamped.length),
        Math.min(selectionEnd, clamped.length),
      );
      this.syncSelectionState();
    });
  }

  private syncSelectionState(): void {
    const area = this.textareaRef()?.nativeElement;
    if (!area) {
      return;
    }
    this.hasSelection.set(area.selectionEnd > area.selectionStart);
    this.activeStyle.set(detectActiveBlockStyle(area.value, area.selectionStart));
    const inlineStyles = detectActiveInlineStyles(area.value, area.selectionStart, area.selectionEnd);
    this.activeBold.set(inlineStyles.bold);
    this.activeItalic.set(inlineStyles.italic);
  }
}
