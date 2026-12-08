import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { LanguagePickerComponent } from '../../language-picker/language-picker.component';
import { AvatarComponent } from '../../../shared/ui/avatar/avatar.component';

@Component({
  selector: 'app-management-header',
  standalone: true,
  imports: [RouterLink, TranslatePipe, LanguagePickerComponent, AvatarComponent],
  templateUrl: './management-header.component.html',
  styleUrl: './management-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementHeaderComponent {
  readonly spaceLabelKey = input.required<string>();
  readonly homeRoute = input('/');
  readonly profileName = input.required<string>();
  readonly roleKey = input<string | null>(null);
  readonly menuExpanded = input(false);

  readonly menuToggleRequested = output<void>();

  toggleMobileMenu(): void {
    this.menuToggleRequested.emit();
  }
}
