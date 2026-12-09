# Aula 176 — Teste unitário do caminho feliz: RegisterUserUseCase, ReadOnlyRepositoryBuilder e depuração

> **Objetivo:** concluir a preparação das seis dependências do RegisterUserUseCase, compreender um builder com estado de instância, executar o primeiro teste de sucesso em modo de depuração e verificar o comportamento do caso de uso com AutoMapper real e cinco dependências simuladas.
>
> **Pré-requisitos:** [Aula 173 — Preparação do teste de Use Case](173_Testes_Unitarios_UseCases_RegisterUserUseCase_Async_Task_CreateUseCase_Mocks_Dependencias.md), [Aula 174 — MapperBuilder e mocks de persistência](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md), [Aula 175 — Setup, Returns e valores padrão](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md), [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md) e [Aula 171 — Builder de request](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md).
>
> **Fonte:** transcrição colada na mensagem, com aproximadamente 8min08s até o início da última fala. O professor apresenta o builder do repositório de leitura, completa CreateUseCase, executa o teste Success em debug, acompanha a validação e as dependências e relata que o teste ficou verde.
>
> **Fidelidade:** o código é reconstruído a partir da narração e das aulas anteriores; namespaces, grafia UserReadOnlyRepositoryBuilder e nomes de variáveis são reconstruções. A narração chama de propriedade o membro privado readonly _repository; o exemplo o representa como campo, coerentemente com a atribuição no construtor. Não houve Setup no repositório de leitura nesta gravação. Os valores literais da senha, do hash e do JWT não estão disponíveis; não são inventados como dados reais. O resultado aprovado é o relatado pelo professor, não uma execução independente dos exemplos deste resumo. Os testes de erro são anunciados, mas não implementados.

## 1. O que é o caminho feliz (happy path)?

O caminho feliz é o cenário em que os dados de entrada são válidos, as condições de negócio são satisfeitas e as operações necessárias terminam conforme o esperado.

No cadastro de usuários do CashFlow, o cenário de sucesso pressupõe:

- Nome, e-mail e senha válidos.
- Ausência de um usuário ativo com o mesmo e-mail.
- Mapeamento bem-sucedido do request para a entidade User.
- Fornecimento do resultado de hashing pelo serviço de senha.
- Solicitação de adição do usuário e de confirmação das mudanças.
- Fornecimento de um token.
- Retorno de um DTO de resposta com nome e token.

No teste unitário desenvolvido pelo professor, as operações de infraestrutura são simuladas. Portanto, a aprovação do caminho feliz não significa que ocorreu uma gravação efetiva no banco ou a emissão de um JWT assinado.

| Cenário | Expectativa |
|---|---|
| Request válido e e-mail disponível | Retorno normal da resposta |
| Request inválido | Exceção de validação |
| E-mail de usuário ativo já existente | Exceção de validação |

A aula concentra-se exclusivamente no primeiro cenário. Os dois caminhos de erro ficam para a próxima gravação.

## 2. Retomando a preparação das dependências

Nas aulas 174 e 175 foram preparadas cinco das seis dependências exigidas pelo construtor de RegisterUserUseCase.

A única pendência era IUserReadOnlyRepository, responsável por verificar, entre outras operações, a existência de um usuário com determinado e-mail.

| Dependência | Implementação utilizada no teste | Papel |
|---|---|---|
| IMapper | AutoMapper real | Mapear a requisição em entidade |
| IPasswordEncryptor | Mock | Fornecer uma string representando o hash |
| IUserReadOnlyRepository | Mock criado nesta aula | Informar se o e-mail já está cadastrado |
| IUserWriteOnlyRepository | Mock | Simular a solicitação de escrita |
| IAccessTokenGenerator | Mock | Fornecer o token fixo |
| IUnitOfWork | Mock | Simular a confirmação das alterações |

O caso de uso é sempre real: é precisamente o objeto cujo comportamento se pretende testar.

```text
Teste Success()
        |
        v
RegisterUserUseCase (real)
        |
        +-- IMapper (real)
        +-- IPasswordEncryptor (mock)
        +-- IUserReadOnlyRepository (mock)
        +-- IUserWriteOnlyRepository (mock)
        +-- IAccessTokenGenerator (mock)
        +-- IUnitOfWork (mock)
```

Não é necessário inicializar o contêiner da API nem conectar ao MySQL para executar esse cenário.

## 3. O contrato do repositório de leitura

O fluxo de validação precisa descobrir se o e-mail fornecido no cadastro já pertence a um usuário ativo.

A assinatura estudada anteriormente pode ser representada pelo fragmento:

```csharp
Task<bool> ExistsUserWithEmail(string email);
```

Esse método faz parte de IUserReadOnlyRepository; a interface possui outras responsabilidades estudadas em aulas anteriores, que não são reproduzidas neste fragmento.

A diferença entre esse método e os métodos simulados na aula 174 é o resultado de negócio.

| Método | Tipo de retorno | Informação produzida |
|---|---|---|
| Add(User user) | Task | Conclusão da operação |
| Commit() | Task | Conclusão da operação |
| ExistsUserWithEmail(string email) | Task<bool> | Indicação da existência do usuário |

A consulta é assíncrona, mas o resultado obtido depois de await é um bool.

```csharp
bool emailExists =
    await _userReadOnlyRepository.ExistsUserWithEmail(request.Email);
```

Se o retorno for true, o fluxo deverá tratar a duplicidade. Se for false e as demais regras estiverem satisfeitas, o cadastro poderá prosseguir.

Nesta aula, o mock será criado sem Setup. A consequência desse detalhe é explicada na seção 7.

## 4. Implementando UserReadOnlyRepositoryBuilder

O professor apresenta um builder diferente dos anteriores. Em vez de um método estático que cria, configura e retorna um mock de uma só vez, ele conserva o Mock<T> em um campo de instância.

Reconstrução:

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

    public IUserReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

A organização lógica dos arquivos de teste passa a incluir:

```text
CommonTestUtilities/
  Repositories/
    UnitOfWorkBuilder.cs
    UserWriteOnlyRepositoryBuilder.cs
    UserReadOnlyRepositoryBuilder.cs
  Mapper/
    MapperBuilder.cs
  ... builders de token, senha e request

UseCases.Test/
  Users/
    Register/
      RegisterUserUseCaseTest.cs
```

A aula não mostra a implementação de métodos adicionais de configuração nesse builder. O professor explica que a estrutura foi escolhida para preparar os testes de erro futuros.

### O campo _repository

```csharp
private readonly Mock<IUserReadOnlyRepository> _repository;
```

Esse membro guarda o objeto utilizado para administrar a simulação.

Seu tipo é Mock<IUserReadOnlyRepository>, e não IUserReadOnlyRepository.

A interface será disponibilizada somente quando o builder retornar _repository.Object.

### O construtor

```csharp
public UserReadOnlyRepositoryBuilder()
{
    _repository = new Mock<IUserReadOnlyRepository>();
}
```

Cada nova instância do builder recebe um novo objeto Mock<IUserReadOnlyRepository>.

O construtor não consulta o banco nem chama a implementação real da Infrastructure.

### O método Build

```csharp
public IUserReadOnlyRepository Build()
{
    return _repository.Object;
}
```

Build devolve o objeto simulado que implementa o contrato exigido pelo use case.

Observe que, nesta versão, Build não cria outro Mock<T>. Ele retorna o objeto associado ao mock já armazenado no builder.

## 5. Entendendo private, readonly e estado de instância

A escolha de um campo private readonly permite que o builder mantenha sua configuração internamente.

| Elemento | Finalidade |
|---|---|
| private | Restringe o acesso direto ao campo à própria classe |
| readonly | Restringe a atribuição do campo à declaração ou aos construtores apropriados |
| Mock<IUserReadOnlyRepository> | Tipo do objeto que administra a simulação |
| _repository | Nome do campo, seguindo a convenção de sublinhado para campos privados |

**Precisão técnica:** readonly não torna o objeto referenciado imutável.

Depois de inicializar o campo no construtor, não é permitido reatribuir _repository em um método comum. Entretanto, os métodos do próprio objeto Mock<T>, como Setup, continuam podendo modificar suas configurações.

Exemplo complementar:

```csharp
public void Configure()
{
    // A referência permanece a mesma;
    // o comportamento do mock pode ser configurado.
    _repository
        .Setup(repository =>
            repository.ExistsUserWithEmail(It.IsAny<string>()))
        .ReturnsAsync(true);
}
```

Esse método não foi implementado na gravação. Serve para demonstrar por que readonly é compatível com um builder configurável.

Também não se deve confundir três conceitos diferentes:

- Campo readonly: restrição de atribuição da referência.
- Interface ReadOnlyRepository: contrato de operações de leitura.
- Objeto imutável: objeto cujo estado não pode ser alterado após sua construção.

O fato de o repositório representar operações de leitura não é a razão técnica para o campo ser readonly.

## 6. Builder estático versus builder de instância

Nas aulas anteriores, os builders mais simples seguiam a estrutura abaixo.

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

A chamada é feita diretamente pelo nome da classe:

```csharp
var unitOfWork = UnitOfWorkBuilder.Build();
```

Na aula atual, UserReadOnlyRepositoryBuilder não utiliza um Build estático.

```csharp
var readRepository =
    new UserReadOnlyRepositoryBuilder().Build();
```

A expressão equivale a duas etapas:

```csharp
var builder = new UserReadOnlyRepositoryBuilder();
var readRepository = builder.Build();
```

Na primeira etapa, o construtor inicializa o campo _repository. Na segunda, Build devolve o objeto simulado.

| Aspecto | Builder estático simples | Builder de instância apresentado |
|---|---|---|
| Chamada | Classe.Build() | new Classe().Build() |
| Localização do mock | Variável local de Build | Campo da instância |
| Criação do mock | A cada chamada a Build, no exemplo | A cada new do builder |
| Configuração em etapas | Possível por argumentos ou outra estratégia | Pode ser distribuída em métodos da mesma instância |
| Reuso da configuração | Depende do desenho adotado | A mesma instância conserva o mock |

**Complemento:** um método estático também pode receber parâmetros de configuração e construir mocks diferentes. Um builder de instância não é uma exigência do Moq. A escolha do curso prepara um formato extensível, no qual o teste poderá configurar a mesma dependência antes de chamar Build.

Tampouco é necessário manter estado global. Criar uma nova instância do builder para cada cenário ajuda a impedir que configurações de um teste interfiram em outro.

## 7. Por que o mock devolve false mesmo sem Setup?

O professor não configura explicitamente o método ExistsUserWithEmail nesta aula.

Na configuração Loose padrão do Moq, uma chamada sem Setup correspondente recebe um valor fornecido pelo mecanismo de valores padrão da biblioteca.

Para um método Task<bool>, versões modernas do Moq fornecem uma tarefa com o resultado padrão do bool, que é false.

```csharp
var readRepository =
    new UserReadOnlyRepositoryBuilder().Build();

bool exists = await readRepository
    .ExistsUserWithEmail("usuario@example.com");

// Resultado esperado neste cenário: false.
```

O professor confirma o retorno false durante a depuração.

É importante distinguir:

```csharp
default(bool)       // false
default(Task<bool>) // null, por ser um tipo de referência
```

O retorno do mock não é simplesmente default(Task<bool>). O Moq, em seu comportamento padrão usual, fornece uma tarefa concluída com o resultado padrão apropriado para o tipo interno.

```text
Chamada de ExistsUserWithEmail
          |
          v
Existe Setup correspondente? -- Não
          |
          v
Provedor padrão de valores do Moq
          |
          v
Task<bool> com resultado false
          |
         await
          |
          v
false
```

Isso é coerente com o cenário de sucesso, pois o caso de uso precisa receber a informação de que não existe um usuário ativo com aquele e-mail.

**Limite:** esse false não resulta de uma consulta ao banco. É um valor gerado pelo mecanismo da biblioteca. Ele não comprova que o e-mail está disponível em produção.

**Complemento:** em um mock Strict, a ausência de Setup correspondente pode provocar uma exceção em vez de retornar false. O resultado depende da versão e da configuração do Moq.

## 8. Configuração implícita versus configuração explícita

O professor aproveita o valor padrão para demonstrar o caminho feliz sem escrever Setup.

Uma alternativa complementar, não realizada nesta gravação, é explicitar o resultado desejado:

```csharp
var mock = new Mock<IUserReadOnlyRepository>();

mock.Setup(repository =>
        repository.ExistsUserWithEmail(It.IsAny<string>()))
    .ReturnsAsync(false);
```

A vantagem dessa abordagem é comunicar no próprio teste que a ausência de duplicidade é uma condição intencional.

| Estratégia | Consequência |
|---|---|
| Não configurar o retorno | Aproveita o comportamento padrão e reduz o código |
| Configurar ReturnsAsync(false) | Torna a condição de sucesso explícita |
| Configurar ReturnsAsync(true) | Permite preparar o cenário de e-mail duplicado |

Esses exemplos não devem ser confundidos com o código do professor, que conserva o builder sem Setup nesta aula.

A próxima gravação deverá explicar como configurar o repositório para produzir o comportamento adequado aos testes de erro.

## 9. Concluindo CreateUseCase

A nova dependência ocupa o único argumento que permanecia null.

Reconstrução consolidada com base nas aulas 174–176:

```csharp
private RegisterUserUseCase CreateUseCase()
{
    var mapper = MapperBuilder.Build();
    var unitOfWork = UnitOfWorkBuilder.Build();
    var writeRepository = UserWriteOnlyRepositoryBuilder.Build();
    var passwordEncryptor = PasswordEncryptorBuilder.Build();
    var tokenGenerator = JwtTokenGeneratorBuilder.Build();

    var readRepository =
        new UserReadOnlyRepositoryBuilder().Build();

    return new RegisterUserUseCase(
        mapper,
        passwordEncryptor,
        readRepository,
        writeRepository,
        tokenGenerator,
        unitOfWork);
}
```

As seis dependências agora estão preenchidas.

A ordem dos argumentos do construtor segue a identificação consolidada nas aulas anteriores. A ordem de declaração das variáveis locais pode variar, desde que sejam inicializadas antes da utilização e passadas às posições corretas.

O caso de uso continua sendo instanciado manualmente. Isso é injeção de dependência por construtor, mesmo sem utilizar o contêiner de serviços da aplicação.

A estrutura de CreateUseCase evita duplicar a composição das dependências em cada teste.

## 10. O teste Success completo

Com CreateUseCase preparado, o professor executa o teste desenvolvido originalmente na aula 173.

Reconstrução da classe de teste:

```csharp
using FluentAssertions;
using Xunit;
// Importar os namespaces dos builders e do use case.

public class RegisterUserUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        // Arrange
        var request = RequestRegisterUserJsonBuilder.Build();
        var useCase = CreateUseCase();

        // Act
        var result = await useCase.Execute(request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
        result.Token.Should().NotBeNullOrWhiteSpace();
    }

    private RegisterUserUseCase CreateUseCase()
    {
        var mapper = MapperBuilder.Build();
        var unitOfWork = UnitOfWorkBuilder.Build();
        var writeRepository = UserWriteOnlyRepositoryBuilder.Build();
        var passwordEncryptor = PasswordEncryptorBuilder.Build();
        var tokenGenerator = JwtTokenGeneratorBuilder.Build();

        var readRepository =
            new UserReadOnlyRepositoryBuilder().Build();

        return new RegisterUserUseCase(
            mapper,
            passwordEncryptor,
            readRepository,
            writeRepository,
            tokenGenerator,
            unitOfWork);
    }
}
```

### Arrange

Prepara a entrada e as dependências necessárias à execução.

O RequestRegisterUserJsonBuilder, baseado em Bogus, produz um request que deve satisfazer as regras de validação do cadastro. O professor observa um nome fictício Grace, um e-mail e uma senha durante a depuração.

A entrada específica pode variar a cada geração. Por isso, o teste compara o resultado ao próprio request, e não ao nome Grace codificado manualmente.

### Act

```csharp
var result = await useCase.Execute(request);
```

Executa a operação real do caso de uso. O await aguarda a conclusão da tarefa e disponibiliza a resposta.

### Assert

```csharp
result.Should().NotBeNull();
result.Name.Should().Be(request.Name);
result.Token.Should().NotBeNullOrWhiteSpace();
```

Verifica as três expectativas de sucesso definidas na aula 173.

O método é async Task para permitir que o executor de testes acompanhe a conclusão e as exceções da operação assíncrona.

## 11. Executando o teste em modo de depuração

O professor utiliza um breakpoint e inicia a depuração do teste no Visual Studio.

A narração menciona o atalho Ctrl+R, Ctrl+T para executar o teste com debug, conforme o ambiente apresentado.

| Recurso | Finalidade |
|---|---|
| Breakpoint | Interromper a execução ao atingir uma linha selecionada |
| F10 (Step Over) | Executar a instrução sem entrar normalmente nos detalhes do método chamado |
| F11 (Step Into) | Entrar no método chamado, quando possível |
| F5 (Continue) | Continuar a execução até o próximo ponto de interrupção ou término |
| Inspeção de variáveis | Observar valores, tipos e objetos durante a pausa |

Os atalhos podem variar conforme a versão, o perfil de teclado e a configuração do Visual Studio.

A depuração não substitui as assertions. Ela ajuda a compreender por que um teste passa ou falha; as assertions estabelecem condições verificadas automaticamente a cada execução.

O professor acompanha o código desde a geração do request até a devolução da resposta.

## 12. Acompanhando a execução: geração do request e criação do use case

Primeiro, a execução é interrompida no teste.

Ao avançar sobre a construção do request, o professor inspeciona os dados fictícios produzidos pelo builder.

Em seguida, utiliza F11 para entrar em CreateUseCase e acompanha:

1. A criação do mapper real.
2. A criação do mock de IUnitOfWork.
3. A criação do mock do repositório de escrita.
4. A criação do mock do serviço de senha.
5. A criação do mock do gerador de tokens.
6. A criação do mock do repositório de leitura.
7. A construção do RegisterUserUseCase.

A sequência de criação mostra que todas as dependências estão disponíveis antes da execução da regra de negócio.

No depurador, o professor também identifica que o repositório de leitura recebido pelo use case é um objeto simulado.

## 13. Acompanhando Validate: validação real e consulta simulada

Após entrar em Execute com F11, o professor acompanha a chamada ao método de validação.

O validador do request é uma implementação real utilizada pelo caso de uso.

O resultado inicial observado possui IsValid igual a true, indicando que as regras de entrada foram satisfeitas.

A seguir, a lógica consulta a existência de um usuário ativo com o e-mail recebido.

```csharp
var emailExists =
    await _userReadOnlyRepository.ExistsUserWithEmail(request.Email);
```

O mock não possui Setup para essa chamada. Conforme explicado anteriormente, o resultado booleano observado no debugger é false.

O fluxo conceitual é:

```text
Validate(request)
      |
      +-- Executa o validador real
      |       |
      |       +-- IsValid = true
      |
      +-- Consulta o repositório de leitura simulado
      |       |
      |       +-- emailExists = false
      |
      +-- Não acrescenta erro de duplicidade
      |
      +-- Não lança exceção de validação
      |
      v
Continua Execute
```

A representação acima descreve o comportamento narrado; não reproduz literalmente a estrutura completa do método privado Validate.

O resultado final da validação permanece válido. A execução prossegue para o mapeamento da entidade.

**Ponto importante:** o teste passa por uma validação real, mas a informação sobre duplicidade é simulada. O resultado não demonstra que a consulta implementada com EF Core está correta.

## 14. Acompanhando o mapeamento e o hashing

O professor observa a entidade User depois da chamada ao mapper.

```csharp
var user = _mapper.Map<User>(request);
```

Como o IMapper é real e utiliza o Profile AutoMapping da aplicação, os campos mapeados são preenchidos de acordo com sua configuração.

O nome e o e-mail são inspecionados durante o debug.

A seguir, o use case solicita ao serviço de senha o resultado de Encrypt:

```csharp
user.Password =
    _passwordEncryptor.Encrypt(request.Password);
```

O PasswordEncryptorBuilder da aula 175 havia configurado uma resposta fixa para qualquer string:

```csharp
mock.Setup(encryptor =>
        encryptor.Encrypt(It.IsAny<string>()))
    .Returns("hash-ficticio-para-teste");
```

O valor literal acima é apenas ilustrativo. O professor confirma que o valor observado na entidade é aquele que configurou no mock, mas a transcrição não revela seu conteúdo.

Em outras palavras, a atribuição no caso de uso ocorre realmente. O cálculo criptográfico, porém, não é realizado pelo BCrypt nesse teste.

O nome Encrypt é preservado conforme o contrato do curso. Tecnicamente, o serviço real utiliza hashing de senhas, não criptografia reversível.

## 15. Acompanhando o identificador, a persistência e a resposta

Depois do hashing simulado, o professor observa a criação de um novo identificador de usuário.

A operação real estudada anteriormente pode ser representada por:

```csharp
user.UserIdentifier = Guid.NewGuid();
```

Em seguida, o fluxo chama os serviços de escrita e unidade de trabalho:

```csharp
await _userWriteOnlyRepository.Add(user);
await _unitOfWork.Commit();
```

Ambas as dependências são mocks. Seus métodos assíncronos não precisam executar o banco para permitir a continuidade do teste.

O fluxo de resposta utiliza o nome do usuário e o gerador de tokens simulado.

```csharp
return new ResponseRegisteredUserJson
{
    Name = user.Name,
    Token = _tokenGenerator.Generate(user)
};
```

A grafia do DTO é a adotada nos resumos anteriores; o trecho representa a lógica do retorno, não uma cópia do código-fonte visível na gravação.

O token fornecido é o valor fixo preparado anteriormente pelo professor, copiado de um exemplo do site JWT.io.

Sua validade criptográfica não é verificada. Também não há evidência de geração dinâmica do token durante o teste.

## 16. Fluxo completo: o que é real e o que é simulado?

```text
RequestRegisterUserJsonBuilder.Build()
    |
    v
RegisterUserUseCase.Execute(request) [real]
    |
    +-- RegisterUserValidator [real]
    |       -> IsValid = true
    |
    +-- ExistsUserWithEmail [mock]
    |       -> false
    |
    +-- AutoMapper [real]
    |       -> entidade User
    |
    +-- Encrypt [mock]
    |       -> hash fictício fixo
    |
    +-- Guid.NewGuid() [real]
    |       -> identificador
    |
    +-- Add [mock]
    +-- Commit [mock]
    |
    +-- Generate [mock]
    |       -> token fixo
    |
    v
ResponseRegisteredUserJson [real]
    |
    v
Assertions do teste
```

| Etapa | Real ou simulada? |
|---|---|
| Execução da regra de negócio | Real |
| Validação do request | Real |
| Consulta de duplicidade | Simulada |
| Mapeamento das propriedades | Real |
| Hashing criptográfico | Simulado |
| Geração do identificador | Real |
| Gravação e confirmação no banco | Simuladas |
| Emissão de JWT | Simulada |
| Construção do DTO de resposta | Real |

O cenário combina componentes locais reais e test doubles. Essa é a estratégia adotada pelo professor para o escopo do teste unitário do caso de uso.

## 17. Verificando as assertions e o resultado verde

Ao retornar do método Execute, o professor observa as três verificações do teste.

### A resposta não é nula

```csharp
result.Should().NotBeNull();
```

Confirma que o caso de uso devolveu uma instância de resposta.

### O nome corresponde à entrada

```csharp
result.Name.Should().Be(request.Name);
```

Na execução demonstrada, o nome gerado pelo builder é Grace e o nome devolvido também é Grace.

O teste compara os valores dinamicamente e não depende de um nome fixo gerado pelo Bogus.

### O token está preenchido

```csharp
result.Token.Should().NotBeNullOrWhiteSpace();
```

A assertion falharia se o token fosse null, vazio ou composto exclusivamente por espaços em branco.

O token de exemplo configurado no mock satisfaz essa condição.

| Assertion | Resultado relatado |
|---|---|
| Resposta não nula | Aprovada |
| Nome igual ao request | Aprovada |
| Token não nulo, vazio ou branco | Aprovada |

Depois de continuar a execução com F5, o professor relata que o indicador do teste fica verde.

Esse é o primeiro cenário completo de sucesso do RegisterUserUseCase demonstrado no curso. Diferentemente das aulas 173–175, todas as dependências foram fornecidas e a execução foi relatada como bem-sucedida.

## 18. O que o teste aprovado demonstra — e o que não demonstra

O indicador verde confirma que o teste executado satisfez suas assertions, sem falha inesperada.

Entretanto, o escopo das conclusões deve corresponder ao escopo das verificações.

| Conclusão | Sustentada pelo teste apresentado? |
|---|---|
| O use case devolveu uma resposta não nula | Sim |
| O nome da resposta correspondeu ao request | Sim |
| O token da resposta contém algum texto não branco | Sim |
| A entrada demonstrada percorreu o caminho feliz | Sim |
| O usuário foi realmente persistido no MySQL | Não |
| A consulta de duplicidade do EF Core funciona | Não |
| O BCrypt produziu um hash válido | Não |
| O JWT foi assinado e possui claims corretas | Não |
| Add e Commit foram chamados exatamente uma vez | Não verificado por assertions específicas |
| O caso de uso rejeita todos os requests inválidos | Ainda não verificado neste teste |

O debugger mostra o percurso de uma execução, mas o código de teste atual não contém assertions automáticas sobre cada chamada observada.

Um teste pode permanecer verde mesmo se uma implementação futura modificar uma parte do fluxo que não afete as três condições verificadas.

### Complemento: fortalecendo a cobertura sem confundir responsabilidades

Se o contrato do use case exigir que Add e Commit sejam chamados exatamente uma vez, podemos conservar ou recuperar os mocks para verificar suas interações.

```csharp
// Após Execute, supondo acesso aos objetos utilizados no teste:
Mock.Get(writeRepository).Verify(
    repository => repository.Add(It.IsAny<User>()),
    Times.Once());

Mock.Get(unitOfWork).Verify(
    repository => repository.Commit(),
    Times.Once());
```

Os fragmentos pressupõem que writeRepository e unitOfWork sejam objetos criados pelo Moq e estejam acessíveis no teste. A estrutura atual de CreateUseCase devolve apenas o caso de uso; para utilizar essas verificações, seria necessário expor ou conservar as referências de maneira adequada.

Também seria possível verificar a entidade encaminhada a Add com um matcher It.Is<User>(...), quando seus campos fazem parte do comportamento a ser comprovado.

Esses exemplos não foram implementados nesta gravação.

Não é necessário verificar todos os detalhes internos indiscriminadamente. Assertions de interação devem expressar exigências relevantes do comportamento e não impedir refatorações legítimas.

## 19. Preparação para os testes de erro

No encerramento, o professor identifica dois caminhos que pretende testar em seguida:

1. O validador retorna erros de entrada.
2. A consulta de existência retorna true, sinalizando e-mail duplicado.

O builder de instância apresentado nesta aula prepara a possibilidade de configurar o comportamento do mesmo mock antes de obter seu Object.

### Antecipação complementar: configuração por cenário

Uma possível extensão futura seria:

```csharp
public void ConfigureEmailAsExisting(string email)
{
    _repository.Setup(repository =>
            repository.ExistsUserWithEmail(email))
        .ReturnsAsync(true);
}
```

O teste poderia criar o builder, configurá-lo para o e-mail desejado e depois chamar Build.

Essa é apenas uma demonstração do benefício do estado de instância, não uma previsão da implementação exata da próxima aula.

### Antecipação complementar: exceptions assíncronas

Quando o comportamento esperado é lançar uma exceção, a assertion de sucesso muda.

Exemplo ilustrativo com xUnit:

```csharp
await Assert.ThrowsAsync<ErrorOnValidationException>(
    () => useCase.Execute(request));
```

O exemplo pressupõe que o request e as dependências tenham sido preparados para produzir a exceção de validação estudada anteriormente.

O professor não demonstra essa sintaxe nesta gravação. A implementação dos testes de erro, suas configurações e assertions específicas ficam pendentes.

## 20. Revisão e exercícios

1. O que significa happy path em um teste de caso de uso?
2. Quais são as seis dependências de RegisterUserUseCase? Quais são reais e quais são simuladas?
3. Qual a diferença entre Mock<IUserReadOnlyRepository> e IUserReadOnlyRepository?
4. Por que o builder atual inicializa _repository no construtor?
5. O modificador readonly impede que Setup altere a configuração do mock? Justifique.
6. Diferencie um método Build estático de um Build de instância.
7. Por que ExistsUserWithEmail retorna false mesmo sem Setup na execução demonstrada?
8. Qual a diferença entre default(bool) e default(Task<bool>)?
9. Qual é a finalidade de F10 e F11 durante a depuração?
10. Por que a assertion compara result.Name com request.Name, em vez de um nome fixo?
11. O teste verde garante que o usuário foi gravado no banco? Explique.
12. Um token não vazio comprova a validade de um JWT? Explique.
13. Quais são os dois cenários de erro anunciados para a próxima aula?
14. Como a manutenção de um Mock<T> em um campo de instância pode ajudar a configurar diferentes cenários?

## 21. Resumo e mapa mental

```text
Teste unitário do RegisterUserUseCase
  |
  +-- UserReadOnlyRepositoryBuilder
  |     +-- campo private readonly Mock<T>
  |     +-- construtor inicializa o mock
  |     +-- Build() de instância
  |     +-- devolve _repository.Object
  |     +-- sem Setup: consulta retorna false
  |
  +-- CreateUseCase()
  |     +-- 6 dependências fornecidas
  |     +-- 1 dependência real (mapper)
  |     +-- 5 dependências simuladas
  |
  +-- Success()
  |     +-- Arrange: request e use case
  |     +-- Act: await Execute(request)
  |     +-- Assert: resposta, nome e token
  |
  +-- Debug
  |     +-- F10: avançar sobre instrução
  |     +-- F11: entrar no método
  |     +-- F5: continuar
  |
  +-- Resultado relatado: teste aprovado
  |
  +-- Próxima aula
        +-- Request inválido
        +-- E-mail duplicado
        +-- Testes de exceções
```

A aula conclui a preparação iniciada na aula 173 e demonstra a execução bem-sucedida do primeiro teste do caminho feliz. O ponto novo de arquitetura de testes é o builder de instância, que preserva um mock para permitir configurações posteriores. O teste verifica a resposta pública do caso de uso, sem exigir uma operação real de persistência, hashing ou emissão de JWT.

## Referências e continuidade

- [Aula 75 — Primeiro teste unitário, AAA e debug](75_Primeiro_teste_unitario_xUnit_Fact_AAA_Assert_True_e_debug.md)
- [Aula 104 — Tasks, async e await](104_Tasks_Programacao_Assincrona_async_await_TaskDelay_e_Task_de_T.md)
- [Aula 159 — E-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 173 — Preparação do teste de Use Case](173_Testes_Unitarios_UseCases_RegisterUserUseCase_Async_Task_CreateUseCase_Mocks_Dependencias.md)
- [Aula 174 — MapperBuilder e primeiros mocks](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md)
- [Aula 175 — Setup, Returns e valores padrão](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (leitura complementar)
- [Microsoft Learn — readonly](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/keywords/readonly) (leitura complementar)
