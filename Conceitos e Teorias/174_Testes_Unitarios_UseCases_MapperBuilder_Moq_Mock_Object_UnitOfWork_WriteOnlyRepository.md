# Aula 174 — Testes unitários de Use Cases: AutoMapper real, Moq, Mock<T>, Unit of Work e repositório de escrita

> **Objetivo:** avançar na preparação do teste de cadastro de usuários, construir uma instância real de IMapper a partir do Profile da aplicação e substituir duas dependências de infraestrutura por objetos de teste criados com Moq.
>
> **Pré-requisitos:** [Aula 173 — Testes de Use Cases e CreateUseCase](173_Testes_Unitarios_UseCases_RegisterUserUseCase_Async_Task_CreateUseCase_Mocks_Dependencias.md), [Aula 107 — Configuração do AutoMapper](107_AutoMapper_Profile_CreateMap_e_registro_DI_na_Application.md), [Aula 103 — Unit of Work](103_Unit_of_Work_IUnitOfWork_Commit_e_transacoes_Entity_Framework_Core.md), [Aula 113 — Segregação de interfaces de repositório](113_SOLID_ISP_Interface_Segregation_Principle_ReadOnly_WriteOnly_Repository.md) e [Aula 160 — Persistência do usuário](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md).
>
> **Fonte:** transcrição de aproximadamente 14min48s (início da última fala), 506 linhas, conferida no TXT enviado. O professor instala AutoMapper e Moq em CommonTestUtilities, cria MapperBuilder, UnitOfWorkBuilder e um builder do repositório de escrita, substituindo três dos seis argumentos inicialmente nulos do RegisterUserUseCase.
>
> **Fidelidade:** os fragmentos C# são reconstruídos a partir da narração, com namespaces omitidos quando não identificados. A expressão transcrita como CreateMap ao retornar IMapper é normalizada para CreateMapper(), que é o método de MapperConfiguration destinado a criar o mapper. A ordem dos argumentos confirmada na aula é: mapper na primeira posição, repositório de escrita na quarta e unidade de trabalho na última. A aula não resolve as outras três dependências nem demonstra a execução bem-sucedida do teste. Os exemplos marcados como complementos são explicações adicionais, não alterações executadas pelo professor. Nenhum fragmento foi compilado independentemente.

## 1. Retomando o problema da aula anterior

Na aula 173, o professor escreveu o cenário de sucesso de RegisterUserUseCaseTest utilizando xUnit, um builder de request e FluentAssertions.

O teste depende de uma instância do RegisterUserUseCase. Entretanto, seu construtor exige seis dependências. A aplicação normal utiliza o contêiner de injeção de dependência para fornecê-las, enquanto o teste construirá o objeto manualmente.

Nesta aula, o professor começa passando null nos seis argumentos para satisfazer provisoriamente a quantidade de parâmetros:

```csharp
private RegisterUserUseCase CreateUseCase()
{
    // Estado provisório, não executar o teste assim.
    return new RegisterUserUseCase(
        null, null, null, null, null, null);
}
```

Isso não significa que as dependências sejam opcionais. Com nullable reference types habilitado, o código pode apresentar avisos e, conforme a configuração de compilação, esses avisos podem ser tratados como erros. Mesmo que compile, uma dependência nula poderá provocar NullReferenceException quando for utilizada, ou falhar antes, se o construtor validar os argumentos.

A intenção é substituir cada null por um objeto adequado ao cenário de teste.

## 2. Quais dependências serão reais e quais serão substituídas?

O professor decide utilizar o mapper real e substituir as demais dependências por implementações de teste.

| Dependência | Responsabilidade | Estratégia | Estado ao final da aula |
|---|---|---|---|
| IMapper | Converter a requisição em entidade | AutoMapper real | Configurado |
| IPasswordEncryptor | Gerar o hash da senha | Double de teste | Pendente |
| IUserReadOnlyRepository | Consultar existência de usuário/e-mail | Double de teste | Pendente |
| IUserWriteOnlyRepository | Receber a entidade para gravação | Mock com Moq | Configurado |
| IUnitOfWork | Confirmar a persistência | Mock com Moq | Configurado |
| IAccessTokenGenerator | Produzir o token | Double de teste | Pendente |

O ponto central é a diferença entre **a unidade que se deseja testar** e os serviços com os quais ela colabora.

O RegisterUserUseCase continua sendo uma instância real. Os objetos que ele recebe podem ser reais ou substituídos, dependendo do objetivo do teste.

```text
RegisterUserUseCaseTest
        |
        v
RegisterUserUseCase (real)
        |
        +-- IMapper --------------------> AutoMapper real
        +-- IUserWriteOnlyRepository ---> Mock
        +-- IUnitOfWork ----------------> Mock
        +-- IPasswordEncryptor ---------> pendente
        +-- IUserReadOnlyRepository ----> pendente
        +-- IAccessTokenGenerator ------> pendente
```

O objetivo não é iniciar a API, realizar uma consulta MySQL ou confirmar uma transação real. É observar como a regra de negócio se comporta diante de entradas e dependências controladas.

## 3. Por que utilizar AutoMapper real?

Durante o cadastro, o use case utiliza IMapper para converter o DTO de entrada em uma entidade User.

Exemplo conceitual:

```csharp
var user = _mapper.Map<User>(request);
```

A entidade resultante será utilizada pelas operações seguintes. Portanto, neste teste, o professor deseja que a transformação realmente ocorra.

O mapper pode ser utilizado localmente sem iniciar um servidor HTTP ou estabelecer uma conexão com o banco. As regras de mapeamento da aplicação já existem na classe AutoMapping, estudada na aula 107.

**Precisão:** usar AutoMapper real é uma escolha de escopo do teste. Não é uma obrigação de todos os testes unitários. Seria possível substituir IMapper e testar as regras de mapeamento separadamente. Neste curso, o mapper real simplifica a preparação e permite observar o resultado do mapeamento utilizado pelo fluxo.

## 4. CommonTestUtilities: por que centralizar a configuração?

O professor ressalta que, no início dos testes de use cases, ainda não existe uma base de utilitários pronta. É normal criar várias classes auxiliares nessa etapa.

Em vez de repetir a configuração do AutoMapper em todos os testes, cria uma classe reutilizável chamada MapperBuilder.

Estrutura lógica ao final da aula:

```text
CommonTestUtilities/
  Mapper/
    MapperBuilder.cs
  Repositories/
    UnitOfWorkBuilder.cs
    UserWriteOnlyRepositoryBuilder.cs

UseCases.Test/
  Users/
    Register/
      RegisterUserUseCaseTest.cs
```

A grafia dos namespaces e a localização de outros arquivos da solução não são completamente exibidas na transcrição.

Cada builder centraliza a criação de uma dependência. Isso permite reutilizá-la em testes de cadastro e, posteriormente, em outros casos de uso que precisem do mesmo contrato.

Esse padrão complementa o RequestRegisterUserJsonBuilder da aula 171: um cria os dados de entrada; os novos builders criam as dependências necessárias à execução.

## 5. Instalar AutoMapper no projeto de utilitários

A interface IMapper não estava disponível em CommonTestUtilities. O professor abre Manage NuGet Packages no Visual Studio, seleciona Browse, procura AutoMapper e instala o pacote.

Como o mapper deve reutilizar o Profile da aplicação, também adiciona uma referência de projeto para CashFlow.Application.

São dois tipos diferentes de dependência:

| Dependência | O que disponibiliza |
|---|---|
| Pacote NuGet AutoMapper | IMapper, MapperConfiguration, Profile e APIs de mapeamento |
| Project Reference para CashFlow.Application | A classe AutoMapping e os mapeamentos definidos pelo projeto |

Importar um namespace por using não instala um pacote nem adiciona referência a outro projeto. O using apenas torna os nomes de tipos acessíveis de maneira mais conveniente no arquivo.

**Complemento:** a versão do pacote não é informada. Deve-se preservar a compatibilidade com a versão utilizada pela Application, evitando atualizar a biblioteca apenas para construir os testes.

## 6. Implementando MapperBuilder

A classe criada pelo professor possui um método público e estático chamado Build, que retorna IMapper.

Reconstrução da implementação no formato da API utilizado na aula:

```csharp
using AutoMapper;
// Importar também o namespace de AutoMapping.

public class MapperBuilder
{
    public static IMapper Build()
    {
        var mapper = new MapperConfiguration(config =>
        {
            config.AddProfile(new AutoMapping());
        });

        return mapper.CreateMapper();
    }
}
```

A classe MapperBuilder não precisa ser instanciada para chamar Build, pois o método é static. Seria possível declarar a própria classe como static se ela contivesse apenas membros estáticos, mas essa alteração não foi necessária para acompanhar a aula.

O método realiza três operações:

1. Constrói uma configuração de mapeamento.
2. Adiciona o Profile já existente na aplicação.
3. Cria e retorna uma instância real de IMapper.

### MapperConfiguration

É o objeto que armazena as regras de mapeamento que serão utilizadas pelo mapper. Não é o próprio objeto de execução do mapeamento.

### A expressão lambda de configuração

```csharp
config => config.AddProfile(new AutoMapping())
```

A expressão fornece uma ação que será executada durante a configuração do AutoMapper. O parâmetro config é fornecido pela biblioteca; não é uma variável global nem um objeto que precisa ser instanciado manualmente pelo teste.

A forma com chaves, mostrada acima, e a forma de uma única expressão representam a mesma operação neste exemplo.

### AddProfile

Adiciona à configuração um Profile que contém os mapeamentos definidos na Application.

```csharp
config.AddProfile(new AutoMapping());
```

O professor reutiliza AutoMapping em vez de escrever uma segunda coleção de CreateMap exclusivamente para os testes.

Isso evita que o teste utilize regras de conversão diferentes das regras da aplicação.

### CreateMapper versus CreateMap

A transcrição confunde os dois nomes ao descrever o retorno do builder. Tecnicamente, são operações diferentes:

| Método | Responsabilidade |
|---|---|
| CreateMap<TSource, TDestination>() | Declara uma regra de mapeamento na configuração/Profile |
| AddProfile(...) | Incorpora as regras de um Profile |
| CreateMapper() | Cria um IMapper a partir de MapperConfiguration |
| Map<TDestination>(source) | Executa um mapeamento sobre um objeto |

A linha que devolve IMapper é mapper.CreateMapper(), não mapper.CreateMap().

A variável mapper no exemplo contém uma MapperConfiguration, apesar do nome escolhido pelo professor. Denominá-la configuration tornaria essa diferença mais explícita.

**Compatibilidade:** o exemplo reproduz a forma de construção ensinada. Em versões da biblioteca que exigem argumentos adicionais no construtor de MapperConfiguration, como ILoggerFactory, deve-se adaptar a chamada à versão do projeto. A transcrição não informa qual versão está instalada.

## 7. Injeção de dependência sem utilizar o contêiner da aplicação

Na Application, o AutoMapper foi registrado em DependencyInjectionExtension para ser fornecido automaticamente ao use case.

No teste, o professor não inicializa esse contêiner. Cria diretamente a dependência:

```csharp
var mapper = MapperBuilder.Build();
```

E a utiliza como primeiro argumento de RegisterUserUseCase:

```csharp
return new RegisterUserUseCase(
    mapper, null, null, null, null, null);
```

O contêiner de DI não é sinônimo de injeção de dependência.

Ao receber IMapper pelo construtor, RegisterUserUseCase não precisa saber se o objeto foi criado pelo contêiner da aplicação, pelo MapperBuilder ou por uma biblioteca de testes. O fornecimento manual também é injeção de dependência.

Esse desacoplamento favorece a testabilidade: o teste pode controlar quais implementações participam da execução.

## 8. Por que substituir os repositórios e a unidade de trabalho?

O use case depende de interfaces, enquanto as implementações concretas de persistência ficam na Infrastructure.

O método Execute solicita operações como adicionar o usuário e confirmar as alterações. A responsabilidade de executar essas operações pertence aos serviços de infraestrutura.

Trecho conceitual do fluxo:

```csharp
await _userWriteOnlyRepository.Add(user);
await _unitOfWork.Commit();
```

Um teste unitário do fluxo de cadastro não precisa verificar o comportamento real do EF Core, do MySQL ou do mecanismo de transações.

Utilizar o banco real neste teste introduziria preocupações adicionais: estado dos dados, configuração de conexão, tempo de execução, isolamento, limpeza de registros e possíveis indisponibilidades.

Ao substituir os repositórios, é possível testar a regra de negócio sem esses fatores externos.

Isso não torna os testes de persistência dispensáveis. Os testes de integração continuam necessários para verificar consultas, restrições, gravações e transações reais.

## 9. Conhecendo Moq

Moq é a biblioteca selecionada nesta aula para criar objetos de teste a partir das interfaces existentes.

O professor instala o pacote NuGet chamado Moq em CommonTestUtilities.

A diferença entre os nomes é importante:

- Moq: nome do pacote e namespace da biblioteca.
- Mock<T>: classe genérica utilizada para criar e configurar o objeto simulado.
- Object: propriedade que expõe a instância que implementa a interface solicitada.

```csharp
using Moq;

var mock = new Mock<IUnitOfWork>();
IUnitOfWork unitOfWork = mock.Object;
```

O teste não passa o objeto Mock<IUnitOfWork> diretamente ao use case. Passa a instância IUnitOfWork disponibilizada pela propriedade Object.

O Mock<T> é o objeto utilizado para administrar a simulação; Object é o objeto que será consumido pela unidade testada.

### O papel de T em Mock<T>

T é um parâmetro de tipo genérico.

Ao utilizar Mock<IUnitOfWork>, informa-se à biblioteca qual contrato deve ser implementado pelo objeto gerado.

```text
Mock<IUnitOfWork>
     |
     +-- configuração de comportamento
     +-- registro de chamadas
     +-- Object --> instância que implementa IUnitOfWork
```

A biblioteca permite criar doubles sem escrever manualmente uma classe concreta para cada interface.

**Precisão terminológica:** o professor chama esses objetos de implementações fake ou mocks. O termo geral é test double. Um fake, em sentido mais estrito, possui uma implementação funcional simplificada, como um repositório em memória. O objeto criado com Moq pode atuar como stub, mock ou spy, conforme sua configuração e utilização. Retomar a tabela de doubles da aula 173.

## 10. Implementando UnitOfWorkBuilder

O professor cria a pasta Repositories em CommonTestUtilities e adiciona a classe UnitOfWorkBuilder.

A implementação concreta de UnitOfWork na Infrastructure é internal. Portanto, ela não pode ser instanciada diretamente em outro assembly sem algum mecanismo explícito de exposição, como InternalsVisibleTo.

Mas essa restrição não é o motivo fundamental de utilizar o mock: mesmo se a implementação concreta fosse pública, o teste pretende trabalhar com o contrato IUnitOfWork e evitar a transação real.

Reconstrução:

```csharp
using Moq;
// Importar o namespace de IUnitOfWork.

public class UnitOfWorkBuilder
{
    public static IUnitOfWork Build()
    {
        var mock = new Mock<IUnitOfWork>();
        return mock.Object;
    }
}
```

O método Build cria um novo mock e devolve uma instância compatível com a interface exigida pelo use case.

A criação da dependência no teste fica reduzida a:

```csharp
var unitOfWork = UnitOfWorkBuilder.Build();
```

O professor substitui o último null do construtor.

```csharp
return new RegisterUserUseCase(
    mapper, null, null, null, null, unitOfWork);
```

## 11. Por que Commit não precisa de uma configuração de retorno nesta aula?

O contrato de Commit é assíncrono e retorna Task, sem um resultado de negócio.

Exemplo de assinatura:

```csharp
public interface IUnitOfWork
{
    Task Commit();
}
```

Task representa uma operação cuja conclusão pode ser aguardada. Task<T> representa uma operação assíncrona que também produz um valor de tipo T.

| Assinatura | O que representa |
|---|---|
| void Commit() | Operação síncrona sem valor de retorno |
| Task Commit() | Operação assíncrona sem resultado de negócio |
| Task<bool> Commit() | Operação assíncrona com resultado booleano |

O professor utiliza a configuração padrão do Moq, sem Setup, para permitir que o use case aguarde a conclusão de Commit.

No comportamento Loose padrão das versões modernas do Moq, chamadas não configuradas podem retornar valores padrão apropriados, incluindo tarefas concluídas para métodos Task. Isso não equivale a uma transação executada.

**Complemento técnico:** o comportamento depende da configuração e versão da biblioteca. Quando o teste precisa expressar explicitamente que Commit conclui com sucesso, pode-se escrever:

```csharp
var mock = new Mock<IUnitOfWork>();

mock.Setup(unitOfWork => unitOfWork.Commit())
    .Returns(Task.CompletedTask);
```

Task.CompletedTask é uma tarefa já concluída com sucesso, sem valor de resultado.

Esse Setup é um exemplo adicional; o professor não o adiciona nesta gravação.

## 12. Implementando UserWriteOnlyRepositoryBuilder

O mesmo raciocínio é aplicado ao repositório de escrita.

Sua responsabilidade é receber a entidade a ser persistida. O método Add do contrato atual retorna Task e não produz um valor de negócio.

A classe auxiliar segue a mesma convenção de nomes:

```csharp
using Moq;
// Importar o namespace de IUserWriteOnlyRepository.

public class UserWriteOnlyRepositoryBuilder
{
    public static IUserWriteOnlyRepository Build()
    {
        var mock = new Mock<IUserWriteOnlyRepository>();
        return mock.Object;
    }
}
```

No teste:

```csharp
var writeRepository =
    UserWriteOnlyRepositoryBuilder.Build();
```

O professor insere esse objeto no quarto argumento do construtor.

Não há gravação real de User nem interação com MySQL. O objeto apenas oferece uma implementação do contrato para que a unidade testada possa realizar suas chamadas.

**Complemento:** não é correto generalizar que qualquer repositório de escrita jamais retorna valores. Essa é uma característica da interface específica do CashFlow. Um contrato de escrita poderia retornar uma entidade, um identificador, uma contagem de registros ou outro resultado.

## 13. Consolidação de CreateUseCase

Ao final da aula, o método auxiliar reúne três builders.

```csharp
private RegisterUserUseCase CreateUseCase()
{
    var mapper = MapperBuilder.Build();
    var unitOfWork = UnitOfWorkBuilder.Build();
    var writeRepository =
        UserWriteOnlyRepositoryBuilder.Build();

    return new RegisterUserUseCase(
        mapper,
        null,
        null,
        writeRepository,
        null,
        unitOfWork);
}
```

A ordem dos três argumentos preenchidos corresponde à indicada pelo professor. Os outros três argumentos são mantidos como null porque ainda não tiveram suas implementações de teste preparadas.

O cenário de sucesso da aula 173 pode continuar utilizando o método auxiliar:

```csharp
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
```

**Atenção:** esse teste ainda não está completo. As três dependências nulas podem impedir a execução ou provocar falhas durante Execute. A gravação termina antes da configuração do repositório de leitura, do serviço de senha e do gerador de token.

Centralizar o Arrange em CreateUseCase evita repetir toda a construção nos cenários de sucesso e de erro. Cada chamada aos builders apresentados cria novos objetos, o que ajuda a manter a independência entre os testes.

## 14. Bogus, AutoMapper, Moq, xUnit e FluentAssertions: funções distintas

| Biblioteca | Responsabilidade nos testes |
|---|---|
| Bogus | Gerar dados fictícios para o request |
| AutoMapper | Transformar objetos conforme os Profiles reais |
| Moq | Criar e controlar substitutos de dependências |
| xUnit | Descobrir e executar os métodos de teste |
| FluentAssertions | Expressar as verificações do resultado |

Moq não substitui Bogus. Gerar um e-mail fictício é diferente de configurar um repositório para informar se aquele e-mail já existe.

Moq também não substitui o mecanismo de assertions. O teste ainda precisa verificar o resultado esperado e, quando relevante, as chamadas às dependências.

## 15. Setup, Returns e Verify — complemento conceitual

Nesta gravação, os mocks são simples e não recebem configurações de comportamento. A próxima aula foi anunciada para tratar das dependências que devolvem valores.

Para compreender por que esses casos são diferentes, considere uma interface que consulta a existência de um usuário:

```csharp
var mock = new Mock<IUserReadOnlyRepository>();

mock.Setup(repository =>
        repository.ExistsUserWithEmail(It.IsAny<string>()))
    .ReturnsAsync(true);
```

Esse exemplo é uma antecipação didática baseada no contrato estudado na aula 159, não uma implementação demonstrada nesta gravação.

- Setup seleciona o membro e os argumentos para os quais se deseja configurar um comportamento.
- It.IsAny<string>() aceita qualquer argumento string que corresponda à chamada.
- ReturnsAsync(true) configura uma tarefa que devolve true.

Uma consulta de existência exige um resultado de negócio. Para testar e-mail disponível ou duplicado, deve-se controlar explicitamente esse resultado, em vez de depender de um valor padrão acidental.

### Verificando interações

O mock também pode permitir verificar se uma operação foi solicitada:

```csharp
var unitOfWorkMock = new Mock<IUnitOfWork>();

// Após executar uma unidade configurada com unitOfWorkMock.Object:
unitOfWorkMock.Verify(
    unitOfWork => unitOfWork.Commit(),
    Times.Once());
```

O exemplo pressupõe que a instância Object tenha sido fornecida ao use case e que o cenário tenha sido executado.

Verify examina as chamadas registradas pelo Moq. Não verifica se ocorreu uma transação real.

Os builders desta aula devolvem apenas a interface. Isso atende à preparação simples do curso, mas oculta o objeto Mock<T> do método de teste. Se posteriormente for necessário configurar ou verificar interações, uma alternativa é devolver o Mock<T> ou manter uma referência a ele na preparação do teste.

Essa mudança é uma possibilidade de desenho dos testes, não uma refatoração realizada pelo professor.

### Loose versus Strict

O comportamento Loose permite chamadas não configuradas e utiliza valores padrão adequados. MockBehavior.Strict exige que as chamadas estejam previamente configuradas e lança uma exceção para interações sem configuração.

```csharp
var mock = new Mock<IUnitOfWork>(MockBehavior.Strict);

mock.Setup(unitOfWork => unitOfWork.Commit())
    .Returns(Task.CompletedTask);
```

Strict pode ajudar a detectar interações não previstas, mas também pode tornar a preparação mais detalhada e os testes mais acoplados à implementação. Escolher a estratégia conforme o comportamento que se deseja verificar.

## 16. Limites: o que um mock realmente comprova?

Quando o professor afirma que o mock responde como se tivesse realizado a operação, significa que o substituto permite controlar ou simular o comportamento observável do contrato.

Isso não implica que o comportamento real foi executado.

| Evidência | Conclusão válida |
|---|---|
| Add do mock conclui | O fluxo pode prosseguir sem persistência real |
| Verify confirma chamada de Add | A unidade solicitou a adição |
| Verify confirma chamada de Commit | A unidade solicitou a confirmação |
| Um teste com banco confirma o registro | A persistência funcionou naquele cenário de integração |

A distinção protege contra falsos positivos de interpretação. Um teste unitário bem-sucedido não demonstra, sozinho, que o SQL está correto, que as migrations foram aplicadas ou que o banco garante a unicidade do e-mail.

Também não basta construir um mock para garantir a chamada de um método: se a interação for uma exigência do comportamento, o teste precisa verificá-la de forma apropriada.

## 17. Revisão e exercícios

1. Por que o teste de RegisterUserUseCase pode utilizar AutoMapper real sem iniciar a API?
2. Qual a diferença entre MapperConfiguration, Profile, CreateMap, CreateMapper e Map?
3. Por que CommonTestUtilities precisa de uma referência para CashFlow.Application?
4. Qual a diferença entre o pacote Moq, a classe Mock<T> e a propriedade Object?
5. Por que passar null no construtor não resolve a dependência de verdade?
6. Qual a diferença entre Task e Task<bool> no contexto da configuração de mocks?
7. Escreva um builder que retorne uma implementação de IUnitOfWork.
8. Explique por que um mock de repositório não comprova que o usuário foi persistido.
9. Qual a vantagem de centralizar a construção do caso de uso em CreateUseCase?
10. Como Setup e Verify podem ser utilizados para controlar e verificar comportamentos de uma dependência?

## 18. Resumo e mapa mental

```text
Testes de Use Cases
  |
  +-- CommonTestUtilities
  |     +-- MapperBuilder
  |     |     +-- MapperConfiguration
  |     |     +-- AddProfile(new AutoMapping())
  |     |     +-- CreateMapper() -> IMapper real
  |     |
  |     +-- UnitOfWorkBuilder
  |     |     +-- new Mock<IUnitOfWork>()
  |     |     +-- .Object
  |     |
  |     +-- UserWriteOnlyRepositoryBuilder
  |           +-- new Mock<IUserWriteOnlyRepository>()
  |           +-- .Object
  |
  +-- RegisterUserUseCaseTest
        +-- CreateUseCase()
        +-- 3 dependências preenchidas
        +-- 3 dependências ainda pendentes
        +-- Success() ainda não executado com sucesso
```

A aula introduz a composição controlada das dependências de um caso de uso. O mapper utiliza o Profile real da Application, enquanto o repositório de escrita e a unidade de trabalho são substituídos por mocks que não executam operações de persistência.

A próxima etapa anunciada é configurar os três serviços restantes, cujos comportamentos precisam fornecer valores ao fluxo de cadastro.

## Referências e continuidade

- [Aula 173 — Testes de Use Cases](173_Testes_Unitarios_UseCases_RegisterUserUseCase_Async_Task_CreateUseCase_Mocks_Dependencias.md)
- [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 158 — Hashing de senhas](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 104 — Task e programação assíncrona](104_Tasks_Programacao_Assincrona_async_await_TaskDelay_e_Task_de_T.md)
- [AutoMapper — Configuration](https://docs.automapper.io/en/stable/Configuration.html) (consulta complementar)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (consulta complementar)
