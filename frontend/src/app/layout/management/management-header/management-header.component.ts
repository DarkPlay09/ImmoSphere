import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import {
  AuthSessionService,
  type AuthenticatedUser,
} from '../../../features/auth/data-access/auth-session.service';
import { AccountMenuComponent } from '../../../shared/auth/components/account-menu/account-menu.component';
import { AvatarComponent } from '../../../shared/ui/avatar/avatar.component';
import { LanguagePickerComponent } from '../../language-picker/language-picker.component';

@Component({
  selector: 'app-management-header',
  standalone: true,
  imports: [RouterLink, TranslatePipe, LanguagePickerComponent, AvatarComponent, AccountMenuComponent],
  templateUrl: './management-header.component.html',
  styleUrl: './management-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagementHeaderComponent {
  private readonly session = inject(AuthSessionService, { optional: true });

  readonly spaceLabelKey = input.required<string>();
  readonly homeRoute = input('/');
  readonly profileName = input.required<string>();
  readonly roleKey = input<string | null>(null);
  readonly photoUrl = input<string | null>(null);
  readonly user = input<AuthenticatedUser | null | undefined>(undefined);
  readonly menuExpanded = input(false);
  readonly interactiveProfile = input(true);
  readonly showLogout = input(true);
  readonly logoutPending = input(false);
  readonly logoutFailed = input(false);

  readonly menuToggleRequested = output<void>();
  readonly logoutRequested = output<void>();

  readonly effectiveUser = computed(() => {
    const explicit = this.user();
    return explicit !== undefined ? explicit : (this.session?.user() ?? null);
  });

  readonly effectivePhotoUrl = computed(
    () => this.photoUrl() ?? this.effectiveUser()?.photoUrl ?? null,
  );

  toggleMobileMenu(): void {
    this.menuToggleRequested.emit();
  }
}
