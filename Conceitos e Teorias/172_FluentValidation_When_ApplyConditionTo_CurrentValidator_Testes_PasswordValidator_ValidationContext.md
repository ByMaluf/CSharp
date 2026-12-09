# Aula 172 — FluentValidation: When, ApplyConditionTo.CurrentValidator e testes do PasswordValidator

> **Objetivo:** controlar a execução de validadores individuais com condições, corrigir os testes de e-mail e testar diretamente um validador genérico de propriedade, exercitando seus caminhos de retorno.
>
> **Pré-requisitos:** [Aula 171 — Testes unitários do RegisterUserValidator](171_Testes_Unitarios_RegisterUserValidator_Bogus_Builder_Theory_InlineData_Arrange_Act_Assert.md) e [Aula 157 — PasswordValidator](157_PasswordValidator_Regex_GeneratedRegex_IsValid_MessageFormatter_AppendArgument_String_Interpolation.md).
>
> **Fonte:** transcrição de aproximadamente 15min17s (início da última fala), 314 linhas, do arquivo TXT fornecido, lido integralmente. O professor investiga dois erros de e-mail vazio, demonstra uma configuração incorreta de When, corrige seu escopo com ApplyConditionTo.CurrentValidator, acrescenta dois testes de cadastro e implementa testes parametrizados diretamente no PasswordValidator.
>
> **Fidelidade:** o uso de When, string.IsNullOrWhiteSpace, ApplyConditionTo.CurrentValidator, PasswordValidator<RequestRegisterUserJson> e ValidationContext é confirmado pela narração. Nomes de métodos de teste, recursos, namespaces e valores não integralmente enumerados são reconstruções. A solução CascadeMode.Stop apresentada como complemento na aula 171 não foi a escolhida pelo professor nesta gravação. As matrizes de testes e sugestões de cobertura foram elaboradas para estudo, sem afirmar uma quantidade exata de casos de senha executados. Os fragmentos C# não foram compilados ou executados independentemente.

## 1. Retomada: por que o teste de e-mail vazio falhou?

Na aula 171, o professor construiu um request válido com Bogus e sobrescreveu a propriedade Email para testar três entradas: string vazia, espaços em branco e null.

O teste esperava:

- result.IsValid igual a false;
- exatamente uma falha;
- a mensagem de e-mail obrigatório.

Entretanto, um caso passou e dois falharam. Ao depurar a string vazia, o professor observa duas falhas: e-mail obrigatório e e-mail inválido.

A estrutura original, reconstruída com os nomes de recursos usados na documentação anterior, era:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID);
```

O FluentValidation, na configuração habitual de cascata Continue, pode executar as duas verificações mesmo quando a primeira falha.

O professor considera redundante apresentar duas mensagens sobre o mesmo e-mail vazio. Deseja que a regra de formato seja executada somente quando existe um valor não vazio.

Não se trata de um e-mail vazio erroneamente aceito na versão original: o request já era inválido. O defeito identificado pelo teste está no contrato de mensagens.

## 2. String.IsNullOrWhiteSpace e negação lógica

A condição escolhida verifica se há um texto que possa ser submetido à validação de formato.

```csharp
!string.IsNullOrWhiteSpace(user.Email)
```

IsNullOrWhiteSpace é um método estático de string. Retorna true se a string for null, vazia ou formada exclusivamente por caracteres considerados espaços em branco.

| Entrada | IsNullOrWhiteSpace | Com negação ! |
|---|---|---|
| null | true | false |
| "" | true | false |
| "   " | true | false |
| "ana.com" | false | true |
| "ana@example.com" | false | true |

O operador ! inverte o valor booleano. A expressão não verifica se o e-mail possui formato válido: verifica apenas se há conteúdo não branco. A validação de formato continua sendo responsabilidade de EmailAddress.

A escolha é aplicável a outros campos opcionais ou a regras que só fazem sentido quando uma informação foi preenchida.

## 3. When: execução condicional de validadores

When recebe uma condição que determina se uma validação deve ser executada. O professor inicialmente acrescenta:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID)
    .When(user => !string.IsNullOrWhiteSpace(user.Email));
```

Essa primeira tentativa parece correta: se Email não estiver preenchido, não validar seu formato.

Mas o teste com e-mail vazio passa a produzir IsValid true, pois os demais campos do builder são válidos.

### Por que a primeira tentativa está errada?

O padrão de When em uma cadeia fluente é ApplyConditionTo.AllValidators. A condição se aplica aos validadores anteriores da mesma chamada RuleFor, e não apenas ao EmailAddress.

Quando o e-mail é vazio:

```text
When -> false
    NotEmpty      -> ignorado
    EmailAddress  -> ignorado

Nenhuma falha de e-mail é produzida.
```

Assim, o campo que deveria ser obrigatório deixa de ser exigido nesse cenário.

A configuração incorreta transforma uma tentativa de melhorar mensagens em uma falha funcional: permite que um e-mail vazio passe pela validação local do cadastro.

A observação de IsValid true refere-se ao request de teste com os demais campos válidos. Se outra propriedade estivesse inválida, o resultado completo ainda poderia ser false.

## 4. ApplyConditionTo.CurrentValidator: corrigir o escopo

O professor corrige a configuração informando o segundo argumento de When:

```csharp
RuleFor(user => user.Email)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID)
    .When(
        user => !string.IsNullOrWhiteSpace(user.Email),
        ApplyConditionTo.CurrentValidator);
```

Namespace necessário:

```csharp
using FluentValidation;
```

ApplyConditionTo é um enum que controla o alcance da condição aplicada na cadeia.

| Opção | Alcance |
|---|---|
| AllValidators | Validadores anteriores da mesma cadeia RuleFor; comportamento padrão |
| CurrentValidator | Somente o último componente validador configurado antes de When |

WithMessage configura o texto associado ao validador anterior; não é, por si só, outro validador. Portanto, nesse exemplo, CurrentValidator refere-se a EmailAddress, mesmo com WithMessage entre ele e When.

Não confundir CurrentValidator com a classe RegisterUserValidator inteira.

A regra de obrigatoriedade continua sendo executada independentemente da condição. A regra de formato só é executada quando há conteúdo não branco.

```text
NotEmpty: sempre executar
    |
    v
When: existe texto não branco?
    |                         |
    Não                       Sim
    |                         |
Ignorar EmailAddress     Executar EmailAddress
```

A documentação oficial do FluentValidation confirma esse comportamento de escopo. Se houver outras condições que precisem afetar apenas um componente, indicar CurrentValidator em cada uma delas.

## 5. Comparação das três configurações

Para um request cujos demais campos são válidos:

| Entrada de e-mail | Cadeia original (Continue) | When padrão | When + CurrentValidator |
|---|---|---|---|
| null | Obrigatório | Sem erro de e-mail | Obrigatório |
| "" | Obrigatório e formato | Sem erro de e-mail | Obrigatório |
| "   " | Obrigatório e formato | Sem erro de e-mail | Obrigatório |
| "ana.com" | Formato inválido | Formato inválido | Formato inválido |
| "ana@example.com" | Sem erro | Sem erro | Sem erro |

A tabela descreve o comportamento esperado com a implementação usual de EmailAddress e a configuração de cascata observada no curso. A gravação demonstra diretamente a duplicidade para string vazia, o erro de escopo de When e a aprovação dos três casos de e-mail vazio após a correção. Não foi realizada uma execução independente de cada célula.

O teste funciona como proteção contra regressão: detecta tanto mensagens duplicadas quanto a aceitação indevida de campos obrigatórios.

**Complemento:** EmailAddress oferece uma verificação básica de formato, não uma comprovação de que o domínio, a caixa postal ou o titular existem. Não presumir que o validador verifica DNS ou exige todos os detalhes de um endereço real.

## 6. Quando usar When e quando usar CascadeMode.Stop?

Na aula 171, CascadeMode.Stop foi apresentado como possível solução complementar. Nesta aula, a solução efetivamente utilizada é When com CurrentValidator.

Uma alternativa seria:

```csharp
RuleFor(user => user.Email)
    .Cascade(CascadeMode.Stop)
    .NotEmpty()
    .WithMessage(ResourceErrorMessages.EMAIL_EMPTY)
    .EmailAddress()
    .WithMessage(ResourceErrorMessages.EMAIL_INVALID);
```

As duas estratégias obtêm o resultado desejado para as regras atuais, mas seus mecanismos diferem.

| Aspecto | When + CurrentValidator | Cascade(CascadeMode.Stop) |
|---|---|---|
| Critério | Predicado explícito sobre os dados | Falha de um validador anterior |
| Aplicação | Componente selecionado | Cadeia inteira |
| Efeito | Executar ou ignorar a regra conforme condição | Interromper a cadeia após a primeira falha |
| Uso nesta aula | Solução do professor | Alternativa complementar |

Exemplo em outro domínio: validar um número de inscrição estadual somente quando uma empresa pertence a determinada categoria. Uma condição de negócio independente da falha anterior é um bom caso para When.

Já Stop é adequado quando as verificações seguintes só devem ocorrer após a aprovação de todas as anteriores na mesma cadeia.

No FluentValidation 11 ou posterior, o modo de cascata no nível de uma regra é distinto do modo no nível de classe. Interromper uma cadeia de e-mail não implica interromper também as regras de nome e senha.

Não substituir silenciosamente a solução do curso pela alternativa: conhecer ambas permite escolher de acordo com a semântica pretendida.

## 7. Reexecutar os testes de e-mail vazio

O teste da aula anterior permanece essencialmente o mesmo:

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
[InlineData(null)]
public void Error_Email_Empty(string? email)
{
    // Arrange
    var validator = new RegisterUserValidator();
    var request = RequestRegisterUserJsonBuilder.Build();

    request.Email = email!;

    // Act
    var result = validator.Validate(request);

    // Assert
    result.IsValid.Should().BeFalse();

    result.Errors.Should().ContainSingle()
        .And.Contain(error =>
            error.ErrorMessage == ResourceErrorMessages.EMAIL_EMPTY);
}
```

A chave EMAIL_EMPTY e a sintaxe exata das assertions são reconstruídas conforme a documentação anterior.

A anotação string? explicita que null é uma entrada intencional de teste. O operador null-forgiving em email! permite atribuir esse valor mesmo quando a propriedade do DTO é declarada como não anulável; não modifica o valor em runtime.

O professor depura o teste e observa IsValid false e somente uma mensagem de e-mail obrigatório. Em seguida, confirma que as três variações passam.

A alteração ocorreu no código de produção (validador), não na expectativa do teste. Relaxar a assertion para aceitar qualquer quantidade de falhas ocultaria o problema que se pretendia corrigir.

## 8. Teste de e-mail preenchido, mas inválido

A regra de obrigatoriedade foi corrigida. Agora é necessário provar que a validação de formato continua ativa.

O professor cria um Fact com um endereço que não contém o separador arroba. Exemplo fictício equivalente:

```csharp
[Fact]
public void Error_Email_Invalid()
{
    var validator = new RegisterUserValidator();
    var request = RequestRegisterUserJsonBuilder.Build();

    request.Email = "ana.com";

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();

    result.Errors.Should().ContainSingle()
        .And.Contain(error =>
            error.ErrorMessage == ResourceErrorMessages.EMAIL_INVALID);
}
```

A entrada escolhida satisfaz NotEmpty, torna a condição de When verdadeira e falha em EmailAddress.

O professor executa o teste e relata sua aprovação.

Esse cenário é importante porque os testes de e-mail vazio, isoladamente, não comprovariam que a regra de formato permanece ativa.

## 9. Testar a integração da regra de senha ao RegisterUserValidator

RegisterUserValidator utiliza o validador de senha personalizado por meio de SetValidator, conforme a aula 156.

O professor decide testar somente uma condição representativa de senha inválida no validador de cadastro. Escolhe uma senha vazia.

```csharp
[Fact]
public void Error_Password_Empty()
{
    var validator = new RegisterUserValidator();
    var request = RequestRegisterUserJsonBuilder.Build();

    request.Password = string.Empty;

    var result = validator.Validate(request);

    result.IsValid.Should().BeFalse();

    result.Errors.Should().ContainSingle()
        .And.Contain(error =>
            error.ErrorMessage == ResourceErrorMessages.INVALID_PASSWORD);
}
```

A chave INVALID_PASSWORD é ilustrativa, baseada na referência oral à mensagem de senha inválida. Consultar os recursos reais do projeto.

O professor executa o teste e observa sucesso.

O objetivo é confirmar que a composição do validador de cadastro inclui a regra de senha e produz a mensagem esperada. As demais condições de senha serão exercitadas diretamente na classe PasswordValidator.

Embora haja colaboração entre classes dentro do validador, esse teste continua sendo um teste unitário em sentido prático: não depende de infraestrutura externa.

## 10. Separação das responsabilidades de teste

A suíte passa a ter dois focos:

| RegisterUserValidatorTest | PasswordValidatorTest |
|---|---|
| Request completo | Valor de senha |
| Nome obrigatório | Ausência de valor |
| E-mail obrigatório | Comprimento mínimo |
| Formato do e-mail | Maiúscula, minúscula, número e símbolo |
| Composição da regra de senha | Caminhos internos de IsValid |
| ValidationResult e mensagens | Retorno booleano |

O professor considera suficiente testar uma falha representativa de senha na validação de cadastro e aprofundar todas as regras em uma classe separada.

Isso reduz duplicação de casos, mantendo uma verificação de que as duas classes estão corretamente conectadas.

**Complemento:** testar diretamente PasswordValidator não substitui todos os testes do pipeline de FluentValidation. Uma chamada direta a IsValid não verifica, por exemplo, a criação de ValidationFailure e a formatação final de mensagens. O teste do request completo ajuda a cobrir essa diferença.

## 11. Instanciar PasswordValidator<T> e ValidationContext<T>

O validador estudado na aula 157 é genérico. Portanto, ao instanciá-lo, é necessário fornecer o tipo da entidade ou request que constitui a raiz da validação.

```csharp
var validator = new PasswordValidator<RequestRegisterUserJson>();
```

No contexto do curso, a classe deriva de uma especialização de PropertyValidator<T, string> e sobrescreve um método com esta forma:

```csharp
public override bool IsValid(
    ValidationContext<T> context,
    string password)
{
    // Regras da senha.
}
```

O tipo T representa o objeto raiz; o tipo da propriedade validada é string.

A diferença entre as duas APIs é importante:

| Método | Retorno |
|---|---|
| RegisterUserValidator.Validate(request) | ValidationResult |
| PasswordValidator<T>.IsValid(context, password) | bool |

O professor tenta criar ValidationContext sem argumentos, mas recebe erro de compilação porque a construção precisa de uma instância a validar.

A correção é:

```csharp
var context = new ValidationContext<RequestRegisterUserJson>(
    new RequestRegisterUserJson());
```

Essa instância não precisa ser preenchida com Bogus para o teste booleano atual. O valor de senha será passado diretamente a IsValid, e o objeto raiz não é consultado para decidir as regras narradas.

Não afirmar que ValidationContext seja desnecessário: o método exige esse argumento, e validadores mais complexos podem consultar dados do objeto raiz, informações contextuais e o formatador de mensagens.

O método do curso também pode registrar argumentos no MessageFormatter, conforme a aula 157. Isso é diferente de retornar um ValidationResult.

## 12. Testar diretamente IsValid com Theory e InlineData

Reconstrução didática do teste parametrizado. As strings abaixo foram selecionadas para reproduzir as categorias e a estratégia de ordenação narradas; não constituem uma transcrição literal de todos os InlineData exibidos.

```csharp
using FluentAssertions;
using FluentValidation;
using Xunit;

// Importar os namespaces reais de PasswordValidator
// e RequestRegisterUserJson.

public class PasswordValidatorTest
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("a")]
    [InlineData("aaaa")]
    [InlineData("aaaaa")]
    [InlineData("aaaaaaa")]
    [InlineData("aaaaaaaa")]
    [InlineData("AAAAAAAA")]
    [InlineData("Aaaaaaaa")]
    [InlineData("Aaaaaaa1")]
    public void Error_Password_Invalid(string? password)
    {
        // Arrange
        var validator =
            new PasswordValidator<RequestRegisterUserJson>();

        var context =
            new ValidationContext<RequestRegisterUserJson>(
                new RequestRegisterUserJson());

        // Act
        bool result = validator.IsValid(context, password!);

        // Assert
        result.Should().BeFalse();
    }
}
```

O operador password! permite passar null intencionalmente ao método cuja assinatura foi reconstruída como string. Não transforma null em uma senha vazia.

O retorno já é booleano. Portanto, não existe result.IsValid nesse teste, nem uma coleção result.Errors.

O professor corrige o nome da função copiada de outro teste: agora a finalidade não é apenas verificar senha vazia, mas verificar várias formas de senha inválida.

A versão da aula termina com uma Theory de falhas. Um Fact de sucesso diretamente em PasswordValidator não é demonstrado; existe um caminho de sucesso indireto no teste de cadastro da aula 171.

## 13. Guard clauses e ordem dos testes

O PasswordValidator possui condições sequenciais com retorno antecipado false. A ordem narrada é:

```text
1. Senha nula, vazia ou somente espaços? -> false
2. Comprimento menor que 8?             -> false
3. Não possui maiúscula?                -> false
4. Não possui minúscula?                -> false
5. Não possui número?                   -> false
6. Não possui um símbolo permitido?     -> false

Se nenhuma condição de falha ocorrer -> true
```

Esses retornos antecipados são guard clauses.

Ao testar a quinta condição, é necessário fornecer uma senha que não provoque retorno nas quatro anteriores. Caso contrário, o teste pode passar retornando false sem exercitar a condição que deveria testar.

Exemplo: "abc" não possui número, mas falha primeiro por comprimento. Não é uma boa entrada para demonstrar o caminho de ausência de número.

### Matriz de entradas representativas

| Entrada fictícia | Comprimento | Primeira condição de rejeição esperada |
|---|---:|---|
| null | — | Obrigatoriedade |
| "" | 0 | Obrigatoriedade |
| "   " | 3 | Obrigatoriedade |
| "aaaaaaa" | 7 | Comprimento |
| "aaaaaaaa" | 8 | Ausência de maiúscula |
| "AAAAAAAA" | 8 | Ausência de minúscula |
| "Aaaaaaaa" | 8 | Ausência de número |
| "Aaaaaaa1" | 8 | Ausência de símbolo permitido |

A sequência acima acompanha a estratégia explicada pelo professor. Algumas entradas violam mais de uma regra, mas foram escolhidas para passar pelas condições anteriores à que se pretende atingir.

Por exemplo, "AAAAAAAA" não possui minúscula, número ou símbolo, mas a primeira rejeição após as verificações de preenchimento, comprimento e maiúscula ocorre na ausência de minúscula.

O professor usa breakpoints para observar os retornos e confirmar que diferentes entradas alcançam os ifs esperados.

## 14. Cobertura de branches e qualidade das entradas

**Aprofundamento complementar.**

Cobertura de código indica quais partes foram executadas pelos testes. Cobertura de branches considera os caminhos alternativos de decisões, como a avaliação verdadeira e falsa de um if.

A estratégia do professor procura exercitar as condições de rejeição. Isso é útil, mas não comprova por si só um percentual de cobertura. A gravação não apresenta relatório de cobertura.

Uma forma de fortalecer os testes é criar entradas que violem exatamente uma regra, mantendo todas as demais satisfeitas, quando possível:

| Regra isolada | Entrada fictícia | Observação |
|---|---|---|
| Comprimento mínimo | Abcd1!e | 7 caracteres |
| Maiúscula | abcdef1! | 8 caracteres, sem maiúscula |
| Minúscula | ABCDEF1! | 8 caracteres, sem minúscula |
| Número | Abcdefg! | 8 caracteres, sem número |
| Símbolo permitido | Abcdef12 | 8 caracteres, sem símbolo |

Isso permite detectar mais facilmente regressões independentes da ordem dos ifs. Se a regra de maiúscula for removida, por exemplo, a entrada abcdef1! pode passar a ser aceita e o teste falhará.

Com a entrada aaaaaaaa, a remoção da regra de maiúscula poderia não ser percebida pelo resultado booleano, porque ainda faltariam números e símbolos.

Os exemplos acima são complementares; não correspondem necessariamente às strings digitadas na aula.

### Testes de sucesso e fronteira

A condição mínima exige oito caracteres. Um teste direto de sucesso complementar seria:

```csharp
[Theory]
[InlineData("Abcdef1!")]
[InlineData("Abcdef1?")]
[InlineData("Abcdef1.")]
[InlineData("Abcdef1*")]
public void Success(string password)
{
    var validator =
        new PasswordValidator<RequestRegisterUserJson>();

    var context =
        new ValidationContext<RequestRegisterUserJson>(
            new RequestRegisterUserJson());

    var result = validator.IsValid(context, password);

    result.Should().BeTrue();
}
```

As quatro entradas têm oito caracteres e cada uma contém um dos símbolos aceitos pelo curso.

Esse teste verifica o retorno true diretamente, a fronteira do comprimento e a aceitação individual dos quatro símbolos. Não foi implementado pelo professor nesta gravação.

Não confundir aprovação da política de composição do curso com uma avaliação completa da força de uma senha real.

## 15. Resultado e exercícios

Ao final da aula, o professor considera concluídos os testes do RegisterUserValidator e os casos de senha inválida que escreveu.

| Grupo | Resultado narrado |
|---|---|
| Success do cadastro | Já aprovado na aula 171 |
| Nome obrigatório | Três casos aprovados na aula 171 |
| E-mail obrigatório | Três casos aprovados após a correção |
| E-mail inválido | Fact aprovado |
| Senha vazia no cadastro | Fact aprovado |
| PasswordValidator diretamente | Casos parametrizados de falha demonstrados e considerados concluídos pelo professor |

Os cinco métodos de teste do cadastro representam nove casos pelos atributos descritos (1 + 3 + 3 + 1 + 1). Esse total é derivado dos cenários, não de uma execução conjunta exibida nesta aula. A transcrição não permite determinar com segurança a quantidade final de InlineData do PasswordValidator.

Os testes de caso de uso, persistência, e-mail duplicado no banco, geração de token e integração HTTP continuam pendentes nesta etapa.

### Exercícios de fixação

1. Explique por que o When sem segundo argumento permitiu que um e-mail vazio fosse aceito.
2. Reproduza a solução com CurrentValidator em um campo obrigatório de telefone, utilizando uma regra de formato coerente com o domínio.
3. Compare When e CascadeMode.Stop em uma cadeia com três validadores.
4. Escreva uma Theory que teste null, vazio e espaços em branco.
5. Explique por que IsValid retorna bool, enquanto Validate retorna ValidationResult.
6. Explique qual instância é necessária para construir ValidationContext<T>.
7. Crie uma entrada que alcance a condição de ausência de número sem falhar nas condições anteriores.
8. Crie uma entrada que viole somente a regra de ausência de maiúscula.
9. Adicione testes de sucesso com exatamente oito caracteres e cada símbolo aceito.
10. Explique por que testar um resultado false não comprova sozinho que todas as condições de rejeição estão corretas.

**Respostas orientadoras:** When aplica-se por padrão aos validadores anteriores da cadeia; CurrentValidator restringe a condição; Cascade.Stop depende do resultado das regras anteriores; ValidationContext representa o contexto do objeto raiz; IsValid executa diretamente o componente de validação; entradas devem permitir alcançar a condição desejada e, preferencialmente, violar apenas a regra testada; a cobertura precisa incluir caminhos de sucesso e falha.

### Referências

Documentação oficial consultada para os esclarecimentos:

- [FluentValidation — Conditions](https://docs.fluentvalidation.net/en/latest/conditions.html): When, AllValidators e CurrentValidator.
- [FluentValidation — Custom Validators](https://docs.fluentvalidation.net/en/latest/custom-validators.html): PropertyValidator, ValidationContext e IsValid.
- [FluentValidation — Cascade Mode](https://docs.fluentvalidation.net/en/latest/cascade.html): continuação e interrupção de cadeias.
- [FluentValidation — Built-in Validators](https://docs.fluentvalidation.net/en/latest/built-in-validators.html): verificações de obrigatoriedade e formato.

**Conclusão:** a aula demonstra como testes unitários identificam tanto uma divergência no conjunto de mensagens quanto uma regressão de obrigatoriedade introduzida por uma condição de escopo inadequado. O professor corrige o When com ApplyConditionTo.CurrentValidator e separa os testes de composição do cadastro dos testes de regras internas de senha. A próxima etapa anunciada é testar os casos de uso, ou seja, as regras de negócio que orquestram dependências.
