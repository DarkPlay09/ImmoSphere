import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';

import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';

import { LanguagePickerComponent } from '../../language-picker/language-picker.component';
import { getProfileInitials } from '../../../shared/utils/profile-initials';

@Component({
  selector: 'app-management-header',
  standalone: true,

  imports: [RouterLink, TranslatePipe, LanguagePickerComponent],

  templateUrl: './management-header.component.html',
  styleUrl: './management-header.component.scss',

  changeDetection: ChangeDetectionStrategy.OnPush,

  host: {
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class ManagementHeaderComponent {
  // ==========================================
  // INFORMATIONS DE L'ESPACE
  // ==========================================

  readonly spaceLabelKey = input.required<string>();

  readonly homeRoute = input('/');

  // ==========================================
  // INFORMATIONS DU PROFIL
  // ==========================================

  readonly profileName = input.required<string>();

  readonly profileRoleKey = input<string | null>(null);

  // ==========================================
  // MENU MOBILE
  // ==========================================

  readonly menuExpanded = input(false);

  readonly menuToggleRequested = output<void>();

  // ==========================================
  // ACTIONS DU PROFIL
  // ==========================================

  readonly profileRequested = output<void>();

  readonly logoutRequested = output<void>();

  // ==========================================
  // ÉTAT DU MENU DÉROULANT
  // ==========================================

  readonly profileMenuOpen = signal(false);

  private readonly profileArea = viewChild<ElementRef<HTMLElement>>('profileArea');

  // ==========================================
  // INITIALES DU PROFIL
  // ==========================================

  readonly initials = computed(() => getProfileInitials(this.profileName()));

  // ==========================================
  // GESTION DU MENU
  // ==========================================

  toggleProfileMenu(): void {
    this.profileMenuOpen.update((open) => !open);
  }

  closeProfileMenu(): void {
    this.profileMenuOpen.set(false);
  }

  onDocumentClick(event: MouseEvent): void {
    if (!this.profileMenuOpen()) {
      return;
    }

    const area = this.profileArea()?.nativeElement;
    const target = event.target;

    if (area && target instanceof Node && !area.contains(target)) {
      this.closeProfileMenu();
    }
  }

  onEscape(event: Event, trigger: HTMLButtonElement): void {
    if (!this.profileMenuOpen()) {
      return;
    }

    event.preventDefault();
    event.stopPropagation();

    this.closeProfileMenu();

    trigger.focus();
  }

  // ==========================================
  // ÉVÉNEMENTS TRANSMIS AU PARENT
  // ==========================================

  toggleMobileMenu(): void {
    this.closeProfileMenu();

    this.menuToggleRequested.emit();
  }

  requestProfile(trigger: HTMLButtonElement): void {
    this.closeProfileMenu();

    trigger.focus();

    this.profileRequested.emit();
  }

  requestLogout(trigger: HTMLButtonElement): void {
    this.closeProfileMenu();

    trigger.focus();

    this.logoutRequested.emit();
  }
}
