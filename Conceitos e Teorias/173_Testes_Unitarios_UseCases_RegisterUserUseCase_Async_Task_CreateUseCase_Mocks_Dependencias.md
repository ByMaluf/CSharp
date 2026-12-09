# Aula 173 — Testes unitários de Use Cases: async Task, CreateUseCase, dependências reais e mocks

> **Objetivo:** iniciar os testes de regras de negócio, preparar um projeto xUnit, escrever as assertions do cenário de sucesso do RegisterUserUseCase e entender por que suas dependências devem ser fornecidas de maneira controlada.
>
> **Pré-requisitos:** [Aula 160 — Persistência de usuários](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md), [Aula 165 — Emissão do JWT no cadastro](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md), [Aula 171 — Builder e testes de validadores](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md) e [Aula 172 — Conclusão dos testes de validadores](172_FluentValidation_When_ApplyConditionTo_CurrentValidator_Testes_PasswordValidator_ValidationContext.md).
>
> **Fonte:** transcrição de aproximadamente 12min58s (início da última fala), 317 linhas, conferida no TXT enviado. O professor cria o projeto de testes de Use Cases, organiza a classe RegisterUserUseCaseTest, prepara um Fact assíncrono e uma função auxiliar CreateUseCase. Identifica as seis dependências do construtor e explica a diferença entre utilizar componentes reais e substitutos de teste. Deixa a criação das dependências e dos mocks para a próxima aula.
>
> **Fidelidade:** nomes de classes e métodos narrados são preservados; a grafia UseCases.Test, os namespaces, os nomes de variáveis e a ordem dos argumentos do construtor são reconstruções baseadas no padrão anterior. A última versão do teste apresentada não está compilável porque CreateUseCase ainda não fornece as seis dependências obrigatórias. Não houve execução ou aprovação demonstrada de um teste de use case nesta aula. Os exemplos de doubles manuais, estratégias de assertions adicionais e matriz de cenários são complementos didáticos, não código executado pelo professor. Nenhum fragmento C# foi compilado independentemente.

## 1. Dos testes de validadores aos testes de regras de negócio

As aulas 171 e 172 testaram as regras de nome, e-mail e senha em RegisterUserValidator e PasswordValidator.

Agora o foco muda: o caso de uso de cadastro coordena diversas operações e depende de outros componentes.

| Unidade | Pergunta que o teste deve responder |
|---|---|
| RegisterUserValidator | O request satisfaz as regras de validação? |
| PasswordValidator | A senha satisfaz as condições previstas? |
| RegisterUserUseCase | O fluxo de cadastro se comporta corretamente em cada cenário? |
| UserRepository | As consultas e gravações funcionam com o mecanismo de persistência? |
| API completa | A requisição HTTP produz o resultado esperado com os componentes integrados? |

Um validador pode estar correto, mas o caso de uso ainda pode falhar por não chamar o repositório, não atribuir o identificador, não tratar e-mail duplicado ou não preencher o token da resposta.

O professor anuncia a intenção de testar todos os use cases, cobrindo sucessos e erros. Nesta gravação, começa pelo cadastro de usuários, sem concluir a infraestrutura do teste.

## 2. Criar um projeto xUnit específico para Use Cases

No Visual Studio, o professor clica com o botão direito na pasta de testes da solução e seleciona Add > New Project.

Seleciona o template xUnit Test Project, atribui o nome narrado como UseCases.Teste (aqui representado por UseCases.Test) e escolhe a pasta de testes do CashFlow. Confere a localização antes de criar o projeto.

Em seguida:

1. Exclui a classe de exemplo UnitTest1.
2. Adiciona Project Reference para CashFlow.Application.
3. Adiciona Project Reference para CommonTestUtilities.
4. Abre Manage NuGet Packages, aba Browse, e instala FluentAssertions.

O projeto Application fornece o caso de uso. CommonTestUtilities disponibiliza os builders e utilitários compartilhados entre testes. FluentAssertions fornece as extensões de assertions.

A versão dos pacotes e do TargetFramework não é lida na narração. Utilizar as versões compatíveis com a solução existente.

### Alternativa por CLI — complemento

Os comandos abaixo representam a mesma ideia, mas não foram executados pelo professor. Os caminhos são ilustrativos e devem ser ajustados ao diretório real da solução:

```sh
dotnet new xunit -n UseCases.Test -o tests/UseCases.Test
dotnet add tests/UseCases.Test reference src/CashFlow.Application
dotnet add tests/UseCases.Test reference tests/CommonTestUtilities
dotnet add tests/UseCases.Test package FluentAssertions
```

O template pode exigir configuração adicional, inclusive inclusão na solução e escolha de framework. Não criar projetos duplicados se o projeto de testes já existe.

## 3. Organização dos arquivos

O professor espelha a organização da Application: Users/Register. Como o projeto já é específico de use cases, não cria outra pasta UseCases dentro dele.

Estrutura lógica reconstruída:

```text
CashFlow.Application/
  UseCases/
    Users/
      Register/
        RegisterUserUseCase.cs

tests/
  CommonTestUtilities/
    ... RequestRegisterUserJsonBuilder.cs

  UseCases.Test/
    Users/
      Register/
        RegisterUserUseCaseTest.cs
```

O nome da classe de teste segue o nome da unidade testada, acrescentando Test.

O professor altera o modificador de internal para public e remove os usings não utilizados com o atalho Ctrl+R, Ctrl+G, conforme seu perfil do Visual Studio.

Organizar os testes de maneira semelhante ao código de produção facilita localizar a cobertura de cada funcionalidade. Essa é uma convenção organizacional, não um requisito do xUnit.

## 4. Por que o teste deve retornar Task?

O professor começa com uma função de sucesso síncrona, mas verifica que Execute é assíncrono.

```csharp
[Fact]
public async Task Success()
{
    // Arrange, Act e Assert.
}
```

[Fact] marca o método como um teste individual. async permite utilizar await; Task representa a conclusão assíncrona do teste.

O método testado retorna Task<ResponseRegisteredUserJson>, usando a grafia adotada nas aulas anteriores. O await recupera o DTO após a conclusão da operação.

```csharp
var result = await useCase.Execute(request);
```

Sem await, result seria a tarefa, e não a resposta de cadastro. Também seria possível deixar a operação terminar depois de o teste concluir, caso ela fosse iniciada e ignorada.

Não utilizar async void para esse teste. Retornar Task permite ao executor acompanhar a conclusão e capturar falhas assíncronas de forma apropriada. Evitar bloquear com .Result ou .Wait() quando await pode ser utilizado.

O professor ressalta que uma exceção inesperada durante Execute fará o teste de sucesso falhar. Nos testes de erro futuros, será necessário verificar que a exceção esperada é lançada.

## 5. Arrange: reutilizar os dados de teste

O padrão Arrange–Act–Assert estudado anteriormente continua válido:

| Etapa | Responsabilidade |
|---|---|
| Arrange | Preparar o request, o caso de uso e suas dependências |
| Act | Executar o método a testar |
| Assert | Verificar o resultado e, quando necessário, as interações |

O professor reutiliza o builder preparado na aula 171:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();
```

O método cria um request com nome, e-mail e senha fictícios, adequados às regras atuais de cadastro.

Isso evita repetir a criação do DTO em cada teste e mantém a preparação dos dados centralizada.

O builder resolve somente a criação dos dados. Ele não cria automaticamente os seis serviços necessários ao RegisterUserUseCase.

Para testar entradas inválidas, poderá ser utilizado o mesmo builder e modificada uma propriedade específica, preservando as demais.

## 6. Act: testar a operação pública Execute

O método público do caso de uso é o ponto de entrada escolhido pelo professor.

```csharp
var result = await useCase.Execute(request);
```

A implementação desenvolvida nas aulas anteriores realiza, conceitualmente:

```text
Execute(request)
    -> validar request
    -> consultar existência do e-mail
    -> mapear request para User
    -> gerar hash da senha
    -> atribuir UserIdentifier
    -> adicionar usuário ao repositório
    -> confirmar alterações com Unit of Work
    -> gerar JWT
    -> devolver nome e token
```

O teste de use case deve observar o comportamento público dessa sequência.

**Complemento:** não é necessário tornar o método privado Validate público apenas para testá-lo. Seu comportamento pode ser exercitado por Execute com requests válidos e inválidos. Os validadores específicos já possuem testes próprios.

Testar um método público não significa que todos os caminhos internos sejam cobertos automaticamente. A cobertura depende dos cenários fornecidos.

## 7. Assert: verificar a resposta de sucesso

O professor define três verificações com FluentAssertions.

```csharp
result.Should().NotBeNull();

result.Name.Should().Be(request.Name);

result.Token.Should().NotBeNullOrWhiteSpace();
```

Namespace:

```csharp
using FluentAssertions;
```

### NotBeNull

Verifica que o caso de uso devolveu uma instância de resposta. Se a assertion falhar, o teste não deve prosseguir normalmente para as verificações seguintes.

Não é uma garantia de que todos os campos foram preenchidos.

### Be

Compara o valor de Name ao nome enviado no request.

O fluxo utiliza AutoMapper para transferir o nome do request para a entidade User e devolve o nome dessa entidade no DTO de resposta. A assertion verifica o resultado esperado desse encadeamento.

A forma correta no padrão utilizado é:

```csharp
result.Name.Should().Be(request.Name);
```

Não confundir com uma chamada a Equals que apenas retorna bool e cujo resultado pode ser ignorado. Uma comparação sem assertion não necessariamente causa falha no teste.

Alternativamente, um teste xUnit poderia usar Assert.Equal(request.Name, result.Name). O professor utiliza FluentAssertions por legibilidade e consistência.

### NotBeNullOrWhiteSpace

Exige que Token não seja null, vazio ou composto exclusivamente de espaços em branco.

| Token fictício | Assertion |
|---|---|
| null | Falha |
| "" | Falha |
| "   " | Falha |
| "token-de-teste" | Passa |

**Limite importante:** essa assertion não verifica assinatura, expiração, estrutura JWT ou claims. Mesmo uma string comum poderia passar. O objetivo atual é verificar que a resposta contém algum valor, não testar a implementação criptográfica do gerador.

Se for necessário validar o JWT real, escrever testes próprios para o serviço de tokens e para a autenticação HTTP.

## 8. CreateUseCase: centralizar a construção

Inicialmente, o professor tenta instanciar RegisterUserUseCase diretamente dentro do teste.

Como pretende escrever vários cenários de sucesso e erro, extrai a construção para um método privado chamado CreateUseCase.

```csharp
private RegisterUserUseCase CreateUseCase()
{
    return new RegisterUserUseCase();
}
```

**Atenção:** esse fragmento é intencionalmente incompleto. Não compila com o construtor existente, pois faltam seis argumentos. É precisamente o problema que o professor deixa para a próxima aula.

O benefício da extração é que cada teste pode solicitar a criação da unidade sem repetir toda a configuração.

```csharp
var useCase = CreateUseCase();
```

Cada chamada ao método cria uma nova instância quando utiliza new. Isso é diferente de reutilizar uma única instância compartilhada por todos os testes.

A fábrica auxiliar não garante, sozinha, que as dependências sejam independentes. Se ela compartilhar objetos mutáveis entre testes, ainda pode existir interferência. Preferir dependências novas ou adequadamente isoladas para cada cenário.

O professor utiliza um método privado; tornar o método static seria possível se não dependesse de estado da instância, mas não é uma mudança necessária para acompanhar o curso.

## 9. Esqueleto do teste apresentado na aula

A estrutura consolidada, ainda pendente de fornecer as dependências, é:

```csharp
using FluentAssertions;
using Xunit;

// Importar os namespaces do caso de uso e do builder.

public class RegisterUserUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        // Arrange
        var useCase = CreateUseCase();
        var request = RequestRegisterUserJsonBuilder.Build();

        // Act
        var result = await useCase.Execute(request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be(request.Name);
        result.Token.Should().NotBeNullOrWhiteSpace();
    }

    private RegisterUserUseCase CreateUseCase()
    {
        // INCOMPLETO: o construtor exige seis argumentos.
        return new RegisterUserUseCase();
    }
}
```

O Fact descreve o cenário desejado, mas ainda não pode ser executado com esse CreateUseCase.

Essa distinção é fundamental: escrever a expectativa de um teste não equivale a demonstrar que o teste passa. O professor identifica o erro de construção e encerra a aula antes de resolvê-lo.

## 10. As seis dependências do RegisterUserUseCase

O professor conta seis parâmetros no construtor. Com base nas aulas 158–165, são:

| Dependência | Finalidade no cadastro |
|---|---|
| IMapper | Mapear RequestRegisterUserJson para User |
| IPasswordEncryptor | Gerar o hash da senha |
| IUserReadOnlyRepository | Consultar se o e-mail já existe |
| IUserWriteOnlyRepository | Receber a entidade a adicionar |
| IUnitOfWork | Confirmar as alterações |
| IAccessTokenGenerator | Produzir o token de resposta |

Reconstrução do construtor, com ordem ilustrativa:

```csharp
public RegisterUserUseCase(
    IMapper mapper,
    IPasswordEncryptor passwordEncryptor,
    IUserReadOnlyRepository userReadOnlyRepository,
    IUserWriteOnlyRepository userWriteOnlyRepository,
    IUnitOfWork unitOfWork,
    IAccessTokenGenerator tokenGenerator)
{
    _mapper = mapper;
    _passwordEncryptor = passwordEncryptor;
    _userReadOnlyRepository = userReadOnlyRepository;
    _userWriteOnlyRepository = userWriteOnlyRepository;
    _unitOfWork = unitOfWork;
    _tokenGenerator = tokenGenerator;
}
```

Na aplicação executada normalmente, o contêiner de DI fornece essas dependências ao resolver o caso de uso. No teste, o professor escolhe construí-lo manualmente e passar as implementações necessárias.

Injeção de dependência é o princípio de fornecer dependências de fora do objeto. O contêiner é uma ferramenta de composição. Instanciar manualmente um caso de uso e passar argumentos ao construtor continua sendo injeção de dependência.

É possível utilizar um contêiner também em testes, mas não é necessário para testar diretamente um caso de uso; uma composição manual torna as dependências e seus comportamentos explícitos.

## 11. Dependências reais e dependências substituídas

O professor distingue dois tipos de implementação que pretende utilizar nos testes.

### AutoMapper real

O professor decide utilizar a implementação real do AutoMapper, pois o caso de uso depende dos valores mapeados para construir a entidade e a resposta.

Isso permite que o teste de sucesso também exercite o mapeamento utilizado na lógica do cadastro, sem precisar iniciar uma API ou acessar uma rede.

A configuração concreta do mapper fica para a próxima aula.

**Precisão:** utilizar AutoMapper real é uma escolha de escopo do teste, não uma exigência universal. Também seria possível substituir IMapper e verificar o mapeamento em testes específicos. Um teste unitário pode colaborar com componentes locais rápidos e determinísticos.

### Repositórios e unidade de trabalho substituídos

O caso de uso delega operações de leitura e escrita. Não é sua responsabilidade implementar SQL ou estabelecer uma conexão com o banco.

O professor propõe substituir repositórios e Unit of Work por implementações de teste.

Por exemplo, no cenário de cadastro bem-sucedido, a dependência de leitura deve informar que o e-mail não existe. A dependência de escrita e a unidade de trabalho podem concluir suas tarefas sem acessar MySQL.

A aula não apresenta ainda o código desses substitutos nem seleciona explicitamente uma biblioteca de mocking.

O professor também menciona um possível serviço futuro de envio de e-mail como exemplo de fator externo que não deveria ser exercitado involuntariamente em um teste unitário. Não existe implementação de envio de e-mail nesta gravação.

### Demais dependências

O professor não decide explicitamente nesta aula como construir o BCrypt e o gerador de token para os testes.

É possível usar componentes reais configurados para teste ou substitutos controlados, dependendo do contrato que se quer verificar. Não atribuir essa decisão à gravação antes da aula seguinte.

## 12. O que é um mock? Terminologia de testes

**Complemento conceitual.** O professor usa mock como nome genérico para uma implementação fake. Na literatura de testes, Test Double é o termo mais amplo.

| Termo | Finalidade | Exemplo |
|---|---|---|
| Dummy | Preencher um argumento não utilizado pelo cenário | Objeto obrigatório que nunca será consultado |
| Stub | Fornecer uma resposta previamente definida | ExistsUserWithEmail retorna false |
| Fake | Implementação funcional simplificada | Repositório em memória |
| Spy | Registrar chamadas para verificações posteriores | Guardar a entidade recebida em Add |
| Mock | Definir/verificar expectativas de interação | Verificar que Commit foi chamado uma vez |

Na prática, bibliotecas de mocking podem produzir objetos que desempenham várias dessas funções. Por isso é comum encontrar o termo mock em sentido amplo.

A finalidade não é simular o banco de dados em todos os detalhes. É controlar o comportamento das dependências relevantes para a unidade testada.

```text
Teste unitário
   |
   v
RegisterUserUseCase (real)
   |
   +--> IMapper (real, conforme escolha do professor)
   +--> Repositórios (substituídos)
   +--> IUnitOfWork (substituída)
   +--> Hash/token (decisão ainda pendente)

Nenhuma conexão externa é necessária nessa estratégia.
```

Não confundir Bogus, que gera valores de entrada, com uma biblioteca de mocking, que configura o comportamento de dependências.

## 13. Exemplo de double manual — complemento

Para compreender o mecanismo antes de conhecer uma biblioteca, considere uma implementação simplificada da interface de leitura criada nas aulas anteriores.

```csharp
public sealed class UserReadOnlyRepositoryStub
    : IUserReadOnlyRepository
{
    private readonly bool _emailExists;

    public UserReadOnlyRepositoryStub(bool emailExists)
    {
        _emailExists = emailExists;
    }

    public Task<bool> ExistsUserWithEmail(string email)
        => Task.FromResult(_emailExists);

    public Task<User?> GetUserByEmail(string email)
        => throw new NotSupportedException(
            "Operação não utilizada neste cenário.");
}
```

Task.FromResult devolve uma tarefa já concluída com o valor fornecido. Assim, o stub respeita a assinatura assíncrona sem realizar I/O.

Uso:

```csharp
var repository =
    new UserReadOnlyRepositoryStub(emailExists: false);
```

A resposta false representa um e-mail disponível. Alterar a configuração para true permite simular a duplicidade.

A implementação de GetUserByEmail lança uma exceção porque o cadastro não utiliza esse método. Isso evidencia uma chamada inesperada nesse double específico; não é uma implementação apropriada para uso na API real.

Outro exemplo, agora registrando uma interação:

```csharp
public sealed class UserWriteOnlyRepositorySpy
    : IUserWriteOnlyRepository
{
    public User? AddedUser { get; private set; }
    public int AddCalls { get; private set; }

    public Task Add(User user)
    {
        AddedUser = user;
        AddCalls++;
        return Task.CompletedTask;
    }
}
```

O spy registra o usuário recebido e o número de chamadas. Ele não persiste uma entidade em um banco.

Esses dois fragmentos são exemplos independentes de doubles manuais e não completam o CreateUseCase da aula. A configuração do mapper e das outras dependências permanece fora do código demonstrado.

## 14. O que realmente significa testar o cadastro sem banco?

O professor explica que a regra de negócio confia no contrato dos repositórios. Se Add e Commit completarem sem lançar exceção, o caso de uso pode continuar.

Isso permite testar o fluxo de sucesso sem uma gravação real.

Entretanto, não se deve concluir que o usuário foi efetivamente persistido em MySQL apenas porque um mock de Add foi chamado.

| Evidência | O que permite concluir |
|---|---|
| Resultado contém nome e token | O contrato de resposta observado foi satisfeito |
| Add recebeu uma entidade | O caso de uso solicitou a adição |
| Commit foi chamado | O caso de uso solicitou a confirmação das mudanças |
| Banco contém o usuário após a operação | A persistência funcionou nesse cenário de integração |

O caso de uso também não prova sozinho que a unicidade do e-mail está protegida no banco. Essa garantia depende da restrição real e de testes apropriados, conforme a aula 159.

### Testes unitários e testes de integração

Um teste de integração pode exercitar o EF Core, o provider MySQL, as migrations e a persistência de forma coordenada. Testes HTTP podem verificar o contrato real da API e o tratamento de exceções.

Os dois níveis são complementares. O teste unitário facilita isolar a regra de negócio; o de integração detecta problemas de colaboração entre componentes reais.

## 15. Cenários futuros e assertions adicionais

O professor anuncia testes de erro após completar a configuração de sucesso. Não implementa esses cenários ainda.

Matriz proposta para aprofundamento:

| Cenário | Comportamento a verificar |
|---|---|
| Request válido e e-mail disponível | Resposta com nome e token |
| Nome inválido | Exceção de validação com mensagem apropriada |
| E-mail inválido | Exceção de validação |
| Senha inválida | Exceção de validação |
| E-mail já cadastrado | Falha de validação por duplicidade |
| Falha de persistência | Não devolver sucesso normal |
| Falha ao gerar token | Não devolver sucesso normal; considerar que o commit pode já ter ocorrido |

Para o cenário válido, além das três assertions escritas pelo professor, podem ser verificadas interações relevantes:

- A entidade enviada ao repositório tem o nome e o e-mail esperados.
- A senha armazenável corresponde ao valor fornecido pelo serviço de hashing, não à senha original.
- UserIdentifier não é Guid.Empty.
- O repositório de escrita e a unidade de trabalho são chamados conforme o contrato.
- O gerador recebe a identidade apropriada.

Nos cenários rejeitados durante a validação, é útil confirmar que não há tentativa de adicionar o usuário ou emitir um token.

Não verificar detalhes irrelevantes de implementação apenas para aumentar a quantidade de assertions. Um teste muito acoplado à ordem de chamadas que não representa uma regra de negócio pode quebrar com refatorações legítimas.

Se o contrato exigir determinada ordem (por exemplo, não emitir o token antes da confirmação de persistência), essa ordem pode ser parte do comportamento a verificar.

### Testar exceções assíncronas — antecipação complementar

Em um cenário de erro, xUnit oferece assertions para tarefas que lançam exceções:

```csharp
await Assert.ThrowsAsync<ErrorOnValidationException>(
    () => useCase.Execute(request));
```

Esse fragmento pressupõe useCase e request preparados para provocar a exceção especificada. Não é um teste completo da aula.

Verificar também a mensagem ou os erros da exceção quando forem relevantes ao contrato, sem confundir a exceção de domínio/aplicação com o status HTTP produzido pelo filtro da API.

## 16. Revisão e exercícios

1. Crie um projeto xUnit para casos de uso de um sistema de tarefas e explique suas referências.
2. Escreva a estrutura AAA de um teste que aguarda um método Execute assíncrono.
3. Explique por que o teste retorna Task e não void.
4. Diferencie Be, NotBeNull e NotBeNullOrWhiteSpace.
5. Explique por que um token não vazio não comprova a validade criptográfica de um JWT.
6. Identifique as seis dependências de RegisterUserUseCase e suas responsabilidades.
7. Explique como CreateUseCase reduz repetição sem compartilhar a unidade testada.
8. Implemente um stub que informe se um código de produto já existe.
9. Diferencie stub, fake, spy e mock.
10. Explique por que um repositório substituído não comprova uma gravação real em MySQL.
11. Proponha um teste de cadastro duplicado que verifique ausência de escrita.
12. Planeje testes unitários e de integração para um cadastro de clientes.

**Respostas orientadoras:** Task permite aguardar a conclusão; o builder cria dados; CreateUseCase concentra a composição; as interfaces permitem substituir serviços; um stub devolve valores previstos, um fake simplifica uma implementação, um spy registra chamadas e um mock permite verificar expectativas; assertions de resposta não provam persistência ou validade de JWT; testes de integração exercitam componentes reais.

### Estado ao final da aula

| Etapa | Estado |
|---|---|
| Projeto xUnit de Use Cases | Criado |
| Referências Application e CommonTestUtilities | Adicionadas |
| FluentAssertions | Instalado |
| Organização Users/Register | Criada |
| RegisterUserUseCaseTest | Criada |
| Fact de sucesso assíncrono | Escrito, ainda incompleto |
| CreateUseCase | Extraído, sem os argumentos obrigatórios |
| AutoMapper real | Escolha anunciada, configuração pendente |
| Repositórios e Unit of Work simulados | Estratégia anunciada, implementação pendente |
| Teste executado e aprovado | Não demonstrado |

### Referências opcionais para aprofundamento

- [xUnit.net](https://xunit.net/) — documentação do framework de testes.
- [FluentAssertions — Getting Started](https://fluentassertions.com/introduction) — assertions fluentes.
- [Microsoft Learn — Unit testing best practices for .NET](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices) — isolamento e organização de testes.
- [Microsoft Learn — Dependency injection in .NET](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection) — composição de dependências.
- [Martin Fowler — Test Double](https://martinfowler.com/bliki/TestDouble.html) — distinções conceituais entre doubles.

**Conclusão:** a aula estabelece a estrutura dos testes unitários de casos de uso e explica por que a composição das dependências precisa ser controlada. O caso de sucesso do cadastro já possui as três assertions pretendidas, mas não está operacional porque a fábrica CreateUseCase ainda precisa fornecer as seis dependências. A próxima aula deverá iniciar a configuração de componentes reais e mocks. O aprendizado é reutilizável em qualquer serviço de aplicação que coordene operações de negócio e dependências externas.
