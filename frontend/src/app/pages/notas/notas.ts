import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ImpressaoService, NotaService } from '../../core/api.services';
import { baixarArquivo, nomeDoArquivo } from '../../core/arquivo';
import { NotaFiscal } from '../../core/models';
import { NotificacaoService } from '../../core/notificacao.service';

@Component({
  selector: 'app-notas',
  imports: [DatePipe, RouterLink],
  templateUrl: './notas.html',
})
export class NotasPage implements OnInit {
  private readonly notasApi = inject(NotaService);
  private readonly impressaoApi = inject(ImpressaoService);
  private readonly avisos = inject(NotificacaoService);

  protected readonly notas = signal<NotaFiscal[]>([]);
  protected readonly carregando = signal(true);
  /** Id da nota com uma ação em andamento (desabilita os botões dela). */
  protected readonly processando = signal<number | null>(null);
  protected readonly expandida = signal<number | null>(null);

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.notasApi.listar().subscribe({
      next: (lista) => {
        this.notas.set(lista);
        this.carregando.set(false);
      },
      error: () => this.carregando.set(false),
    });
  }

  unidades(nota: NotaFiscal): number {
    return nota.itens.reduce((soma, item) => soma + item.quantidade, 0);
  }

  alternar(nota: NotaFiscal): void {
    this.expandida.update((atual) => (atual === nota.id ? null : nota.id));
  }

  fechar(nota: NotaFiscal): void {
    this.processando.set(nota.id);
    this.notasApi.fechar(nota.id).subscribe({
      next: () => {
        this.avisos.sucesso(`Nota nº ${nota.numSequencial} fechada. Estoque atualizado.`);
        this.processando.set(null);
        this.carregar();
      },
      error: () => {
        this.processando.set(null);
        this.carregar();
      },
    });
  }

  imprimir(nota: NotaFiscal): void {
    this.processando.set(nota.id);
    this.impressaoApi.pdf(nota.id).subscribe({
      next: (resposta) => {
        const nome = nomeDoArquivo(resposta.headers.get('Content-Disposition'), `Nota_${nota.numSequencial}.pdf`);
        baixarArquivo(resposta.body!, nome);
        this.processando.set(null);
      },
      error: () => this.processando.set(null),
    });
  }
}
