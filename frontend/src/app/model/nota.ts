export interface NotaFiscal {
  id: number;
  numSequencial: number;
  status: string;
  dataCriacao: Date;
  itens?: any[];
}

export interface NotaProdutoDto {
  produtoId: number;
  notaId: number;
  produtoCodigo: string;
  quantidade: number;
}