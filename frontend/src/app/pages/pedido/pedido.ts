import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { NotaService, ProdutoService } from '../../core/api.services';
import { NotaFiscal, Produto } from '../../core/models';
import { NotificacaoService } from '../../core/notificacao.service';

@Component({
  selector: 'app-pedido',
  imports: [DatePipe, RouterLink],
  templateUrl: './pedido.html',
})
export class PedidoPage implements OnInit {
  private readonly notasApi = inject(NotaService);
  private readonly produtosApi = inject(ProdutoService);
  private readonly avisos = inject(NotificacaoService);
  private readonly router = inject(Router);

  /** Id da nota na rota /pedido/:id (opcional). */
  readonly id = input<string>();

  protected readonly nota = signal<NotaFiscal | null>(null);
  protected readonly produtos = signal<Produto[]>([]);
  protected readonly carregando = signal(true);
  protected readonly ocupado = signal(false);
  protected readonly busca = signal('');
  protected readonly quantidades = signal<Record<number, number>>({});

  protected readonly filtrados = computed(() => {
    const termo = this.busca().trim().toLowerCase();
    return termo
      ? this.produtos().filter((p) => `${p.codigo} ${p.descricao}`.toLowerCase().includes(termo))
      : this.produtos();
  });

  protected readonly totalUnidades = computed(
    () => this.nota()?.itens.reduce((soma, item) => soma + item.quantidade, 0) ?? 0,
  );

  ngOnInit(): void {
    this.produtosApi.listar().subscribe((lista) => this.produtos.set(lista));

    const id = Number(this.id());
    if (id) {
      this.notasApi.obter(id).subscribe({
        next: (nota) => this.definirNota(nota),
        error: () => this.carregando.set(false),
      });
      return;
    }

    // Sem id na rota: continua a nota aberta mais recente, em vez de criar notas vazias a cada visita.
    this.notasApi.listar().subscribe({
      next: (notas) => this.definirNota(notas.find((n) => n.status === 'Aberta') ?? null),
      error: () => this.carregando.set(false),
    });
  }

  novaNota(): void {
    this.ocupado.set(true);
    this.notasApi.criar().subscribe({
      next: (nota) => {
        this.definirNota(nota);
        this.avisos.sucesso(`Nota nº ${nota.numSequencial} criada.`);
      },
      error: () => this.ocupado.set(false),
    });
  }

  /** Quanto ainda pode entrar na nota: o saldo só baixa de verdade no fechamento. */
  disponivel(produto: Produto): number {
    const naNota = this.nota()?.itens.find((i) => i.produtoId === produto.id)?.quantidade ?? 0;
    return produto.saldo - naNota;
  }

  quantidade(produto: Produto): number {
    return this.quantidades()[produto.id] ?? 1;
  }

  definirQuantidade(produto: Produto, valor: number): void {
    this.quantidades.update((q) => ({ ...q, [produto.id]: valor }));
  }

  /** As regras também existem no back-end; aqui servem para orientar antes de enviar. */
  podeIncluir(produto: Produto): boolean {
    const qtd = this.quantidade(produto);
    return Number.isInteger(qtd) && qtd >= 1 && qtd <= this.disponivel(produto);
  }

  incluir(produto: Produto): void {
    const nota = this.nota();
    if (!nota || !this.podeIncluir(produto)) return;

    this.ocupado.set(true);
    this.notasApi.adicionarItem(nota.id, produto.id, this.quantidade(produto)).subscribe({
      next: (atualizada) => {
        this.definirNota(atualizada);
        this.definirQuantidade(produto, 1);
        this.avisos.sucesso(`${produto.descricao} incluído.`);
      },
      error: () => this.ocupado.set(false),
    });
  }

  remover(itemId: number): void {
    const nota = this.nota();
    if (!nota) return;

    this.ocupado.set(true);
    this.notasApi.removerItem(nota.id, itemId).subscribe({
      next: (atualizada) => this.definirNota(atualizada),
      error: () => this.ocupado.set(false),
    });
  }

  fechar(): void {
    const nota = this.nota();
    if (!nota) return;

    this.ocupado.set(true);
    this.notasApi.fechar(nota.id).subscribe({
      next: (fechada) => {
        this.avisos.sucesso(`Nota nº ${fechada.numSequencial} fechada. Estoque atualizado.`);
        this.router.navigate(['/notas']);
      },
      error: () => {
        this.ocupado.set(false);
        // Recarrega: a nota continua aberta e o saldo dos produtos pode ter mudado.
        this.produtosApi.listar().subscribe((lista) => this.produtos.set(lista));
      },
    });
  }

  private definirNota(nota: NotaFiscal | null): void {
    this.nota.set(nota);
    this.carregando.set(false);
    this.ocupado.set(false);
  }
}
