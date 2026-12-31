
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SigninService } from '../services/signin.service';

export const qmsAdminGuard: CanActivateFn = () => {
  const signinService = inject(SigninService);
  const router = inject(Router);

  const user = signinService.getCurrentUser();

  console.log('QMS Admin Guard - User:', user);
  console.log('QMS Admin Guard - Role:', user?.role);

  if (!user) {
    return router.createUrlTree(['/']);
  }

  const role = user.role?.trim().toLowerCase();

  if (role !== 'qms admin') {
    return router.createUrlTree(['/qms']);
  }

  return true;
};
