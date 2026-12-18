# Barber Billing API — usuários, autenticação e faturamentos

API de uma barbearia para a formação C# da Rocketseat. O primeiro desafio implementou faturamentos e relatórios. O segundo acrescentou contas de usuário e autenticação. Cada conta tem seus próprios lançamentos, totais e relatórios.

## Executar localmente

Instale o SDK .NET 10. A partir da raiz do repositório, execute os comandos abaixo.

```sh
cd Codigo/BarberBillingApi
dotnet restore BarberBillingApi.slnx
dotnet build BarberBillingApi.slnx -c Release --no-restore
dotnet test BarberBillingApi.slnx -c Release --no-build
dotnet run --project BarberBillingApi.Api --launch-profile http
```

Abra o [Swagger local](http://localhost:5080/swagger/index.html). O perfil `http` usa o ambiente de desenvolvimento em `localhost`. Use apenas credenciais fictícias nesse endereço. A API aplica as migrations no SQLite ao iniciar. Se você já usava a versão anterior, **faça backup de `billing.db` com a aplicação parada** e leia [Atualização do banco](#atualização-do-banco).

### Primeiro acesso pelo Swagger

1. Execute `POST /api/users` com o corpo do cadastro abaixo. A resposta `201` inclui o ID e o cabeçalho `Location`.
2. Execute `POST /api/auth/login` com o e-mail e a senha. Copie o valor de `accessToken`.
3. Clique em **Authorize**, cole apenas o token e confirme. O Swagger monta o cabeçalho `Authorization: Bearer <token>`.
4. Execute `GET /api/users`. Confira o e-mail do titular e as datas em UTC.
5. Para conferir a autorização, crie outra conta e use o token dela para tentar editar a primeira pelo ID. O resultado esperado é `403`.

O [arquivo de requisições HTTP](BarberBillingApi.Api/BarberBillingApi.http) traz 17 operações na ordem de execução. Em clientes com suporte a requisições nomeadas, os exemplos reaproveitam o ID e o token das respostas. As operações finais apagam os dados de teste e verificam se a conta excluída perdeu acesso.

## Usuários e autenticação

| Método | Rota | Acesso | Sucesso |
|---|---|---|---|
| POST | `/api/users` | Público | `201` com perfil e `Location` |
| POST | `/api/auth/login` | Público | `200` com `accessToken`, `tokenType` e `expiresAt` |
| GET | `/api/users` | Autenticado | `200` com o próprio perfil |
| GET | `/api/users/{id}` | Autenticado | `200` com o próprio perfil ou apenas ID e nome de outra conta |
| PUT | `/api/users` | Titular autenticado | `200` com o perfil atualizado |
| PUT | `/api/users/{id}` | Titular do ID | `200` com o perfil atualizado |
| DELETE | `/api/users/{id}` | Titular do ID | `204` sem corpo |

### Cadastro e login com curl

Os exemplos usam um terminal compatível com Bash. Troque o e-mail se já fez o cadastro pelo Swagger.

```sh
base=http://localhost:5080
curl -i "$base/api/users" -H 'Content-Type: application/json' \
  -d '{"name":"Ana Silva","email":"ana@example.org","password":"Frase-ficticia-para-teste-42"}'

curl -i "$base/api/auth/login" -H 'Content-Type: application/json' \
  -d '{"email":"ana@example.org","password":"Frase-ficticia-para-teste-42"}'
```

Use o ID do cadastro e o token do login nas variáveis abaixo. Os dois `PUT` recebem nome e e-mail. Para manter um campo, envie seu valor atual.

```sh
id='SUBSTITUA_PELO_GUID'
token='SUBSTITUA_PELO_ACCESS_TOKEN'

curl -i "$base/api/users" -H "Authorization: Bearer $token"
curl -i "$base/api/users/$id" -H "Authorization: Bearer $token"

curl -i -X PUT "$base/api/users" -H "Authorization: Bearer $token" \
  -H 'Content-Type: application/json' -d '{"name":"Ana Souza","email":"ana@example.org"}'

curl -i -X PUT "$base/api/users/$id" -H "Authorization: Bearer $token" \
  -H 'Content-Type: application/json' -d '{"name":"Ana Silva Souza","email":"ana@example.org"}'
```

Faça a exclusão apenas ao terminar os testes com essa conta. A consulta seguinte deve retornar `401`.

```sh
curl -i -X DELETE "$base/api/users/$id" -H "Authorization: Bearer $token"
curl -i "$base/api/users" -H "Authorization: Bearer $token"
```

### Dados, validação e segurança

| Campo | Regra adotada |
|---|---|
| `Id` | GUID gerado no servidor |
| `Name` | Obrigatório, de 2 a 100 caracteres após remover espaços externos |
| `Email` | Até 254 caracteres, endereço com domínio contendo ponto. Preserva a grafia após remover espaços externos |
| `NormalizedEmail` | Interno. Usa `Trim().ToUpperInvariant()` e índice único no SQLite para impedir duplicidade inclusive entre requisições simultâneas |
| `PasswordHash` | Interno. O cadastro recebe `password` de 8 a 128 caracteres. `PasswordHasher<User>` do ASP.NET Core Identity aplica PBKDF2 com salt aleatório. O login verifica o hash |
| `CreatedAt` e `UpdatedAt` | UTC. Iguais na criação. O `PUT` preserva `CreatedAt` e atualiza `UpdatedAt` |

A senha passa por **hash unidirecional**. As respostas usam DTOs que omitem a senha, o hash e o e-mail normalizado. Os contratos de entrada de usuário rejeitam propriedades extras, inclusive `role`, `id` e `passwordHash`. A autorização é por titularidade. O campo opcional `Role` foi dispensado.

O `POST /api/auth/login` emite um JWT assinado com HS256 por 30 minutos. O token identifica o titular pelo claim `sub`. A API verifica a assinatura, o emissor, o destinatário, a expiração e a existência da conta em cada requisição autenticada. Após excluir a conta, o JWT antigo perde acesso mesmo antes de expirar. E-mail desconhecido e senha incorreta retornam a mesma mensagem. Cadastro e login compartilham o limite de 20 requisições por IP a cada janela de um minuto.

Em desenvolvimento, sem `Jwt__Key`, a API gera uma chave temporária. Reiniciar o processo invalida os tokens anteriores. Nos demais ambientes, forneça `Jwt__Key` com **32 bytes aleatórios codificados em Base64** por meio de um gerenciador de segredos. Para gerar uma chave efêmera no terminal local, use `export Jwt__Key="$(openssl rand -base64 32)"`. Mantenha a chave fora do Git. Use HTTPS para qualquer acesso fora do laboratório local.

### Respostas de erro

| Status | Cenário |
|---|---|
| `400` | Campos inválidos, ausentes ou extras nos dados de usuário, JSON malformado |
| `401` | Credenciais inválidas, token ausente, assinatura incorreta, expiração ou conta excluída |
| `403` | Tentativa de alterar ou excluir a conta de outra pessoa |
| `404` | Rota ou usuário inexistente, ou faturamento fora do escopo do titular |
| `409` | E-mail duplicado ou conflito de persistência |
| `429` | Limite de requisições de cadastro e login atingido |
| `500` | Falha interna inesperada |

### Atualização do banco

A primeira versão usava `EnsureCreated`. A migration `InitialBilling` reconhece a tabela e o índice do esquema anterior com `IF NOT EXISTS`. Em um banco novo, ela cria ambos. A segunda migration cria `Users`, a unicidade do e-mail e a chave estrangeira `Billings.OwnerId`. O projeto usa `Database.MigrateAsync()` ao iniciar. Para outro arquivo, configure `ConnectionStrings__Billing`, por exemplo `Data Source=/caminho/barbearia.db`.

**Decisão de privacidade.** O sistema anterior não registrava o titular dos lançamentos. Esses dados permanecem no banco com `OwnerId` nulo e ficam fora das consultas da API. A primeira conta cadastrada não recebe acesso automático ao histórico. Se houver registros que devam ser atribuídos a uma conta, confirme a titularidade antes de vinculá-los administrativamente. A exclusão de uma conta também preserva os lançamentos com `ON DELETE SET NULL`. Eles ficam sem acesso pela API, inclusive se alguém reutilizar o e-mail.

Os novos lançamentos recebem o ID da conta autenticada. Um filtro no [repositório de faturamentos](BarberBillingApi.Api/Data/BillingRepository.cs) restringe a lista, a busca por ID, a edição, a exclusão, os totais e os relatórios. O consumidor não escolhe o proprietário no JSON.

## Verificação do desafio de usuários

A suíte tem **55 casos**, sendo 13 do módulo anterior e 42 desta etapa. Os testes HTTP iniciam a aplicação com `WebApplicationFactory<Program>`, SQLite temporário isolado, migrations e autenticação reais.

| Testes | Casos | Verificação |
|---|---:|---|
| [BillingTests](BarberBillingApi.Tests/BillingTests.cs) | 13 | Validação, CRUD, total, semana e paginação |
| [UserRulesTests](BarberBillingApi.Tests/Users/UserRulesTests.cs) | 20 | Nome, e-mail, senha, salt, datas e chave de assinatura |
| [UserIntegrationTests](BarberBillingApi.Tests/Users/UserIntegrationTests.cs) | 14 | Cadastro, login, perfil, edição, exclusão e rotas protegidas |
| [SecurityIntegrationTests](BarberBillingApi.Tests/Users/SecurityIntegrationTests.cs) | 6 | Campos indevidos, credenciais inválidas, assinatura, expiração, isolamento, Swagger e índice único |
| [MigrationTests](BarberBillingApi.Tests/Users/MigrationTests.cs) | 1 | Atualização do esquema antigo sem perda do faturamento |
| [RateLimitTests](BarberBillingApi.Tests/Users/RateLimitTests.cs) | 1 | Limite compartilhado entre cadastro e login |

Para executar somente os testes novos, use `dotnet test BarberBillingApi.slnx --filter FullyQualifiedName~BarberBillingApi.Tests.Users`.

### Checklist de usuários e autenticação

- [x] 01. Criar [User](BarberBillingApi.Api/Domain/User.cs) com os campos obrigatórios.
- [x] 02. Criar [UsersController](BarberBillingApi.Api/Controllers/UsersController.cs).
- [x] 03. Cadastrar usuário.
- [x] 04. Consultar perfil e buscar por ID.
- [x] 05. Editar o perfil e atualizar pelo ID.
- [x] 06. Excluir pelo ID.
- [x] 07. Impedir e-mails duplicados.
- [x] 08. Proteger senhas com hash e salt.
- [x] 09. Retornar token no [login](BarberBillingApi.Api/Controllers/AuthController.cs).
- [x] 10. Exigir autenticação nas rotas protegidas.
- [x] 11. Restringir edição e exclusão da conta ao titular.
- [x] 12. Retornar `400` para dados inválidos.
- [x] 13. Retornar `404` para usuário inexistente.
- [x] 14. Retornar `201` ao cadastrar.
- [x] 15. Retornar `200` nas consultas e atualizações.
- [x] 16. Retornar `204` ao excluir.
- [x] 17. Documentar usuários, login e autorização no Swagger.
- [x] 18. Testar unitariamente hash e validação de e-mail.
- [x] 19. Testar cadastro, login e acesso autenticado em integração.
- [x] 20. Atualizar o README com instruções e exemplos.

## Organização do projeto

A solução usa C# e ASP.NET Core no .NET 10, EF Core com SQLite, FluentValidation, Swashbuckle, PDFsharp/MigraDoc, ClosedXML e xUnit.

| Pasta em `BarberBillingApi.Api` | Responsabilidade |
|---|---|
| `Controllers` e `Contracts` | Rotas, respostas HTTP e DTOs |
| `Domain` e `Validation` | Entidades, enums e validação de entrada |
| `Services` | Casos de uso, regras de negócio e autorização por titularidade |
| `Security` | Senhas, JWT, conta autenticada e documentação de segurança |
| `Data` | DbContext, migrations e repositórios |
| `Errors` | Conversão de exceções em respostas HTTP |
| `Reports` | PDF, Excel e resolução de fontes |

Para acompanhar o fluxo de login, comece em [AuthController](BarberBillingApi.Api/Controllers/AuthController.cs), veja a conferência da senha em [UserService](BarberBillingApi.Api/Services/UserService.cs) e acompanhe a emissão e a validação em [JwtTokens](BarberBillingApi.Api/Security/JwtTokens.cs). A configuração de autenticação e a proteção padrão dos controllers ficam em [Program.cs](BarberBillingApi.Api/Program.cs).

## Faturamentos e relatórios

Todas as rotas desta seção exigem `Authorization: Bearer <token>`. Os totais e arquivos correspondem à conta em uso.

### Campos do faturamento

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

### Endpoints de faturamento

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
| 409 | Conflito de persistência |
| 500 | Falha inesperada, sem detalhes internos na resposta |

O desafio não estabelece uma regra de unicidade entre registros de faturamento. Não inventamos uma restrição que proibiria atendimentos legítimos. O 409 é tratado quando o banco sinaliza conflito de unicidade ou concorrência; não há cenário de conflito determinístico por dados duplicados do cliente. O filtro converte exceções conhecidas em ProblemDetails; [ApiController] trata erros de binding, e o middleware cobre exceções fora do filtro.

### Exemplo de POST em `/api/billings`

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

### Relatórios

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

### Geração dos arquivos

Para o PDF, instale as fontes TrueType regular e negrito de Arial, DejaVu Sans ou Liberation Sans. Para apontar para arquivos locais específicos, configure `Reports__RegularFont` e `Reports__BoldFont` com caminhos absolutos. O ClosedXML também pode precisar de fontes para calcular as larguras das colunas.

Com a API em execução e o token de uma conta ativa, use o Swagger ou execute os comandos a seguir no mesmo terminal das variáveis `base` e `token`.

```sh
curl -f -H "Authorization: Bearer $token" -o faturamento.pdf "$base/api/reports/pdf?weekStart=2024-03-04"
curl -f -H "Authorization: Bearer $token" -o faturamento.xlsx "$base/api/reports/excel?weekStart=2024-03-04"
```

<details>
<summary>Checklist da primeira etapa de faturamentos (24 itens)</summary>

- [x] Criar o projeto .NET.
- [x] Habilitar Swagger.
- [x] Configurar Controllers, Services, Repositories.
- [x] Criar a entidade Billing.
- [x] Criar BillingController.
- [x] Criar endpoint POST.
- [x] Listar com filtros, paginação e ordenação.
- [x] Buscar por ID.
- [x] Atualizar.
- [x] Excluir.
- [x] Gerar PDF.
- [x] Gerar Excel.
- [x] Validar campos obrigatórios.
- [x] Validar amount >= 0.
- [x] Excluir cancelados do total.
- [x] Tratamento global de erros.
- [x] Retornar 400 para dados inválidos.
- [x] Retornar 404 para inexistentes.
- [x] Retornar 201 na criação.
- [x] Retornar 200 para consultas e atualização.
- [x] Retornar 204 na exclusão.
- [x] Testes de unidade para regras e total.
- [x] Publicar no GitHub.
- [x] README de execução, testes e relatórios.

</details>

## Limites do projeto

Projeto didático de uma única instância. O cadastro é aberto. Para operar com dados reais, defina como cadastrar a equipe, as regras de retenção dos lançamentos e a autorização para relatórios compartilhados. A solução atual não inclui confirmação de e-mail, recuperação de senha ou renovação automática de tokens. Em uma implantação distribuída, revise o controle de tentativas por IP, o tratamento de proxies, a gestão das chaves e a aplicação das migrations.

## Referências

- [Autenticação JWT no ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0)
- [Configuração do ASP.NET Core Identity](https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0)
- [Testes de integração com WebApplicationFactory](https://learn.microsoft.com/aspnet/core/test/integration-tests?view=aspnetcore-10.0)
- [Criação de esquema e migrations do EF Core](https://learn.microsoft.com/ef/core/managing-schemas/ensure-created)
- [SQLite no EF Core](https://learn.microsoft.com/ef/core/providers/sqlite/)
- [FluentValidation](https://docs.fluentvalidation.net/), [PDFsharp](https://docs.pdfsharp.net/), [ClosedXML](https://docs.closedxml.io/) e [xUnit](https://xunit.net/)

Desafios de C# da Rocketseat. O exemplo visual de relatório serviu de referência e o PDF original não integra o repositório.
