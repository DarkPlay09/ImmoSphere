import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { DomSanitizer, type SafeResourceUrl } from '@angular/platform-browser';
import { TranslatePipe } from '@ngx-translate/core';

import type { RichTextBlock } from '../../rich-text.model';
import { isAllowedRichTextYouTubeEmbedUrl, parseRichText } from '../../rich-text.parser';

/**
 * Affichage structuré et sécurisé du texte riche (M6 / D3 / D4).
 * N'utilise jamais `innerHTML` : rend des éléments Angular typés, des cartes d'aperçu
 * pour les liens externes (`rel="noopener noreferrer"`) et des vignettes YouTube cliquables
 * chargeant `youtube-nocookie` à la demande (zéro requête serveur).
 */
@Component({
  selector: 'app-rich-text-display',
  standalone: true,
  imports: [NgTemplateOutlet, TranslatePipe],
  templateUrl: './rich-text-display.component.html',
  styleUrl: './rich-text-display.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RichTextDisplayComponent {
  private readonly sanitizer = inject(DomSanitizer);

  readonly content = input<string>('');
  readonly allowColors = input(false);

  private readonly playingVideoIds = signal<ReadonlySet<string>>(new Set());

  readonly blocks = computed<readonly RichTextBlock[]>(() =>
    parseRichText(this.content() ?? '', this.allowColors()),
  );

  isPlaying(videoId: string): boolean {
    return this.playingVideoIds().has(videoId);
  }

  playVideo(videoId: string): void {
    this.playingVideoIds.update((set) => new Set([...set, videoId]));
  }

  safeEmbedUrl(embedUrl: string): SafeResourceUrl | null {
    const withAutoplay = `${embedUrl}?autoplay=1`;
    if (!isAllowedRichTextYouTubeEmbedUrl(withAutoplay)) {
      return null;
    }
    return this.sanitizer.bypassSecurityTrustResourceUrl(withAutoplay);
  }
}
