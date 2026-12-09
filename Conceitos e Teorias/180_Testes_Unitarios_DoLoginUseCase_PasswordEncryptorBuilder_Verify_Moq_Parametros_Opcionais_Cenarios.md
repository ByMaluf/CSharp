# Aula 180 — Conclusão dos testes de login: PasswordEncryptorBuilder, Verify, mocks seletivos e parâmetros opcionais

> **Objetivo:** concluir os três cenários de teste do DoLoginUseCase, transformar PasswordEncryptorBuilder em um builder de instância configurável, associar corretamente os dados gerados pelo Bogus e verificar as duas condições que provocam InvalidLoginException.
>
> **Pré-requisitos:** [Aula 179 — Testes de login, UserBuilder e return this](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md), [Aula 178 — Setup seletivo e parâmetros opcionais](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md), [Aula 177 — Exceções assíncronas](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md), [Aula 175 — Moq, Returns e It.IsAny](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md) e [Aula 166 — Implementação do login](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md).
>
> **Fonte:** transcrição de aproximadamente 17min46s até o início da última fala, 518 linhas na fonte indexada, conferida diretamente no TXT enviado. O professor refatora o builder de senha, configura Verify com correspondência seletiva de argumentos, corrige referências ao antigo Build estático, identifica e resolve a divergência entre os e-mails gerados, implementa os cenários de sucesso e de erro e relata que os três testes ficaram verdes.
>
> **Fidelidade:** os códigos são reconstruídos conforme a narração e os materiais anteriores. A grafia PasswordEncryptorBuilder é mantida como convenção da documentação; o professor corrige uma grafia do nome da classe durante a aula, mas a transcrição não permite identificar literalmente todos os identificadores alterados. Os nomes dos testes, a chave ResourceErrorMessages.EMAIL_OR_PASSWORD_INVALID, os namespaces, a ordem do construtor e a forma completa das assertions de erro seguem reconstruções coerentes com a aula 166 e a sequência de testes. O hash e os dados de exemplo são fictícios. As alternativas de teste determinístico e de verificação de interações são complementos, não implementações realizadas na gravação. Os resultados dos testes são os relatados pelo professor; nenhum fragmento foi compilado ou executado independentemente.

## 1. Retomando as pendências da aula 179

Na aula anterior, foram preparados os testes do DoLoginUseCase e os utilitários responsáveis por gerar os dados de login e devolver uma entidade de usuário por meio de um mock.

Ainda faltavam três ajustes importantes:

| Pendência | Consequência |
|---|---|
| Configurar Verify no mock de IPasswordEncryptor | Sem configuração, o resultado booleano usual é false |
| Associar o e-mail do request ao da entidade | Um argumento diferente não corresponde ao Setup de GetUserByEmail |
| Adaptar CreateUseCase e os demais testes | As dependências precisam refletir as condições específicas de cada cenário |

O professor começa pelo caminho feliz, depois prepara os dois caminhos que devem lançar InvalidLoginException.

O objetivo não é alterar a regra de negócio do login, mas controlar as respostas de suas dependências durante os testes.

## 2. Relembrando o fluxo de autenticação

O caso de uso estudado na aula 166 possui duas condições de rejeição.

Reconstrução conceitual:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestLoginJson request)
{
    var user = await _userReadOnlyRepository
        .GetUserByEmail(request.Email);

    if (user is null)
        throw new InvalidLoginException();

    var passwordMatch = _passwordEncryptor.Verify(
        request.Password,
        user.Password);

    if (!passwordMatch)
        throw new InvalidLoginException();

    return new ResponseRegisteredUserJson
    {
        Name = user.Name,
        Token = _tokenGenerator.Generate(user)
    };
}
```

A primeira condição verifica se a conta foi localizada. A segunda verifica se a senha recebida corresponde ao hash associado à conta.

```text
GetUserByEmail
    |
    +-- null -> InvalidLoginException
    |
    +-- User
         |
         v
        Verify
         |
         +-- false -> InvalidLoginException
         |
         +-- true -> nome e token
```

O teste de cada caminho deve preparar as condições necessárias para alcançar a decisão correspondente.

## 3. Encrypt e Verify possuem responsabilidades diferentes

O contrato do serviço de senha possui duas operações:

```csharp
public interface IPasswordEncryptor
{
    string Encrypt(string password);

    bool Verify(string password, string passwordHash);
}
```

| Método | Responsabilidade no projeto |
|---|---|
| Encrypt | Produzir uma representação hash da senha |
| Verify | Verificar se uma senha corresponde ao hash informado |

Durante o cadastro, o serviço gera o hash. Durante o login, verifica a senha candidata contra o hash armazenado.

O mock da aula 175 estava configurado apenas para Encrypt. Isso era suficiente para o cadastro, mas não para o caminho feliz de login.

Configurar um membro da interface não configura automaticamente os outros membros.

**Precisão terminológica:** o nome Encrypt é mantido porque pertence ao contrato do curso. BCrypt é uma função de hashing de senhas, e não um mecanismo de criptografia reversível. O processo real de verificação não precisa descriptografar um hash.

## 4. Por que Verify retorna false sem configuração?

Na versão inicial de PasswordEncryptorBuilder, apenas Encrypt recebia Setup.

Quando o caso de uso chama Verify, o Moq não encontra uma configuração correspondente.

Na configuração Loose padrão utilizada no curso, o provedor de valores padrão fornece false para um retorno bool.

```csharp
var mock = new Mock<IPasswordEncryptor>();

var result = mock.Object.Verify(
    "senha-de-teste",
    "hash-ficticio");

// false no comportamento Loose padrão.
```

Isso impede o caminho feliz porque:

```csharp
if (!passwordMatch)
    throw new InvalidLoginException();
```

Mas o mesmo comportamento é útil quando se deseja testar uma senha incorreta.

Portanto, não seria adequado configurar indiscriminadamente Verify para devolver true em todos os testes.

A estratégia escolhida é tornar a configuração de Verify opcional e mantê-la separada do comportamento básico de Encrypt.

Em MockBehavior.Strict, chamadas sem Setup correspondente podem provocar uma exceção da biblioteca, em vez de retornar false. A explicação desta aula pressupõe o comportamento Loose utilizado pelo professor.

## 5. Refatorando PasswordEncryptorBuilder: de estático para instância

Anteriormente, o builder criava um mock local em um método estático:

```csharp
public class PasswordEncryptorBuilder
{
    public static IPasswordEncryptor Build()
    {
        var mock = new Mock<IPasswordEncryptor>();

        mock.Setup(encryptor =>
                encryptor.Encrypt(It.IsAny<string>()))
            .Returns("hash-ficticio");

        return mock.Object;
    }
}
```

Essa era a forma utilizada para os testes de cadastro.

Agora, o professor adota a estratégia já apresentada para UserReadOnlyRepositoryBuilder: manter o mock em um campo de instância.

```csharp
private readonly Mock<IPasswordEncryptor> _mock;
```

O construtor inicializa esse campo:

```csharp
public PasswordEncryptorBuilder()
{
    _mock = new Mock<IPasswordEncryptor>();
}
```

Assim, diferentes métodos do builder podem configurar o mesmo mock antes de Build retornar a interface.

| Aspecto | Versão anterior | Nova versão |
|---|---|---|
| Criação | Build estático | new PasswordEncryptorBuilder() |
| Mock | Variável local | Campo privado readonly |
| Configuração | Concentrada em Build | Construtor e métodos de configuração |
| Obtenção da dependência | Classe.Build() | Instância.Build() |

O campo readonly restringe a reatribuição da referência. Ele não impede que o objeto Mock<T> receba novas configurações.

Cada nova instância do builder cria seu próprio mock, favorecendo o isolamento dos testes.

## 6. Por que configurar Encrypt no construtor?

O professor considera que todos os objetos produzidos pelo PasswordEncryptorBuilder devem manter a configuração básica de Encrypt.

Por isso, o Setup é transferido para o construtor.

```csharp
public PasswordEncryptorBuilder()
{
    _mock = new Mock<IPasswordEncryptor>();

    _mock.Setup(encryptor =>
            encryptor.Encrypt(It.IsAny<string>()))
        .Returns("hash-ficticio");
}
```

O texto hash-ficticio representa a string fixa do curso, cujo conteúdo literal não está disponível na transcrição.

A partir desse momento, basta criar o builder para que Encrypt esteja configurado. Não é necessário executar um método adicional para habilitar esse comportamento.

A configuração de Verify, por outro lado, depende do cenário:

- No sucesso, deve permitir a autenticação.
- Na senha incorreta, deve preservar a rejeição.
- No usuário ausente, a regra de negócio deve interromper a execução antes de verificar a senha.

**Complemento:** esse comportamento padrão é uma escolha do utilitário de teste, não uma regra universal de mocks. Em outra suíte, poderia ser preferível configurar todas as respostas explicitamente em cada Arrange.

## 7. Os dois argumentos de Verify

O método Verify recebe duas strings.

```csharp
bool Verify(string password, string passwordHash);
```

A chamada no caso de uso é:

```csharp
_passwordEncryptor.Verify(
    request.Password,
    user.Password);
```

| Argumento | Origem | Significado |
|---|---|---|
| request.Password | DTO de login | Senha candidata, em texto puro |
| user.Password | Entidade recuperada | Hash associado ao usuário |

O professor quer que a senha candidata corresponda a um valor específico configurado no teste, mas decide não restringir o segundo argumento nesta etapa.

O objetivo é simular o resultado da verificação, e não calcular ou validar um hash real.

A entidade User é criada pelo UserBuilder e devolvida pelo mock do repositório. A entidade em si é um objeto real em memória; o que está simulado é a recuperação pelo repositório e o resultado das operações do serviço de senha.

Essa distinção evita interpretar todo objeto usado em um teste como um mock.

## 8. Combinando argumento específico e It.IsAny<string>()

O método auxiliar recebe uma senha e configura Verify:

```csharp
public PasswordEncryptorBuilder Verify(string password)
{
    _mock.Setup(encryptor =>
            encryptor.Verify(
                password,
                It.IsAny<string>()))
        .Returns(true);

    return this;
}
```

O professor combina duas formas de correspondência na mesma chamada:

- Primeiro argumento: valor específico recebido em password.
- Segundo argumento: qualquer string que corresponda a It.IsAny<string>().

Suponha que o builder seja configurado com senha-teste.

| Chamada ao mock | Retorno esperado |
|---|---|
| Verify("senha-teste", "hash-A") | true |
| Verify("senha-teste", "hash-B") | true |
| Verify("outra-senha", "hash-A") | false, sem outro Setup |

O comportamento da última linha pressupõe o mock Loose padrão.

O Setup exige que os critérios dos dois argumentos sejam satisfeitos. Como o segundo é amplo, a primeira string é a condição determinante neste cenário.

Isso é mais específico do que aceitar qualquer senha candidata:

```csharp
// Alternativa ampla, não escolhida na aula.
_mock.Setup(encryptor =>
        encryptor.Verify(
            It.IsAny<string>(),
            It.IsAny<string>()))
    .Returns(true);
```

A configuração ampla poderia ocultar um problema em que o caso de uso encaminhasse uma senha diferente daquela informada no request.

**Limite:** ignorar o segundo argumento também deixa uma lacuna. Esse teste, sozinho, não detectaria necessariamente o envio de um hash incorreto. O professor aceita esse escopo para ensinar o controle seletivo do mock.

## 9. Por que Returns(true), e não ReturnsAsync(true)?

Apesar de DoLoginUseCase.Execute ser assíncrono, o método Verify utilizado por ele é síncrono.

O retorno declarado é bool, não Task<bool>.

| Operação | Tipo de retorno | Configuração adequada |
|---|---|---|
| Encrypt | string | Returns("hash-ficticio") |
| Verify | bool | Returns(true) |
| GetUserByEmail | Task<User?> | ReturnsAsync(user) |
| ExistsUserWithEmail | Task<bool> | ReturnsAsync(true) |

A configuração depende do contrato da operação simulada, não do fato de o método que a chama utilizar async/await.

Em uma função async, é perfeitamente possível chamar operações síncronas e assíncronas.

O professor preserva Returns(true) porque esse é o tipo de retorno de Verify.

## 10. O papel de return this no builder de senha

Assim como na aula anterior, o método auxiliar retorna a própria instância.

```csharp
return this;
```

Isso permite:

```csharp
var passwordEncryptor = new PasswordEncryptorBuilder()
    .Verify(request.Password)
    .Build();
```

O encadeamento corresponde a três etapas:

```text
new PasswordEncryptorBuilder()
        |
        +-- cria o mock
        +-- configura Encrypt
        |
        v
.Verify(request.Password)
        |
        +-- configura Verify
        +-- retorna a mesma instância
        |
        v
.Build()
        |
        +-- retorna _mock.Object
```

Build retorna IPasswordEncryptor. Verify, no builder, retorna PasswordEncryptorBuilder.

Não confundir o método de configuração do builder com o método Verify da interface de negócio ou com Mock<T>.Verify, da própria biblioteca Moq.

| Método | Finalidade |
|---|---|
| PasswordEncryptorBuilder.Verify | Configurar o comportamento do mock e permitir encadeamento |
| IPasswordEncryptor.Verify | Representar a verificação da senha |
| Mock<T>.Verify | Verificar se uma interação ocorreu conforme uma expectativa |

São três operações diferentes, apesar do nome em comum.

## 11. Corrigindo os consumidores do antigo Build estático

A mudança de assinatura afeta os locais que já utilizavam o builder.

A forma anterior:

```csharp
var passwordEncryptor = PasswordEncryptorBuilder.Build();
```

precisa ser substituída por:

```csharp
var passwordEncryptor = new PasswordEncryptorBuilder().Build();
```

O professor encontra erros de compilação ao tentar iniciar o teste. Identifica duas referências adicionais que precisam ser adaptadas:

- UserBuilder, que utiliza Encrypt para preencher a senha fictícia da entidade.
- CreateUseCase do RegisterUserUseCaseTest, que utiliza Encrypt no teste de cadastro.

Na narração, também corrige a grafia do nome da classe do builder por meio da renomeação no Visual Studio. A IDE atualiza as referências relacionadas, conforme relatado.

A versão de cadastro não precisa chamar a configuração de Verify, pois a operação de registro utiliza Encrypt.

```csharp
// No helper de cadastro:
var passwordEncryptor = new PasswordEncryptorBuilder().Build();
```

A alteração preserva o retorno fixo de Encrypt, pois o Setup correspondente está no construtor.

**Aprofundamento:** essa situação demonstra o impacto de refatorar utilitários compartilhados. Mesmo sem modificar a aplicação de produção, é necessário manter compatíveis os consumidores do código de testes. Os erros de compilação permitem localizar parte desses impactos; executar a suíte após a alteração é importante para verificar regressões comportamentais.

## 12. Primeira tentativa de sucesso: por que o repositório retorna null?

O teste cria uma entidade User e um RequestLoginJson por meio de builders independentes.

```csharp
var user = UserBuilder.Build();
var request = RequestLoginJsonBuilder.Build();
```

Ambos utilizam Bogus, mas geram os e-mails separadamente.

Na primeira execução de debug, o professor observa que o e-mail produzido para a entidade é diferente daquele produzido para o request.

O mock de repositório foi configurado na aula 179 desta forma:

```csharp
_repository.Setup(repository =>
        repository.GetUserByEmail(user.Email))
    .ReturnsAsync(user);
```

Se o argumento recebido não for o endereço configurado, esse Setup não corresponde.

Exemplo fictício:

```text
Entidade: user.Email = conta@example.com
Request: request.Email = outra@example.com

Setup:
GetUserByEmail("conta@example.com") -> User

Consulta efetiva:
GetUserByEmail("outra@example.com") -> null
```

O professor confirma null durante a depuração. O caso de uso encontra a primeira condição de erro, antes de chegar à comparação de senha.

Isso demonstra um problema de preparação do teste, e não necessariamente um defeito na regra de negócio.

## 13. Corrigindo a relação entre request e entidade

A solução apresentada é simples:

```csharp
request.Email = user.Email;
```

A geração dos objetos continua sendo feita pelo Bogus, mas o teste estabelece explicitamente a relação necessária.

```csharp
var user = UserBuilder.Build();
var request = RequestLoginJsonBuilder.Build();

request.Email = user.Email;
```

Agora GetUserByEmail recebe o mesmo endereço que foi utilizado para configurar o mock.

O professor menciona que outras alternativas seriam possíveis, por exemplo, fornecer o e-mail como parâmetro do builder de request.

O ponto fundamental não é a técnica escolhida, e sim a coerência entre os dados de entrada e as respostas configuradas nas dependências.

### Testes aleatórios não devem depender de coincidências

Bogus é útil para gerar valores, mas não garante automaticamente os relacionamentos entre objetos independentes.

A condição que define o sucesso deve ser explícita:

```text
request.Email == user.Email
```

Assim, o teste não depende de dois geradores produzirem casualmente o mesmo endereço.

Esse conceito também será importante para o cenário inverso, no qual o usuário deve estar ausente.

## 14. Teste Success: a primeira aprovação

O professor adapta CreateUseCase para receber a entidade e a senha que deverá ser aceita pelo mock.

A chamada no teste torna-se:

```csharp
var useCase = CreateUseCase(user, request.Password);
```

Reconstrução do teste de sucesso:

```csharp
[Fact]
public async Task Success()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestLoginJsonBuilder.Build();
    request.Email = user.Email;

    var useCase = CreateUseCase(
        user, request.Password);

    // Act
    var result = await useCase.Execute(request);

    // Assert
    result.Should().NotBeNull();
    result.Name.Should().Be(user.Name);
    result.Token.Should().NotBeNullOrWhiteSpace();
}
```

Durante a nova execução, o professor observa:

1. O request consulta o e-mail da entidade.
2. GetUserByEmail devolve o usuário configurado.
3. A condição user is null não é satisfeita.
4. Verify recebe a senha configurada e devolve true.
5. A condição de senha inválida não é satisfeita.
6. O caso de uso retorna nome e token.
7. As três assertions são satisfeitas.

O teste Success é relatado como aprovado.

O nome esperado vem da entidade retornada pelo repositório, não de RequestLoginJson, que contém apenas e-mail e senha.

A assertion do token comprova que ele contém um texto não branco. Não verifica a estrutura, a assinatura ou a validade de um JWT real.

## 15. Cenário de erro: usuário não encontrado

Depois de concluir o caminho feliz, o professor reutiliza justamente a situação que provocou o problema anterior: gerar uma entidade e um request com e-mails diferentes.

Reconstrução:

```csharp
[Fact]
public async Task Error_User_Not_Found()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestLoginJsonBuilder.Build();

    // Neste cenário, não igualar request.Email a user.Email.
    var useCase = CreateUseCase(
        user, request.Password);

    // Act
    var act = async () => await useCase.Execute(request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<InvalidLoginException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.EMAIL_OR_PASSWORD_INVALID));
}
```

A forma da assertion sobre GetErrors segue o padrão das aulas anteriores. A chave do recurso é a reconstruída na aula 166 para a mensagem genérica de e-mail ou senha inválida; utilizar a chave real se ela diferir.

A configuração de Verify para aceitar request.Password não é relevante para a condição que se deseja exercitar: o caso de uso deve lançar a exceção antes de verificar a senha.

O professor mantém essa configuração ao reutilizar CreateUseCase.

Durante a execução relatada, os endereços gerados são diferentes. O repositório retorna null e o caso de uso lança InvalidLoginException. O teste é aprovado.

### Ressalva: diferença aleatória não é garantia lógica

A gravação presume que dois e-mails gerados independentemente serão diferentes. Embora isso ocorra na execução demonstrada, a aleatoriedade não garante essa condição em todas as execuções.

Para tornar o teste determinístico, pode-se estabelecer explicitamente a diferença.

Exemplo complementar, não implementado pelo professor:

```csharp
user.Email = "existente@example.com";
request.Email = "ausente@example.com";

var useCase = CreateUseCase(
    user, request.Password);
```

Outra possibilidade seria preparar o mock para não encontrar usuário algum, sem adicionar Setup de recuperação.

Essas alternativas evitam um teste intermitente causado por uma eventual coincidência entre os dados gerados.

## 16. Cenário de erro: senha não corresponde

Para exercitar a segunda condição do login, é necessário passar pela primeira.

Portanto, o professor volta a fazer:

```csharp
request.Email = user.Email;
```

O repositório precisa encontrar o usuário. Porém, Verify deve devolver false.

Se CreateUseCase sempre recebesse request.Password e configurasse Verify para aceitá-la, o teste não conseguiria representar o comportamento desejado.

A solução escolhida é tornar a senha de configuração opcional:

```csharp
private DoLoginUseCase CreateUseCase(
    User user,
    string? password = null)
```

Com isso:

```csharp
CreateUseCase(user, request.Password); // configurar aceitação
CreateUseCase(user);                   // não configurar aceitação
```

É importante entender que o parâmetro opcional pertence ao helper de teste. Ele não altera RequestLoginJson, nem torna a senha opcional no contrato de autenticação.

A ausência do argumento significa apenas que o teste não deseja habilitar o retorno true no mock.

## 17. Onde colocar a condição de configuração?

O professor apresenta duas estratégias.

### Estratégia 1: condição dentro de CreateUseCase

Seria possível verificar o argumento antes de configurar o builder.

Exemplo ilustrativo da alternativa discutida:

```csharp
var builder = new PasswordEncryptorBuilder();

if (password is not null)
{
    builder.Verify(password);
}

var passwordEncryptor = builder.Build();
```

### Estratégia 2: condição dentro do próprio PasswordEncryptorBuilder

A opção escolhida pelo professor é fazer com que o builder lide com a ausência de senha.

```csharp
public PasswordEncryptorBuilder Verify(string? password)
{
    if (string.IsNullOrWhiteSpace(password) == false)
    {
        _mock.Setup(encryptor =>
                encryptor.Verify(
                    password,
                    It.IsAny<string>()))
            .Returns(true);
    }

    return this;
}
```

Se o valor for null, vazio ou composto apenas de espaços em branco, não é adicionado um Setup.

Independentemente da condição, o método retorna a mesma instância. O encadeamento continua válido.

```csharp
var passwordEncryptor = new PasswordEncryptorBuilder()
    .Verify(password)
    .Build();
```

O helper de composição não precisa repetir a lógica condicional. O próprio método de configuração decide se deve alterar o mock.

### Uma nuance sobre estado

Pular o Setup não significa remover configurações anteriores do mesmo mock.

Nesta implementação, CreateUseCase cria um builder novo para cada chamada. Assim, a ausência de uma configuração resulta no comportamento padrão false.

Se a mesma instância já tivesse sido configurada com uma senha aceita, chamar Verify(null) apenas deixaria de adicionar outra configuração; não apagaria a existente.

Essa distinção importa caso o builder venha a ser reutilizado de outra maneira.

## 18. Entendendo string?, valor opcional e IsNullOrWhiteSpace

A versão final utiliza duas declarações:

```csharp
// Helper: admite null e permite omitir o argumento.
CreateUseCase(User user, string? password = null)

// Builder: admite null, mas recebe o argumento explicitamente.
Verify(string? password)
```

A anotação string? permite representar uma referência potencialmente nula na análise de nulabilidade do C#.

O valor padrão = null torna o parâmetro opcional para quem chama CreateUseCase.

IsNullOrWhiteSpace verifica o conteúdo da string.

| password | IsNullOrWhiteSpace | Adiciona Setup de Verify? |
|---|---|---|
| null | true | Não |
| "" | true | Não |
| "   " | true | Não |
| "senha-de-teste" | false | Sim |

O professor utiliza a comparação == false. A forma abaixo possui significado equivalente:

```csharp
if (!string.IsNullOrWhiteSpace(password))
{
    // Configurar o mock.
}
```

**Precisão:** a condição não verifica a política de segurança da senha. Ela é apenas um critério interno de configuração do utilitário de testes. A validação e a autenticação reais permanecem responsabilidade dos componentes apropriados.

Também não significa que Verify(null, hash) seja necessariamente uma operação válida no serviço real. O null discutido aqui pertence ao método auxiliar do builder.

## 19. PasswordEncryptorBuilder consolidado

Reconstrução da implementação final:

```csharp
using Moq;
// Importar o namespace de IPasswordEncryptor.

public class PasswordEncryptorBuilder
{
    private readonly Mock<IPasswordEncryptor> _mock;

    public PasswordEncryptorBuilder()
    {
        _mock = new Mock<IPasswordEncryptor>();

        _mock.Setup(encryptor =>
                encryptor.Encrypt(It.IsAny<string>()))
            .Returns("hash-ficticio");
    }

    public PasswordEncryptorBuilder Verify(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) == false)
        {
            _mock.Setup(encryptor =>
                    encryptor.Verify(
                        password,
                        It.IsAny<string>()))
                .Returns(true);
        }

        return this;
    }

    public IPasswordEncryptor Build()
    {
        return _mock.Object;
    }
}
```

A classe possui três responsabilidades internas:

- Construtor: criar o mock e configurar Encrypt.
- Verify: adicionar seletivamente a configuração de aceitação de senha.
- Build: devolver o objeto que implementa IPasswordEncryptor.

Essa estrutura reutiliza o estilo de builder com estado de instância introduzido na aula 176 e a interface fluente estudada na aula 179.

## 20. CreateUseCase consolidado para os testes de login

Reconstrução com a ordem de dependências adotada na aula 166:

```csharp
private DoLoginUseCase CreateUseCase(
    User user,
    string? password = null)
{
    var passwordEncryptor = new PasswordEncryptorBuilder()
        .Verify(password)
        .Build();

    var tokenGenerator = JwtTokenGeneratorBuilder.Build();

    var readRepository = new UserReadOnlyRepositoryBuilder()
        .GetUserByEmail(user)
        .Build();

    return new DoLoginUseCase(
        readRepository,
        passwordEncryptor,
        tokenGenerator);
}
```

A entidade sempre é utilizada para configurar a consulta de repositório nessa estratégia.

A senha é uma configuração adicional opcional.

| Cenário | Preparação do repositório | Preparação da senha |
|---|---|---|
| Success | Request consulta o e-mail da entidade | Verify aceita a senha do request |
| Usuário ausente | Request consulta e-mail diferente | Verify pode estar configurado, mas não deve ser alcançado |
| Senha incorreta | Request consulta o e-mail da entidade | Verify permanece sem Setup de aceitação |

O helper evita repetir a construção das dependências, enquanto os parâmetros permitem adaptar o cenário.

## 21. Teste de senha incorreta

Reconstrução do terceiro teste:

```csharp
[Fact]
public async Task Error_Password_Not_Match()
{
    // Arrange
    var user = UserBuilder.Build();
    var request = RequestLoginJsonBuilder.Build();

    request.Email = user.Email;

    // Omitir password: não configurar Verify para retornar true.
    var useCase = CreateUseCase(user);

    // Act
    var act = async () => await useCase.Execute(request);

    // Assert
    var result = await act.Should()
        .ThrowAsync<InvalidLoginException>();

    result.Where(ex =>
        ex.GetErrors().Count == 1 &&
        ex.GetErrors().Contains(
            ResourceErrorMessages.EMAIL_OR_PASSWORD_INVALID));
}
```

Durante a depuração, o professor confirma que GetUserByEmail devolve a entidade e que passwordMatch recebe false.

O código entra na segunda condição de erro e lança InvalidLoginException.

Na primeira execução desse cenário, o teste falha porque ainda havia uma referência incorreta a ErrorOnValidationException na assertion. O professor corrige a referência para InvalidLoginException e repete a execução.

Na nova depuração, observa que o builder recebe null, pula a configuração de Verify e retorna this. O teste fica verde.

**Precisão sobre a falha:** a rejeição de autenticação já estava ocorrendo como esperado. A falha observada estava na expectativa incorreta do próprio teste, não necessariamente na regra de negócio.

## 22. Por que os dois erros de login utilizam a mesma exceção?

Usuário ausente e senha incorreta possuem causas distintas internamente, mas a aplicação utiliza InvalidLoginException para ambos.

A mensagem esperada representa e-mail ou senha inválida.

Isso permite que o consumidor receba um erro genérico de autenticação sem que o contrato externo precise informar separadamente qual credencial está incorreta.

O contexto foi discutido nas aulas 166 e 167.

**Complemento:** uma mensagem genérica pode reduzir a exposição direta da existência de contas, mas não elimina sozinha a enumeração de usuários. Diferenças de tempo de resposta, outros endpoints ou comportamentos da aplicação também podem revelar informações. Esse aspecto não é avaliado pelos testes desta gravação.

Em particular, o fato de os dois testes verificarem o mesmo tipo de exceção e mensagem não significa que sejam redundantes: cada um precisa preparar condições que atinjam uma decisão diferente do caso de uso.

## 23. Resultado e cobertura dos três cenários

Ao final da gravação, o professor relata que os três testes de login estão verdes.

| Teste | Resultado do repositório | Resultado de Verify | Expectativa | Situação relatada |
|---|---|---|---|---|
| Success | User | true | Nome e token | Aprovado |
| Error_User_Not_Found | null | Não alcançado no fluxo | InvalidLoginException | Aprovado |
| Error_Password_Not_Match | User | false | InvalidLoginException | Aprovado |

Somados aos três cenários de cadastro das aulas 176–178, o curso passa a ter seis cenários principais de testes de use cases de usuários apresentados.

A refatoração do PasswordEncryptorBuilder também exigiu atualizar os consumidores do cadastro. A gravação não confirma uma nova execução dos três testes de cadastro depois dessa alteração; não confundir a correção das referências de compilação com a comprovação de ausência de regressão.

Também não é apresentado relatório de cobertura de linhas ou branches. O resultado verde confirma a satisfação das assertions executadas, não uma medição de cobertura total.

## 24. Complementos: fortalecendo os testes de login

Os exemplos desta seção são complementares. Não foram implementados pelo professor nesta aula.

### Tornar o cenário de usuário ausente determinístico

Como visto na seção 15, gerar dois endereços aleatórios não garante que sejam distintos. Utilize dois valores controlados ou um mock configurado explicitamente para devolver null.

O critério essencial é que o resultado do repositório seja null quando consultado pelo endereço do request.

### Configurar também o hash esperado

O Setup do curso ignora o segundo argumento de Verify:

```csharp
_mock.Setup(encryptor =>
        encryptor.Verify(password, It.IsAny<string>()))
    .Returns(true);
```

Quando a correção do encaminhamento do hash for uma exigência relevante do teste, a configuração pode restringir ambos os argumentos:

```csharp
mock.Setup(encryptor =>
        encryptor.Verify(
            request.Password,
            user.Password))
    .Returns(true);
```

O exemplo exige acesso ao mock e aos objetos envolvidos no Arrange. Não representa uma alteração efetuada no builder do curso.

Mesmo com essa configuração, não ocorre verificação criptográfica real. O objetivo é comprovar a correspondência dos argumentos utilizados pela unidade.

### Verificar interações para distinguir as duas causas de erro

Como as duas condições lançam a mesma exceção, assertions adicionais podem ajudar a comprovar o caminho exercitado.

Exemplo conceitual, supondo acesso aos mocks efetivamente injetados:

```csharp
// Usuário não encontrado:
Mock.Get(passwordEncryptor).Verify(
    encryptor => encryptor.Verify(
        It.IsAny<string>(),
        It.IsAny<string>()),
    Times.Never());
```

```csharp
// Senha incorreta com usuário existente:
Mock.Get(passwordEncryptor).Verify(
    encryptor => encryptor.Verify(
        request.Password,
        user.Password),
    Times.Once());
```

Em ambos os casos de erro, também poderia ser verificado que o gerador de tokens não foi chamado:

```csharp
Mock.Get(tokenGenerator).Verify(
    generator => generator.Generate(It.IsAny<User>()),
    Times.Never());
```

Esses trechos pressupõem que o teste conserve referências às dependências reais utilizadas na construção de DoLoginUseCase. O CreateUseCase mostrado na aula devolve somente o caso de uso; para adicionar tais verificações, seria necessário adaptar a preparação.

A intenção não é verificar cada detalhe interno indiscriminadamente, mas reforçar comportamentos relevantes, como não emitir token após autenticação rejeitada.

### Retorno explícito de false

O curso aproveita o comportamento padrão do Moq quando não há Setup para Verify.

Outra opção seria configurar explicitamente a rejeição:

```csharp
mock.Setup(encryptor =>
        encryptor.Verify(
            request.Password,
            user.Password))
    .Returns(false);
```

Isso torna a intenção do cenário explícita. Ambas as estratégias dependem do escopo e da configuração do mock.

## 25. Revisão e exercícios

1. Por que configurar Encrypt não configura Verify automaticamente?
2. Qual a diferença entre os dois argumentos recebidos por IPasswordEncryptor.Verify?
3. Por que Verify utiliza Returns(true), enquanto GetUserByEmail utiliza ReturnsAsync(user)?
4. Como combinar um argumento específico e It.IsAny<string>() no mesmo Setup?
5. Qual risco de utilizar It.IsAny<string>() para os dois argumentos da verificação?
6. Por que PasswordEncryptorBuilder deixou de utilizar Build estático?
7. Qual configuração passou a ser realizada no construtor do builder?
8. Como return this permite encadear Verify e Build?
9. Quais consumidores da versão estática precisaram ser atualizados?
10. Por que o primeiro teste de sucesso recebeu null do repositório?
11. Como request.Email = user.Email resolve esse problema?
12. Por que o teste de usuário ausente não deve depender de dois e-mails aleatórios serem diferentes?
13. Qual a diferença entre o parâmetro opcional do helper e a senha enviada na requisição?
14. O que ocorre quando o método de configuração Verify recebe null?
15. Por que pular Setup não equivale a apagar uma configuração existente?
16. Qual condição diferencia o teste de usuário ausente do teste de senha incorreta?
17. Por que a primeira execução do teste de senha incorreta falhou?
18. Os três testes verdes comprovam que BCrypt e JWT funcionam corretamente? Justifique.
19. Como verificar que o token não foi gerado em um cenário de autenticação inválida?

## 26. Resumo e mapa mental

```text
Conclusão dos testes de login
  |
  +-- PasswordEncryptorBuilder (instância)
  |     +-- readonly Mock<IPasswordEncryptor>
  |     +-- construtor configura Encrypt
  |     +-- Verify(string? password)
  |     |     +-- senha presente -> Setup
  |     |     |     +-- primeiro argumento específico
  |     |     |     +-- segundo argumento It.IsAny<string>()
  |     |     |     +-- Returns(true)
  |     |     +-- senha ausente -> não configura
  |     |     +-- return this
  |     +-- Build() -> mock.Object
  |
  +-- CreateUseCase(User user, string? password = null)
  |     +-- repositório configurado por user.Email
  |     +-- serviço de senha configurável
  |     +-- gerador de token simulado
  |
  +-- Success
  |     +-- request.Email = user.Email
  |     +-- Verify retorna true
  |     +-- nome e token
  |
  +-- Usuário não encontrado
  |     +-- e-mails diferentes
  |     +-- GetUserByEmail retorna null
  |     +-- InvalidLoginException
  |
  +-- Senha incorreta
        +-- e-mails iguais
        +-- password opcional omitido
        +-- Verify retorna false
        +-- InvalidLoginException
```

A aula conclui o trabalho iniciado na aula 179. A principal evolução consiste em tornar o mock do serviço de senha configurável de acordo com o cenário, mantendo um comportamento básico para Encrypt e permitindo habilitar seletivamente o retorno true de Verify.

O professor também demonstra que a geração aleatória de objetos não substitui o controle das condições necessárias ao teste. Ao relacionar explicitamente os e-mails, torna possível alcançar a decisão pretendida.

Os três cenários de login são relatados como aprovados. Os testes verificam a orquestração do DoLoginUseCase com dependências simuladas, sem comprovar a execução real do banco, do BCrypt ou da geração criptográfica do JWT.

## Referências e continuidade

- [Aula 158 — BCrypt e hashing](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md)
- [Aula 166 — Implementação do login](166_Login_BCrypt_Verify_GetUserByEmail_InvalidLoginException_HTTP401.md)
- [Aula 167 — Consulta de usuário para login](167_Login_Repositorio_AsNoTracking_FirstOrDefaultAsync_Equals_Testes_Validacao_Benchmark.md)
- [Aula 175 — Mocks, Setup e Returns](175_Testes_Unitarios_Moq_Setup_Returns_It_IsAny_Default_Virtual_TokenGenerator_PasswordEncryptor.md)
- [Aula 177 — Testes de exceção assíncrona](177_Testes_Unitarios_RegisterUserUseCase_Error_Name_Empty_Func_Task_ThrowAsync_ExceptionAssertions_Where.md)
- [Aula 178 — Argumentos específicos e parâmetros opcionais](178_Testes_Unitarios_Email_Duplicado_Moq_Setup_Argumento_Especifico_ReturnsAsync_Parametros_Opcionais.md)
- [Aula 179 — UserBuilder e Fluent Interface](179_Testes_Unitarios_DoLoginUseCase_GetUserByEmail_UserBuilder_Bogus_Return_This_Fluent_Interface.md)
- [Moq — Quickstart](https://github.com/devlooped/moq/wiki/Quickstart) (leitura complementar)
- [FluentAssertions — Exceptions](https://fluentassertions.com/exceptions/) (leitura complementar)
- [Microsoft Learn — Argumentos nomeados e opcionais](https://learn.microsoft.com/pt-br/dotnet/csharp/programming-guide/classes-and-structs/named-and-optional-arguments) (leitura complementar)
