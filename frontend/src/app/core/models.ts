// Tipos que espelham exatamente o JSON devolvido pelas APIs.
// Datas chegam como texto ISO (ex.: "2026-11-28T14:00:00Z"), não como Date.

export interface Produto {
  id: number;
  codigo: string;
  descricao: string;
  saldo: number;
  dataCriacao: string;
}

/** O que o cliente pode enviar ao criar ou editar um produto. */
export type ProdutoInput = Pick<Produto, 'codigo' | 'descricao' | 'saldo'>;

export type StatusNota = 'Aberta' | 'Fechada';

export interface ItemNota {
  id: number;
  produtoId: number;
  produtoCodigo: string;
  produtoDescricao: string;
  quantidade: number;
}

export interface NotaFiscal {
  id: number;
  numSequencial: number;
  status: StatusNota;
  dataCriacao: string;
  dataFechamento: string | null;
  itens: ItemNota[];
}

export interface Sessao {
  token: string;
  expiraEm: string;
  usuario: string;
}
