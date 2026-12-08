import type { Routes } from '@angular/router';

// ==========================================
// ROUTES COMMUNES DE L'ESPACE NOTAIRE
// ==========================================

export const NOTARY_MANAGEMENT_CHILD_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',

    loadComponent: () =>
      import('./pages/notary-dashboard/notary-dashboard-page.component').then(
        (m) => m.NotaryDashboardPageComponent,
      ),
  },
  {
    path: 'requests',

    loadComponent: () =>
      import('./pages/notary-requests/notary-requests-page.component').then(
        (m) => m.NotaryRequestsPageComponent,
      ),
  },
  {
    path: 'clients',

    loadComponent: () =>
      import('./pages/notary-clients/notary-clients-page.component').then(
        (m) => m.NotaryClientsPageComponent,
      ),
  },
];
