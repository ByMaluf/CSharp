# Aula 178 — Teste de e-mail duplicado: Setup com argumento específico, ReturnsAsync e parâmetros opcionais

> **Objetivo:** concluir os cenários principais de teste do RegisterUserUseCase, configurar um mock para devolver true somente quando receber um e-mail específico e reutilizar CreateUseCase por meio de um parâmetro opcional e anulável.
>
> **Pré-requisitos:** [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md), [Aula 175 — Setup, Returns e It.IsAny](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md), [Aula 176 — Builder de instância e caminho feliz](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md) e [Aula 177 — Testes de exceções assíncronas](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md).
>
> **Fonte:** transcrição de aproximadamente 14min17s até o início da última fala, 479 linhas, conferida diretamente no TXT enviado. O professor modifica UserReadOnlyRepositoryBuilder, adiciona uma configuração de retorno assíncrono restrita ao e-mail recebido, torna o argumento de CreateUseCase opcional, executa os testes de sucesso e de duplicidade e demonstra o retorno false quando o e-mail consultado não corresponde ao Setup. Restaura a configuração parametrizada ao final.
>
> **Fidelidade:** os exemplos são reconstruções da narração e da nomenclatura das aulas anteriores. Os identificadores ExistsUserWithEmail, Error_Email_Already_Registered, ResourceErrorMessages.EMAIL_ALREADY_REGISTERED e os namespaces devem ser ajustados à solução real se a grafia diferir. A referência à string anulável e ao valor opcional null, a configuração com argumento específico e o uso de ReturnsAsync(true) correspondem à gravação. Os e-mails de exemplo são fictícios e substituem os valores cuja grafia não é confiável na transcrição. O professor relata a aprovação dos testes de sucesso e duplicidade; a gravação não apresenta relatório de cobertura nem demonstra uma nova execução completa da suíte após restaurar o código. Os exemplos não foram compilados independentemente. Complementos didáticos estão identificados.

## 1. Retomando os cenários do RegisterUserUseCase

As últimas aulas construíram progressivamente a infraestrutura de testes do cadastro de usuários.

| Aula | Evolução |
|---|---|
| 173 | Estrutura do teste Success e identificação das dependências |
| 174 | Mapper real e mocks de escrita e Unit of Work |
| 175 | Configuração de mocks do token e do serviço de senha |
| 176 | Repositório de leitura e aprovação do caminho feliz |
| 177 | Nome vazio e verificação de exceções |
| 178 | E-mail duplicado e configuração seletiva do mock |

O cenário ainda não exercitado por um teste específico era aquele em que a consulta do repositório de leitura retorna true.

O registro pode receber um request inteiramente válido quanto a nome, formato de e-mail e senha, mas ainda assim ser rejeitado por uma regra que depende da existência de outra conta.

Essa distinção é fundamental:

- Validação de entrada: verifica se os dados atendem às condições formais estabelecidas pelo validador.
- Validação de negócio: verifica se a operação pode acontecer considerando informações adicionais, como a existência de um usuário ativo com aquele e-mail.

O teste de duplicidade precisa simular uma condição do segundo tipo, e não simplesmente inserir um e-mail inválido.

## 2. Qual decisão do código o novo teste pretende exercitar?

A lógica de validação estudada na aula 159 verifica a existência de usuário por e-mail.

Reconstrução da parte relevante:

```csharp
private async Task Validate(RequestRegisterUserJson request)
{
    var validator = new RegisterUserValidator();
    var result = validator.Validate(request);

    var emailExists =
        await _userReadOnlyRepository.ExistsUserWithEmail(request.Email);

    if (emailExists)
    {
        result.Errors.Add(new ValidationFailure(
            string.Empty,
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
    }

    if (!result.IsValid)
    {
        var errors = result.Errors
            .Select(error => error.ErrorMessage)
            .ToList();

        throw new ErrorOnValidationException(errors);
    }
}
```

O fragmento utiliza a reconstrução da aula 159 para contextualizar a decisão. Não se trata de uma nova implementação do código de produção nesta gravação.

No teste Success, emailExists era false e o resultado permanecia válido. No teste de nome vazio, emailExists continuava false, mas o resultado já possuía uma falha de validação.

Agora, o objetivo é entrar na condição if (emailExists) mesmo quando o request inicialmente satisfaz o validador.

```text
Request válido
     |
     v
RegisterUserValidator -> IsValid = true
     |
     v
Repositório informa e-mail existente -> true
     |
     v
Adiciona ValidationFailure de duplicidade
     |
     v
IsValid = false
     |
     v
ErrorOnValidationException
```

O fluxo não deve prosseguir para o cadastro normal após lançar a exceção.

## 3. Por que os testes anteriores recebiam false?

O UserReadOnlyRepositoryBuilder da aula 176 conserva um mock de IUserReadOnlyRepository em um campo de instância.

```csharp
public class UserReadOnlyRepositoryBuilder
{
    private readonly Mock<IUserReadOnlyRepository> _repository;

    public UserReadOnlyRepositoryBuilder()
    {
        _repository = new Mock<IUserReadOnlyRepository>();
    }

    public IUserReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

O método relevante da interface é assíncrono:

```csharp
Task<bool> ExistsUserWithEmail(string email);
```

Até então, o builder não configurava essa chamada. O professor já demonstrou que, no comportamento padrão Loose do Moq utilizado no curso, o await retorna false para essa consulta não configurada.

| Comportamento | Efeito no caso de uso |
|---|---|
| Consulta retorna false | Não acrescenta erro de duplicidade |
| Consulta retorna true | Acrescenta erro de duplicidade |

**Precisão:** o valor observado não vem de uma consulta real ao banco. Também não se trata simplesmente de default(Task<bool>), que seria null. O provedor padrão do Moq fornece uma tarefa com o resultado booleano padrão, false, no cenário apresentado.

O comportamento de chamadas não configuradas depende do modo e da versão da biblioteca. Em um mock Strict, uma chamada sem Setup correspondente pode provocar uma exceção.

## 4. Por que não utilizar It.IsAny<string>() neste cenário?

Na aula 175, os mocks de hashing e de token foram configurados para aceitar qualquer argumento do tipo correspondente.

Por exemplo:

```csharp
mock.Setup(encryptor =>
        encryptor.Encrypt(It.IsAny<string>()))
    .Returns("hash-ficticio");
```

O professor considera inicialmente uma configuração igualmente ampla para a consulta de e-mail:

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail(It.IsAny<string>()))
    .ReturnsAsync(true);
```

Com essa configuração, qualquer chamada que corresponda ao matcher devolve true, independentemente do endereço consultado.

| E-mail recebido | Retorno com It.IsAny<string>() |
|---|---|
| ana@example.com | true |
| bruno@example.com | true |
| outro@example.com | true |

Esse comportamento não representa com precisão a condição desejada pelo professor: apenas um e-mail determinado deve ser considerado já cadastrado.

Uma configuração ampla poderia esconder um erro em que o use case envia ao repositório um endereço diferente do request.

A escolha de matcher deve, portanto, expressar o comportamento relevante para o teste.

## 5. Setup com argumento específico

O Moq permite configurar uma chamada com um valor de argumento determinado, sem utilizar It.IsAny.

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail("ana@example.com"))
    .ReturnsAsync(true);
```

Essa configuração expressa a seguinte expectativa de comportamento:

> Quando ExistsUserWithEmail for chamado com o endereço ana@example.com, devolver uma tarefa cujo resultado seja true.

No mock Loose padrão, sem outras configurações aplicáveis, chamadas com argumentos diferentes recebem o valor padrão.

| E-mail consultado | Corresponde ao Setup? | Resultado |
|---|---|---|
| ana@example.com | Sim | true |
| bruno@example.com | Não | false |
| outro@example.com | Não | false |

A string utilizada no Setup é um critério de correspondência, não uma solicitação para executar imediatamente a consulta.

O Moq analisa a árvore de expressão fornecida a Setup para identificar o método e seus argumentos.

### Correspondência de argumentos e comparação de strings

Para o exemplo simples de uma string literal, a correspondência distingue valores diferentes. Não se deve presumir que ela aplica a mesma collation, normalização ou regras de comparação do MySQL.

Se o contrato real tratar e-mails sem distinção de maiúsculas e minúsculas, esse comportamento deverá ser considerado em testes apropriados. O Setup apresentado não testa o mecanismo real de comparação do banco.

**Complemento:** quando for necessário expressar uma regra de comparação diferente, pode-se utilizar It.Is<string>(predicado). Isso não é implementado pelo professor nesta aula.

## 6. ReturnsAsync versus Returns

A configuração utiliza ReturnsAsync porque ExistsUserWithEmail retorna Task<bool>.

Compare com o serviço de hashing, cujo método Encrypt devolve uma string diretamente.

```csharp
string Encrypt(string password);

Task<bool> ExistsUserWithEmail(string email);
```

| Método | Tipo de retorno | Configuração utilizada |
|---|---|---|
| Encrypt | string | Returns("hash-ficticio") |
| Generate | string | Returns("token-de-teste") |
| ExistsUserWithEmail | Task<bool> | ReturnsAsync(true) |

O valor true não é uma Task<bool> por si só. ReturnsAsync adapta esse valor ao retorno assíncrono esperado pelo contrato.

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail(email))
    .ReturnsAsync(true);
```

Quando o use case aguarda a chamada:

```csharp
bool emailExists =
    await _userReadOnlyRepository.ExistsUserWithEmail(request.Email);
```

o resultado obtido é true, desde que o argumento corresponda ao Setup.

### Alternativa com Task.FromResult — complemento

ReturnsAsync é uma forma conveniente de expressar a configuração. Não é a única forma possível.

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail(email))
    .Returns(Task.FromResult(true));
```

Task.FromResult(true) cria uma tarefa já concluída que contém o resultado booleano true.

Nesse caso, Returns recebe uma Task<bool>, o tipo efetivamente exigido pela assinatura.

O professor utiliza ReturnsAsync(true), e essa é a forma preservada no código principal.

**Atenção:** um método retornar Task<T> não significa que o mock esteja executando uma consulta assíncrona real em uma thread separada. A tarefa pode estar concluída imediatamente.

## 7. Adicionando um método de configuração ao builder

O professor prefere nomear o método auxiliar com o mesmo nome da operação do repositório que será configurada.

Reconstrução do builder:

```csharp
using Moq;
// Importar o namespace de IUserReadOnlyRepository.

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

    public IUserReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

O novo método recebe o endereço que deverá ser tratado como existente.

```csharp
var builder = new UserReadOnlyRepositoryBuilder();

builder.ExistsUserWithEmail("ana@example.com");

var repository = builder.Build();
```

O builder conserva a configuração no mesmo objeto Mock<IUserReadOnlyRepository>.

Quando o método Build retorna _repository.Object, o objeto simulado utiliza a configuração armazenada.

```text
new UserReadOnlyRepositoryBuilder()
     |
     +-- cria Mock<IUserReadOnlyRepository>
     |
builder.ExistsUserWithEmail(email)
     |
     +-- adiciona Setup para aquele argumento
     |
builder.Build()
     |
     +-- retorna _repository.Object
     |
     v
IUserReadOnlyRepository configurado
```

### Dois métodos com o mesmo nome, mas responsabilidades distintas

| Método | Responsabilidade |
|---|---|
| Builder.ExistsUserWithEmail(string email) | Configurar o mock para responder true a uma chamada específica |
| Repositório.ExistsUserWithEmail(string email) | Consultar a existência do usuário; no teste, executar o comportamento simulado |

O método auxiliar retorna void porque sua finalidade é configurar o mock. Já o método do contrato do repositório retorna Task<bool>.

Embora compartilhem o nome, não são a mesma operação e não possuem a mesma assinatura de retorno.

A nomenclatura adotada é uma convenção do professor. Um nome como ConfigureExistingEmail também poderia evidenciar a finalidade de configuração, mas não é utilizado no código reconstruído da aula.

## 8. Por que o campo readonly e o Build de instância foram importantes?

A aula 176 preparou um builder que preserva seu próprio Mock<T>. Agora essa decisão passa a ter uma finalidade concreta.

É possível configurar o mock em uma chamada e recuperar o objeto simulado em outra.

```csharp
var builder = new UserReadOnlyRepositoryBuilder();

// Configuração do estado do mock.
builder.ExistsUserWithEmail("ana@example.com");

// Obtenção da implementação simulada.
var repository = builder.Build();
```

O campo readonly impede a reatribuição da referência fora dos contextos permitidos, mas não impede chamadas a Setup.

Assim, o objeto referenciado pode receber novas configurações sem que o campo seja substituído.

Se Build fosse um método estático que criasse um novo mock toda vez, seria necessário outro mecanismo para receber as configurações e aplicá-las durante a criação.

**Precisão:** não há uma exigência de que builders configuráveis sejam de instância. Uma fábrica estática que receba o e-mail por parâmetro também poderia resolver o cenário. O curso escolhe a estrutura de instância para permitir configuração em etapas.

### Isolamento dos testes

Cada nova instância do builder cria um mock independente:

```csharp
var first = new UserReadOnlyRepositoryBuilder();
first.ExistsUserWithEmail("ana@example.com");

var second = new UserReadOnlyRepositoryBuilder();
```

A configuração do primeiro não deve ser compartilhada com o segundo nessa implementação.

O método CreateUseCase cria um novo builder a cada chamada, evitando que a configuração de duplicidade de um cenário afete outros testes por compartilhamento de estado.

## 9. É possível adicionar várias configurações ao mesmo mock?

Sim. O professor demonstra que a mesma operação pode ser configurada para mais de um endereço.

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail("ana@example.com"))
    .ReturnsAsync(true);

_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail("bruno@example.com"))
    .ReturnsAsync(true);
```

O mesmo efeito pode ser obtido reutilizando o método auxiliar:

```csharp
var builder = new UserReadOnlyRepositoryBuilder();

builder.ExistsUserWithEmail("ana@example.com");
builder.ExistsUserWithEmail("bruno@example.com");

var repository = builder.Build();
```

| Consulta | Retorno esperado no mock Loose apresentado |
|---|---|
| ana@example.com | true |
| bruno@example.com | true |
| carla@example.com | false |

Cada Setup representa uma condição de correspondência.

O professor utiliza essa configuração múltipla apenas para explicar o mecanismo. O teste definitivo da aula configura somente o e-mail do request.

**Complemento:** quando várias configurações são aplicáveis à mesma chamada, o Moq normalmente utiliza a configuração correspondente mais recente. Evitar Setups amplos que sobrescrevam inadvertidamente condições mais específicas.

## 10. Parâmetro opcional e anulável em CreateUseCase

A criação do caso de uso é reutilizada em três cenários, mas apenas o teste de duplicidade precisa configurar um e-mail existente.

O professor modifica a assinatura:

```csharp
private RegisterUserUseCase CreateUseCase(string? email = null)
```

Essa declaração reúne dois conceitos diferentes.

| Sintaxe | Conceito |
|---|---|
| string? | Anotação de referência anulável |
| = null | Valor padrão do parâmetro opcional |

A anotação string? indica ao sistema de análise de nulabilidade do C# que null é um valor admitido.

O valor padrão = null permite omitir o argumento durante a chamada.

```csharp
CreateUseCase();                   // email recebe null
CreateUseCase(null);               // null explícito
CreateUseCase("ana@example.com");  // string específica
```

As chamadas dos testes já existentes continuam válidas sem alteração dos argumentos.

### Nullable não é sinônimo de opcional

Considere:

```csharp
void Example(string? email)
{
}
```

Esse método admite null, mas o argumento ainda precisa ser fornecido.

```csharp
Example(null); // Válido.
// Example(); // Não é válido: falta um argumento.
```

Agora:

```csharp
void Example(string? email = null)
{
}
```

Nesse segundo exemplo, a chamada sem argumentos é permitida.

**Precisão:** nullable reference types fornecem análise estática e avisos de compilação quando habilitados. string? não cria um tipo de referência distinto em runtime nem constitui uma validação automática de execução.

O objetivo no teste é representar a ausência de uma configuração adicional de duplicidade.

## 11. String.IsNullOrWhiteSpace e configuração condicional

Dentro de CreateUseCase, o professor deixa de chamar Build imediatamente ao instanciar o repositório de leitura.

Primeiro, mantém o builder:

```csharp
var readRepository =
    new UserReadOnlyRepositoryBuilder();
```

Em seguida, verifica se o parâmetro opcional possui conteúdo:

```csharp
if (string.IsNullOrWhiteSpace(email) == false)
{
    readRepository.ExistsUserWithEmail(email);
}
```

A expressão é equivalente à forma com negação lógica:

```csharp
if (!string.IsNullOrWhiteSpace(email))
{
    readRepository.ExistsUserWithEmail(email);
}
```

A aula utiliza a comparação com false como forma explícita de representar a condição.

String.IsNullOrWhiteSpace devolve true se a string for null, vazia ou composta exclusivamente de caracteres reconhecidos como espaços em branco.

| Valor do parâmetro | IsNullOrWhiteSpace | Entra no if? |
|---|---|---|
| null | true | Não |
| "" | true | Não |
| "   " | true | Não |
| "ana@example.com" | false | Sim |

Essa condição controla se o mock receberá um Setup.

Não se trata de uma validação completa de formato de e-mail. Uma string como "abc" não é nula, vazia nem branca, mas não representa necessariamente um endereço válido.

O teste de duplicidade passa um endereço gerado pelo builder de request, que deve satisfazer o validador.

**Complemento:** em versões modernas de .NET com as anotações apropriadas de nulabilidade, a análise de fluxo consegue reconhecer que email não é null dentro desse ramo. Não é necessário utilizar o operador null-forgiving (!) apenas para esconder um aviso sem compreender sua origem.

## 12. Por que Build passa a ser chamado no construtor do use case?

Antes da modificação, a variável armazenava diretamente a interface:

```csharp
var readRepository =
    new UserReadOnlyRepositoryBuilder().Build();
```

Agora, ela armazena o builder:

```csharp
var readRepository =
    new UserReadOnlyRepositoryBuilder();
```

A diferença está no tipo inferido de var.

| Expressão | Tipo da variável |
|---|---|
| new UserReadOnlyRepositoryBuilder() | UserReadOnlyRepositoryBuilder |
| new UserReadOnlyRepositoryBuilder().Build() | IUserReadOnlyRepository |

O construtor de RegisterUserUseCase espera IUserReadOnlyRepository. Portanto, passar o builder diretamente não satisfaz o contrato.

A solução apresentada é chamar Build somente depois de configurar a instância:

```csharp
return new RegisterUserUseCase(
    mapper,
    passwordEncryptor,
    readRepository.Build(),
    writeRepository,
    tokenGenerator,
    unitOfWork);
```

O objeto retornado por Build é _repository.Object, ou seja, a implementação simulada de IUserReadOnlyRepository.

**Aprofundamento:** o objeto mockado continua associado à configuração do Mock<T>. Build não precisa recriar o mock; se o fizesse, perderia os Setups já realizados nesta estratégia.

## 13. CreateUseCase consolidado

Reconstrução do método auxiliar ao final da aula, preservando a ordem de argumentos identificada nas aulas 174–176:

```csharp
private RegisterUserUseCase CreateUseCase(string? email = null)
{
    var mapper = MapperBuilder.Build();
    var unitOfWork = UnitOfWorkBuilder.Build();
    var writeRepository = UserWriteOnlyRepositoryBuilder.Build();
    var passwordEncryptor = PasswordEncryptorBuilder.Build();
    var tokenGenerator = JwtTokenGeneratorBuilder.Build();

    var readRepository = new UserReadOnlyRepositoryBuilder();

    if (string.IsNullOrWhiteSpace(email) == false)
    {
        readRepository.ExistsUserWithEmail(email);
    }

    return new RegisterUserUseCase(
        mapper,
        passwordEncryptor,
        readRepository.Build(),
        writeRepository,
        tokenGenerator,
        unitOfWork);
}
```

A lógica anterior de construção permanece, mas agora o teste pode fornecer uma condição adicional de negócio.

| Cenário | Chamada de CreateUseCase | Configuração do repositório |
|---|---|---|
| Success | CreateUseCase() | Nenhum Setup adicional |
| Nome vazio | CreateUseCase() | Nenhum Setup adicional |
| E-mail duplicado | CreateUseCase(request.Email) | Retorna true para aquele e-mail |

O argumento opcional evita duplicar o método de criação para cada teste.

**Complemento de legibilidade:** um nome de parâmetro como existingEmail ou registeredEmail poderia evidenciar que ele configura o estado de duplicidade, e não o próprio request. A assinatura email é mantida para acompanhar a narração.

## 14. Implementação do teste de e-mail duplicado

O professor cria um Fact semelhante ao teste de nome vazio, mas mantém o request válido e modifica a configuração do repositório.

```csharp
using FluentAssertions;
using Xunit;
// Importar namespaces do builder, use case, exceção e recursos.

[Fact]
public async Task Error_Email_Already_Registered()
{
    // Arrange
    var request = RequestRegisterUserJsonBuilder.Build();

    var useCase = CreateUseCase(request.Email);

    // Act
    var act = async () => await useCase.Execute(request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
}
```

O nome do teste e a chave do recurso seguem a nomenclatura reconstruída dos materiais anteriores. O professor reforça que a mensagem deve ser a de e-mail já registrado, não a mensagem de nome vazio.

### Arrange

O request é gerado pelo builder, sem atribuir string.Empty a Name, Email ou Password.

O endereço gerado é entregue a CreateUseCase, que configura o repositório para tratá-lo como existente.

### Act

A lambda armazena a operação assíncrona sem executá-la imediatamente.

```csharp
var act = async () => await useCase.Execute(request);
```

A execução ocorre quando o mecanismo de assertion invoca o delegate.

### Assert

ThrowAsync verifica a exceção esperada. Where verifica que a lista possui somente um erro e que esse erro corresponde à duplicidade.

O tipo de exceção continua sendo ErrorOnValidationException, como no teste anterior, mas a causa esperada é diferente.

## 15. Por que utilizar request.Email em vez de um e-mail fixo?

O RequestRegisterUserJsonBuilder utiliza Bogus para produzir dados fictícios. O endereço pode mudar de uma execução para outra.

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

var useCase = CreateUseCase(request.Email);
```

Essa estratégia mantém a preparação do mock alinhada à entrada que será realmente encaminhada ao caso de uso.

```text
Builder gera endereço A
        |
        +-- request.Email = A
        |
        +-- CreateUseCase(A)
                |
                +-- Setup: ExistsUserWithEmail(A) -> true
        |
Execute(request)
        |
        +-- consulta A -> true
```

Se o use case consultasse outro endereço B, a configuração específica não corresponderia e o mock Loose devolveria false, salvo outro Setup aplicável.

O teste passaria a detectar a ausência da exceção esperada, em vez de retornar true indiscriminadamente.

Esse é um benefício importante em relação à configuração ampla com It.IsAny<string>().

Entretanto, o teste ainda não verifica quantas vezes a consulta aconteceu nem exclui todas as possíveis implementações incorretas. A configuração seletiva fortalece a especificidade do cenário, mas não é uma prova completa de todas as interações.

## 16. Depuração: conferindo que o cenário de sucesso continua funcionando

Após modificar CreateUseCase, o professor executa Success novamente.

O método é chamado sem fornecer argumento.

```csharp
var useCase = CreateUseCase();
```

Durante a depuração:

1. email recebe null.
2. String.IsNullOrWhiteSpace(email) retorna true.
3. A condição comparada com false não é satisfeita.
4. Nenhum Setup de duplicidade é adicionado.
5. O repositório simulado continua fornecendo false.
6. O cadastro percorre o caminho feliz.

O professor relata que o teste de sucesso passa.

Isso demonstra, naquele cenário, que a alteração de CreateUseCase preservou o comportamento anterior.

O teste de nome vazio também continua chamando CreateUseCase sem argumento. A lógica da preparação não deveria mudar para ele; contudo, uma nova execução desse teste não é demonstrada explicitamente nesta gravação.

## 17. Depuração: conferindo o cenário de e-mail existente

Em seguida, o professor executa o novo teste.

Dessa vez, CreateUseCase recebe o e-mail que foi gerado no request.

Durante o debug, ele observa que:

- A string não é nula, vazia ou branca.
- O if de configuração é executado.
- O mock recebe um Setup para o endereço informado.
- Execute chama Validate.
- O repositório é consultado com o mesmo endereço.
- A consulta devolve true.
- O erro de duplicidade é acrescentado ao ValidationResult.
- IsValid passa a ser false.
- ErrorOnValidationException é lançada.
- As assertions conferem a mensagem esperada.

O professor relata que o teste de duplicidade funciona.

A diferença para o teste de nome vazio é a origem da falha: aqui, ela é adicionada em razão de uma informação devolvida pelo repositório, não por um campo inicialmente inválido.

## 18. Demonstração de um argumento que não corresponde

O professor altera temporariamente a configuração para utilizar um endereço fixo que não corresponde ao e-mail gerado no request.

Exemplo ilustrativo:

```csharp
_repository
    .Setup(repository =>
        repository.ExistsUserWithEmail("fixo@example.com"))
    .ReturnsAsync(true);
```

Suponha que o caso de uso receba:

```csharp
request.Email = "gerado@example.com";
```

A chamada ao repositório não corresponde ao Setup:

```text
Configurado: fixo@example.com -> true
Consultado:  gerado@example.com
                       |
                       v
Não corresponde -> false
```

O professor observa false no debugger, confirmando que a configuração não vale para qualquer string.

Depois, restaura o parâmetro email no Setup.

**Precisão:** a gravação confirma o valor false durante essa demonstração, mas não relata explicitamente o resultado final do teste modificado. Se todo o restante do fluxo prosseguir normalmente, a assertion ThrowAsync deverá falhar por não ocorrer a exceção esperada. Isso é uma consequência lógica, não um resultado de execução adicional observado.

## 19. Consolidação dos três cenários de teste

Ao final da sequência de aulas, a classe RegisterUserUseCaseTest contém os três cenários principais apresentados pelo curso.

| Teste | Request | Resposta do repositório | Resultado esperado |
|---|---|---|---|
| Success | Válido | false | DTO com nome e token |
| Error_Name_Empty | Nome vazio | false | Exceção com mensagem de nome vazio |
| Error_Email_Already_Registered | Válido | true para o e-mail consultado | Exceção com mensagem de duplicidade |

O caminho de validação pode ser representado assim:

```text
RegisterUserUseCase.Execute(request)
       |
       v
Validação inicial
       |
       v
E-mail já cadastrado?
       |
       +-- true  -> acrescenta erro de duplicidade
       |
       +-- false -> não acrescenta esse erro
       |
       v
Há erros de validação?
       |
       +-- sim -> lança ErrorOnValidationException
       |
       +-- não -> continua o cadastro
```

O professor considera suficiente essa sequência para exercitar os caminhos principais do caso de uso, pois o RegisterUserValidator e o PasswordValidator já possuem testes específicos.

## 20. Cobertura do caso de uso versus cobertura dos validadores

No encerramento, o professor explica que outros testes são possíveis: e-mail inválido, senha vazia ou senha que não atende à política.

Entretanto, muitas dessas entradas já são exercitadas nos testes específicos dos validadores.

| Unidade | Foco dos testes |
|---|---|
| RegisterUserValidator | Regras de nome, e-mail e composição da validação de senha |
| PasswordValidator | Condições específicas da senha |
| RegisterUserUseCase | Orquestração da validação, duplicidade e cadastro |
| Repositório real | Consulta de existência e persistência |
| API | Contrato HTTP, tratamento de exceções e integração |

Testar cada combinação de campos inválidos no use case pode introduzir redundância quando a regra detalhada já está coberta em outra unidade. Isso não impede a inclusão de cenários adicionais quando eles representam riscos ou comportamentos próprios da orquestração.

**Correção de escopo:** a afirmação de que todas as linhas foram cobertas é a avaliação do professor. Não há relatório de line coverage ou branch coverage nesta gravação. Não é possível afirmar um percentual medido nem concluir que todos os caminhos possíveis foram testados.

Um teste do caso de uso não comprova, por exemplo, a existência de um índice único no banco, a proteção contra cadastros concorrentes ou a correção da consulta real de usuários ativos. Esses aspectos exigem verificações próprias.

## 21. Complementos: matchers, verificações e desenho dos testes

Os exemplos desta seção são complementares e não foram implementados na aula.

### It.Is<T> para uma condição mais elaborada

O Moq permite declarar um predicado em vez de um argumento fixo.

```csharp
var mock = new Mock<IUserReadOnlyRepository>();
var existingEmail = "ana@example.com";

mock.Setup(repository =>
        repository.ExistsUserWithEmail(
            It.Is<string>(email =>
                string.Equals(
                    email,
                    existingEmail,
                    StringComparison.OrdinalIgnoreCase))))
    .ReturnsAsync(true);
```

Essa configuração considera correspondentes os endereços que sejam iguais segundo a comparação escolhida.

O exemplo demonstra a flexibilidade do matcher; não significa que OrdinalIgnoreCase reproduza necessariamente a regra de identidade de e-mail do domínio ou a collation do banco.

### Comparando as formas de configuração

| Configuração | Quando utilizar |
|---|---|
| It.IsAny<string>() | O argumento específico não é relevante ao cenário |
| Argumento literal ou variável | É necessário reconhecer um valor específico |
| It.Is<string>(predicado) | A correspondência depende de uma condição |

### Verificar se a consulta foi realizada corretamente

Uma configuração estabelece o que o mock deve devolver quando ocorre uma chamada correspondente. Ela não é, por si só, uma assertion explícita de interação.

Se o objeto simulado estiver acessível no teste, é possível verificar a consulta:

```csharp
Mock.Get(readRepository).Verify(
    repository =>
        repository.ExistsUserWithEmail(request.Email),
    Times.Once());
```

O exemplo pressupõe acesso ao IUserReadOnlyRepository injetado no use case. O helper atual devolve somente RegisterUserUseCase, de modo que seria necessário ajustar a preparação para manter essa referência disponível.

### Verificar que a persistência não é acionada

Como o cadastro deve ser rejeitado antes das operações de escrita, uma assertion de interação poderia verificar:

```csharp
Mock.Get(writeRepository).Verify(
    repository => repository.Add(It.IsAny<User>()),
    Times.Never());

Mock.Get(unitOfWork).Verify(
    unitOfWork => unitOfWork.Commit(),
    Times.Never());
```

Essas verificações devem ser adicionadas somente quando correspondam ao contrato relevante da operação. Elas não fazem parte dos testes relatados pelo professor.

### Evitar dependência acidental do valor padrão

Em um projeto que exige maior explicitação do Arrange, o cenário de sucesso poderia configurar ReturnsAsync(false) de maneira intencional. O curso escolhe aproveitar o valor padrão Loose.

Se forem adicionados Setups amplos e específicos ao mesmo mock, é necessário cuidar da ordem e da sobreposição das configurações.

## 22. Exercícios de revisão

1. Por que um e-mail com formato válido ainda pode impedir um cadastro?
2. Qual condição do caso de uso é exercitada pelo teste de duplicidade?
3. Por que o mock do repositório retornava false nas aulas anteriores?
4. Qual a diferença entre It.IsAny<string>() e fornecer request.Email diretamente ao Setup?
5. Por que ReturnsAsync(true) é apropriado para Task<bool>?
6. Como reproduzir o mesmo retorno com Returns e Task.FromResult?
7. Por que o método auxiliar do builder retorna void, enquanto o método do repositório retorna Task<bool>?
8. O que o modificador readonly impede e o que ele permite na configuração do mock?
9. Qual a diferença entre string? e = null na assinatura de CreateUseCase?
10. Quais valores fazem String.IsNullOrWhiteSpace devolver true?
11. Por que o método Build é chamado depois da configuração?
12. Qual a diferença de tipo entre o builder e o objeto devolvido por Build?
13. Por que é importante passar o mesmo e-mail gerado no request para CreateUseCase?
14. O que ocorre se o argumento consultado não corresponder a nenhum Setup em um mock Loose?
15. Qual a diferença entre configurar um retorno com Setup e verificar uma interação com Verify?
16. Os três testes apresentados comprovam que a unicidade está garantida no MySQL? Justifique.

## 23. Resumo e mapa mental

```text
Teste de e-mail duplicado
  |
  +-- Request válido (Bogus)
  |
  +-- CreateUseCase(string? email = null)
  |     |
  |     +-- email ausente
  |     |     -> nenhum Setup adicional
  |     |     -> false no mock Loose
  |     |
  |     +-- email informado
  |           -> !IsNullOrWhiteSpace(email)
  |           -> builder.ExistsUserWithEmail(email)
  |
  +-- UserReadOnlyRepositoryBuilder
  |     +-- campo readonly Mock<T>
  |     +-- Setup com argumento específico
  |     +-- ReturnsAsync(true)
  |     +-- Build() -> mock.Object
  |
  +-- Execute(request)
  |     +-- validador real
  |     +-- consulta do e-mail ao mock
  |     +-- true -> erro de duplicidade
  |     +-- IsValid = false
  |     +-- ErrorOnValidationException
  |
  +-- Assert
        +-- await Should().ThrowAsync<TException>()
        +-- Where: exatamente um erro
        +-- mensagem EMAIL_ALREADY_REGISTERED
```

A principal evolução da aula é a configuração seletiva do comportamento de uma dependência. O mock deixa de ser tratado apenas como fornecedor de um valor fixo para qualquer argumento e passa a representar uma condição de negócio específica.

O builder de instância possibilita configurar o repositório antes de entregar sua implementação simulada. O parâmetro opcional de CreateUseCase permite reutilizar a composição das seis dependências nos cenários existentes.

Com isso, o curso encerra os três cenários principais de testes do RegisterUserUseCase: sucesso, nome vazio e e-mail duplicado.

## Referências e continuidade

- [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 171 — Testes do RegisterUserValidator](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 172 — Testes do PasswordValidator](172_FluentValidation_When_ApplyConditionTo_CurrentValidator_Testes_PasswordValidator_ValidationContext.md)
- [Aula 175 — Setup, Returns e It.IsAny](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Aula 176 — Builder de instância e caminho feliz](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md)
- [Aula 177 — ThrowAsync e assertions de exceções](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (leitura complementar)
- [Microsoft Learn — Argumentos nomeados e opcionais](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments) (leitura complementar)
- [Microsoft Learn — Tipos de referência anuláveis](https://learn.microsoft.com/pt-br/dotnet/csharp/nullable-references) (leitura complementar)
