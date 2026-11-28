import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProdutoService } from '../../core/api.services';
import { Produto } from '../../core/models';
import { NotificacaoService } from '../../core/notificacao.service';

@Component({
  selector: 'app-produtos',
  imports: [ReactiveFormsModule, DatePipe],
  templateUrl: './produtos.html',
})
export class ProdutosPage implements OnInit {
  private readonly produtosApi = inject(ProdutoService);
  private readonly avisos = inject(NotificacaoService);

  protected readonly produtos = signal<Produto[]>([]);
  protected readonly carregando = signal(true);
  protected readonly busca = signal('');
  protected readonly filtrados = computed(() => {
    const termo = this.busca().trim().toLowerCase();
    return termo
      ? this.produtos().filter((p) => `${p.codigo} ${p.descricao}`.toLowerCase().includes(termo))
      : this.produtos();
  });

  /** null = modal fechado; 0 = novo produto; >0 = id em edição. */
  protected readonly editandoId = signal<number | null>(null);
  protected readonly salvando = signal(false);
  protected readonly paraExcluir = signal<Produto | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    codigo: ['', [Validators.required, Validators.maxLength(50)]],
    descricao: ['', [Validators.required, Validators.maxLength(200)]],
    saldo: [0, [Validators.required, Validators.min(0)]],
  });

  ngOnInit(): void {
    this.carregar();
  }

  carregar(): void {
    this.carregando.set(true);
    this.produtosApi.listar().subscribe({
      next: (lista) => {
        this.produtos.set(lista);
        this.carregando.set(false);
      },
      error: () => this.carregando.set(false),
    });
  }

  novo(): void {
    this.form.reset({ codigo: '', descricao: '', saldo: 0 });
    this.editandoId.set(0);
  }

  editar(produto: Produto): void {
    this.form.reset({ codigo: produto.codigo, descricao: produto.descricao, saldo: produto.saldo });
    this.editandoId.set(produto.id);
  }

  cancelar(): void {
    this.editandoId.set(null);
  }

  salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const id = this.editandoId();
    const dados = this.form.getRawValue();
    const operacao = id ? this.produtosApi.atualizar(id, dados) : this.produtosApi.criar(dados);

    this.salvando.set(true);
    operacao.subscribe({
      next: () => {
        this.avisos.sucesso(id ? 'Produto atualizado.' : 'Produto cadastrado.');
        this.salvando.set(false);
        this.editandoId.set(null);
        this.carregar();
      },
      // A mensagem do back-end (ex.: código duplicado) é exibida pelo interceptador.
      error: () => this.salvando.set(false),
    });
  }

  confirmarExclusao(): void {
    const produto = this.paraExcluir();
    if (!produto) return;

    this.produtosApi.excluir(produto.id).subscribe({
      next: () => {
        this.avisos.sucesso(`Produto ${produto.codigo} excluído.`);
        this.paraExcluir.set(null);
        this.carregar();
      },
      error: () => this.paraExcluir.set(null),
    });
  }

  invalido(campo: 'codigo' | 'descricao' | 'saldo'): boolean {
    const controle = this.form.controls[campo];
    return controle.touched && controle.invalid;
  }
}
