## 1. Integrantes

- Lucas Higuti Fontanezi — RM561120
- Luann Noqueli Klochko — RM560313

## 2. Produto Bancário Escolhido

**Empréstimo (Emprestimo)**

Justificativa: o empréstimo é o produto que melhor exemplifica a necessidade de processamento assíncrono, pois envolve análise de crédito (cálculo de score) e validação de capacidade financeira do cliente. A regra de negócio implementada inclui:

- Cálculo de score baseado em renda, valor solicitado e prazo
- Taxa de juros variável conforme o score calculado
- Validação de comprometimento de renda (recusa se valor > 10x renda)

## 3. Decisão de Modelagem da Fila

**Modelo adotado: uma única fila `contratacao-solicitada`**

Justificativa: como implementamos apenas um produto (Empréstimo), uma única fila simplifica a infraestrutura e o consumer. O payload da mensagem (`ContratacaoMensagem`) já contém todas as informações necessárias para o processamento. Caso novos produtos sejam adicionados no futuro, basta incluir um campo discriminator (`TipoProduto`) na mensagem e o consumer roteia internamente.

Trade-off considerado: uma fila por produto facilitaria escalar consumers independentes por produto e tratar falhas de forma isolada. Optamos pela fila única pelo escopo reduzido do projeto.

## 4. Diagrama de Classes

![Diagrama de Classes](docs/diagrama-classes.png)

## 5. Como Rodar Localmente

### Pré-requisitos

- .NET 8 SDK
- Docker Desktop
- Acesso ao Oracle FIAP (`oracle.fiap.com.br:1521/ORCL`)

### Passo a Passo

1. Suba o RabbitMQ via Docker Compose:

```bash
docker compose up -d
```

2. Aplique as migrations no banco Oracle:

```bash
dotnet ef database update --project ProjetoBanco.Api
```

3. Rode a API:

```bash
cd ProjetoBanco.Api
dotnet run
```

4. Acesse o Swagger em `http://localhost:5015/swagger`

## 6. Endpoints Disponíveis

### Agência

**POST /api/agencias**

```json
{
  "codigo": "AG001",
  "nome": "Agencia Centro",
  "endereco": "Av Paulista, 1000"
}
```

**GET /api/agencias/{id}**

### Cliente

**POST /api/clientes/pf**

```json
{
  "nome": "Lucas Silva",
  "email": "lucas@email.com",
  "cpf": "12345678900",
  "dataNascimento": "2000-01-15",
  "agenciaId": 1
}
```

**POST /api/clientes/pj**

```json
{
  "nome": "Empresa XYZ Ltda",
  "email": "contato@xyz.com",
  "cnpj": "12345678000199",
  "razaoSocial": "XYZ Comercio e Servicos Ltda",
  "agenciaId": 1
}
```

**GET /api/clientes/{id}**

### Contratação

**POST /api/contratacoes** (publica na fila e retorna 202)

```json
{
  "clienteId": 1,
  "valorSolicitado": 10000,
  "prazoMeses": 24,
  "rendaMensal": 5000
}
```

Response (202 Accepted):

```json
{
  "id": 1,
  "clienteId": 1,
  "status": "PENDENTE",
  "scoreCalculado": null,
  "taxaJurosAplicada": null
}
```

**GET /api/contratacoes/{id}** (após processamento do consumer)

```json
{
  "id": 1,
  "clienteId": 1,
  "status": "APROVADA",
  "scoreCalculado": 1000,
  "taxaJurosAplicada": 1.5
}
```

### Health Check

**GET /health** → retorna status da API e da conexão com o Oracle.

## 7. Como Executar os Testes

```bash
dotnet test
```

Resultado:

![Resultado dos Testes](docs/print-testes.png)

## 8. Prints da Execução

### RabbitMQ — Fila com Mensagens Processadas

![RabbitMQ](docs/print-rabbitmq-fila.png)

### Swagger — Contratação Aprovada

![Contratação Aprovada](docs/print-contratacao-aprovada.png)

## 9. Stack Utilizada

- .NET 8 + ASP.NET Core Web API
- Entity Framework Core 8 + Oracle
- RabbitMQ 3-management (Docker)
- Serilog (Console + File)
- OpenTelemetry (Console Exporter)
- AspNetCore.HealthChecks
- xUnit + Moq + WebApplicationFactory