import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';
import { NotificacaoService } from './notificacao.service';

const URL_LOGIN = `${environment.apiUrl}/auth/login`;

/** Anexa o token JWT nas chamadas ao Gateway (e só nelas: o token nunca vai para outro domínio). */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token();
  if (token && req.url.startsWith(environment.apiUrl) && req.url !== URL_LOGIN) {
    req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  }
  return next(req);
};

/** Mostra a mensagem que o back-end mandou (ProblemDetails) e trata sessão expirada. */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const avisos = inject(NotificacaoService);
  const auth = inject(AuthService);

  return next(req).pipe(
    catchError((erro: HttpErrorResponse) =>
      from(mensagemDoErro(erro)).pipe(
        switchMap((mensagem) => {
          if (erro.status === 401 && req.url !== URL_LOGIN) {
            avisos.erro('Sua sessão expirou. Entre novamente.');
            auth.logout();
          } else {
            avisos.erro(mensagem);
          }
          return throwError(() => erro);
        }),
      ),
    ),
  );
};

/**
 * Extrai uma mensagem legível do erro. Com responseType 'blob' (download do PDF),
 * o corpo do erro também chega como Blob e precisa ser lido como texto.
 */
export async function mensagemDoErro(erro: HttpErrorResponse): Promise<string> {
  let corpo: unknown = erro.error;

  if (corpo instanceof Blob) {
    try {
      corpo = JSON.parse(await corpo.text());
    } catch {
      corpo = null;
    }
  }

  if (corpo && typeof corpo === 'object') {
    const problema = corpo as { title?: string; detail?: string; errors?: Record<string, string[]> };
    const validacoes = problema.errors ? Object.values(problema.errors).flat() : [];
    if (validacoes.length) return validacoes.join(' ');
    if (problema.detail) return problema.detail;
    if (problema.title) return problema.title;
  }

  if (erro.status === 0) return 'Não foi possível conectar ao servidor. Verifique se o back-end está rodando.';
  return `Erro inesperado (${erro.status}).`;
}
