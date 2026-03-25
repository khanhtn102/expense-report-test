import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { scopeGuard } from './core/auth/scope.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./features/auth/register/register.component').then((m) => m.RegisterComponent),
  },
  {
    path: 'auth/callback',
    loadComponent: () =>
      import('./features/auth/callback/callback.component').then((m) => m.CallbackComponent),
  },
  {
    path: 'reports',
    canActivate: [authGuard, scopeGuard],
    data: { scope: 'expense-reports:read' },
    loadComponent: () =>
      import('./features/expense-reports/report-list/report-list.component').then(
        (m) => m.ReportListComponent
      ),
  },
  {
    path: 'reports/:id',
    canActivate: [authGuard, scopeGuard],
    data: { scope: 'expense-reports:read' },
    loadComponent: () =>
      import('./features/expense-reports/report-detail/report-detail.component').then(
        (m) => m.ReportDetailComponent
      ),
  },
  {
    path: 'admin/reports',
    canActivate: [authGuard, scopeGuard],
    data: { scope: 'expense-reports:read-all' },
    loadComponent: () =>
      import('./features/admin/admin-report-list/admin-report-list.component').then(
        (m) => m.AdminReportListComponent
      ),
  },
  {
    path: 'admin/reports/:id',
    canActivate: [authGuard, scopeGuard],
    data: { scope: 'expense-reports:read-all' },
    loadComponent: () =>
      import('./features/admin/admin-report-detail/admin-report-detail.component').then(
        (m) => m.AdminReportDetailComponent
      ),
  },
  { path: '', redirectTo: '/login', pathMatch: 'full' },
  { path: '**', redirectTo: '/login' },
];
