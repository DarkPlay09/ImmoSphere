import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { RichTextDisplayComponent } from '../../../../shared/rich-text/components/rich-text-display/rich-text-display.component';
import { parseRichText } from '../../../../shared/rich-text/rich-text.parser';
import { Agence } from '../../models/agence.model';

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
  return parseRichText(source, false).length > 0 || (agence.highlights?.length ?? 0) > 0;
}

/** Section « À propos » : présentation structurée (titres, liens, vidéos YouTube) et encarts. */
@Component({
  selector: 'app-agence-about',
  standalone: true,
  imports: [TranslatePipe, RichTextDisplayComponent],
  templateUrl: './agence-about.component.html',
  styleUrl: './agence-about.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceAboutComponent {
  readonly agence = input.required<Agence>();

  readonly sourceText = computed(() => agenceAboutSourceText(this.agence()));
  readonly hasText = computed(() => parseRichText(this.sourceText(), false).length > 0);
}
