# Aula 209 — Testes de atualização do perfil de usuário: Validator, UpdateUserUseCase, Moq, referências, DoPut, HTTP 204 e 400

> **Objetivo:** concluir o fluxo de edição de nome e e-mail implementado na aula 208, verificando as regras de validação, o comportamento do caso de uso diante de dados válidos e inválidos, a existência de outro usuário com o e-mail solicitado e o contrato HTTP do endpoint protegido. Entender a reutilização de builders, a configuração de mocks, as assertions assíncronas e a diferença entre validar uma entidade em memória e comprovar sua persistência.
>
> **Pré-requisitos:** [Aula 178 — Testes de e-mail duplicado](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md), [Aula 203 — Testes da atualização de despesa](203_Testes_UpdateExpenseUseCase_AutoMapper_Tipos_Referencia_Ref_DoPut_HTTP204_400_404.md), [Aula 206 — Consulta do perfil](206_Recuperar_Perfil_Usuario_GetProfile_Authorize_ILoggedUser_ResponseUserProfileJson_AutoMapper_DI_Seguranca.md), [Aula 207 — Testes da consulta do perfil](207_Testes_Perfil_Usuario_GetUserProfileUseCase_LoggedUserBuilder_MapperBuilder_DoGet_JsonDocument_HTTP200.md) e [Aula 208 — Atualização do perfil](208_Atualizar_Perfil_Usuario_UpdateUserUseCase_Validacao_Email_Duplicado_Tracking_IUserUpdateOnlyRepository_UnitOfWork_HTTP204_400.md).
>
> **Fonte:** transcrição fornecida pelo aluno, com duração aproximada de 7min42s. O professor apresenta quatro funções de teste para o validator, três para o use case e duas para a integração, configura um novo builder para o repositório de atualização e termina exibindo 109 testes aprovados.
>
> **Fidelidade:** os trechos de código são reconstruções didáticas da narração e das convenções das aulas anteriores; namespaces, ordem dos argumentos de construtores, nomes de métodos de teste, terceiro ou demais exemplos de e-mail inválido, detalhes dos recursos localizados e a configuração literal das fixtures não aparecem integralmente na transcrição. Os exemplos mantêm o contrato de RequestUpdateUserJson, UpdateUserValidator, UpdateUserUseCase, IUserUpdateOnlyRepository e as mensagens do projeto. Onde há alternativas técnicas ou testes adicionais, eles estão expressamente identificados como complementos, não como código demonstrado na gravação. A configuração do comportamento de validação para e-mail vazio é explicada como uma possibilidade, e não atribuída ao professor sem evidência. Não houve compilação nem execução independente dos exemplos.

## 1. O que está sendo concluído?

A aula anterior implementou a atualização do próprio perfil. A API recebe nome e e-mail, identifica o usuário pelo token, valida a solicitação, recupera a entidade e persiste as alterações.

Nesta aula, não é criada uma nova funcionalidade de negócio. O objetivo é aumentar a confiança na funcionalidade existente por meio dos testes automatizados.

| Funcionalidade | Estado após a aula |
|---|---|
| Registro e login | Implementados anteriormente |
| Consulta de perfil | Implementada e testada |
| Atualização de nome e e-mail | Implementada na aula 208 |
| Testes da atualização de perfil | Apresentados nesta aula |
| Alteração de senha | Próxima etapa |
| Exclusão de conta | Etapa posterior |

O nome e o e-mail são os únicos campos modificáveis neste fluxo. Alterações de senha pertencem a um caso de uso diferente.

## 2. Por que testar em três níveis?

A atualização passa por diferentes responsabilidades. Testá-las apenas por meio de uma requisição HTTP tornaria difícil localizar a causa de uma falha.

| Nível | Unidade ou fronteira testada | Principais verificações |
|---|---|---|
| Validator | UpdateUserValidator | Obrigatoriedade do nome e do e-mail; formato do e-mail |
| Use case | UpdateUserUseCase | Regras de negócio, alteração da entidade e exceções |
| Integração | PUT /api/user | Pipeline da API, autenticação, HTTP, serialização e tratamento de erros |

No projeto, os testes do validator também são testes unitários, pois exercitam uma unidade de comportamento em isolamento. O professor mantém projetos de teste distintos para organizar responsabilidades.

Por exemplo, se um teste do validator falhar, há uma indicação direta de problema nas regras de validação. Se ele passar e o use case falhar, o defeito pode estar na orquestração, na verificação de unicidade ou no tratamento do resultado. Se ambos passarem e o teste HTTP falhar, deve-se investigar também a configuração da API.

## 3. Mapa do fluxo que será testado

```mermaid
flowchart TD
    A["PUT /api/user: nome e e-mail"] --> B["Autenticação e autorização"]
    B --> C["UpdateUserUseCase"]
    C --> D["ILoggedUser.Get"]
    D --> E["UpdateUserValidator"]
    E --> F{"E-mail foi alterado?"}
    F -- Sim --> G["IUserReadOnlyRepository.ExistsUserWithEmail"]
    F -- Não --> H["Resultado da validação"]
    G --> H
    H --> I{"Solicitação válida?"}
    I -- Não --> J["ErrorOnValidationException"]
    J --> K["HTTP 400"]
    I -- Sim --> L["IUserUpdateOnlyRepository.GetById"]
    L --> M["Alterar Name e Email"]
    M --> N["Update e Commit"]
    N --> O["HTTP 204"]
```

A representação acompanha a ordem da aula 208: o resultado das regras do validator é coletado e o teste de unicidade é efetuado quando o e-mail muda, antes de lançar a exceção agregada de validação.

O diagrama não significa que cada seta foi verificada individualmente nos testes mostrados. Algumas verificações de interação serão propostas mais adiante.

## 4. Organização dos projetos de teste

Estrutura conceitual baseada nos projetos já existentes do CashFlow:

```text
tests/
├── Validators.Test/
│   └── Users/
│       └── Update/
│           └── UpdateUserValidatorTest.cs
├── UseCases.Test/
│   └── Users/
│       └── Update/
│           └── UpdateUserUseCaseTest.cs
├── WebApi.Test/
│   └── Users/
│       └── Update/
│           └── UpdateUserTest.cs
└── CommonTestUtilities/
    ├── Requests/
    │   └── RequestUpdateUserJsonBuilder.cs
    ├── Entities/
    │   └── UserBuilder.cs
    ├── Repositories/
    │   ├── UserReadOnlyRepositoryBuilder.cs
    │   └── UserUpdateOnlyRepositoryBuilder.cs
    └── ... builders já utilizados
```

Os nomes dos projetos e da pasta Users/Update seguem a narração. Os caminhos específicos de CommonTestUtilities são exemplificativos; devem ser ajustados à organização real da solução.

Reaproveitar os builders faz os três níveis de teste compartilharem uma forma consistente de criar solicitações válidas por padrão.

## 5. Relembrando o contrato RequestUpdateUserJson

O DTO contém apenas dois dados.

```csharp
public class RequestUpdateUserJson
{
    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
```

Exemplo de entrada:

```json
{
  "name": "Ana de Teste",
  "email": "ana.atualizada@example.com"
}
```

Não há UserId, Password, Role ou UserIdentifier nessa request. A identidade é recuperada através de ILoggedUser. As permissões e credenciais não devem ser alteradas incidentalmente.

Um builder para esse DTO não precisa configurar informações de autenticação ou persistência, pois elas pertencem a outras partes do teste.

## 6. RequestUpdateUserJsonBuilder: gerando uma solicitação válida

O professor utiliza Bogus para gerar o nome e o e-mail.

```csharp
using Bogus;

public class RequestUpdateUserJsonBuilder
{
    public static RequestUpdateUserJson Build()
    {
        return new Faker<RequestUpdateUserJson>()
            .RuleFor(
                request => request.Name,
                faker => faker.Person.FullName)
            .RuleFor(
                request => request.Email,
                faker => faker.Internet.Email());
    }
}
```

O exemplo acompanha a sintaxe de geração já usada nas aulas anteriores. O padrão utilizado no curso retorna o objeto gerado a partir do Faker<T>. Para tornar a geração explícita e não depender da conversão implícita oferecida pelo Bogus, utilize .Generate().

```csharp
var request = new Faker<RequestUpdateUserJson>()
    .RuleFor(x => x.Name, f => f.Person.FullName)
    .RuleFor(x => x.Email, f => f.Internet.Email())
    .Generate();
```

O objetivo do builder é fornecer uma base válida, permitindo que cada teste altere apenas o dado relevante para o cenário.

Por exemplo:

```csharp
var request = RequestUpdateUserJsonBuilder.Build();
request.Name = string.Empty;
```

Esse teste pretende invalidar o nome, não simultaneamente o e-mail.

## 7. Por que partir de dados válidos?

Suponha este teste:

```csharp
var request = new RequestUpdateUserJson
{
    Name = string.Empty,
    Email = string.Empty
};
```

O resultado pode conter erros de nome e de e-mail. Isso não é adequado se a finalidade é provar exclusivamente a rejeição do nome vazio.

Com um builder que cria uma solicitação válida, o cenário pode alterar apenas Name e esperar que a resposta contenha um único erro associado a essa propriedade.

A estratégia reduz duplicação e torna a intenção do teste evidente.

Complemento: dados aleatórios são úteis para montar objetos ordinários, mas os valores que definem o cenário devem ser explícitos. Em particular, um teste que depende de o e-mail mudar não deve confiar somente na improbabilidade de dois e-mails aleatórios coincidirem.

## 8. Relembrando as regras do UpdateUserValidator

| Propriedade | Regra | Mensagem de recurso |
|---|---|---|
| Name | Não aceitar valor ausente, vazio ou apenas espaços | NAME_EMPTY |
| Email | Não aceitar valor ausente, vazio ou apenas espaços | EMAIL_EMPTY |
| Email | Verificar formato básico de endereço | EMAIL_INVALID |

Em FluentValidation, NotEmpty para strings rejeita null, strings vazias e strings formadas somente por whitespace. EmailAddress realiza uma verificação básica de formato, não confirma que o endereço existe ou que pertence ao usuário.

A unicidade do e-mail não está nessa classe: ela depende de uma consulta ao repositório. Por isso, é testada no caso de uso.

## 9. Atenção técnica: evitar dois erros de e-mail vazio

A transcrição informa que os testes esperam o erro apropriado para e-mail vazio, mas não mostra a implementação exata da configuração que evita mensagens repetidas. A aula 208 reconstruiu as regras separadamente; é importante esclarecer os efeitos dessa escolha.

Com o comportamento padrão de continuação do FluentValidation, a execução de NotEmpty não impede automaticamente que EmailAddress também examine uma string vazia ou composta apenas de espaços. Um valor desse tipo pode gerar tanto EMAIL_EMPTY quanto EMAIL_INVALID.

Se o contrato exige uma mensagem de obrigatoriedade por e-mail vazio, uma implementação compatível é agrupar os validadores em uma cadeia e colocar CascadeMode.Stop no nível da regra:

```csharp
using FluentValidation;

public class UpdateUserValidator
    : AbstractValidator<RequestUpdateUserJson>
{
    public UpdateUserValidator()
    {
        RuleFor(user => user.Name)
            .NotEmpty()
            .WithMessage(ResourceErrorMessages.NAME_EMPTY);

        RuleFor(user => user.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
            .EmailAddress()
            .WithMessage(ResourceErrorMessages.EMAIL_INVALID);
    }
}
```

Quando NotEmpty falha, a validação de formato da mesma cadeia não é executada. Isso não desativa automaticamente as regras de outros campos.

Outra alternativa, mantendo regras separadas, é aplicar uma condição exclusivamente à verificação de formato:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY);

RuleFor(user => user.Email)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID)
    .When(user => !string.IsNullOrWhiteSpace(user.Email));
```

Esses são exemplos de implementação coerente com a experiência desejada nos testes. Não é possível afirmar pela narração qual alternativa, se alguma delas, está no código real. Não é necessário alterar a classe por conta própria se o projeto já trata a situação corretamente.

Aplicar CascadeMode.Stop a uma regra que contém apenas NotEmpty não interrompe outra regra independente para a mesma propriedade.

## 10. Fact e Theory em xUnit

Os testes descritos utilizam o padrão habitual do curso:

- Fact: um caso sem parâmetros fornecidos por uma fonte de dados.
- Theory: um método executado com dados de entrada diferentes.
- InlineData: fornece valores diretamente para o método parametrizado.
- ClassData: fornece casos gerados por outra classe, como as culturas suportadas.

Um único método Theory com três InlineData normalmente representa três casos de teste descobertos pelo runner.

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Name_Empty(string? name)
{
    // A função é executada separadamente para cada valor.
}
```

Por isso, contar funções de teste não equivale a contar todos os casos executados.

## 11. Validator — teste Success

```csharp
[Fact]
public void Success()
{
    // Arrange
    var validator = new UpdateUserValidator();
    var request = RequestUpdateUserJsonBuilder.Build();

    // Act
    var result = validator.Validate(request);

    // Assert
    result.IsValid.Should().BeTrue();
}
```

O teste valida a regra mais simples: uma solicitação válida deve ser aceita.

O Validate retorna um ValidationResult, não a entidade User e não um resultado de persistência.

Uma assertion adicional, opcional, poderia expressar a expectativa de uma coleção de erros vazia:

```csharp
result.Errors.Should().BeEmpty();
```

IsValid já é derivado da ausência de falhas. A segunda assertion é redundante do ponto de vista lógico, embora possa tornar a expectativa explícita.

## 12. Validator — nome vazio, espaços e null

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Name_Empty(string? name)
{
    var validator = new UpdateUserValidator();
    var request = RequestUpdateUserJsonBuilder.Build();

    request.Name = name!;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();
    result.Errors.Should().ContainSingle()
        .Which.ErrorMessage.Should()
        .Be(ResourceErrorMessages.NAME_EMPTY);
}
```

| Entrada | Razão para rejeitar |
|---|---|
| "" | Nenhum caractere |
| "   " | Apenas caracteres de espaço |
| null | Ausência de valor |

O uso de name! é proposital nesse teste: o DTO utiliza uma propriedade string não anulável, mas o teste injeta um valor inválido para exercitar a regra em tempo de execução.

O operador null-forgiving (!) suprime a advertência de análise estática. Ele não converte null em string vazia e não valida o valor em runtime.

Nesse cenário, a expectativa de um único erro torna-se significativa porque o builder mantém o e-mail válido.

## 13. Validator — e-mail vazio

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Email_Empty(string? email)
{
    var validator = new UpdateUserValidator();
    var request = RequestUpdateUserJsonBuilder.Build();

    request.Email = email!;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();
    result.Errors.Should().ContainSingle()
        .Which.ErrorMessage.Should()
        .Be(ResourceErrorMessages.EMAIL_EMPTY);
}
```

A assertion de exatamente uma mensagem pressupõe a configuração descrita na seção 9, ou comportamento equivalente no código real.

O professor diz que o caso segue a lógica utilizada no registro do usuário, mas não enumera todas as InlineData desse método. Os três valores são aqui reconstruídos como casos representativos.

Essa verificação não consulta o banco: apenas a obrigatoriedade do campo está em análise.

## 14. Validator — e-mail com formato inválido

```csharp
[Theory]
[InlineData("ellison.com")]
[InlineData("@example.com")]
[InlineData("ana@")]
public void Error_Email_Invalid(string email)
{
    var validator = new UpdateUserValidator();
    var request = RequestUpdateUserJsonBuilder.Build();

    request.Email = email;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();
    result.Errors.Should().ContainSingle()
        .Which.ErrorMessage.Should()
        .Be(ResourceErrorMessages.EMAIL_INVALID);
}
```

O endereço sem arroba foi mencionado na aula. Os demais exemplos são casos didáticos adicionais para ilustrar o contrato básico de EmailAddress.

Não se deve supor que a verificação simplificada rejeite todo endereço sintaticamente questionável. Não é um mecanismo de confirmação da caixa postal. Por isso, não é adequado adicionar arbitrariamente vários exemplos de formato esperando que uma biblioteca os rejeite sem conferir seu comportamento.

Existe diferença entre e-mail malformado e e-mail corretamente formatado que já pertence a outro usuário.

## 15. Assertions: IsValid, Errors, ContainSingle e PropertyName

Um teste que verifica apenas IsValid == false pode passar pelo motivo errado.

```csharp
result.IsValid.Should().BeFalse();
```

Imagine que uma regressão faça a regra de nome parar de funcionar e que o builder, por outro motivo, gere um e-mail inválido. A assertion isolada ainda passaria.

A verificação da mensagem e do número de falhas torna o teste mais específico:

```csharp
result.Errors.Should().ContainSingle()
    .Which.ErrorMessage.Should()
    .Be(ResourceErrorMessages.NAME_EMPTY);
```

Complemento: a propriedade que originou a falha também pode ser verificada.

```csharp
var error = result.Errors.Should().ContainSingle().Which;

error.PropertyName.Should()
    .Be(nameof(RequestUpdateUserJson.Name));

error.ErrorMessage.Should()
    .Be(ResourceErrorMessages.NAME_EMPTY);
```

nameof evita escrever manualmente "Name" e acompanha refatorações que alterem o identificador.

Outra opção seria utilizar FluentValidation.TestHelper, com TestValidate e ShouldHaveValidationErrorFor. O curso utiliza Validate seguido de FluentAssertions, portanto não é necessário mudar o padrão para esta aula.

## 16. Classe UpdateUserValidatorTest consolidada

A classe a seguir reúne os quatro métodos narrados. Os exemplos de dados e a configuração de mensagens seguem as observações anteriores.

```csharp
using FluentAssertions;
using Xunit;

// Importar os namespaces do validator,
// do builder, DTO e ResourceErrorMessages.

public class UpdateUserValidatorTest
{
    [Fact]
    public void Success()
    {
        var validator = new UpdateUserValidator();
        var request = RequestUpdateUserJsonBuilder.Build();

        var result = validator.Validate(request);

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Error_Name_Empty(string? name)
    {
        var validator = new UpdateUserValidator();
        var request = RequestUpdateUserJsonBuilder.Build();
        request.Name = name!;

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should()
            .Be(ResourceErrorMessages.NAME_EMPTY);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Error_Email_Empty(string? email)
    {
        var validator = new UpdateUserValidator();
        var request = RequestUpdateUserJsonBuilder.Build();
        request.Email = email!;

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should()
            .Be(ResourceErrorMessages.EMAIL_EMPTY);
    }

    [Theory]
    [InlineData("ellison.com")]
    [InlineData("@example.com")]
    [InlineData("ana@")]
    public void Error_Email_Invalid(string email)
    {
        var validator = new UpdateUserValidator();
        var request = RequestUpdateUserJsonBuilder.Build();
        request.Email = email;

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle()
            .Which.ErrorMessage.Should()
            .Be(ResourceErrorMessages.EMAIL_INVALID);
    }
}
```

Não há motivo para criar objetos de infraestrutura nessa classe, pois as regras de UpdateUserValidator não precisam de repositórios nem do usuário autenticado.

## 17. O que os testes do validator não provam?

Eles não verificam:

- Se o caso de uso chama o validator.
- Se o caso de uso converte falhas de validação em ErrorOnValidationException.
- Se o e-mail novo pertence a outra conta.
- Se Name e Email são alterados.
- Se a persistência é solicitada ou realizada.
- Se uma requisição HTTP sem token é rejeitada.
- Se a API devolve mensagens no idioma esperado.

Cada uma dessas preocupações pertence a outro nível de teste. O validator deve permanecer concentrado nas regras referentes aos valores recebidos.

## 18. Dependências do UpdateUserUseCase

A aula 208 criou um caso de uso com quatro dependências.

```csharp
public UpdateUserUseCase(
    ILoggedUser loggedUser,
    IUserUpdateOnlyRepository userUpdateOnlyRepository,
    IUserReadOnlyRepository userReadOnlyRepository,
    IUnitOfWork unitOfWork)
{
    _loggedUser = loggedUser;
    _userUpdateOnlyRepository = userUpdateOnlyRepository;
    _userReadOnlyRepository = userReadOnlyRepository;
    _unitOfWork = unitOfWork;
}
```

A ordem apresentada segue a reconstrução da aula anterior.

| Dependência | Responsabilidade | Builder |
|---|---|---|
| ILoggedUser | Identificar a conta logada | LoggedUserBuilder |
| IUserReadOnlyRepository | Consultar a existência de e-mail | UserReadOnlyRepositoryBuilder |
| IUserUpdateOnlyRepository | Recuperar e atualizar a entidade | UserUpdateOnlyRepositoryBuilder |
| IUnitOfWork | Concluir a operação de persistência | UnitOfWorkBuilder |

As dependências podem ser substituídas por objetos de teste, sem iniciar um servidor ou executar consultas ao banco.

Embora o use case use o validator real, as dependências de infraestrutura são isoladas.

## 19. Reutilizando LoggedUserBuilder

O builder já existente pode devolver a entidade que o teste escolheu para representar o usuário autenticado.

```csharp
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

O Moq substitui a recuperação real de identidade. Não é necessário gerar nem validar um JWT no teste unitário do use case.

O teste decide qual User será obtido quando Execute solicitar o perfil autenticado.

A API real faz essa identificação com autenticação e recuperação da identidade; o mock simula apenas o contrato de ILoggedUser.

## 20. Reutilizando UnitOfWorkBuilder

A unidade de trabalho é uma dependência já existente. A configuração mínima pode ser expressa assim:

```csharp
public class UnitOfWorkBuilder
{
    public static IUnitOfWork Build()
    {
        var mock = new Mock<IUnitOfWork>();

        mock.Setup(unitOfWork => unitOfWork.Commit())
            .Returns(Task.CompletedTask);

        return mock.Object;
    }
}
```

A Task concluída simula sucesso assíncrono sem gravar nada no banco.

O uso de um mock de IUnitOfWork não comprova persistência real. Para isso, é necessário exercitar uma implementação real, em teste de integração configurado adequadamente.

Também é possível guardar o Mock<IUnitOfWork> se o teste precisar verificar chamadas, o que será demonstrado nos complementos.

## 21. Reutilizando UserReadOnlyRepositoryBuilder

O cenário de e-mail duplicado já havia sido tratado no registro de contas.

```csharp
public class UserReadOnlyRepositoryBuilder
{
    private readonly Mock<IUserReadOnlyRepository> _repository;

    public UserReadOnlyRepositoryBuilder()
    {
        _repository = new Mock<IUserReadOnlyRepository>();
    }

    public void ExistsUserWithEmail(string email)
    {
        _repository.Setup(repository =>
                repository.ExistsUserWithEmail(email))
            .ReturnsAsync(true);
    }

    public IUserReadOnlyRepository Build()
    {
        return _repository.Object;
    }
}
```

A estrutura representa somente os membros pertinentes a esta aula; os métodos previamente criados para o login devem ser preservados no builder real.

O Setup determina um comportamento para o argumento específico. Se o use case consultar outro e-mail, o setup não lhe retornará true.

Em um mock solto (Loose) típico do Moq, uma chamada assíncrona não configurada que retorna bool utiliza o retorno padrão falso. Isso explica por que o builder anterior só precisa configurar true quando o cenário exige um e-mail ocupado. Não confunda esse comportamento de teste com uma consulta real.

Se for desejável explicitar o comportamento padrão, configure antes a regra genérica:

```csharp
_repository
    .Setup(repo => repo.ExistsUserWithEmail(It.IsAny<string>()))
    .ReturnsAsync(false);
```

E depois configure o argumento específico com retorno verdadeiro, para que a configuração mais específica também seja a última correspondente à chamada.

## 22. Novo UserUpdateOnlyRepositoryBuilder

Este é o novo utilitário criado pelo professor.

```csharp
using Moq;

public class UserUpdateOnlyRepositoryBuilder
{
    public static IUserUpdateOnlyRepository Build(User user)
    {
        var repository = new Mock<IUserUpdateOnlyRepository>();

        repository
            .Setup(repo => repo.GetById(user.Id))
            .ReturnsAsync(user);

        return repository.Object;
    }
}
```

A chamada de Build exige a entidade User, pois o professor configura GetById diretamente dentro do builder.

Ao recuperar o mesmo ID informado no setup, o caso de uso obtém a entidade escolhida pelo teste.

Não há necessidade de configurar o método Update, que tem retorno void, para simplesmente aceitar a chamada em um mock Loose. Se o objetivo envolver validar que esse método foi chamado, será necessário Verify ou estratégia equivalente.

## 23. Por que Build exige o usuário?

Compare os dois contratos:

```csharp
public static IUserUpdateOnlyRepository Build(User user)
```

```csharp
public static IUserUpdateOnlyRepository Build()
```

A segunda assinatura permite criar um repositório de atualização sem definir qual entidade será entregue por GetById. Para o fluxo de sucesso, isso seria pouco útil: ao tentar modificar o usuário, a falta de configuração poderia produzir um objeto nulo e uma falha que não representa o cenário pretendido.

Ao exigir a entidade, o builder documenta a pré-condição do cenário regular: existe um usuário autenticado que pode ser recuperado para atualização.

**Precisão:** exigir User como parâmetro não garante em runtime que nunca será passado null, uma vez que tipos de referência não anuláveis são uma análise estática. Se o builder precisar rejeitar explicitamente isso, pode utilizar ArgumentNullException.ThrowIfNull(user).

## 24. Authorize não garante sozinho a existência do usuário

O professor justifica o builder obrigatório lembrando que UpdateUserUseCase é invocado por uma action autorizada.

Essa é uma premissa adequada para os casos normais que o teste busca representar, mas convém separar os conceitos.

- Authorize controla o acesso à action conforme a autenticação e políticas configuradas.
- A existência atual da conta depende dos dados e da implementação do serviço de identidade.
- Um token ainda válido pode sobreviver a uma alteração ou exclusão de conta, conforme a política de revogação.
- Uma consulta FirstAsync pode falhar se nenhuma entidade correspondente for encontrada.

Portanto, a autorização HTTP não é garantia absoluta de que toda consulta de usuário retornará uma instância. O builder implementa um cenário esperado de teste, não uma prova de uma invariante universal em produção.

Se o sistema precisar suportar conta removida entre operações, deve haver tratamento específico na arquitetura; a aula não apresenta esse cenário.

## 25. CreateUseCase: parametrizando a existência do e-mail

A função auxiliar reúne as dependências necessárias e permite configurar opcionalmente o endereço ocupado.

```csharp
private UpdateUserUseCase CreateUseCase(
    User user,
    string? email = null)
{
    var unitOfWork = UnitOfWorkBuilder.Build();

    var loggedUser = LoggedUserBuilder.Build(user);

    var readRepository = new UserReadOnlyRepositoryBuilder();

    if (string.IsNullOrWhiteSpace(email) == false)
    {
        readRepository.ExistsUserWithEmail(email);
    }

    var updateRepository =
        UserUpdateOnlyRepositoryBuilder.Build(user);

    return new UpdateUserUseCase(
        loggedUser,
        updateRepository,
        readRepository.Build(),
        unitOfWork);
}
```

Este trecho reutiliza o método ExistsUserWithEmail do builder apresentado na aula 178.

O argumento email não é obrigatório. Quando ele é informado, representa o e-mail que o mock deverá considerar ocupado.

```csharp
CreateUseCase(user);                         // Nenhum e-mail ocupado.
CreateUseCase(user, "ocupado@example.com");  // E-mail específico ocupado.
```

A entidade User desempenha dois papéis de teste: é a pessoa retornada por ILoggedUser e também pela consulta GetById do repositório de atualização. Essa escolha deixa a alteração dos campos diretamente observável.

## 26. Por que o e-mail ocupado é opcional?

A maioria dos testes precisa simular um cenário normal, sem conflito de unicidade.

Se email não for fornecido, não se configura nenhum endereço para retornar true.

Se email for igual ao valor de request.Email, a chamada de validação de unicidade deve receber exatamente esse valor e obter true.

| Uso | Resultado simulado da consulta |
|---|---|
| CreateUseCase(user) | Nenhum e-mail configurado como ocupado |
| CreateUseCase(user, request.Email) | O e-mail pretendido está ocupado |
| CreateUseCase(user, outroEmail) | Apenas o outro e-mail está ocupado |

O parâmetro opcional configura um comportamento da dependência. Ele não muda automaticamente os dados da entidade e não é enviado como parâmetro de Execute.

## 27. Use case — teste de sucesso

A execução de UpdateUserUseCase retorna Task, sem um objeto de resposta. Por isso, o teste usa NotThrowAsync e verifica os efeitos na entidade.

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestUpdateUserJsonBuilder.Build();

    var useCase = CreateUseCase(user);

    // Act: armazenar uma ação assíncrona
    Func<Task> act = () => useCase.Execute(request);

    // Assert: a execução não deve lançar exceção
    await act.Should().NotThrowAsync();

    user.Name.Should().Be(request.Name);
    user.Email.Should().Be(request.Email);
}
```

A linha que atribui a expressão lambda a act ainda não executa o caso de uso. A execução ocorre quando FluentAssertions invoca a função em NotThrowAsync.

A verificação posterior das propriedades assegura que o teste não passa apenas porque nenhuma exceção foi lançada.

Antes das assertions de igualdade, NotThrowAsync executa e aguarda a Task concluída.

## 28. Task, Func<Task> e NotThrowAsync

O contrato da interface declara um método que retorna Task:

```csharp
public interface IUpdateUserUseCase
{
    Task Execute(RequestUpdateUserJson request);
}
```

Não se trata de Task<ResponseJson>, de modo que o chamador não recebe dados de retorno.

É possível invocá-lo normalmente:

```csharp
await useCase.Execute(request);
```

Qualquer exceção não tratada já faria um teste assíncrono falhar. A forma usada pelo professor, contudo, expressa explicitamente o resultado esperado:

```csharp
Func<Task> act = () => useCase.Execute(request);

await act.Should().NotThrowAsync();
```

Quando se espera um erro:

```csharp
await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

É fundamental aguardar a assertion assíncrona. Esquecer await pode permitir que o teste termine antes de a verificação ocorrer, além de criar advertências ou falhas não observadas.

## 29. Por que a alteração aparece na variável user do teste?

Este é um novo exemplo de um conceito visto na atualização de despesas.

User é uma classe, portanto um tipo por referência. Ao passar user para o builder, a referência é copiada como valor; o objeto não é clonado.

O mock devolve a mesma instância configurada em ReturnsAsync(user), e o caso de uso modifica essa instância.

```mermaid
flowchart LR
    A["Variável user no teste"] --> C["Mesma instância User"]
    B["Variável user em Execute"] --> C
    D["Moq: ReturnsAsync(user)"] --> C
    C --> E["Name e Email modificados"]
```

Na implementação:

```csharp
var user = await _userUpdateOnlyRepository
    .GetById(loggedUser.Id);

user.Name = request.Name;
user.Email = request.Email;
```

A variável user do caso de uso e aquela mantida no teste apontam para a mesma entidade. Portanto, as atribuições são visíveis para ambos.

## 30. Precisão: tipo por referência não significa passagem por referência

Em C#, parâmetros são passados por valor por padrão, inclusive parâmetros cujo tipo é uma classe. Nesse segundo caso, o valor copiado é a referência ao objeto.

```csharp
static void UpdateName(User user)
{
    user.Name = "Novo nome";
}

var user = new User { Name = "Nome anterior" };

UpdateName(user);

// O objeto original tem Name = "Novo nome".
```

Agora veja uma situação diferente:

```csharp
static void ReplaceUser(User user)
{
    user = new User { Name = "Outra pessoa" };
}

var user = new User { Name = "Nome original" };

ReplaceUser(user);

// A variável do chamador continua apontando para
// a instância com Name = "Nome original".
```

A reatribuição do parâmetro modifica apenas a referência local, não a variável do chamador.

Para alterar qual objeto a variável do chamador referencia, seria necessário, por exemplo, usar ref:

```csharp
static void ReplaceUser(ref User user)
{
    user = new User { Name = "Outra pessoa" };
}
```

No teste, não há ref. A visibilidade da atualização decorre da mutação da mesma instância e não da passagem por referência da variável.

## 31. Complemento: mocks versus change tracking do EF Core

A aula anterior explicou que ILoggedUser recupera o usuário sem tracking e que IUserUpdateOnlyRepository recupera uma entidade própria para atualização.

Neste teste, os dois mocks recebem deliberadamente a mesma instância, tornando a observação de alterações simples.

Isso não reproduz integralmente a infraestrutura real. Em produção, dependendo de tracking e materialização, as duas consultas podem resultar em instâncias distintas com a mesma identidade de banco.

| Teste unitário | Infraestrutura real |
|---|---|
| Mocks retornam instâncias escolhidas | Consultas materializam entidades |
| Mutação é observável em memória | Alterações são rastreadas ou anexadas pelo EF Core |
| Commit é simulado | Commit persiste alterações no banco |
| Não há SQL | O provider executa operações reais |

O teste unitário verifica a lógica executada na instância fornecida pelo repositório de atualização.

Uma versão complementar pode criar duas instâncias distintas, com o mesmo ID, e verificar que apenas a entidade recuperada para atualização é modificada. Isso revelaria acoplamentos indevidos ao objeto retornado por ILoggedUser.

## 32. Use case — nome vazio

Já foram testadas as diferentes formas de nome vazio no validator. Aqui basta um cenário representativo, para provar que o caso de uso interpreta a falha de validação corretamente.

```csharp
[Fact]
public async Task Error_Name_Empty()
{
    var user = UserBuilder.Build();
    var request = RequestUpdateUserJsonBuilder.Build();

    request.Name = string.Empty;

    var useCase = CreateUseCase(user);

    Func<Task> act = () => useCase.Execute(request);

    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Which.GetErrors()
        .Should().ContainSingle()
        .Which.Should().Be(
            ResourceErrorMessages.NAME_EMPTY);
}
```

O erro esperado é ErrorOnValidationException, que representa falhas de negócio associadas à solicitação.

A classe real de exceção foi criada em aulas anteriores. GetErrors devolve a coleção de mensagens consumida pelo tratamento de erros da API.

Uma forma alternativa já utilizada no curso é:

```csharp
result.Where(ex =>
    ex.GetErrors().Count == 1 &&
    ex.GetErrors().Contains(
        ResourceErrorMessages.NAME_EMPTY));
```

Não faz sentido reproduzir todas as combinações de entrada do validator nessa classe se o objetivo é somente comprovar a integração entre ele e o caso de uso.

## 33. Use case — e-mail já cadastrado

Este erro depende de uma consulta ao repositório; não pode ser produzido apenas pelas regras de formato do validator.

```csharp
[Fact]
public async Task Error_Email_Already_Registered()
{
    var user = UserBuilder.Build();
    var request = RequestUpdateUserJsonBuilder.Build();

    var useCase = CreateUseCase(user, request.Email);

    Func<Task> act = () => useCase.Execute(request);

    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Which.GetErrors()
        .Should().ContainSingle()
        .Which.Should().Be(
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED);
}
```

O truque está em informar request.Email no segundo argumento de CreateUseCase.

O builder configura o mock para que ExistsUserWithEmail devolva true quando chamado com esse endereço. Dessa forma, a lógica real de UpdateUserUseCase é responsável por adicionar a falha e lançar a exceção.

Como a consulta de unicidade é condicional, o e-mail da request precisa ser diferente do e-mail atual do usuário. No exemplo acima os dados são gerados separadamente; em um teste endurecido, defina valores explícitos para garantir essa pré-condição:

```csharp
user.Email = "atual@example.com";
request.Email = "ocupado@example.com";

var useCase = CreateUseCase(user, request.Email);
```

Essa configuração evita depender de coincidências aleatórias dos dados gerados.

## 34. Qual é a diferença entre e-mail inválido e duplicado?

```text
Formato:    ana.example.com        -> EMAIL_INVALID
Ocupado:    ana@example.com        -> EMAIL_ALREADY_REGISTERED
Disponível: nova@example.com       -> Pode ser atualizado
Inalterado: atual@example.com      -> Não consulta duplicidade (regra atual)
```

Um e-mail duplicado pode ser formalmente válido. O problema é a violação da regra de unicidade, não do formato.

A sequência do caso de uso é importante: o mock não lança a exceção diretamente. Ele retorna true para a consulta e o código de produção transforma essa informação em uma falha de validação.

Assim o teste verifica que a regra de negócio está implementada na camada correta.

## 35. Classe UpdateUserUseCaseTest consolidada

```csharp
using FluentAssertions;
using Xunit;

// Importar User, UpdateUserUseCase, builders,
// ErrorOnValidationException e ResourceErrorMessages.

public class UpdateUserUseCaseTest
{
    [Fact]
    public async Task Success()
    {
        var user = UserBuilder.Build();
        var request = RequestUpdateUserJsonBuilder.Build();

        var useCase = CreateUseCase(user);

        Func<Task> act = () => useCase.Execute(request);

        await act.Should().NotThrowAsync();

        user.Name.Should().Be(request.Name);
        user.Email.Should().Be(request.Email);
    }

    [Fact]
    public async Task Error_Name_Empty()
    {
        var user = UserBuilder.Build();
        var request = RequestUpdateUserJsonBuilder.Build();
        request.Name = string.Empty;

        var useCase = CreateUseCase(user);

        Func<Task> act = () => useCase.Execute(request);

        var result = await act.Should()
            .ThrowAsync<ErrorOnValidationException>();

        result.Which.GetErrors().Should().ContainSingle()
            .Which.Should().Be(
                ResourceErrorMessages.NAME_EMPTY);
    }

    [Fact]
    public async Task Error_Email_Already_Registered()
    {
        var user = UserBuilder.Build();
        var request = RequestUpdateUserJsonBuilder.Build();

        var useCase = CreateUseCase(user, request.Email);

        Func<Task> act = () => useCase.Execute(request);

        var result = await act.Should()
            .ThrowAsync<ErrorOnValidationException>();

        result.Which.GetErrors().Should().ContainSingle()
            .Which.Should().Be(
                ResourceErrorMessages.EMAIL_ALREADY_REGISTERED);
    }

    private UpdateUserUseCase CreateUseCase(
        User user,
        string? email = null)
    {
        var unitOfWork = UnitOfWorkBuilder.Build();
        var loggedUser = LoggedUserBuilder.Build(user);

        var readRepository =
            new UserReadOnlyRepositoryBuilder();

        if (!string.IsNullOrWhiteSpace(email))
        {
            readRepository.ExistsUserWithEmail(email);
        }

        var updateRepository =
            UserUpdateOnlyRepositoryBuilder.Build(user);

        return new UpdateUserUseCase(
            loggedUser,
            updateRepository,
            readRepository.Build(),
            unitOfWork);
    }
}
```

A classe consolida as três funções narradas, sem introduzir os testes adicionais sugeridos nas próximas seções.

## 36. Complemento: verificar e-mail inalterado

A regra implementada na aula 208 evita consultar a existência de outro usuário quando o e-mail não mudou. Embora seja relevante para o fluxo, a narração não descreve um teste específico de chamada ao repositório para esse cenário.

Exemplo adicional, mantendo a infraestrutura de teste simples:

```csharp
[Fact]
public async Task Success_Email_Unchanged()
{
    var user = UserBuilder.Build();
    user.Name = "Nome original";
    user.Email = "atual@example.com";

    var request = RequestUpdateUserJsonBuilder.Build();
    request.Name = "Nome atualizado";
    request.Email = user.Email;

    var logged = LoggedUserBuilder.Build(user);
    var updateRepo = UserUpdateOnlyRepositoryBuilder.Build(user);
    var readRepo = new Mock<IUserReadOnlyRepository>();
    var unitOfWork = UnitOfWorkBuilder.Build();

    var useCase = new UpdateUserUseCase(
        logged, updateRepo, readRepo.Object, unitOfWork);

    await useCase.Execute(request);

    user.Name.Should().Be("Nome atualizado");
    user.Email.Should().Be("atual@example.com");

    readRepo.Verify(
        repo => repo.ExistsUserWithEmail(It.IsAny<string>()),
        Times.Never());
}
```

A assertion Verify prova que a consulta de unicidade não ocorreu, em vez de apenas observar um resultado bem-sucedido.

Se a regra fosse removida, o teste poderia continuar com o mesmo resultado em memória mas deveria falhar pela interação inesperada.

## 37. Complemento: verificar que Update e Commit foram chamados

No teste de sucesso da aula, conferir Name e Email prova que a entidade foi alterada em memória. Contudo, o teste pode passar caso alguém remova a chamada Commit, desde que a mutação continue acontecendo.

Quando a intenção é verificar a orquestração dos efeitos, mantenha acesso aos objetos Mock:

```csharp
[Fact]
public async Task Success_Updates_And_Commits()
{
    var user = UserBuilder.Build();
    user.Name = "Nome anterior";
    user.Email = "atual@example.com";

    var request = RequestUpdateUserJsonBuilder.Build();
    request.Name = "Nome atualizado";
    request.Email = "novo@example.com";

    var readRepo = new Mock<IUserReadOnlyRepository>();
    readRepo.Setup(repo =>
            repo.ExistsUserWithEmail(request.Email))
        .ReturnsAsync(false);

    var updateRepo = new Mock<IUserUpdateOnlyRepository>();
    updateRepo.Setup(repo => repo.GetById(user.Id))
        .ReturnsAsync(user);

    var unitOfWork = new Mock<IUnitOfWork>();
    unitOfWork.Setup(uow => uow.Commit())
        .Returns(Task.CompletedTask);

    var useCase = new UpdateUserUseCase(
        LoggedUserBuilder.Build(user),
        updateRepo.Object,
        readRepo.Object,
        unitOfWork.Object);

    await useCase.Execute(request);

    user.Name.Should().Be(request.Name);
    user.Email.Should().Be(request.Email);

    readRepo.Verify(repo =>
        repo.ExistsUserWithEmail(request.Email), Times.Once());

    updateRepo.Verify(repo =>
        repo.GetById(user.Id), Times.Once());

    updateRepo.Verify(repo =>
        repo.Update(It.Is<User>(u =>
            ReferenceEquals(u, user) &&
            u.Name == request.Name &&
            u.Email == request.Email)),
        Times.Once());

    unitOfWork.Verify(uow => uow.Commit(), Times.Once());
}
```

Essas assertions correspondem ao contrato atual do caso de uso.

A expressão de verificação de Update lê os valores da instância guardada quando o Verify é executado; como o objeto é mutável, isso não captura necessariamente seus valores no exato momento da chamada. Se tal ordem for importante, use Callback para capturar os valores durante a invocação.

Não é necessário verificar todas as chamadas internas de todo método. Alguns testes verificam apenas resultados. Verify é útil quando a interação é parte relevante da responsabilidade do componente.

Se a arquitetura passar a depender exclusivamente de change tracking e Commit, a expectativa de chamar Update deverá acompanhar a mudança intencional do contrato.

## 38. Complemento: erros não devem produzir persistência

Outro teste importante verifica efeitos que não devem ocorrer.

```csharp
[Fact]
public async Task Error_Duplicate_Email_Does_Not_Persist()
{
    var user = UserBuilder.Build();
    user.Email = "atual@example.com";

    string originalName = user.Name;
    string originalEmail = user.Email;

    var request = RequestUpdateUserJsonBuilder.Build();
    request.Name = "Outro nome";
    request.Email = "ocupado@example.com";

    var readRepo = new Mock<IUserReadOnlyRepository>();
    readRepo.Setup(repo =>
            repo.ExistsUserWithEmail(request.Email))
        .ReturnsAsync(true);

    var updateRepo = new Mock<IUserUpdateOnlyRepository>();
    updateRepo.Setup(repo => repo.GetById(user.Id))
        .ReturnsAsync(user);

    var unitOfWork = new Mock<IUnitOfWork>();
    unitOfWork.Setup(uow => uow.Commit())
        .Returns(Task.CompletedTask);

    var useCase = new UpdateUserUseCase(
        LoggedUserBuilder.Build(user),
        updateRepo.Object,
        readRepo.Object,
        unitOfWork.Object);

    Func<Task> act = () => useCase.Execute(request);

    var error = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    error.Which.GetErrors().Should()
        .Contain(ResourceErrorMessages.EMAIL_ALREADY_REGISTERED);

    user.Name.Should().Be(originalName);
    user.Email.Should().Be(originalEmail);

    updateRepo.Verify(repo =>
        repo.GetById(It.IsAny<long>()), Times.Never());

    updateRepo.Verify(repo =>
        repo.Update(It.IsAny<User>()), Times.Never());

    unitOfWork.Verify(uow =>
        uow.Commit(), Times.Never());
}
```

Esse exemplo segue a ordem atual: Validate vem antes de GetById para atualização.

A ausência de persistência em caso de validação rejeitada é importante. O número exato de consultas internas de leitura, por outro lado, pode mudar conforme o caso de uso seja refatorado; não imponha uma ordem que não faça parte do requisito pretendido.

## 39. O que muda nos testes de integração?

Agora o teste deixa de chamar Execute diretamente e passa a enviar uma requisição HTTP para a API de teste configurada anteriormente.

```mermaid
flowchart LR
    A["Teste com HttpClient"] --> B["PUT /api/user"]
    B --> C["Middleware de autenticação"]
    C --> D["Controller e DI"]
    D --> E["Use case e validação"]
    E --> F["Infraestrutura configurada para teste"]
    F --> G["Resposta HTTP"]
    G --> A
```

O ambiente geralmente utiliza WebApplicationFactory e um HttpClient ligado à aplicação de teste. O banco e outros serviços dependem das substituições configuradas na fixture.

Assim, o teste percorre o pipeline HTTP sem necessariamente iniciar um servidor externo ou consultar o banco de produção.

Essa fronteira é diferente do teste unitário: agora interessa também se o controller está acessível, se o token é aceito e se a resposta segue o contrato.

## 40. Fixture e recuperação do token

A classe de integração utiliza o padrão CashFlowClassFixture, já demonstrado nas aulas de despesas e consulta do perfil.

```csharp
public class UpdateUserTest : CashFlowClassFixture
{
    private const string METHOD = "api/user";

    private readonly string _token;

    public UpdateUserTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();
    }

    // Testes de integração.
}
```

O identificador User_Team_Member segue as fixtures vistas nas aulas anteriores; o professor não verbaliza qual conta específica foi usada nesta gravação.

É recuperado um token já preparado pela factory, e não um texto arbitrário. Dessa forma, as requisições representam um usuário autenticado.

O campo readonly impede substituir _token depois da construção da instância de teste.

## 41. Reutilizando DoPut

O método auxiliar DoPut centraliza a configuração de autenticação, cultura e serialização do corpo.

```csharp
using System.Net.Http.Json;

protected async Task<HttpResponseMessage> DoPut(
    string requestUri,
    object request,
    string token,
    string culture = "en")
{
    AuthorizeRequest(token);
    ChangeRequestCulture(culture);

    return await _httpClient.PutAsJsonAsync(
        requestUri,
        request);
}
```

É uma reconstrução do helper utilizado na aula 203.

Autenticação normalmente é enviada como Bearer token no header Authorization; a preferência de cultura usualmente é indicada no header Accept-Language, observadas as regras da API de teste.

O método PutAsJsonAsync serializa o DTO para JSON e realiza a requisição PUT.

Ao reutilizar o helper, os métodos de teste mostram o que interessa: a rota, os dados, o token e as assertions.

## 42. Por que PUT /api/user não recebe ID?

O contrato atualiza a conta autenticada, e não uma conta arbitrária indicada pela URL.

```http
PUT /api/user
Authorization: Bearer <token-de-teste>
Content-Type: application/json

{
  "name": "Nome atualizado",
  "email": "novo@example.com"
}
```

A API identifica a conta com ILoggedUser. Portanto, não é necessário concatenar o ID do usuário na rota.

Essa é uma diferença em relação à atualização de uma despesa, que utiliza um identificador específico da despesa na URL.

O caso de uso continua sendo responsável por atualizar a entidade correta, e a configuração da autenticação deve assegurar a identidade do solicitante.

## 43. Integração — teste de sucesso HTTP 204

```csharp
[Fact]
public async Task Success()
{
    var request = RequestUpdateUserJsonBuilder.Build();

    using var result = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token);

    result.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);
}
```

O teste envia um corpo válido e um token aceito pela configuração de teste. O controller deverá devolver HTTP 204 No Content se a operação for bem-sucedida.

204 significa que o servidor reporta a conclusão da solicitação sem um conteúdo de resposta. Não há um DTO para ler nesse caminho de sucesso.

O teste mostrado pelo professor verifica exclusivamente o status. Não houve demonstração de um GET posterior dentro desse teste, embora esse seja um bom complemento.

## 44. Integração — nome vazio e HTTP 400

Uma solicitação com nome vazio deve ser rejeitada e retornar o erro previsto, de acordo com o tratamento de validação da API.

```csharp
[Theory]
[ClassData(typeof(CultureInlineDataTest))]
public async Task Error_Name_Empty(string culture)
{
    var request = RequestUpdateUserJsonBuilder.Build();
    request.Name = string.Empty;

    using var result = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token,
        culture: culture);

    result.StatusCode.Should()
        .Be(HttpStatusCode.BadRequest);

    using var body = await result.Content
        .ReadAsStreamAsync();

    using var response = await JsonDocument
        .ParseAsync(body);

    var errors = response.RootElement
        .GetProperty("errorMessages")
        .EnumerateArray();

    var expectedMessage =
        ResourceErrorMessages.ResourceManager.GetString(
            "NAME_EMPTY",
            new CultureInfo(culture));

    errors.Should().HaveCount(1)
        .And.Contain(error =>
            error.GetString() == expectedMessage);
}
```

A forma de parametrização em ClassData, a chave errorMessages e a leitura de ResourceManager acompanham a infraestrutura das aulas anteriores; a transcrição atual não exibe literal e integralmente a função.

O teste deve executar as verificações com o idioma solicitado, não pressupor sempre a tradução padrão da máquina que executa a suíte.

## 45. Entendendo a resposta de erro localizada

A exceção ErrorOnValidationException é convertida, pela estrutura de tratamento de erros configurada anteriormente no CashFlow, em uma resposta HTTP com as mensagens previstas.

Exemplo ilustrativo:

```json
{
  "errorMessages": [
    "O nome não pode estar vazio."
  ]
}
```

O texto acima é ilustrativo: a mensagem literal deve vir dos recursos do projeto para a cultura testada.

```csharp
var expectedMessage =
    ResourceErrorMessages.ResourceManager.GetString(
        "NAME_EMPTY",
        new CultureInfo(culture));
```

ResourceManager procura o valor da chave para a cultura fornecida, podendo realizar fallback quando não há recurso específico.

Assim, o teste pode verificar o conteúdo entregue pela API e sua coerência com os recursos de tradução existentes.

Complemento: se o servidor não oferecer uma cultura suportada ou os recursos estiverem ausentes, o fallback pode produzir o mesmo texto. Um teste que precisa provar que a tradução específica existe deve verificar também a configuração das culturas ou requisitos de tradução, e não apenas comparar com outro acesso ao mesmo recurso.

## 46. Classe UpdateUserTest consolidada

```csharp
using System.Globalization;
using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

// Importar CashFlowClassFixture, CustomWebApplicationFactory,
// CultureInlineDataTest, o builder e ResourceErrorMessages.

public class UpdateUserTest : CashFlowClassFixture
{
    private const string METHOD = "api/user";

    private readonly string _token;

    public UpdateUserTest(
        CustomWebApplicationFactory factory)
        : base(factory)
    {
        _token = factory.User_Team_Member.GetToken();
    }

    [Fact]
    public async Task Success()
    {
        var request = RequestUpdateUserJsonBuilder.Build();

        using var result = await DoPut(
            requestUri: METHOD,
            request: request,
            token: _token);

        result.StatusCode.Should()
            .Be(HttpStatusCode.NoContent);
    }

    [Theory]
    [ClassData(typeof(CultureInlineDataTest))]
    public async Task Error_Name_Empty(string culture)
    {
        var request = RequestUpdateUserJsonBuilder.Build();
        request.Name = string.Empty;

        using var result = await DoPut(
            requestUri: METHOD,
            request: request,
            token: _token,
            culture: culture);

        result.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);

        using var body =
            await result.Content.ReadAsStreamAsync();

        using var response =
            await JsonDocument.ParseAsync(body);

        var errors = response.RootElement
            .GetProperty("errorMessages")
            .EnumerateArray();

        var expectedMessage =
            ResourceErrorMessages.ResourceManager.GetString(
                "NAME_EMPTY",
                new CultureInfo(culture));

        errors.Should().HaveCount(1)
            .And.Contain(error =>
                error.GetString() == expectedMessage);
    }
}
```

Os dois métodos representam os cenários apresentados pelo professor, com dados parametrizados para o caso de erro localizado.

## 47. Complemento: confirmar a alteração com GET depois do PUT

Uma API pode devolver 204 mesmo que, por um defeito, o dado não seja persistido. O status sozinho não verifica o novo estado da conta.

O fluxo de consulta implementado nas aulas 206 e 207 permite fortalecer o teste:

```csharp
[Fact]
public async Task Success_Updates_The_Profile()
{
    var request = RequestUpdateUserJsonBuilder.Build();

    using var update = await DoPut(
        requestUri: METHOD,
        request: request,
        token: _token);

    update.StatusCode.Should()
        .Be(HttpStatusCode.NoContent);

    using var profile = await DoGet(
        requestUri: METHOD,
        token: _token);

    profile.StatusCode.Should()
        .Be(HttpStatusCode.OK);

    using var body =
        await profile.Content.ReadAsStreamAsync();

    using var json = await JsonDocument.ParseAsync(body);

    var data = json.RootElement;

    data.GetProperty("name").GetString()
        .Should().Be(request.Name);

    data.GetProperty("email").GetString()
        .Should().Be(request.Email);
}
```

Esse complemento verifica que uma segunda requisição retorna os novos dados, atravessando uma nova execução do pipeline.

Se a infraestrutura de integração utilizar banco real de teste com escopos de DbContext adequados, a consulta ajuda a comprovar a persistência. Se o banco estiver substituído por um fake em memória, ela comprova apenas o comportamento dessa configuração.

O exemplo não foi mostrado como novo teste na gravação; a aula 208 havia demonstrado manualmente um GET após um PUT.

## 48. Complemento: isolamento de dados e fixtures

Os testes de perfil anteriores consultavam dados gerados pela factory. Os testes de atualização agora modificam dados compartilhados.

Imagine a seguinte sequência:

1. A fixture cadastra uma pessoa com nome "Ana".
2. Um teste de atualização altera seu nome para "Maria".
3. Um teste de consulta ainda espera "Ana".

Dependendo da ordem, dos escopos e do estado realmente compartilhado, o terceiro passo pode falhar mesmo quando a API está correta.

É especialmente importante evitar que testes independentes dependam da ordem de execução.

Possíveis estratégias:

- Criar uma conta dedicada para os testes mutáveis.
- Criar um usuário novo para cada cenário quando for viável.
- Restaurar o estado inicial de maneira confiável.
- Utilizar uma base isolada por teste ou por fixture, conforme a arquitetura.
- Evitar compartilhar dados modificáveis entre testes que podem executar simultaneamente.

xUnit cria instâncias das classes de teste por caso, mas uma class fixture ou collection fixture pode ser compartilhada. Criar outra instância de UpdateUserTest não implica restaurar automaticamente o banco utilizado pela factory.

A aula relata todos os testes aprovados; não é possível determinar da transcrição o mecanismo exato de isolamento usado.

## 49. Complemento: testar falhas de autenticação ou unicidade na API

O professor apresenta duas funções de integração. Há situações adicionais pertinentes, porém não mostradas:

| Cenário adicional | Resultado esperado, conforme o contrato |
|---|---|
| Sem token | Normalmente HTTP 401 no esquema JWT |
| Token inválido ou expirado | Normalmente HTTP 401 |
| Token válido, mas política de autorização não satisfeita | HTTP 403, quando existir uma política aplicável |
| Troca para e-mail de outra conta | HTTP 400 e EMAIL_ALREADY_REGISTERED segundo a regra atual |
| E-mail original mantido | HTTP 204, sem falso erro de duplicidade |
| E-mail inválido | HTTP 400 e EMAIL_INVALID |
| Atualização bem-sucedida seguida de consulta | GET com nome e e-mail novos |

Essas expectativas devem respeitar a configuração real do middleware e do contrato de tratamento de erros. A aula não informa que exista uma política adicional de role no endpoint.

Não é necessário testar novamente todo o comportamento do middleware em cada endpoint se já houver cobertura transversal apropriada, mas os endpoints protegidos merecem uma estratégia explícita de cobertura.

## 50. Complemento: segurança dos campos que não devem mudar

O DTO não recebe senha, role ou o identificador da conta. Isso é uma decisão de desenho que reduz a superfície de atualização indevida.

Um teste complementar pode guardar os valores anteriores de propriedades que não fazem parte do fluxo e verificar que continuam iguais após Execute.

```csharp
var user = UserBuilder.Build();

var originalId = user.Id;
var originalIdentifier = user.UserIdentifier;
var originalPassword = user.Password;
var originalRole = user.Role;

var request = RequestUpdateUserJsonBuilder.Build();

await CreateUseCase(user).Execute(request);

user.Id.Should().Be(originalId);
user.UserIdentifier.Should().Be(originalIdentifier);
user.Password.Should().Be(originalPassword);
user.Role.Should().Be(originalRole);
```

A grafia das propriedades deve acompanhar a entidade do projeto. A intenção é garantir que apenas os campos autorizados sejam alterados. Nunca imprima senhas ou hashes reais nos resultados de teste.

A mudança de e-mail também pode exigir confirmação e outras medidas de segurança em um sistema de produção; esses aspectos foram discutidos como complementos na aula anterior e não são cobertos pelos testes apresentados aqui.

## 51. Matriz dos cenários demonstrados

| Projeto | Função de teste | Verificação principal |
|---|---|---|
| Validators.Test | Success | Solicitação válida |
| Validators.Test | Error_Name_Empty | Rejeição de nome vazio, espaços ou null |
| Validators.Test | Error_Email_Empty | Rejeição de e-mail vazio |
| Validators.Test | Error_Email_Invalid | Rejeição de formato inválido |
| UseCases.Test | Success | Ausência de exceção e alteração de Name e Email |
| UseCases.Test | Error_Name_Empty | Exceção com NAME_EMPTY |
| UseCases.Test | Error_Email_Already_Registered | Exceção com EMAIL_ALREADY_REGISTERED |
| WebApi.Test | Success | HTTP 204 |
| WebApi.Test | Error_Name_Empty | HTTP 400 e mensagem localizada |

São nove funções de teste descritas: quatro de validator, três de use case e duas de integração.

Por haver testes parametrizados com valores e culturas diferentes, a quantidade de funções não corresponde diretamente à quantidade total de casos executados. Os dados exatos de todos os parâmetros não são informados na transcrição.

## 52. Resultado no Test Explorer: 109 testes aprovados

O professor executou todos os testes no Visual Studio e informou que os projetos de use cases, Web API e validators passaram com sucesso.

| Marco da aula | Testes aprovados relatados |
|---|---:|
| Aula 207 | 93 |
| Aula 209 | 109 |
| Diferença | +16 |

A evolução descrita representa 16 casos a mais na suíte inteira em relação à última contagem apresentada. Isso não significa que existam 16 novas funções nesta aula, nem permite deduzir a divisão exata de casos sem o código e os dados de descoberta dos testes.

O resultado é o observado e narrado pelo professor, não uma execução independente desta documentação. Também não indica cobertura integral do código ou ausência de defeitos em todos os cenários possíveis.

A próxima funcionalidade anunciada é alterar a senha.

## 53. Armadilhas comuns e como evitá-las

| Armadilha | Consequência | Abordagem |
|---|---|---|
| Gerar um DTO inválido em vários campos para testar apenas um | Falha por motivo diferente do pretendido | Partir de um builder válido e alterar um campo |
| Supor que NotEmpty interrompe uma regra EmailAddress separada | Mensagens adicionais para e-mail vazio | Cascata na mesma cadeia ou condição |
| Configurar o e-mail ocupado com um valor diferente da request | Setup não correspondente | Configurar o argumento exato |
| Usar o e-mail atual como novo no teste de duplicidade | A consulta de unicidade não é executada | Definir e-mails distintos |
| Não aguardar ThrowAsync ou NotThrowAsync | Assertion assíncrona incompleta | Usar await |
| Verificar apenas IsValid ou o tipo de exceção | Teste pode passar por outro erro | Verificar mensagens e quantidade adequada |
| Chamar a mutação de passagem por referência | Confusão entre objeto e variável | Distinguir cópia da referência de ref |
| Tratar um mock de Commit como gravação no banco | Falsa confiança na persistência | Testar interações ou integração real |
| Verificar apenas status 204 para persistência | Pode deixar alteração incompleta passar | Consultar perfil após PUT |
| Compartilhar conta modificável entre testes | Testes interdependentes ou instáveis | Isolar os dados |

## 54. Exercícios de revisão

**1. Por que os testes de atualização de perfil foram divididos em três projetos?**

Para separar a verificação de regras de entrada, o comportamento do caso de uso e a comunicação HTTP. Assim é possível diagnosticar problemas em níveis diferentes.

**2. Para que serve RequestUpdateUserJsonBuilder?**

Para gerar dados válidos de nome e e-mail de forma reutilizável, permitindo que um teste altere especificamente o dado relevante ao cenário.

**3. Por que testar nome vazio, espaços e null?**

Porque todos representam falta de um valor utilizável para o nome, embora tenham representações distintas em runtime.

**4. Como impedir que um e-mail vazio origine também uma mensagem de formato inválido?**

Configurar a cascata Stop numa cadeia que começa por NotEmpty, ou condicionar a regra de formato a um e-mail preenchido. Regras independentes não são interrompidas automaticamente.

**5. Qual é a função de UserUpdateOnlyRepositoryBuilder?**

Criar um mock do repositório de atualização que devolva uma entidade User previamente definida quando consultada pelo ID configurado.

**6. Por que o argumento email de CreateUseCase é opcional?**

Porque somente certos testes precisam simular um endereço já utilizado. O caso comum não configura um endereço ocupado.

**7. Por que usar request.Email na configuração de e-mail ocupado?**

Para que o mock retorne true quando o use case consultar exatamente o endereço que a solicitação pretende adotar.

**8. Por que é necessário garantir que o novo endereço difere do e-mail atual no cenário de duplicidade?**

Porque a lógica da aula 208 consulta unicidade somente quando existe alteração do e-mail.

**9. Por que o teste consegue verificar diretamente a variável user depois de Execute?**

Porque o mock devolve uma referência à mesma instância da entidade, modificada pelo caso de uso.

**10. Isso quer dizer que a variável foi passada com ref?**

Não. A referência ao objeto foi copiada por valor, e ambas as variáveis apontam para a mesma instância. ref seria necessário para passar a própria variável por referência.

**11. O que NotThrowAsync verifica?**

Que a ação assíncrona executa e termina sem exceção. Não verifica por si só os campos modificados ou a persistência.

**12. Qual a utilidade de verificar GetErrors depois de ThrowAsync?**

Confirmar que a exceção possui o conteúdo previsto, e não apenas que uma exceção daquele tipo foi lançada.

**13. O teste de sucesso do endpoint espera qual código HTTP?**

204 No Content, pois a atualização bem-sucedida não retorna um DTO.

**14. Qual código HTTP é esperado para nome vazio?**

400 Bad Request, com a mensagem de obrigatoriedade localizada de acordo com o contrato do projeto.

**15. Um teste Theory representa necessariamente um único caso de teste?**

Não. Cada conjunto de argumentos de suas fontes de dados pode ser executado como um caso distinto.

**16. O que um teste adicional de e-mail inalterado poderia verificar?**

Que a atualização de nome é possível e que o repositório de consulta de unicidade não foi chamado.

**17. Como fortalecer a confiança na persistência da alteração?**

Além de verificar a chamada de Commit no teste unitário, enviar uma nova requisição GET após o PUT em um ambiente de integração apropriado e conferir os valores retornados.

**18. O resultado de 109 testes aprovados elimina a necessidade de novos testes?**

Não. Ele indica que os casos existentes passaram naquela execução; outros cenários podem continuar sem cobertura.

## 55. Mapa mental e conclusão

```mermaid
mindmap
  root((Testes de edição de perfil))
    Validator
      Bogus e RequestUpdateUserJsonBuilder
      Name: NotEmpty
      Email: NotEmpty
      EmailAddress
      Fact e Theory
    Use case
      LoggedUserBuilder
      UserReadOnlyRepositoryBuilder
        E-mail ocupado
      UserUpdateOnlyRepositoryBuilder
        Setup GetById
        ReturnsAsync
      UnitOfWorkBuilder
      NotThrowAsync
      ThrowAsync
      Mutação da mesma instância User
    Integração
      Fixture e token
      DoPut
      api/user
      HTTP 204
      HTTP 400
      Mensagens localizadas
    Complementos
      Verify das interações
      E-mail inalterado
      Sem persistência no erro
      GET depois do PUT
      Isolamento
    Resultado
      109 testes aprovados
      Próxima etapa: alteração de senha
```

A atualização do perfil agora possui verificações em diferentes níveis de responsabilidade.

- A classe de validação testa as regras de entrada.
- O caso de uso testa alterações de estado e falhas de negócio, utilizando mocks de dependências.
- Os testes de integração verificam a comunicação com a API e seus resultados HTTP.
- Os builders fornecem dados e dependências de forma reutilizável.

A principal conexão conceitual é entre os efeitos em memória, as interações de persistência e os efeitos observáveis pelo cliente HTTP. São verificações relacionadas, mas não equivalentes.

### Referências técnicas complementares

- [Microsoft Learn — Parâmetros de método e passagem por valor ou referência em C#](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/passing-reference-type-parameters)
- [Microsoft Learn — Testes de integração no ASP.NET Core](https://learn.microsoft.com/pt-br/aspnet/core/test/integration-tests)
- [FluentValidation — Validadores internos: NotEmpty e EmailAddress](https://docs.fluentvalidation.net/en/latest/built-in-validators.html)
- [FluentValidation — Cascade mode](https://docs.fluentvalidation.net/en/latest/cascade.html)
- [FluentValidation — Test extensions](https://docs.fluentvalidation.net/en/latest/testing.html)
- [Fluent Assertions — Assertions de exceção e métodos assíncronos](https://fluentassertions.com/exceptions/)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart)
- [xUnit — Sharing context between tests](https://xunit.net/docs/shared-context)
- [Bogus — Repositório e exemplos](https://github.com/bchavez/Bogus)
