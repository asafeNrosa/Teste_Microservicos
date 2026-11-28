import { Injectable } from "@angular/core";
import { environment } from "../../environments/environment";
import { HttpClient } from "@angular/common/http";
import { Observable } from "rxjs";
import { NotaFiscal } from "../model/nf-imprimir";


@Injectable({ providedIn: 'root' })
export class PrintService {
  private readonly API = `${environment.apiUrl}/notas`;
  private readonly API_PRINT = `${environment.apiUrl}/impressao`;


  constructor(private http: HttpClient) {}

  listar(): Observable<NotaFiscal[]> {
    return this.http.get<NotaFiscal[]>(this.API);
  }

  imprimir(notaId: number): Observable<Blob> {
    return this.http.get(`${this.API_PRINT}/${notaId}/pdf`, {
      responseType: 'blob'
    });
  }

  
}