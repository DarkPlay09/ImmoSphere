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
      @if (exit.saved()) {
        <p role="status">{{ 'publishProperty.states.changesSaved' | translate }}</p>
      }
      <div modal-footer>
        <app-action-button labelKey="publishProperty.exit.stay" variant="secondary"
          [disabled]="exit.saving()" (actionRequested)="exit.stay()" />
        <app-action-button labelKey="publishProperty.exit.discard" variant="danger"
          [disabled]="exit.saving()" (actionRequested)="exit.discard()" />
        <app-action-button labelKey="publishProperty.exit.save"
          [loading]="exit.saving()" (actionRequested)="exit.save()" />
      </div>
    </app-modal>
  `,
  styles: ['[modal-footer] { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: .75rem; }'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PublicationExitDialogComponent {
  protected readonly exit = inject(PublicationExit);
}
