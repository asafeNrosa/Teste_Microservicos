import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/**
 * Bloqueia as telas para quem não fez login. Isso é conforto de navegação,
 * não segurança: a proteção de verdade é o [Authorize] nas APIs.
 */
export const authGuard: CanActivateFn = (_rota, estado) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.logado() ? true : router.createUrlTree(['/login'], { queryParams: { voltar: estado.url } });
};
