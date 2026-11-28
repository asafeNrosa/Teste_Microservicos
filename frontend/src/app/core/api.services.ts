import { HttpClient, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { NotaFiscal, Produto, ProdutoInput } from './models';

@Injectable({ providedIn: 'root' })
export class ProdutoService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/produtos`;

  listar(): Observable<Produto[]> {
    return this.http.get<Produto[]>(this.api);
  }

  criar(produto: ProdutoInput): Observable<Produto> {
    return this.http.post<Produto>(this.api, produto);
  }

  atualizar(id: number, produto: ProdutoInput): Observable<Produto> {
    return this.http.put<Produto>(`${this.api}/${id}`, produto);
  }

  excluir(id: number): Observable<void> {
    return this.http.delete<void>(`${this.api}/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class NotaService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/notas`;

  listar(): Observable<NotaFiscal[]> {
    return this.http.get<NotaFiscal[]>(this.api);
  }

  obter(id: number): Observable<NotaFiscal> {
    return this.http.get<NotaFiscal>(`${this.api}/${id}`);
  }

  criar(): Observable<NotaFiscal> {
    return this.http.post<NotaFiscal>(this.api, {});
  }

  adicionarItem(notaId: number, produtoId: number, quantidade: number): Observable<NotaFiscal> {
    return this.http.put<NotaFiscal>(`${this.api}/${notaId}/adicionar-item`, { produtoId, quantidade });
  }

  removerItem(notaId: number, itemId: number): Observable<NotaFiscal> {
    return this.http.delete<NotaFiscal>(`${this.api}/${notaId}/itens/${itemId}`);
  }

  fechar(notaId: number): Observable<NotaFiscal> {
    return this.http.post<NotaFiscal>(`${this.api}/${notaId}/fechar`, {});
  }
}

@Injectable({ providedIn: 'root' })
export class ImpressaoService {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/impressao`;

  /** Resposta completa para ler o nome do arquivo no cabeçalho Content-Disposition. */
  pdf(notaId: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.api}/${notaId}/pdf`, { responseType: 'blob', observe: 'response' });
  }
}
