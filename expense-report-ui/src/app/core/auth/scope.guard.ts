import { inject } from '@angular/core';
import { CanActivateFn, Router, ActivatedRouteSnapshot } from '@angular/router';
import { AuthService } from './auth.service';

export const scopeGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const requiredScope = route.data['scope'] as string;
  if (!requiredScope || authService.hasScope(requiredScope)) {
    return true;
  }

  router.navigate(['/reports']);
  return false;
};
