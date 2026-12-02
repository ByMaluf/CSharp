# Barber Billing API — desafio prático

API de faturamentos de uma barbearia, baseada no desafio de conclusão do primeiro módulo da formação C#/.NET da Rocketseat. Implementação de referência para estudar CRUD, regras de negócio, relatórios, persistência e testes. Não é um sistema de produção nem uma entrega já validada pela plataforma do curso.

## Features

- CRUD de faturamentos com identificador GUID.
- Listagem com filtros, ordenação e paginação.
- Total por período, considerando somente registros pagos.
- Relatórios semanais PDF e Excel.
- Validações, tratamento de exceções e testes de unidade.

## Built With

C# / .NET 10, ASP.NET Core, Swagger (Swashbuckle), EF Core / SQLite, FluentValidation, PDFsharp / MigraDoc, ClosedXML e xUnit.

.NET 10 foi escolhido como versão LTS em vez do .NET 8 das aulas. SQLite evita instalar um servidor MySQL e mantém os dados entre execuções. O enunciado não exige um SGBD específico. As versões foram fixadas para permitir restore determinístico, mas não representam uma auditoria de segurança nem a seleção das versões mais recentes de todos os pacotes.

## Arquitetura

```text
BarberBillingApi/
├── BarberBillingApi.Api/
│   ├── Controllers/    HTTP, rotas e status codes
│   ├── Contracts/      DTOs de entrada, saída e filtros
│   ├── Domain/         Billing e enums
│   ├── Services/       Regras, CRUD, total e consulta semanal
│   ├── Data/           Contrato, repositório e DbContext
│   ├── Validation/     FluentValidation
│   ├── Errors/         Filtro de exceções e ProblemDetails
│   └── Reports/        PDF, Excel e resolução de fontes
├── BarberBillingApi.Tests/
├── BarberBillingApi.slnx
└── README.md
```

Fluxo: Controller -> IBillingService -> IBillingRepository -> EF Core -> SQLite. O serviço depende da interface; o repositório implementa a persistência. A composição acontece em Program.cs com injeção de dependência. O DbContext e os serviços que o usam são scoped. A separação é lógica por pastas, não uma alegação de Clean Architecture completa. Os testes substituem o repositório por uma implementação em memória.

## Campos e regras

| Campo | Tipo | Regra |
|---|---|---|
| id | Guid | Gerado pelo servidor |
| date | DateOnly | Obrigatório |
| barberName | string | 2–80 caracteres após trim |
| clientName | string | 2–120 caracteres após trim |
| serviceName | string | 2–120 caracteres após trim |
| amount | decimal | >= 0; Cancelado exige zero |
| paymentMethod | enum | Cartao, Dinheiro, Pix, Outro |
| status | enum | Pago, Cancelado |
| notes | string? | Opcional, até 500 caracteres |
| createdAt | DateTime | UTC, criado pelo servidor |
| updatedAt | DateTime | UTC, atualizado no PUT |

DTOs não permitem que o cliente escolha ID ou timestamps. Campos obrigatórios de valor são nullable no request para distinguir ausência de zero; o domínio usa tipos não anuláveis. O valor zero é permitido inclusive para Pago. Por escolha adicional, valores em BRL aceitam no máximo duas casas decimais. Um cancelamento com amount diferente de zero é rejeitado, não corrigido silenciosamente. PUT substitui os campos editáveis. Timestamps de auditoria são datas UTC e não representam horário do atendimento.

## Endpoints

| Método | Rota | Sucesso |
|---|---|---|
| POST | /api/billings | 201 + Location e recurso |
| GET | /api/billings | 200 + página |
| GET | /api/billings/{id} | 200 |
| PUT | /api/billings/{id} | 200 + recurso atualizado |
| DELETE | /api/billings/{id} | 204 sem corpo |
| GET | /api/billings/total?startDate=2024-03-04&endDate=2024-03-10 | 200 |
| GET | /api/reports/pdf?weekStart=2024-03-04 | 200 PDF |
| GET | /api/reports/excel?weekStart=2024-03-04 | 200 XLSX |

O endpoint total foi acrescentado porque o requisito exige consulta do total do período, apesar de não constar da tabela original.

| Código | Semântica |
|---|---|
| 400 | JSON, filtros, período ou campos inválidos |
| 404 | Registro não encontrado ou rota inexistente |
| 409 | Conflito real de persistência (unicidade/concor­rência) |
| 500 | Falha inesperada, sem detalhes internos na resposta |

O desafio não estabelece uma regra de unicidade entre registros de faturamento. Não inventamos uma restrição que proibiria atendimentos legítimos. O 409 é tratado quando o banco sinaliza conflito de unicidade ou concorrência; não há cenário de conflito determinístico por dados duplicados do cliente. O filtro converte exceções conhecidas em ProblemDetails; [ApiController] trata erros de binding, e o middleware cobre exceções fora do filtro.

### Exemplo de POST

```json
{
  "date": "2024-03-04",
  "barberName": "João",
  "clientName": "Cliente de exemplo",
  "serviceName": "Corte de cabelo",
  "amount": 250.00,
  "paymentMethod": "Cartao",
  "status": "Pago",
  "notes": null
}
```

Os enums usam nomes sem acentos na API, e os relatórios apresentam rótulos em português. Números inteiros como valores de enum no JSON são desabilitados. Filtros de query são validados pelo serviço.

### Filtros e paginação

```text
GET /api/billings?startDate=2024-03-04&endDate=2024-03-10&barberName=joão&status=Pago&page=1&pageSize=10&sortBy=amount&sortDirection=desc
```

Filtros opcionais: startDate, endDate, barberName, clientName, serviceName, paymentMethod, status. Datas inclusivas, nomes por substring sem diferenciar maiúsculas de minúsculas. page inicia em 1, pageSize entre 1 e 100. sortBy: date, amount, barberName, createdAt; sortDirection: asc ou desc. Id desempata a ordenação.

A resposta traz items, page, pageSize, totalItems, totalPages e totalPaid. O total considera todos os registros pagos que correspondem aos filtros, não somente a página atual. Listagem vazia retorna 200 com lista vazia.

Para facilitar a aprendizagem e preservar decimal no SQLite, o repositório filtra datas no banco; o serviço aplica os demais filtros, ordenação, total e paginação em memória. Isso é aceitável para este desafio pequeno, mas não escala a grandes volumes. Em produção, usar consulta paginada no banco e estratégia decimal apropriada ao SGBD.

## Relatórios

A semana foi definida como segunda a domingo, inclusivos. weekStart é obrigatório e deve ser segunda-feira. Não foi informado um padrão de semana no enunciado, então a convenção é uma decisão explícita da solução.

O PDF usa o modelo fornecido como referência visual: cabeçalho com o nome da barbearia, total em destaque, blocos de serviço em tons de verde escuro, data, pagamento, valor e observação quando presente. Acrescenta status e identificação de barbeiro/cliente. A referência possui horário e logotipo, mas o modelo solicitado usa DateOnly e não contém horário do atendimento. Não inventamos horários nem copiamos o logotipo do PDF. O enum Cartao também não diferencia crédito e débito. A composição é inspirada no exemplo, não uma reprodução pixel a pixel.

O Excel inclui as colunas Data, Barbeiro, Cliente, Serviço, Valor, Pagamento, Status e Observações. Valores e datas permanecem em tipos de célula adequados. Ambos usam a mesma regra de total pago e exibem registros cancelados com zero, identificados pelo status. Semana vazia gera arquivo com total zero.

### Cenário de aceitação baseado no PDF

Cadastre três faturamentos pagos na semana de 04/03/2024:

| Serviço | Data | Valor |
|---|---|---:|
| Corte de cabelo | 04/03/2024 | R$ 250,00 |
| Barba | 04/03/2024 | R$ 100,00 |
| Corte de cabelo e barba | 05/03/2024 | R$ 320,00 |

O total esperado é R$ 670,00. Inclua a observação "Cliente parcelou em 2 vezes" na barba para reproduzir o caso de descrição opcional. Use dados fictícios de clientes e barbeiro. Adicione um cancelado com zero e um pago de 11/03/2024 para verificar que o total da semana permanece R$ 670,00.

## Getting Started

### Requisitos

- SDK .NET 10.
- Git.
- Fonte TrueType regular e negrito instalada para gerar PDFs (Arial, DejaVu Sans ou Liberation Sans conforme caminhos suportados). Não é preciso copiar fontes para o repositório.
- SQLite é fornecido pela dependência; não é necessário instalar MySQL.

Na raiz do desafio:

```sh
dotnet restore BarberBillingApi.slnx
dotnet build BarberBillingApi.slnx
dotnet test BarberBillingApi.slnx
dotnet run --project BarberBillingApi.Api --launch-profile http
```

Swagger: http://localhost:5080/swagger/index.html

A aplicação cria billing.db automaticamente por EnsureCreated. O arquivo é ignorado pelo Git. EnsureCreated é uma escolha didática: não substitui migrations para evoluir um banco existente. Configure ConnectionStrings__Billing se quiser usar outro caminho.

Se o PDF falhar por falta de fonte, configure caminhos absolutos válidos para arquivos TTF locais por Reports__RegularFont e Reports__BoldFont (variáveis de ambiente). Por exemplo, no Linux com fontes DejaVu instaladas:

```sh
export Reports__RegularFont=/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf
export Reports__BoldFont=/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf
dotnet run --project BarberBillingApi.Api --launch-profile http
```

Não publicar fontes sem verificar direitos de distribuição. ClosedXML também pode precisar de fontes instaladas para calcular larguras de colunas.

Use o arquivo BarberBillingApi.Api/BarberBillingApi.http ou o Swagger. Para visualizar os relatórios, faça GET nas rotas PDF/Excel e salve os arquivos; no Swagger, use o link de download. Alternativamente:

```sh
curl -f -o faturamento.pdf "http://localhost:5080/api/reports/pdf?weekStart=2024-03-04"
curl -f -o faturamento.xlsx "http://localhost:5080/api/reports/excel?weekStart=2024-03-04"
```

## Checklist do desafio (24 itens)

A implementação proposta contém código para os itens abaixo. As caixas ficam desmarcadas até execução e conferência local, para não representar testes não realizados.

- [ ] Criar o projeto .NET.
- [ ] Habilitar Swagger.
- [ ] Configurar Controllers, Services, Repositories.
- [ ] Criar a entidade Billing.
- [ ] Criar BillingController.
- [ ] Criar endpoint POST.
- [ ] Listar com filtros, paginação e ordenação.
- [ ] Buscar por ID.
- [ ] Atualizar.
- [ ] Excluir.
- [ ] Gerar PDF.
- [ ] Gerar Excel.
- [ ] Validar campos obrigatórios.
- [ ] Validar amount >= 0.
- [ ] Excluir cancelados do total.
- [ ] Tratamento global de erros.
- [ ] Retornar 400 para dados inválidos.
- [ ] Retornar 404 para inexistentes.
- [ ] Retornar 201 na criação.
- [ ] Retornar 200 para consultas e atualização.
- [ ] Retornar 204 na exclusão.
- [ ] Testes de unidade para regras e total.
- [ ] Publicar no GitHub.
- [ ] README de execução, testes e relatórios.

## Estado de validação e limites

A implementação é uma referência de estudo escrita e publicada no repositório. O ambiente de produção desta resposta não possui o SDK .NET: restore, build, testes, execução HTTP e renderização de relatórios **não foram executados**. Execute as verificações antes de entregar o desafio. Não há autenticação, autorização, migrations, concorrência otimista explícita ou integração de testes HTTP/SQLite. Não exponha esta API publicamente com dados de clientes. Em uma implementação real, adicione esses mecanismos e revise versões e licenças dos pacotes.

## Como estudar a solução

1. Leia Domain e Contracts e relacione cada propriedade ao enunciado.
2. Estude BillingValidator e execute os testes de regras.
3. Acompanhe o fluxo Controller -> Service -> Repository.
4. Verifique datas inclusivas, total pago e paginação.
5. Compare ReportService com as aulas de Excel e PDF (120–143).
6. Execute cada endpoint e compare os códigos HTTP.
7. Ajuste o layout dos relatórios somente depois de verificar o cálculo.

O objetivo não é copiar o código sem compreendê-lo. Reimplemente os componentes gradualmente, compare suas decisões e documente as alterações.

## Referências

- https://learn.microsoft.com/dotnet/
- https://learn.microsoft.com/ef/core/providers/sqlite/
- https://docs.fluentvalidation.net/
- https://docs.pdfsharp.net/
- https://docs.closedxml.io/
- https://xunit.net/

Enunciado e exemplo visual: material de desafio fornecido pelo aluno. Não foi incluído o PDF original no repositório.
