import { Injectable, signal } from '@angular/core';

export interface Aviso {
  id: number;
  tipo: 'sucesso' | 'erro';
  texto: string;
}

/** Mensagens rápidas (toasts) exibidas no canto da tela. */
@Injectable({ providedIn: 'root' })
export class NotificacaoService {
  private proximoId = 0;
  readonly avisos = signal<Aviso[]>([]);

  sucesso(texto: string): void {
    this.adicionar('sucesso', texto, 3500);
  }

  erro(texto: string): void {
    this.adicionar('erro', texto, 7000);
  }

  fechar(id: number): void {
    this.avisos.update((lista) => lista.filter((a) => a.id !== id));
  }

  private adicionar(tipo: Aviso['tipo'], texto: string, duracaoMs: number): void {
    const id = ++this.proximoId;
    this.avisos.update((lista) => [...lista, { id, tipo, texto }]);
    setTimeout(() => this.fechar(id), duracaoMs);
  }
}
