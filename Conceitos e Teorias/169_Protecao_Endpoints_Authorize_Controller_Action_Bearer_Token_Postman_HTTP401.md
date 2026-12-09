# Aula 169 — Proteção de endpoints com Authorize, Bearer Token e testes no Postman

> **Objetivo:** proteger operações de uma API ASP.NET Core com o atributo Authorize, compreender sua aplicação em actions e controllers e distinguir falhas de autenticação de falhas da regra de negócio ou da infraestrutura.
>
> **Pré-requisito:** [Aula 168 — Configuração da autenticação JWT Bearer](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md).
>
> **Fonte:** transcrição fornecida pelo aluno, com aproximadamente 8min53s. O professor testa o endpoint de cadastro de despesas antes e depois de acrescentar Authorize, obtém um token pelo login, utiliza Bearer Token no Postman e transfere o atributo para o controller de despesas. A configuração de autenticação no Swagger fica para a próxima aula.
>
> **Fidelidade:** os fragmentos são reconstruídos conforme a narração e os padrões anteriores do projeto. A rota, os nomes das actions e suas assinaturas completas são ilustrativos. Os dados de login e tokens reais da demonstração não são reproduzidos. O professor atribui o HTTP 500 à ausência de associação entre a despesa e o usuário; a exceção concreta e o SQL não são apresentados. Os complementos sobre AllowAnonymous, políticas, integridade referencial e autorização por propriedade foram separados do conteúdo executado. Nenhum teste foi executado independentemente nesta documentação.

## 1. Configurar autenticação não é o mesmo que exigir autenticação

Nas aulas 164–167, o CashFlow passou a emitir JWT no cadastro e no login. Na aula 168, foram configurados o handler JWT Bearer, os esquemas padrão e os parâmetros de validação.

Ainda faltava determinar quais operações devem exigir uma identidade autenticada.

```text
Emissão de token:
    Cadastro/Login -> JWT

Configuração da autenticação:
    AddAuthentication -> AddJwtBearer

Pipeline:
    UseAuthentication -> UseAuthorization

Proteção de uma operação:
    [Authorize]
```

A emissão fornece uma credencial; a autenticação permite reconhecer essa credencial; a autorização verifica se a operação é permitida.

Sem uma política que exija autenticação, um endpoint pode permanecer acessível anonimamente mesmo depois de configurar UseAuthentication e UseAuthorization. O professor demonstra exatamente esse cenário.

O controller de despesas foi escolhido porque as operações financeiras pertencem a usuários. Não faz sentido, segundo o modelo de negócio do projeto, permitir que qualquer visitante utilize essas operações sem identificação.

## 2. Primeiro teste: endpoint ainda desprotegido

O professor inicia a API, coloca um breakpoint no endpoint de registro de despesas e envia requisições pelo Swagger e pelo Postman.

No Postman, utiliza o tipo No Auth. Nenhum JWT é enviado.

Antes de aplicar Authorize:

- A requisição chega ao breakpoint da action.
- O fluxo de registro é iniciado.
- A API retorna HTTP 500 por um problema de persistência já existente.

A chegada ao breakpoint demonstra que a requisição não foi impedida pela autorização. O status 500 não indica proteção do endpoint: é uma falha posterior.

O professor pretende resolver primeiro o controle de acesso e deixar a associação da despesa ao usuário para outra aula.

## 3. Atributos em C# e Authorize

Um atributo é uma forma declarativa de associar metadados a elementos do código, como classes e métodos. No ASP.NET Core, o framework utiliza esses metadados ao selecionar e executar endpoints.

O atributo Authorize está disponível no namespace:

```csharp
using Microsoft.AspNetCore.Authorization;
```

A forma abreviada:

```csharp
[Authorize]
```

corresponde ao tipo AuthorizeAttribute. A sintaxe de atributos em C# permite omitir o sufixo Attribute.

Sem argumentos adicionais, Authorize solicita a política padrão de autorização. Na configuração usual, essa política exige um usuário autenticado. O esquema JWT Bearer registrado na aula 168 permite realizar a autenticação utilizando os tokens do projeto.

O atributo não implementa o algoritmo HMAC, não lê o banco de usuários por si só e não gera um JWT. Ele informa ao mecanismo de autorização que a operação deve cumprir a política correspondente.

## 4. Proteger uma action específica

Inicialmente, o professor coloca Authorize somente no endpoint responsável pelo registro de despesas.

Exemplo reconstruído a partir do padrão de controllers do curso:

```csharp
[HttpPost]
[Authorize]
public async Task<IActionResult> Register(
    [FromServices] IRegisterExpenseUseCase useCase,
    [FromBody] RequestExpenseJson request)
{
    var response = await useCase.Execute(request);

    return Created(string.Empty, response);
}
```

Os tipos e a assinatura são ilustrativos; a alteração confirmada é a inclusão de Authorize na action existente.

As duas anotações possuem funções distintas:

| Atributo | Responsabilidade |
|---|---|
| HttpPost | Associar a action ao método HTTP POST |
| Authorize | Exigir o cumprimento da política de autorização |

Não é necessário repetir a configuração de TokenValidationParameters em cada action. A configuração central realizada em Program.cs é reutilizada.

Após adicionar o atributo, o professor reinicia a aplicação e mantém o breakpoint na action.

Ao enviar uma solicitação sem token pelo Swagger e pelo Postman, recebe HTTP 401. O breakpoint da action não é atingido.

Isso evidencia que a autorização impediu o processamento da operação protegida antes de o corpo da action ser executado.

## 5. O caminho de uma requisição protegida

Relembrando a ordem da aula 168:

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

O fluxo conceitual em um endpoint protegido é:

```text
Requisição HTTP
       |
       v
Seleção do endpoint
       |
       v
Autenticação (JWT Bearer)
       |
       v
Autorização ([Authorize])
       |
       +-- Credencial ausente/inválida -> challenge -> 401
       |
       +-- Identidade sem permissão -> forbid -> normalmente 403
       |
       v
Action do controller
       |
       v
Caso de uso
       |
       v
Resultado da operação
```

A autenticação bem-sucedida normalmente disponibiliza a identidade em HttpContext.User, por meio de um ClaimsPrincipal. A autorização utiliza essa identidade e os requisitos da política.

O professor não acessa HttpContext.User nesta gravação. A identificação do usuário da despesa será implementada posteriormente.

A configuração da aula anterior utiliza uma chave simétrica e a validação JWT compatível com o gerador. A simples presença de uma string no cabeçalho não é suficiente: a credencial precisa ser aceita pelo handler.

## 6. Obter um token pelo login

Depois de receber HTTP 401, o professor utiliza o endpoint de login no Swagger.

O fluxo já implementado nas aulas 166–167:

1. Recebe e-mail e senha.
2. Localiza o usuário por e-mail.
3. Verifica a senha utilizando BCrypt.Verify.
4. Emite o JWT se as credenciais forem válidas.
5. Retorna HTTP 200 com nome e token.

Exemplo de resposta ilustrativa, sem credencial real:

```json
{
  "name": "Pessoa Exemplo",
  "token": "HEADER.PAYLOAD.SIGNATURE"
}
```

O valor Token é uma credencial de acesso. Não é uma senha, mas sua posse pode permitir chamadas autenticadas enquanto ele for aceito pela API.

O professor copia o valor retornado para utilizá-lo no Postman. O token real não é reproduzido nesta documentação.

## 7. Enviar Bearer Token no Postman

O professor abre a requisição de cadastro de despesas e altera a aba Authorization:

1. Seleciona o tipo Bearer Token, em vez de No Auth.
2. Cola o JWT obtido no login no campo Token.
3. Envia a requisição.

Quando se utiliza o campo específico de Bearer Token, informar apenas o valor do token, sem acrescentar manualmente outro prefixo Bearer.

O Postman prepara um cabeçalho equivalente a:

```http
Authorization: Bearer TOKEN-DE-EXEMPLO
```

Caso se configure o cabeçalho manualmente, seu valor precisa incluir o esquema Bearer e o token.

Exemplo HTTP completo, ilustrativo:

```http
POST /api/expenses HTTP/1.1
Host: api.example.com
Authorization: Bearer TOKEN-DE-EXEMPLO
Content-Type: application/json

{
  "title": "Material de escritório",
  "date": "2024-05-10T14:00:00",
  "amount": 80.00,
  "paymentType": 0,
  "description": "Exemplo fictício"
}
```

A rota e os valores do request não são transcrições da tela. O valor numérico de PaymentType depende do enum real do projeto; consultar o contrato Swagger antes de executar.

O header Authorization transporta a credencial; o body contém os dados da operação de negócio.

**Complemento:** não incluir o token na URL nem registrar seu valor em logs. Utilizar HTTPS e proteger a credencial no cliente. A validação criptográfica do JWT não protege o token contra uso indevido por alguém que obtenha uma cópia válida.

## 8. O teste com token válido ainda retorna 500

Após enviar a solicitação com o token obtido no login, o professor observa que o breakpoint da action é atingido novamente.

O resultado final permanece HTTP 500, pelo problema de persistência já mencionado.

Essa sequência é fundamental para diagnosticar sistemas:

| Situação | Action executada? | Resultado observado |
|---|---|---|
| Antes de Authorize, sem token | Sim | 500 |
| Depois de Authorize, sem token | Não | 401 |
| Depois de Authorize, com token aceito | Sim | 500 |

O último resultado mostra que a requisição ultrapassou a barreira de autorização. Não demonstra que o cadastro da despesa foi concluído.

Autenticação e autorização são etapas necessárias, mas não garantem que as operações posteriores sejam bem-sucedidas.

Um erro de validação de dados, uma restrição de banco ou uma falha de conexão ainda pode interromper o caso de uso.

## 9. A causa narrada do erro de persistência: UserId

Desde a aula 153, Expense possui um relacionamento com User:

```csharp
public long UserId { get; set; }

public User User { get; set; } = default!;
```

A migration inicial criou a chave estrangeira entre despesas e usuários.

O fluxo de cadastro de despesas foi originalmente desenvolvido antes dessa associação. Ele ainda não está preenchendo UserId com o identificador do proprietário da despesa.

O professor explica que isso provoca o erro no momento de salvar a entidade.

### Correção técnica sobre nulidade

Na narração, UserId é descrito como nulo. Entretanto, na definição da aula 153, a propriedade é long, um tipo de valor não anulável.

Se essa definição permanece inalterada, uma propriedade não preenchida terá normalmente o valor padrão 0, não null.

Se o banco exige uma chave estrangeira válida e não existe usuário com essa chave, a inserção poderá falhar por integridade referencial. Uma propriedade long? teria comportamento de nulidade diferente.

A transcrição atual não apresenta a exceção de banco, o valor inspecionado de UserId ou o SQL executado. Portanto, a violação de chave estrangeira é uma explicação técnica compatível com o diagnóstico narrado, não um erro específico confirmado por inspeção independente.

Não solucionar esse problema removendo a chave estrangeira ou inventando um UserId fixo. O fluxo futuro deve obter a identidade autenticada e associar a despesa ao usuário correspondente.

Também não basta aceitar um UserId arbitrário no body. A associação precisa obedecer à identidade e à autorização da operação.

## 10. Proteger o controller inteiro

O professor percebe que colocar Authorize somente na action de registro não protege as demais operações.

Demonstra uma chamada ao GET de despesas pelo Swagger, sem token, que continua funcionando porque a autorização foi aplicada apenas ao POST.

Seria possível adicionar Authorize individualmente a todas as actions, mas, quando todas devem ser protegidas, a anotação na classe é mais adequada.

Reconstrução da estrutura:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ExpensesController : ControllerBase
{
    // Actions existentes de registro, consulta,
    // atualização e exclusão de despesas.
}
```

A grafia da classe e a rota são ilustrativas; preservar o controller real.

O atributo no controller aplica a exigência de autorização às suas actions, salvo exceções configuradas.

| Escopo | Consequência |
|---|---|
| Action | Protege a operação anotada |
| Controller | Aplica autorização às operações do controller |
| Política global ou fallback | Pode exigir autorização em outros endpoints, conforme configuração |

A política de fallback é um complemento; o professor não configura proteção global nesta aula.

Com o atributo no controller, não é necessário repetir a mesma exigência padrão em cada action.

## 11. Testes após proteger o controller

O professor reinicia a API e utiliza o Swagger para enviar requisições anônimas:

| Operação testada | Resultado narrado |
|---|---|
| GET de despesas | 401 |
| GET de despesa por Id | 401 |
| POST de registro de despesa | 401 |

Também demonstra novamente uma requisição com token aceito chegando ao breakpoint pelo Postman.

Não são demonstrados testes individuais de PUT, DELETE, JWT adulterado, assinatura inválida, expiração ou autorização por papel.

O comportamento geral esperado das demais actions decorre da aplicação do atributo à classe, mas não deve ser descrito como resultado de testes que não ocorreram.

## 12. Complemento: AllowAnonymous e políticas de autorização

Em alguns controllers, quase todas as operações são protegidas, mas pode existir uma action que deve aceitar chamadas anônimas.

O ASP.NET Core oferece AllowAnonymous:

```csharp
[Authorize]
public class ExampleController : ControllerBase
{
    [HttpGet("private")]
    public IActionResult Private()
    {
        return Ok();
    }

    [AllowAnonymous]
    [HttpGet("public")]
    public IActionResult Public()
    {
        return Ok();
    }
}
```

Exemplo fictício, não implementado no CashFlow nesta aula.

AllowAnonymous faz com que a autorização não imponha os requisitos de Authorize à operação correspondente. Não significa que o middleware de autenticação necessariamente deixe de executar.

Utilizar essa exceção apenas onde o acesso anônimo é intencional. Cadastro e login são exemplos de operações que precisam estar acessíveis para obtenção inicial de credenciais, conforme o contrato do projeto.

O professor aplica Authorize ao controller de despesas, não aos controllers de cadastro e login.

### Papéis e políticas

O atributo simples exige autenticação conforme a política padrão. Pode-se exigir condições adicionais, por exemplo:

```csharp
[Authorize(Roles = "Admin")]
```

ou:

```csharp
[Authorize(Policy = "CanGenerateReports")]
```

Os valores são fictícios. Para funcionarem, precisam de configuração coerente de papéis, claims e políticas. A geração de tokens das aulas anteriores ainda não demonstrou a inclusão da role no JWT.

Aplicar uma role ou política adicional é um assunto futuro, não uma implementação concluída na aula 169.

## 13. Autenticação não garante propriedade da despesa

**Complemento arquitetural e de segurança.**

Uma identidade autenticada pode tentar consultar ou modificar recursos que pertencem a outra pessoa. Authorize sozinho não determina se uma despesa pertence ao solicitante.

Considere dois usuários fictícios:

| Usuário | Despesa |
|---|---|
| Conta A | Id 10 |
| Conta B | Id 20 |

A conta A pode possuir um JWT válido e ainda assim não ter permissão para consultar, alterar ou excluir a despesa 20.

O servidor precisa associar a identidade à conta persistida e verificar a propriedade do recurso em cada operação relevante.

Exemplo conceitual de consulta:

```csharp
var expense = await dbContext.Expenses
    .AsNoTracking()
    .FirstOrDefaultAsync(expense =>
        expense.Id == requestedId &&
        expense.UserId == loggedUser.Id);
```

Esse exemplo pressupõe que loggedUser já foi obtido de uma identidade confiável. Não é código desenvolvido nesta aula.

A filtragem por proprietário deve abranger listagem, consulta individual, atualização, exclusão e relatórios, conforme as regras de negócio.

Uma chave estrangeira garante uma referência válida no banco, mas não impede que um usuário autenticado acesse registros de outro usuário. São responsabilidades diferentes.

## 14. HTTP 401, 403 e 500

| Status | Significado no cenário estudado |
|---|---|
| 401 Unauthorized | A operação protegida exige credenciais aceitas, mas não foi possível autenticar a solicitação |
| 403 Forbidden | A solicitação é recusada; tipicamente, a identidade autenticada não satisfaz a política |
| 500 Internal Server Error | Uma falha inesperada impediu o processamento |

No modelo JWT Bearer, um challenge normalmente retorna 401 com um cabeçalho WWW-Authenticate. Uma falha de autorização de uma identidade autenticada normalmente retorna 403.

Na aula, foram observados 401 e 500. O 403 é um complemento para diferenciar autenticação e autorização; não foi testado.

Não interpretar automaticamente qualquer 500 como erro de banco ou qualquer 401 como expiração: examinar a etapa em que a falha ocorreu e os diagnósticos seguros disponíveis.

## 15. Limitação atual do Swagger

O professor identifica um inconveniente: embora o Postman consiga enviar um Bearer Token, a interface Swagger atual não disponibiliza um campo para informar o JWT nas chamadas protegidas.

Isso não significa que a API aceite tokens apenas pelo Postman. Trata-se de uma ausência de configuração da interface de documentação e teste.

A próxima aula configurará o Swagger para oferecer o mecanismo de autorização.

**Complemento:** configurar um esquema de segurança no OpenAPI/Swagger descreve como o cliente deve enviar credenciais. Não substitui Authorize, os middlewares ou a validação do JWT na API. A proteção precisa existir no servidor independentemente da ferramenta utilizada para fazer a chamada.

## 16. Exercícios de fixação e aplicação

1. Explique por que AddAuthentication e UseAuthentication não protegem automaticamente todas as actions.
2. Crie um controller fictício de tarefas com uma action protegida por Authorize.
3. Transfira a anotação para a classe e descreva quais operações passam a exigir autenticação.
4. Crie uma exceção pública usando AllowAnonymous em um controller fictício.
5. Descreva o cabeçalho HTTP enviado por um cliente Bearer.
6. Diferencie os resultados esperados de um endpoint protegido sem token, com token inválido e com identidade sem permissão.
7. Explique por que o cadastro de despesa pode retornar 500 mesmo após autenticação bem-sucedida.
8. Explique a diferença entre UserId do tipo long e long? quando não inicializado.
9. Proponha uma verificação de propriedade de recursos para evitar que usuários acessem despesas alheias.
10. Planeje testes de autenticação e autorização, incluindo casos válidos e inválidos.

**Respostas orientadoras:** o registro e o pipeline disponibilizam o mecanismo, enquanto a política estabelece a exigência; Authorize pode ser aplicado à action ou à classe; AllowAnonymous permite exceções; Bearer utiliza Authorization; 401 e 403 correspondem a situações diferentes; um 500 pode ocorrer depois da proteção; long tem valor padrão zero e long? pode ser nulo; verificar propriedade exige relacionar identidade autenticada e recurso.

## 17. Resultado da aula e referências

Ao final da gravação:

- O controller de despesas passa a exigir autenticação.
- Requisições anônimas testadas são rejeitadas com 401.
- O login fornece um JWT aceito na chamada pelo Postman.
- O cadastro de despesas continua com a falha de persistência relatada.
- A configuração de autenticação no Swagger, a associação de despesas a usuários e as políticas de acesso mais específicas permanecem pendentes.

Referências oficiais consultadas para os esclarecimentos sobre os atributos, esquemas e políticas:

- [Autorização simples no ASP.NET Core MVC](https://learn.microsoft.com/pt-br/aspnet/core/mvc/security/authorization/simple).
- [Configuração de autenticação JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication).
- [Autorização baseada em políticas](https://learn.microsoft.com/aspnet/core/security/authorization/policies).

Leituras complementares sugeridas: [RFC 6750 — Bearer Token Usage](https://www.rfc-editor.org/rfc/rfc6750) e [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110).

**Conclusão:** a aula transforma a configuração de JWT da etapa anterior em uma exigência efetiva de autenticação para os endpoints de despesas. O professor comprova, nos cenários demonstrados, que o acesso anônimo é rejeitado e que uma credencial aceita permite alcançar a action. Isso ainda não comprova a segurança integral dos endpoints nem resolve a persistência da despesa. A próxima aula configura o Swagger para enviar o token.
