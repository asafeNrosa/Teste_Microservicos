import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { NotaService } from './api.services';
import { nomeDoArquivo } from './arquivo';

describe('NotaService', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] }),
  );

  it('fechar faz POST em /notas/{id}/fechar', () => {
    const servico = TestBed.inject(NotaService);
    const controle = TestBed.inject(HttpTestingController);

    servico.fechar(7).subscribe();

    const req = controle.expectOne(`${environment.apiUrl}/notas/7/fechar`);
    expect(req.request.method).toBe('POST');
    req.flush({});
    controle.verify();
  });

  it('adicionarItem envia produto e quantidade', () => {
    const servico = TestBed.inject(NotaService);
    const controle = TestBed.inject(HttpTestingController);

    servico.adicionarItem(3, 9, 2).subscribe();

    const req = controle.expectOne(`${environment.apiUrl}/notas/3/adicionar-item`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ produtoId: 9, quantidade: 2 });
    req.flush({});
  });
});

describe('nomeDoArquivo', () => {
  it('lê o filename do Content-Disposition', () => {
    expect(nomeDoArquivo('attachment; filename=Nota_12.pdf; filename*=UTF-8\'\'Nota_12.pdf', 'x.pdf')).toBe('Nota_12.pdf');
  });

  it('usa o padrão sem cabeçalho', () => {
    expect(nomeDoArquivo(null, 'padrao.pdf')).toBe('padrao.pdf');
  });
});
