import type { AuthenticatedUser } from '../../../features/auth/data-access/auth-session.service';

export type UserMenuSpaceId = 'profile' | 'personal' | 'professional';

export interface UserMenuLink {
  readonly id: UserMenuSpaceId;
  readonly route: string;
  readonly labelKey: string;
  readonly icon: string;
  readonly isCurrent: boolean;
  readonly ariaCurrent: 'page' | 'true' | null;
}

const AGENCY_ROLES = new Set(['Agent immobilier', 'Agent gestionnaire']);
const PROFILE_ROUTES = new Set(['/account/profile', '/agency/profile', '/admin/profile']);

function stripUrlSuffix(url: string): string {
  const path = url.split(/[?#]/)[0] || '/';
  return path.length > 1 && path.endsWith('/') ? path.slice(0, -1) : path;
}

function isInPathPrefix(path: string, prefix: string): boolean {
  return path === prefix || path.startsWith(`${prefix}/`);
}

function resolveProfileRoute(user: AuthenticatedUser): string {
  if (user.role === 'Administrateur') {
    return '/admin/profile';
  }
  if (user.role && AGENCY_ROLES.has(user.role) && user.hasAgency === true) {
    return '/agency/profile';
  }
  return '/account/profile';
}

function resolveProfessionalRoute(user: AuthenticatedUser): string | null {
  if (user.role === 'Administrateur') {
    return '/admin';
  }
  if (user.role && AGENCY_ROLES.has(user.role)) {
    return user.hasAgency === true ? '/agency' : null;
  }
  if (user.role === 'Notaire') {
    return user.isVerified === true ? '/notary' : null;
  }
  return null;
}

/**
 * Construit les entrées du menu utilisateur selon le rôle, l'état du compte et l'URL courante.
 * N'inclut un espace professionnel que lorsque les gardes de route autorisent effectivement l'accès.
 */
export function resolveUserMenuLinks(
  user: AuthenticatedUser | null,
  currentUrl: string,
): readonly UserMenuLink[] {
  if (!user) {
    return [];
  }

  const path = stripUrlSuffix(currentUrl);
  const profileRoute = resolveProfileRoute(user);
  const professionalRoute = resolveProfessionalRoute(user);

  const isOnProfile = PROFILE_ROUTES.has(path);
  const isInPersonal = isInPathPrefix(path, '/account') && !isOnProfile;
  const isInProfessional =
    professionalRoute !== null && isInPathPrefix(path, professionalRoute) && !isOnProfile;

  const links: UserMenuLink[] = [
    {
      id: 'profile',
      route: profileRoute,
      labelKey: 'navbar.userMenu.profile',
      icon: 'person',
      isCurrent: isOnProfile,
      ariaCurrent: isOnProfile ? 'page' : null,
    },
    {
      id: 'personal',
      route: '/account',
      labelKey: 'navbar.userMenu.personalSpace',
      icon: 'home',
      isCurrent: isInPersonal,
      ariaCurrent: isInPersonal ? 'true' : null,
    },
  ];

  if (professionalRoute) {
    links.push({
      id: 'professional',
      route: professionalRoute,
      labelKey: 'navbar.userMenu.professionalSpace',
      icon: 'work',
      isCurrent: isInProfessional,
      ariaCurrent: isInProfessional ? 'true' : null,
    });
  }

  return links;
}
