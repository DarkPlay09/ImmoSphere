import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

/** Note d'information de la fenêtre « Ajouter un agent » (maquette 336:4784) : rattachement et notification. */
@Component({
  selector: 'app-agency-add-agent-note',
  standalone: true,
  imports: [TranslatePipe],
  templateUrl: './agency-add-agent-note.component.html',
  styleUrl: './agency-add-agent-note.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgencyAddAgentNoteComponent {
  readonly agencyName = input.required<string>();
}
