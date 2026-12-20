import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

import { Agence } from '../../models/agence.model';

/** Extrait les paragraphes non vides à afficher dans « À propos » (`about`, sinon `description`). */
export function agenceAboutParagraphs(agence: Agence): string[] {
  const about = (agence.about ?? []).map((paragraph) => paragraph.trim()).filter(Boolean);
  if (about.length > 0) {
    return about;
  }

  const description = agence.description?.trim() ?? '';
  return description ? [description] : [];
}

/** Indique si la section « À propos » a au moins un paragraphe ou un point fort à afficher. */
export function hasAgenceAboutContent(agence: Agence): boolean {
  return agenceAboutParagraphs(agence).length > 0 || (agence.highlights?.length ?? 0) > 0;
}

/** Section « À propos » : présentation et encarts. */
@Component({
  selector: 'app-agence-about',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agence-about.component.html',
  styleUrl: './agence-about.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgenceAboutComponent {
  readonly agence = input.required<Agence>();

  readonly paragraphs = computed(() => agenceAboutParagraphs(this.agence()));
}
