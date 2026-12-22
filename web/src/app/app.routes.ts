import { Routes } from '@angular/router';
import { AppShellComponent } from './layout/components/app-shell/app-shell.component';

export const routes: Routes = [
  {
    path: '',
    component: AppShellComponent,
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'purchase-requests',
      },
      {
        path: 'purchase-requests',
        loadChildren: () =>
          import('./features/purchase-requests/purchase-requests.routes').then(
            (m) => m.PURCHASE_REQUEST_ROUTES,
          ),
      },
    ],
  },
  {
    path: '**',
    redirectTo: 'purchase-requests',
  },
];
