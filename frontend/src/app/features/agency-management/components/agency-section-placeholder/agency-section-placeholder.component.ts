import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { ManagementPageHeaderComponent } from '../../../../layout/management/management-page-header/management-page-header.component';
import { EmptyStateComponent } from '../../../../shared/ui/empty-state/empty-state.component';

/** Partie de l'espace de gestion dont le contenu viendra dans une prochaine US : titre et état vide. */
@Component({
  selector: 'app-agency-section-placeholder',
  standalone: true,
  imports: [ManagementPageHeaderComponent, EmptyStateComponent],
  template: `
    <app-management-page-header [titleKey]="titleKey()" />
    <app-empty-state titleKey="agencyManagement.placeholder.title" [descriptionKey]="descriptionKey()" />
  `,
  styles: `
    :host {
      display: grid;
      gap: 24px;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencySectionPlaceholderComponent {
  readonly titleKey = input.required<string>();
  readonly descriptionKey = input.required<string>();
}
