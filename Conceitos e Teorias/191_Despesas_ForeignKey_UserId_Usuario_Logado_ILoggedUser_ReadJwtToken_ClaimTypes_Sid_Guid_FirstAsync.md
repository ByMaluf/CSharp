# Aula 191 — Identificação do usuário logado: Foreign Key, ILoggedUser, ReadJwtToken, claims e consulta por GUID

> **Objetivo:** diagnosticar a falha de integridade referencial no cadastro de despesas e iniciar um serviço responsável por identificar o usuário autenticado a partir do identificador presente no JWT, recuperando a entidade User do banco de dados.
>
> **Pré-requisitos:** [Aula 100 — Injeção de dependência no cadastro de despesas](100_Injecao_de_Dependencia_Application_IRegisterExpenseUseCase_e_persistencia_MySQL.md), [Aula 153 — User, GUID e relacionamento de despesas](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 164 — Geração do JWT e claims](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md), [Aula 167 — Consultas sem tracking](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md) e [Aula 169 — Proteção de endpoints](169_Protecao_Endpoints_Authorize_Controller_Action_Bearer_Token_Postman_HTTP401.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 497 linhas, última fala em 15min42s e marcador final em 15min45s, conferida diretamente no arquivo. O professor reproduz um erro de foreign key em MySQL ao cadastrar uma despesa com UserId igual a zero; identifica a necessidade de associar a despesa ao usuário autenticado; cria ILoggedUser em Domain e LoggedUser em Infrastructure; inicia a implementação da leitura da claim ClaimTypes.Sid e da consulta por UserIdentifier.
>
> **Fidelidade:** os nomes fonéticos são normalizados para ILoggedUser, LoggedUser, JwtSecurityTokenHandler, ReadJwtToken, JwtSecurityToken, ClaimTypes.Sid, Guid.Parse e FirstAsync. Os fragmentos são reconstruídos, não extraídos do código-fonte. A narração não fornece a mensagem completa da exceção, o nome exato da constraint, o status numérico da resposta de erro, nem todos os namespaces e tipos de chave primária; por isso não são inventados. A implementação termina com uma variável token meramente ilustrativa, sem mecanismo de obtenção do JWT. O registro de ILoggedUser na DI, sua injeção no caso de uso, a atribuição definitiva de Expense.UserId e uma nova execução bem-sucedida não foram demonstrados. Os complementos técnicos são identificados separadamente; nenhum fragmento foi compilado ou executado independentemente.

## 1. Contexto: por que o cadastro de despesas deixou de funcionar?

O projeto CashFlow passou a possuir usuários, autenticação JWT e um relacionamento entre usuários e despesas.

Antes, a despesa podia ser cadastrada sem a associação com uma conta. Com o novo modelo, a entidade Expense possui UserId, que referencia a chave primária da entidade User.

Na aula, o professor inicia a API, faz login no Swagger e informa o token na opção Authorize para chamar o endpoint protegido de cadastro de despesas.

Ele utiliza uma despesa representando a compra de um teclado, com título, valor, data, descrição e pagamento por cartão de crédito. Os valores numéricos exatos não são lidos na transcrição.

Apesar de o token ser aceito e o request estar válido, a operação termina com uma mensagem de erro desconhecido.

O objetivo inicial é localizar a causa real, e não simplesmente alterar a mensagem de erro.

## 2. Depuração do caso de uso de cadastro

A sequência observada pelo professor é:

1. O endpoint protegido recebe a requisição.
2. O breakpoint no caso de uso é atingido.
3. A função Validate é executada, sem erro na entrada.
4. O AutoMapper cria a entidade Expense a partir do request.
5. Os dados da despesa estão preenchidos, mas UserId permanece igual a 0.
6. A entidade é adicionada ao repositório.
7. A Unit of Work tenta persistir as alterações.
8. A execução passa ao filtro de exceções.
9. A InnerException revela uma falha de chave estrangeira.
10. O Swagger recebe a resposta genérica de erro desconhecido.

O fluxo demonstra que a entrada HTTP válida não garante que a entidade esteja completa para atender às restrições de persistência.

## 3. O que representa UserId = 0?

A propriedade UserId armazena a referência ao usuário proprietário da despesa.

Quando uma propriedade de tipo numérico inteiro não anulável não é preenchida, seu valor padrão é zero.

Exemplo ilustrativo:

```csharp
public class Expense
{
    public long Id { get; set; }
    public long UserId { get; set; }
}
```

Os tipos long são ilustrativos; consultar a entidade real para confirmar a declaração.

```csharp
var expense = new Expense();

Console.WriteLine(expense.UserId); // 0
```

O valor zero não é uma referência automática ao usuário autenticado.

Ele indica que a propriedade ainda não recebeu o identificador necessário nesse fluxo.

O banco mostrado possui usuários com IDs 1, 2 e 3. Não existe usuário com ID 0.

## 4. Relacionamento One-to-Many: User e Expense

O modelo estudado na aula 153 estabelece uma relação de um para muitos:

```text
Users                        Expenses
+----------------+           +----------------+
| Id (PK)        | 1 ------ N| UserId (FK)    |
| UserIdentifier |           | Id (PK)        |
| Name           |           | Title          |
| ...            |           | ...            |
+----------------+           +----------------+
```

Um usuário pode possuir várias despesas. Cada despesa pertence a um usuário, conforme a associação obrigatória do modelo demonstrado.

| Conceito | Responsabilidade |
|---|---|
| Primary Key (PK) | Identificar um registro dentro da tabela |
| Foreign Key (FK) | Referenciar uma chave de outra tabela (ou da própria tabela) |
| Integridade referencial | Garantir que as referências respeitem as restrições do relacionamento |

No CashFlow, Expenses.UserId referencia Users.Id.

A propriedade UserIdentifier é outra informação: o identificador GUID que será utilizado no token.

## 5. Por que o MySQL rejeita a inserção?

Considere o estado ilustrativo correspondente ao banco observado:

| Users.Id | Usuário |
|---|---|
| 1 | Usuário A |
| 2 | Usuário B |
| 3 | Usuário C |

A aplicação tenta persistir uma despesa cujo UserId é 0.

Não há registro principal correspondente a esse valor. O MySQL rejeita a operação porque a foreign key exige uma referência existente.

```text
Expense.UserId = 0
        |
        v
Existe Users.Id = 0?
        |
        +-- Não -> violação de foreign key
```

Uma referência existente, como 1, poderia satisfazer a constraint naquele instante. Mas satisfazer a constraint não significa que o usuário escolhido seja o proprietário correto.

A aplicação precisa determinar a identidade da pessoa autenticada, e não selecionar qualquer ID existente.

## 6. Add versus persistência efetiva

O professor consegue adicionar a entidade ao repositório antes de ocorrer o erro.

Isso é compatível com o funcionamento do EF Core: Add normalmente marca a entidade para inserção no change tracker, enquanto SaveChanges ou SaveChangesAsync envia as alterações pendentes ao armazenamento.

No projeto, a Unit of Work coordena a confirmação das alterações.

```csharp
var entity = _mapper.Map<Expense>(request);

await _repository.Add(entity);

await _unitOfWork.Commit();
```

Os nomes e assinaturas desse fragmento são ilustrativos, seguindo o padrão das aulas anteriores.

A falha observada ocorre na etapa de persistência, quando o banco aplica suas restrições.

Não se trata necessariamente de uma falha na chamada Add, no roteamento ou no AutoMapper em si.

## 7. InnerException: investigando a causa de uma exceção

O professor expande o objeto de exceção no debugger e consulta InnerException.

Uma exceção de camada superior pode conter outra exceção que descreve a falha ocorrida em uma dependência.

```text
Exceção de persistência
    |
    +-- InnerException
            |
            +-- Mensagem do provedor MySQL
                indicando violação de foreign key
```

Em um cenário EF Core, uma DbUpdateException pode encapsular uma exceção do provedor de banco. Essa é uma explicação complementar; os tipos concretos não são confirmados literalmente na gravação.

A mensagem interna identifica a tabela de despesas, a chave estrangeira e a referência à tabela Users.

Essa informação permite localizar o problema de integridade referencial.

**Complemento de segurança:** detalhes internos de exceções e do banco devem ser utilizados no diagnóstico e em logs protegidos, não expostos indiscriminadamente ao cliente.

## 8. Por que a API retorna erro desconhecido?

A aplicação possui um filtro de exceções que diferencia as exceções conhecidas do domínio daquelas que não pertencem à hierarquia CashFlowException.

O professor constata que a falha de banco não é uma CashFlowException. Por isso, o filtro retorna a mensagem genérica de erro desconhecido.

A aula não informa o status HTTP numérico observado, embora o tratamento de erros inesperados normalmente utilize 500 Internal Server Error conforme o contrato estudado anteriormente.

A solução não consiste em transformar toda violação de chave estrangeira em erro de validação. Neste cenário, a aplicação deixou de preencher um dado que deveria obter do contexto autenticado.

## 9. O que precisa ser corrigido?

O professor identifica o ponto em que a entidade foi criada pelo AutoMapper.

A correção pretendida é atribuir a identificação do proprietário antes da persistência:

```csharp
var entity = _mapper.Map<Expense>(request);

// Intenção: preencher entity.UserId com o ID
// do usuário efetivamente autenticado.
```

Uma atribuição fixa, como entity.UserId = 1, poderia eliminar a falha de foreign key no exemplo observado, mas associaria todas as despesas à mesma conta.

Essa não é a solução proposta.

O professor pergunta de onde deve vir esse identificador e conclui que ele precisa ser recuperado a partir da identidade presente no token.

**Estado da aula:** ainda não foi implementada a atribuição definitiva dentro do RegisterExpenseUseCase.

## 10. Por que não confiar em um UserId informado pelo cliente?

**Aprofundamento de segurança.**

Se o cliente pudesse determinar livremente a propriedade UserId, poderia tentar associar uma despesa à conta de outra pessoa.

Por exemplo, uma pessoa autenticada como usuário 1 poderia enviar UserId = 2.

O valor 2 existe e satisfaz a foreign key, mas isso não comprova autorização.

A identificação do proprietário deve ser derivada da identidade autenticada no servidor.

```text
Foreign key válida
    !=
Operação autorizada
```

A integridade referencial protege a consistência das referências. A autenticação identifica o usuário. A autorização determina se ele pode realizar a operação sobre determinado recurso.

São responsabilidades complementares.

## 11. Autenticação e autorização no ExpensesController

O professor retoma o atributo Authorize já aplicado ao controller de despesas.

```csharp
[Authorize]
public class ExpensesController : ControllerBase
{
    // Endpoints de despesas.
}
```

O nome da classe é representativo da organização do curso.

No cenário configurado nas aulas 168 e 169, o esquema JWT Bearer autentica as requisições que apresentam um token aceitável, e a autorização exige uma identidade autenticada para os endpoints protegidos.

**Precisão:** Authorize não valida um JWT sozinho. Ele estabelece requisitos de autorização; o mecanismo de autenticação configurado valida o token e cria a identidade do usuário. Políticas, esquemas e eventuais atributos AllowAnonymous podem modificar o comportamento efetivo.

Também não basta estar autenticado para acessar qualquer despesa. Operações sobre recursos individuais precisam verificar a autorização sobre aquele recurso.

## 12. O conceito de usuário logado

O professor define usuário logado como a pessoa que se identifica pelo token na requisição e está executando aquele caso de uso.

Em APIs, é mais preciso falar em usuário autenticado ou identidade autenticada da requisição.

A expressão usuário logado não implica necessariamente que exista uma sessão armazenada no servidor.

No fluxo JWT estudado, a identificação acompanha cada requisição protegida.

```text
Cliente autenticado
    |
    +-- envia Bearer token
    |
    v
API
    |
    +-- autentica a requisição
    +-- identifica a conta correspondente
    +-- aplica a regra de negócio
```

O novo serviço deve disponibilizar essa entidade User ao código de aplicação.

## 13. Id versus UserIdentifier

A entidade User possui dois identificadores com finalidades distintas.

| Propriedade | Papel no projeto |
|---|---|
| Id | Chave primária utilizada nas associações relacionais |
| UserIdentifier | GUID utilizado para identificar o usuário no token |
| Expense.UserId | Chave estrangeira que referencia User.Id |

O token não precisa carregar diretamente a chave numérica utilizada pelo relacionamento.

Ele contém UserIdentifier, que permite localizar o registro correspondente e obter seu Id.

Exemplo fictício:

```text
User.Id = 2
User.UserIdentifier = 4fba2bb8-1db3-43da-9f4c-5d44e7d9b978
Expense.UserId = 2
```

A despesa precisa do valor 2, não do GUID como substituto da chave estrangeira.

O GUID deve ser utilizado como condição da consulta de identificação.

**Complemento:** gerar GUIDs reduz fortemente a probabilidade de colisões, mas a unicidade dos dados deve ser garantida por uma restrição apropriada no banco quando o modelo exige essa propriedade. A aula não confirma a existência de um índice único para UserIdentifier.

## 14. Relembrando as claims do JWT

Na aula 164, o gerador de token recebeu a entidade User e acrescentou claims à identidade que será representada no JWT.

Reconstrução parcial:

```csharp
new Claim(ClaimTypes.Name, user.Name);

new Claim(
    ClaimTypes.Sid,
    user.UserIdentifier.ToString());
```

Uma claim é uma declaração sobre uma identidade, como nome ou identificador.

O professor utiliza ClaimTypes.Sid (Security Identifier) para transportar o identificador GUID.

O valor é convertido para string porque a propriedade Value de Claim representa o conteúdo textual da declaração.

**Precisão:** a escolha de ClaimTypes.Sid é uma convenção do curso. Ela não significa que o GUID seja um SID nativo do Windows nem que a claim JSON se chame necessariamente sid. O handler pode mapear nomes de claims na emissão ou na autenticação.

## 15. Como recuperar o usuário pelo identificador do token?

O raciocínio apresentado é:

1. Obter o token da requisição.
2. Interpretar o JWT.
3. Localizar a claim que contém UserIdentifier.
4. Recuperar o valor textual.
5. Converter a string para Guid.
6. Consultar a tabela Users pelo identificador.
7. Retornar a entidade User correspondente.

```text
JWT -> Claim de identificação -> string
    -> Guid -> consulta Users -> User -> Id
```

O Id retornado pela entidade será útil na futura associação da despesa.

A primeira etapa, obter o token da requisição, ainda não está implementada.

## 16. Onde deve ficar o contrato desse serviço?

O professor utiliza a separação arquitetural já adotada no projeto.

A necessidade de saber quem é o usuário autenticado pode ser expressa como uma abstração consumida pelas regras de negócio.

Por isso, ele coloca a interface em Domain.

A implementação concreta depende de EF Core, DbContext e APIs de processamento JWT, ficando em Infrastructure.

```text
Application
     |
     v
Domain: ILoggedUser
     ^
     |
Infrastructure: LoggedUser
```

Application pode depender do contrato definido em Domain, sem precisar conhecer a forma concreta da consulta.

**Complemento arquitetural:** essa é uma decisão de organização do curso, não uma regra universal de DDD ou Clean Architecture. Outros projetos podem definir uma abstração de identidade corrente na camada Application, principalmente quando ela representa um serviço de contexto de execução. O objetivo principal é evitar dependência das regras de negócio de detalhes de transporte e infraestrutura.

## 17. Criação de ILoggedUser

Dentro do projeto Domain, o professor cria Services/LoggedUser/ILoggedUser.cs.

```csharp
// Importar o namespace da entidade User.

public interface ILoggedUser
{
    Task<User> Get();
}
```

O modificador public permite que outros assemblies da solução utilizem a interface.

O retorno Task<User> representa uma operação assíncrona que deverá produzir uma entidade User.

A assinatura não recebe token, HttpContext ou DbContext. Esses detalhes serão resolvidos pela implementação concreta.

O nome Get é considerado suficiente no contexto de uma interface chamada ILoggedUser.

## 18. Task<User> e o contrato de ausência

O professor utiliza Task<User>, não Task<User?>.

Isso expressa a expectativa de que a operação retorne um usuário existente.

Entretanto, o tipo de retorno não garante que a conta será encontrada.

Um token previamente válido pode continuar em circulação após a exclusão ou desativação de uma conta, por exemplo.

A implementação precisa definir o comportamento quando a identidade não corresponde mais a um usuário aceito.

No código ensinado, FirstAsync lança exceção se não encontrar um registro. A aula ainda não estabelece um tratamento específico para essa situação.

**Complemento:** a escolha entre retornar User?, lançar uma exceção conhecida ou adotar outra política depende do contrato do serviço e das regras de autenticação/autorização da aplicação.

## 19. Criação de LoggedUser em Infrastructure

O professor cria uma estrutura equivalente no projeto Infrastructure:

```text
CashFlow.Domain/
    Services/
        LoggedUser/
            ILoggedUser.cs

CashFlow.Infrastructure/
    Services/
        LoggedUser/
            LoggedUser.cs
```

A classe implementa a interface:

```csharp
public class LoggedUser : ILoggedUser
{
    public async Task<User> Get()
    {
        // Implementação em desenvolvimento.
    }
}
```

O modificador public da implementação é representativo; a transcrição não informa qual acesso final foi adotado. Uma classe internal também pode ser registrada pela própria Infrastructure, conforme a organização da solução.

O exemplo acima é um esqueleto, ainda sem retorno válido.

## 20. Injeção do CashFlowDbContext

A implementação precisa consultar Users.

O professor utiliza o mesmo padrão observado nos repositórios:

```csharp
private readonly CashFlowDbContext _dbContext;

public LoggedUser(CashFlowDbContext dbContext)
{
    _dbContext = dbContext;
}
```

A dependência é recebida pelo construtor, em vez de criar manualmente o contexto.

Isso permite reaproveitar o DbContext configurado para o ambiente.

No ambiente normal, o contexto utiliza o provedor MySQL. Na infraestrutura de testes preparada anteriormente, pode utilizar InMemory.

A aula não registra ainda o próprio ILoggedUser no contêiner de DI.

**Complemento:** considerando o lifetime scoped do DbContext, um registro scoped para LoggedUser é uma possibilidade coerente. Não se deve capturar um DbContext scoped em um serviço singleton.

## 21. JwtSecurityTokenHandler

A leitura do token utiliza o tipo já conhecido da geração de JWT:

```csharp
using System.IdentityModel.Tokens.Jwt;
```

```csharp
var tokenHandler = new JwtSecurityTokenHandler();
```

Esse handler oferece operações relacionadas a tokens, incluindo criação, escrita, leitura e validação por APIs distintas.

O professor reutiliza o conceito da aula 164 para interpretar o token que será recebido pela implementação.

A origem do token ainda é representada apenas por uma variável ilustrativa.

## 22. ReadJwtToken: interpretando a estrutura do JWT

Com uma string token disponível, a chamada apresentada é:

```csharp
JwtSecurityToken jwtToken =
    tokenHandler.ReadJwtToken(token);
```

ReadJwtToken interpreta a representação compacta do JWT e produz um JwtSecurityToken.

O resultado permite examinar informações do token, incluindo suas claims.

| Elemento | Finalidade |
|---|---|
| token | Representação textual recebida |
| JwtSecurityTokenHandler | Componente que interpreta o token |
| ReadJwtToken | Operação de leitura/parsing |
| JwtSecurityToken | Representação do JWT interpretado |

Um token ausente, malformado ou incompatível pode causar falha na leitura.

## 23. Leitura NÃO equivale a validação do JWT

**Ressalva fundamental de segurança.**

ReadJwtToken não valida a assinatura, a expiração ou os demais requisitos de confiança do token.

A documentação oficial da Microsoft alerta explicitamente que a operação não valida o token e que seu conteúdo não deve fundamentar decisões de segurança sem validação.

```text
ReadJwtToken
    -> interpreta os dados

Autenticação/validação do JWT
    -> verifica se o token é aceitável
    -> estabelece uma identidade autenticada
```

Um JWT pode ter uma estrutura legível e conter um identificador de usuário, mesmo quando não é autêntico.

Portanto, a consulta de um usuário por claim só é segura quando a identidade vem de um token devidamente validado e associado à requisição autenticada.

No contexto narrado, o endpoint já possui proteção JWT Bearer. O professor pressupõe um token válido. A aula não demonstra como o serviço garantirá que o token recebido corresponde ao mesmo token validado pelo esquema de autenticação.

Não utilizar o fragmento de leitura como um mecanismo independente de autenticação.

## 24. JwtSecurityToken.Claims e Claim.Type

O professor acessa as declarações do token:

```csharp
jwtToken.Claims
```

Essa propriedade disponibiliza uma sequência de Claim.

Cada Claim possui informações como Type e Value.

```csharp
var claim = jwtToken.Claims.First(
    claim => claim.Type == ClaimTypes.Sid);
```

A expressão lambda representa uma condição: selecionar a primeira declaração cujo tipo corresponde à constante utilizada na geração do JWT.

O namespace da constante é:

```csharp
using System.Security.Claims;
```

O método First, nesse ponto, é uma operação LINQ sobre os elementos do token, não uma consulta SQL.

## 25. First e a possibilidade de claim ausente

A operação First exige que exista pelo menos um elemento correspondente.

| Operação LINQ | Se encontrar | Se não encontrar |
|---|---|---|
| First(predicate) | Primeiro elemento correspondente | InvalidOperationException |
| FirstOrDefault(predicate) | Primeiro elemento correspondente | Valor padrão, null para Claim |
| Single(predicate) | Único elemento correspondente | Exceção se não houver exatamente um |

O professor utiliza First porque espera que o token emitido pela aplicação sempre contenha a claim.

Essa expectativa precisa ser protegida pelo contrato de autenticação.

Um token válido quanto à assinatura não implica necessariamente a existência de todas as claims exigidas por uma regra de negócio.

**Complemento:** uma implementação robusta pode validar explicitamente presença, formato e cardinalidade da claim antes de usar seu valor.

## 26. Cuidado com o mapeamento de nomes de claims

A aula utiliza ClaimTypes.Sid tanto na emissão quanto na busca.

Contudo, o JwtSecurityTokenHandler pode converter tipos de claims entre nomes curtos e identificadores .NET, conforme a configuração de mapeamento.

O valor de ClaimTypes.Sid é uma constante string de tipo de declaração. A representação no payload JWT e a representação no ClaimsPrincipal autenticado podem diferir.

ReadJwtToken examina as claims do token interpretado; não se deve presumir que ele aplique o mesmo mapeamento da autenticação JWT Bearer.

Por isso, a busca por ClaimTypes.Sid deve ser conferida na configuração e versão efetivamente utilizadas.

A aula ainda não executa esse código para confirmar que a claim foi encontrada.

**Complemento:** em outros contratos JWT, a claim sub pode representar o sujeito do token, ou pode haver uma claim customizada definida explicitamente. Não se deve substituir unilateralmente o tipo de claim do curso sem ajustar sua emissão e seu consumo de forma coerente.

## 27. Claim.Value: recuperando o identificador

Depois de encontrar a claim, o professor utiliza Value:

```csharp
var identifier = jwtToken.Claims
    .First(claim => claim.Type == ClaimTypes.Sid)
    .Value;
```

A expressão completa retorna uma string.

O conteúdo textual representa o GUID que foi convertido para string no momento da geração do JWT.

```text
Claim
   +-- Type  -> tipo da declaração
   +-- Value -> identificador textual
```

A variável identifier ainda não possui o tipo Guid.

Por isso, é necessário converter seu conteúdo antes de compará-lo com User.UserIdentifier.

## 28. Guid.Parse e Guid.TryParse

A implementação narrada utiliza:

```csharp
var userIdentifier = Guid.Parse(identifier);
```

Guid.Parse interpreta uma representação textual de GUID e devolve um valor do tipo Guid.

Exemplo:

```csharp
string identifier =
    "4fba2bb8-1db3-43da-9f4c-5d44e7d9b978";

Guid userIdentifier = Guid.Parse(identifier);
```

O exemplo contém um GUID fictício.

Se a string possuir formato inválido, Parse lança FormatException. Uma entrada nula também é inválida.

Uma alternativa complementar é:

```csharp
bool valid = Guid.TryParse(identifier, out var userIdentifier);
```

TryParse permite tratar uma entrada inválida sem depender da exceção de formato.

A conversão valida apenas o formato do identificador. Não comprova que o usuário existe ou que o token é legítimo.

## 29. Consultando Users por UserIdentifier

O professor completa o raciocínio da consulta:

```csharp
return await _dbContext.Users
    .AsNoTracking()
    .FirstAsync(user =>
        user.UserIdentifier == userIdentifier);
```

A condição compara dois valores do tipo Guid.

O resultado esperado é a entidade User associada ao identificador informado.

Essa consulta não procura o usuário pela chave primária Id, mas pelo identificador utilizado no token.

O método FirstAsync pertence às extensões de consulta do EF Core, disponibilizadas por Microsoft.EntityFrameworkCore.

## 30. AsNoTracking: o que realmente significa somente leitura?

O professor utiliza AsNoTracking porque não pretende modificar os dados do usuário nessa operação.

O método instrui o EF Core a não rastrear as entidades materializadas por aquela consulta.

| Consulta com tracking | Consulta com AsNoTracking |
|---|---|
| A entidade pode ficar associada ao change tracker | A entidade retornada não é rastreada por essa consulta |
| Alterações rastreadas podem ser persistidas em SaveChanges | Alterações no objeto não são detectadas automaticamente por aquele rastreamento |
| Adequada para fluxos de atualização | Adequada para diversas consultas de leitura |

**Precisão:** AsNoTracking não torna a entidade imutável.

As propriedades continuam podendo ser alteradas em memória, dependendo de seus setters. O objeto também pode ser anexado posteriormente a um contexto e modificado por operações explícitas.

O método não é uma barreira de segurança nem substitui controle de acesso.

A escolha é coerente com a finalidade de recuperar o usuário apenas para obter seus dados de identificação.

## 31. FirstAsync versus FirstOrDefaultAsync e SingleAsync

| Método | Nenhuma correspondência | Múltiplas correspondências |
|---|---|---|
| FirstAsync | Lança exceção | Retorna uma correspondência |
| FirstOrDefaultAsync | Retorna default (null para User) | Retorna uma correspondência |
| SingleAsync | Lança exceção | Lança exceção |
| SingleOrDefaultAsync | Retorna default | Lança exceção |

O professor escolhe FirstAsync por esperar que exista uma conta correspondente ao identificador do token.

Se o identificador for único por restrição do banco, não deve haver múltiplas correspondências.

Quando essa garantia não existe, FirstAsync não detecta duplicidades por si só.

A aula não trata o cenário de usuário inexistente nem define uma exception específica para essa falha.

## 32. LINQ em memória versus consulta traduzida pelo EF Core

A implementação possui duas operações de seleção semelhantes:

```csharp
jwtToken.Claims.First(
    claim => claim.Type == ClaimTypes.Sid);
```

```csharp
await _dbContext.Users.FirstAsync(
    user => user.UserIdentifier == userIdentifier);
```

A primeira percorre a sequência de claims já disponível em memória.

A segunda é uma operação assíncrona sobre o conjunto de entidades do EF Core, que, com um provedor relacional, traduz a consulta para uma operação no banco.

| Operação | Origem dos dados |
|---|---|
| Claims.First | Token interpretado |
| Users.FirstAsync | DbSet e provedor de persistência |

A sintaxe lambda é parecida, mas os mecanismos de execução são distintos.

O predicado da consulta precisa ser compatível com o provedor utilizado.

## 33. Implementação consolidada — estado intermediário

O código abaixo representa a intenção da aula. A origem do token ainda não foi implementada. A chamada ao método auxiliar GetToken e sua implementação que lança NotImplementedException são marcações didáticas explícitas da pendência, não código adicionado pelo professor. Assim, o exemplo não finge possuir uma integração que ainda não existe.

```csharp
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

// Importar os namespaces de User, ILoggedUser e CashFlowDbContext.

public class LoggedUser : ILoggedUser
{
    private readonly CashFlowDbContext _dbContext;

    public LoggedUser(CashFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User> Get()
    {
        // PENDENTE: obter o token da requisição autenticada.
        // Na aula, o professor apenas imagina o valor preenchido.
        string token = GetToken();

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);

        var identifier = jwtToken.Claims
            .First(claim => claim.Type == ClaimTypes.Sid)
            .Value;

        var userIdentifier = Guid.Parse(identifier);

        return await _dbContext.Users
            .AsNoTracking()
            .FirstAsync(user =>
                user.UserIdentifier == userIdentifier);
    }

    // Marcador didático: não faz parte da implementação do professor.
    private string GetToken() => throw new NotImplementedException(
        "A obtenção do token será implementada na próxima aula.");
}
```

**Atenção:** GetToken é apenas um marcador de pendência e lança uma exceção deliberadamente. Não deve ser usado como implementação funcional. A lógica após sua chamada pressupõe um token validado disponível. Não houve compilação independente.

A interface correspondente permanece:

```csharp
public interface ILoggedUser
{
    Task<User> Get();
}
```

## 34. Como a identificação poderá resolver o cadastro de despesas?

**Exemplo conceitual da etapa futura, não implementado nesta gravação.**

Uma vez que ILoggedUser esteja implementado, registrado e injetado no caso de uso, a regra poderá recuperar o usuário e utilizar sua chave primária.

```csharp
var loggedUser = await _loggedUser.Get();

var entity = _mapper.Map<Expense>(request);

entity.UserId = loggedUser.Id;

// Seguir com repositório e Unit of Work.
```

A posição exata da consulta e da atribuição deve respeitar a implementação final do professor.

O fluxo pretendido é:

```text
Identidade autenticada
        |
        v
ILoggedUser.Get()
        |
        v
User localizado por UserIdentifier
        |
        v
Expense.UserId = User.Id
        |
        v
Persistência da despesa
```

A associação deixa de depender de um número arbitrário e passa a refletir o proprietário autenticado.

## 35. Complemento: utilizar a identidade já autenticada

Uma alternativa arquitetural é recuperar as claims diretamente do ClaimsPrincipal produzido pelo middleware de autenticação, em vez de analisar novamente o JWT bruto.

O ASP.NET Core disponibiliza a identidade autenticada em HttpContext.User.

Exemplo conceitual, fora do código narrado:

```csharp
var principal = httpContext.User;

if (principal.Identity?.IsAuthenticated != true)
{
    // Tratar a ausência de identidade autenticada.
}

// Recuperar a claim de identificação conforme
// o contrato e o mapeamento configurados.
```

Essa estratégia evita depender da reinterpretação independente do token e aproveita a identidade estabelecida pelo mecanismo de autenticação.

A aplicação deve garantir que a identidade vem do esquema esperado e que a claim atende às regras do projeto.

Também é possível encapsular a obtenção da identidade em uma abstração, mantendo os detalhes HTTP fora do caso de uso.

O professor não introduz IHttpContextAccessor, HttpContext.User nem outra forma concreta de receber o token nesta aula. A solução escolhida será apresentada posteriormente.

## 36. Situações de falha ainda não tratadas

| Situação | Possível consequência |
|---|---|
| Token ausente ou malformado | Falha de autenticação ou parsing |
| Token adulterado ou expirado | Deve ser rejeitado pelo mecanismo de autenticação |
| Claim de identificação ausente | First pode lançar exceção |
| Identificador com formato inválido | Guid.Parse lança exceção |
| Identificador sem usuário correspondente | FirstAsync lança exceção |
| Identificador duplicado no banco | FirstAsync pode escolher uma correspondência sem detectar a duplicidade |
| Conta desativada | Depende das regras de acesso da aplicação |
| Despesa associada a outro usuário | Problema de autorização, mesmo com foreign key válida |

A implementação final precisa definir como erros esperados serão tratados e evitar expor dados de outros usuários.

A tabela é uma análise complementar de riscos, não uma lista de falhas observadas na gravação.

## 37. Relação com os testes de integração já estudados

Na aula 190, foram preparados usuários e credenciais de teste para autenticação.

Esse estado inicial poderá ser útil em futuros testes de endpoints protegidos de despesas.

Exemplos de cenários possíveis, ainda não implementados:

- Cadastro autenticado associa a despesa ao usuário correto.
- Requisição sem token é rejeitada.
- Token inválido ou expirado é rejeitado.
- Usuário não pode acessar ou alterar despesas de outra conta.
- A entidade persistida possui UserId correspondente ao usuário autenticado.

**Ressalva importante:** o EF Core InMemory não reproduz as restrições relacionais do MySQL. Uma suíte baseada somente nele pode não detectar a mesma violação de foreign key observada nesta aula.

Testes de persistência com MySQL dedicado ou outro banco relacional apropriado podem complementar os testes HTTP em memória, conforme a estratégia de isolamento.

Nenhum teste novo é executado nesta gravação.

## 38. O que foi concluído e o que permanece pendente?

| Etapa | Situação |
|---|---|
| Reprodução do erro de cadastro | Observada no Swagger |
| Identificação do UserId igual a zero | Confirmada durante o debug |
| Diagnóstico da foreign key | Confirmado pela InnerException |
| Definição do usuário logado | Explicada |
| Criação de ILoggedUser em Domain | Realizada |
| Criação de LoggedUser em Infrastructure | Iniciada |
| Injeção do DbContext | Escrita |
| Leitura do JWT e busca da claim | Lógica escrita |
| Conversão do identificador em Guid | Escrita |
| Consulta Users com AsNoTracking e FirstAsync | Escrita |
| Obtenção real do token da requisição | Pendente |
| Registro de ILoggedUser no contêiner | Não demonstrado |
| Injeção de ILoggedUser no caso de uso de despesas | Não demonstrada |
| Preenchimento definitivo de Expense.UserId | Pendente |
| Nova execução bem-sucedida do cadastro | Não demonstrada |

A aula identifica a causa do problema e prepara parte da solução. Não demonstra a correção completa da funcionalidade.

## 39. Exercícios de revisão

1. Por que o cadastro de despesas falha mesmo com a requisição válida?
2. Qual é a diferença entre Id e UserId na entidade Expense?
3. Por que UserId igual a zero viola a foreign key no banco mostrado?
4. Qual é a diferença entre integridade referencial e autorização?
5. Por que não atribuir um ID de usuário fixo para corrigir o erro?
6. Para que serve InnerException durante a depuração?
7. Qual é a diferença entre autenticação e autorização?
8. O atributo Authorize valida o JWT por conta própria?
9. Qual é a diferença entre User.Id e User.UserIdentifier?
10. Qual tipo de claim o professor utiliza para transportar o GUID?
11. Por que a interface ILoggedUser foi colocada em Domain?
12. Por que LoggedUser precisa do DbContext?
13. Qual a finalidade de Task<User> Get()?
14. O que ReadJwtToken retorna?
15. Ler um token comprova sua autenticidade?
16. Qual a finalidade de Claim.Type e Claim.Value?
17. O que acontece se First não encontrar a claim esperada?
18. Qual é a diferença entre Guid.Parse e Guid.TryParse?
19. AsNoTracking impede alterações no objeto em memória?
20. Qual é a diferença entre FirstAsync e FirstOrDefaultAsync?
21. Por que o mapeamento de claims deve ser conferido?
22. Como o usuário recuperado poderá fornecer o UserId da despesa?
23. O EF Core InMemory reproduz todas as restrições de foreign key do MySQL?
24. Qual etapa essencial ficou para a próxima aula?

## 40. Mapa mental e conclusão

```text
Cadastro de despesas e usuário autenticado
  |
  +-- Problema
  |     +-- Expense.UserId = 0
  |     +-- Users.Id = 0 inexistente
  |     +-- violação de foreign key
  |     +-- erro desconhecido na API
  |
  +-- Identificação
  |     +-- endpoint protegido por Authorize
  |     +-- JWT com UserIdentifier
  |     +-- ClaimTypes.Sid (convenção do curso)
  |
  +-- Domain
  |     +-- Services/LoggedUser
  |     +-- ILoggedUser
  |           +-- Task<User> Get()
  |
  +-- Infrastructure
  |     +-- LoggedUser : ILoggedUser
  |     +-- CashFlowDbContext por DI
  |     +-- token (origem pendente)
  |     +-- ReadJwtToken (somente parsing)
  |     +-- Claims.First(...).Value
  |     +-- Guid.Parse
  |     +-- Users.AsNoTracking().FirstAsync(...)
  |
  +-- Finalidade futura
  |     +-- obter User.Id
  |     +-- preencher Expense.UserId
  |     +-- persistir despesa do usuário autenticado
  |
  +-- Próxima aula
        +-- obter o token efetivo da requisição
        +-- completar a integração
```

O problema observado não está nos valores de título, data, descrição ou pagamento enviados pelo cliente. A entidade não possui a chave estrangeira do seu proprietário.

O professor introduz uma abstração para recuperar o usuário autenticado e começa uma implementação que lê o identificador GUID representado em uma claim do JWT e consulta a tabela de usuários.

A solução ainda não está completa. A obtenção do token, a composição da dependência e sua utilização no cadastro de despesas precisam ser concluídas antes de confirmar a correção do erro.

A distinção mais importante é que a chave estrangeira deve refletir a identidade legitimamente autenticada, não apenas um ID existente. Ler um JWT sem validá-lo não estabelece essa identidade.

## Referências e continuidade

- [Aula 100 — Injeção de dependência no cadastro de despesas](100_Injecao_de_Dependencia_Application_IRegisterExpenseUseCase_e_persistencia_MySQL.md)
- [Aula 114 — ExceptionFilter e tratamento de erros](114_SOLID_OCP_Open_Closed_Principle_Polimorfismo_ExceptionFilter_StatusCode_GetErrors.md)
- [Aula 153 — User, GUID e foreign key](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 162 — JWT e validação da assinatura](162_JWT_Header_Payload_Claims_Base64Url_HMAC_SHA256_Assinatura_Validacao.md)
- [Aula 164 — Geração de JWT e claims](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md)
- [Aula 167 — AsNoTracking e consultas](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md)
- [Aula 168 — Autenticação JWT Bearer](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md)
- [Aula 169 — Authorize e proteção de endpoints](169_Protecao_Endpoints_Authorize_Controller_Action_Bearer_Token_Postman_HTTP401.md)
- [Aula 190 — Testes de integração de login e seeding](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Microsoft Learn — JwtSecurityTokenHandler.ReadJwtToken](https://learn.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt.jwtsecuritytokenhandler.readjwttoken) (verificação complementar: leitura não valida o token)
- [Microsoft Learn — Autenticação JWT Bearer no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-9.0)
- [Microsoft Learn — Tracking versus no-tracking](https://learn.microsoft.com/pt-br/ef/core/querying/tracking)
- [Microsoft Learn — Métodos de extensão de consulta do EF Core](https://learn.microsoft.com/pt-br/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions?view=efcore-8.0)
- [Microsoft Learn — Guid.Parse](https://learn.microsoft.com/pt-br/dotnet/api/system.guid.parse)

As referências complementam a transcrição sem antecipar a implementação efetiva da próxima aula.
