# Aula 196 — Testes unitários do RegisterExpenseUseCase: LoggedUserBuilder, Moq, caminho feliz e título vazio

> **Objetivo:** testar isoladamente o caso de uso de cadastro de despesas depois da introdução de ILoggedUser, reutilizar a infraestrutura de testes do projeto e construir mocks capazes de representar o usuário autenticado e as operações de persistência.
>
> **Pré-requisitos:** [Aula 77 — Bogus e builders](77_Integracao_do_Bogus_Builder_estatico_e_dados_aleatorios_nos_testes.md), [Aula 80 — Validação do título](80_Testes_de_erro_Validator_ContainSingle_Contain_e_ResourceErrorMessages.md), [Aula 174 — MapperBuilder e mocks](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md), [Aula 176 — Caminho feliz do cadastro de usuários](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md), [Aula 177 — ThrowAsync e Where](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md), [Aula 179 — UserBuilder](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md), [Aula 193 — Cadastro por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md) e [Aula 194 — Contratos de repositórios](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, 350 linhas, último marcador em 09min53s, lida integralmente. O professor apresenta o código previamente preparado dos testes de RegisterExpenseUseCase, explica os builders para o repositório de escrita e ILoggedUser, reutiliza os builders existentes e demonstra em debug a aprovação de dois testes: sucesso e título vazio.
>
> **Fidelidade:** os nomes fonéticos são normalizados para RegisterExpenseUseCaseTest, IExpensesWriteOnlyRepository, ILoggedUser, IMapper, CreateUseCase, ErrorOnValidationException e ResponseRegisterExpenseJson. A assinatura do construtor segue a ordem explicitada pelo professor: repositório, Unit of Work, mapper, usuário logado. A transcrição pronuncia o nome do request builder de forma aproximada; utiliza-se RequestRegisterExpenseJsonBuilder como nome representativo, podendo a solução conservar RequestRegisterExpenseBuilder ou outro nome após a refatoração do DTO da aula 116. A chave TITLE_REQUIRED segue a aula 80, não uma leitura literal do código nesta gravação. As assertions foram reconstruídas com o padrão da aula 177. Os exemplos adicionais de Verify, Callback, identidade e ausência de efeitos colaterais não foram implementados pelo professor. A aula confirma dois testes aprovados, não uma medição de cobertura nem uma execução da suíte completa. Nenhum código foi compilado ou executado independentemente.

## 1. Contexto: por que voltar aos testes unitários?

Nas aulas 193 a 195, a aplicação passou por alterações significativas nas regras de negócio de despesas.

O cadastro deixou de simplesmente mapear os dados recebidos e passou a associar a despesa à entidade User recuperada pelo serviço ILoggedUser.

A responsabilidade do caso de uso agora inclui:

1. Validar a requisição.
2. Identificar o usuário atual.
3. Criar a entidade Expense.
4. Atribuir o proprietário.
5. Preparar a inserção.
6. Confirmar a unidade de trabalho.
7. Construir a resposta.

O professor afirma que, até esse momento, o fluxo de despesas possuía testes unitários do validator, mas ainda precisava de testes dos casos de uso.

A intenção é completar gradualmente os testes unitários e de integração das funcionalidades.

## 2. Relembrando RegisterExpenseUseCase

A implementação estudada na aula 193 é representada por:

```csharp
public async Task<ResponseRegisterExpenseJson> Execute(
    RequestExpenseJson request)
{
    Validate(request);

    var loggedUser = await _loggedUser.Get();

    var expense = _mapper.Map<Expense>(request);

    expense.UserId = loggedUser.Id;

    await _repository.Add(expense);

    await _unitOfWork.Commit();

    return _mapper.Map<ResponseRegisterExpenseJson>(expense);
}
```

O fluxo não precisa receber o ID do proprietário no request. O proprietário é determinado pelo serviço que representa a identidade autenticada.

Para testar esse método diretamente, precisamos fornecer suas dependências pelo construtor.

O teste não depende do controller, do pipeline JWT Bearer nem de um servidor HTTP em execução.

## 3. Validator versus Use Case

O professor reaproveita o conhecimento obtido nos testes de RegisterUserUseCase.

| Unidade | O que verifica |
|---|---|
| ExpenseValidator | Regras de validação dos dados, como título obrigatório |
| RegisterExpenseUseCase | Coordenação da validação, identificação do usuário, mapeamento, persistência e retorno |
| Teste de integração HTTP | Comportamento das camadas em conjunto por meio da API |

Um teste do validator consegue verificar uma regra de título vazio sem criar repositórios.

O caso de uso, por outro lado, precisa receber as dependências necessárias à sua construção, mesmo que determinado cenário não chegue a utilizá-las.

A aula seleciona um cenário válido e um inválido para testar o fluxo principal e a propagação da falha de validação.

## 4. Estrutura do projeto de testes

O professor cria a organização de pastas:

```text
UseCases.Test/
    Expenses/
        Register/
            RegisterExpenseUseCaseTest.cs
```

O nome da classe segue o caso de uso, acrescentando o sufixo Test.

As utilidades reutilizáveis ficam em CommonTestUtilities:

```text
CommonTestUtilities/
    ...
    UserBuilder
    RequestRegisterExpenseJsonBuilder
    MapperBuilder
    UnitOfWorkBuilder
    ExpensesWriteOnlyRepositoryBuilder   (novo)
    LoggedUserBuilder                    (novo)
```

A árvore das utilidades acima é lógica; a transcrição não detalha todos os subdiretórios ou namespaces.

Essa organização evita duplicar a preparação de dados e dependências em cada classe de teste.

## 5. As quatro dependências do caso de uso

O professor começa pelo método que cria uma nova instância do caso de uso.

| Dependência | Responsabilidade na aplicação | Estratégia no teste |
|---|---|---|
| IExpensesWriteOnlyRepository | Operações de escrita de despesas | Mock |
| IUnitOfWork | Confirmação das alterações | Mock |
| IMapper | Mapeamento de objetos | Implementação real configurada pelo builder |
| ILoggedUser | Recuperar o usuário autenticado | Mock com retorno configurado |

É importante observar que não são todas as dependências que foram substituídas por mocks.

O MapperBuilder configura um AutoMapper real, conforme a aula 174.

Isso permite executar o mapeamento efetivo sem depender de infraestrutura externa de persistência ou autenticação.

## 6. Test doubles: por que utilizar mocks?

Um test double substitui uma dependência real para tornar o teste controlável.

No contexto da aula:

- Não queremos consultar um banco real para descobrir o usuário.
- Não queremos persistir despesas reais.
- Não queremos precisar de JWT ou de requisição HTTP para chamar Execute.
- Queremos testar a coordenação do caso de uso com entradas conhecidas.

O Moq permite criar objetos que implementam as interfaces exigidas pelo construtor.

**Complemento conceitual:** um objeto criado por Mock<T> pode atuar como stub, quando usado apenas para fornecer respostas, ou como mock no sentido de verificar interações. Nesta aula, o LoggedUser simulado atua principalmente como fornecedor de um retorno controlado. Não há verificação explícita de interações com Verify nos testes demonstrados.

## 7. ExpensesWriteOnlyRepositoryBuilder

O novo builder é simples:

```csharp
using Moq;
// Importar o namespace de IExpensesWriteOnlyRepository.

public class ExpensesWriteOnlyRepositoryBuilder
{
    public static IExpensesWriteOnlyRepository Build()
    {
        var mock = new Mock<IExpensesWriteOnlyRepository>();

        return mock.Object;
    }
}
```

O nome da classe segue a convenção dos builders anteriores.

Mock<IExpensesWriteOnlyRepository> é o objeto de configuração do Moq.

mock.Object é a implementação gerada da interface, que pode ser fornecida ao construtor do caso de uso.

A chamada Build retorna apenas o objeto que implementa a interface, não o wrapper Mock<T>.

## 8. Por que o repositório de escrita não exige Setup neste cenário?

Na aula 194, o contrato Delete deixou de devolver Task<bool> e passou a devolver Task. O método Add também representa uma operação de escrita sem resultado de negócio.

Uma interface de escrita possui métodos, mas esses métodos não precisam produzir uma entidade ou outro resultado de negócio para o fluxo testado.

O professor não configura comportamento adicional para Add ou Delete.

No comportamento Loose padrão do Moq utilizado pelo curso, chamadas não configuradas são aceitas e métodos assíncronos que retornam Task recebem o comportamento padrão aguardável das versões pertinentes do Moq.

Isso permite que:

```csharp
await _repository.Add(expense);
```

seja executado no teste sem realizar uma inserção real.

**Precisão:** dizer que a interface não possui métodos seria incorreto. Ela possui operações, mas o teste não depende de valores de negócio retornados por elas. A ausência de Setup também não significa que a chamada foi verificada.

Com MockBehavior.Strict, chamadas não configuradas podem provocar MockException. A aula mantém a estratégia Loose dos builders anteriores.

## 9. Reutilizando UnitOfWorkBuilder

A confirmação de persistência é simulada com o builder criado na aula 174.

Reconstrução:

```csharp
public class UnitOfWorkBuilder
{
    public static IUnitOfWork Build()
    {
        var mock = new Mock<IUnitOfWork>();

        return mock.Object;
    }
}
```

Quando o caso de uso chama:

```csharp
await _unitOfWork.Commit();
```

não ocorre um SaveChangesAsync em um banco real.

O objeto simulado permite executar o fluxo de negócio sem efeitos externos de persistência.

O teste de sucesso mostrado pelo professor não verifica explicitamente se Commit foi chamado.

## 10. Reutilizando MapperBuilder

O mapper já estava preparado para os testes do cadastro de usuários.

Em vez de criar outra configuração, o professor utiliza:

```csharp
var mapper = MapperBuilder.Build();
```

Esse builder devolve um IMapper configurado com os mapas da aplicação.

O caso de uso utiliza o mapper em dois momentos:

```csharp
var expense = _mapper.Map<Expense>(request);
```

e:

```csharp
return _mapper.Map<ResponseRegisterExpenseJson>(expense);
```

Por ser uma implementação real, erros relevantes na configuração dos mapas podem afetar o teste.

O uso de um colaborador real em um teste de caso de uso não transforma automaticamente esse teste em integração HTTP ou em teste de banco. A delimitação da unidade depende da estratégia adotada.

## 11. ILoggedUser: dependência que precisa de retorno

O contrato de usuário logado é:

```csharp
public interface ILoggedUser
{
    Task<User> Get();
}
```

Diferentemente das operações de escrita, esse método devolve um resultado que é necessário para o fluxo.

O caso de uso acessa:

```csharp
loggedUser.Id
```

Portanto, apenas criar um mock sem configurar a entidade retornada não expressa o cenário de usuário autenticado.

O professor determina que o builder sempre deve receber uma entidade User a ser retornada.

## 12. LoggedUserBuilder

Reconstrução da implementação narrada:

```csharp
using Moq;
// Importar os namespaces de User e ILoggedUser.

public class LoggedUserBuilder
{
    public static ILoggedUser Build(User user)
    {
        var mock = new Mock<ILoggedUser>();

        mock.Setup(loggedUser => loggedUser.Get())
            .ReturnsAsync(user);

        return mock.Object;
    }
}
```

O parâmetro user representa a identidade que o teste deseja utilizar.

Sempre que Get for chamado nesse mock, a entidade configurada será devolvida por uma operação aguardável.

Não é necessário gerar, ler ou validar um JWT nesse teste.

## 13. Setup, expressão lambda e ReturnsAsync

A expressão:

```csharp
mock.Setup(loggedUser => loggedUser.Get())
    .ReturnsAsync(user);
```

possui duas responsabilidades.

| Parte | Finalidade |
|---|---|
| Setup(...) | Identificar o membro da interface cujo comportamento será configurado |
| loggedUser => loggedUser.Get() | Descrever a chamada alvo |
| ReturnsAsync(user) | Configurar o resultado de uma operação assíncrona |

Setup não executa a regra de negócio real de LoggedUser.

Ele informa ao Moq como o objeto simulado deve responder quando o método for invocado.

ReturnsAsync(user) é apropriado porque Get retorna Task<User>.

Uma forma conceitualmente equivalente seria configurar um retorno Task.FromResult(user), dependendo da API utilizada.

O mock não está simulando o token em si: está substituindo toda a fronteira de identificação representada por ILoggedUser.

## 14. Por que Build recebe User obrigatoriamente?

O professor escolhe:

```csharp
LoggedUserBuilder.Build(user)
```

em vez de:

```csharp
LoggedUserBuilder.Build()
```

O retorno não é uma opção secundária para o cenário normal do caso de uso: é necessário fornecer a entidade autenticada.

A escolha obriga cada consumidor a informar qual usuário deseja simular.

Isso também mantém a geração dos dados separada da configuração do mock.

```text
UserBuilder.Build()
      |
      v
Entidade User
      |
      v
LoggedUserBuilder.Build(user)
      |
      v
ILoggedUser simulado
```

**Ressalva:** o parâmetro não anulável comunica a intenção do contrato para o compilador, mas não constitui uma validação automática em runtime. A aula não acrescenta tratamento específico para user nulo.

## 15. Diferença entre UserBuilder e LoggedUserBuilder

Os nomes são parecidos, mas representam responsabilidades diferentes.

| Builder | Resultado | Finalidade |
|---|---|---|
| UserBuilder | User | Construir uma entidade de teste |
| LoggedUserBuilder | ILoggedUser | Configurar um serviço simulado que retorna a entidade |

O primeiro gera dados.

O segundo prepara uma dependência.

Essa distinção é importante porque o caso de uso espera ILoggedUser em seu construtor, e não diretamente User.

## 16. CreateUseCase: centralizando a composição

O professor cria um método auxiliar que sempre devolve uma nova instância de RegisterExpenseUseCase.

```csharp
private RegisterExpenseUseCase CreateUseCase(User user)
{
    var repository =
        ExpensesWriteOnlyRepositoryBuilder.Build();

    var unitOfWork = UnitOfWorkBuilder.Build();

    var mapper = MapperBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    return new RegisterExpenseUseCase(
        repository,
        unitOfWork,
        mapper,
        loggedUser);
}
```

A ordem dos argumentos corresponde à sequência explicitamente narrada.

A transcrição não informa se CreateUseCase foi declarado static. O método de instância acima é representativo.

A construção manual ainda é uma forma de injeção de dependência: o objeto recebe seus colaboradores pelo construtor.

Não precisamos iniciar o contêiner da API para esse teste.

Cada chamada ao método prepara uma nova instância do caso de uso e novos mocks, evitando compartilhar inadvertidamente o estado dessas dependências entre os cenários.

## 17. Teste Success: preparando a identidade

O professor utiliza o UserBuilder criado anteriormente:

```csharp
var user = UserBuilder.Build();
```

Esse builder gera uma entidade fictícia.

Na execução demonstrada, o usuário recuperado possui Id igual a 1.

O nome da pessoa gerada varia em razão dos dados fictícios utilizados no teste.

O objetivo não é autenticar uma conta real, mas controlar qual entidade será fornecida pelo mock de ILoggedUser.

## 18. Reutilizando o request builder

A preparação da despesa utiliza o builder já criado para os testes do validator.

```csharp
var request = RequestRegisterExpenseJsonBuilder.Build();
```

O nome é uma normalização representativa da narração. As aulas antigas utilizavam RequestRegisterExpenseBuilder; o DTO de entrada foi posteriormente compartilhado com a atualização e renomeado para RequestExpenseJson. Conferir o nome real na solução.

O builder gera dados normalmente válidos para que o teste se concentre no comportamento do caso de uso.

Os valores não precisam ser definidos manualmente em cada teste.

**Complemento:** geração aleatória é útil para reduzir repetição, mas a validade dos dados gerados deve permanecer garantida pelas regras do projeto. Testes reproduzíveis podem utilizar uma semente ou dados explicitamente definidos quando apropriado.

## 19. Arrange, Act, Assert no caminho feliz

A estrutura segue o padrão AAA.

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();

    var request = RequestRegisterExpenseJsonBuilder.Build();

    var useCase = CreateUseCase(user);

    // Act
    var result = await useCase.Execute(request);

    // Assert
    result.Should().NotBeNull();

    result.Title.Should().Be(request.Title);
}
```

| Etapa | Responsabilidade |
|---|---|
| Arrange | Preparar usuário, request e dependências |
| Act | Executar o caso de uso |
| Assert | Verificar o resultado produzido |

Fact representa um caso de teste sem dados parametrizados.

O retorno Task permite que o framework de testes acompanhe a operação assíncrona.

## 20. ResponseRegisterExpenseJson e a assertion de título

A resposta do caso de uso contém o título da despesa cadastrada, conforme o contrato descrito pelo professor.

Representação simplificada:

```csharp
public class ResponseRegisterExpenseJson
{
    public string Title { get; set; } = string.Empty;
}
```

O inicializador de Title é meramente ilustrativo.

As duas verificações são:

```csharp
result.Should().NotBeNull();

result.Title.Should().Be(request.Title);
```

A primeira exige que haja uma resposta.

A segunda exige que o título retornado corresponda ao informado.

Be compara o valor esperado com o valor obtido, de acordo com a semântica da assertion para strings.

Esse teste não verifica diretamente a associação UserId porque ela não está presente no DTO de resposta.

## 21. O que ocorre durante o teste de sucesso?

O professor acompanha o fluxo com o debugger:

1. UserBuilder gera uma conta fictícia.
2. O request builder prepara uma despesa válida.
3. CreateUseCase constrói o objeto com as quatro dependências.
4. Execute valida o request.
5. O mock de ILoggedUser devolve a entidade configurada.
6. O AutoMapper cria uma entidade Expense.
7. UserId recebe o ID do usuário fictício (1 no exemplo observado).
8. O mock do repositório recebe Add.
9. O mock de Unit of Work recebe Commit.
10. O mapper produz a resposta.
11. As assertions verificam objeto não nulo e título correspondente.

A execução demonstrada termina com o teste aprovado.

As etapas internas foram observadas no debugger; elas não equivalem automaticamente a assertions independentes do teste.

## 22. Teste de erro: título vazio

Para testar o caminho inválido, o professor reaproveita a preparação:

```csharp
var user = UserBuilder.Build();

var request = RequestRegisterExpenseJsonBuilder.Build();

request.Title = string.Empty;
```

O propósito é gerar primeiro uma requisição válida e modificar apenas a propriedade cuja regra será testada.

Assim, o cenário espera que a única falha de validação corresponda ao título obrigatório.

O builder de ILoggedUser continua sendo configurado porque a instância do caso de uso precisa receber suas dependências pelo construtor, mesmo que a execução inválida termine antes de chamar Get.

## 23. Por que utilizar uma função Act no teste de exceção?

No caminho feliz, podemos aguardar Execute diretamente.

No caminho inválido, queremos que a biblioteca de assertions controle a execução e capture a exceção esperada.

```csharp
var act = async () => await useCase.Execute(request);
```

A lambda representa a operação a ser executada posteriormente.

Uma versão com tipo explicitado é:

```csharp
Func<Task> act = async () =>
{
    await useCase.Execute(request);
};
```

A primeira forma pode ter seu tipo natural inferido considerando o retorno do caso de uso e a versão de linguagem; a segunda deixa explícito que o teste não precisa do resultado.

Não executar a operação antes de chamar ThrowAsync, pois isso pode fazer a exceção escapar do mecanismo de assertion.

## 24. ThrowAsync e ErrorOnValidationException

O professor espera que o caso de uso rejeite o request inválido por meio da exceção de domínio já estudada.

```csharp
var result = await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

A exceção é esperada; portanto, sua ocorrência dentro da assertion representa o comportamento correto.

Se Execute concluir sem lançar a exceção esperada, a assertion falhará.

**Complemento:** ThrowAsync permite exceções derivadas compatíveis. Quando for necessário exigir precisamente um tipo, a biblioteca também possui ThrowExactlyAsync nas versões pertinentes. A aula utiliza ThrowAsync.

## 25. GetErrors e Where

Além do tipo de exceção, o teste verifica seu conteúdo:

```csharp
result.Where(ex =>
    ex.GetErrors().Count == 1 &&
    ex.GetErrors().Contains(
        ResourceErrorMessages.TITLE_REQUIRED));
```

GetErrors é um método da hierarquia de exceções do CashFlow, não um membro universal de System.Exception.

Where, nesse contexto, faz parte da API de assertions para exceções do FluentAssertions. Não corresponde ao operador LINQ utilizado para filtrar a lista de despesas.

A condição exige simultaneamente:

- Uma única mensagem de erro.
- A presença da mensagem esperada de título obrigatório.

O identificador TITLE_REQUIRED corresponde à convenção da aula 80; o texto literal e o nome efetivo da propriedade de recurso devem ser conferidos na solução.

O uso da mesma mensagem de recurso na implementação e no teste confirma a consistência do contrato, mas não valida independentemente a qualidade ou literalidade de todas as traduções.

## 26. Error_Title_Empty consolidado

```csharp
[Fact]
public async Task Error_Title_Empty()
{
    // Arrange
    var user = UserBuilder.Build();

    var request = RequestRegisterExpenseJsonBuilder.Build();

    request.Title = string.Empty;

    var useCase = CreateUseCase(user);

    // Act
    var act = async () => await useCase.Execute(request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.TITLE_REQUIRED));
}
```

O nome do método segue a convenção dos testes anteriores.

O professor executa o cenário em debug e relata sua aprovação.

A execução confirma a exceção esperada e a única mensagem de título obrigatório.

## 27. Por que o caso de erro não precisa duplicar todos os testes do validator?

O professor considera suficientes dois testes para esse caso de uso, pois já existe uma suíte de testes dedicada ao ExpenseValidator.

A lógica de validação do caso de uso inclui uma condição semelhante a:

```csharp
var result = validator.Validate(request);

if (!result.IsValid)
{
    // Construir a lista de mensagens.
    // Lançar ErrorOnValidationException.
}
```

O caminho feliz passa pela validação sem entrar no ramo de erro.

O título vazio exercita a rejeição da entrada.

Essa abordagem evita repetir indiscriminadamente no caso de uso cada cenário já validado em uma unidade mais específica.

**Precisão:** isso representa uma estratégia de cobertura escolhida pelo professor. Não demonstra que todos os riscos relevantes do caso de uso foram testados, nem que a cobertura de código é 100%.

## 28. Cobertura de caminhos versus cobertura de comportamento

| Verificação | Testes demonstrados |
|---|---|
| Requisição válida produz resposta | Sim |
| Título retornado corresponde ao request | Sim |
| Requisição inválida lança exceção de validação | Sim |
| Mensagem de título obrigatório | Sim |
| UserId correto enviado ao repositório | Observado no debugger, não verificado por assertion |
| Add chamado exatamente uma vez | Não verificado |
| Commit chamado exatamente uma vez | Não verificado |
| Nenhuma persistência quando o título é inválido | Não verificado por Verify |
| Falhas do repositório ou Commit | Não testadas |
| Persistência em banco real | Não testada |

A distinção é importante: uma linha executada não é necessariamente uma propriedade do comportamento protegida contra regressões.

Por exemplo, se a linha que atribui UserId for removida, o teste de título pode continuar passando, pois o mock de escrita não aplica uma foreign key e a resposta não contém UserId.

Isso motiva o complemento a seguir.

## 29. Complemento: verificando o proprietário da despesa

Uma assertion adicional pode verificar a interação com o repositório.

É necessário preservar o wrapper Mock<T>, pois o builder apresentado pelo professor retorna somente mock.Object.

Exemplo independente, mantendo as outras dependências dos builders:

```csharp
[Fact]
public async Task Success_Associates_Logged_User()
{
    var user = UserBuilder.Build();

    // ID não padrão para tornar a verificação discriminante.
    user.Id = 42;

    var request = RequestRegisterExpenseJsonBuilder.Build();

    var repository = new Mock<IExpensesWriteOnlyRepository>();
    var unitOfWork = new Mock<IUnitOfWork>();

    var useCase = new RegisterExpenseUseCase(
        repository.Object,
        unitOfWork.Object,
        MapperBuilder.Build(),
        LoggedUserBuilder.Build(user));

    await useCase.Execute(request);

    repository.Verify(repo => repo.Add(
        It.Is<Expense>(expense =>
            expense.UserId == user.Id &&
            expense.Title == request.Title)),
        Times.Once());

    unitOfWork.Verify(
        work => work.Commit(),
        Times.Once());
}
```

O exemplo pressupõe que User.Id seja atribuível, como nos builders estudados, e que as assinaturas reais correspondam aos contratos das aulas anteriores.

It.Is<Expense> permite avaliar o argumento fornecido à operação Add.

Times.Once exige exatamente uma chamada correspondente.

Esse teste protege mais diretamente a regra introduzida na aula 193.

O professor não escreveu essa verificação nesta gravação.

## 30. Complemento: Callback e captura de argumentos

Outra possibilidade é capturar a despesa enviada ao mock e verificá-la diretamente.

```csharp
Expense? capturedExpense = null;

repository
    .Setup(repo => repo.Add(It.IsAny<Expense>()))
    .Callback<Expense>(expense =>
        capturedExpense = expense)
    .Returns(Task.CompletedTask);
```

Depois de executar o caso de uso:

```csharp
capturedExpense.Should().NotBeNull();

capturedExpense!.UserId.Should().Be(user.Id);
```

O exemplo pressupõe que Add retorne Task, conforme o contrato estudado.

Callback executa uma ação de teste quando a chamada configurada ocorre.

É útil quando precisamos examinar várias propriedades do argumento enviado.

Não se deve confundir a captura de uma referência com uma cópia imutável do estado do objeto no instante da chamada. Se o código modificar a mesma entidade posteriormente, a referência capturada poderá refletir essas alterações.

Esse é um complemento, não código da aula.

## 31. Complemento: verificar ausência de efeitos no caminho inválido

O caso de uso deve rejeitar um título vazio antes de iniciar operações de escrita.

Exemplo adicional:

```csharp
var repository = new Mock<IExpensesWriteOnlyRepository>();
var unitOfWork = new Mock<IUnitOfWork>();

var loggedUser = new Mock<ILoggedUser>();
loggedUser.Setup(service => service.Get())
    .ReturnsAsync(user);

var useCase = new RegisterExpenseUseCase(
    repository.Object,
    unitOfWork.Object,
    MapperBuilder.Build(),
    loggedUser.Object);

request.Title = string.Empty;

Func<Task> act = async () =>
{
    await useCase.Execute(request);
};

await act.Should()
    .ThrowAsync<ErrorOnValidationException>();

repository.Verify(
    repo => repo.Add(It.IsAny<Expense>()),
    Times.Never());

unitOfWork.Verify(
    work => work.Commit(),
    Times.Never());

loggedUser.Verify(
    service => service.Get(),
    Times.Never());
```

O exemplo pressupõe user e request preparados pelo Arrange.

As duas primeiras verificações protegem contra efeitos de escrita indevidos.

A última protege especificamente a ordem adotada no curso, em que Validate ocorre antes de recuperar o usuário. Essa interação pode não ser requisito essencial em outra arquitetura; nesse caso, evitá-la reduziria o acoplamento do teste à implementação interna.

Não é necessário verificar todas as chamadas possíveis em todo teste. O critério deve ser o comportamento relevante para o contrato.

## 32. Teste unitário não comprova a autenticação real

Ao simular ILoggedUser, o teste não executa:

- IHttpContextAccessor.
- TokenOnRequest.
- ReadJwtToken.
- Validação de assinatura ou expiração.
- Consulta real do usuário no banco.
- Autorização do endpoint.

Essas responsabilidades pertencem a outros componentes ou testes.

A unidade de cadastro recebe a identidade já preparada como premissa.

Essa separação permite testar rapidamente a associação de uma despesa ao proprietário sem precisar reproduzir todo o pipeline HTTP.

## 33. Teste unitário não comprova persistência relacional

O repositório simulado não aplica constraints, não cria uma transação real e não executa SQL.

O mock de Unit of Work não confirma uma gravação no MySQL.

Portanto, a aprovação do teste Success não comprova, por si só, que a foreign key está correta em um ambiente relacional.

A aula 193 demonstrou a persistência manual no MySQL, mas isso é diferente de uma verificação automatizada.

Os testes de integração da próxima etapa podem exercitar mais camadas em conjunto.

A infraestrutura EF Core InMemory estudada anteriormente não reproduz integralmente restrições relacionais do MySQL. Testes com armazenamento relacional isolado podem complementar a estratégia.

## 34. Resultado observado e limites

| Cenário | Resultado relatado |
|---|---|
| Success | Aprovado |
| Error_Title_Empty | Aprovado |

O professor executa os dois cenários separadamente em debug e confirma o resultado verde de cada um.

Não foi apresentada uma métrica de cobertura, um relatório de mutações ou a quantidade total de testes executados na suíte.

Não foram demonstrados testes adicionais para valores inválidos ou datas inválidas no caso de uso, embora o professor deixe essa extensão a critério do aluno.

O próximo assunto anunciado é o teste de integração do fluxo de despesas.

## 35. Exercícios de revisão

1. Quais são as quatro dependências do RegisterExpenseUseCase?
2. Qual delas utiliza uma implementação real no teste?
3. Qual a diferença entre UserBuilder e LoggedUserBuilder?
4. Por que LoggedUserBuilder recebe uma entidade User no método Build?
5. O que retorna mock.Object?
6. Por que Setup é necessário para Get nesse cenário?
7. Qual é a finalidade de ReturnsAsync?
8. Por que o mock do repositório de escrita não precisa produzir um resultado de negócio?
9. Qual a finalidade de CreateUseCase?
10. Quais são as etapas Arrange, Act e Assert?
11. O que o teste Success verifica na resposta?
12. Por que o título vazio é atribuído depois de gerar o request?
13. Por que utilizar uma lambda no teste de exceção?
14. Qual exceção é esperada?
15. O que a condição com GetErrors verifica?
16. Qual a diferença entre Where do FluentAssertions e Where do LINQ?
17. Observar UserId no debugger equivale a criar uma assertion?
18. Como Verify e It.Is podem proteger a associação ao proprietário?
19. Como verificar que nenhuma gravação é iniciada quando a entrada é inválida?
20. Os dois testes aprovados comprovam cobertura total ou persistência em MySQL?

## 36. Mapa mental e conclusão

```text
RegisterExpenseUseCaseTest
  |
  +-- CreateUseCase(User)
  |     +-- ExpensesWriteOnlyRepositoryBuilder -> mock
  |     +-- UnitOfWorkBuilder -> mock
  |     +-- MapperBuilder -> AutoMapper real
  |     +-- LoggedUserBuilder -> mock
  |           +-- Setup(Get)
  |           +-- ReturnsAsync(user)
  |
  +-- Success
  |     +-- UserBuilder
  |     +-- Request builder
  |     +-- await Execute
  |     +-- NotBeNull
  |     +-- Title.Be(request.Title)
  |
  +-- Error_Title_Empty
  |     +-- request.Title = string.Empty
  |     +-- act assíncrono
  |     +-- ThrowAsync<ErrorOnValidationException>
  |     +-- GetErrors: único erro, TITLE_REQUIRED
  |
  +-- Resultados: dois testes aprovados
  |
  +-- Complementos
        +-- Verify do UserId
        +-- Verify do Commit
        +-- ausência de escrita no erro
        +-- testes de integração
```

A aula aplica ao cadastro de despesas a mesma metodologia utilizada anteriormente no cadastro de usuários.

A novidade central é simular ILoggedUser com uma entidade explicitamente informada, de modo que o caso de uso possa executar sua regra de propriedade sem depender de HTTP, JWT ou banco.

Os dois testes narrados confirmam o retorno do caminho feliz e o tratamento de uma entrada inválida. Verificações de interação e de propriedade são complementos úteis, pois o DTO de resposta não expõe UserId.

## Referências e continuidade

- [Aula 77 — Builder estático e Bogus](77_Integracao_do_Bogus_Builder_estatico_e_dados_aleatorios_nos_testes.md)
- [Aula 80 — Validação de título obrigatório](80_Testes_de_erro_Validator_ContainSingle_Contain_e_ResourceErrorMessages.md)
- [Aula 174 — MapperBuilder e Moq](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md)
- [Aula 175 — Setup e comportamento padrão](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Aula 177 — ThrowAsync e Where](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md)
- [Aula 179 — UserBuilder](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md)
- [Aula 193 — Cadastro por proprietário](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 194 — Contrato de escrita](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)
- [FluentAssertions — Exceptions](https://fluentassertions.com/exceptions/)
- [Microsoft Learn — Práticas recomendadas de testes unitários](https://learn.microsoft.com/pt-br/dotnet/core/testing/unit-testing-best-practices)

As referências servem de aprofundamento; as implementações narradas e os resultados observados estão delimitados pela transcrição.
