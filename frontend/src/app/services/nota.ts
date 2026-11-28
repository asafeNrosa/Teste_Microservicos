import { Injectable } from "@angular/core"; 
import { HttpClient } from "@angular/common/http";
import { environment } from "../../environments/environment";


@Injectable({ providedIn: 'root' })
export class NotaService {
  private readonly API = `${environment.apiUrl}/notas`;

  constructor(private http: HttpClient) {}

  criar(nota: any) {
    return this.http.post<any>(this.API, nota);
  }

  adicionarProdutos(notaId: number, produtos: any[]) {
    return this.http.post<any>(`${this.API}/${notaId}/produtos`, produtos);
  }
}
