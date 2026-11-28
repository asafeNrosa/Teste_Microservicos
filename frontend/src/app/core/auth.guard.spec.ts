import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard } from './auth.guard';

describe('authGuard', () => {
  const executar = () =>
    TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/notas' } as RouterStateSnapshot),
    );

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient()] });
  });

  it('manda para o login quem não está logado', () => {
    const resultado = executar() as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(resultado)).toBe('/login?voltar=%2Fnotas');
  });

  it('deixa passar com sessão válida', () => {
    sessionStorage.setItem(
      'notas.sessao',
      JSON.stringify({ token: 't', usuario: 'admin', expiraEm: new Date(Date.now() + 60_000).toISOString() }),
    );
    expect(executar()).toBe(true);
  });
});
