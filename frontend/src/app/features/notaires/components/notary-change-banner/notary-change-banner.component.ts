import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { AvatarComponent } from '../../../../shared/ui/avatar/avatar.component';
import { LoadingStateComponent } from '../../../../shared/ui/loading-state/loading-state.component';

import { NotaryChangeContextService } from '../../data-access/notary-change-context.service';

@Component({
  selector: 'app-notary-change-banner',
  standalone: true,
  imports: [RouterLink, TranslatePipe, AvatarComponent, LoadingStateComponent],
  templateUrl: './notary-change-banner.component.html',
  styleUrl: './notary-change-banner.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotaryChangeBannerComponent {
  readonly change = inject(NotaryChangeContextService);
}
