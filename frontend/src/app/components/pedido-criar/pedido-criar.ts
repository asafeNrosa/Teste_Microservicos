import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { PedidoService } from '../../services/pedido';
import { ProdutoService } from '../../services/produto';
import { NotaFiscal } from '../../model/nota';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-pedido-criar',
  standalone: true,
  imports: [FormsModule, CommonModule], 
  templateUrl: './pedido-criar.html',
  styleUrls: ['./pedido-criar.css']
})
export class PedidoCriarComponent implements OnInit {
  notaSalva?: NotaFiscal;
  produtosDisponiveis: any[] = []; 
  processando = false;

  constructor(
    private pedidoService: PedidoService,
    private produtoService: ProdutoService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.carregarProdutos();
  }

  carregarProdutos(): void {
    this.produtoService.listar().subscribe({
      next: (dados) => {
  
        this.produtosDisponiveis = dados.map(p => ({ ...p, quantidadeInput: 1 }));
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Erro ao carregar produtos:', err)
    });
  }

  gerarPedido(): void {
    if (this.processando) return;
    this.processando = true;

    this.pedidoService.criarNota().subscribe({
      next: (res) => {
        this.notaSalva = res;
        this.processando = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.processando = false;
        alert('Erro ao gerar nota no banco.');
      }
    });
  }

  incluirNoPedido(produto: any): void {
    if (!this.notaSalva) {
      alert('Gere a nota primeiro!');
      return;
    }


    const requestDto = {
      produtoId: produto.id,
      quantidade: produto.quantidadeInput
    };

  
    this.pedidoService.adicionarItem(this.notaSalva.id, requestDto).subscribe({
      next: () => {
        alert(`${produto.descricao} adicionado com sucesso!`);
        produto.quantidadeInput = 1; 
        this.cdr.detectChanges();
      },
      error: (err) => {

        const msg = err.error?.message || err.error || 'Erro ao incluir item';
        alert('Erro: ' + msg);
      }
    });
  }
}