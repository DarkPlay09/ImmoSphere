import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { PublicationWorkspaceApi } from '../data-access/publication-workspace.api';
import { PublishPropertyApiService } from '../data-access/publish-property-api.service';
import { missingFieldLabelKey, missingFieldStepKey } from '../utils/publication-readiness';

@Component({
  selector: 'app-publication-save-validation',
  imports: [TranslatePipe],
  template: `
    @if (fields().length) {
      <section role="alert">
        <strong>{{ 'publishProperty.publicationStep.readiness.incomplete' | translate }}</strong>
        <p>{{ 'publishProperty.publicationStep.readiness.missing' | translate }}</p>
        <ul>
          @for (field of fields(); track field) {
            <li>
              <span>{{ labelKey(field) | translate }}</span>
              <small>{{ stepKey(field) | translate }}</small>
            </li>
          }
        </ul>
      </section>
    }
  `,
  styles: `
    section {
      margin: 0 0 22px;
      padding: 15px 18px;
      border: 1px solid #ead8b0;
      border-radius: 10px;
      background: #fff9e8;
      color: #6d5627;
    }
    p { margin: 4px 0 0; }
    ul { display: grid; gap: 7px; padding: 0; margin: 12px 0 0; list-style: none; }
    li {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 4px 18px;
      padding: 8px 10px;
      border-radius: 7px;
      background: rgba(255, 255, 255, 0.65);
    }
    small { font-weight: 700; }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicationSaveValidationComponent {
  private readonly api = inject(PublishPropertyApiService);
  protected readonly fields = this.api instanceof PublicationWorkspaceApi
    ? this.api.saveValidationFields
    : () => [];
  protected readonly labelKey = missingFieldLabelKey;
  protected readonly stepKey = missingFieldStepKey;
}
