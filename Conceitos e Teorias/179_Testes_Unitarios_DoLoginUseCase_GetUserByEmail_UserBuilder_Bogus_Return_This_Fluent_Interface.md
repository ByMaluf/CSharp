# Aula 179 — Testes unitários de login: GetUserByEmail, UserBuilder, return this e chamadas encadeadas

> **Objetivo:** planejar os três cenários principais de teste do DoLoginUseCase, reutilizar os mocks desenvolvidos no cadastro, configurar a recuperação seletiva de uma entidade User e compreender como métodos que retornam a própria instância permitem construir uma interface fluente.
>
> **Pré-requisitos:** [Aula 166 — Login, BCrypt.Verify e InvalidLoginException](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md), [Aula 167 — Consulta de usuário para login](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md), [Aula 175 — Setup e Returns](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md), [Aula 176 — Builder de instância](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md) e [Aula 178 — Mocks com argumentos específicos](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md).
>
> **Fonte:** transcrição de aproximadamente 17min39s até o início da última fala, 452 linhas na fonte indexada, conferida no TXT enviado. O professor mapeia os cenários de login, apresenta RequestLoginJsonBuilder, amplia UserReadOnlyRepositoryBuilder com GetUserByEmail, transforma esse método em uma configuração encadeável com return this, apresenta UserBuilder baseado em Bogus e acrescenta a comparação do nome ao teste Success.
>
> **Fidelidade:** os fragmentos são reconstruídos conforme a narração e as convenções dos resumos anteriores. Os nomes de testes de erro, namespaces, ordem dos argumentos do construtor e detalhes exatos dos geradores Bogus são ilustrativos. A ordem do construtor segue a reconstrução da aula 166. A aula não demonstra a aprovação dos testes de login: o retorno de Verify ainda não foi configurado e existem chamadas de CreateUseCase a adaptar. O alinhamento entre request.Email e user.Email é uma condição necessária decorrente do Setup seletivo; a narração não confirma que essa atribuição já foi realizada. Correções e antecipações aparecem identificadas como complementos. Nenhum fragmento foi compilado independentemente.

## 1. Dos testes de cadastro aos testes de login

Na aula 178, foram concluídos os três cenários principais de teste do RegisterUserUseCase:

- Cadastro bem-sucedido.
- Nome vazio.
- E-mail já registrado.

O curso passa a testar outra operação de negócio: autenticar um usuário existente.

Cadastro e login utilizam alguns contratos em comum, mas possuem responsabilidades diferentes.

| Aspecto | RegisterUserUseCase | DoLoginUseCase |
|---|---|---|
| Entrada | Nome, e-mail e senha | E-mail e senha |
| Consulta | Verificar se o e-mail já existe | Recuperar usuário pelo e-mail |
| Senha | Gerar hash para armazenamento | Verificar senha contra o hash existente |
| Persistência | Adicionar usuário e confirmar alterações | Não há escrita na implementação atual |
| Identidade | Criar identificador do usuário | Utilizar identificador já existente |
| Resposta | Nome e token | Nome e token |

Os utilitários de teste são compartilhados. Assim, não é necessário criar novos mocks de todos os serviços somente porque a unidade testada mudou.

O professor também recorda que a implementação atual do login não possui um validador específico para RequestLoginJson. Caso outro projeto utilize um validador de login, deverá escrever testes para suas regras.

## 2. Relembrando a regra de negócio do DoLoginUseCase

A implementação estudada nas aulas 166 e 167 consulta o repositório, verifica a senha e retorna uma resposta com nome e token.

Reconstrução conceitual baseada nos materiais anteriores:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestLoginJson request)
{
    var user = await _userReadOnlyRepository
        .GetUserByEmail(request.Email);

    if (user is null)
        throw new InvalidLoginException();

    var passwordMatch = _passwordEncryptor.Verify(
        request.Password,
        user.Password);

    if (!passwordMatch)
        throw new InvalidLoginException();

    return new ResponseRegisteredUserJson
    {
        Name = user.Name,
        Token = _tokenGenerator.Generate(user)
    };
}
```

A regra de negócio possui duas condições que interrompem a execução normal:

1. O repositório não encontra o usuário.
2. O usuário existe, mas a senha não corresponde à credencial armazenada.

As duas condições lançam InvalidLoginException.

A aula atual não altera essa lógica de produção. O trabalho ocorre nos projetos de teste e nos utilitários compartilhados.

## 3. Mapeando os três cenários de teste

Antes de escrever o código, o professor analisa as decisões do método Execute e identifica os cenários necessários.

| Cenário | GetUserByEmail | Verify | Resultado esperado |
|---|---|---|---|
| Sucesso | Entidade User | true | Resposta com nome e token |
| Usuário não encontrado | null | Não deve ser necessário | InvalidLoginException |
| Senha incorreta | Entidade User | false | InvalidLoginException |

```text
Execute(request)
       |
       v
GetUserByEmail(request.Email)
       |
       +-- null -> InvalidLoginException
       |
       +-- User encontrado
               |
               v
           Verify(senha, hash)
               |
               +-- false -> InvalidLoginException
               |
               +-- true
                      |
                      v
                Generate(user)
                      |
                      v
                Resposta de login
```

A diferença entre os dois testes de erro está na condição que provoca a exceção, mesmo que ambos esperem a mesma classe de exceção.

No cenário de usuário ausente, não é necessário chegar à comparação de senhas. No cenário de senha incorreta, o repositório precisa retornar uma entidade para que a execução alcance a segunda condição.

**Limite:** a seleção desses três cenários é uma estratégia de cobertura dos caminhos principais. A gravação não apresenta relatório de cobertura, nem conclui a execução dos testes.

## 4. Organização do projeto de testes

O professor mantém a convenção adotada no cadastro: a estrutura do projeto de testes espelha a organização dos casos de uso na Application.

Estrutura lógica:

```text
CashFlow.Application/
  UseCases/
    Login/
      DoLogin/
        DoLoginUseCase.cs

UseCases.Test/
  Login/
    DoLogin/
      DoLoginUseCaseTest.cs

CommonTestUtilities/
  Repositories/
    UserReadOnlyRepositoryBuilder.cs
  ... utilitários de requests, entidades, tokens e senhas
```

O nome da classe de teste é formado pelo nome da unidade testada, seguido de Test.

Essa organização facilita localizar os testes correspondentes a cada funcionalidade. Não é uma exigência do xUnit, mas uma convenção do projeto.

O professor informa que já preparou três métodos de teste e o helper CreateUseCase antes de iniciar a gravação. O desenvolvimento mostrado concentra-se inicialmente na preparação do caminho feliz.

## 5. Reutilização das dependências do cadastro

O caso de uso de login possui três dependências relevantes:

| Dependência | Finalidade no login | Estratégia nesta aula |
|---|---|---|
| IUserReadOnlyRepository | Recuperar usuário por e-mail | Reutilizar e ampliar o mock existente |
| IPasswordEncryptor | Verificar a senha | Reutilizar o mock; Verify ainda precisa de configuração |
| IAccessTokenGenerator | Gerar o token de resposta | Reutilizar o mock existente |

Diferentemente do cadastro, não é necessário preparar IMapper, IUserWriteOnlyRepository e IUnitOfWork nessa implementação de login.

O objeto DoLoginUseCase permanece real. Os serviços fornecidos a seu construtor são doubles de teste.

```text
DoLoginUseCaseTest
       |
       v
DoLoginUseCase (real)
       |
       +-- IUserReadOnlyRepository (mock)
       +-- IPasswordEncryptor (mock)
       +-- IAccessTokenGenerator (mock)
```

O professor havia configurado PasswordEncryptorBuilder para retornar um hash fictício por meio de Encrypt. Porém, o login usa Verify.

Configurar um método de uma interface não configura automaticamente os demais métodos dessa interface.

Esse é um ponto essencial para compreender por que o cenário de sucesso ainda não está pronto.

## 6. RequestLoginJsonBuilder: gerando os dados de entrada

RequestLoginJson possui duas propriedades: Email e Password.

O professor cria um builder que utiliza Bogus para preencher ambas com valores fictícios.

Reconstrução ilustrativa:

```csharp
using Bogus;
// Importar o namespace de RequestLoginJson.

public class RequestLoginJsonBuilder
{
    public static RequestLoginJson Build()
    {
        return new Faker<RequestLoginJson>()
            .RuleFor(request => request.Email,
                faker => faker.Internet.Email())
            .RuleFor(request => request.Password,
                faker => faker.Internet.Password())
            .Generate();
    }
}
```

Os nomes dos geradores e a utilização explícita de Generate são exemplos coerentes com a biblioteca. A narração não revela todos os detalhes da implementação já preparada pelo professor.

A ideia é reutilizar o padrão das aulas anteriores:

- Faker<T> define o tipo de objeto a gerar.
- RuleFor indica a propriedade e a forma de preencher seu valor.
- Generate produz uma instância com os dados configurados.

O teste pode então solicitar uma nova entrada:

```csharp
var request = RequestLoginJsonBuilder.Build();
```

**Distinção:** Bogus produz valores de entrada. Ele não cria automaticamente uma conta existente no repositório, não associa credenciais à entidade e não faz com que a senha gerada corresponda a um hash previamente armazenado.

As relações necessárias ao cenário devem ser estabelecidas no Arrange do teste.

## 7. Por que o primeiro esqueleto do teste de sucesso não funciona?

O professor apresenta a estrutura inicial do teste Success, semelhante à do cadastro.

```csharp
[Fact]
public async Task Success()
{
    var request = RequestLoginJsonBuilder.Build();
    var useCase = CreateUseCase();

    var result = await useCase.Execute(request);

    result.Should().NotBeNull();
    result.Token.Should().NotBeNullOrWhiteSpace();
}
```

Esse fragmento representa a versão inicial, antes de CreateUseCase passar a exigir uma entidade.

O problema identificado é que o mock de IUserReadOnlyRepository ainda não foi configurado para GetUserByEmail.

O builder existente possui Setup para ExistsUserWithEmail, desenvolvido na aula 178. Mas esses são métodos distintos.

```csharp
Task<bool> ExistsUserWithEmail(string email);

Task<User?> GetUserByEmail(string email);
```

A primeira operação responde se uma conta existe. A segunda recupera a entidade encontrada, ou null.

No comportamento Loose padrão do Moq, sem uma configuração aplicável a GetUserByEmail, a tarefa assíncrona normalmente fornece null como resultado para User.

O caso de uso interpreta esse retorno como usuário não encontrado e lança InvalidLoginException.

Além disso, mesmo após recuperar a entidade, ainda falta configurar Verify para devolver true no caminho feliz.

O teste não deve ser considerado aprovado somente porque suas assertions já estão escritas.

## 8. Configurando GetUserByEmail para retornar uma entidade

O professor abre UserReadOnlyRepositoryBuilder e adiciona um método de configuração.

A primeira versão possui retorno void:

```csharp
public void GetUserByEmail(User user)
{
    _repository
        .Setup(repository =>
            repository.GetUserByEmail(user.Email))
        .ReturnsAsync(user);
}
```

Em vez de receber o e-mail e a entidade como dois argumentos separados, o método recebe apenas User. A própria entidade contém o e-mail que servirá de critério de correspondência.

A configuração estabelece uma relação entre:

- Entrada esperada da consulta: user.Email.
- Resultado simulado: a entidade user recebida pelo builder.

Por exemplo, suponha que uma entidade possua Email igual a ana@example.com.

```text
Setup
  GetUserByEmail("ana@example.com") -> entidade Ana

Chamada com "ana@example.com" -> entidade Ana
Chamada com "bruno@example.com" -> null (sem outro Setup)
```

O método não cria um usuário no banco. O objeto já existe em memória e é devolvido pela dependência simulada quando o argumento corresponde.

### ReturnsAsync com tipos de referência

Na aula 178, ReturnsAsync recebeu true para configurar um método Task<bool>.

Agora, recebe uma entidade:

```csharp
.ReturnsAsync(user);
```

O tipo de retorno do método simulado é Task<User?>, conforme o contrato reconstruído das aulas 166 e 167.

Quando DoLoginUseCase aguarda a operação, obtém a entidade configurada.

Não há consulta SQL nem materialização pelo EF Core nesse cenário.

## 9. Por que utilizar o e-mail da entidade no Setup?

Uma configuração mais ampla seria:

```csharp
_repository
    .Setup(repository =>
        repository.GetUserByEmail(It.IsAny<string>()))
    .ReturnsAsync(user);
```

Ela devolveria a entidade para qualquer string que correspondesse ao matcher.

O professor escolhe uma configuração específica:

```csharp
_repository
    .Setup(repository =>
        repository.GetUserByEmail(user.Email))
    .ReturnsAsync(user);
```

Essa escolha é coerente com a aula 178.

| Configuração | Comportamento |
|---|---|
| It.IsAny<string>() | Retorna a entidade independentemente do endereço recebido |
| user.Email | Retorna a entidade quando o argumento corresponde ao e-mail configurado |

A segunda estratégia ajuda a detectar um caso em que o use case consulta o endereço errado.

**Atenção:** também exige que o teste prepare request.Email com o mesmo valor de user.Email no caminho feliz. Dois objetos gerados independentemente pelo Bogus podem possuir e-mails diferentes. A gravação não confirma que esse alinhamento já foi realizado; ele deverá ser assegurado antes da execução do teste completo.

## 10. A primeira composição: chamadas separadas

Com o método de configuração retornando void, a utilização do builder exige etapas separadas.

```csharp
var readRepository = new UserReadOnlyRepositoryBuilder();

readRepository.GetUserByEmail(user);

var repository = readRepository.Build();
```

Cada chamada possui uma função:

1. Instanciar o builder.
2. Configurar o mock armazenado no campo _repository.
3. Obter a implementação simulada de IUserReadOnlyRepository.

O professor tenta condensar essas operações em uma expressão encadeada, mas encontra um problema.

```csharp
// Não compila enquanto GetUserByEmail retornar void:
var repository = new UserReadOnlyRepositoryBuilder()
    .GetUserByEmail(user)
    .Build();
```

Depois de GetUserByEmail(user), não existe um valor de retorno sobre o qual seja possível chamar Build.

O problema não é o Moq nem a injeção de dependência. É o tipo de retorno do método intermediário.

## 11. Entendendo this em C#

O professor modifica o método GetUserByEmail para que ele retorne UserReadOnlyRepositoryBuilder.

```csharp
public UserReadOnlyRepositoryBuilder GetUserByEmail(User user)
{
    _repository
        .Setup(repository =>
            repository.GetUserByEmail(user.Email))
        .ReturnsAsync(user);

    return this;
}
```

Em um método de instância, this representa a instância atual do objeto.

Neste caso, return this devolve o próprio builder que recebeu a chamada.

Não é uma nova instância criada com new.

```csharp
var builder = new UserReadOnlyRepositoryBuilder();

var returned = builder.GetUserByEmail(user);

// Complemento: demonstra a identidade das referências.
bool sameObject = ReferenceEquals(builder, returned);
```

Para essa implementação, sameObject é true.

O objeto armazenado em builder e o objeto retornado pelo método são a mesma instância.

Isso é relevante porque a configuração do Mock<IUserReadOnlyRepository> está associada ao estado dessa instância.

Se o método retornasse um builder recém-criado, seria necessário transferir a configuração para ele; caso contrário, o mock configurado seria perdido.

### this não é static

this está associado a uma instância. Um método static não possui uma instância atual implícita e, portanto, não pode utilizá-lo dessa maneira.

Essa é mais uma conexão com a escolha do builder de instância realizada na aula 176.

## 12. Chamadas encadeadas (method chaining)

Agora o código pode ser escrito como:

```csharp
var repository = new UserReadOnlyRepositoryBuilder()
    .GetUserByEmail(user)
    .Build();
```

A expressão é avaliada em sequência.

```text
new UserReadOnlyRepositoryBuilder()
        |
        v
instância do builder
        |
        v
.GetUserByEmail(user)
        |
        +-- configura o mock
        +-- return this
        |
        v
mesma instância do builder
        |
        v
.Build()
        |
        v
IUserReadOnlyRepository (mock.Object)
```

O método intermediário retorna um tipo que disponibiliza Build. Por isso, o compilador permite a próxima chamada.

A operação Build encerra o encadeamento de métodos do builder porque devolve outro tipo: IUserReadOnlyRepository.

| Método | Tipo de retorno |
|---|---|
| GetUserByEmail do builder | UserReadOnlyRepositoryBuilder |
| Build | IUserReadOnlyRepository |
| GetUserByEmail do repositório | Task<User?> |

Embora o método do builder e o método do repositório possuam o mesmo nome, suas finalidades são diferentes.

O primeiro configura o comportamento. O segundo executa a operação representada pelo contrato, utilizando o comportamento já configurado quando o objeto é um mock.

## 13. Method chaining e Fluent Interface

O professor relaciona as chamadas encadeadas ao FluentValidation, biblioteca utilizada anteriormente.

```csharp
RuleFor(request => request.Name)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.NAME_EMPTY);
```

Esse estilo aproxima a leitura do código da descrição da regra.

Uma Fluent Interface é uma forma de projetar APIs para permitir uma composição expressiva e legível de operações, frequentemente por meio de chamadas encadeadas.

### Precisão: encadeamento nem sempre significa return this

No builder apresentado nesta aula, o encadeamento funciona especificamente porque GetUserByEmail devolve a mesma instância por meio de return this.

Mas essa não é uma exigência geral para o method chaining.

Um método pode devolver um objeto de outro tipo que ofereça a próxima operação da cadeia. Bibliotecas como FluentValidation podem utilizar diferentes interfaces de configuração, objetos intermediários e métodos de extensão.

```text
Encadeamento em geral:
Método A -> objeto que disponibiliza B -> objeto que disponibiliza C

Neste builder:
GetUserByEmail -> mesma instância -> Build
```

Portanto, return this é uma estratégia para construir um encadeamento, e não a explicação universal de todas as APIs fluentes.

Também não se deve confundir encadeamento com imutabilidade. O builder deste curso modifica o estado do mock existente antes de retornar a própria instância.

## 14. UserReadOnlyRepositoryBuilder consolidado

A nova configuração é adicionada ao builder reutilizado do cadastro. O método ExistsUserWithEmail mantém a forma void desenvolvida na aula 178; a narração não demonstra sua alteração para um método fluente.

```csharp
using Moq;
// Importar os namespaces de IUserReadOnlyRepository e User.

public class UserReadOnlyRepositoryBuilder
{
    private readonly Mock<IUserReadOnlyRepository> _repository;

    public UserReadOnlyRepositoryBuilder()
    {
        _repository = new Mock<IUserReadOnlyRepository>();
    }

    public void ExistsUserWithEmail(string email)
    {
        _repository
            .Setup(repository =>
                repository.ExistsUserWithEmail(email))
            .ReturnsAsync(true);
    }

    public UserReadOnlyRepositoryBuilder GetUserByEmail(User user)
    {
        _repository
            .Setup(repository =>
                repository.GetUserByEmail(user.Email))
            .ReturnsAsync(user);

        return this;
    }

    public IUserReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

Esse código reúne os comportamentos das aulas 178 e 179.

A ampliação do utilitário compartilhado permite configurar:

- Existência de usuário, necessária ao cadastro.
- Recuperação de uma entidade, necessária ao login.

A reutilização evita duplicar o mock de IUserReadOnlyRepository em projetos ou classes diferentes.

**Complemento:** seria possível padronizar ExistsUserWithEmail para também retornar this, mas isso seria uma refatoração adicional, não uma mudança demonstrada nesta gravação.

## 15. UserBuilder: construindo uma entidade para os testes

Até então, muitos builders geravam DTOs de entrada, como RequestRegisterUserJson e RequestLoginJson.

O professor apresenta agora um builder para a entidade User do domínio.

Essa diferença é importante:

| Tipo | O que representa |
|---|---|
| RequestLoginJson | Credenciais enviadas pelo solicitante |
| User | Conta já existente, com identidade e informações persistíveis |
| ResponseRegisteredUserJson | Dados retornados após autenticação |

O mock do repositório de leitura precisa devolver User, e não um request.

Segundo a narração, UserBuilder configura as propriedades Id, Name, Email, Password e UserIdentifier, utilizando Bogus e o mock do serviço de senha.

Reconstrução ilustrativa:

```csharp
using Bogus;
// Importar o namespace da entidade User
// e de PasswordEncryptorBuilder.

public class UserBuilder
{
    public static User Build()
    {
        var passwordEncryptor =
            PasswordEncryptorBuilder.Build();

        return new Faker<User>()
            .RuleFor(user => user.Id,
                _ => 1)
            .RuleFor(user => user.Name,
                faker => faker.Person.FirstName)
            .RuleFor(user => user.Email,
                (faker, user) =>
                    faker.Internet.Email(user.Name))
            .RuleFor(user => user.Password,
                (_, user) =>
                    passwordEncryptor.Encrypt(user.Password))
            .RuleFor(user => user.UserIdentifier,
                _ => Guid.NewGuid())
            .Generate();
    }
}
```

Os geradores específicos de nome e e-mail e a chamada Generate são reconstruções baseadas nos exemplos anteriores. A narração confirma que o nome e o e-mail são preenchidos pelo Bogus, o Id é fixado em 1, a senha recebe o retorno simulado de Encrypt e o identificador é produzido por Guid.NewGuid().

Outras propriedades eventualmente existentes na entidade, como papéis ou relacionamentos, não são descritas nessa parte da gravação e não devem ser inventadas como configurações realizadas.

## 16. Por que fixar Id em 1 e gerar UserIdentifier?

O professor utiliza um valor fixo para Id:

```csharp
.RuleFor(user => user.Id, _ => 1)
```

Esse valor é suficiente para representar um usuário existente em um cenário unitário que não realiza persistência.

A atribuição de Id não está sendo delegada ao banco. Não há INSERT nem geração real de chave primária por MySQL.

Já UserIdentifier é preenchido com um GUID:

```csharp
.RuleFor(user => user.UserIdentifier,
    _ => Guid.NewGuid())
```

Essa propriedade representa o identificador do usuário no domínio, conforme o modelo estudado na aula 153.

O teste constrói uma entidade que já possui identidade antes do login. Isso é diferente de gerar uma nova identidade dentro de DoLoginUseCase a cada autenticação.

**Complemento:** valores fixos são úteis quando a propriedade não precisa variar para o cenário. Valores gerados podem ajudar a representar entidades distintas, mas não substituem a preparação determinística de casos de fronteira.

## 17. O sublinhado (_) nas expressões lambda

O professor utiliza _ para indicar parâmetros que não precisam ser utilizados.

```csharp
.RuleFor(user => user.Id, _ => 1)
```

A propriedade é selecionada pela primeira lambda. A segunda recebe o parâmetro fornecido pelo Bogus, mas retorna 1 independentemente dele.

Compare:

```csharp
faker => 1
```

```csharp
_ => 1
```

As duas expressões podem produzir o mesmo resultado. O sublinhado comunica a intenção de não utilizar o argumento.

No preenchimento da senha, são recebidos dois parâmetros:

```csharp
(_, user) => passwordEncryptor.Encrypt(user.Password)
```

O primeiro representa o faker, que não é necessário para essa operação. O segundo representa a entidade sendo construída e é utilizado no corpo da expressão.

### Precisão: _ nem sempre é um descarte formal

Em C#, _ pode ser um identificador válido. Uma lambda com um único parâmetro chamado _ tradicionalmente declara um parâmetro com esse nome, que pode ser ignorado por convenção.

Versões modernas da linguagem também permitem descartes em lambdas com múltiplos parâmetros _, como:

```csharp
Func<int, int, int> constant = (_, _) => 1;
```

Nesse exemplo, os dois parâmetros são descartes de lambda, conforme a versão de C# que oferece esse recurso.

Portanto, não é correto afirmar que toda ocorrência de _ é automaticamente um descarte da linguagem. No código narrado, a intenção é sinalizar que o parâmetro não é utilizado.

## 18. A senha gerada pelo UserBuilder não é um hash BCrypt real

O professor reutiliza PasswordEncryptorBuilder, que havia sido desenvolvido na aula 175.

O método Encrypt do mock devolve uma string fixa, conforme a configuração realizada anteriormente.

```csharp
var passwordEncryptor = PasswordEncryptorBuilder.Build();
```

```csharp
(_, user) => passwordEncryptor.Encrypt(user.Password)
```

O resultado colocado em User.Password vem do mock e não de uma operação BCrypt real.

A chamada usa o valor atual da propriedade Password durante a geração da entidade. A narração não mostra uma atribuição prévia de uma senha em texto puro a essa propriedade. Como o mock anterior aceita argumentos amplos e devolve um valor fixo, essa construção serve ao objetivo ilustrado na aula.

**Atenção:** essa estratégia não deve ser transportada automaticamente para uma implementação real de hashing. Se Encrypt fosse o serviço verdadeiro, seria necessário fornecer uma senha apropriada e controlar a inicialização da propriedade.

Além disso, chamar Encrypt no mock não estabelece automaticamente que Verify devolverá true.

Esses métodos são configurados independentemente:

| Operação | Configuração existente |
|---|---|
| Encrypt(string password) | Retorno fixo definido na aula 175 |
| Verify(string password, string passwordHash) | Ainda pendente nesta aula |

O professor encerra a gravação justamente antes de resolver a segunda configuração.

A nomenclatura Encrypt é preservada porque pertence à interface do curso. BCrypt, tecnicamente, é utilizado para hashing de senhas, e não para criptografia reversível.

## 19. Passando a entidade User para CreateUseCase

O professor modifica CreateUseCase para receber uma entidade.

Reconstrução baseada na ordem de dependências da aula 166:

```csharp
private DoLoginUseCase CreateUseCase(User user)
{
    var passwordEncryptor = PasswordEncryptorBuilder.Build();
    var tokenGenerator = JwtTokenGeneratorBuilder.Build();

    var readRepository = new UserReadOnlyRepositoryBuilder()
        .GetUserByEmail(user)
        .Build();

    return new DoLoginUseCase(
        readRepository,
        passwordEncryptor,
        tokenGenerator);
}
```

O parâmetro user permite que cada teste prepare uma entidade e configure o repositório para devolvê-la quando o e-mail correspondente for consultado.

O professor prefere criar a entidade no próprio método de teste, em vez de escondê-la dentro de CreateUseCase.

Isso permite que o teste mantenha acesso aos valores esperados.

```csharp
var user = UserBuilder.Build();

var useCase = CreateUseCase(user);
```

A entidade user pode então ser usada tanto na configuração do mock quanto nas assertions.

A mudança de assinatura exige adaptar as outras chamadas de CreateUseCase. O professor reconhece que surgem erros nas funções ainda não ajustadas e deixa essa resolução para a próxima aula.

Em particular, o cenário de usuário não encontrado não deve receber obrigatoriamente uma entidade configurada como existente. A gravação não demonstra a solução definitiva desse cenário.

## 20. Evolução do teste Success e a assertion do nome

Na versão inicial, o teste verificava apenas se a resposta não era nula e se o token estava preenchido.

Agora a entidade construída no Arrange permite verificar também o nome.

```csharp
var user = UserBuilder.Build();
var request = RequestLoginJsonBuilder.Build();

var useCase = CreateUseCase(user);

var result = await useCase.Execute(request);

result.Should().NotBeNull();
result.Name.Should().Be(user.Name);
result.Token.Should().NotBeNullOrWhiteSpace();
```

O fragmento representa a evolução apresentada, não um teste completo já aprovado.

A nova assertion compara a resposta com a entidade recuperada pelo repositório.

Isso difere do cadastro, em que o nome da resposta era comparado com o nome informado no request.

| Caso de uso | Origem do nome esperado |
|---|---|
| Cadastro | request.Name |
| Login | user.Name, proveniente do repositório |

RequestLoginJson não possui propriedade Name. O nome do usuário deve vir da conta existente.

**Precisão:** embora o professor utilize o termo mapeamento nessa explicação, o DoLoginUseCase atual monta o DTO de resposta diretamente. Não há evidência de utilização do AutoMapper nesse método.

## 21. O que ainda falta para o caminho feliz funcionar?

Dois pontos devem estar coerentes antes de executar o teste completo.

### 21.1. O e-mail do request precisa corresponder ao e-mail configurado

Como GetUserByEmail foi configurado com user.Email, o request deve consultar esse endereço.

**Complemento necessário de preparação, não confirmado como alteração já efetuada:**

```csharp
var user = UserBuilder.Build();
var request = RequestLoginJsonBuilder.Build();

request.Email = user.Email;
```

Sem esse alinhamento, o mock pode retornar null, provocando a primeira InvalidLoginException.

### 21.2. Verify precisa devolver true

O PasswordEncryptorBuilder atual configura Encrypt, não Verify.

No cenário Loose padrão, um método bool não configurado normalmente devolve false.

Assim, mesmo que a entidade seja encontrada, o caso de uso ainda poderá entrar no segundo if e lançar InvalidLoginException.

**Antecipação conceitual:** o próximo teste deverá configurar a dependência de verificação para devolver true diante das credenciais apropriadas, conforme o contrato:

```csharp
bool Verify(string password, string passwordHash);
```

Não se introduz aqui uma implementação definitiva de Verify no builder, pois a aula seguinte foi reservada para isso.

### 21.3. As outras chamadas de CreateUseCase precisam ser adaptadas

O helper passou a exigir User, enquanto os métodos de teste haviam sido preparados com chamadas sem argumento.

O professor identifica esse estado intermediário de desenvolvimento e anuncia a correção futura.

| Cenário | Estado ao final da gravação |
|---|---|
| Success | Estrutura e assertions ampliadas; preparação incompleta |
| Usuário não encontrado | Planejado; configuração definitiva pendente |
| Senha incorreta | Planejado; configuração de Verify pendente |

Não existe execução aprovada dos três testes nesta aula.

## 22. Complementos: qualidade e desenho dos testes

Os exemplos e recomendações desta seção não foram implementados pelo professor na gravação.

### Testes devem controlar as relações entre seus dados

Gerar objetos aleatórios de forma independente não garante consistência entre eles.

No login, a entidade retornada pelo repositório deve representar a conta associada ao request.

Um teste pode utilizar Bogus para preencher informações irrelevantes e estabelecer explicitamente as propriedades determinantes para o cenário, como o e-mail.

### Testar a orquestração não equivale a testar BCrypt ou JWT

Com os serviços simulados:

- O retorno de Verify representará o resultado escolhido pelo teste.
- O token virá de uma configuração do mock.
- A entidade virá de um objeto preparado pelo builder.

Isso permite testar as decisões do DoLoginUseCase, mas não demonstra que a senha está realmente protegida, que o hash corresponde às credenciais ou que o JWT é válido.

Os serviços reais necessitam de testes próprios.

### Verificações de interação

Em cenários de credenciais inválidas, pode ser relevante verificar que o gerador de token não foi chamado.

Exemplo conceitual, supondo acesso à instância mockada injetada:

```csharp
Mock.Get(tokenGenerator).Verify(
    generator => generator.Generate(It.IsAny<User>()),
    Times.Never());
```

Essa assertion não faz parte dos testes demonstrados. Sua aplicação exigiria conservar ou disponibilizar a referência correspondente no Arrange.

O mesmo raciocínio permite verificar que a comparação da senha não é solicitada quando o usuário não existe, caso essa interação faça parte do comportamento que se deseja comprovar.

## 23. Exercícios de revisão

1. Quais são os três cenários principais de DoLoginUseCase?
2. Por que os dois cenários de erro podem lançar a mesma InvalidLoginException?
3. Quais dependências do cadastro são reutilizadas no login?
4. Qual é a diferença entre ExistsUserWithEmail e GetUserByEmail?
5. Por que configurar ExistsUserWithEmail não configura GetUserByEmail?
6. O que acontece quando o mock não possui Setup para uma operação Task<User?>?
7. Por que GetUserByEmail do builder recebe uma entidade User?
8. Explique por que ReturnsAsync(user) é apropriado ao contrato do repositório.
9. Por que não é possível chamar Build depois de um método void em uma expressão encadeada?
10. O que return this devolve? Ele cria um novo objeto?
11. Todo method chaining depende de return this? Justifique.
12. Qual a diferença entre um builder de request e um builder de entidade?
13. Qual a intenção de utilizar _ em uma expressão lambda? Ele é sempre um descarte formal?
14. Por que chamar Encrypt em um mock não significa executar BCrypt?
15. Por que o nome retornado pelo login deve ser comparado com user.Name e não com o request?
16. O que falta configurar para que o teste de sucesso do login possa passar?
17. Por que request.Email deve corresponder a user.Email?

## 24. Resumo e mapa mental

```text
Testes de DoLoginUseCase
  |
  +-- Cenários
  |     +-- sucesso
  |     +-- usuário não encontrado
  |     +-- senha incorreta
  |
  +-- CommonTestUtilities
  |     +-- RequestLoginJsonBuilder
  |     |     +-- Bogus -> Email e Password
  |     |
  |     +-- UserBuilder
  |     |     +-- Id fixo
  |     |     +-- Name e Email fictícios
  |     |     +-- Password via mock de Encrypt
  |     |     +-- Guid.NewGuid()
  |     |
  |     +-- UserReadOnlyRepositoryBuilder
  |           +-- GetUserByEmail(User user)
  |           +-- Setup com user.Email
  |           +-- ReturnsAsync(user)
  |           +-- return this
  |           +-- Build() -> mock.Object
  |
  +-- Method chaining
  |     +-- método devolve instância compatível
  |     +-- retorno this preserva o estado neste builder
  |
  +-- Success
  |     +-- resposta não nula
  |     +-- nome igual a user.Name
  |     +-- token preenchido
  |
  +-- Pendências
        +-- alinhar entrada ao Setup seletivo
        +-- configurar Verify para o cenário de sucesso
        +-- adaptar os demais testes ao CreateUseCase
        +-- executar e concluir os testes
```

A principal evolução da aula é a construção de uma dependência simulada que devolve uma entidade específica, associada ao e-mail consultado. O professor aproveita essa implementação para introduzir return this e method chaining, permitindo configurar o mock e obter sua interface em uma única expressão.

O teste de login começa a reutilizar a infraestrutura construída para o cadastro, mas permanece incompleto ao final da gravação. A configuração de Verify e a finalização dos cenários ficam para a próxima aula.

## Referências e continuidade

- [Aula 76 — Bogus e CommonTestUtilities](76_Bogus_geracao_de_dados_falsos_CommonTestUtilities_e_RequestBuilder.md)
- [Aula 77 — Builders estáticos e dados aleatórios](77_Integracao_do_Bogus_Builder_estatico_e_dados_aleatorios_nos_testes.md)
- [Aula 153 — Entidade User e identificadores](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 158 — BCrypt e hashing](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 166 — Implementação do login](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md)
- [Aula 167 — Consulta de usuário e validação](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md)
- [Aula 175 — Configurando mocks](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Aula 178 — Configuração seletiva de mocks](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md)
- [Microsoft Learn — this](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/keywords/this) (leitura complementar)
- [Microsoft Learn — Expressões lambda](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/operators/lambda-expressions) (leitura complementar)
- [Bogus — documentação do projeto](https://github.com/bchavez/Bogus) (leitura complementar)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (leitura complementar)
