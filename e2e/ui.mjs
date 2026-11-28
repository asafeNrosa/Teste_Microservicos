// Teste ponta a ponta da interface: abre o front de verdade (docker compose up),
// faz login, cadastra produtos, monta uma nota, fecha e imprime o PDF.
// Uso: cd e2e && npm install && npx playwright install chromium && node ui.mjs
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';

const FRONT = process.env.FRONT_URL ?? 'http://localhost:4200';
const USUARIO = process.env.AUTH_USERNAME ?? 'admin';
const SENHA = process.env.AUTH_PASSWORD ?? 'admin123';
const SAIDA = new URL('./resultados/', import.meta.url).pathname;
mkdirSync(SAIDA, { recursive: true });

const sufixo = Date.now().toString().slice(-5);
const teclado = { codigo: `TEC-${sufixo}`, descricao: 'Teclado mecânico', saldo: 8 };
const mouse = { codigo: `MOU-${sufixo}`, descricao: 'Mouse sem fio', saldo: 5 };

const navegador = await chromium.launch();
const pagina = await navegador.newPage({ viewport: { width: 1366, height: 820 }, acceptDownloads: true });
const errosNaPagina = [];
pagina.on('pageerror', (erro) => errosNaPagina.push(erro.message));

const passo = (texto) => console.log(`  ok      ${texto}`);
const foto = (nome) => pagina.screenshot({ path: `${SAIDA}${nome}.png`, fullPage: true });
const aviso = (texto) => pagina.locator('.toast', { hasText: texto }).first().waitFor({ timeout: 10_000 });

try {
  await pagina.goto(FRONT);
  await pagina.waitForURL(/\/login/);
  await foto('01-login');
  passo('sem login, a aplicação redireciona para /login');

  await pagina.getByLabel('Usuário').fill(USUARIO);
  await pagina.getByLabel('Senha').fill('senha-errada');
  await pagina.getByRole('button', { name: 'Entrar' }).click();
  await aviso('Usuário ou senha inválidos.');
  passo('senha errada mostra a mensagem do back-end');

  await pagina.getByLabel('Senha').fill(SENHA);
  await pagina.getByRole('button', { name: 'Entrar' }).click();
  await pagina.getByRole('heading', { name: 'Gestão de Notas e Produtos' }).waitFor();
  await foto('02-inicio');
  passo('login e tela inicial');

  await pagina.goto(`${FRONT}/produtos`);
  for (const produto of [teclado, mouse]) {
    await pagina.getByRole('button', { name: 'Novo produto' }).click();
    await pagina.getByLabel('Código').fill(produto.codigo);
    await pagina.getByLabel('Descrição').fill(produto.descricao);
    await pagina.getByLabel('Saldo em estoque').fill(String(produto.saldo));
    await pagina.getByRole('button', { name: 'Salvar' }).click();
    await aviso('Produto cadastrado.');
    await pagina.locator('tr', { hasText: produto.codigo }).waitFor();
  }
  passo('cadastra dois produtos');

  await pagina.getByRole('button', { name: 'Novo produto' }).click();
  await pagina.getByLabel('Código').fill(teclado.codigo);
  await pagina.getByLabel('Descrição').fill('Repetido');
  await pagina.getByRole('button', { name: 'Salvar' }).click();
  await aviso('Já existe um produto com este código.');
  await pagina.getByRole('button', { name: 'Cancelar' }).click();
  passo('código duplicado mostra o erro do back-end');

  await pagina.getByPlaceholder('Buscar por código ou descrição').fill(sufixo);
  await foto('03-produtos');

  await pagina.goto(`${FRONT}/pedido`);
  const novaNota = pagina.getByRole('button', { name: 'Nova nota' });
  await Promise.race([novaNota.waitFor(), pagina.getByRole('button', { name: 'Fechar nota' }).waitFor()]);
  if (await novaNota.isVisible()) await novaNota.click();
  await pagina.getByRole('button', { name: 'Fechar nota' }).waitFor();

  await pagina.getByPlaceholder('Buscar').fill(sufixo);
  for (const [produto, quantidade] of [[teclado, 3], [mouse, 2]]) {
    const linha = pagina.locator('tr', { hasText: produto.codigo });
    await linha.locator('input[type=number]').fill(String(quantidade));
    await linha.getByRole('button', { name: 'Incluir' }).click();
    await aviso(`${produto.descricao} incluído.`);
  }

  const linhaMouse = pagina.locator('tr', { hasText: mouse.codigo });
  await linhaMouse.locator('input[type=number]').fill('10');
  if (!(await linhaMouse.getByRole('button', { name: 'Incluir' }).isDisabled())) {
    throw new Error('Quantidade acima do disponível deveria desabilitar o botão Incluir.');
  }
  await linhaMouse.locator('input[type=number]').fill('1');
  passo('monta a nota e bloqueia quantidade acima do disponível');
  await foto('04-pedido');

  await pagina.getByRole('button', { name: 'Fechar nota' }).click();
  await pagina.waitForURL(/\/notas/);
  await aviso('Estoque atualizado.');
  passo('fecha a nota e vai para a lista de notas');

  const linhaNota = pagina.locator('tbody tr').filter({ hasText: 'Fechada' }).first();
  await linhaNota.getByRole('button', { name: /Ver itens/ }).click();
  await pagina.getByText(teclado.descricao).first().waitFor();
  await foto('05-notas');

  const [download] = await Promise.all([
    pagina.waitForEvent('download'),
    linhaNota.getByRole('button', { name: 'Imprimir PDF' }).click(),
  ]);
  if (!/^Nota_\d+\.pdf$/.test(download.suggestedFilename())) {
    throw new Error(`Nome de arquivo inesperado: ${download.suggestedFilename()}`);
  }
  await download.saveAs(`${SAIDA}nota-pela-interface.pdf`);
  passo(`imprime o PDF (${download.suggestedFilename()})`);

  await pagina.goto(`${FRONT}/produtos`);
  await pagina.getByPlaceholder('Buscar por código ou descrição').fill(teclado.codigo);
  const saldoTeclado = await pagina.locator('tr', { hasText: teclado.codigo }).locator('td').nth(2).innerText();
  if (saldoTeclado.trim() !== '5') throw new Error(`Saldo do teclado deveria ser 5, veio ${saldoTeclado}`);
  passo('estoque do teclado baixou de 8 para 5');

  if (errosNaPagina.length) throw new Error(`Erros de JavaScript na página: ${errosNaPagina.join(' | ')}`);
  console.log('\nTodos os testes de interface passaram.');
} catch (erro) {
  await foto('erro').catch(() => undefined);
  console.error(`\n  FALHOU  ${erro.message}`);
  process.exitCode = 1;
} finally {
  await navegador.close();
}
