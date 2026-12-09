import { Routes } from '@angular/router';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';
import { agencyManagerGuard } from './features/agency-management/guards/agency-manager.guard';
import { agencyMemberGuard } from './features/agency-management/guards/agency-member.guard';
import { authenticatedGuard } from './features/auth/guards/authenticated.guard';

import { isDevMode } from '@angular/core';

import { notaryManagementGuard } from './features/notary-management/guards/notary-management.guard';
import { adminGuard } from './features/admin/guards/admin.guard';

export const routes: Routes = [
  {
    path: 'inscription',
    redirectTo: 'register',
    pathMatch: 'full',
  },
  {
    path: 'verify-email',
    redirectTo: 'inscription/verification-email',
    pathMatch: 'full',
  },
  {
    path: 'inscription/verification-email',
    loadComponent: () =>
      import('./features/auth/pages/verify-email/verify-email.component').then(
        (m) => m.VerifyEmailComponent,
      ),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./features/auth/pages/register/register.component').then((m) => m.RegisterComponent),
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'forgot-password',
    loadComponent: () =>
      import('./features/auth/pages/forgot-password/forgot-password.component').then(
        (m) => m.ForgotPasswordComponent,
      ),
  },
  {
    path: 'forgot-password/confirmation',
    loadComponent: () =>
      import('./features/auth/pages/forgot-password-confirmation/forgot-password-confirmation.component').then(
        (m) => m.ForgotPasswordConfirmationComponent,
      ),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/pages/reset-password/reset-password.component').then(
        (m) => m.ResetPasswordComponent,
      ),
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'account',
    loadComponent: () =>
      import('./layout/account-layout/account-layout.component').then(
        (m) => m.AccountLayoutComponent,
      ),
    children: [
      {
        path: '',
        redirectTo: 'appointments',
        pathMatch: 'full',
      },
      {
        path: 'profile',
        loadComponent: () =>
          import('./features/profile/pages/my-profile/my-profile.component').then(
            (m) => m.MyProfileComponent,
          ),
      },
      {
        path: 'appointments',
        loadComponent: () =>
          import('./features/appointments/pages/my-appointments/my-appointments.component').then(
            (m) => m.MyAppointmentsComponent,
          ),
      },
      {
        path: 'reviews',
        loadComponent: () =>
          import('./features/mes-avis/pages/mes-avis/mes-avis-page.component').then(
            (m) => m.MesAvisPageComponent,
          ),
      },
      {
        path: 'properties/:id/disponibilites',
        loadComponent: () =>
          import('./features/properties/pages/property-availability/property-availability.component').then(
            (m) => m.PropertyAvailabilityComponent,
          ),
      },
      {
        path: 'properties',
        loadComponent: () =>
          import('./features/properties/pages/my-properties/my-properties.component').then(
            (m) => m.MyPropertiesComponent,
          ),
      },
      {
        path: 'subscription',
        loadComponent: () =>
          import('./features/profile/pages/account-subscription/account-subscription-page.component').then(
            (m) => m.AccountSubscriptionPageComponent,
          ),
      },
    ],
  },
  {
    // Espace agence (UC26) : tout agent d'une agence accède au tableau de bord, ses annonces, ses rendez-vous et son profil.
    path: 'agency',
    canActivate: [agencyMemberGuard],
    loadComponent: () =>
      import('./layout/agency-management-layout/agency-management-layout.component').then(
        (m) => m.AgencyManagementLayoutComponent,
      ),
    children: [
      {
        // Page d'accueil de l'espace : tableau de bord (US 26.9 et 26.11).
        path: '',
        pathMatch: 'full',
        loadComponent: () =>
          import('./features/agency-management/pages/agency-dashboard/agency-dashboard-page.component').then(
            (m) => m.AgencyDashboardPageComponent,
          ),
      },
      {
        path: 'properties',
        loadComponent: () =>
          import('./features/agency-management/pages/agency-listings/agency-listings-page.component').then(
            (m) => m.AgencyListingsPageComponent,
          ),
      },
      {
        path: 'appointments',
        loadComponent: () =>
          import('./features/agency-management/pages/agency-appointments/agency-appointments-page.component').then(
            (m) => m.AgencyAppointmentsPageComponent,
          ),
      },
      {
        // Page « Mon profil » (US 26.10), ouverte à l'agent simple comme au gestionnaire.
        path: 'profile',
        loadComponent: () =>
          import('./features/agency-management/pages/agency-my-profile/agency-my-profile-page.component').then(
            (m) => m.AgencyMyProfilePageComponent,
          ),
      },
      {
        // Pages d'administration de l'agence : réservées à l'agent gestionnaire.
        path: '',
        canActivate: [agencyManagerGuard],
        children: [
          {
            path: 'information',
            loadComponent: () =>
              import('./features/agency-management/pages/agency-information/agency-information-page.component').then(
                (m) => m.AgencyInformationPageComponent,
              ),
          },
          {
            path: 'team',
            loadComponent: () =>
              import('./features/agency-management/pages/agency-team/agency-team-page.component').then(
                (m) => m.AgencyTeamPageComponent,
              ),
          },
          {
            path: 'reviews',
            loadComponent: () =>
              import('./features/agency-management/pages/agency-reviews/agency-reviews-page.component').then(
                (m) => m.AgencyReviewsPageComponent,
              ),
          },
          {
            path: 'subscription',
            loadComponent: () =>
              import('./features/agency-management/pages/agency-subscription/agency-subscription-page.component').then(
                (m) => m.AgencySubscriptionPageComponent,
              ),
          },
        ],
      },
    ],
  },
  {
    path: '',
    component: MainLayoutComponent,
    children: [
      {
        path: 'agency-access-denied',
        loadComponent: () =>
          import('./features/agency-management/pages/agency-access-denied/agency-access-denied-page.component').then(
            (m) => m.AgencyAccessDeniedPageComponent,
          ),
      },
      {
        path: 'admin-access-denied',
        loadComponent: () =>
          import('./features/admin/pages/admin-access-denied/admin-access-denied-page.component').then(
            (m) => m.AdminAccessDeniedPageComponent,
          ),
      },
      {
        path: '',
        loadComponent: () =>
          import('./features/home/pages/home/home.component').then((m) => m.HomeComponent),
      },
      {
        path: 'publier-un-bien',
        canActivate: [authenticatedGuard],
        loadComponent: () =>
          import('./features/publish-property/pages/property-type/property-type.component').then(
            (m) => m.PropertyTypeComponent,
          ),
      },
      {
        path: 'publier-un-bien/:id/localisation',
        canActivate: [authenticatedGuard],
        loadComponent: () =>
          import('./features/publish-property/pages/location/location.component').then(
            (m) => m.LocationComponent,
          ),
      },
      {
        path: 'publier-un-bien/:id/caracteristiques',
        canActivate: [authenticatedGuard],
        loadComponent: () =>
          import('./features/publish-property/pages/characteristics/characteristics.component').then(
            (m) => m.CharacteristicsComponent,
          ),
      },
      {
        path: 'publier-un-bien/:id/presentation',
        canActivate: [authenticatedGuard],
        loadComponent: () =>
          import('./features/publish-property/pages/presentation/presentation.component').then(
            (m) => m.PresentationComponent,
          ),
      },
      {
        path: 'publier-un-bien/:id/publication',
        canActivate: [authenticatedGuard],
        loadComponent: () =>
          import('./features/publish-property/pages/publication/publication.component').then(
            (m) => m.PublicationComponent,
          ),
      },
      {
        path: 'properties/:id/avis',
        loadComponent: () =>
          import('./features/properties/pages/seller-reviews/property-seller-reviews.component').then(
            (m) => m.PropertySellerReviewsComponent,
          ),
      },
      {
        path: 'properties/:id',
        loadComponent: () =>
          import('./features/properties/pages/detail/property-detail.component').then(
            (m) => m.PropertyDetailComponent,
          ),
      },
      {
        path: 'properties',
        loadComponent: () =>
          import('./features/properties/pages/search/properties-search').then(
            (m) => m.PropertiesSearchComponent,
          ),
      },
      {
        path: 'agences',
        loadComponent: () =>
          import('./features/agencies/pages/list/agences-list.component').then(
            (m) => m.AgencesListComponent,
          ),
      },
      {
        path: 'agences/:id',
        loadComponent: () =>
          import('./features/agencies/pages/detail/agence-detail.component').then(
            (m) => m.AgenceDetailComponent,
          ),
      },
      {
        path: 'notaires',
        loadComponent: () =>
          import('./features/notaires/pages/list/notaries-list.component').then(
            (m) => m.NotariesListComponent,
          ),
      },
      {
        path: 'notaires/:id',
        loadComponent: () =>
          import('./features/notaires/pages/detail/notary-detail.component').then(
            (m) => m.NotaryDetailComponent,
          ),
      },
      {
        path: 'faq',
        loadComponent: () =>
          import('./features/faq/pages/faq/faq.component').then((m) => m.FaqComponent),
      },
      {
        path: 'notary-access-denied',

        loadComponent: () =>
          import('./features/notary-management/pages/notary-access-denied/notary-access-denied-page.component').then(
            (m) => m.NotaryAccessDeniedPageComponent,
          ),
      },
    ],
  },
  // ==========================================
  // ESPACE ADMINISTRATEUR (LOT C / UC35)
  // ==========================================
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./layout/admin-layout/admin-layout.component').then(
        (m) => m.AdminLayoutComponent,
      ),
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () =>
          import('./features/admin/pages/admin-dashboard/admin-dashboard-page.component').then(
            (m) => m.AdminDashboardPageComponent,
          ),
      },
      {
        path: 'administrators',
        loadComponent: () =>
          import('./features/admin/pages/admin-administrators/admin-administrators-page.component').then(
            (m) => m.AdminAdministratorsPageComponent,
          ),
      },
      {
        path: 'profile',
        loadComponent: () =>
          import('./features/profile/pages/my-profile/my-profile.component').then(
            (m) => m.MyProfileComponent,
          ),
      },
      {
        path: 'pro-requests',
        data: {
          titleKey: 'admin.navigation.proRequests',
          descriptionKey: 'admin.placeholders.proRequests',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
      {
        path: 'users',
        data: {
          titleKey: 'admin.navigation.users',
          descriptionKey: 'admin.placeholders.users',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
      {
        path: 'reported-listings',
        data: {
          titleKey: 'admin.navigation.reportedListings',
          descriptionKey: 'admin.placeholders.reportedListings',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
      {
        path: 'reported-reviews',
        data: {
          titleKey: 'admin.navigation.reportedReviews',
          descriptionKey: 'admin.placeholders.reportedReviews',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
      {
        path: 'faq',
        data: {
          titleKey: 'admin.navigation.faq',
          descriptionKey: 'admin.placeholders.faq',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
      {
        path: 'terms',
        data: {
          titleKey: 'admin.navigation.terms',
          descriptionKey: 'admin.placeholders.terms',
        },
        loadComponent: () =>
          import('./features/admin/pages/admin-placeholder/admin-placeholder-page.component').then(
            (m) => m.AdminPlaceholderPageComponent,
          ),
      },
    ],
  },
  // ==========================================
  // ESPACE DE GESTION DU NOTAIRE
  // ==========================================

  {
    path: 'notary',

    canActivateChild: [notaryManagementGuard],

    loadComponent: () =>
      import('./layout/notary-management-layout/notary-management-layout.component').then(
        (m) => m.NotaryManagementLayoutComponent,
      ),

    children: [
      {
        path: '',
        pathMatch: 'full',

        loadComponent: () =>
          import('./features/notary-management/pages/notary-dashboard/notary-dashboard-page.component').then(
            (m) => m.NotaryDashboardPageComponent,
          ),
      },
      {
        path: 'requests',

        loadComponent: () =>
          import('./features/notary-management/pages/notary-requests/notary-requests-page.component').then(
            (m) => m.NotaryRequestsPageComponent,
          ),
      },
    ],
  },

  // ==========================================
  // APERÇU FRONTEND EN DÉVELOPPEMENT
  // ==========================================

  {
    path: '__preview/notary',

    canMatch: [() => isDevMode()],

    data: {
      preview: true,
    },

    loadComponent: () =>
      import('./layout/notary-management-layout/notary-management-layout.component').then(
        (m) => m.NotaryManagementLayoutComponent,
      ),

    children: [
      {
        path: '',
        pathMatch: 'full',

        loadComponent: () =>
          import('./features/notary-management/pages/notary-dashboard/notary-dashboard-page.component').then(
            (m) => m.NotaryDashboardPageComponent,
          ),
      },
      {
        path: 'requests',

        loadComponent: () =>
          import('./features/notary-management/pages/notary-requests/notary-requests-page.component').then(
            (m) => m.NotaryRequestsPageComponent,
          ),
      },
    ],
  },
];
