import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';
import { authInterceptor, errorInterceptor, mensagemDoErro } from './interceptors';
import { NotificacaoService } from './notificacao.service';

describe('interceptadores', () => {
  let http: HttpClient;
  let controle: HttpTestingController;
  let avisos: NotificacaoService;

  beforeEach(() => {
    sessionStorage.setItem(
      'notas.sessao',
      JSON.stringify({ token: 'abc', usuario: 'admin', expiraEm: new Date(Date.now() + 60_000).toISOString() }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    controle = TestBed.inject(HttpTestingController);
    avisos = TestBed.inject(NotificacaoService);
  });

  afterEach(() => {
    controle.verify();
    sessionStorage.clear();
  });

  it('anexa o token nas chamadas ao Gateway', () => {
    http.get(`${environment.apiUrl}/produtos`).subscribe();
    const req = controle.expectOne(`${environment.apiUrl}/produtos`);
    expect(req.request.headers.get('Authorization')).toBe('Bearer abc');
    req.flush([]);
  });

  it('não envia o token para outros domínios', () => {
    http.get('https://outro-site.com/dados').subscribe();
    const req = controle.expectOne('https://outro-site.com/dados');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('mostra a mensagem do ProblemDetails', async () => {
    http.post(`${environment.apiUrl}/produtos`, {}).subscribe({ error: () => undefined });
    controle
      .expectOne(`${environment.apiUrl}/produtos`)
      .flush({ status: 409, title: 'Registro duplicado.' }, { status: 409, statusText: 'Conflict' });
    await new Promise((r) => setTimeout(r));
    expect(avisos.avisos().map((a) => a.texto)).toContain('Registro duplicado.');
  });

  it('401 encerra a sessão', async () => {
    const auth = TestBed.inject(AuthService);
    http.get(`${environment.apiUrl}/notas`).subscribe({ error: () => undefined });
    controle.expectOne(`${environment.apiUrl}/notas`).flush(null, { status: 401, statusText: 'Unauthorized' });
    await new Promise((r) => setTimeout(r));
    expect(auth.logado()).toBe(false);
  });
});

describe('mensagemDoErro', () => {
  it('junta as mensagens de validação', async () => {
    const erro = new HttpErrorResponse({
      status: 400,
      error: { title: 'One or more validation errors occurred.', errors: { Saldo: ['O saldo não pode ser negativo.'] } },
    });
    expect(await mensagemDoErro(erro)).toBe('O saldo não pode ser negativo.');
  });

  it('lê o erro que chega como Blob (download de PDF)', async () => {
    const corpo = new Blob([JSON.stringify({ title: 'Feche a nota antes de imprimir.' })], { type: 'application/json' });
    const erro = new HttpErrorResponse({ status: 409, error: corpo });
    expect(await mensagemDoErro(erro)).toBe('Feche a nota antes de imprimir.');
  });

  it('explica quando o servidor está fora do ar', async () => {
    expect(await mensagemDoErro(new HttpErrorResponse({ status: 0 }))).toContain('Não foi possível conectar');
  });
});
