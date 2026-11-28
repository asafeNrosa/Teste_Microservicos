import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { NotaFiscal, NotaProdutoDto } from '../model/nota';
import { environment } from '../../environments/environment';
import {Produto} from '../model/produto';

@Injectable({
  providedIn: 'root'
})
export class PedidoService {

  private readonly API = `${environment.apiUrl}/notas`;

  constructor(private http: HttpClient) { }


  criarNota(): Observable<NotaFiscal> {
    return this.http.post<NotaFiscal>(this.API, {});
  }


  adicionarItem(notaId: number, item: any): Observable<any> {
    const url = `${this.API}/${notaId}/adicionar-item`;
    return this.http.put(url, {
      produtoId: item.produtoId,
      quantidade: item.quantidade
  });
}



  listarProdutos(): Observable<any[]> {
    return this.http.get<any[]>(`${this.API}/produtos`);
  }
}