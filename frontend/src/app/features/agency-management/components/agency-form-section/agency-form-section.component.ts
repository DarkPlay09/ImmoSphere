import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

/** Carte numérotée d'une section du formulaire (« SECTION 01 · … » puis le titre), comme la maquette. */
@Component({
  selector: 'app-agency-form-section',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-form-section.component.html',
  styleUrl: './agency-form-section.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyFormSectionComponent {
  readonly number = input.required<number>();
  readonly eyebrowKey = input.required<string>();
  readonly titleKey = input.required<string>();

  readonly titleId = computed(() => `agency-section-${this.number()}-title`);
  readonly numberLabel = computed(() => String(this.number()).padStart(2, '0'));
}
