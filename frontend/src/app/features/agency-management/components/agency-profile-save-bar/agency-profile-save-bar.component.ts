import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

/**
 * Barre « Modifications non enregistrées » collée en bas de « Mon profil » (maquette 336:6774).
 * Placée dans le formulaire : « Enregistrer les modifications » le soumet, « Annuler » est signalé au parent.
 */
@Component({
  selector: 'app-agency-profile-save-bar',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-profile-save-bar.component.html',
  styleUrl: './agency-profile-save-bar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyProfileSaveBarComponent {
  readonly saving = input(false);
  readonly cancelRequested = output<void>();
}
