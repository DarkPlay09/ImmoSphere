import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { TranslatePipe } from '@ngx-translate/core';

import { Agence } from '../../models/agence.model';
import {
  AgenceDescriptionSegment,
  isAllowedYouTubeEmbedUrl,
  parseAgenceDescription,
} from '../../utils/agence-description.parser';

export type RenderedDescriptionBlock =
  | { readonly kind: 'heading'; readonly text: string }
  | { readonly kind: 'paragraph'; readonly segments: readonly AgenceDescriptionSegment[] }
  | { readonly kind: 'video'; readonly videoId: string; readonly safeEmbedUrl: SafeResourceUrl };

/** Extrait le texte source à afficher dans « À propos » (`about`, sinon `description`). */
export function agenceAboutSourceText(agence: Agence): string {
  const about = (agence.about ?? []).map((paragraph) => paragraph.trim()).filter(Boolean);
  if (about.length > 0) {
    return about.join('\n\n');
  }

  return agence.description?.trim() ?? '';
}

/** Indique si la section « À propos » a au moins un bloc de description ou un point fort à afficher. */
export function hasAgenceAboutContent(agence: Agence): boolean {
  const source = agenceAboutSourceText(agence);
  return parseAgenceDescription(source).length > 0 || (agence.highlights?.length ?? 0) > 0;
}

/** Section « À propos » : présentation structurée sans HTML libre et encarts. */
@Component({
  selector: 'app-agence-about',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agence-about.component.html',
  styleUrl: './agence-about.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceAboutComponent {
  private readonly sanitizer = inject(DomSanitizer);

  readonly agence = input.required<Agence>();

  readonly blocks = computed<RenderedDescriptionBlock[]>(() => {
    const parsed = parseAgenceDescription(agenceAboutSourceText(this.agence()));
    return parsed.flatMap<RenderedDescriptionBlock>((block) => {
      if (block.kind !== 'video') {
        return [block];
      }

      if (!isAllowedYouTubeEmbedUrl(block.embedUrl)) {
        return [];
      }

      return [
        {
          kind: 'video',
          videoId: block.videoId,
          // URL d'intégration YouTube nocookie construite par le parser après validation stricte de l'identifiant.
          safeEmbedUrl: this.sanitizer.bypassSecurityTrustResourceUrl(block.embedUrl),
        },
      ];
    });
  });
}
