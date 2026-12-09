# Aula 171 — Testes unitários do cadastro: Bogus, Test Data Builder, xUnit e FluentAssertions

> **Objetivo:** construir uma base de dados de teste válida para o cadastro de usuários, aplicar o padrão Arrange–Act–Assert, testar entradas inválidas com Theory e InlineData e investigar uma falha real de validação de e-mail.
>
> **Pré-requisitos:** [Aula 156 — RegisterUserValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md), [Aula 157 — PasswordValidator](157_PasswordValidator_Regex_GeneratedRegex_IsValid_MessageFormatter_AppendArgument_String_Interpolation.md), [Aula 76 — Bogus e RequestBuilder](76_Bogus_geracao_de_dados_falsos_CommonTestUtilities_e_RequestBuilder.md), [Aula 81 — Theory e InlineData](81_xUnit_Theory_InlineData_testes_parametrizados_e_validacoes_de_erro.md).
>
> **Fonte:** transcrição de aproximadamente 15min48s, 464 linhas, lida diretamente do arquivo TXT enviado. O professor cria as regras do builder, testa um request válido e três variações de nome inválido, depois encontra duas falhas nos três casos de e-mail vazio.
>
> **Fidelidade:** os nomes RegisterUserValidator, RegisterUserValidatorTest, Build e RequestRegisterUserJson são identificáveis na narração. O nome RequestRegisterUserJsonBuilder, os identificadores NAME_EMPTY e EMAIL_EMPTY dos recursos, namespaces e detalhes da sintaxe das assertions são reconstruções didáticas. A política de senha e o prefixo !Aa1 são narrados. Os testes de senha separados e de use case são anunciados, mas não implementados nesta gravação. A solução CascadeMode.Stop é um complemento conferido na documentação oficial, não uma alteração realizada pelo professor nesta aula. Os resultados observados são os relatados na gravação; os exemplos C# não foram compilados ou executados independentemente.

## 1. Um fluxo funcional ainda precisa ser testado

O professor começa retomando o cadastro de usuários. O projeto já persiste contas, gera hashes, emite JWT e protege endpoints. Entretanto, não possui testes unitários para o cadastro.

O critério de conclusão adotado no curso inclui a verificação automatizada das regras de negócio. Um teste manual pelo Swagger é útil, mas não substitui uma suíte que possa ser executada repetidamente a cada alteração.

A primeira etapa será testar RegisterUserValidator, pois não exige, por si só, comunicação com MySQL ou emissão de JWT.

| Unidade | Responsabilidade | Nesta aula |
|---|---|---|
| RegisterUserValidator | Nome, e-mail e composição da validação de senha | Testes iniciados |
| PasswordValidator<T> | Regras reutilizáveis de senha | Classe de testes preparada, casos ainda pendentes |
| RegisterUserUseCase | Orquestrar validação, hash, persistência e emissão | Testes anunciados |
| API e banco | Integração HTTP e persistência | Fora do escopo |

Testar um validador não demonstra que o e-mail é único no banco, que a conta foi gravada ou que o JWT é válido. Essas responsabilidades precisam de testes específicos.

## 2. Organização dos arquivos de teste

O professor prepara uma pasta Users e uma subpasta Register na estrutura de testes. Também utiliza o projeto compartilhado Common, que já contém um builder para requests de despesas.

Estrutura lógica ilustrativa, sem presumir todos os nomes físicos dos projetos:

```text
testes/
  Common/
    RequestRegisterUserJsonBuilder.cs
  Projeto de testes de validadores/
    Users/
      PasswordValidatorTest.cs
      Register/
        RegisterUserValidatorTest.cs
```

A separação permite que os testes específicos do PasswordValidator sejam reutilizáveis conceitualmente, enquanto os testes de RegisterUserValidator verificam as regras do request de cadastro.

O projeto Common oferece utilitários para evitar a repetição da construção de dados. Ele não precisa executar as regras de negócio nem conter as assertions dos testes.

## 3. Test Data Builder: começar por um objeto válido

Nos testes anteriores de despesas, foi utilizado um builder que devolve um RequestExpenseJson preenchido. Agora o mesmo princípio é aplicado ao cadastro.

Um Test Data Builder centraliza a construção de objetos para testes. Na forma simples do curso, Build é um método estático de fábrica que utiliza Bogus para preencher o DTO.

O ponto essencial é produzir, por padrão, um objeto válido.

```csharp
var request = RequestRegisterUserJsonBuilder.Build();
```

Para testar um nome inválido, basta modificar Name:

```csharp
request.Name = string.Empty;
```

As outras propriedades permanecem válidas. Assim, uma falha adicional pode indicar uma mudança no validador ou um problema nos dados de teste, em vez de ser consequência de vários campos inválidos ao mesmo tempo.

Essa técnica facilita a identificação da causa de uma falha.

Não confundir o Test Data Builder com uma obrigação de implementar o padrão Builder clássico completo, com interface fluente, diretor e vários métodos de configuração. O curso utiliza uma fábrica estática simples para preparação de testes.

## 4. Bogus e Faker<T>

Bogus é uma biblioteca .NET de geração de dados fictícios. Faker<T> configura regras para preencher instâncias de um tipo T.

No projeto, o tipo utilizado é RequestRegisterUserJson, que possui Name, Email e Password.

```csharp
using Bogus;

var faker = new Faker<RequestRegisterUserJson>();
```

O método RuleFor possui sobrecargas que selecionam uma propriedade e definem como gerar seu valor.

```csharp
.RuleFor(user => user.Name, faker => faker.Person.FirstName)
```

A primeira lambda seleciona Name. A segunda recebe o Faker que fornece os geradores e retorna o primeiro nome fictício.

Person.FirstName é uma propriedade, portanto não é chamada com parênteses. Já Internet.Email() e Internet.Password() são métodos.

### RuleFor em Bogus versus FluentValidation

As duas bibliotecas empregam métodos chamados RuleFor, mas com responsabilidades diferentes.

| Biblioteca | RuleFor |
|---|---|
| Bogus | Define como gerar o valor de uma propriedade |
| FluentValidation | Define quais condições o valor deve satisfazer |

Gerar um dado com Bogus não significa que esse dado seja necessariamente válido para as regras do domínio. O builder precisa ser configurado para satisfazê-las.

## 5. Gerar um e-mail baseado no nome

Inicialmente, o professor considera:

```csharp
.RuleFor(user => user.Email, faker => faker.Internet.Email())
```

Isso gera um endereço fictício, mas não necessariamente relacionado ao nome gerado anteriormente.

Bogus oferece uma sobrecarga de RuleFor cujo gerador recebe tanto o Faker quanto o objeto que está sendo preenchido.

```csharp
.RuleFor(
    user => user.Email,
    (faker, user) => faker.Internet.Email(user.Name))
```

Agora o segundo parâmetro user representa a instância de RequestRegisterUserJson em construção. Como a regra de Name foi definida antes, o valor pode ser utilizado para compor o e-mail.

O primeiro argumento de Internet.Email é firstName, um parâmetro opcional. A chamada acima fornece explicitamente esse valor.

Uma forma equivalente é:

```csharp
faker.Internet.Email(firstName: user.Name)
```

A ordem das regras é relevante quando uma depende do valor produzido pela anterior.

O e-mail é baseado no nome; não precisa ser exatamente o nome seguido de um domínio, pois o gerador pode acrescentar sobrenome, números ou outros elementos.

**Complemento:** dados sintéticos não são necessariamente endereços inexistentes no mundo real. Para testes que possam enviar mensagens, utilizar endereços reservados, como os de example.com, ou um transporte de e-mail simulado. Não enviar mensagens a endereços gerados aleatoriamente.

## 6. Gerar apenas senhas que atendam à política do curso

Uma chamada simples:

```csharp
faker.Internet.Password()
```

não garante as condições definidas pelo PasswordValidator da aula 157.

| Regra do curso | Requisito |
|---|---|
| Obrigatoriedade | Não ser nula, vazia ou composta só de espaços |
| Comprimento | Pelo menos oito caracteres |
| Maiúscula | Pelo menos uma letra A–Z |
| Minúscula | Pelo menos uma letra a–z |
| Número | Pelo menos um dígito 0–9 |
| Símbolo | Pelo menos um de !, ?, * ou . |

A solução apresentada é informar um prefixo fixo que já contenha as quatro categorias obrigatórias:

```csharp
faker.Internet.Password(prefix: "!Aa1")
```

| Caractere | Regra satisfeita |
|---|---|
| ! | Símbolo permitido |
| A | Maiúscula |
| a | Minúscula |
| 1 | Número |

A implementação de Internet.Password consultada possui comprimento padrão de dez caracteres e completa o prefixo até alcançar esse comprimento, quando o prefixo é menor que o tamanho solicitado. Assim, para !Aa1, os seis caracteres restantes são gerados pelo Bogus.

Um exemplo exclusivamente fictício seria !Aa1k7m9pQ. Os quatro primeiros caracteres garantem as categorias e os dez caracteres satisfazem o comprimento mínimo.

O professor confirma no debugger uma senha de dez caracteres. A transcrição alterna a ordem ao descrever visualmente as categorias do prefixo; a instrução explícita de criação indica !Aa1.

### Limite do exemplo

O prefixo é previsível de propósito. O objetivo é produzir entradas confiáveis para testes, não criar senhas seguras para usuários reais.

Bogus é um gerador de dados de teste, não uma ferramenta destinada a gerar segredos criptográficos. A regra de composição estudada também não é uma medida completa de segurança.

## 7. Parâmetros opcionais e argumentos nomeados

O professor utiliza a assinatura apresentada pelo IntelliSense para explicar esses recursos de C#.

Exemplo da assinatura do método Password conferida no código-fonte público do Bogus:

```csharp
public string Password(
    int length = 10,
    bool memorable = false,
    string regexPattern = "\\w",
    string prefix = "")
```

Um parâmetro com valor padrão permite omitir o argumento correspondente em uma chamada normal.

```csharp
faker.Internet.Password();
faker.Internet.Password(length: 20);
faker.Internet.Password(prefix: "!Aa1");
faker.Internet.Password(length: 12, prefix: "!Aa1");
```

Na terceira chamada, o argumento nomeado prefix permite fornecer o quarto parâmetro sem preencher explicitamente os três anteriores.

Distinguir:

- Parâmetro: variável declarada na assinatura de um método.
- Argumento: valor fornecido na chamada.
- Argumento nomeado: valor associado pelo nome do parâmetro, usando dois-pontos.
- Valor padrão: valor utilizado quando o argumento opcional é omitido.

A presença de uma anotação de nulabilidade não torna um parâmetro opcional. Um parâmetro string? sem valor padrão pode continuar obrigatório. O que permite omissão nesse exemplo é o valor padrão definido na assinatura.

O comprimento dez é suficiente para a política atual, mas não é uma garantia universal de que qualquer configuração de Password gere exatamente dez caracteres: um prefixo maior que o comprimento solicitado é devolvido integralmente na implementação consultada.

## 8. Builder consolidado

Reconstrução do builder apresentado, usando Generate explicitamente para deixar visível a etapa de criação da instância:

```csharp
using Bogus;
// Importar o namespace real de RequestRegisterUserJson.

public static class RequestRegisterUserJsonBuilder
{
    public static RequestRegisterUserJson Build()
    {
        return new Faker<RequestRegisterUserJson>()
            .RuleFor(user => user.Name,
                faker => faker.Person.FirstName)
            .RuleFor(user => user.Email,
                (faker, user) => faker.Internet.Email(user.Name))
            .RuleFor(user => user.Password,
                faker => faker.Internet.Password(prefix: "!Aa1"))
            .Generate();
    }
}
```

A transcrição confirma o método estático Build, as três regras e o retorno de um request. Não confirma se a classe é static ou se o professor utiliza Generate explicitamente em vez da conversão implícita oferecida pelo Bogus.

Cada chamada cria um objeto que pode ser modificado pelo teste sem depender da instância de outro cenário.

Exemplo ilustrativo de dados possíveis:

```json
{
  "name": "Ana",
  "email": "ana42@example.com",
  "password": "!Aa1k7m9pQ"
}
```

Não é uma reprodução do objeto observado na tela.

### Aleatoriedade e reprodutibilidade — complemento

Dados variados podem ajudar a encontrar problemas não previstos, mas um teste que falha apenas em certas execuções pode ser difícil de reproduzir.

Para cenários que precisam ser determinísticos, avaliar uma seed local do faker (UseSeed, conforme versão) ou valores fixos. Testes de fronteira, como comprimentos sete e oito, devem escolher entradas explicitamente, e não esperar que surjam ao acaso.

Evitar compartilhar estado aleatório global mutável entre testes paralelos. O builder deve gerar dados adequados às regras atuais, sem depender do resultado que o próprio validador está sendo testado para produzir.

## 9. Arrange–Act–Assert e o teste de sucesso

O professor começa por um teste chamado Success. O padrão AAA separa preparação, ação e verificação.

| Etapa | O que acontece |
|---|---|
| Arrange | Instanciar RegisterUserValidator e criar o request válido |
| Act | Executar Validate(request) |
| Assert | Verificar se IsValid é true |

```csharp
using Xunit;
using FluentAssertions;
// Importar o builder e o validador do projeto.

public class RegisterUserValidatorTest
{
    [Fact]
    public void Success()
    {
        // Arrange
        var validator = new RegisterUserValidator();
        var request = RequestRegisterUserJsonBuilder.Build();

        // Act
        var result = validator.Validate(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
```

Fact identifica um teste sem parâmetros fornecidos por fontes de dados. O retorno é void porque a operação testada é síncrona.

ValidationResult é o objeto retornado pelo FluentValidation. IsValid representa a ausência de falhas.

O professor executa o teste pelo Visual Studio, utilizando breakpoint e o atalho Ctrl+R, Ctrl+T conforme narrado. Os atalhos dependem do perfil do IDE; a janela Test Explorer é outra forma de iniciar testes ou depuração.

Ele observa um request preenchido, a senha com o prefixo escolhido e IsValid true.

**Complemento:** pode-se também verificar result.Errors.Should().BeEmpty(), mas isso é redundante para IsValid no comportamento atual de ValidationResult.

## 10. Theory e InlineData: nome inválido

O professor quer testar três valores para Name: string vazia, espaços em branco e null.

Em vez de duplicar todo o teste, utiliza Theory com três atributos InlineData.

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Name_Empty(string? name)
{
    // Arrange
    var validator = new RegisterUserValidator();
    var request = RequestRegisterUserJsonBuilder.Build();

    request.Name = name!;

    // Act
    var result = validator.Validate(request);

    // Assert
    result.IsValid.Should().BeFalse();

    result.Errors.Should()
        .ContainSingle()
        .And.Contain(error =>
            error.ErrorMessage == ResourceErrorMessages.NAME_EMPTY);
}
```

A chave NAME_EMPTY é ilustrativa; utilizar o identificador do recurso de mensagem que o projeto efetivamente possui. O encadeamento das assertions é uma reconstrução equivalente ao que o professor descreve.

O parâmetro foi anotado como string? para representar explicitamente as entradas do teste. O operador null-forgiving em name! permite testar null mesmo que o DTO declare Name como não anulável. Não converte null nem impede que esse valor chegue ao validador.

No curso, o nome do método inicialmente é Error_Name_Invalid e depois é ajustado para Empty, para distinguir regras de preenchimento de outras regras de formato.

### O que cada assertion comprova?

- BeFalse: o request é inválido.
- ContainSingle: há exatamente uma falha.
- Contain com predicado: existe uma falha com a mensagem esperada.

Verificar apenas IsValid seria insuficiente para identificar se o teste falhou pelo campo correto. A quantidade e a mensagem tornam o contrato mais específico.

Como complemento, pode-se verificar também PropertyName:

```csharp
result.Errors.Should().ContainSingle(error =>
    error.PropertyName == nameof(request.Name) &&
    error.ErrorMessage == ResourceErrorMessages.NAME_EMPTY);
```

Essa assertion, isoladamente, verifica a quantidade de erros que satisfazem o predicado; para garantir que não existam outras falhas, manter também ContainSingle() sem predicado, como na abordagem anterior.

O professor executa os três casos de nome e informa que todos passam.

## 11. Teste de e-mail vazio: a falha encontrada

O professor copia o padrão de teste de nome e altera a propriedade e a mensagem esperada.

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Email_Empty(string? email)
{
    var validator = new RegisterUserValidator();
    var request = RequestRegisterUserJsonBuilder.Build();

    request.Email = email!;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();

    result.Errors.Should()
        .ContainSingle()
        .And.Contain(error =>
            error.ErrorMessage == ResourceErrorMessages.EMAIL_EMPTY);
}
```

A chave EMAIL_EMPTY representa a mensagem de e-mail obrigatório; a grafia real não foi lida na gravação.

A expectativa era de três casos aprovados. Entretanto, o resultado observado pelo professor foi:

| Grupo | Casos executados | Resultado narrado |
|---|---:|---|
| Success | 1 | IsValid true |
| Error_Name_Empty | 3 | 3 aprovados |
| Error_Email_Empty | 3 | 1 aprovado, 2 falharam |

Ao depurar o caso de string vazia, ele observa IsValid false e duas mensagens:

- E-mail não pode ser vazio.
- E-mail inválido.

A falha do teste não significa que o validador tenha aceitado um e-mail vazio. Significa que a quantidade de mensagens não corresponde ao contrato esperado pelo professor.

A transcrição não identifica explicitamente quais dois casos falharam no Test Explorer, além de confirmar a string vazia durante a depuração. Na implementação usual de EmailAddress verificada, null não falha na regra de formato, enquanto vazio e espaços falham. Isso explica de maneira compatível o resultado de um aprovado e dois reprovados, mas não é uma leitura da execução dos três casos.

## 12. A causa técnica: cascata do FluentValidation

O problema confirma a ressalva registrada na aula 156: encadear validadores não garante interrupção na primeira falha.

O código segue a estrutura:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID);
```

No modo padrão Continue, os validadores de uma mesma cadeia podem continuar sendo executados depois de uma falha.

```text
Entrada: ""
    -> NotEmpty: falha
    -> EmailAddress: falha
    -> Errors contém duas mensagens
    -> IsValid = false
    -> teste que exige um único erro falha
```

A existência de duas mensagens não é necessariamente um defeito da biblioteca. É o resultado da política de cascata, que diverge da experiência de validação desejada pelo professor.

**Complemento antecipado:** a solução usual para interromper essa cadeia na primeira falha é:

```csharp
RuleFor(user => user.Email)
    .Cascade(CascadeMode.Stop)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID);
```

Com isso, se NotEmpty falhar, a validação de formato não será executada nessa cadeia. Outras regras de nome ou senha podem continuar sendo verificadas.

Em FluentValidation 11 ou posterior, distinguir RuleLevelCascadeMode (cadeias de regras) de ClassLevelCascadeMode (continuação entre regras do validador). Alterar o comportamento de toda a classe pode interromper a validação de outros campos e produzir um resultado diferente do pretendido.

| Entrada | Continue, comportamento usual | Stop nessa cadeia |
|---|---|---|
| null | Erro obrigatório | Erro obrigatório |
| "" | Obrigatório + formato | Erro obrigatório |
| "   " | Obrigatório + formato | Erro obrigatório |
| "ana.com" | Erro de formato | Erro de formato |
| "ana@example.com" | Sem falha de e-mail | Sem falha de e-mail |

A tabela é uma previsão baseada na documentação e no código-fonte consultado, não resultado de testes executados independentemente. EmailAddress oferece uma verificação básica de formato, não verifica titularidade ou existência da caixa postal.

O professor deixa a correção e a conclusão dos testes do validador para a próxima aula. Não registrar CascadeMode.Stop como uma implementação já realizada no código do curso.

## 13. O que os testes devem verificar nas próximas etapas

A aula prepara uma classe separada para PasswordValidator, mas não implementa seus casos.

Uma matriz de testes sugerida para exercícios, não executada:

| Regra de senha | Entrada fictícia | Resultado esperado |
|---|---|---|
| Obrigatoriedade | null | Inválida |
| Comprimento inferior ao mínimo | Aa1!abc | Inválida |
| Sem maiúscula | abcdef1! | Inválida |
| Sem minúscula | ABCDEF1! | Inválida |
| Sem dígito | Abcdefg! | Inválida |
| Sem símbolo exigido | Abcdef12 | Inválida |
| Exatamente oito caracteres válidos | Abcdef1! | Válida |

Cada cenário deve modificar somente a condição que se pretende investigar, quando possível. Para um validador que retorna a mesma mensagem em todas as falhas, os dados explícitos são particularmente importantes para demonstrar qual condição foi violada.

Também será necessário testar o caso de uso de cadastro com dependências controladas: consulta de duplicidade, geração de hash, repositório de escrita, Unit of Work e gerador de token.

Bogus cria dados. Não substitui mocks, stubs ou fakes de serviços. Um teste unitário de caso de uso não precisa utilizar o MySQL real para verificar o comportamento diante de um repositório que retorna e-mail existente.

## 14. Exercícios e revisão

1. Explique por que um builder deve gerar dados válidos por padrão.
2. Implemente um builder de DTO de agendamento com uma propriedade calculada a partir de outra.
3. Diferencie RuleFor do Bogus e RuleFor do FluentValidation.
4. Identifique quais regras de senha o prefixo !Aa1 satisfaz.
5. Explique por que usar prefix: permite omitir os argumentos anteriores.
6. Crie um Fact de sucesso com Arrange–Act–Assert.
7. Escreva uma Theory com três casos de entrada obrigatória inválida.
8. Explique o motivo de verificar quantidade, propriedade e mensagem das falhas.
9. Diferencie um teste que detecta um request inválido de um teste que detecta uma quantidade incorreta de mensagens.
10. Explique o efeito de CascadeMode.Stop em uma única cadeia e em relação a outras propriedades.
11. Proponha uma suíte de testes de fronteira que não dependa de aleatoriedade.
12. Diferencie testes de validador, de caso de uso e de integração.

**Respostas orientadoras:** o builder isola o campo modificado; RuleFor gera ou valida conforme a biblioteca; o prefixo cobre as categorias, mas o comprimento depende do restante; argumentos nomeados selecionam parâmetros; Fact define um caso, Theory executa casos parametrizados; as assertions devem provar a causa esperada; Stop interrompe a cadeia e não precisa interromper as demais regras; valores de fronteira devem ser explícitos; testes de integração cobrem a colaboração real entre componentes.

### Referências consultadas para os complementos

- [Bogus — documentação e exemplos de RuleFor](https://github.com/bchavez/Bogus).
- [Bogus — implementação de Internet.Email e Internet.Password](https://github.com/bchavez/Bogus/blob/master/Source/Bogus/DataSets/Internet.cs).
- [FluentValidation — Cascade Mode](https://docs.fluentvalidation.net/en/latest/cascade.html).
- [FluentValidation — Built-in Validators](https://docs.fluentvalidation.net/en/latest/built-in-validators.html).
- [FluentValidation — implementação de EmailValidator](https://github.com/FluentValidation/FluentValidation/blob/main/src/FluentValidation/Validators/EmailValidator.cs).

Leituras complementares sugeridas: [xUnit](https://xunit.net/) e [FluentAssertions](https://fluentassertions.com/). As versões exatas dos pacotes instalados no curso não são narradas.

**Conclusão:** a aula inicia a cobertura unitária do cadastro, prepara um builder com Bogus e revisa AAA, Fact, Theory, InlineData e assertions de validação. O teste de sucesso e os três casos de nome são demonstrados como aprovados. Os testes de e-mail vazio revelam a continuação de regras após uma falha: um passa e dois falham. A correção fica para a próxima aula, assim como a conclusão da cobertura de RegisterUserValidator. Testes específicos de senha e testes do caso de uso ainda estão pendentes.
