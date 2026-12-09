# Aula 175 — Testes unitários com Moq: Setup, Returns, It.IsAny<T>, valores padrão e mocks de interfaces

> **Objetivo:** compreender como o Moq substitui dependências, por que o curso prioriza interfaces e como configurar métodos que retornam valores. Aplicar esses conceitos aos builders do gerador de JWT e do serviço de hashing de senhas.
>
> **Pré-requisitos:** [Aula 174 — MapperBuilder e primeiros mocks](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md), [Aula 173 — Testes de Use Cases](173_Testes_Unitarios_UseCases_RegisterUserUseCase_Async_Task_CreateUseCase_Mocks_Dependencias.md), [Aula 38 — Override, virtual e base](38_Override_virtual_e_base.md), [Aula 158 — Hashing de senhas](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md) e [Aula 164 — Geração de JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md).
>
> **Fonte:** transcrição de aproximadamente 17min42s (início da última fala), 653 linhas, conferida no TXT enviado. O professor recapitula mocks, explica o modificador virtual e valores padrão, demonstra Setup e Returns com e sem parâmetros, aplica It.IsAny<T>() ao gerador de tokens e ao serviço de senha e substitui mais dois argumentos do RegisterUserUseCase.
>
> **Fidelidade:** os códigos são reconstruções da narração. Os valores fixos do token e do hash não foram transcritos literalmente; utilizam-se exemplos fictícios. A grafia JwtTokenGeneratorBuilder e os nomes de pastas e variáveis são reconstruções coerentes com a aula. A interface real Generate recebe User; sua versão sem parâmetros é apenas uma demonstração temporária. As posições do construtor agora estão identificadas: mapper (1), passwordEncryptor (2), repositório de leitura (3, ainda pendente), repositório de escrita (4), tokenGenerator (5) e unitOfWork (6). Correções e complementos técnicos estão destacados. Nenhum exemplo foi compilado ou executado independentemente, e o professor ainda não executa o teste de sucesso completo.

## 1. Entender os mocks em vez de decorar os passos

O professor começa reforçando que a finalidade da aula não é memorizar uma sequência de comandos do Visual Studio. É entender o mecanismo que permite testar um caso de uso isoladamente.

Na aula anterior, foram criados:

- MapperBuilder, que retorna uma implementação real de IMapper.
- UnitOfWorkBuilder, que retorna um objeto simulado de IUnitOfWork.
- UserWriteOnlyRepositoryBuilder, que retorna um objeto simulado de IUserWriteOnlyRepository.

Os dois últimos builders não configuravam retornos específicos, pois os métodos relevantes não devolvem um resultado de negócio.

Nesta aula, a dificuldade muda: o caso de uso precisa receber valores produzidos por outras dependências.

```text
RegisterUserUseCase
    |
    +-- solicita geração do hash -------> precisa de uma string
    +-- solicita geração do token ------> precisa de uma string
    +-- consulta existência do e-mail --> precisa de um bool (próxima aula)
```

A solução será configurar o comportamento das dependências de teste com Moq.

## 2. Recapitulando: o que é um mock?

Na linguagem adotada pelo professor, um mock é uma implementação fake de uma interface, criada para substituir uma dependência real durante um teste.

```csharp
using Moq;

var mock = new Mock<IUnitOfWork>();
IUnitOfWork unitOfWork = mock.Object;
```

Mock<IUnitOfWork> é o objeto responsável pela configuração e pelo acompanhamento das chamadas. A propriedade Object fornece a instância que implementa IUnitOfWork e pode ser injetada no construtor da unidade testada.

O mock não precisa executar o código real de persistência, hashing ou assinatura de tokens. Ele oferece o comportamento controlado que o teste necessita.

**Precisão terminológica:** test double é o termo geral para um substituto utilizado em testes. Um objeto criado pelo Moq pode funcionar como stub ao devolver respostas predefinidas, como mock ao permitir verificações de interações ou como spy ao registrar chamadas. Um fake, em sentido estrito, normalmente possui uma implementação funcional simplificada, por exemplo, um repositório em memória.

O professor utiliza mock em sentido amplo, como já discutido na aula 173.

Também não é rigorosamente correto dizer que um mock não faz absolutamente nada. Ele pode registrar chamadas, devolver valores, executar callbacks ou lançar exceções conforme sua configuração. O que não é executado automaticamente é a lógica da dependência real.

## 3. Moq funciona somente com interfaces?

Não. O professor explica que, apesar de o curso adotar interfaces como regra de projeto para seus mocks, a biblioteca também permite simular classes concretas.

A diferença está no mecanismo utilizado para interceptar as chamadas.

| Tipo | Como a simulação pode funcionar |
|---|---|
| Interface | O Moq gera um objeto que implementa o contrato |
| Classe abstrata | O Moq pode implementar membros abstratos e interceptar membros virtuais apropriados |
| Classe concreta não selada | O Moq pode criar uma classe derivada e interceptar membros sobrescrevíveis |
| Classe selada | Não pode ser herdada para esse mecanismo de proxy |
| Método não virtual de classe concreta | Não pode ser configurado dessa maneira para substituir sua implementação |

Em uma interface, o use case depende da assinatura do método, não da classe que o implementa. Isso permite trocar o serviço real pelo objeto simulado sem alterar o código do use case.

## 4. O papel de virtual ao simular uma classe

O professor apresenta a situação hipotética de criar um mock diretamente da classe geradora de JWT, em vez de utilizar IAccessTokenGenerator.

Exemplo didático simplificado:

```csharp
public class JwtTokenGenerator
{
    public virtual string Generate(User user)
    {
        // Representação simplificada da lógica real.
        throw new NotImplementedException();
    }
}
```

O modificador virtual permite que uma classe derivada sobrescreva o método utilizando override.

```csharp
public class TestTokenGenerator : JwtTokenGenerator
{
    public override string Generate(User user)
    {
        return "token-de-teste";
    }
}
```

O segundo exemplo é uma classe escrita manualmente para ilustrar o mecanismo de herança; não foi implementado pelo professor.

Quando o Moq simula uma classe concreta, utiliza um proxy que pode interceptar membros sobrescrevíveis. Com isso, torna-se possível configurar o método Generate de uma classe apropriada:

```csharp
// Exemplo complementar: classe não selada e método virtual.
var mock = new Mock<JwtTokenGenerator>();

mock.Setup(generator => generator.Generate(It.IsAny<User>()))
    .Returns("token-de-teste");
```

O exemplo pressupõe um construtor acessível e compatível com a criação do proxy. Se a classe real exige argumentos no construtor, eles podem precisar ser fornecidos na criação do Mock<T>.

### Public e virtual não são equivalentes

| Modificador | Finalidade |
|---|---|
| public | Permitir acesso ao membro a partir de outros tipos |
| virtual | Permitir que o membro seja sobrescrito em uma classe derivada |
| override | Sobrescrever uma implementação herdada |
| sealed override | Impedir novas sobrescritas daquele membro |

Um método public não se torna virtual automaticamente. Ele pode ser chamado externamente e, ainda assim, não permitir sobrescrita.

**Precisão:** membros abstratos também são sobrescrevíveis; não é obrigatório que todo membro interceptável seja declarado literalmente com virtual. Métodos estáticos, privados ou não sobrescrevíveis não são interceptados pelo mecanismo convencional de mocks de classes do Moq.

## 5. Por que o professor escolhe mockar interfaces?

O instrutor levanta duas perguntas:

1. O projeto realmente deseja permitir que outras classes sobrescrevam o comportamento do gerador de tokens?
2. É apropriado alterar o modificador de um método de produção somente para conseguir substituí-lo em um teste?

Sua decisão no CashFlow é manter a simulação de dependências baseada em interfaces.

```csharp
public interface IAccessTokenGenerator
{
    string Generate(User user);
}
```

O teste pode criar:

```csharp
var mock = new Mock<IAccessTokenGenerator>();
```

Sem exigir que Generate seja virtual na implementação concreta.

Essa escolha se relaciona com os estudos anteriores de injeção de dependência e Dependency Inversion Principle (DIP): o caso de uso depende do contrato da funcionalidade e não precisa conhecer a implementação de infraestrutura.

**Complemento:** não existe uma regra universal que proíba mocks de classes ou mudanças de código visando melhorar a testabilidade. Refatorações que explicitam responsabilidades e reduzem acoplamento podem ser desejáveis. O problema é introduzir extensibilidade artificial ou alterar o comportamento de produção apenas para satisfazer uma ferramenta de teste, sem justificativa de projeto.

## 6. Métodos sem resultado: por que os mocks anteriores eram simples?

Retomando os contratos da aula 174:

```csharp
public interface IUnitOfWork
{
    Task Commit();
}
```

```csharp
public interface IUserWriteOnlyRepository
{
    Task Add(User user);
}
```

Commit e Add retornam Task, mas não retornam um valor de negócio do tipo T. O caso de uso aguarda sua conclusão e continua se não houver falha.

No comportamento padrão Loose adotado no exemplo, versões modernas do Moq fornecem valores padrão adequados para tarefas assíncronas não configuradas. Assim, os builders da aula anterior podem ser simples:

```csharp
var mock = new Mock<IUnitOfWork>();
return mock.Object;
```

A transação real não ocorre.

O professor resume esse comportamento como se o mock dissesse ao use case que a operação terminou e que ele pode prosseguir.

### Cuidado com a generalização

Não é necessário configurar um método sem retorno quando o objetivo é apenas permitir que a chamada prossiga normalmente no cenário Loose.

Entretanto, pode ser necessário configurá-lo quando:

- o mock utiliza MockBehavior.Strict;
- o cenário espera uma falha da operação;
- o teste precisa simular efeitos específicos;
- o contrato exige determinadas interações.

**Complemento:** um Setup explícito deixa claro o comportamento desejado.

```csharp
mock.Setup(unitOfWork => unitOfWork.Commit())
    .Returns(Task.CompletedTask);
```

Isso continua não executando uma transação real.

## 7. Métodos que retornam valores

Diferentemente de Commit, o gerador de tokens possui um contrato que devolve string:

```csharp
string Generate(User user);
```

O serviço de senhas também devolve string:

```csharp
string Encrypt(string password);
```

O caso de uso utiliza esses resultados:

```csharp
// Representação conceitual do fluxo.
user.Password = _passwordEncryptor.Encrypt(request.Password);

// Após as demais operações:
var token = _tokenGenerator.Generate(user);
```

Se o mock de Generate não estiver configurado, uma chamada poderá devolver null em vez de um token.

O fato de a chamada não lançar exceção não significa que o resultado satisfaz o contrato da operação de negócio. O teste de sucesso exige, entre outras condições, que o token não seja nulo nem vazio.

```csharp
result.Token.Should().NotBeNullOrWhiteSpace();
```

Por isso, o professor passa a configurar explicitamente o retorno.

## 8. Valor padrão de um tipo em C#

Antes de ensinar Returns, o professor explica o conceito de valor default.

Cada tipo em C# possui um valor padrão, representável pela expressão default(T).

| Tipo | Valor padrão |
|---|---|
| int | 0 |
| long | 0 |
| decimal | 0m |
| double | 0d |
| bool | false |
| char | '\0' |
| string | null |
| User (classe) | null |
| int? | null |
| Guid | Guid.Empty |
| enum | Valor numérico zero convertido para o enum |

Exemplo válido:

```csharp
int number = default;
bool active = default;
string? name = default;
User? user = default;

Console.WriteLine(number); // 0
Console.WriteLine(active); // False
Console.WriteLine(name is null); // True
Console.WriteLine(user is null); // True
```

### Correção importante: variável local não inicializada

A aula descreve uma variável inteira criada sem valor e afirma que seria possível imprimir zero diretamente. Isso depende de onde a variável foi declarada.

Uma variável local precisa estar definitivamente atribuída antes de ser lida:

```csharp
int number;
// Console.WriteLine(number); // Erro CS0165.
```

Já os campos de uma classe recebem seus valores padrão automaticamente, caso não exista outra inicialização:

```csharp
public class Example
{
    public int Number;
    public bool Active;
    public string? Name;
}
```

```csharp
var example = new Example();

Console.WriteLine(example.Number); // 0
Console.WriteLine(example.Active); // False
Console.WriteLine(example.Name is null); // True
```

A expressão int number = default; também resolve a atribuição de maneira explícita.

Essa distinção é importante para não confundir o valor padrão do tipo com as regras de definite assignment do compilador.

### Correção importante: enum nem sempre começa pelo primeiro membro

O professor utiliza a primeira opção do enum como explicação de seu valor padrão. Isso ocorre quando o primeiro membro possui o valor numérico zero, como acontece frequentemente em enumerações sem valores explícitos.

A regra real é que default(E) corresponde a (E)0.

```csharp
public enum Status
{
    Pending = 1,
    Approved = 2
}
```

```csharp
Status status = default;

Console.WriteLine((int)status); // 0
Console.WriteLine(Enum.IsDefined(typeof(Status), status)); // False
```

Nesse exemplo, zero não corresponde a nenhum dos membros declarados.

Se zero for um estado válido, pode ser útil declará-lo explicitamente, por exemplo, Unknown = 0. Essa é uma decisão de domínio, não uma exigência geral.

## 9. O retorno padrão no Moq

No modo Loose, quando uma chamada não possui Setup correspondente, o Moq utiliza seu provedor de valores padrão.

Para os tipos simples abordados nesta aula, o resultado habitual é:

```csharp
var mock = new Mock<IAccessTokenGenerator>();

string? token = mock.Object.Generate(user);

// Com a configuração Loose padrão, token será null.
```

O exemplo pressupõe uma variável user já construída.

Entretanto, não se deve concluir que o Moq retorna sempre exatamente default(T) para qualquer tipo. Seus provedores podem oferecer valores especiais para certos tipos, como sequências vazias e tarefas concluídas, ou criar mocks recursivos quando configurados para isso.

| Contrato | Comportamento esperado no cenário Loose padrão |
|---|---|
| string Generate(User user) | null sem Setup correspondente |
| bool Exists(...) | false sem Setup correspondente |
| int Count(...) | 0 sem Setup correspondente |
| Task Commit() | Tarefa concluída em versões modernas da biblioteca |
| Task<bool> Exists(...) | Tarefa com resultado padrão false em versões modernas |

**Limite:** a versão instalada não foi informada na gravação. Os exemplos consideram o comportamento usual do Moq 4 com seu provedor padrão. Outras configurações podem produzir comportamentos diferentes.

Em MockBehavior.Strict, uma chamada não configurada provoca falha em vez de simplesmente utilizar o valor padrão.

## 10. Setup e Returns: configurando o comportamento

Setup indica qual método deve ser interceptado e quais argumentos devem corresponder à configuração.

Returns determina qual resultado será devolvido por uma chamada correspondente.

O professor começa pelo cenário hipotético em que Generate não recebe nenhum parâmetro.

```csharp
// Interface hipotética, somente para compreender o exemplo.
public interface IExampleTokenGenerator
{
    string Generate();
}
```

```csharp
var mock = new Mock<IExampleTokenGenerator>();

mock.Setup(generator => generator.Generate())
    .Returns("token-de-teste");
```

Uso:

```csharp
var generator = mock.Object;

string token = generator.Generate();

Console.WriteLine(token); // token-de-teste
```

A implementação real de geração não é necessária.

### O que significa a expressão lambda?

```csharp
generator => generator.Generate()
```

O parâmetro generator representa o contrato sendo configurado, neste exemplo, IExampleTokenGenerator.

Seu nome é livre. Poderia ser x, config ou tokenGenerator. O tipo é inferido a partir de Mock<T>.

A expressão informa ao Moq qual chamada deve ser reconhecida. Ela não executa a geração real do token naquele momento.

Tecnicamente, a sobrecarga de Setup utilizada recebe uma árvore de expressão (expression tree), permitindo à biblioteca analisar o membro e os argumentos selecionados.

### O que significa Returns?

```csharp
.Returns("token-de-teste")
```

Configura uma string fixa como resultado da chamada correspondente.

Returns não altera o código do método Generate na aplicação. A configuração pertence apenas ao objeto de teste criado pelo Moq.

## 11. Métodos com parâmetros: os três cenários apresentados

Ao retornar à assinatura real de Generate, o professor observa que o método exige um User. Por isso, o Setup precisa representar a chamada com seu argumento.

Há três situações conceituais:

| Cenário | Configuração | Estado na aula |
|---|---|---|
| Método sem parâmetros | Setup(x => x.Generate()) | Demonstrado temporariamente |
| Método com parâmetros, cujos valores não importam | Setup(x => x.Generate(It.IsAny<User>())) | Implementado |
| Método com parâmetros, cujos valores precisam ser distinguidos | Argumentos específicos ou predicados | Anunciado para testes de erro posteriores |

O professor implementa a segunda situação para o JWT e para o hashing.

A terceira situação fica para uma aula futura. Exemplos adicionais aparecem mais adiante neste resumo apenas para contextualização.

## 12. It.IsAny<T>(): correspondência de argumentos

A assinatura efetiva é:

```csharp
string Generate(User user);
```

O professor utiliza:

```csharp
mock.Setup(generator =>
        generator.Generate(It.IsAny<User>()))
    .Returns("token-de-teste");
```

It.IsAny<User>() é um argument matcher da biblioteca Moq. Ele informa que o Setup deve corresponder a chamadas com argumentos aceitos pelo tipo User, sem restringir a correspondência a uma entidade específica.

O teste não está construindo uma entidade com esse método.

```text
Generate(userA) --> "token-de-teste"
Generate(userB) --> "token-de-teste"
Generate(userC) --> "token-de-teste"
```

Independentemente dos dados de cada entidade, as chamadas que correspondem ao Setup recebem o mesmo retorno fixo.

### O significado de T

T é o parâmetro genérico que deve ser compatível com o tipo do argumento do método interceptado.

| Assinatura | Matcher correspondente |
|---|---|
| Generate(User user) | It.IsAny<User>() |
| Encrypt(string password) | It.IsAny<string>() |
| GetById(long id) | It.IsAny<long>() |
| Add(User user) | It.IsAny<User>() |

Os dois primeiros pertencem à aula; os demais são exemplos complementares.

**Atenção:** It.IsAny<T>() não é um gerador de dados aleatórios como Bogus. Também não valida por si só se uma entidade possui propriedades preenchidas. Para tipos de referência, a correspondência pode aceitar null. Se isso for relevante, utilizar um matcher mais restritivo.

## 13. Implementando JwtTokenGeneratorBuilder

O professor cria uma pasta dedicada aos tokens em CommonTestUtilities e um builder para IAccessTokenGenerator.

Reconstrução da implementação:

```csharp
using Moq;
// Importar os namespaces de IAccessTokenGenerator e User.

public class JwtTokenGeneratorBuilder
{
    public static IAccessTokenGenerator Build()
    {
        var mock = new Mock<IAccessTokenGenerator>();

        mock.Setup(tokenGenerator =>
                tokenGenerator.Generate(It.IsAny<User>()))
            .Returns("token-de-teste");

        return mock.Object;
    }
}
```

O professor copia um JWT de exemplo para utilizar como string fixa. O valor literal não aparece na transcrição. Por essa razão, o código acima utiliza um placeholder fictício, suficiente para demonstrar o retorno e a assertion atual de string não vazia.

Se o objetivo for apenas preservar visualmente três segmentos, outro exemplo fictício é:

```csharp
.Returns("header.payload.signature");
```

Essa string não deve ser apresentada como JWT válido. A presença de pontos não garante codificação Base64Url correta, estrutura dos claims, assinatura ou validade criptográfica.

### O que acontece durante o teste?

```text
JwtTokenGeneratorBuilder.Build()
     |
     +-- cria Mock<IAccessTokenGenerator>
     +-- configura Generate para qualquer User
     +-- define a resposta fixa
     +-- retorna mock.Object
            |
            v
     RegisterUserUseCase chama Generate(user)
            |
            v
     recebe a string configurada
```

O teste unitário do cadastro não precisa gerar um token assinado de verdade.

A verificação da assinatura, expiração, issuer, audience e claims depende de testes específicos do gerador e da autenticação, conforme os requisitos do sistema.

## 14. Implementando PasswordEncryptorBuilder

O professor cria uma pasta relacionada à criptografia e prepara o builder de IPasswordEncryptor.

O contrato Encrypt recebe uma string e devolve outra string.

```csharp
using Moq;
// Importar o namespace de IPasswordEncryptor.

public class PasswordEncryptorBuilder
{
    public static IPasswordEncryptor Build()
    {
        var mock = new Mock<IPasswordEncryptor>();

        mock.Setup(passwordEncryptor =>
                passwordEncryptor.Encrypt(It.IsAny<string>()))
            .Returns("hash-ficticio-para-teste");

        return mock.Object;
    }
}
```

O fluxo de registro poderá executar Encrypt com qualquer senha e receber o mesmo valor de teste.

```csharp
var encryptor = PasswordEncryptorBuilder.Build();

var first = encryptor.Encrypt("SenhaA");
var second = encryptor.Encrypt("SenhaB");

// Os dois resultados são iguais ao valor fixo configurado.
```

O objetivo não é testar BCrypt. É permitir que o RegisterUserUseCase receba o resultado controlado da dependência e prossiga com seu fluxo.

### Encrypt versus hashing

Embora a interface do projeto utilize os nomes IPasswordEncryptor e Encrypt, BCrypt é um algoritmo de hashing de senhas, e não uma criptografia reversível.

O valor devolvido pelo mock não é um hash BCrypt real. Não deve ser armazenado como senha válida em produção, nem utilizado como evidência de segurança criptográfica.

O professor não configura Verify da interface IPasswordEncryptor nesta aula, pois o cadastro utiliza somente Encrypt. A verificação de senha pertence a outros fluxos, como login.

Não confundir o método de negócio IPasswordEncryptor.Verify com o método Mock<T>.Verify da biblioteca Moq. O primeiro verifica uma senha; o segundo verifica interações registradas pelo mock.

## 15. Atualizando CreateUseCase

Ao final da aula, cinco dependências estão preparadas.

```csharp
private RegisterUserUseCase CreateUseCase()
{
    var mapper = MapperBuilder.Build();
    var passwordEncryptor = PasswordEncryptorBuilder.Build();
    var writeRepository = UserWriteOnlyRepositoryBuilder.Build();
    var tokenGenerator = JwtTokenGeneratorBuilder.Build();
    var unitOfWork = UnitOfWorkBuilder.Build();

    return new RegisterUserUseCase(
        mapper,
        passwordEncryptor,
        null, // Repositório de leitura ainda pendente.
        writeRepository,
        tokenGenerator,
        unitOfWork);
}
```

A ordem acima combina as posições identificadas nas aulas 174 e 175: mapper na primeira, passwordEncryptor na segunda, writeRepository na quarta, tokenGenerator na quinta e unitOfWork na sexta posição. O único argumento restante corresponde ao repositório de leitura.

| Posição | Dependência | Estado |
|---|---|---|
| 1 | IMapper | Real, preparado na aula 174 |
| 2 | IPasswordEncryptor | Mock com retorno fixo, aula 175 |
| 3 | IUserReadOnlyRepository | Pendente |
| 4 | IUserWriteOnlyRepository | Mock, aula 174 |
| 5 | IAccessTokenGenerator | Mock com retorno fixo, aula 175 |
| 6 | IUnitOfWork | Mock, aula 174 |

O método auxilia a preparação dos testes sem repetir a criação de cada dependência.

**Atenção:** a presença de null continua sendo um estado temporário. Não existe evidência nesta gravação de que Success() tenha sido executado e aprovado. A configuração do repositório de leitura é necessária para concluir a preparação do cenário.

## 16. Por que utilizar retornos fixos?

Quando se testa um caso de uso, o objetivo é controlar suas entradas e as respostas das dependências.

No cenário de cadastro, a geração de um token ou de um hash real introduziria comportamento adicional que não é necessário para a verificação pretendida nesta etapa.

Com retornos fixos:

- as respostas das dependências são previsíveis;
- o teste evita operações criptográficas desnecessárias;
- os resultados esperados ficam claros;
- falhas da lógica do caso de uso podem ser investigadas separadamente.

Isso não significa que todo teste deve ignorar os argumentos das dependências.

Um Setup que aceita qualquer User permite que o teste de sucesso receba um token mesmo se o use case enviar a entidade errada. Da mesma forma, um Setup que aceita qualquer string pode devolver o hash fictício mesmo quando a senha encaminhada ao serviço não é a esperada.

A escolha de matchers amplos deve ser coerente com o comportamento que o teste precisa comprovar.

| Verificação | O que ela comprova |
|---|---|
| Token não vazio | O caso de uso devolveu algum texto |
| Token igual ao retorno configurado | O valor esperado foi propagado na resposta |
| Verify de Generate com entidade apropriada | A dependência recebeu uma chamada correspondente |
| Teste do gerador real | Comportamento efetivo da emissão de JWT |
| Teste do BCrypt real | Comportamento efetivo de hashing e verificação |

## 17. Configurações mais específicas — complemento e antecipação

O professor anuncia que a customização de argumentos será explorada em testes de erro posteriores. Portanto, os exemplos desta seção não fazem parte do código implementado na gravação.

### Argumento específico

É possível configurar o mock para reconhecer um valor determinado:

```csharp
var mock = new Mock<IPasswordEncryptor>();

mock.Setup(encryptor => encryptor.Encrypt("senha-de-teste"))
    .Returns("hash-especifico");
```

Essa configuração corresponde à chamada com a string indicada. Uma chamada diferente, sem outro Setup correspondente, segue o comportamento padrão do mock.

### Predicado com It.Is<T>()

```csharp
var mock = new Mock<IAccessTokenGenerator>();

mock.Setup(generator => generator.Generate(
        It.Is<User>(user => user != null &&
                           user.UserIdentifier != Guid.Empty)))
    .Returns("token-de-teste");
```

It.Is<User>(...) permite impor uma condição ao argumento, em vez de aceitar qualquer User.

### Retorno calculado a partir do argumento

Também é possível utilizar uma função para produzir o retorno:

```csharp
var mock = new Mock<IPasswordEncryptor>();

mock.Setup(encryptor =>
        encryptor.Encrypt(It.IsAny<string>()))
    .Returns((string password) => $"hash-ficticio-{password.Length}");
```

O resultado varia de acordo com o argumento recebido. Continua sendo apenas uma simulação didática, e não uma função de hashing segura.

### Métodos assíncronos com resultado

O futuro mock do repositório de leitura poderá exigir um retorno Task<bool>. A configuração correspondente pode utilizar ReturnsAsync:

```csharp
var mock = new Mock<IUserReadOnlyRepository>();

mock.Setup(repository =>
        repository.ExistsUserWithEmail(It.IsAny<string>()))
    .ReturnsAsync(false);
```

Esse exemplo antecipa o tipo de configuração necessário, tomando como referência o contrato estudado na aula 159. Não representa o código concluído pelo professor nesta aula.

| Método de configuração | Aplicação |
|---|---|
| Returns(valor) | Retorno síncrono fixo |
| Returns(função) | Retorno calculado |
| ReturnsAsync(valor) | Retorno assíncrono com resultado |
| It.IsAny<T>() | Correspondência ampla de argumentos |
| It.Is<T>(predicado) | Correspondência condicionada |

### Verificação das chamadas

O Moq registra chamadas que podem ser verificadas posteriormente:

```csharp
mock.Verify(repository =>
        repository.ExistsUserWithEmail(It.IsAny<string>()),
    Times.Once());
```

A verificação deve ser feita após executar o cenário com mock.Object como dependência. O trecho acima utiliza o mock do repositório de leitura do exemplo anterior.

O builder que devolve somente Object não entrega diretamente o Mock<T> ao teste. É possível recuperar o mock associado com Mock.Get(objeto) quando a instância foi criada pelo Moq, ou modificar a estratégia de construção para conservar a referência do Mock<T>.

Essas possibilidades são complementos didáticos, não uma mudança feita na aula.

## 18. Revisão e exercícios

1. Explique por que o Moq pode gerar uma implementação de uma interface sem que a implementação real seja utilizada.
2. Por que virtual permite interceptar um método de classe concreta? Qual é a diferença entre public e virtual?
3. A escolha de mockar somente interfaces é uma limitação universal do Moq ou uma convenção de projeto?
4. Qual é o resultado de default(int), default(bool), default(string) e default(Guid)?
5. Uma variável local int sem atribuição pode ser impressa diretamente? Justifique.
6. O valor padrão de um enum é sempre o primeiro membro declarado? Demonstre um contraexemplo.
7. Explique por que um mock Loose não configurado pode permitir uma chamada e, mesmo assim, produzir um resultado inadequado.
8. Diferencie Setup, Returns e Object.
9. Escreva um Setup para um gerador que devolva a mesma string para qualquer User.
10. Explique por que It.IsAny<string>() não gera uma string aleatória.
11. Qual é a diferença entre simular Encrypt e testar o algoritmo BCrypt?
12. Como configurar um mock para aceitar apenas uma entrada específica?
13. Qual dependência ainda está pendente em CreateUseCase ao final da aula?
14. Um teste que verifica Token.NotBeNullOrWhiteSpace comprova que o JWT é válido? Justifique.

## 19. Resumo e mapa mental

```text
Moq
  |
  +-- Mock<T>
  |     +-- T = contrato da dependência
  |     +-- Object = instância utilizada no teste
  |
  +-- Interfaces (convenção adotada no CashFlow)
  +-- Classes (possível quando há membros interceptáveis)
  |
  +-- Loose: comportamento padrão para chamadas sem Setup
  |
  +-- Setup: seleciona a chamada
  |     +-- sem parâmetros
  |     +-- It.IsAny<T>(): argumento amplo
  |     +-- It.Is<T>(): argumento condicionado (complemento)
  |
  +-- Returns: configura a resposta
  |
  +-- Builders da aula
        +-- JwtTokenGeneratorBuilder
        |     +-- Generate(It.IsAny<User>())
        |     +-- retorna token fictício
        |
        +-- PasswordEncryptorBuilder
              +-- Encrypt(It.IsAny<string>())
              +-- retorna hash fictício

RegisterUserUseCase
  +-- cinco dependências preparadas
  +-- repositório de leitura pendente
  +-- teste completo de sucesso ainda não demonstrado
```

A principal evolução em relação à aula 174 é o controle do comportamento dos mocks quando os métodos precisam fornecer valores ao caso de uso. Setup descreve a chamada, It.IsAny<T>() especifica uma correspondência ampla para o argumento e Returns configura o resultado.

Na próxima aula, o professor pretende concluir o mock do repositório de leitura e executar o cenário de sucesso do cadastro.

## Referências e continuidade

- [Aula 174 — MapperBuilder e primeiros mocks](174_Testes_Unitarios_UseCases_MapperBuilder_Moq_Mock_Object_UnitOfWork_WriteOnlyRepository.md)
- [Aula 37 — Modificador protected](37_Modificador_protected.md)
- [Aula 38 — Override, virtual e base](38_Override_virtual_e_base.md)
- [Aula 40 — Modificador sealed](40_Modificador_sealed.md)
- [Aula 158 — BCrypt e hashing](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 159 — E-mail duplicado](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md)
- [Aula 164 — Geração JWT](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (leitura complementar)
- [Microsoft Learn — Valores padrão dos tipos C#](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/builtin-types/default-values) (leitura complementar)
- [Microsoft Learn — Erro CS0165](https://learn.microsoft.com/pt-br/dotnet/csharp/language-reference/compiler-messages/cs0165) (leitura complementar)
