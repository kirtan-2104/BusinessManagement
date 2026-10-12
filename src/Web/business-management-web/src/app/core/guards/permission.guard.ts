import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const permissionGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const requiredPermission = route.data?.['permission'] as string | undefined;

  if (!requiredPermission || authService.hasPermission(requiredPermission)) {
    return true;
  }

  // Deny navigation if permission missing
  router.navigate(['/dashboard'], { queryParams: { unauthorized: true } });
  return false;
};
