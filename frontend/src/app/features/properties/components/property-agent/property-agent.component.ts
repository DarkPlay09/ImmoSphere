import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

@Component({
  selector: 'app-property-agent',
  imports: [TranslatePipe],
  templateUrl: './property-agent.component.html',
  styleUrl: './property-agent.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PropertyAgentComponent {
  readonly contactEmail = input<string | null>(null);

  readonly mailtoHref = computed(() => {
    const email = this.contactEmail()?.trim();

    return email ? `mailto:${email}` : null;
  });
}
