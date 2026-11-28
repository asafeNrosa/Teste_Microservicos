import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { ProdutoService } from '../../services/produto';
import { Produto } from '../../model/produto';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'app-produtos',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './produtos.html',
  styleUrls: ['./produtos.css']
})
export class ProdutosComponent implements OnInit {
  produtos: Produto[] = [];

  constructor(private produtoService: ProdutoService,
              private cdr: ChangeDetectorRef
  ) { }

  ngOnInit(): void {
    this.carregarProdutos();
  }

  carregarProdutos(): void {
    this.produtoService.listar().subscribe({
      next: (dados) => {console.log('O que chegou da API:', dados);
        this.produtos =[...dados];
        this.cdr.detectChanges();
        },
      error: (err) => alert('Erro ao carregar produtos: ' + err.message)
    });
  }

  editar(produto: Produto): void {
    console.log('Editando produto:', produto);
  
  }


prepararCriacao(): void {
  this.produtoSelecionado = {
    id: 0,
    codigo: '',
    descricao: '',
    saldo: 0
  };
}



excluir(id: number) {
  this.produtoService.excluir(id).subscribe({
    next: () => {
      this.produtos = this.produtos.filter(p => p.id !== id);
      this.carregarProdutos();
    },
    error: () => {
      alert('Erro ao excluir produto.');
    }
  });
}



produtoSelecionado: any = null;


prepararEdicao(produto: any) {
  this.produtoSelecionado = { ...produto }; 
}

salvarEdicao(): void {
  if (this.produtoSelecionado.id === 0) {

    this.produtoService.criar(this.produtoSelecionado).subscribe({
      next: () => {
        alert('Produto criado com sucesso!');
        this.produtoSelecionado = null;
        this.carregarProdutos();
      }
    });
  } else {
    this.produtoService.atualizar(this.produtoSelecionado.id, this.produtoSelecionado).subscribe({
      next: () => {
        alert('Produto atualizado!');
        this.produtoSelecionado = null;
        this.carregarProdutos();
      }
    });
  }
}


}