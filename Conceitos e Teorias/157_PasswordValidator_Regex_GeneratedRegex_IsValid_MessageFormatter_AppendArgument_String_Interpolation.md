# Aula 157 — PasswordValidator, Regex, GeneratedRegex, mensagens personalizadas e escape de caracteres

> **Objetivo:** implementar a validação reutilizável de senhas, compreender expressões regulares, geração de código em compilação e personalização de mensagens no FluentValidation.
>
> **Pré-requisito:** [Aula 156 — Cadastro de usuários, Generics e PropertyValidator](156_Cadastro_User_RegisterUserUseCase_FluentValidation_Generics_PropertyValidator_SetValidator.md).
>
> **Fonte:** transcrição de aproximadamente 16min45s, lida integralmente do arquivo fornecido. O professor implementa IsValid, verifica nulidade e comprimento, aplica quatro expressões regulares, utiliza a sugestão do Visual Studio para GeneratedRegex e sobrescreve GetDefaultMessageTemplate.
>
> **Fidelidade:** o nome da constante ERROR_MESSAGE_KEY, o valor errorMessage, o identificador ResourceErrorMessages.INVALID_PASSWORD e os nomes dos métodos de regex são reconstruídos a partir da narração; a capitalização exata e os namespaces não são confirmados. A classe partial e a assinatura dos métodos são reconstruídas conforme os requisitos técnicos de GeneratedRegex. A aula termina com a implementação do validador, sem demonstração de testes, chamada HTTP, persistência ou emissão de JWT. Correções e orientações de segurança são complementos explicitamente separados.

## 1. Uma política de senha compartilhada

Na aula 156, foi criada a estrutura de PasswordValidator<T>, derivada de PropertyValidator<T, string>.

A intenção é concentrar as regras de senha em um componente que possa ser utilizado em cadastro, alteração de senha e redefinição, quando esses fluxos compartilham a mesma política.

```csharp
RuleFor(user => user.Password)
    .SetValidator(new PasswordValidator<RequestRegisterUserJson>());
```

T representa o tipo do objeto que contém a propriedade. A string representa o valor a ser validado. IsValid recebe esse valor diretamente, sem precisar conhecer o nome da propriedade de cada DTO.

Quando uma regra compartilhada muda, os validadores que utilizam esse componente passam a aplicar a nova regra quando executados com a versão atualizada do código.

Isso não altera automaticamente senhas já armazenadas, nem significa que toda operação de login deva rejeitar uma senha antiga por não atender a uma política nova.

## 2. Política definida na aula

O professor prepara uma mensagem de erro única no recurso de mensagens, informando os seguintes requisitos:

| Regra | Condição de aprovação |
|---|---|
| Obrigatoriedade | Não ser null, vazia ou composta apenas por espaços em branco |
| Comprimento | Pelo menos 8 caracteres, conforme string.Length |
| Maiúsculas | Pelo menos uma letra de A a Z |
| Minúsculas | Pelo menos uma letra de a a z |
| Números | Pelo menos um dígito de 0 a 9 |
| Símbolos | Pelo menos um dos caracteres !, ?, * ou . |

O professor reaproveita a mesma mensagem em todas as falhas. Sugere que o estudante possa criar mensagens distintas para cada condição.

Uma mensagem equivalente ao conteúdo narrado:

```text
A senha deve ter no mínimo oito caracteres, contendo pelo menos
uma letra maiúscula, uma letra minúscula, um número e um caractere
especial (!, ?, * ou .).
```

A mensagem integral do arquivo de recursos não está disponível, portanto o texto acima é uma paráfrase didática.

### Limites da política

As verificações descritas exigem a presença de pelo menos um símbolo do conjunto indicado. Não proíbem a presença de outros símbolos, de espaços ou de caracteres Unicode adicionais, desde que todas as condições obrigatórias sejam atendidas.

Os intervalos A-Z e a-z são intervalos ASCII, não representam todas as letras maiúsculas e minúsculas existentes no Unicode.

A aula não define comprimento máximo, lista de senhas comprometidas, proteção contra tentativas de login ou algoritmo de hash.

## 3. Guard clauses e string.IsNullOrWhiteSpace

O primeiro teste é:

```csharp
if (string.IsNullOrWhiteSpace(password))
{
    // Registrar a mensagem de erro.
    return false;
}
```

IsNullOrWhiteSpace retorna true se a referência for nula, se a string estiver vazia ou se todos os seus caracteres forem considerados espaços em branco.

| Valor | Resultado de IsNullOrWhiteSpace |
|---|---|
| null | true |
| "" | true |
| "   " | true |
| "\t\n" | true |
| "a" | false |
| " a " | false |

O retorno antecipado caracteriza uma guard clause, ou cláusula de guarda: uma condição que encerra o método quando um requisito necessário não é atendido.

Essa estratégia evita aninhamento excessivo e protege as verificações seguintes contra valores inadequados.

## 4. Comprimento e ordem das verificações

Depois de verificar a nulidade, o professor testa:

```csharp
if (password.Length < 8)
{
    // Registrar a mensagem de erro.
    return false;
}
```

A condição rejeita comprimentos inferiores a oito; valores iguais ou superiores passam por essa etapa.

A ordem é importante. Acessar Length em uma referência null causa NullReferenceException. O retorno antecipado da primeira regra impede que isso ocorra nesse fluxo.

```text
Receber senha
    |
    +-- Nula, vazia ou espaços? -> false
    |
    +-- Comprimento < 8? -> false
    |
    +-- Demais verificações
```

**Complemento técnico:** string.Length conta unidades de código UTF-16, não necessariamente caracteres Unicode percebidos pelo usuário. Para os exemplos ASCII da aula, a contagem coincide com a quantidade de caracteres. Emojis e combinações Unicode podem apresentar diferenças.

## 5. Expressões regulares (Regex)

Uma expressão regular descreve um padrão de texto. No .NET, a classe Regex pertence ao namespace System.Text.RegularExpressions.

```csharp
using System.Text.RegularExpressions;

bool result = Regex.IsMatch(password, @"[A-Z]+");
```

O método IsMatch verifica se existe uma correspondência do padrão dentro do texto e retorna bool.

- password é a entrada.
- O segundo argumento é o padrão.
- O prefixo @ define um literal verbatim em C#, tornando mais conveniente escrever barras invertidas de regex.
- Os colchetes formam uma classe de caracteres.
- O hífen entre A e Z define um intervalo.
- O quantificador + exige uma ou mais ocorrências consecutivas do elemento anterior.

O professor deseja encontrar pelo menos uma letra maiúscula em qualquer posição da senha. Por isso, utiliza uma condição negada:

```csharp
if (!Regex.IsMatch(password, @"[A-Z]+"))
{
    // Não existe letra maiúscula ASCII.
    return false;
}
```

O ! antes da chamada é o operador lógico de negação. Se IsMatch retornar false, a negação produzirá true e a cláusula será executada.

### O que o padrão não faz?

[A-Z]+ não exige que a string inteira seja composta por letras maiúsculas. Sem âncoras, IsMatch procura uma correspondência em qualquer posição.

Neste caso, o + é válido, mas dispensável: [A-Z] também seria suficiente para verificar a existência de pelo menos uma letra maiúscula.

Exemplo complementar:

```csharp
Regex.IsMatch("abcD123", @"[A-Z]+"); // true
Regex.IsMatch("abc123", @"[A-Z]+");  // false
```

## 6. Os quatro padrões

O professor replica a estrutura para minúsculas, números e símbolos.

```csharp
Regex.IsMatch(password, @"[A-Z]+");
Regex.IsMatch(password, @"[a-z]+");
Regex.IsMatch(password, @"[0-9]+");
Regex.IsMatch(password, @"[\!\?\*\.]+");
```

A última expressão reproduz a técnica narrada de anteceder cada símbolo com uma barra invertida. A grafia exata não foi lida da tela.

| Padrão | O que encontra |
|---|---|
| [A-Z]+ | Uma ou mais letras maiúsculas ASCII |
| [a-z]+ | Uma ou mais letras minúsculas ASCII |
| [0-9]+ | Um ou mais dígitos ASCII |
| [\!\?\*\.]+ | Uma ou mais ocorrências de !, ?, * ou . |

### Escape em regex e strings C#

Existem dois níveis diferentes de interpretação:

1. O compilador C# interpreta o literal de string.
2. O mecanismo Regex interpreta o texto resultante como padrão.

Em um literal verbatim, a barra invertida normalmente permanece como parte da string:

```csharp
var pattern = @"\d";
```

Em um literal comum, é necessário escapar a própria barra para obter o mesmo conteúdo:

```csharp
var pattern = "\\d";
```

Ambos produzem o padrão \d. No .NET, \d normalmente reconhece dígitos decimais Unicode; [0-9] limita o conjunto aos dígitos ASCII.

**Correção técnica:** dentro de uma classe de caracteres, !, ?, * e . não precisam ser escapados nesse contexto. Portanto, é possível simplificar a expressão do professor:

```csharp
Regex.IsMatch(password, @"[!?*.]+");
```

O conjunto de símbolos reconhecidos é o mesmo. Fora dos colchetes, alguns desses caracteres têm significado especial; por exemplo, . representa um caractere conforme as opções de regex, e * e ? podem atuar como quantificadores.

O fato de um símbolo aparecer em um padrão de presença não transforma o padrão em uma lista de todos os caracteres permitidos.

## 7. Mensagens de erro: ValidationContext<T>

A assinatura de IsValid recebe dois parâmetros:

```csharp
public override bool IsValid(
    ValidationContext<T> context,
    string password)
```

password contém a propriedade selecionada por RuleFor. context fornece informações e recursos do processo de validação.

O professor observa que retornar false indica uma falha, mas não define por si só a mensagem personalizada desejada.

Para fornecer a mensagem do recurso de localização, utiliza:

```csharp
context.MessageFormatter.AppendArgument(
    ERROR_MESSAGE_KEY,
    ResourceErrorMessages.INVALID_PASSWORD);

return false;
```

A constante é definida uma vez:

```csharp
private const string ERROR_MESSAGE_KEY = "errorMessage";
```

A API AppendArgument recebe o nome de um placeholder e seu valor. O conceito apresentado pelo professor é o de associação chave-valor:

| Elemento | Valor ilustrativo |
|---|---|
| Chave | errorMessage |
| Valor | Mensagem localizada de senha inválida |

AppendArgument não lança uma exceção de validação, não adiciona sozinho uma falha e não retorna uma resposta HTTP. Ele prepara o argumento que será utilizado na formatação da mensagem.

A falha da propriedade é indicada pelo retorno false. A infraestrutura do FluentValidation cria o resultado de validação correspondente. O caso de uso da aula 156 posteriormente reúne as mensagens e utiliza a exceção personalizada já existente.

É importante não incluir a senha recebida em mensagens de erro ou logs.

## 8. GetDefaultMessageTemplate

Para que o FluentValidation saiba como usar o argumento personalizado, o professor sobrescreve GetDefaultMessageTemplate.

```csharp
protected override string GetDefaultMessageTemplate(string errorCode)
{
    return "{errorMessage}";
}
```

O texto entre chaves é um placeholder a ser interpretado pelo MessageFormatter do FluentValidation.

As chaves precisam fazer parte do valor da string retornada. O nome interno precisa corresponder ao primeiro argumento de AppendArgument.

```text
AppendArgument("errorMessage", mensagem)
                     |
                     v
Template: {errorMessage}
                     |
                     v
Mensagem formatada de validação
```

A documentação oficial de validadores personalizados confirma esse mecanismo de placeholders e a assinatura de GetDefaultMessageTemplate.

O template padrão pode ser substituído por uma configuração explícita de mensagem na regra; a aula utiliza a mensagem padrão do validador compartilhado.

## 9. Interpolação de strings e escape de chaves

O professor deseja reaproveitar a constante em vez de repetir o nome errorMessage.

Considere:

```csharp
const string ERROR_MESSAGE_KEY = "errorMessage";
```

A expressão abaixo não produz o placeholder desejado:

```csharp
var template = $"{ERROR_MESSAGE_KEY}";
// Resultado: errorMessage
```

A interpolação substitui a expressão entre chaves pelo valor da constante. As chaves delimitadoras não fazem parte do resultado.

Para obter chaves literais em uma string interpolada comum, utilizar chaves duplicadas.

```csharp
var template = $"{{{ERROR_MESSAGE_KEY}}}";
// Resultado: {errorMessage}
```

A leitura da expressão é:

- {{: produz uma chave de abertura literal.
- {ERROR_MESSAGE_KEY}: insere o valor da constante.
- }}: produz uma chave de fechamento literal.

São três chaves consecutivas em cada extremidade porque dois mecanismos coexistem: escape e interpolação.

| Expressão | Resultado |
|---|---|
| "errorMessage" | errorMessage |
| "{errorMessage}" | {errorMessage} |
| $"{ERROR_MESSAGE_KEY}" | errorMessage |
| $"{{{ERROR_MESSAGE_KEY}}}" | {errorMessage} |

O código final utiliza o template construído com a constante:

```csharp
protected override string GetDefaultMessageTemplate(string errorCode)
    => $"{{{ERROR_MESSAGE_KEY}}}";
```

Uma alternativa complementar seria concatenar as três partes:

```csharp
return "{" + ERROR_MESSAGE_KEY + "}";
```

Não confundir o escape de chaves da interpolação com as regras de escape de regex. São linguagens e etapas de interpretação diferentes.

## 10. GeneratedRegex e Source Generators

Após implementar as quatro verificações com Regex.IsMatch estático, o professor observa uma sugestão de melhoria do Visual Studio e aceita a conversão para métodos com atributo.

O recurso é GeneratedRegexAttribute, disponível a partir do .NET 7.

Antes:

```csharp
Regex.IsMatch(password, @"[A-Z]+")
```

Depois:

```csharp
UpperCaseLetter().IsMatch(password)
```

O método é declarado da seguinte forma:

```csharp
[GeneratedRegex(@"[A-Z]+")]
private static partial Regex UpperCaseLetter();
```

O atributo informa o padrão ao gerador de código do SDK. O gerador produz a implementação do método durante a compilação, evitando escrever manualmente a implementação gerada.

A classe que contém a declaração também precisa ser partial para receber os membros gerados. O método é parcial, não genérico, sem parâmetros e retorna Regex. Não confundir a classe genérica PasswordValidator<T> com um método genérico de regex.

O professor aplica a mesma conversão para os padrões de minúsculas, números e símbolos.

### Por que utilizar essa abordagem?

O código gerado pode reutilizar uma instância de Regex e reduzir o trabalho de preparação em tempo de execução. É especialmente útil quando o padrão é conhecido em tempo de compilação.

Não é correto afirmar que todo uso de Regex.IsMatch estático necessariamente recompila o padrão a cada chamada: o .NET também possui mecanismos de cache para chamadas estáticas.

GeneratedRegex não altera a regra de senha, não criptografa os dados e não torna automaticamente toda expressão regular segura ou mais rápida em qualquer cenário.

## 11. Implementação consolidada

Reconstrução fiel à sequência lógica ensinada, preservando os retornos antecipados e a repetição explícita de AppendArgument. Os identificadores e o namespace do recurso precisam ser ajustados ao projeto real.

```csharp
using FluentValidation;
using FluentValidation.Validators;
using System.Text.RegularExpressions;
// using do namespace de ResourceErrorMessages no projeto Exception.

public partial class PasswordValidator<T>
    : PropertyValidator<T, string>
{
    private const string ERROR_MESSAGE_KEY = "errorMessage";

    public override string Name => "PasswordValidator";

    public override bool IsValid(
        ValidationContext<T> context,
        string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        if (password.Length < 8)
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        if (!UpperCaseLetter().IsMatch(password))
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        if (!LowerCaseLetter().IsMatch(password))
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        if (!Numbers().IsMatch(password))
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        if (!SpecialSymbols().IsMatch(password))
        {
            context.MessageFormatter.AppendArgument(
                ERROR_MESSAGE_KEY,
                ResourceErrorMessages.INVALID_PASSWORD);

            return false;
        }

        return true;
    }

    protected override string GetDefaultMessageTemplate(string errorCode)
        => $"{{{ERROR_MESSAGE_KEY}}}";

    [GeneratedRegex(@"[A-Z]+")]
    private static partial Regex UpperCaseLetter();

    [GeneratedRegex(@"[a-z]+")]
    private static partial Regex LowerCaseLetter();

    [GeneratedRegex(@"[0-9]+")]
    private static partial Regex Numbers();

    [GeneratedRegex(@"[\!\?\*\.]+")]
    private static partial Regex SpecialSymbols();
}
```

O código é uma reconstrução, não foi compilado independentemente nesta documentação. O projeto do curso já utiliza versões modernas do .NET. Para ambientes anteriores ao .NET 7, a forma com Regex.IsMatch estático é uma alternativa.

A validação de senha fica centralizada no PropertyValidator. O registro continua utilizando SetValidator como na aula anterior.

## 12. Fluxo de execução e testes propostos

O método termina na primeira condição inválida. Se nenhuma condição de falha for satisfeita, alcança return true.

```text
IsValid
  |
  +-- Nula/vazia/espaços?     sim -> mensagem + false
  +-- Menos de 8 unidades?    sim -> mensagem + false
  +-- Sem maiúscula ASCII?    sim -> mensagem + false
  +-- Sem minúscula ASCII?    sim -> mensagem + false
  +-- Sem número ASCII?      sim -> mensagem + false
  +-- Sem ! ? * .?           sim -> mensagem + false
  |
  +-- return true
```

### Casos de teste sugeridos

Valores exclusivamente fictícios para estudar o comportamento, não sugestões de senhas reais:

| Entrada | Resultado esperado | Motivo |
|---|---|---|
| null | false | Obrigatoriedade |
| "" | false | Obrigatoriedade |
| "        " | false | Apenas espaços |
| "Aa1!" | false | Menos de oito |
| "abcdef1!" | false | Sem maiúscula |
| "ABCDEF1!" | false | Sem minúscula |
| "Abcdefg!" | false | Sem número |
| "Abcdef12" | false | Sem símbolo exigido |
| "Abcdef1@" | false | @ sozinho não satisfaz o conjunto |
| "Abcdef1!" | true | Atende às seis condições |
| "Abcde1!@" | true | Símbolo extra não é proibido |

Esses resultados decorrem da lógica reconstruída, mas não são resultados de testes executados pelo professor.

Para verificar o componente de forma automatizada, pode-se criar um DTO de teste, associar PasswordValidator ao campo correspondente em um AbstractValidator e executar Validate ou utilizar as extensões de testes do FluentValidation.

## 13. Complementos técnicos: reutilização, refatoração e segurança

### Refatoração opcional

As cláusulas da aula repetem a preparação da mesma mensagem. Em um projeto posterior, seria possível extrair uma função auxiliar que recebe o contexto, registra o argumento e retorna false. Essa alteração não foi demonstrada.

O DRY deve ser aplicado quando existe conhecimento verdadeiramente compartilhado. Não é necessário juntar regras diferentes apenas porque possuem estruturas sintáticas semelhantes.

### Política do curso versus segurança de produção

A política de oito caracteres com composição obrigatória é a regra didática desta implementação, não uma garantia de segurança.

Em sistemas reais, considerar comprimento adequado, aceitação de frases-senha, prevenção de senhas conhecidas ou comprometidas, proteção contra tentativas repetidas, MFA quando apropriado e armazenamento com algoritmos específicos de hash de senhas.

Regras rígidas de composição não devem ser confundidas com comprovação de resistência a ataques. Não restringir silenciosamente a senha por meio de Trim ou truncamento.

Validação da nova senha, autenticação e armazenamento de credenciais são responsabilidades diferentes. O PasswordValidator apenas avalia a política definida; não gera hash, não persiste o usuário, não autentica e não emite tokens.

## 14. Exercícios e revisão

1. Explique por que IsNullOrWhiteSpace deve vir antes de Length.
2. Diferencie [A-Z], [A-Z]+ e uma expressão ancorada que exige exclusivamente letras maiúsculas.
3. Explique por que a regra de símbolos não impede outros caracteres.
4. Compare o literal verbatim @"\d" com o literal comum "\\d".
5. Reescreva um Regex.IsMatch estático como método parcial com GeneratedRegex.
6. Explique a responsabilidade de AppendArgument e GetDefaultMessageTemplate.
7. Determine o resultado de uma string interpolada com três chaves de abertura e fechamento.
8. Proponha testes para cada condição de falha e para o caminho de sucesso.
9. Identifique quais partes do cadastro ainda faltam implementar depois do validador.

**Respostas essenciais:** a primeira guarda impede acesso a uma referência nula; + exige uma ou mais ocorrências e IsMatch busca uma correspondência; o padrão de símbolos verifica presença, não exclusividade; o gerador produz a implementação em compilação; AppendArgument associa um valor ao placeholder, enquanto GetDefaultMessageTemplate define o template; chaves duplicadas representam chaves literais; persistência segura e geração de tokens continuam pendentes.

### Referências para aprofundamento

Documentação oficial consultada para as APIs e o gerador de regex:

- FluentValidation, Custom Validators: https://docs.fluentvalidation.net/en/latest/custom-validators.html
- .NET, Regular expression source generators: https://learn.microsoft.com/dotnet/standard/base-types/regular-expression-source-generators
- Diagnósticos de GeneratedRegex: https://learn.microsoft.com/dotnet/fundamentals/syslib-diagnostics/syslib1040-1049

Leitura complementar:

- Expressões regulares: https://learn.microsoft.com/dotnet/standard/base-types/regular-expressions
- Interpolação em C#: https://learn.microsoft.com/dotnet/csharp/language-reference/tokens/interpolated
- Segurança de autenticação: https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html

**Conclusão:** o professor termina o PasswordValidator<T> com seis condições, expressões regulares geradas durante a compilação e mensagem personalizada por placeholder. O conhecimento é reutilizável em outros validadores e aplicações. A aula não demonstra testes de execução do cadastro; as próximas etapas ainda precisam garantir persistência e proteção das credenciais.
