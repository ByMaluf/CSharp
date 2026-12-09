# Aula 177 — Testes de erro do RegisterUserUseCase: Func, lambdas assíncronas, ThrowAsync e ExceptionAssertions

> **Objetivo:** testar o comportamento do caso de uso diante de uma requisição inválida, compreender por que a operação precisa ser armazenada em um delegate antes de ser executada e utilizar FluentAssertions para verificar o tipo da exceção e as mensagens de validação.
>
> **Pré-requisitos:** [Aula 176 — Teste do caminho feliz](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md), [Aula 175 — Configuração de mocks](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md), [Aula 171 — Builder e testes do RegisterUserValidator](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md), [Aula 104 — Tasks, async e await](104_Tasks_Programacao_Assincrona_async_await_TaskDelay_e_Task_de_T.md) e [Aula 114 — Exceções e GetErrors](114_SOLID_OCP_Open_Closed_Principle_Polimorfismo_ExceptionFilter_StatusCode_GetErrors.md).
>
> **Fonte:** transcrição de aproximadamente 16min38s até o início da última fala, 506 linhas, conferida diretamente no TXT enviado. O professor implementa o teste de nome vazio, verifica ErrorOnValidationException com ThrowAsync, examina a quantidade e o conteúdo das mensagens com Where e demonstra propositalmente a falha da assertion ao trocar o campo inválido para e-mail. Restaura o teste original e relata sua aprovação.
>
> **Fidelidade:** os exemplos C# são reconstruídos a partir da narração e do padrão das aulas anteriores. Error_Name_Empty é um nome ilustrativo para o método de teste. A grafia ResponseRegisteredUserJson e ResourceErrorMessages.NAME_EMPTY segue os materiais anteriores e deve ser ajustada aos identificadores reais da solução, caso sejam diferentes. A expressão transcrita como shows é normalizada para Should(). O professor identifica um Func com Task do tipo de resposta; as explicações sobre inferência de tipos, delegates e closures aprofundam esse conceito. O teste de e-mail duplicado ainda não é implementado. Os resultados apresentados são os relatados na gravação; nenhum fragmento foi compilado ou executado independentemente.

## 1. Do caminho feliz aos cenários de erro

Na aula 176, o teste Success comprovou que o RegisterUserUseCase devolve uma resposta não nula, com nome igual ao request e token preenchido, quando recebe dados válidos e o repositório simulado informa que o e-mail ainda não existe.

Mas um caso de uso também possui comportamentos esperados diante de condições inválidas.

| Cenário | Resultado esperado | Situação ao final desta aula |
|---|---|---|
| Request válido e e-mail disponível | Resposta normal | Testado na aula 176 |
| Nome vazio | ErrorOnValidationException com erro de nome | Implementado e aprovado |
| E-mail ativo já cadastrado | ErrorOnValidationException com erro de duplicidade | Pendente |
| Outras entradas inválidas | Erros correspondentes às regras | Não implementadas como testes de use case nesta gravação |

Um teste que espera uma exceção não é um teste que deve falhar. Ele deve ser aprovado quando a exceção esperada ocorre e satisfaz as condições verificadas.

O termo sad path ou unhappy path pode ser utilizado para representar cenários em que o fluxo não segue o caminho feliz.

## 2. Cobertura de código: linhas, decisões e comportamentos

O professor reforça a importância de exercitar as diferentes decisões existentes no método Validate.

A lógica conceitual do cadastro contém duas verificações relevantes:

```text
Validar request
      |
      v
Consultar existência do e-mail
      |
      +-- existe? sim -> acrescentar erro de duplicidade
      |
      v
Resultado da validação é inválido?
      |
      +-- sim -> lançar ErrorOnValidationException
      |
      +-- não -> continuar o cadastro
```

A execução de Success percorreu o caminho em que o e-mail não existe e a validação é bem-sucedida. O novo teste força a condição que provoca o lançamento da exceção, sem ativar a duplicidade.

O professor propõe testes específicos para entrar nas diferentes condições if e, quando houver if/else, cobrir ambos os caminhos.

### Precisão: cobertura de linhas não é a mesma coisa que cobertura de comportamentos

| Tipo de cobertura | Pergunta |
|---|---|
| Line coverage | Quais linhas executáveis foram percorridas? |
| Branch coverage | Quais alternativas das decisões foram exercitadas? |
| Condition coverage | Quais valores lógicos das condições foram exercitados? |
| Cobertura de comportamentos | Os cenários relevantes foram verificados por assertions apropriadas? |

Exercitar uma linha não significa automaticamente que o resultado daquela operação está correto. Uma suíte pode ter alta cobertura e ainda utilizar assertions insuficientes.

O objetivo é cobrir os comportamentos relevantes, e não apenas executar mecanicamente todas as instruções. Para combinações de condições, entradas e estados, a quantidade de caminhos possíveis pode crescer rapidamente.

Nesta gravação não é apresentada uma ferramenta de medição de cobertura nem um percentual. O professor explica a estratégia e implementa um cenário adicional.

## 3. Em qual ponto o caso de uso lança a exceção?

O professor abre RegisterUserUseCase e identifica o método privado Validate.

Reconstrução conceitual da parte relevante, baseada nas aulas anteriores:

```csharp
private async Task Validate(RequestRegisterUserJson request)
{
    var validator = new RegisterUserValidator();
    var result = validator.Validate(request);

    var emailExists =
        await _userReadOnlyRepository.ExistsUserWithEmail(request.Email);

    if (emailExists)
    {
        // Adiciona o erro de e-mail duplicado ao resultado.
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

O fragmento é ilustrativo: não reproduz a implementação integral de Validate nem a linha de criação do erro de duplicidade.

O comportamento relevante é que o validador produz um resultado, a consulta pode acrescentar um erro e o caso de uso transforma a lista de erros em uma exceção própria da aplicação.

**Distinção:** o RegisterUserValidator não precisa lançar essa exceção diretamente. Ele retorna o ValidationResult. É o caso de uso que interpreta IsValid e decide lançar ErrorOnValidationException.

O teste deve observar a operação pública Execute. Não é necessário tornar Validate público apenas para poder testá-lo.

## 4. Arrange: construir um request válido e invalidar somente o nome

O professor reutiliza RequestRegisterUserJsonBuilder, assim como no teste Success.

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

request.Name = string.Empty;

var useCase = CreateUseCase();
```

O primeiro comando cria uma entrada válida. O segundo altera deliberadamente uma única propriedade, de forma que o erro esperado seja provocado.

Essa estratégia ajuda a isolar a condição que o teste pretende verificar.

| Propriedade | Estado |
|---|---|
| Name | Vazio, propositalmente inválido |
| Email | Válido, fornecido pelo builder |
| Password | Válida, fornecida pelo builder |

O repositório de leitura continua sem Setup específico. No comportamento Loose usual do Moq demonstrado na aula 176, a consulta Task<bool> devolve false após await. Assim, não é acrescentado um erro de duplicidade.

O cenário esperado é uma lista com exatamente um erro, relacionado ao nome.

**Cuidado:** esse resultado depende de as outras propriedades satisfazerem os validadores. Se o builder passar a gerar uma senha inválida, por exemplo, a assertion da quantidade de erros poderá falhar mesmo que a regra de nome continue correta.

## 5. Por que não executar o use case imediatamente?

No teste de sucesso, a operação é chamada diretamente:

```csharp
var result = await useCase.Execute(request);
```

Essa abordagem é adequada porque se espera receber o DTO da resposta.

No teste de erro, Execute deve lançar ErrorOnValidationException. Se o código acima for executado fora de uma assertion que capture a exceção, o fluxo normal do teste será interrompido antes das verificações seguintes.

```csharp
// Incorreto para este cenário:
var result = await useCase.Execute(request);

// Se Execute lançar, esta linha não será alcançada normalmente.
result.Should().NotBeNull();
```

O problema não é a sintaxe da atribuição: ela continua válida em C#. O problema é a estratégia de execução para um teste cujo resultado esperado é uma exceção.

A solução é entregar ao mecanismo de assertion uma operação que ainda não tenha sido executada, para que ele possa invocá-la, aguardar sua conclusão e avaliar a exceção.

## 6. Armazenando a operação em uma lambda assíncrona

O professor substitui a chamada direta por uma expressão lambda:

```csharp
var act = async () => await useCase.Execute(request);
```

A variável act não armazena o DTO retornado pelo caso de uso. Ela armazena um delegate que pode ser invocado posteriormente.

A expressão pode ser interpretada em partes:

| Elemento | Significado |
|---|---|
| async | Permite a utilização de await no corpo da lambda |
| () | A função não exige argumentos na invocação |
| => | Separa os parâmetros do corpo da expressão |
| await useCase.Execute(request) | Operação que será realizada quando a função for invocada |
| var act | Variável cujo tipo é inferido pelo compilador |

**Importante:** a criação do delegate não executa o método Execute.

As duas linhas abaixo representam momentos diferentes:

```csharp
var act = async () => await useCase.Execute(request);
// Neste momento, a operação está preparada.

await act();
// Neste momento, a operação é invocada e aguardada.
```

O segundo comando é apenas uma ilustração. No teste final, não se deve executar act manualmente antes de ThrowAsync, pois isso faria a exceção escapar da assertion e poderia executar a operação duas vezes.

## 7. Delegate, Func e Action

**Aprofundamento conceitual.** Um delegate é um tipo que representa uma referência tipada a uma operação invocável.

C# fornece tipos genéricos de delegate, entre eles Func e Action.

| Tipo | Parâmetros de entrada | Retorno |
|---|---|---|
| Action | Nenhum | void |
| Action<string> | Uma string | void |
| Func<int> | Nenhum | int |
| Func<int, bool> | Um int | bool |
| Func<Task> | Nenhum | Task |
| Func<Task<ResponseRegisteredUserJson>> | Nenhum | Task de resposta |

Nos tipos Func, o último argumento genérico representa o tipo de retorno. Os anteriores representam os tipos dos parâmetros de entrada.

Exemplo simples:

```csharp
Func<int, int> doubleNumber = number => number * 2;

int result = doubleNumber(5); // 10
```

O delegate possui uma assinatura: recebe int e devolve int.

### Qual é o tipo de act?

Como Execute retorna Task<ResponseRegisteredUserJson>, a lambda assíncrona com expressão que devolve o resultado pode ser representada explicitamente assim:

```csharp
Func<Task<ResponseRegisteredUserJson>> act =
    async () => await useCase.Execute(request);
```

Essa é a forma conceitualmente equivalente à declaração com var nas versões modernas de C# que permitem a inferência do tipo natural da lambda.

Uma alternativa é não devolver o DTO da operação, pois o teste deseja observar a exceção:

```csharp
Func<Task> act = async () =>
{
    await useCase.Execute(request);
};
```

As duas formas permitem representar a operação assíncrona. A primeira conserva o tipo do resultado; a segunda representa apenas a conclusão da tarefa.

Evitar Action ou async void para essa finalidade: o mecanismo de teste precisa poder aguardar a conclusão e observar falhas assíncronas.

## 8. Lambda, método nomeado e captura de variáveis

O professor demonstra que a expressão lambda pode ser compreendida como uma função armazenada em uma variável.

Uma alternativa ilustrativa usando função local seria:

```csharp
var request = RequestRegisterUserJsonBuilder.Build();
request.Name = string.Empty;

var useCase = CreateUseCase();

async Task<ResponseRegisteredUserJson> ExecuteInvalidRequest()
{
    return await useCase.Execute(request);
}

Func<Task<ResponseRegisteredUserJson>> act =
    ExecuteInvalidRequest;
```

A expressão lambda evita a necessidade de declarar essa função separadamente.

### Closure: por que act pode acessar request e useCase?

Embora a lambda possua uma lista de parâmetros vazia, ela consegue utilizar as variáveis locais request e useCase declaradas no escopo externo.

```csharp
var act = async () => await useCase.Execute(request);
```

Esse mecanismo é conhecido como captura de variáveis, associado ao conceito de closure.

O delegate mantém acesso ao contexto necessário à execução posterior. Não é obrigatório passar esses objetos novamente ao invocar act().

**Complemento:** a captura não implica copiar automaticamente os objetos nem congelar seus estados. Se o request for modificado depois de criar a lambda e antes de executá-la, o código poderá observar os valores modificados.

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

Func<Task> act = async () =>
{
    await useCase.Execute(request);
};

// A lambda ainda não executou.
request.Name = string.Empty;
```

No teste apresentado pelo professor, a modificação é realizada antes da criação de act, o que torna a preparação do cenário mais explícita.

## 9. ThrowAsync<TException> com FluentAssertions

Com a operação armazenada em act, o professor utiliza a biblioteca FluentAssertions para verificar o comportamento esperado.

```csharp
using FluentAssertions;

var result = await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

A expressão deve ser interpretada como:

> Ao executar a operação assíncrona representada por act, espera-se que seja lançada uma exceção compatível com ErrorOnValidationException.

### Should()

É um método de extensão do FluentAssertions que disponibiliza assertions apropriadas para o objeto ou delegate utilizado.

### ThrowAsync<ErrorOnValidationException>()

Configura a expectativa de uma exceção assíncrona do tipo indicado.

O método invoca a operação representada por act, aguarda sua conclusão e verifica a exceção.

### await externo

```csharp
await act.Should().ThrowAsync<ErrorOnValidationException>();
```

O await externo aguarda a própria assertion assíncrona.

Não deve ser confundido com o await interno da lambda: são operações diferentes.

| await | O que aguarda |
|---|---|
| Dentro de act | Execução assíncrona do caso de uso |
| Antes de act.Should().ThrowAsync(...) | Conclusão da verificação assíncrona do FluentAssertions |

O método de teste continua sendo async Task, permitindo que o xUnit acompanhe sua conclusão.

### Quando a assertion falha?

| Comportamento do caso de uso | Resultado da assertion |
|---|---|
| Lança a exceção esperada | Aprovação da verificação de tipo |
| Retorna normalmente | Falha: nenhuma exceção esperada foi lançada |
| Lança uma exceção incompatível | Falha: tipo incorreto |
| Lança uma exceção esperada com mensagem incorreta | A verificação de tipo pode passar; é preciso verificar o conteúdo |

**Complemento:** ThrowAsync aceita tipos derivados compatíveis, seguindo a semântica de captura de exceções. Quando o requisito exigir exatamente o tipo especificado, FluentAssertions disponibiliza ThrowExactlyAsync<TException>() nas versões que oferecem essa API.

Essa alternativa não é utilizada pelo professor na gravação.

## 10. O que retorna ThrowAsync?

O professor armazena o retorno da assertion em result.

```csharp
var result = await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

Apesar de também se chamar result, essa variável não contém ResponseRegisteredUserJson.

Ela contém um objeto ExceptionAssertions<ErrorOnValidationException>, fornecido pelo FluentAssertions.

Compare:

```csharp
// Cenário de sucesso:
var result = await useCase.Execute(request);
```

```csharp
// Cenário de erro:
var result = await act.Should()
    .ThrowAsync<ErrorOnValidationException>();
```

O primeiro result representa a resposta de negócio. O segundo representa a assertion sobre a exceção capturada e permite verificações adicionais.

Uma convenção alternativa de nomenclatura seria exceptionAssertions, para deixar clara essa diferença. O professor utiliza result.

## 11. ErrorOnValidationException e GetErrors()

Nas aulas anteriores, o projeto criou uma exceção própria para transportar as mensagens de falhas de validação.

O método GetErrors() disponibiliza a lista de mensagens associada à exceção.

Exemplo conceitual:

```csharp
List<string> errors = exception.GetErrors();
```

A distinção em relação à propriedade Message é importante:

| Elemento | Finalidade |
|---|---|
| Exception.Message | Mensagem geral da exceção |
| GetErrors() | Coleção de mensagens específicas de validação do projeto |

GetErrors não é um método universal da classe Exception do .NET. É parte da hierarquia de exceções criada no CashFlow.

O professor não deseja apenas confirmar que ocorreu ErrorOnValidationException. Ele também deseja verificar que a exceção contém o erro específico provocado no Arrange.

Assim, uma falha de senha ou de e-mail não deve fazer o teste de nome vazio passar indevidamente.

## 12. Where: verificando condições sobre a exceção

O resultado de ThrowAsync permite utilizar Where para adicionar um predicado sobre a exceção.

```csharp
result.Where(ex =>
    ex.GetErrors().Count == 1 &&
    ex.GetErrors().Contains(ResourceErrorMessages.NAME_EMPTY));
```

O parâmetro ex representa uma exceção do tipo ErrorOnValidationException disponibilizada pela assertion.

O predicado exige duas condições:

1. A coleção de mensagens possui exatamente um elemento.
2. A coleção contém a mensagem esperada para nome vazio.

Como o operador && representa o E lógico com curto-circuito, a segunda expressão somente é avaliada se a primeira for verdadeira.

| Quantidade de erros | Conteúdo | Predicado |
|---|---|---|
| 1 | Mensagem de nome vazio | true |
| 1 | Mensagem de e-mail vazio | false |
| 2 | Inclui mensagem de nome vazio | false |
| 0 | Nenhuma mensagem | false |

Com isso, o teste verifica simultaneamente a ausência de erros adicionais e a identidade do único erro esperado.

### Where do FluentAssertions versus Where do LINQ

O nome Where também aparece em LINQ, mas as responsabilidades são diferentes.

```csharp
// LINQ: filtra uma coleção.
var filtered = errors.Where(error => error.Length > 0);
```

```csharp
// FluentAssertions: impõe uma condição à exceção observada.
result.Where(ex => ex.GetErrors().Count == 1);
```

A segunda expressão é uma assertion: se a condição exigida não for satisfeita, o teste falha. Não é uma operação destinada a apenas produzir uma sequência filtrada para uso posterior.

### Count versus Count()

No fragmento da aula, GetErrors devolve uma lista que permite consultar a propriedade Count.

```csharp
ex.GetErrors().Count == 1
```

Count sem parênteses é a propriedade de quantidade de elementos da lista. Count() é um método de extensão LINQ, útil para tipos enumeráveis que não expõem diretamente uma propriedade de contagem.

Utilizar a forma correspondente ao tipo real retornado pelo método.

## 13. Por que comparar a mensagem do arquivo de recursos?

O professor consulta RegisterUserValidator para identificar a mensagem vinculada à regra de nome vazio.

O teste utiliza o mesmo recurso de mensagem da aplicação, representado neste resumo por ResourceErrorMessages.NAME_EMPTY.

```csharp
ex.GetErrors().Contains(ResourceErrorMessages.NAME_EMPTY)
```

Esse padrão evita duplicar no teste um literal textual, como uma frase em português, quando o projeto já possui mensagens centralizadas em resource files.

A mensagem narrada corresponde a uma regra que informa que o nome não pode estar vazio.

A grafia do identificador é reconstruída conforme os resumos anteriores; utilizar a chave efetiva do projeto.

**Complemento:** em uma API que utiliza localização, comparar recursos torna a expectativa dependente da cultura corrente. Se o contrato exigir um idioma específico, o teste deve controlar essa cultura. Se o domínio disponibilizar códigos de erro estáveis, eles também podem ser úteis para verificar a identidade do erro sem depender de uma tradução.

Nada disso é alterado pelo professor nesta gravação.

## 14. Implementação consolidada do teste de nome vazio

Reconstrução do método adicionado à classe RegisterUserUseCaseTest:

```csharp
using FluentAssertions;
using Xunit;
// Importar os namespaces do builder, do use case,
// da exceção e dos recursos de mensagens.

[Fact]
public async Task Error_Name_Empty()
{
    // Arrange
    var request = RequestRegisterUserJsonBuilder.Build();
    request.Name = string.Empty;

    var useCase = CreateUseCase();

    // Act: preparar a operação sem executá-la imediatamente.
    var act = async () => await useCase.Execute(request);

    // Assert: executar, aguardar e verificar a exceção.
    var result = await act.Should()
        .ThrowAsync<ErrorOnValidationException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(ResourceErrorMessages.NAME_EMPTY));
}
```

CreateUseCase permanece com as seis dependências preparadas na aula 176. O mock do repositório de leitura ainda não possui uma configuração que retorne true para e-mail duplicado.

### A estrutura AAA continua válida?

Sim, mas existe uma particularidade em testes de exceção.

| Etapa | Operação |
|---|---|
| Arrange | Construir o request, invalidar Name e criar o use case |
| Act | Representar a operação em um delegate |
| Assert | Invocar a operação por meio de ThrowAsync e verificar o erro |

O ato efetivo de executar o caso de uso ocorre dentro da assertion. Isso não invalida o padrão Arrange–Act–Assert; é uma forma apropriada de organizar testes de operações que devem lançar exceção.

Não executar act() separadamente antes de ThrowAsync.

## 15. Depuração do teste: acompanhando a exceção

O professor coloca um breakpoint no teste e utiliza o atalho Ctrl+R, Ctrl+T, conforme o ambiente do Visual Studio apresentado.

A sequência observada é:

1. O builder gera um request válido.
2. Name é substituído por string.Empty.
3. CreateUseCase instancia o caso de uso.
4. A lambda é armazenada em act.
5. Ao executar a assertion assíncrona, o caso de uso é invocado.
6. O debugger entra em Validate.
7. RegisterUserValidator devolve IsValid igual a false.
8. O mock do repositório de leitura continua devolvendo false para existência do e-mail.
9. A condição !result.IsValid é satisfeita.
10. ErrorOnValidationException é lançada com a mensagem de nome vazio.
11. FluentAssertions captura e verifica a exceção.
12. A condição Where verifica o conteúdo da lista de erros.

O professor utiliza F11 para entrar nas chamadas e F10 para avançar sobre instruções.

Um ponto destacado na gravação é que não há execução do caso de uso quando a variável act é criada. A execução acontece quando o delegate é invocado pelo mecanismo de ThrowAsync.

**Precisão:** Should() disponibiliza o objeto de assertions; é ThrowAsync que realiza a invocação da operação para verificar a exceção.

O teste original de nome vazio é relatado como aprovado.

## 16. Provocando uma falha para validar a assertion

O professor realiza uma demonstração adicional: mantém a expectativa de erro de nome vazio, mas modifica temporariamente a entrada para produzir um erro de e-mail vazio.

```csharp
var request = RequestRegisterUserJsonBuilder.Build();

// Alteração temporária na demonstração:
request.Email = string.Empty;
```

A verificação continua exigindo ResourceErrorMessages.NAME_EMPTY.

O resultado relatado é:

| Verificação | Resultado |
|---|---|
| Foi lançada ErrorOnValidationException? | Sim |
| O erro corresponde ao nome vazio? | Não |
| Assertion Where | Falha |
| Resultado geral do teste | Vermelho |

O professor inspeciona a exceção capturada e observa a mensagem relacionada ao e-mail. A assertion informa que a condição esperada não foi satisfeita.

A seguir, restaura request.Name = string.Empty e executa novamente o teste. O indicador volta a ficar verde.

Essa demonstração evidencia por que verificar apenas o tipo da exceção é insuficiente. Dois caminhos de validação distintos podem produzir a mesma classe de exceção.

**Importante:** a alteração temporária não representa a criação de um teste definitivo de e-mail vazio. O código final apresentado volta a testar o nome vazio.

## 17. Alternativas e aprofundamentos — complementos

Os exemplos desta seção não foram implementados pelo professor na gravação. Servem para compreender outras formas de expressar as mesmas expectativas.

### Utilizar a assertion retornada para verificar a coleção

Nas versões usuais do FluentAssertions que disponibilizam Which para acessar a exceção capturada:

```csharp
var assertion = await act.Should()
    .ThrowAsync<ErrorOnValidationException>();

var errors = assertion.Which.GetErrors();

errors.Should().ContainSingle()
    .Which.Should().Be(ResourceErrorMessages.NAME_EMPTY);
```

A assertion verifica que a coleção possui um único elemento e que seu conteúdo corresponde ao esperado.

Essa alternativa separa a captura da exceção da verificação da coleção. Pode produzir diagnósticos específicos sobre quantidade e conteúdo.

### Alternativa com xUnit

O próprio xUnit oferece uma assertion assíncrona para exceções:

```csharp
Func<Task> act = async () =>
{
    await useCase.Execute(request);
};

var exception = await Assert
    .ThrowsAsync<ErrorOnValidationException>(act);

var errors = exception.GetErrors();

Assert.Single(errors);
Assert.Contains(ResourceErrorMessages.NAME_EMPTY, errors);
```

Assert.ThrowsAsync retorna a exceção capturada. A semântica de correspondência de tipos do xUnit normalmente exige o tipo exato especificado, enquanto ThrowAsync do FluentAssertions aceita tipos derivados compatíveis. Conferir a API da versão utilizada caso essa diferença seja relevante.

O curso utiliza FluentAssertions por consistência com os testes anteriores.

### Quando verificar também as chamadas às dependências?

Para um cadastro rejeitado durante a validação, pode ser útil comprovar que não ocorreram tentativas de persistência ou emissão de token.

Exemplo conceitual, supondo que os mocks utilizados estejam disponíveis no teste:

```csharp
Mock.Get(writeRepository).Verify(
    repository => repository.Add(It.IsAny<User>()),
    Times.Never());

Mock.Get(unitOfWork).Verify(
    repository => repository.Commit(),
    Times.Never());
```

Essas assertions exigem acesso às dependências simuladas que foram injetadas em CreateUseCase. Não fazem parte do código demonstrado e não devem ser consideradas cobertura já existente.

### Cuidado com testes repetitivos

É possível utilizar Theory e InlineData para combinar entradas inválidas que compartilhem o mesmo comportamento, conforme estudado na aula 171.

No entanto, essa gravação utiliza um teste específico de nome vazio. Manter casos separados quando a preparação, as condições de negócio ou os resultados forem diferentes.

## 18. O que já foi comprovado e o que ainda está pendente?

| Comportamento | Evidência |
|---|---|
| Request válido produz resposta com nome e token | Teste Success, aprovado na aula 176 |
| Nome vazio produz ErrorOnValidationException | Teste de erro implementado nesta aula |
| A exceção contém somente a mensagem esperada de nome | Assertion Where demonstrada |
| Uma exceção com mensagem diferente faz o teste falhar | Demonstrado com alteração temporária do campo inválido |
| E-mail já cadastrado produz erro de duplicidade | Teste ainda não implementado |
| Nenhuma gravação ocorre nos caminhos inválidos | Não verificado por assertions de interação nesta aula |
| Todos os cenários possíveis possuem cobertura | Não demonstrado |

A próxima etapa anunciada é configurar o mock de IUserReadOnlyRepository para devolver true quando consultado sobre um e-mail existente.

Isso exigirá controlar uma condição de negócio que não depende exclusivamente dos campos inválidos do request. O builder de instância apresentado na aula 176 foi preparado para facilitar essa configuração.

## 19. Exercícios de revisão

1. Por que um teste que espera uma exceção pode ficar verde?
2. Qual a diferença entre cobertura de linhas e cobertura de branches?
3. Por que o caso de uso não deve ser executado diretamente antes de ThrowAsync?
4. Qual é o tipo da variável act quando a lambda devolve a resposta de Execute?
5. Diferencie Action, Func<Task> e Func<Task<T>>.
6. O que significa capturar uma variável externa em uma lambda?
7. Por que existem dois awaits no padrão apresentado?
8. O que ThrowAsync verifica? Qual é a finalidade de ThrowExactlyAsync?
9. O retorno de ThrowAsync é o DTO de cadastro ou um objeto de assertion?
10. Qual a finalidade de GetErrors na exceção do CashFlow?
11. Por que Where verifica a quantidade e o conteúdo dos erros?
12. Como o teste se comportaria se a exceção contivesse a mensagem esperada e uma mensagem adicional?
13. Por que trocar Name por Email no Arrange provoca a falha demonstrada?
14. Qual cenário ainda precisa da configuração específica do repositório de leitura?

## 20. Resumo e mapa mental

```text
RegisterUserUseCaseTest
  |
  +-- Success() (aula 176)
  |     +-- request válido
  |     +-- await Execute()
  |     +-- assertions da resposta
  |
  +-- Error_Name_Empty() (aula 177)
  |     |
  |     +-- Arrange
  |     |     +-- builder de request válido
  |     |     +-- Name = string.Empty
  |     |     +-- CreateUseCase()
  |     |
  |     +-- Act
  |     |     +-- async lambda
  |     |     +-- delegate Func<Task<T>>
  |     |     +-- execução adiada
  |     |
  |     +-- Assert
  |           +-- await Should().ThrowAsync<TException>()
  |           +-- ExceptionAssertions<TException>
  |           +-- Where(ex => ...)
  |                 +-- GetErrors().Count == 1
  |                 +-- Contains(NAME_EMPTY)
  |
  +-- Demonstração temporária
  |     +-- Email vazio em vez de Name
  |     +-- tipo da exceção correto
  |     +-- mensagem incompatível -> falha
  |     +-- restauração do teste -> aprovação
  |
  +-- Próxima aula
        +-- mock de leitura retorna true
        +-- teste de e-mail duplicado
```

A aula amplia a suíte de testes do cadastro para além do caminho feliz. O principal aprendizado é representar uma operação assíncrona como um delegate, permitir que FluentAssertions a execute sob controle e verificar não apenas a ocorrência de uma exceção, mas também seus dados de validação.

## Referências e continuidade

- [Aula 80 — Assertions de coleção e mensagens de erro](80_Testes_de_erro_Validator_ContainSingle_Contain_e_ResourceErrorMessages.md)
- [Aula 104 — Tasks e programação assíncrona](104_Tasks_Programacao_Assincrona_async_await_TaskDelay_e_Task_de_T.md)
- [Aula 114 — Exceções, polimorfismo e GetErrors](114_SOLID_OCP_Open_Closed_Principle_Polimorfismo_ExceptionFilter_StatusCode_GetErrors.md)
- [Aula 156 — RegisterUserValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md)
- [Aula 159 — Validação de e-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 171 — Testes do validador de cadastro](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md)
- [Aula 176 — Teste do caminho feliz](176_Testes_Unitarios_RegisterUserUseCase_Success_ReadOnlyRepositoryBuilder_Readonly_Debug_Assert.md)
- [FluentAssertions — Exceptions](https://fluentassertions.com/exceptions/) (leitura complementar)
- [Microsoft Learn — Expressões lambda](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/operators/lambda-expressions) (leitura complementar)
