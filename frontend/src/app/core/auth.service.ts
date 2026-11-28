import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { Sessao } from './models';

const CHAVE_SESSAO = 'notas.sessao';

/**
 * Guarda a sessão em sessionStorage: sobrevive ao F5, some ao fechar a aba.
 * Atenção: um script injetado na página (XSS) consegue ler o sessionStorage.
 * Em produção, um cookie httpOnly emitido pelo back-end é mais seguro.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly sessao = signal<Sessao | null>(lerSessao());

  readonly usuario = computed(() => this.sessao()?.usuario ?? null);
  readonly logado = computed(() => {
    const sessao = this.sessao();
    return !!sessao && new Date(sessao.expiraEm).getTime() > Date.now();
  });

  token(): string | null {
    return this.logado() ? this.sessao()!.token : null;
  }

  login(username: string, password: string): Observable<Sessao> {
    return this.http.post<Sessao>(`${environment.apiUrl}/auth/login`, { username, password }).pipe(
      tap((sessao) => {
        try {
          sessionStorage.setItem(CHAVE_SESSAO, JSON.stringify(sessao));
        } catch {
          // Sem armazenamento disponível: a sessão vale só enquanto a página estiver aberta.
        }
        this.sessao.set(sessao);
      }),
    );
  }

  logout(): void {
    try {
      sessionStorage.removeItem(CHAVE_SESSAO);
    } catch {
      // ignora
    }
    this.sessao.set(null);
    this.router.navigate(['/login']);
  }
}

function lerSessao(): Sessao | null {
  try {
    const texto = sessionStorage.getItem(CHAVE_SESSAO);
    return texto ? (JSON.parse(texto) as Sessao) : null;
  } catch {
    return null;
  }
}
