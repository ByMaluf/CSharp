# Aula 201 — Refatoração da CustomWebApplicationFactory: Identity Managers, encapsulamento, private set e default!

> **Objetivo:** reorganizar a preparação de dados dos testes de integração, agrupando informações de usuários e despesas em classes específicas, restringir a atribuição de propriedades públicas e compreender a diferença entre inicialização real e supressão de avisos de nulabilidade no C#.
>
> **Pré-requisitos:** [Aula 153 — Entidade User, roles, default e null-forgiving](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 190 — Seeding e credenciais de teste](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md), [Aula 195 — Roles e relatórios](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md), [Aula 197 — Geração de JWT pela factory](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md), [Aula 198 — CashFlowClassFixture](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md), [Aula 199 — AddUsers e AddExpenses](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md) e [Aula 200 — GetExpenseId e problema de crescimento da factory](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, conferida diretamente no arquivo, 458 linhas, última fala iniciada em 16min44s. O professor cria duas classes em Resources, reorganiza os getters de dados de teste, modifica propriedades para get público e private set, altera o fluxo de seeding, aplica default!, corrige quatro erros de compilação nos consumidores e relata 64 testes aprovados após a refatoração.
>
> **Fidelidade:** os nomes fonéticos UserIdentManager e ExpenseIdentManager são normalizados como UserIdentityManager e ExpenseIdentityManager; a grafia literal do código visual não pode ser confirmada. As propriedades são representadas por User_Team_Member, User_Admin e Expense, seguindo a referência oral a underscores e os nomes dos papéis. AddUserTeamMember, AddExpenses, GetId, os nomes de campos privados e a ordem dos parâmetros do seeding são reconstruídos com base na explicação. O método GetId substitui GetExpenseId ao final da aula. A criação de User_Admin está apenas preparada como propriedade: o administrador ainda não é instanciado. A transcrição mostra default! para silenciar avisos, mas isso não garante inicialização em runtime. Os exemplos de proteção adicional, clock, descarte, validação de argumentos e acesso antecipado são complementares, não alterações realizadas pelo professor. Nenhum código foi compilado independentemente.

## 1. Contexto: o problema identificado na aula 200

A CustomWebApplicationFactory é responsável pela configuração do host de teste, do provedor EF Core InMemory e do estado inicial necessário para as requisições HTTP.

Até a aula 200, ela também armazenava diretamente os dados de uma identidade e de uma despesa:

```csharp
private User _user = null!;
private string _password = null!;
private string _token = null!;
private Expense _expense = null!;
```

E expunha métodos separados:

```csharp
public string GetName() => _user.Name;
public string GetEmail() => _user.Email;
public string GetPassword() => _password;
public string GetToken() => _token;
public long GetExpenseId() => _expense.Id;
```

Essa organização é suficiente para um cenário pequeno. O problema surge quando a infraestrutura precisa preparar vários usuários, papéis e recursos.

## 2. Por que a existência de administradores motiva a refatoração?

Na aula 195, a geração de relatórios foi restringida à role administrativa.

```csharp
[Authorize(Roles = Roles.ADMIN)]
```

Os testes existentes utilizam uma identidade de membro do time. Para testar relatórios, será necessário preparar também uma identidade administrativa, com entidade User, senha fictícia e token apropriados.

Sem reorganização, a factory poderia passar a ter:

```text
_userTeamMember
_passwordTeamMember
_tokenTeamMember
_userAdmin
_passwordAdmin
_tokenAdmin

GetTeamMemberName()
GetTeamMemberEmail()
GetTeamMemberPassword()
GetTeamMemberToken()
GetAdminName()
GetAdminEmail()
GetAdminPassword()
GetAdminToken()
```

A lista é uma ilustração do problema de crescimento descrito pelo professor, não uma implementação intermediária completa.

O comportamento é essencialmente o mesmo para os dois usuários. O que varia são os dados e o papel da entidade.

## 3. A estratégia adotada: agrupar dados relacionados

Em vez de criar uma nova família de campos e getters para cada usuário, o professor introduz uma classe reutilizável que encapsula as informações de uma identidade de teste.

Uma segunda classe encapsula os dados relacionados a uma despesa.

```text
WebAPI.Test/
    Resources/
        UserIdentityManager.cs
        ExpenseIdentityManager.cs
```

Os nomes acima são a normalização adotada neste material.

Cada instância de UserIdentityManager contém os dados de uma conta específica. Assim, membro do time e administrador compartilham a implementação dos getters sem compartilhar necessariamente os mesmos dados.

## 4. Separação de responsabilidades

| Tipo | Responsabilidade após a mudança |
|---|---|
| CustomWebApplicationFactory | Configurar o host, resolver serviços e preparar entidades e referências de teste |
| UserIdentityManager | Encapsular uma identidade fictícia, sua senha original e seu JWT |
| ExpenseIdentityManager | Encapsular uma despesa preparada e disponibilizar seus dados necessários |
| CashFlowClassFixture | Reutilizar a comunicação HTTP |
| Classes de testes | Preparar requisições e verificar resultados |

Os managers não substituem ILoggedUser, IAccessTokenGenerator ou a autenticação do ASP.NET Core.

São utilidades exclusivas dos testes, que representam dados já preparados pela factory.

**Complemento conceitual:** a mudança aproxima dados e operações que pertencem ao mesmo contexto, favorecendo coesão e reduzindo a quantidade de detalhes expostos pela factory. Não é necessário atribuir a solução a um design pattern formal para compreender sua finalidade.

## 5. UserIdentityManager: implementação

Reconstrução da classe descrita na gravação:

```csharp
using CashFlow.Domain.Entities;

public class UserIdentityManager
{
    private readonly User _user;
    private readonly string _password;
    private readonly string _token;

    public UserIdentityManager(
        User user,
        string password,
        string token)
    {
        _user = user;
        _password = password;
        _token = token;
    }

    public string GetName() => _user.Name;

    public string GetEmail() => _user.Email;

    public string GetPassword() => _password;

    public string GetToken() => _token;
}
```

O construtor recebe as três informações que compõem o estado da identidade.

Os getters anteriormente presentes na factory passam a pertencer a essa classe.

O manager não autentica uma requisição, não consulta o banco e não gera um JWT por conta própria. Ele apenas mantém e disponibiliza os dados fornecidos.

## 6. Campos privados e construtor

A narração chama os membros privados de propriedades. Tecnicamente, as declarações reconstruídas são campos:

```csharp
private readonly User _user;
```

Um campo armazena diretamente um valor ou referência. Uma propriedade, por sua vez, oferece acesso por meio de accessors, como get e set.

O construtor estabelece os valores iniciais:

```csharp
_user = user;
_password = password;
_token = token;
```

Não é necessário criar um construtor diferente para o administrador. A classe pode receber entidades de papéis distintos.

O papel é determinado pelo User fornecido e pelas claims do token emitido, não pelo nome da propriedade que guarda o manager.

## 7. O que readonly garante?

Para os campos de instância desse exemplo, readonly permite atribuição na declaração ou em um construtor da classe que os declara.

Depois da construção, o código ordinário não pode substituir a referência armazenada em _user.

Entretanto, readonly não torna a entidade User imutável.

```csharp
private readonly User _user;

// Dentro de um método da classe:
// _user = anotherUser; // Não permitido.
// _user.Name = "Outro nome"; // Pode ser permitido pelo setter de User.
```

O campo protege a referência contra reatribuição, não cada propriedade do objeto referenciado.

As strings de senha e token são objetos imutáveis no .NET, mas readonly continua tendo a função de impedir a substituição desses campos fora dos contextos permitidos.

## 8. Gerenciadores distintos, implementação compartilhada

Imagine, como exemplo futuro:

```csharp
var member = new UserIdentityManager(
    memberUser, memberPassword, memberToken);

var admin = new UserIdentityManager(
    adminUser, adminPassword, adminToken);
```

Ambas as instâncias oferecem:

```csharp
member.GetEmail();
admin.GetEmail();
```

O código dos métodos é compartilhado pela definição do tipo, mas o estado de cada instância é próprio.

Isso é reutilização por instanciação e composição, não herança.

A gravação não cria a instância administrativa. O exemplo demonstra apenas a vantagem estrutural pretendida.

## 9. ExpenseIdentityManager: implementação

O professor aplica a mesma estratégia à despesa.

Reconstrução da versão inicial:

```csharp
using CashFlow.Domain.Entities;

public class ExpenseIdentityManager
{
    private readonly Expense _expense;

    public ExpenseIdentityManager(Expense expense)
    {
        _expense = expense;
    }

    public long GetExpenseId() => _expense.Id;
}
```

Ao final da gravação, GetExpenseId é renomeado para GetId:

```csharp
public long GetId() => _expense.Id;
```

Como o contexto do objeto já é uma despesa, o nome GetId é suficiente para indicar a informação desejada.

O manager armazena a referência à entidade preparada; não executa novamente uma consulta pelo identificador.

## 10. A nova estrutura pública da factory

O professor substitui os campos e getters dispersos por propriedades que representam os recursos disponíveis:

```csharp
public UserIdentityManager User_Team_Member { get; set; }

public UserIdentityManager User_Admin { get; set; }

public ExpenseIdentityManager Expense { get; set; }
```

A grafia das propriedades é representativa da narração.

Essa é a primeira versão da mudança. O professor identifica imediatamente que o setter público permite reatribuição por consumidores externos.

O administrador é declarado para uso futuro; ainda não existe um seeding administrativo.

## 11. Acesso aos dados antes e depois

| Informação | Antes | Depois |
|---|---|---|
| Nome | factory.GetName() | factory.User_Team_Member.GetName() |
| E-mail | factory.GetEmail() | factory.User_Team_Member.GetEmail() |
| Senha fictícia | factory.GetPassword() | factory.User_Team_Member.GetPassword() |
| Token | factory.GetToken() | factory.User_Team_Member.GetToken() |
| ID da despesa | factory.GetExpenseId() | factory.Expense.GetId() |

Agora o consumidor explicita qual identidade ou recurso pretende utilizar.

Para um administrador futuro, a chamada poderá usar User_Admin.GetToken(), sem duplicar o método GetToken na factory.

O acesso mais longo não é um problema em si: ele torna a origem dos dados mais explícita.

## 12. O problema de get e set públicos

Uma propriedade pública com ambos os accessors públicos pode ser lida e reatribuída por consumidores que têm acesso à instância.

Exemplo:

```csharp
factory.User_Admin = new UserIdentityManager(
    null!, null!, null!);
```

O professor demonstra uma atribuição semelhante com argumentos nulos para mostrar que a estrutura permite substituir o manager de fora da factory.

O uso de null! no exemplo acima serve apenas para ilustrar a operação e suprimir os avisos associados à passagem de null. A narração menciona null sem detalhar as anotações habilitadas.

O objetivo não é permitir um manager inválido, mas impedir que os testes alterem diretamente a referência que pertence à infraestrutura de preparação.

## 13. private set: restringindo a atribuição

A solução apresentada é:

```csharp
public UserIdentityManager User_Team_Member
{
    get;
    private set;
}
```

A declaração da propriedade é pública. O getter possui a acessibilidade da propriedade; o setter é mais restrito.

O mesmo é aplicado a User_Admin e Expense.

| Operação | Dentro da factory | Fora da factory |
|---|---|---|
| Ler a propriedade | Permitida | Permitida |
| Atribuir outra instância | Permitida | Não permitida pelo acesso ordinário |

O compilador rejeita a tentativa externa demonstrada pelo professor porque o acessor set é inacessível naquele contexto.

## 14. Propriedades automáticas

A sintaxe:

```csharp
public UserIdentityManager User_Team_Member
{
    get;
    private set;
}
```

é uma propriedade automaticamente implementada.

O compilador fornece um campo de armazenamento subjacente.

Uma versão conceitualmente equivalente para compreender os accessors seria:

```csharp
private UserIdentityManager _teamMember = null!;

public UserIdentityManager User_Team_Member
{
    get => _teamMember;
    private set => _teamMember = value;
}
```

O identificador implícito value representa o valor recebido pelo setter.

A aula usa propriedades automáticas, não essa implementação manual.

## 15. private set versus propriedade somente get

É importante distinguir leitura pública de imutabilidade.

| Declaração | Comportamento geral |
|---|---|
| get; set; | Leitura e atribuição conforme a acessibilidade pública da propriedade |
| get; private set; | Leitura pública, atribuição ordinária restrita à classe |
| get; | Propriedade automática sem setter, atribuível na declaração ou no construtor da classe que a declara |
| get; init; | Atribuição permitida nos contextos de inicialização definidos pela linguagem |

A propriedade com private set é somente leitura **para o consumidor externo comum**, mas continua alterável internamente.

Por isso, chamá-la de imutável ou absolutamente somente leitura seria impreciso.

A factory precisa atribuir suas referências durante StartDatabase, que ocorre depois da construção do objeto. Essa necessidade explica por que private set se encaixa melhor no desenho escolhido do que uma propriedade automática com apenas get.

## 16. Encapsulamento não é segurança de autenticação

O controle de acesso de membros do C# protege a organização e a utilização da API do objeto no código.

Ele não substitui:

- Validação do JWT.
- Autorização por role.
- Autorização por proprietário.
- Proteção de credenciais em produção.
- Verificação do ciclo de vida da fixture.

Um getter público que devolve um objeto mutável também pode permitir alterações nesse objeto se seus próprios membros forem acessíveis.

Nesta aula, os managers mantêm as entidades em campos privados e expõem apenas informações específicas.

## 17. Problema seguinte: como preencher os managers?

A estrutura antiga armazenava _user, _password e _token como campos da factory.

Depois de removê-los, o método AddUsers precisa ser modificado.

A entidade, a senha original e o JWT passam a ser variáveis locais utilizadas para construir o manager.

O seeding deixa de depender de campos independentes para representar cada etapa.

## 18. AddUserTeamMember: geração da conta e senha

O professor renomeia AddUsers para AddUserTeamMember, deixando sua intenção explícita.

Reconstrução do trecho de geração:

```csharp
var user = UserBuilder.Build();

var password = user.Password;

user.Password = passwordEncryptor.Encrypt(password);

dbContext.Users.Add(user);
```

A variável password preserva o valor original fictício antes de substituir user.Password pelo hash calculado pelo serviço real.

O nome Encrypt é mantido por fidelidade ao contrato IPasswordEncryptor. BCrypt, utilizado nas aulas anteriores, é um mecanismo de hashing de senhas, não criptografia reversível.

O professor mantém a lógica de preparação anterior, mas remove a necessidade de campos _user e _password na factory.

## 19. Movendo a emissão do JWT

Na aula 197, o token era gerado depois de StartDatabase:

```csharp
StartDatabase(dbContext, passwordEncryptor);

_token = tokenGenerator.Generate(_user);
```

Nesta aula, a emissão passa para o método que prepara o membro do time:

```csharp
var token = accessTokenGenerator.Generate(user);
```

Para isso, IAccessTokenGenerator precisa ser recebido como argumento do método auxiliar.

O manager é instanciado logo em seguida:

```csharp
User_Team_Member = new UserIdentityManager(
    user, password, token);
```

O token corresponde à mesma entidade fictícia que está sendo adicionada ao contexto.

## 20. Atenção à ordem: geração do token antes de SaveChanges

A reorganização altera a posição da emissão do JWT em relação à persistência final.

Na versão anterior, a geração ocorria depois de StartDatabase. Agora acontece dentro de AddUserTeamMember, antes do SaveChanges ao final de StartDatabase.

Isso é compatível com a estratégia anterior do UserBuilder, que já prepara o UserIdentifier em memória antes de persistir a conta. O token utiliza esse identificador e outras claims existentes, como nome e role.

Não se deve generalizar a estratégia para qualquer modelo: se a emissão dependesse de valores gerados exclusivamente pelo banco durante SaveChanges, a ordem teria de ser revista.

Também não se deve consumir o token no endpoint antes de concluir a preparação do usuário no armazenamento de teste.

A aula relata o sucesso da suíte após a mudança, mas não demonstra cenários de falha de persistência ou inicialização incompleta.

## 21. AddUserTeamMember consolidado

Reconstrução:

```csharp
private User AddUserTeamMember(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var user = UserBuilder.Build();

    var password = user.Password;

    user.Password = passwordEncryptor.Encrypt(password);

    dbContext.Users.Add(user);

    var token = accessTokenGenerator.Generate(user);

    User_Team_Member = new UserIdentityManager(
        user, password, token);

    return user;
}
```

Os nomes de parâmetros e sua ordem são representativos.

A operação possui duas saídas relevantes:

1. Publica o manager na propriedade da factory.
2. Retorna a entidade User que será utilizada para preparar a despesa.

O retorno User é necessário para evitar recuperar a entidade por meio do campo _user removido.

Não foi acrescentada uma atribuição explícita de role nesta aula. O membro do time continua sendo preparado conforme os defaults e builders existentes.

## 22. Por que retornar a entidade User?

O professor identifica que AddExpenses ainda dependia de _user:

```csharp
var expense = ExpenseBuilder.Build(_user);
```

Como o campo não existe mais, a dependência precisa ser disponibilizada de outra forma.

A solução é fazer AddUserTeamMember retornar a entidade e passá-la ao próximo método.

```csharp
var user = AddUserTeamMember(
    dbContext,
    passwordEncryptor,
    accessTokenGenerator);

AddExpenses(dbContext, user);
```

Isso torna a relação entre as duas etapas explícita.

Não é necessário criar um getter público que exponha a entidade User completa apenas para manter o seeding funcionando.

## 23. AddExpenses refatorado

```csharp
private void AddExpenses(
    CashFlowDbContext dbContext,
    User user)
{
    var expense = ExpenseBuilder.Build(user);

    dbContext.Expenses.Add(expense);

    Expense = new ExpenseIdentityManager(expense);
}
```

A despesa continua associada ao membro do time por meio do UserId preparado pelo builder.

A entidade local é adicionada ao contexto e encapsulada em ExpenseIdentityManager.

A propriedade Expense é distinta da entidade expense usada como variável local; a diferença de grafia ajuda a identificar os dois elementos.

O getter GetId permite que as classes de testes recuperem o ID sem depender da entidade completa.

## 24. StartDatabase consolidado

```csharp
private void StartDatabase(
    CashFlowDbContext dbContext,
    IPasswordEncryptor passwordEncryptor,
    IAccessTokenGenerator accessTokenGenerator)
{
    var user = AddUserTeamMember(
        dbContext,
        passwordEncryptor,
        accessTokenGenerator);

    AddExpenses(dbContext, user);

    dbContext.SaveChanges();
}
```

StartDatabase continua orquestrando o seeding.

A diferença é que agora coordena a passagem explícita da entidade User entre os métodos e encaminha o serviço de geração de tokens.

O SaveChanges continua ao final, preservando a preparação conjunta de usuário e despesa.

O administrador não é criado nessa rotina.

## 25. ConfigureWebHost e propagação de dependências

A factory já resolvia os serviços necessários:

```csharp
var dbContext = scope.ServiceProvider
    .GetRequiredService<CashFlowDbContext>();

var passwordEncryptor = scope.ServiceProvider
    .GetRequiredService<IPasswordEncryptor>();

var accessTokenGenerator = scope.ServiceProvider
    .GetRequiredService<IAccessTokenGenerator>();
```

A chamada passa a incluir a terceira dependência:

```csharp
StartDatabase(
    dbContext,
    passwordEncryptor,
    accessTokenGenerator);
```

O token é emitido em AddUserTeamMember, por isso não deve permanecer uma segunda emissão separada usando _user.

A transcrição descreve a movimentação da geração e o ajuste das assinaturas, não uma nova estratégia de configuração do provedor InMemory.

As ressalvas das aulas 190 e 197 sobre BuildServiceProvider, escopos, descarte e inicialização permanecem aplicáveis. Esta aula não demonstra uma correção desses aspectos.

## 26. O fluxo final da preparação

```text
ConfigureWebHost
    |
    +-- Resolve DbContext
    +-- Resolve IPasswordEncryptor
    +-- Resolve IAccessTokenGenerator
    |
    v
StartDatabase
    |
    +-- AddUserTeamMember
    |     +-- UserBuilder.Build()
    |     +-- preserva senha original fictícia
    |     +-- calcula hash
    |     +-- adiciona User
    |     +-- emite JWT
    |     +-- cria UserIdentityManager
    |     +-- retorna User
    |
    +-- AddExpenses(user)
    |     +-- ExpenseBuilder.Build(user)
    |     +-- adiciona Expense
    |     +-- cria ExpenseIdentityManager
    |
    +-- SaveChanges()
```

A factory prepara o estado; os managers organizam o acesso a ele.

## 27. Avisos de nulabilidade depois da refatoração

O professor observa avisos no Visual Studio para as propriedades públicas de tipo de referência não anulável.

Exemplo:

```csharp
public UserIdentityManager User_Team_Member
{
    get;
    private set;
}
```

O compilador não consegue comprovar que a propriedade recebeu um valor não nulo quando o construtor termina.

A atribuição ocorrerá posteriormente, no ciclo de inicialização do host.

Com Nullable Reference Types habilitado, esse tipo de situação normalmente produz CS8618.

Não se trata necessariamente de erro de compilação. Por padrão, é um aviso; configurações que tratam warnings como errors podem transformar a situação em falha de build.

## 28. O que significa default?

default é uma expressão que produz o valor padrão do tipo de destino.

```csharp
int count = default;          // 0
bool active = default;        // false
string? name = default;       // null
User? user = default;         // null
```

Para tipos de referência, como UserIdentityManager e ExpenseIdentityManager, o valor padrão é null.

Portanto:

```csharp
UserIdentityManager? manager = default;
```

não cria uma instância do manager.

É importante não confundir default com new. new UserIdentityManager(...) executaria um construtor e produziria uma nova instância.

## 29. O operador null-forgiving (!)

O operador ! pós-fixado, em contexto de nulabilidade de referências, altera a análise estática realizada pelo compilador.

```csharp
string? value = null;

string text = value!;
```

A atribuição pode deixar de produzir o aviso associado à nulabilidade, mas text ainda contém null em runtime.

O operador não cria uma string, não lança uma exceção automaticamente e não executa uma verificação de nulidade.

A Microsoft documenta que o null-forgiving não possui efeito em runtime. Sua função é informar ao compilador que a análise de nulabilidade pode assumir aquela expressão como não nula.

## 30. O significado exato de default!

A combinação usada pelo professor é:

```csharp
public UserIdentityManager User_Team_Member
{
    get;
    private set;
} = default!;
```

A avaliação pode ser compreendida em duas partes:

| Parte | Efeito |
|---|---|
| default | Produz null para esse tipo de referência |
| ! | Suprime os avisos de nulabilidade associados à expressão |

Nesse contexto, default! e null! atribuem o mesmo valor em runtime: null.

A diferença está na maneira de escrever a expressão. default também pode ser usado com tipos por valor ou parâmetros de tipo, enquanto null não é um valor válido para todo tipo.

A declaração não garante que a propriedade nunca ficará nula. Ela informa ao compilador uma premissa que o desenvolvedor deverá garantir por outros meios.

## 31. Diferenças entre default!, null! e outros operadores

| Sintaxe | Finalidade |
|---|---|
| default! | Obter o valor padrão e suprimir avisos de nulabilidade associados |
| null! | Produzir null e suprimir avisos associados |
| !condition | Negar uma expressão booleana |
| value?.Member | Acessar condicionalmente um membro, evitando acesso direto se value for null |
| value ?? fallback | Utilizar fallback quando value for null |
| value ?? throw ... | Exigir valor não nulo e lançar exceção caso contrário |

A posição do ! é relevante. O operador pós-fixado não é a negação lógica do operador prefixado.

Nenhuma dessas expressões deve ser tratada como sinônimo automático das demais.

## 32. Propriedades finais da factory na aula

```csharp
public UserIdentityManager User_Team_Member
{
    get;
    private set;
} = default!;

public UserIdentityManager User_Admin
{
    get;
    private set;
} = default!;

public ExpenseIdentityManager Expense
{
    get;
    private set;
} = default!;
```

Esse trecho reúne a configuração de accessors e os inicializadores narrados.

User_Team_Member e Expense recebem instâncias durante o seeding, no fluxo mostrado.

User_Admin, entretanto, está apenas declarado. Sua criação fica para outra aula.

Consequentemente, o estado real das três propriedades não é necessariamente igual.

## 33. Ressalva central: User_Admin permanece nulo

O professor afirma que a inicialização ocorrerá quando ConfigureWebHost e StartDatabase forem executados.

Essa premissa descreve os recursos efetivamente preparados, como o membro do time e a despesa.

Não vale ainda para User_Admin, porque a aula não implementa AddUserAdmin nem atribui uma instância à propriedade.

```csharp
// Antes da implementação do administrador:
var token = factory.User_Admin.GetToken();
```

Mesmo que o compilador não apresente aviso de nulabilidade, essa chamada pode lançar NullReferenceException.

Não confundir uma propriedade declarada como não anulável com uma garantia de que ela contém um objeto.

Esta é uma limitação da infraestrutura atual, não uma falha observada nos 64 testes executados, pois eles continuam utilizando o membro do time.

## 34. Complemento: alternativas para representar a ausência real

Enquanto o administrador não estiver preparado, uma alternativa coerente seria expressar a ausência no tipo:

```csharp
public UserIdentityManager? User_Admin
{
    get;
    private set;
}
```

O consumidor precisaria tratar a possibilidade de null.

Outra alternativa seria não expor a propriedade até a implementação do administrador.

Para recursos obrigatórios que são inicializados tardiamente, pode-se utilizar um campo anulável e um getter com erro explícito:

```csharp
private UserIdentityManager? _teamMember;

public UserIdentityManager User_Team_Member =>
    _teamMember ?? throw new InvalidOperationException(
        "A identidade de teste ainda não foi inicializada.");
```

Nesse desenho, a ausência não é escondida por um inicializador default!. O seeding passaria a atribuir _teamMember.

A exceção informa a violação do ciclo de inicialização de forma mais clara que uma NullReferenceException posterior.

Essas são alternativas didáticas, não a implementação do professor.

## 35. A ordem de inicialização continua importante

Nas classes derivadas de CashFlowClassFixture, o construtor base cria o cliente:

```csharp
public CashFlowClassFixture(
    CustomWebApplicationFactory factory)
{
    _httpClient = factory.CreateClient();
}
```

A classe derivada recupera os managers depois de base(factory):

```csharp
public GetExpenseByIdTest(
    CustomWebApplicationFactory factory)
    : base(factory)
{
    _token = factory.User_Team_Member.GetToken();

    _expenseId = factory.Expense.GetId();
}
```

No fluxo observado, CreateClient inicia o host de testes e permite executar a preparação dos recursos antes que sejam consumidos.

O contrato de inicialização continua dependendo desse ciclo.

Não se deve assumir que simplesmente instanciar a factory ou acessar qualquer propriedade acionará automaticamente StartDatabase.

## 36. Refatorando DoLoginTest

Antes:

```csharp
_email = factory.GetEmail();
_name = factory.GetName();
_password = factory.GetPassword();
```

Depois:

```csharp
_email = factory.User_Team_Member.GetEmail();
_name = factory.User_Team_Member.GetName();
_password = factory.User_Team_Member.GetPassword();
```

Reconstrução do construtor:

```csharp
public DoLoginTest(CustomWebApplicationFactory factory)
    : base(factory)
{
    _email = factory.User_Team_Member.GetEmail();
    _name = factory.User_Team_Member.GetName();
    _password = factory.User_Team_Member.GetPassword();
}
```

O teste continua usando as credenciais originais fictícias, sem precisar utilizar o token previamente emitido para verificar o endpoint de login.

Quando a identidade administrativa for criada, o mesmo tipo de manager poderá disponibilizar seus dados por outra propriedade.

Nenhum novo teste de login administrativo é executado nesta aula.

## 37. Refatorando os testes de despesas

Os consumidores que antes obtinham o token diretamente da factory passam a acessar o manager:

```csharp
_token = factory.User_Team_Member.GetToken();
```

Esse padrão aplica-se aos testes de cadastro, listagem e consulta por ID que utilizavam GetToken.

A consulta por ID também muda:

```csharp
// Antes
_expenseId = factory.GetExpenseId();

// Depois
_expenseId = factory.Expense.GetId();
```

As rotas, os helpers DoGet e DoPost, os status HTTP esperados e as assertions específicas não são alterados pela refatoração narrada.

## 38. Por que GetId é um nome suficiente?

Antes:

```csharp
factory.GetExpenseId();
```

Depois:

```csharp
factory.Expense.GetId();
```

O próprio objeto já comunica o contexto do identificador.

O professor renomeia GetExpenseId para GetId para evitar repetir informação presente no caminho de acesso.

Isso não significa que nomes curtos sejam sempre melhores. O nome deve ser interpretado em conjunto com o tipo, o contexto e o contrato da operação.

## 39. Erros de compilação durante a migração

Ao remover os getters antigos, os consumidores que ainda dependem deles deixam de compilar.

O professor executa Rebuild e identifica quatro erros nessa etapa.

Corrige as referências para usar User_Team_Member e Expense e renomeia GetExpenseId para GetId.

Uma nova compilação é relatada como bem-sucedida, com oito projetos/itens de build aprovados na narração. Não há log completo para estabelecer a quantidade exata de avisos ou outros detalhes da saída.

A fala menciona testes de unidade ao descrever as correções, mas os exemplos concretos que dependem de CustomWebApplicationFactory pertencem à infraestrutura de integração HTTP.

Não se deve inferir que os builders ou casos de uso unitários foram modificados.

## 40. Testes de regressão: 64 de 64

Depois da compilação, o professor executa a suíte completa no Test Explorer.

| Etapa | Resultado observado |
|---|---|
| Rebuild inicial durante a migração | Quatro erros relatados |
| Ajuste de consumidores | Realizado |
| Rebuild posterior | Sucesso relatado |
| Suíte completa | 64 testes aprovados |
| Testes administrativos novos | Não implementados |

A contagem final é a mesma registrada na aula 200.

Isso é coerente com o objetivo de reorganizar infraestrutura sem acrescentar novos cenários de teste.

A aprovação não mede cobertura de código nem demonstra que User_Admin já esteja inicializado.

## 41. Complemento: validação dos argumentos dos managers

Os construtores utilizam parâmetros não anuláveis:

```csharp
public UserIdentityManager(
    User user, string password, string token)
```

Esse contrato auxilia o compilador, mas não impede automaticamente que null seja passado em runtime.

Uma versão defensiva poderia utilizar:

```csharp
ArgumentNullException.ThrowIfNull(user);
ArgumentNullException.ThrowIfNull(password);
ArgumentNullException.ThrowIfNull(token);
```

Depois, atribuir os campos.

Conforme os requisitos de teste, também seria possível exigir que senha e token não estejam vazios.

Essas validações não foram implementadas pelo professor. A infraestrutura existente fornece dados fictícios controlados.

## 42. Complemento: identidade, dados e autorização não são equivalentes

Nomear uma propriedade User_Admin não torna a identidade administrativa.

Para os testes futuros de relatório, será necessário garantir ao menos:

- Entidade User com role administrativa.
- Identificador próprio.
- JWT emitido com a claim de role correta.
- Dados persistidos no armazenamento de teste.
- Despesas associadas ao usuário apropriado.
- Distinção entre testes de acesso permitido e de acesso negado.

A factory atual não realiza esse novo seeding.

Os managers fornecem uma estrutura para reutilizar o acesso aos dados, sem implementar novas permissões.

Também não se deve reutilizar o token do membro do time e esperar que a alteração do nome da propriedade produza autorização administrativa.

## 43. Complemento: múltiplas despesas e isolamento

ExpenseIdentityManager atualmente representa uma despesa.

No futuro, pode ser necessário manter recursos distintos, por exemplo:

```text
Expense_Team_Member
Expense_Admin
Expense_For_Deletion
```

Esses nomes são apenas possibilidades, não código futuro confirmado.

A utilização de múltiplos recursos exige verificar a unicidade das chaves, o vínculo com cada proprietário, o estado inicial do banco e possíveis alterações decorrentes de outros testes.

A refatoração não resolve automaticamente o compartilhamento de estado entre casos da mesma fixture.

Os campos readonly e os setters privados também não tornam o banco imutável.

## 44. Complemento: o que permanece inalterado

A aula não implementa:

- Novo provedor de banco de dados.
- Novo serviço de autenticação.
- Novo mecanismo de autorização.
- Administrador persistido.
- Testes de relatório.
- Renovação ou revogação de tokens.
- Novo helper HTTP.
- Isolamento automático por método de teste.

Ela reorganiza a infraestrutura existente e prepara sua evolução.

A distinção é importante para não confundir refatoração estrutural com entrega de funcionalidades novas.

## 45. Síntese da arquitetura antes e depois

```text
ANTES
CustomWebApplicationFactory
    _user
    _password
    _token
    _expense
    GetName()
    GetEmail()
    GetPassword()
    GetToken()
    GetExpenseId()

DEPOIS
CustomWebApplicationFactory
    User_Team_Member -> UserIdentityManager
        GetName()
        GetEmail()
        GetPassword()
        GetToken()

    User_Admin -> UserIdentityManager (ainda não inicializado)

    Expense -> ExpenseIdentityManager
        GetId()
```

O código dos getters fica centralizado por tipo de recurso.

A factory deixa de expor cada informação como operação independente e passa a expor contextos de dados relacionados.

## 46. Exercícios de revisão

1. Por que a estrutura original da factory dificultava a evolução dos testes?
2. Qual a finalidade de UserIdentityManager?
3. Qual a finalidade de ExpenseIdentityManager?
4. Qual a diferença entre campo e propriedade?
5. O que readonly impede em um campo de referência?
6. readonly torna uma entidade User imutável?
7. Por que utilizar duas instâncias do mesmo tipo de manager?
8. Qual o problema de get e set públicos na factory?
9. O que private set restringe?
10. Uma propriedade com private set é imutável?
11. Por que não utilizar somente get no desenho escolhido?
12. Qual a diferença entre a senha original fictícia e o hash armazenado?
13. Por que o gerador de JWT passa a ser recebido em AddUserTeamMember?
14. Em que momento o token é emitido após a refatoração?
15. Por que AddUserTeamMember retorna User?
16. Como AddExpenses recebe a entidade necessária?
17. Qual é a função de SaveChanges ao final de StartDatabase?
18. O que default produz para um tipo de referência?
19. Qual o efeito de ! em default!?
20. default! cria uma instância?
21. Qual a diferença entre o operador pós-fixado null-forgiving e a negação lógica?
22. Qual propriedade permanece nula na implementação atual?
23. Por que CreateClient precisa ocorrer antes de recuperar os dados preparados?
24. Qual a nova chamada para obter o ID da despesa?
25. Por que o professor renomeia GetExpenseId para GetId?
26. Quantos erros de compilação foram relatados na migração?
27. Quantos testes passaram ao final?
28. A aula implementou testes de relatório administrativo?
29. Como representar uma propriedade cuja inicialização ainda não está garantida?
30. Por que uma propriedade chamada User_Admin não concede privilégios automaticamente?

## 47. Mapa mental e conclusão

```text
Refatoração da factory
  |
  +-- Problema
  |     +-- campos e getters multiplicados
  |     +-- futura identidade administrativa
  |
  +-- Resources
  |     +-- UserIdentityManager
  |     |     +-- User + senha original + JWT
  |     |     +-- campos private readonly
  |     |     +-- getters reutilizáveis
  |     +-- ExpenseIdentityManager
  |           +-- Expense
  |           +-- GetId()
  |
  +-- Factory
  |     +-- User_Team_Member
  |     +-- User_Admin (pendente)
  |     +-- Expense
  |     +-- get; private set;
  |     +-- default! (supressão estática, não inicialização)
  |
  +-- Seeding
  |     +-- AddUserTeamMember -> retorna User
  |     +-- gera hash e JWT
  |     +-- AddExpenses(user)
  |     +-- SaveChanges()
  |
  +-- Consumidores
  |     +-- factory.User_Team_Member.GetToken()
  |     +-- factory.Expense.GetId()
  |
  +-- Regressão
        +-- quatro erros de compilação corrigidos
        +-- 64 testes aprovados
```

A principal evolução da aula é agrupar os dados e as operações que pertencem a cada identidade ou recurso, evitando que a factory acumule getters específicos para cada cenário.

O conceito de linguagem mais relevante é a combinação de acessibilidade diferenciada de propriedades e análise estática de nulabilidade.

private set restringe reatribuições externas, mas não garante imutabilidade. default! suprime avisos, mas não cria objetos nem garante que serão inicializados. A propriedade administrativa ilustra concretamente essa diferença, pois ainda não recebe uma instância.

O professor confirma a aprovação dos 64 testes existentes e deixa a preparação administrativa para uma etapa posterior.

## Referências e continuidade

- [Aula 153 — User, roles e null-forgiving](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 190 — Seeding e credenciais de teste](190_Testes_de_Integracao_Login_Seeding_StartDatabase_DI_Scope_BCrypt_GetEmail_GetName_GetPassword_HTTP401.md)
- [Aula 195 — Autorização administrativa](195_Relatorios_PDF_Excel_Authorize_Roles_ClaimTypes_Role_HTTP403_FilterByMonth_Decimal_F2.md)
- [Aula 197 — Emissão de JWT na factory](197_Testes_de_Integracao_RegisterExpenseTest_JWT_IAccessTokenGenerator_GetToken_AuthenticationHeaderValue_Bearer_HTTP401_201_400.md)
- [Aula 198 — Classe base e encapsulamento HTTP](198_Refatoracao_Testes_Integracao_CashFlowClassFixture_Heranca_Base_Protected_DoPost_Object_Parametros_Nomeados_Opcionais.md)
- [Aula 199 — Preparação de despesas](199_Testes_GetAll_Expenses_ExpenseBuilder_Collection_UInt_PosIncremento_OnlyContain_DoGet_Seeding.md)
- [Aula 200 — Problema de crescimento da factory](200_Testes_GetExpenseById_Nullable_Moq_NotFoundException_Cast_Enums_GetExpenseId_DateTime_Enum_IsDefined.md)
- [Microsoft Learn — Properties](https://learn.microsoft.com/en-us/dotnet/csharp/properties)
- [Microsoft Learn — readonly](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/readonly)
- [Microsoft Learn — Default value expressions](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/default)
- [Microsoft Learn — Default values of built-in types](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/default-values)
- [Microsoft Learn — Null-forgiving operator](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/null-forgiving)
- [Microsoft Learn — Avisos de tipos de referência anuláveis](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/compiler-messages/nullable-warnings)
- [Microsoft Learn — Nullable reference types](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/nullable-reference-types)

As referências oficiais fundamentam as distinções técnicas de propriedades, valores padrão e nulabilidade. As implementações e resultados atribuídos ao professor estão delimitados pela transcrição.
