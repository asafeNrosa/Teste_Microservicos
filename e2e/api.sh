#!/usr/bin/env bash
# Teste ponta a ponta da API, com o sistema inteiro rodando (docker compose up).
# Passa pelo Gateway, como o front faz. Uso: bash e2e/api.sh
set -uo pipefail

GW=${GATEWAY_URL:-http://localhost:5000}
USUARIO=${AUTH_USERNAME:-admin}
SENHA=${AUTH_PASSWORD:-admin123}
CORPO=$(mktemp)
falhas=0
TOKEN=""

ok()     { echo "  ok      $1"; }
falhou() { echo "  FALHOU  $1"; falhas=$((falhas + 1)); }
igual()  { if [ "$2" == "$3" ]; then ok "$1"; else falhou "$1 (esperado: $2, obtido: $3)"; fi; }

# req MÉTODO CAMINHO [JSON] -> imprime o status HTTP; o corpo fica em $CORPO
req() {
  local args=(-s -o "$CORPO" -w '%{http_code}' -X "$1" "$GW$2")
  [ -n "$TOKEN" ] && args+=(-H "Authorization: Bearer $TOKEN")
  [ -n "${3:-}" ] && args+=(-H 'Content-Type: application/json' -d "$3")
  curl "${args[@]}"
}
json() { jq -r "$1" "$CORPO"; }

echo "Aguardando o sistema subir..."
for i in $(seq 1 90); do
  status=$(curl -s -o "$CORPO" -w '%{http_code}' -X POST "$GW/auth/login" -H 'Content-Type: application/json' \
    -d "{\"username\":\"$USUARIO\",\"password\":\"$SENHA\"}" || true)
  if [ "$status" == "200" ]; then
    TOKEN=$(json .token)
    [ "$(req GET /produtos)" == "200" ] && [ "$(req GET /notas)" == "200" ] && [ "$(req GET /impressao)" == "200" ] && break
  fi
  TOKEN=""
  sleep 3
done
[ -z "$TOKEN" ] && { echo "O sistema não respondeu a tempo."; exit 1; }

sufixo=$RANDOM
echo
echo "Autenticação"
TOKEN_OK=$TOKEN; TOKEN=""
igual "senha errada é recusada" 401 "$(curl -s -o /dev/null -w '%{http_code}' -X POST "$GW/auth/login" -H 'Content-Type: application/json' -d '{"username":"admin","password":"errada"}')"
igual "sem token não acessa produtos" 401 "$(req GET /produtos)"
TOKEN=$TOKEN_OK

echo
echo "Produtos"
igual "saldo negativo é recusado" 400 "$(req POST /produtos '{"codigo":"X","descricao":"X","saldo":-1}')"
igual "cria produto A (saldo 10)" 201 "$(req POST /produtos "{\"codigo\":\"A-$sufixo\",\"descricao\":\"Parafuso\",\"saldo\":10}")"; A=$(json .id)
igual "cria produto B (saldo 2)" 201 "$(req POST /produtos "{\"codigo\":\"B-$sufixo\",\"descricao\":\"Porca\",\"saldo\":2}")"; B=$(json .id)
igual "código duplicado retorna 409" 409 "$(req POST /produtos "{\"codigo\":\"A-$sufixo\",\"descricao\":\"Outro\",\"saldo\":1}")"

echo
echo "Nota: incluir itens"
igual "cria nota" 201 "$(req POST /notas '{}')"; N=$(json .id)
igual "inclui 3 de A" 200 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$A,\"quantidade\":3}")"
igual "inclui mais 2 de A" 200 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$A,\"quantidade\":2}")"
igual "A vira uma linha só com 5" "1 5" "$(json "[.itens[] | select(.produtoId == $A)] | \"\(length) \(.[0].quantidade)\"")"
igual "item guarda o ProdutoId e a descrição" "Parafuso" "$(json ".itens[] | select(.produtoId == $A) | .produtoDescricao")"
igual "5 de B passa do saldo (409)" 409 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$B,\"quantidade\":5}")"
igual "quantidade 0 é recusada (400)" 400 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$B,\"quantidade\":0}")"
igual "inclui 2 de B" 200 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$B,\"quantidade\":2}")"

echo
echo "Nota: fechar e imprimir"
igual "imprimir nota aberta retorna 409" 409 "$(req GET /impressao/$N/pdf)"
igual "fecha a nota" 200 "$(req POST /notas/$N/fechar)"
igual "status Fechada" "Fechada" "$(json .status)"
req GET /produtos/$A > /dev/null; igual "estoque de A baixou para 5" 5 "$(json .saldo)"
req GET /produtos/$B > /dev/null; igual "estoque de B baixou para 0" 0 "$(json .saldo)"
igual "fechar de novo retorna 409" 409 "$(req POST /notas/$N/fechar)"
req GET /produtos/$A > /dev/null; igual "estoque de A continua 5" 5 "$(json .saldo)"
igual "incluir item em nota fechada retorna 409" 409 "$(req PUT /notas/$N/adicionar-item "{\"produtoId\":$A,\"quantidade\":1}")"
igual "imprime o PDF" 200 "$(req GET /impressao/$N/pdf)"
igual "o arquivo é um PDF" "%PDF" "$(head -c 4 "$CORPO")"
mkdir -p "$(dirname "$0")/resultados" && cp "$CORPO" "$(dirname "$0")/resultados/nota.pdf"
igual "reimprime (não altera dados)" 200 "$(req GET /impressao/$N/pdf)"
req GET /impressao > /dev/null; igual "log registra as 2 impressões" 2 "$(json "[.[] | select(.notaId == $N)] | length")"

echo
echo "Compensação: falha no meio do fechamento"
igual "cria produto C (saldo 5)" 201 "$(req POST /produtos "{\"codigo\":\"C-$sufixo\",\"descricao\":\"Arruela\",\"saldo\":5}")"; C=$(json .id)
igual "cria produto D (saldo 5)" 201 "$(req POST /produtos "{\"codigo\":\"D-$sufixo\",\"descricao\":\"Rebite\",\"saldo\":5}")"; D=$(json .id)
igual "cria nota 2" 201 "$(req POST /notas '{}')"; N2=$(json .id)
req PUT /notas/$N2/adicionar-item "{\"produtoId\":$C,\"quantidade\":4}" > /dev/null
req PUT /notas/$N2/adicionar-item "{\"produtoId\":$D,\"quantidade\":5}" > /dev/null
ITEM_D=$(json ".itens[] | select(.produtoId == $D) | .id")
igual "outra venda reduz o saldo de D para 1" 200 "$(req PUT /produtos/$D "{\"codigo\":\"D-$sufixo\",\"descricao\":\"Rebite\",\"saldo\":1}")"
igual "fechar falha (409)" 409 "$(req POST /notas/$N2/fechar)"
req GET /produtos/$C > /dev/null; igual "estoque de C foi devolvido (5)" 5 "$(json .saldo)"
req GET /notas/$N2 > /dev/null; igual "nota 2 continua Aberta" "Aberta" "$(json .status)"
igual "remove o item D da nota" 200 "$(req DELETE /notas/$N2/itens/$ITEM_D)"
igual "agora fecha" 200 "$(req POST /notas/$N2/fechar)"
req GET /produtos/$C > /dev/null; igual "estoque de C baixou para 1" 1 "$(json .saldo)"

echo
echo "Exclusão lógica"
igual "exclui B" 204 "$(req DELETE /produtos/$B)"
igual "B não é mais encontrado" 404 "$(req GET /produtos/$B)"
req GET /notas/$N > /dev/null; igual "a nota fechada continua com a descrição de B" "Porca" "$(json ".itens[] | select(.produtoId == $B) | .produtoDescricao")"

echo
if [ $falhas -eq 0 ]; then echo "Todos os testes de API passaram."; else echo "$falhas teste(s) falharam."; fi
exit $falhas
