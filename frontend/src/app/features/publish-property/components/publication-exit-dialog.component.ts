import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ActionButtonComponent } from '../../../shared/ui/action-button/action-button.component';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { PublicationExit } from '../utils/publication-exit.guard';

@Component({
  selector: 'app-publication-exit-dialog',
  imports: [ModalComponent, ActionButtonComponent, TranslatePipe],
  template: `
    <app-modal
      [open]="exit.open()"
      titleKey="publishProperty.exit.title"
      descriptionKey="publishProperty.exit.description"
      [closeDisabled]="exit.saving()"
      (closeRequested)="exit.stay()"
    >
      @if (exit.failed()) {
        <p role="alert">{{ 'publishProperty.exit.error' | translate }}</p>
      }
      @if (exit.titleRequired() && !exit.saved()) {
        <form class="exit-title-form" (submit)="$event.preventDefault(); exit.save()">
          <label for="publication-exit-title">{{ 'publishProperty.exit.titleLabel' | translate }}</label>
          <input
            id="publication-exit-title"
            type="text"
            maxlength="150"
            required
            data-modal-initial-focus
            [value]="exit.draftTitle()"
            [disabled]="exit.saving()"
            [placeholder]="'publishProperty.exit.titlePlaceholder' | translate"
            (input)="exit.setDraftTitle($any($event.target).value)"
          />
        </form>
      }
      @if (exit.saved()) {
        <p role="status">{{ 'publishProperty.states.changesSaved' | translate }}</p>
      }
      <div modal-footer>
        <app-action-button labelKey="publishProperty.exit.stay" variant="secondary"
          [disabled]="exit.saving()" (actionRequested)="exit.stay()" />
        <app-action-button labelKey="publishProperty.exit.discard" variant="danger"
          [disabled]="exit.saving()" (actionRequested)="exit.discard()" />
        <app-action-button labelKey="publishProperty.exit.save"
          [disabled]="!exit.canSave()" [loading]="exit.saving()" (actionRequested)="exit.save()" />
      </div>
    </app-modal>
  `,
  styles: [`
    .exit-title-form { display: grid; gap: .5rem; margin-block: 1rem; }
    .exit-title-form label { font-weight: 600; }
    .exit-title-form input { padding: .75rem; border: 1px solid #cbd5e1; border-radius: .5rem; font: inherit; }
    [modal-footer] { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: .75rem; }
  `],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicationExitDialogComponent {
  protected readonly exit = inject(PublicationExit);
}
