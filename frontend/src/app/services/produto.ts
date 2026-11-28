import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';
import { Produto } from '../model/produto';


@Injectable({ providedIn: 'root' })
export class ProdutoService {
  private readonly API = `${environment.apiUrl}/produtos`;

  constructor(private http: HttpClient) { }

  listar(): Observable<Produto[]> {
    return this.http.get<Produto[]>(this.API);
  }

  excluir(id: number): Observable<any> {
    const url = `${this.API}/${id}`;
    return this.http.delete<any>(url);
}

  atualizar(id: number, produto: any): Observable<any> {
    return this.http.put<any>(`${this.API}/${id}`, produto);
}
  criar(produto: any): Observable<any> {
    return this.http.post<any>(this.API, produto);
  }
  
}