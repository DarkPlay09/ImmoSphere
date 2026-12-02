// ==========================================
// PROFIL AFFICHÉ DANS LA SIDEBAR
// ==========================================

export interface ManagementSidebarProfile {
  name: string;
  roleKey: string;

  email?: string;
  phoneNumber?: string;
  editRoute?: string;
  editLabelKey?: string;

  subtitleKey?: string;
  imageSrc?: string;

  avatarShape?: 'circle' | 'square';

  verified?: boolean;
}

// ==========================================
// LIEN DE NAVIGATION
// ==========================================

export interface ManagementSidebarLink {
  id: string;
  labelKey: string;
  route: string | null;

  iconSrc?: string;

  exact?: boolean;
  disabled?: boolean;

  count?: number | null;

  badgeTone?: 'primary' | 'danger';
}

// ==========================================
// SECTION DE NAVIGATION
// ==========================================

export interface ManagementSidebarSection {
  id: string;
  titleKey: string;

  links: readonly ManagementSidebarLink[];
}
