# Aula 204 — Preparação dos testes de relatórios: FilterByMonth, Moq It.IsAny, roles, seeding, IDs únicos e FromQuery

> **Objetivo:** preparar a infraestrutura necessária para os futuros testes unitários e de integração de geração de relatórios PDF e Excel, acrescentando a configuração do filtro mensal ao builder do repositório, criando usuários e despesas distintos para os perfis de administrador e membro do time e padronizando o recebimento do período dos relatórios pela query string.
>
> **Pré-requisitos:** [Aula 119 — DateOnly e FromHeader](119_Relatorio_Excel_DateOnly_DateTime_FromHeader_Filtros_HTTP_GET.md), [Aula 123 — FilterByMonth](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md), [Aula 128 — PDF e FromQuery](128_Relatorio_PDF_Parte_1_Endpoint_GET_FromQuery_UseCase_DI_Application_Pdf.md), [Aula 153 — User e Roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 175 — Moq e It.IsAny](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md), [Aula 179 — UserBuilder e return this](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md), [Aula 195 — Relatórios e autorização](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md), [Aula 199 — ExpenseBuilder e seeding](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md), [Aula 201 — Identity Managers](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md), [Aula 202 — Fixtures e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md) e [Aula 203 — Testes de atualização](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (634 linhas contabilizadas por wc; última fala iniciada em 19min18s). O professor implementa FilterByMonth no builder de leitura, acrescenta role opcional ao UserBuilder, instancia o administrador e sua despesa na factory e altera FromHeader para FromQuery no endpoint Excel. Nesta gravação ainda não são implementados os testes de relatórios; eles ficam para a próxima aula.
>
> **Fidelidade:** os exemplos foram reconstruídos a partir da narração e das aulas anteriores. Os nomes dos parâmetros, namespaces e ordem dos argumentos de métodos auxiliares são representativos. A propriedade antes chamada Expense é representada agora por Expense_Team_Member e Expense_Admin, acompanhando a nomenclatura de User_Team_Member e User_Admin das aulas anteriores; a transcrição fonética não confirma a grafia literal do sufixo do membro. A narração confirma os IDs 1 e 2 para cada conjunto de entidades, o retorno de Expense em AddExpenses, a preservação do fluxo de senha, It.IsAny<DateOnly>() e o parâmetro opcional role com padrão de membro do time. Os exemplos de Verify, validação de datas, testes de autorização, cache e refatorações alternativas são complementos, não alterações realizadas pelo professor. Nenhum código foi compilado ou executado independentemente. A aula não informa nova contagem de testes; permanece como última contagem demonstrada a de 83 casos aprovados na aula 203.

## 1. Os três pontos da aula

O fluxo de despesas já possui testes de cadastro, consulta, atualização e exclusão. Faltam os relatórios.

Antes de escrever esses testes, é necessário preparar as condições que permitirão executá-los corretamente.

| Ponto | Arquivo ou classe | Alteração |
|---|---|---|
| 1 | ExpensesReadOnlyRepositoryBuilder | Configurar FilterByMonth |
| 2 | UserBuilder e CustomWebApplicationFactory | Preparar administrador, membro do time e despesas distintas |
| 3 | ReportController | Receber month pela query string também no Excel |

O trabalho desta aula é de infraestrutura e consistência do contrato HTTP. Não se deve confundi-lo com a implementação dos testes de geração de arquivos que serão apresentados na próxima aula.

## 2. Relembrando o contrato de leitura mensal

Na aula 195, os relatórios passaram a considerar tanto o mês quanto o usuário autenticado.

```csharp
public interface IExpensesReadOnlyRepository
{
    Task<List<Expense>> FilterByMonth(
        User user,
        DateOnly date);

    // Demais contratos de leitura.
}
```

O método retorna as despesas associadas ao usuário e ao mês solicitado.

São dois critérios independentes:

- proprietário da despesa;
- período de referência.

Na implementação real, omitir qualquer um desses critérios pode produzir um relatório incorreto. Em especial, filtrar somente por mês não garante o isolamento dos dados de cada usuário.

## 3. Fluxo dos casos de uso de relatórios

```text
GET /api/report/{formato}?month={data}
    |
    +-- Autenticação JWT
    +-- Autorização: role ADMIN
    |
    +-- ILoggedUser.Get()
    +-- FilterByMonth(loggedUser, month)
    |
    +-- Lista de despesas
           |
           +-- geração de PDF ou XLSX
           +-- comportamento de relatório vazio, conforme o contrato
```

O filtro mensal é uma dependência dos dois casos de uso. Um único builder de repositório pode preparar a resposta para ambos.

A autorização decide se o usuário pode gerar o relatório. O filtro no repositório decide quais despesas podem aparecer nele. São responsabilidades complementares.

## 4. DateOnly: por que esse tipo aparece na interface?

DateOnly representa uma data de calendário sem horário nem fuso horário.

```csharp
var referenceDate = new DateOnly(2024, 5, 1);

int year = referenceDate.Year;   // 2024
int month = referenceDate.Month; // 5
```

Mesmo quando o filtro utiliza apenas ano e mês, o DateOnly possui também um dia.

No contrato estudado, o dia representa uma data pertencente ao mês de referência: a implementação de FilterByMonth utiliza o mês e o ano para selecionar o período.

```csharp
DateOnly today = DateOnly.FromDateTime(DateTime.Today);
```

DateTime.Today, isoladamente, não é um DateOnly. A chamada direta a FilterByMonth com um DateTime não corresponde à assinatura.

Um formato HTTP inequívoco para transportar essa data é yyyy-MM-dd, por exemplo 2024-05-01.

## 5. O papel do mock no teste unitário de relatório

O teste unitário do caso de uso não precisa consultar o banco de dados para testar a geração do arquivo.

Ele precisa fornecer a lista de entidades que o gerador deverá processar.

```text
Caso de uso
    |
    +-- IExpensesReadOnlyRepository (mock)
            |
            +-- devolve uma lista previamente preparada
    |
    +-- gerador de documento
```

O mock atua como uma implementação controlada do contrato de leitura. Não executa a consulta LINQ real, não acessa o DbContext e não implementa automaticamente as regras de filtragem por mês.

Isso permite testar o comportamento do caso de uso em condições previsíveis.

## 6. Novo método FilterByMonth no builder

O professor acrescenta uma configuração semelhante à de GetById e GetAll.

```csharp
public ExpensesReadOnlyRepositoryBuilder FilterByMonth(
    User user,
    List<Expense> expenses)
{
    _repository
        .Setup(repo => repo.FilterByMonth(
            user,
            It.IsAny<DateOnly>()))
        .ReturnsAsync(expenses);

    return this;
}
```

A assinatura recebe a entidade User e a lista de despesas a ser devolvida.

O Setup descreve uma invocação do método da interface. A configuração estabelece:

- primeiro argumento: o usuário informado;
- segundo argumento: qualquer valor do tipo DateOnly;
- retorno: a lista fornecida ao builder.

A grafia It.IsAny<DateOnly>() corresponde à descrição oral do recurso de Moq.

## 7. Retorno do próprio builder

O retorno this não é o repositório.

```csharp
return this;
```

O método retorna a própria instância de ExpensesReadOnlyRepositoryBuilder, permitindo encadear configurações.

```csharp
var repository =
    new ExpensesReadOnlyRepositoryBuilder()
        .FilterByMonth(user, expenses)
        .Build();
```

O primeiro método configura o mock. Build expõe o objeto simulado que implementa IExpensesReadOnlyRepository.

Esse padrão é chamado fluent interface e já foi estudado na aula 179.

## 8. O significado de It.IsAny<T>()

It é uma classe do Moq utilizada em expressões de configuração e verificação de chamadas.

```csharp
It.IsAny<DateOnly>()
```

Nesse contexto, representa um *argument matcher*: um critério de correspondência que aceita qualquer valor do tipo DateOnly.

Não é uma instrução para a aplicação gerar uma data aleatória. Não substitui a data passada pelo caso de uso. Não faz o repositório calcular despesas do mês.

A data real da chamada continua existindo; o mock apenas não exige um valor exato para aplicar o Setup.

## 9. Comparando argumento específico com matcher

```csharp
var month = new DateOnly(2024, 5, 1);

_repository
    .Setup(repo => repo.FilterByMonth(user, month))
    .ReturnsAsync(expenses);
```

Nessa primeira versão, o retorno configurado só corresponde à chamada com o usuário previsto e a data prevista.

```csharp
_repository
    .Setup(repo => repo.FilterByMonth(
        user,
        It.IsAny<DateOnly>()))
    .ReturnsAsync(expenses);
```

Na segunda versão, a data não precisa ser igual a month.

| Chamada do caso de uso | Setup com data específica | Setup com It.IsAny |
|---|---|---|
| Usuário esperado, 2024-05-01 | Corresponde | Corresponde |
| Usuário esperado, 2024-05-30 | Não corresponde à data exata | Corresponde |
| Usuário esperado, 2024-06-01 | Não corresponde | Corresponde |
| Usuário diferente | Não corresponde ao usuário, quando os objetos não são considerados iguais | Não corresponde ao usuário, na mesma condição |

Um Setup que não corresponde não significa necessariamente que uma exceção será lançada. O comportamento depende de MockBehavior, DefaultValueProvider e dos demais Setups.

## 10. Por que o usuário é específico e a data é flexível?

O professor quer preparar um teste focado na geração de documentos com uma lista de despesas conhecida.

A data não é utilizada pelo mock para calcular a lista. A lista foi fornecida previamente.

Manter o usuário específico e flexibilizar a data permite reutilizar o mesmo builder para diferentes cenários de geração.

Entretanto, isso não significa que a data nunca importa em testes unitários. Se o objetivo do teste também for verificar o encaminhamento do período, aceitar qualquer data enfraquece essa verificação.

O nível de precisão do matcher deve ser escolhido conforme o comportamento que se deseja testar.

## 11. O que o filtro simulado não verifica?

Considere que expenses contém duas despesas de maio.

```csharp
var repository =
    new ExpensesReadOnlyRepositoryBuilder()
        .FilterByMonth(user, expenses)
        .Build();

var may = await repository.FilterByMonth(
    user,
    new DateOnly(2024, 5, 1));

var june = await repository.FilterByMonth(
    user,
    new DateOnly(2024, 6, 1));
```

As duas chamadas recebem a lista configurada. Isso é proposital no Setup apresentado.

Se o caso de uso encaminhar junho quando deveria encaminhar maio, o mock, sozinho, não detectará o problema.

Por isso é importante entender a diferença entre testar o gerador de documentos e testar a implementação do filtro mensal.

## 12. Complemento: It.Is<T>() com predicado

Quando a data precisa pertencer ao mês esperado, pode-se usar um predicado em vez de aceitar todos os valores.

```csharp
var expectedMonth = new DateOnly(2024, 5, 1);

_repository
    .Setup(repo => repo.FilterByMonth(
        user,
        It.Is<DateOnly>(date =>
            date.Year == expectedMonth.Year &&
            date.Month == expectedMonth.Month)))
    .ReturnsAsync(expenses);
```

O dia continua flexível, mas ano e mês passam a fazer parte da correspondência.

| Matcher | O que corresponde |
|---|---|
| Data específica | Ano, mês e dia exatos |
| It.IsAny<DateOnly>() | Qualquer DateOnly |
| It.Is<DateOnly>(predicado) | Somente datas que satisfazem o predicado |

O matcher com predicado não filtra a lista: ele restringe quais chamadas receberão a lista.

## 13. Complemento: confirmar o argumento com Verify

Outra estratégia consiste em permitir que o mock devolva os dados e verificar separadamente se a data correta foi encaminhada.

```csharp
var repository = new Mock<IExpensesReadOnlyRepository>();

repository
    .Setup(repo => repo.FilterByMonth(
        user,
        It.IsAny<DateOnly>()))
    .ReturnsAsync(expenses);

// Executar o caso de uso aqui.

repository.Verify(
    repo => repo.FilterByMonth(user, expectedMonth),
    Times.Once());
```

Isso expressa duas responsabilidades:

1. fornecer os dados que o caso de uso precisa;
2. confirmar que o caso de uso realmente solicitou o período desejado.

Se o contrato trata qualquer dia daquele mês como equivalente, a verificação pode usar o predicado da seção anterior.

O acesso a Mock<T> pode ser obtido por criação direta ou Mock.Get sobre o objeto simulado. O professor ainda não acrescentou essas verificações nesta aula.

## 14. Complemento: correspondência de User

Passar user como argumento específico faz o Moq comparar o argumento recebido com o valor configurado, usando seus mecanismos de igualdade.

Em uma classe comum que não redefine igualdade, instâncias distintas geralmente não são consideradas iguais mesmo com o mesmo ID.

Se a regra que se deseja verificar for a identidade lógica por chave, uma alternativa é:

```csharp
_repository
    .Setup(repo => repo.FilterByMonth(
        It.Is<User>(u => u != null && u.Id == user.Id),
        It.IsAny<DateOnly>()))
    .ReturnsAsync(expenses);
```

Essa configuração aceita uma entidade distinta que represente o mesmo ID.

O matcher escolhido deve refletir o contrato: identidade de instância ou identidade lógica do usuário. Não flexibilizar para qualquer User quando o objetivo envolve verificar o proprietário.

## 15. Testes futuros de lista vazia

O builder também poderá fornecer uma lista vazia:

```csharp
var repository =
    new ExpensesReadOnlyRepositoryBuilder()
        .FilterByMonth(user, new List<Expense>())
        .Build();
```

Uma lista vazia representa uma consulta válida sem despesas encontradas.

Ela não é a mesma coisa que null. Retornar null quando o contrato promete uma lista pode criar um cenário incompatível com a implementação real.

O comportamento esperado dos relatórios vazios deverá seguir os casos de uso e o controller existentes (aulas 122 e 128 apresentam NoContent quando não há bytes de relatório). Esta gravação prepara a dependência, mas ainda não implementa o teste de relatório vazio.

## 16. Segundo ponto: CustomWebApplicationFactory

A classe foi reorganizada na aula 201 para centralizar dados de teste em managers de identidade.

Até então, o administrador já possuía uma propriedade declarada, porém não havia sido instanciado no seeding.

```csharp
public UserIdentityManager User_Team_Member
    { get; private set; } = default!;

public UserIdentityManager User_Admin
    { get; private set; } = default!;

public ExpenseIdentityManager Expense
    { get; private set; } = default!;
```

O objetivo agora é deixar preparados dois usuários reais no ambiente de teste e uma despesa para cada um.

Lembre-se: default! suprime o aviso de nulabilidade. O operador não instancia o manager. User_Admin precisa receber uma instância válida durante a preparação da factory.

## 17. Por que precisamos de dois perfis?

Os endpoints de PDF e Excel foram restringidos a administradores na aula 195.

```csharp
[Authorize(Roles = Roles.ADMIN)]
public class ReportController : ControllerBase
{
    // Actions de geração dos relatórios.
}
```

| Perfil | JWT autenticado | Permissão de relatório |
|---|---|---|
| Membro do time | Sim | Não |
| Administrador | Sim | Sim, respeitando as demais regras |

Um teste com apenas um administrador não verifica que o membro do time é impedido de acessar o endpoint.

Um teste com apenas um membro do time não permite exercitar o caminho autorizado de geração.

Além disso, cadastrar despesas para ambos fornece dados para detectar uma futura falha de isolamento.

## 18. Role padrão da entidade User

A entidade User foi definida com um papel padrão de membro do time:

```csharp
public string Role { get; set; } = Roles.TEAM_MEMBER;
```

Até esta aula, o UserBuilder não precisava configurar explicitamente essa propriedade, porque a inicialização padrão da entidade já atendia aos cenários existentes.

Agora o mesmo builder precisa conseguir produzir tanto membros quanto administradores.

A constante Roles.ADMIN deve corresponder ao valor efetivo exigido pelo atributo Authorize e pelo mapeamento de claims. Não é necessário duplicar o valor textual da role em diferentes locais.

## 19. A inclusão de um parâmetro opcional em Build

Em vez de alterar todos os consumidores, o professor acrescenta um parâmetro com valor padrão.

```csharp
public static User Build(
    string role = Roles.TEAM_MEMBER)
{
    // Reutilizar a geração existente.
}
```

Na configuração de Bogus, acrescenta:

```csharp
.RuleFor(user => user.Role, _ => role)
```

A primeira lambda identifica a propriedade da entidade. A segunda devolve o valor recebido no parâmetro role.

O professor observa 15 referências existentes ao método Build na IDE antes da mudança.

As chamadas comuns continuam válidas e recebem o comportamento padrão de membro do time quando recompiladas.

## 20. Exemplo do builder com role

Exemplo representativo do padrão da aula 190, preservando a lógica de geração de senha para testes e acrescentando a nova regra:

```csharp
public class UserBuilder
{
    public static User Build(
        string role = Roles.TEAM_MEMBER)
    {
        return new Faker<User>()
            .RuleFor(user => user.Id, _ => 1)
            .RuleFor(user => user.Name,
                faker => faker.Person.FirstName)
            .RuleFor(user => user.Email,
                (faker, user) =>
                    faker.Internet.Email(user.Name))
            .RuleFor(user => user.Password,
                faker => faker.Internet.Password())
            .RuleFor(user => user.UserIdentifier,
                _ => Guid.NewGuid())
            .RuleFor(user => user.Role, _ => role)
            .Generate();
    }
}
```

Importar Bogus, User e Roles conforme os namespaces reais.

As expressões de geração de nome, e-mail e senha são representativas; o professor não altera essas regras nesta aula. Na fixture, o serviço de senha real transforma a senha de teste em hash antes da persistência.

## 21. Parâmetro opcional e argumento nomeado

```csharp
var teamMember = UserBuilder.Build();

var admin = UserBuilder.Build(role: Roles.ADMIN);
```

A primeira chamada omite o argumento e utiliza o valor padrão.

A segunda sobrescreve o padrão com o papel de administrador.

Em C#, valores padrão dos parâmetros opcionais precisam ser expressões permitidas em tempo de compilação. Roles.TEAM_MEMBER é uma constante no padrão estudado.

O argumento nomeado role: explicita a intenção, mesmo que seja possível chamar Build(Roles.ADMIN).

## 22. Compatibilidade da alteração

No cenário do curso, recompilar a solução com a nova assinatura permite que as chamadas diretas Build() continuem funcionando.

**Precisão:** isso não é garantia de compatibilidade binária. Um assembly já compilado contra o método sem parâmetros pode precisar ser recompilado. Além disso, conversões de method group para delegates sem argumentos podem exigir adaptação.

Por exemplo, uma atribuição Func<User> build = UserBuilder.Build pode deixar de corresponder à assinatura após a introdução do parâmetro opcional. Pode-se usar uma lambda: () => UserBuilder.Build().

Para o conjunto de chamadas diretas dentro dos projetos de teste, a solução apresentada reduz o esforço da alteração.

## 23. A preparação de um administrador na factory

O professor duplica o método de criação do membro do time, altera o nome e utiliza o novo argumento role.

```csharp
private User AddUserAdmin(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var user = UserBuilder.Build(role: Roles.ADMIN);

    user.Id = 2;

    var password = user.Password;

    user.Password = passwordEncryptor.Encrypt(password);

    dbContext.Users.Add(user);

    var token = accessTokenGenerator.Generate(user);

    User_Admin = new UserIdentityManager(
        user, password, token);

    return user;
}
```

A estrutura acompanha AddUserTeamMember da aula 201. A propriedade preenchida agora é User_Admin, não User_Team_Member.

A role precisa estar definida antes da emissão do JWT, para que o token contenha a autorização correspondente ao usuário.

## 24. O método do membro do time

Também é explicitado o ID 1 para o membro:

```csharp
private User AddUserTeamMember(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var user = UserBuilder.Build();

    user.Id = 1;

    var password = user.Password;

    user.Password = passwordEncryptor.Encrypt(password);

    dbContext.Users.Add(user);

    var token = accessTokenGenerator.Generate(user);

    User_Team_Member = new UserIdentityManager(
        user, password, token);

    return user;
}
```

Como o método Build tem role padrão de membro, não é necessário explicitar o argumento nesse método.

O código preserva o fluxo existente de armazenamento de credencial fictícia no manager e hash na entidade persistida.

## 25. Senhas e tokens: por que preservar o fluxo?

A factory precisa preparar:

- uma senha fictícia que possa ser usada pelos testes de login;
- um hash válido para o usuário no banco de testes;
- um token emitido pelo serviço configurado para o ambiente de testes.

O nome IPasswordEncryptor e o método Encrypt são os identificadores utilizados no projeto. BCrypt, entretanto, realiza hashing de senha, não criptografia reversível.

O hash deve ser produzido a partir da senha original, não a partir de um hash já armazenado por engano.

O token precisa conter a identificação e a role corretas, conforme o gerador JWT da solução, e ser aceito pela autenticação do host de testes.

Não se deve usar credenciais de produção nem conceder acesso administrativo a uma conta real somente para executar esses testes.

## 26. O problema do ID fixo em UserBuilder

O builder utiliza uma regra semelhante a:

```csharp
.RuleFor(user => user.Id, _ => 1)
```

Quando Build é chamado duas vezes, cada chamada produz uma entidade nova, mas ambas recebem ID 1.

```text
User A: Id = 1, Role = TEAM_MEMBER
User B: Id = 1, Role = ADMIN
```

Os objetos são distintos no C#, mas representam a mesma chave primária para o EF Core.

No mesmo DbContext, não é possível rastrear duas instâncias distintas do mesmo tipo de entidade com a mesma chave primária como se fossem linhas independentes.

A falha pode ocorrer já ao adicionar a segunda entidade ao contexto, e não necessariamente apenas durante SaveChanges.

## 27. IDs explícitos por cenário

A solução do professor é sobrescrever os IDs antes de adicionar os usuários ao contexto.

```csharp
teamMember.Id = 1;
admin.Id = 2;
```

Resultado esperado:

| Entidade | Id | Role |
|---|---:|---|
| User_Team_Member | 1 | TEAM_MEMBER |
| User_Admin | 2 | ADMIN |

Não basta utilizar roles distintas: a role não faz parte da chave primária no modelo estudado.

A mesma estratégia de IDs explícitos deverá ser aplicada às despesas.

## 28. Entendendo o papel do EF Core InMemory

A aula utiliza o provedor InMemory para o banco de testes.

Embora execute operações de armazenamento e mantenha estado no ambiente de teste, esse provedor não é equivalente a um SGBD relacional de produção.

Ele usa a infraestrutura de tracking e identidade do EF Core. Por isso, duas instâncias de User com a mesma chave podem ocasionar conflito de tracking.

**Precisão:** InMemory não reproduz necessariamente restrições relacionais, SQL, comportamento de transações, índices únicos e todas as regras do banco de produção.

Diferenciar:

| Situação | Significado |
|---|---|
| Dois objetos C# com o mesmo Id | É possível criar os objetos em memória |
| Rastrear duas instâncias da mesma entidade/chave no mesmo DbContext | Pode falhar por conflito de identidade |
| Inserir duas linhas com a mesma chave primária em um banco relacional | Viola a unicidade da chave |

A documentação oficial do EF Core esclarece a resolução de identidade e desaconselha depender de InMemory como substituto geral do banco real nos testes.

## 29. Por que uma despesa para cada usuário?

O administrador terá sua própria despesa; o membro do time também.

Isso permite preparar cenários com dados distintos:

```text
User_Team_Member (Id 1)
    └── Expense_Team_Member (Id 1, UserId 1)

User_Admin (Id 2)
    └── Expense_Admin (Id 2, UserId 2)
```

Id da despesa identifica a despesa. UserId identifica seu proprietário.

A possibilidade de gerar relatório como administrador não implica acesso às despesas de todos os usuários no contrato do CashFlow: o caso de uso ainda deve passar o usuário logado ao filtro mensal.

## 30. O problema do ID fixo em ExpenseBuilder

Na aula 199, Build(User user) prepara uma despesa com ID 1 por padrão:

```csharp
.RuleFor(expense => expense.Id, _ => 1)
.RuleFor(expense => expense.UserId, _ => user.Id)
```

Se for invocado para dois usuários diferentes, temos:

| Despesa | Id | UserId |
|---|---:|---:|
| Despesa do membro | 1 | 1 |
| Despesa do admin | 1 | 2 |

Mudar UserId não resolve o conflito de Id: continua havendo duas despesas com a mesma chave primária.

A menos que um modelo use uma chave composta que inclua UserId — não é o caso documentado no CashFlow — o identificador da despesa deve ser único dentro do conjunto de despesas.

## 31. Refatorando AddExpenses

O professor acrescenta um parâmetro expenseId e altera o método para retornar a entidade criada.

```csharp
private Expense AddExpenses(
    CashFlowDbContext dbContext,
    User user,
    long expenseId)
{
    var expense = ExpenseBuilder.Build(user);

    expense.Id = expenseId;

    dbContext.Expenses.Add(expense);

    return expense;
}
```

Antes, o método não devolvia a entidade e já atribuía o manager à propriedade Expense.

Como agora existem dois managers, o método deixa de decidir qual propriedade será preenchida. Essa decisão fica com StartDatabase.

O retorno de Expense é uma referência à entidade preparada, como estudado na aula 203; não é uma nova cópia da despesa.

## 32. Argumentos nomeados deixam explícita a intenção

```csharp
var teamExpense = AddExpenses(
    dbContext,
    userTeamMember,
    expenseId: 1);

var adminExpense = AddExpenses(
    dbContext,
    userAdmin,
    expenseId: 2);
```

O nome expenseId indica o significado do número.

Compare com AddExpenses(dbContext, userAdmin, 2): sem examinar a assinatura, poderia parecer que 2 é a quantidade de despesas, um ID de usuário ou outro parâmetro.

A escolha de nomes significativos reduz ambiguidades, especialmente quando o parâmetro recebe um valor literal.

## 33. Renomeando e adicionando ExpenseIdentityManager

A propriedade Expense passa a representar explicitamente a despesa do membro; outra propriedade representa a despesa do administrador.

```csharp
public ExpenseIdentityManager Expense_Team_Member
    { get; private set; } = default!;

public ExpenseIdentityManager Expense_Admin
    { get; private set; } = default!;
```

A grafia segue a convenção reconstruída dos nomes dos usuários. O nome exato escolhido na IDE não foi integralmente verbalizado.

Usar Rename do Visual Studio evita esquecer referências da propriedade antiga em outros testes.

Isso é especialmente relevante porque os testes GET, DELETE e PUT já acessavam factory.Expense.GetId().

## 34. Adaptando os consumidores existentes

Antes:

```csharp
_expenseId = factory.Expense.GetId();
```

Depois, para o teste do membro:

```csharp
_token = factory.User_Team_Member.GetToken();

_expenseId = factory.Expense_Team_Member.GetId();
```

Para os futuros cenários de administrador:

```csharp
var adminToken = factory.User_Admin.GetToken();

var adminExpenseId = factory.Expense_Admin.GetId();
```

O token e a despesa precisam pertencer ao perfil esperado pelo cenário.

Não é suficiente trocar apenas o ID da despesa e manter um token de outro proprietário. Isso pode transformar um teste de sucesso em um teste de recurso inacessível.

## 35. StartDatabase completo após a refatoração

O código representativo reúne os métodos descritos na aula:

```csharp
private void StartDatabase(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var userTeamMember = AddUserTeamMember(
        dbContext,
        passwordEncryptor,
        accessTokenGenerator);

    var userAdmin = AddUserAdmin(
        dbContext,
        passwordEncryptor,
        accessTokenGenerator);

    var expenseTeamMember = AddExpenses(
        dbContext,
        userTeamMember,
        expenseId: 1);

    Expense_Team_Member =
        new ExpenseIdentityManager(expenseTeamMember);

    var expenseAdmin = AddExpenses(
        dbContext,
        userAdmin,
        expenseId: 2);

    Expense_Admin =
        new ExpenseIdentityManager(expenseAdmin);

    dbContext.SaveChanges();
}
```

A ordem exata de preparação das duas contas e suas despesas pode variar. O importante é que as entidades tenham IDs definidos antes que as despesas utilizem os IDs dos proprietários e antes que sejam adicionadas ao contexto.

SaveChanges mantém o padrão da aula 201. Não foi apresentada uma nova configuração de DI nesta aula; estamos alterando a preparação executada pela factory existente.

## 36. Visão do estado final do seeding

```text
CustomWebApplicationFactory
    ├── User_Team_Member: UserIdentityManager
    │       ├── User.Id = 1
    │       ├── Role = TEAM_MEMBER
    │       └── Token do membro
    │
    ├── User_Admin: UserIdentityManager
    │       ├── User.Id = 2
    │       ├── Role = ADMIN
    │       └── Token do administrador
    │
    ├── Expense_Team_Member: ExpenseIdentityManager
    │       ├── Expense.Id = 1
    │       └── UserId = 1
    │
    └── Expense_Admin: ExpenseIdentityManager
            ├── Expense.Id = 2
            └── UserId = 2
```

Não há conflito pelo fato de User.Id e Expense.Id possuírem o mesmo valor numérico. São chaves de entidades e tabelas distintas.

O conflito ocorreria entre dois usuários de ID 1 ou duas despesas de ID 1 dentro dos respectivos conjuntos de entidades.

## 37. Complemento: outras formas de organizar o seeding

O professor escolhe a estratégia mais simples para o momento.

Uma alternativa seria centralizar a criação de usuários em um método reutilizável:

```csharp
private (User User, UserIdentityManager Manager) CreateUser(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator,
    long id,
    string role)
{
    var user = UserBuilder.Build(role);
    user.Id = id;

    var password = user.Password;
    user.Password = passwordEncryptor.Encrypt(password);

    dbContext.Users.Add(user);

    var token = accessTokenGenerator.Generate(user);

    return (
        user,
        new UserIdentityManager(user, password, token));
}
```

O chamador atribui Manager à propriedade correspondente.

Isso reduz duplicação entre AddUserAdmin e AddUserTeamMember, mas acrescenta outra abstração. Não é uma refatoração apresentada na gravação.

Outra possibilidade é configurar IDs no próprio builder ou depender de geração de chaves do banco conforme o mapeamento. Neste último caso, primeiro é necessário obter os IDs gerados, ou configurar corretamente os relacionamentos por navegação, antes de associar despesas e emitir dados que dependam desses IDs.

## 38. Complemento: preparar datas determinísticas para os relatórios

O ExpenseBuilder da aula 199 utiliza dados fictícios, incluindo uma data que pode variar.

Se um teste HTTP solicitar maio, mas a despesa do admin estiver em setembro, um relatório vazio poderá ser correto e ainda assim frustrar o cenário planejado de sucesso.

Uma estratégia explícita de dados de teste:

```csharp
var reportMonth = new DateOnly(2024, 5, 1);

var expense = ExpenseBuilder.Build(userAdmin);

expense.Id = 2;

expense.Date = new DateTime(
    reportMonth.Year,
    reportMonth.Month,
    15,
    12, 0, 0);

// Persistir expense no ambiente de teste.
```

O campo Date da entidade continua sendo DateTime.

O ExpenseIdentityManager também poderia disponibilizar uma data de referência da despesa, caso o projeto prefira determinar o mês a partir do seeding existente.

Nenhuma dessas mudanças foi executada nesta aula. São preparações possíveis para evitar testes que dependam do calendário ou de um valor aleatório.

## 39. Complemento: planejar cenários de autorização e propriedade

O novo seeding fornece dados para as verificações futuras:

| Cenário | Usuário | Mês | Expectativa |
|---|---|---|---|
| Relatório permitido | Admin | Com despesa própria | Resposta de arquivo conforme o contrato |
| Perfil insuficiente | Membro | Qualquer período válido | 403 |
| Sem autenticação | Nenhum token válido | Qualquer período válido | 401 |
| Sem despesas no período | Admin | Mês comprovadamente vazio | 204 conforme o contrato estudado |
| Isolamento de gastos | Admin | Mês com despesas dos dois usuários | Somente despesas próprias |

Para fortalecer o último cenário, ambas as despesas devem estar no mesmo mês e possuir valores ou títulos discriminantes. Se estiverem em meses diferentes, o teste não distingue o filtro por proprietário do filtro por data.

O status 401/403 depende das regras efetivas de autenticação e autorização. Com a configuração JWT do CashFlow, são as expectativas naturais para falta de autenticação e insuficiência de role, respectivamente.

São sugestões para a próxima aula, não testes já implementados ou aprovados.

## 40. Terceiro ponto: padronização do ReportController

Nas aulas anteriores, havia uma inconsistência:

| Endpoint | Origem de month |
|---|---|
| Excel | [FromHeader] DateOnly month |
| PDF | [FromQuery] DateOnly month |

Ambas as formas podiam funcionar no ASP.NET Core. A diferença estava no contrato exposto aos clientes.

O professor decide padronizar os dois endpoints com FromQuery porque month é um critério de negócio que seleciona o período de dados.

Não há mudança de verbo HTTP ou de caso de uso: o endpoint Excel continua GET.

## 41. Antes e depois do endpoint Excel

Antes:

```csharp
[HttpGet("excel")]
public async Task<IActionResult> GetExcel(
    [FromHeader] DateOnly month,
    [FromServices] IGenerateExpensesReportExcelUseCase useCase)
{
    // Geração e retorno do arquivo.
}
```

Depois:

```csharp
[HttpGet("excel")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status204NoContent)]
public async Task<IActionResult> GetExcel(
    [FromQuery] DateOnly month,
    [FromServices] IGenerateExpensesReportExcelUseCase useCase)
{
    var file = await useCase.Execute(month);

    if (file.Length > 0)
    {
        return File(
            file,
            MediaTypeNames.Application.Octet,
            "report.xlsx");
    }

    return NoContent();
}
```

A parte do retorno de arquivo foi reconstruída conforme a aula 122. A mudança efetivamente realizada nesta aula é FromHeader para FromQuery.

O tipo de mídia genérico Octet acima preserva o exemplo anterior. Como complemento de contrato, o media type específico XLSX é application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.

## 42. Como ambos os endpoints passam a ser chamados

Exemplos coerentes com a convenção de rotas das aulas 122 e 128:

```http
GET /api/report/excel?month=2024-05-01 HTTP/1.1
Authorization: Bearer <token-do-admin>
Accept-Language: pt-BR
```

```http
GET /api/report/pdf?month=2024-05-01 HTTP/1.1
Authorization: Bearer <token-do-admin>
Accept-Language: pt-BR
```

month agora pertence à query string da URL nos dois formatos.

O valor yyyy-MM-dd é escolhido para representar um DateOnly de forma inequívoca. A gravação não mostra o conteúdo textual da URL na transcrição, portanto esses exemplos não são uma captura literal das requisições.

O header Authorization continua sendo utilizado. A alteração não elimina os headers do contrato HTTP.

## 43. Model binding no ASP.NET Core

Model binding é o processo pelo qual o framework obtém valores da requisição e os associa aos parâmetros da action.

```csharp
[FromQuery] DateOnly month
```

Explicitamente solicita que month seja obtido dos parâmetros da query string e convertido para DateOnly, conforme o suporte de binding da versão do ASP.NET Core utilizada.

```csharp
[FromHeader] DateOnly month
```

Especificava que month deveria ser obtido de um cabeçalho da requisição.

FromServices, por sua vez, não obtém dados do cliente. Ele solicita a dependência ao contêiner de injeção de dependências.

A mudança de atributo altera a origem do valor, não a regra de filtragem que o caso de uso já executa.

## 44. Onde podemos enviar dados em uma requisição?

A explicação oral menciona body, query e headers. Também existe a própria rota.

| Origem | Exemplo | Uso comum | Atributo em controllers |
|---|---|---|---|
| Rota | /api/expenses/42 | Identificar recurso | FromRoute |
| Query string | ?month=2024-05-01 | Filtro, paginação, ordenação | FromQuery |
| Body | JSON com dados de uma despesa | Representação a criar/atualizar, comandos ou consultas complexas | FromBody |
| Headers | Authorization, Accept-Language | Credenciais, negociação, condições, controle de processamento | FromHeader |
| Dados de formulário | multipart/form-data | Campos e upload de arquivos | FromForm |

Cookies normalmente são transportados em cabeçalhos Cookie; não constituem uma quarta parte estrutural da mensagem distinta de rota/query, headers e conteúdo.

FromServices pertence ao mecanismo de DI e não é uma fonte de dados enviados pelo cliente.

**Termos:** query string é a parte de consulta da URL; query parameter é um parâmetro dentro dela. No exemplo ?month=2024-05-01&format=pdf, existem dois parâmetros.

## 45. Correção técnica: headers também podem alterar o resultado

O professor recomenda que dados que alteram o resultado sejam enviados no body ou na query string e os demais em headers.

Como orientação de organização de filtros de negócio, faz sentido colocar month na query string. Como regra geral de HTTP, entretanto, a afirmação é incompleta.

Headers podem influenciar fortemente a resposta:

| Header | Exemplo de influência |
|---|---|
| Authorization | Identifica as credenciais usadas; pode mudar dados acessíveis ou produzir 401/403 |
| Accept | Pode selecionar um formato diferente da resposta |
| Accept-Language | Pode influenciar o idioma da representação e das mensagens |
| If-None-Match | Pode levar a uma resposta 304 em uma requisição condicional |
| Range | Pode solicitar apenas uma parte de uma representação, quando suportado |

Alguns desses comportamentos já aparecem no próprio CashFlow, como autenticação, role e localização.

A melhor distinção não é se o dado altera ou não a resposta, mas qual é a função semântica dele no contrato HTTP e no domínio da aplicação.

## 46. Regra prática mais precisa para decidir

| Pergunta | Escolha usual |
|---|---|
| O dado identifica o recurso que está sendo acessado? | Rota |
| O dado restringe ou organiza uma consulta? | Query string |
| O dado descreve uma entidade, representação, ação ou consulta complexa? | Body, com método coerente |
| O dado pertence à autenticação, negociação, condições HTTP ou metadados do processamento? | Header |

Essas são convenções úteis, não limitações sintáticas absolutas.

Exemplo do CashFlow:

- id na rota identifica uma despesa;
- month na query seleciona o conjunto de despesas por período;
- request JSON no PUT descreve os novos valores;
- Authorization no header identifica a credencial;
- Accept-Language no header expressa a preferência de idioma.

A decisão também pode considerar APIs existentes, documentação, segurança, limites de tamanho e interoperabilidade.

## 47. GET possui body? Precisão sobre HTTP

O professor afirma que GET não aceita corpo.

A formulação mais precisa de acordo com o RFC 9110 é que conteúdo em uma requisição GET não tem semântica geral definida. Pode ser rejeitado e não é uma forma interoperável de expressar filtros.

O protocolo não estabelece uma impossibilidade absoluta de uma mensagem GET carregar conteúdo. O cliente não deve enviá-lo, salvo quando o servidor de origem tiver indicado suporte e finalidade específicos; intermediários continuam sendo uma preocupação.

Por isso, para a API estudada:

```http
GET /api/report/excel?month=2024-05-01
```

é uma escolha mais apropriada que enviar o mês em JSON no corpo de um GET.

Essa correção preserva a decisão do professor, mas evita transformar uma orientação de interoperabilidade numa proibição sintática inexistente.

## 48. Muitos filtros obrigam a substituir GET por PUT ou POST?

Não.

A quantidade de filtros, isoladamente, não determina o verbo HTTP.

```http
GET /api/expenses?month=2024-05-01&page=2&pageSize=20&orderBy=date
```

Essa requisição possui vários parâmetros e continua perfeitamente compatível com a semântica de uma consulta GET.

Quando a consulta se torna muito complexa, tem estruturas aninhadas ou ultrapassa limites práticos da URL, um endpoint POST de busca pode ser uma alternativa, por exemplo:

```http
POST /api/expenses/search
Content-Type: application/json

{
  "month": "2024-05-01",
  "paymentTypes": [0, 1],
  "minimumAmount": 100,
  "sort": "date"
}
```

É um contrato diferente. POST não possui, por padrão, as mesmas garantias HTTP de segurança semântica e idempotência de GET, ainda que a implementação dessa busca não modifique os dados.

PUT deve representar criação/substituição do estado de um recurso identificado pelo URI. Não é a alternativa apropriada para uma simples leitura apenas porque há muitos filtros.

Se o relatório passasse a criar um recurso persistente ou um trabalho assíncrono de exportação, POST poderia representar a criação desse recurso ou trabalho. Isso não foi necessário nesta aula.

## 49. Por que GET é adequado à geração atual de relatórios?

HTTP diferencia métodos seguros e idempotentes quanto à sua semântica.

GET destina-se à recuperação de uma representação do recurso. Gerar bytes de um PDF ou XLSX sob demanda não torna, por si só, a operação uma alteração de negócio.

Se a geração do relatório não implica uma mudança solicitada no estado dos dados, GET é coerente.

A operação pode consumir CPU, registrar logs ou gerar um stream temporário sem que isso necessariamente contradiga a semântica segura de GET.

O foco é o efeito pretendido pelo cliente, não a inexistência absoluta de qualquer efeito interno.

## 50. Query string, cache e segurança dos relatórios

Uma das vantagens de month na URL é que consultas para períodos diferentes possuem URIs diferentes.

```text
/api/report/pdf?month=2024-05-01
/api/report/pdf?month=2024-06-01
```

Entretanto, a mesma URL pode fornecer relatórios diferentes para usuários autenticados distintos ou conforme o idioma solicitado.

Cabeçalhos também influenciam seleção de representações e regras de cache. Vary pode sinalizar dimensões de negociação como Accept-Language, mas não substitui uma política de cache adequada para conteúdo autenticado privado.

**Complemento:** para relatórios financeiros individualizados, avaliar respostas com Cache-Control: private ou no-store conforme as necessidades de confidencialidade e reutilização. Não assumir que GET é automaticamente cacheável de forma compartilhável em qualquer situação.

Evite dados sensíveis, credenciais e tokens na query, porque URLs podem ser registradas, copiadas ou permanecer em históricos. Usar HTTPS e manter as credenciais no header Authorization conforme o contrato existente.

Nada disso exige colocar month no header em vez da query.

## 51. Complemento: ausência e formato inválido de month

Exemplos de cenários para revisar no contrato:

```text
?month=2024-05-01  -> data válida
?month=banana      -> conversão inválida
sem month          -> parâmetro ausente
```

Com ApiController, erros de model binding normalmente produzem 400 automaticamente se a validação automática estiver habilitada.

**Atenção:** uma query ausente não é sempre equivalente a uma conversão inválida. Um parâmetro DateOnly não anulável pode acabar com default(DateOnly) dependendo das regras efetivas de binding e validação.

Se o mês for obrigatório, definir explicitamente essa exigência e validar. Por exemplo, em um controller, considerar [BindRequired] ou um DateOnly? com validação de presença e período.

O projeto pode também rejeitar períodos não suportados antes da geração do relatório.

A aula não apresenta mudanças de validação de month; esses são cenários complementares.

## 52. Compatibilidade: o que muda para clientes da API?

A troca de FromHeader para FromQuery modifica o contrato público do endpoint Excel.

| Antes | Depois |
|---|---|
| GET /api/report/excel com header month | GET /api/report/excel?month=2024-05-01 |
| Swagger documenta parâmetro no header | Swagger deve documentar parâmetro na query |
| Cliente configura cabeçalho month | Cliente inclui parâmetro na URL |

Consumidores antigos que continuarem enviando somente o header month podem deixar de funcionar corretamente, seja por erro de validação, seja por comportamento de valor padrão, dependendo da configuração do binding.

Atualizar testes, clientes, documentação OpenAPI, coleções Postman e exemplos de chamada.

Se a API já estiver em uso externo e exigir compatibilidade, considerar uma transição versionada ou suporte temporário explicitamente definido. No contexto da aula, a padronização ainda está ocorrendo durante o desenvolvimento.

## 53. Complemento: montar a URL nos futuros testes

O helper DoGet criado na aula 199 já aceita requestUri, token e culture. Não precisa de novo helper só para receber uma data na query.

```csharp
var reportMonth = new DateOnly(2024, 5, 1);

var month = reportMonth.ToString(
    "yyyy-MM-dd",
    CultureInfo.InvariantCulture);

var uri = $"api/report/excel?month={month}";

using var response = await DoGet(
    requestUri: uri,
    token: factory.User_Admin.GetToken(),
    culture: "pt-BR");
```

Para o PDF, alterar o caminho para api/report/pdf.

Para parâmetros gerais com caracteres reservados, utilizar um construtor de query apropriado, por exemplo QueryHelpers.AddQueryString do ASP.NET Core quando disponível, em vez de concatenar valores arbitrários sem codificação.

O bloco acima exemplifica o uso futuro da infraestrutura, não é um teste executado na gravação.

## 54. Testes anteriores e impacto do novo seeding

Antes, o banco de cada classe de teste era preparado apenas com uma conta e uma despesa.

Depois, passa a ter duas contas e duas despesas.

Isso permite verificar mais casos, mas também exige revisar testes já existentes:

- GetAll deve devolver somente despesas do usuário autenticado, não todas as despesas inseridas.
- GET por ID, DELETE e PUT devem usar a despesa correspondente ao token.
- O login deve continuar utilizando a credencial configurada pelo manager correto.
- O caso de erro com ID 1000 deve continuar representando uma despesa ausente.
- A autorização dos relatórios deve respeitar a role do token.

Se o teste revelar dados de outro usuário após a inclusão do administrador, pode estar revelando um defeito real da implementação e não um defeito do seeding.

Preservar o isolamento de fixtures e não depender da sequência de execução dos métodos, conforme a aula 202.

## 55. Checklist da preparação

- [x] Ampliar ExpensesReadOnlyRepositoryBuilder com FilterByMonth.
- [x] Configurar o usuário esperado e It.IsAny<DateOnly>().
- [x] Tornar role um parâmetro opcional de UserBuilder.Build.
- [x] Preparar membro e administrador com IDs distintos.
- [x] Preparar uma despesa por usuário, com IDs distintos.
- [x] Refatorar AddExpenses para devolver Expense.
- [x] Criar managers separados para as despesas dos dois perfis.
- [x] Padronizar Excel e PDF com month na query string.
- [ ] Implementar os testes unitários dos relatórios.
- [ ] Implementar os testes de integração dos relatórios.
- [ ] Executar e confirmar a suíte após a preparação.

Os itens assinalados como concluídos correspondem às alterações demonstradas pelo professor. Os itens não assinalados não foram apresentados como concluídos nesta gravação.

## 56. Exercícios de revisão

1. O que It.IsAny<DateOnly>() significa no Setup do Moq?
2. Se o mock estiver configurado para qualquer data, ele realmente executará o filtro por mês? Por quê?
3. Como garantir, no teste unitário, que o caso de uso repassou o período correto?
4. O que return this permite fazer no builder?
5. Por que role foi acrescentada com valor padrão em UserBuilder.Build?
6. Por que dois usuários de ID 1 entram em conflito mesmo com roles diferentes?
7. Por que duas despesas de ID 1 entram em conflito mesmo sendo de usuários diferentes?
8. Por que é possível que User.Id e Expense.Id tenham o mesmo número?
9. Por que AddExpenses agora devolve uma entidade?
10. Qual a diferença entre role de administrador e propriedade de uma despesa?
11. Por que o token deve ser emitido depois que a role do usuário for definida?
12. Qual a principal diferença entre FromHeader e FromQuery?
13. Dê três exemplos de headers que podem alterar a resposta.
14. Muitos filtros obrigam a trocar GET por PUT? Explique.
15. Como preparar dados que detectem um defeito no isolamento do relatório entre usuários?
16. Por que yyyy-MM-dd é uma escolha adequada ao transportar DateOnly?

### Respostas comentadas

1. Aceita qualquer argumento do tipo DateOnly na correspondência da chamada configurada.
2. Não. A lista foi fornecida previamente ao mock; a implementação LINQ real não é executada.
3. Configurar a data específica, usar It.Is<DateOnly> com predicado ou verificar o argumento em Verify.
4. Encadear configurações na própria instância antes de executar Build.
5. Para permitir criar administradores sem alterar as chamadas diretas existentes que esperam membros do time.
6. A role não integra a chave primária da entidade. O EF Core identifica User pela chave e não pode rastrear duas instâncias diferentes da mesma chave como linhas independentes.
7. O ID da despesa é sua chave primária; UserId define o proprietário, não torna automaticamente a chave composta.
8. Porque User e Expense são tipos e conjuntos de entidades distintos, com seus próprios espaços de chave.
9. Para que StartDatabase possa atribuir um manager específico conforme o proprietário da despesa.
10. Role determina a permissão geral de gerar relatórios; propriedade determina quais dados podem ser incluídos no relatório.
11. Para que o token represente a role correta nas claims usadas pela autorização.
12. FromHeader lê um cabeçalho; FromQuery lê parâmetros da URL.
13. Authorization, Accept-Language e If-None-Match são exemplos.
14. Não. GET continua apropriado para consultas; POST pode ser uma alternativa para buscas complexas. PUT tem semântica de criação/substituição de estado de recurso.
15. Criar uma despesa para cada usuário no mesmo mês, com valores distintos, autenticar como admin e verificar que somente sua despesa aparece.
16. É um formato inequívoco de data de calendário; a implementação mensal pode extrair o ano e o mês.

## 57. Mapa mental e conclusão

```text
Preparação de testes de relatórios
├── Testes unitários
│   ├── ExpensesReadOnlyRepositoryBuilder
│   ├── FilterByMonth(User, List<Expense>)
│   ├── Setup(user, It.IsAny<DateOnly>())
│   ├── ReturnsAsync(expenses)
│   └── return this
├── Factory de integração
│   ├── UserBuilder.Build(role = TEAM_MEMBER)
│   ├── User_Team_Member -> Id 1
│   ├── User_Admin -> Id 2
│   ├── Senhas de teste e JWT por role
│   ├── Expense_Team_Member -> Id 1, UserId 1
│   ├── Expense_Admin -> Id 2, UserId 2
│   ├── AddExpenses recebe expenseId e retorna entidade
│   └── SaveChanges
├── Contrato HTTP
│   ├── Excel: FromHeader -> FromQuery
│   ├── PDF: FromQuery já existente
│   ├── GET /api/report/excel?month=...
│   ├── GET /api/report/pdf?month=...
│   └── Headers continuam com autenticação e negociação
└── Próxima etapa
    ├── Testes de casos de uso do PDF e Excel
    └── Testes de integração e autorização
```

A aula organiza a preparação dos testes em três frentes que possuem responsabilidades diferentes: simular a consulta mensal no teste unitário, garantir dados e credenciais coerentes no teste de integração e tornar previsível o contrato de entrada dos relatórios.

A mensagem mais importante é que a infraestrutura de teste deve ser intencional. Um matcher flexível facilita testar geração de documentos, mas não comprova o filtro. IDs fixos são úteis em cenários pequenos, mas precisam ser únicos quando entidades coexistem. E o local de um parâmetro HTTP deve ser escolhido pela sua semântica, não apenas pelo fato de alterar a resposta.

## Referências e continuidade

- [Aula 119 — DateOnly e FromHeader](119_Relatorio_Excel_DateOnly_DateTime_FromHeader_Filtros_HTTP_GET.md)
- [Aula 122 — Exportação XLSX e retorno de arquivo](122_Relatorio_Excel_Stream_MemoryStream_SaveAs_ToArray_Download_Swagger_Postman.md)
- [Aula 123 — FilterByMonth](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md)
- [Aula 128 — PDF e FromQuery](128_Relatorio_PDF_Parte_1_Endpoint_GET_FromQuery_UseCase_DI_Application_Pdf.md)
- [Aula 153 — User e Roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 175 — Setup e It.IsAny](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Aula 190 — Seeding, BCrypt e autenticação](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 195 — Roles e relatórios por proprietário](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md)
- [Aula 199 — ExpenseBuilder e seeding](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Aula 201 — UserIdentityManager e ExpenseIdentityManager](201_Refatoracao_CustomWebApplicationFactory_UserIdentityManager_ExpenseIdentityManager_PrivateSet_Default_NullForgiving.md)
- [Aula 203 — Atualização de despesas](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md)
- [Moq — Documentação de It.IsAny](https://documentation.help/Moq/3CF54A74.htm)
- [Microsoft Learn — Argumentos nomeados e opcionais](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments)
- [Microsoft Learn — Resolução de identidade no EF Core](https://learn.microsoft.com/pt-br/ef/core/change-tracking/identity-resolution)
- [Microsoft Learn — Estratégias de teste com EF Core](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy)
- [Microsoft Learn — Model binding no ASP.NET Core](https://learn.microsoft.com/aspnet/core/mvc/models/model-binding)
- [Microsoft Learn — Criação de APIs Web com ASP.NET Core](https://learn.microsoft.com/aspnet/core/web-api/)
- [RFC 9110 — Semântica dos métodos HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-9)
- [RFC 9110 — Negociação de conteúdo e Vary](https://www.rfc-editor.org/rfc/rfc9110.html#section-12)
