# Consulta de fotos dos produtos no sistema consumidor

Endpoint disponivel na ApiGrupos a partir da versao **1.3.14**. Instale essa versao ou uma posterior e reinicie a API no servidor antes de habilitar a integracao.

Use a mesma URL base e a mesma API key que o outro sistema ja utiliza para acessar a ApiGrupos. A base documentada no projeto e `https://api.apiaob.com.br`.

## Consulta por referencia

O outro sistema pode consultar a foto usando **somente a referencia**, sem informar o codigo do produto:

```http
GET https://api.apiaob.com.br/api/produtos/fotos?referencia=8523.108BR
Accept: application/json
X-API-Key: SUA_API_KEY
```

Exemplo com prefixo na referencia:

```http
GET https://api.apiaob.com.br/api/produtos/fotos?referencia=26-8523.127BR
Accept: application/json
X-API-Key: SUA_API_KEY
```

Envie a referencia completa como texto, preservando letras, pontos, zeros iniciais e prefixos como `26-`. A API remove os espacos nas extremidades do parametro, mas nao remove prefixos nem faz busca parcial. A comparacao segue a collation do banco. Use o codificador de parametros de URL da linguagem para referencias com caracteres especiais.

Exemplo em cURL:

```bash
curl --get "https://api.apiaob.com.br/api/produtos/fotos" \
  --data-urlencode "referencia=26-8523.127BR" \
  --header "Accept: application/json" \
  --header "X-API-Key: SUA_API_KEY"
```

Configure a API key no backend do sistema consumidor, usando sua configuracao existente ou variavel de ambiente. O endpoint usa o header `X-API-Key`; nao exige usuario/senha admin nem credenciais do SQL Server na chamada.

## Consulta por codigo e outros parametros

Tambem e possivel consultar pelo codigo:

```http
GET https://api.apiaob.com.br/api/produtos/fotos?codigo=123
X-API-Key: SUA_API_KEY
```

| Parametro | Tipo | Comportamento |
|---|---|---|
| `referencia` | Texto opcional, ate 100 caracteres | Filtra uma referencia exata. Nao aceita uma lista de referencias separadas por virgula. |
| `codigo` | Inteiro opcional | Filtra o codigo do produto. |
| `page` | Inteiro opcional, maior ou igual a 1 | Ativa paginacao. Quando ausente em uma consulta paginada, assume 1. |
| `pageSize` | Inteiro opcional, maior ou igual a 1 | Ativa paginacao. Quando ausente em uma consulta paginada, assume 100. Valores acima de 150000 sao limitados a 150000. |

Se enviar `codigo` e `referencia` juntos, os dois filtros precisam corresponder ao mesmo produto. Sem correspondencia, o resultado e vazio.

Sem filtros, a API consulta todos os produtos, sem corte por data de cadastro. Uma referencia vazia ou formada apenas por espacos tambem nao aplica esse filtro. Por isso, na tela de um produto, valide a referencia antes de chamar a API, evitando uma consulta completa por engano.

## Resposta sem paginacao

Quando `page` e `pageSize` nao sao enviados, a resposta `200` e sempre um **array**, mesmo ao consultar uma unica referencia ou um unico codigo.

Exemplo ilustrativo; o endereco da imagem nao representa uma foto real do cadastro:

```json
[
  {
    "codigo": 123,
    "referencia": "8523.108BR",
    "foto": "https://exemplo.com/produtos/123.jpg",
    "codcor": 10,
    "cor": "PRETO"
  }
]
```

| Campo | Tipo | Uso no outro sistema |
|---|---|---|
| `codigo` | Inteiro | Codigo do produto na ApiGrupos. |
| `referencia` | Texto ou `null` | Referencia cadastrada. Preserve seu formato original. |
| `foto` | Texto ou `null` | Conteudo da foto conforme as regras da proxima secao. |
| `codcor` | Inteiro ou `null` | Codigo da cor. O nome JSON e exatamente `codcor`. |
| `cor` | Texto ou `null` | Descricao da cor. |

Se nenhum produto corresponder aos filtros, a API retorna `200` com `[]`, sem retornar `404`.

Se o produto existir, mas nao tiver foto, a resposta pode conter linhas assim:

```json
[
  {
    "codigo": 123,
    "referencia": "8523.108BR",
    "foto": null,
    "codcor": null,
    "cor": null
  }
]
```

Nesse caso, o outro sistema deve mostrar sua imagem padrao de produto sem foto.

## Como interpretar e exibir foto

O campo `foto` nao possui um formato unico garantido pelo endpoint:

| Conteudo recebido | Tratamento no sistema consumidor |
|---|---|
| `null` ou texto vazio | Mostrar a imagem padrao de produto sem foto. |
| URL HTTP/HTTPS | Usar como endereco da imagem se estiver acessivel ao sistema consumidor. |
| Caminho de arquivo local ou de rede | O caminho e apenas texto. A ApiGrupos nao disponibiliza automaticamente esse arquivo por HTTP; e necessario um acesso ou servico de arquivos configurado no ambiente. |
| Base64 | Quando a coluna do banco e binaria, a API converte os bytes em Base64 puro, sem prefixo `data:`. O consumidor pode decodificar o conteudo ou montar uma data URI usando o tipo MIME correto. |
| Outro texto | Confirmar o formato usado no cadastro antes de tentar exibir como imagem. |

O endpoint nao retorna um campo de tipo MIME nem um indicador de formato. Antes de implementar a exibicao, confirme o formato efetivamente usado no cadastro. Para imagens binarias, obtenha o MIME a partir do conteudo ou da informacao conhecida sobre o arquivo; nao assuma que todas as fotos sao JPEG. A autenticacao da API nao garante acesso ao endereco ou caminho retornado em `foto`.

## Variacoes, cores e fotos repetidas

A consulta preserva as linhas resultantes dos relacionamentos. O mesmo produto e a mesma foto podem aparecer varias vezes devido a tamanhos, barras, cores ou multiplas fotos cadastradas.

A foto e vinculada ao produto por `codigo`. A cor vem do relacionamento por referencia com `ProdutoBarras`. **Essa consulta nao identifica uma foto especifica para cada cor**: a mesma foto pode aparecer em linhas com cores diferentes.

Para exibir uma miniatura, selecione a primeira foto nao nula e nao vazia do produto. Para uma galeria, remova repeticoes do mesmo conteudo de `foto` dentro do mesmo `codigo`. Preserve fotos diferentes e nao interprete a quantidade de linhas como quantidade de imagens distintas. Se uma referencia retornar varios codigos, considere esses produtos separadamente.

## Paginacao

Para uma consulta paginada, envie `page` ou `pageSize`:

```http
GET https://api.apiaob.com.br/api/produtos/fotos?referencia=8523.108BR&page=1&pageSize=100
Accept: application/json
X-API-Key: SUA_API_KEY
```

A resposta passa a ser um objeto com `items`. Exemplo ilustrativo:

```json
{
  "page": 1,
  "pageSize": 100,
  "total": 1,
  "totalPages": 1,
  "items": [
    {
      "codigo": 123,
      "referencia": "8523.108BR",
      "foto": "https://exemplo.com/produtos/123.jpg",
      "codcor": 10,
      "cor": "PRETO"
    }
  ]
}
```

Leia os registros em `items` e repita a chamada aumentando `page` ate atingir `totalPages`, mantendo os mesmos filtros. `total` conta linhas da consulta, incluindo repeticoes, e nao produtos ou fotos distintos. Com nenhum resultado, `total` e `totalPages` sao 0 e `items` e `[]`. Uma pagina alem da ultima tambem retorna `items: []`.

Para buscar fotos de um produto na tela, a consulta filtrada sem paginacao costuma ser suficiente. Para carregar o catalogo, use paginacao e processe as paginas sem acumular todas as imagens em memoria. As paginas nao representam um snapshot: alteracoes no cadastro durante a leitura podem mudar os resultados entre chamadas.

## Exemplo de integracao em JavaScript no backend

Este exemplo usa um ambiente com `fetch` disponivel. Configure `APIGRUPOS_BASE_URL` com a URL base existente, por exemplo `https://api.apiaob.com.br`, e `APIGRUPOS_API_KEY` com a chave ja utilizada pelo sistema. A funcao consulta uma referencia sem paginacao e retorna as linhas originais.

```javascript
async function consultarFotosPorReferencia(referencia, { signal } = {}) {
  const baseUrl = process.env.APIGRUPOS_BASE_URL;
  const apiKey = process.env.APIGRUPOS_API_KEY;

  if (!baseUrl || !apiKey) {
    throw new Error("Configure APIGRUPOS_BASE_URL e APIGRUPOS_API_KEY.");
  }

  if (typeof referencia !== "string" || !referencia.trim()) {
    throw new Error("Informe a referencia completa do produto.");
  }

  const url = new URL("/api/produtos/fotos", baseUrl);
  url.searchParams.set("referencia", referencia.trim());

  const response = await fetch(url, {
    method: "GET",
    headers: {
      Accept: "application/json",
      "X-API-Key": apiKey
    },
    signal
  });

  if (!response.ok) {
    const detalhe = await response.text();
    const erro = new Error(`ApiGrupos retornou HTTP ${response.status}: ${detalhe}`);
    erro.status = response.status;
    throw erro;
  }

  const linhas = await response.json();
  if (!Array.isArray(linhas)) {
    throw new Error("Resposta inesperada: a consulta sem paginacao deve retornar um array.");
  }

  return linhas;
}

// Dentro de uma funcao async do backend:
// const linhas = await consultarFotosPorReferencia("26-8523.127BR");
// const primeiraComFoto = linhas.find(
//   item => typeof item.foto === "string" && item.foto.trim() !== ""
// );
// const foto = primeiraComFoto?.foto ?? null;
// Trate o formato de foto conforme a secao de exibicao deste guia.
```

Para consultar por codigo nesse exemplo, use `url.searchParams.set("codigo", String(codigo))` no lugar do parametro `referencia` e ajuste a validacao da entrada para receber o codigo inteiro.

## Erros e disponibilidade

| HTTP | Significado | Tratamento no outro sistema |
|---|---|---|
| `200` | Consulta concluida. | Ler o array ou `items`, conforme o uso da paginacao. |
| `400` | Parametros invalidos, como pagina menor que 1, codigo que nao e inteiro ou referencia com mais de 100 caracteres. | Corrigir os parametros antes de repetir. |
| `401` | API key ausente ou invalida. | Conferir o header `X-API-Key` e a configuracao do consumidor. |
| `500` | Falha ao consultar ou processar os dados. | Registrar a falha e tratar a consulta como indisponivel. |
| `503` | Credenciais SQL ou seguranca da API nao configuradas. | Solicitar a configuracao no servidor da ApiGrupos. |
| `504` | Consulta SQL excedeu 60 segundos. | Tratar como timeout; em consultas amplas, usar filtros ou paginas menores. |

Confira o status HTTP antes de interpretar a resposta. Os erros podem vir em texto ou JSON; nao presuma que todo erro pode ser lido com `response.json()`. Timeout ou erro de autenticacao nao significam que o produto esta sem foto. Preserve essa diferenca no estado da tela e no cache do consumidor.

O limite de 60 segundos se aplica a cada comando SQL, nao ao tempo total HTTP. Uma consulta paginada executa contagem e leitura separadas; configure o timeout do consumidor considerando essas etapas e a transferencia das imagens. Ao cancelar uma requisicao, o consumidor pode repassar um `AbortSignal` ao exemplo acima.

O Swagger da instalacao fica em `/swagger`, com autenticacao admin. O contrato completo versionado no repositorio esta em [docs/openapi.json](docs/openapi.json).
