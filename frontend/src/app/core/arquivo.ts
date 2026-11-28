/** Lê o nome do arquivo de um cabeçalho Content-Disposition (ex.: attachment; filename=Nota_12.pdf). */
export function nomeDoArquivo(contentDisposition: string | null, padrao: string): string {
  const encontrado = contentDisposition?.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i);
  return encontrado ? decodeURIComponent(encontrado[1]) : padrao;
}

/** Dispara o download de um arquivo gerado em memória. */
export function baixarArquivo(conteudo: Blob, nome: string): void {
  const url = URL.createObjectURL(conteudo);
  const link = document.createElement('a');
  link.href = url;
  link.download = nome;
  document.body.appendChild(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
