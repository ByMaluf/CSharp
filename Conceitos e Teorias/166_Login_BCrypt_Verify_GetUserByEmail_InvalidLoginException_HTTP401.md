# Aula 166 — Login de usuários: BCrypt.Verify, GetUserByEmail e InvalidLoginException

> **Objetivo:** compreender a autenticação por e-mail e senha, verificar credenciais armazenadas com BCrypt e emitir JWT somente após autenticação bem-sucedida.
>
> **Pré-requisitos:** [Aula 158 — BCrypt e proteção de senhas](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md), [Aula 165 — Configuração do JWT](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md).
>
> **Fonte:** transcrição de 16min10s, 593 linhas, lida integralmente no TXT fornecido. O professor apresenta LoginController, RequestLoginJson, o caso de uso de login, modifica o contrato de leitura de usuários, implementa Verify na abstração e no BCrypt, apresenta InvalidLoginException e retorna nome e token após verificar as credenciais.
>
> **Fidelidade:** GetUserByEmail, Verify, InvalidLoginException, Generate e os tipos de request são identificáveis na narração. A grafia DoLoginUseCase, IDoLoginUseCase, ResponseRegisteredUserJson, a chave do recurso, os namespaces e as assinaturas completas são reconstruções conforme o padrão anterior. A implementação concreta de GetUserByEmail fica expressamente para a próxima aula, assim como os testes e a discussão de um validador de login. Os exemplos não foram compilados. Correções sobre HTTP, hashing e segurança foram separadas e fundamentadas na RFC 9110, documentação BCrypt.Net e OWASP.

## 1. Cadastro versus login

No cadastro, o sistema cria uma conta, atribui um identificador e papel inicial, deriva um hash da senha, persiste a entidade e emite um JWT. No login, a conta já existe: o objetivo é verificar se o solicitante apresenta credenciais correspondentes à conta cadastrada.

| Aspecto | Cadastro | Login |
|---|---|---|
| Entrada | Nome, e-mail e senha | E-mail e senha |
| Consulta | Verificar duplicidade | Buscar conta por e-mail |
| Senha | Gerar hash para armazenar | Verificar contra hash existente |
| Persistência | Inserir usuário e confirmar alterações | Não há inserção de usuário neste fluxo |
| Resposta de sucesso | 201 e DTO com nome e token | 200 e DTO com nome e token |

A autenticação não é autorização. Mesmo que a senha esteja correta, o usuário ainda não ganha automaticamente acesso a todos os recursos da aplicação.

## 2. RequestLoginJson e LoginController

O professor cria um controller específico para operações de login. O único endpoint apresentado é POST, que recebe e-mail e senha e delega o processamento ao caso de uso.

```csharp
public class RequestLoginJson
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
```

Os inicializadores são ilustrativos. O cliente não envia o hash persistido nem o identificador interno da conta.

Exemplo reconstruído do controller:

```csharp
[ApiController]
[Route("api/[controller]")]
public class LoginController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(
        typeof(ResponseRegisteredUserJson),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ResponseErrorJson),
        StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromServices] IDoLoginUseCase useCase,
        [FromBody] RequestLoginJson request)
    {
        var response = await useCase.Execute(request);
        return Ok(response);
    }
}
```

A rota api/login e as assinaturas são exemplos coerentes, não uma leitura literal da tela. O DTO de erro segue o padrão das aulas anteriores.

FromServices permite resolver a dependência pelo contêiner. FromBody seleciona o corpo da requisição para o model binding. ProducesResponseType documenta resultados esperados para ferramentas como Swagger, mas não executa autenticação nem garante que os únicos resultados possíveis sejam 200 e 401.

Uma requisição malformada pode produzir 400, e uma falha inesperada de infraestrutura pode produzir 500. O professor destaca os dois resultados de negócio esperados.

## 3. Por que POST para login?

O professor escolhe POST para receber os dados de login no corpo da requisição e alerta contra colocar e-mail e senha na rota.

Exemplo fictício:

```http
POST /api/login HTTP/1.1
Host: api.example.com
Content-Type: application/json

{"email":"pessoa@example.com","password":"SENHA-FICTICIA"}
```

POST é apropriado porque a solicitação envia dados para processamento e pretende obter uma credencial de acesso. Não é necessário que uma operação POST crie uma nova entidade no banco.

### Correções técnicas

O professor afirma que GET e DELETE não aceitam corpo e que apenas POST permite enviar dados no body. A RFC 9110 distingue a estrutura das mensagens da semântica dos métodos: conteúdo em GET e DELETE não possui semântica geral definida e pode ser rejeitado por implementações. PUT e PATCH, por exemplo, também podem receber corpo.

A escolha de POST permanece adequada para login.

Enviar informações no body não as criptografa. HTTPS/TLS é necessário para proteger dados em trânsito. URLs podem ser registradas em históricos, proxies e logs, e por isso não são apropriadas para transmitir senhas. Corpos e cabeçalhos também podem ser registrados se a aplicação estiver configurada inadequadamente.

Não existe uma regra universal de que dados sensíveis nunca possam aparecer em cabeçalhos. O cabeçalho Authorization é precisamente o local convencional para apresentar credenciais Bearer em chamadas posteriores. A regra é utilizar o mecanismo adequado e impedir a exposição indevida da credencial.

## 4. Contrato e dependências do caso de uso

O professor apresenta o caso de uso de login e lembra que precisa registrá-lo na DI da Application.

Reconstrução:

```csharp
public interface IDoLoginUseCase
{
    Task<ResponseRegisteredUserJson> Execute(
        RequestLoginJson request);
}
```

O caso de uso depende de três abstrações:

| Abstração | Responsabilidade |
|---|---|
| IUserReadOnlyRepository | Localizar a conta |
| IPasswordEncryptor | Verificar a senha contra o hash |
| IAccessTokenGenerator | Gerar token após autenticação |

Ao contrário do cadastro, não precisa do AutoMapper para criar uma entidade User, nem do repositório de escrita e da unidade de trabalho para inserir uma nova conta neste fluxo.

Registro ilustrativo:

```csharp
services.AddScoped<IDoLoginUseCase, DoLoginUseCase>();
```

A grafia exata do contrato e o ciclo de vida não são integralmente narrados; o exemplo segue o padrão Scoped do curso.

## 5. Por que não consultar pelo e-mail e senha?

O professor começa com um exemplo que depois descarta:

```csharp
Task<User?> GetUserByEmailAndPassword(
    string email, string password);
```

A intenção inicial seria consultar uma conta que correspondesse aos dois argumentos. Mas Password na entidade persistida não contém a senha original: contém o hash produzido por BCrypt.

Também não funciona simplesmente gerar um novo hash da senha do login e comparar a string resultante com o hash persistido.

```csharp
// Exemplo rejeitado pelo professor:
var passwordHash = _passwordEncryptor.Encrypt(request.Password);

// Não utilizar essa estratégia com BCrypt e salt novo:
var user = await repository.GetUserByEmailAndPassword(
    request.Email, passwordHash);
```

O professor mostra duas contas registradas com a mesma senha na base de estudo. Os hashes armazenados são diferentes. Os valores pessoais e as credenciais da demonstração não são reproduzidos aqui.

### Explicação: salt

BCrypt utiliza um salt, normalmente gerado aleatoriamente em cada operação de HashPassword. O salt modifica a derivação e é incorporado à representação armazenada junto aos parâmetros e resultado.

```text
Cadastro A: senha + salt A + custo -> hash A
Cadastro B: senha + salt B + custo -> hash B

Mesma senha, salts distintos -> hashes normalmente distintos
```

O salt não é uma chave secreta. Sua finalidade inclui evitar que hashes de senhas iguais sejam facilmente correlacionados e dificultar o aproveitamento de resultados pré-calculados entre contas.

A mesma senha, o mesmo salt e parâmetros compatíveis produzem o mesmo resultado. A diferença observada na aula não acontece porque BCrypt é inerentemente não determinístico, mas porque novas derivações normalmente usam novos salts.

### Correção sobre criptografia

O professor chama o processo de criptografia sem possibilidade de descriptografia. O termo técnico é hashing de senha. Nem todo mecanismo criptográfico produz a mesma saída para a mesma mensagem: esquemas de criptografia podem utilizar nonce ou IV.

Uma estratégia determinística de comparação poderia funcionar tecnicamente em outro contexto, mas isso não a torna recomendável para armazenamento de senhas. Não substituir BCrypt por criptografia reversível ou hash rápido sem salt para facilitar a consulta ao banco.

## 6. BCrypt.Verify: como verificar sem recuperar a senha?

A biblioteca BCrypt.Net-Next disponibiliza Verify, que recebe o texto original apresentado na autenticação e o hash completo armazenado.

```csharp
bool passwordMatch = BC.Verify(password, passwordHash);
```

Internamente, o mecanismo utiliza os parâmetros e salt contidos no hash persistido para verificar se a senha fornecida corresponde à credencial.

Não é uma operação de descriptografia. A senha original não é recuperada do hash.

Exemplo didático, não executado nesta aula:

```csharp
using BC = global::BCrypt.Net.BCrypt;

string password = "ExemploDidatico1!";

string hashA = BC.HashPassword(password);
string hashB = BC.HashPassword(password);

bool validA = BC.Verify(password, hashA);
bool validB = BC.Verify(password, hashB);
bool invalid = BC.Verify("OutraSenha1!", hashA);

// Esperado: validA = true, validB = true, invalid = false.
// hashA e hashB normalmente serão diferentes.
```

Não utilizar esses textos como credenciais reais.

Verify retorna um booleano para entradas e hashes válidos em seu formato. Um hash corrompido ou incompatível pode provocar exceção dependendo da biblioteca e versão. Não assumir que toda falha de infraestrutura ou de formato equivale simplesmente a uma senha errada.

## 7. Evolução de IPasswordEncryptor

O professor acrescenta a operação Verify à interface existente:

```csharp
public interface IPasswordEncryptor
{
    string Encrypt(string password);

    bool Verify(string password, string passwordHash);
}
```

Encrypt continua sendo utilizado no cadastro. Verify é utilizado no login.

Na infraestrutura, a classe BCrypt passa a implementar os dois membros.

```csharp
using BC = global::BCrypt.Net.BCrypt;

public class BCrypt : IPasswordEncryptor
{
    public string Encrypt(string password)
        => BC.HashPassword(password);

    public bool Verify(string password, string passwordHash)
        => BC.Verify(password, passwordHash);
}
```

O alias BC, introduzido na aula 158, resolve a colisão entre o nome da classe do projeto e o tipo da biblioteca. Os namespaces e o modificador de acesso precisam acompanhar os arquivos reais, inclusive a reorganização de pastas na aula 164.

A sintaxe => define um membro com corpo de expressão. Para Verify, equivale a:

```csharp
public bool Verify(string password, string passwordHash)
{
    return BC.Verify(password, passwordHash);
}
```

Ao ampliar a interface, é necessário adaptar suas implementações concretas e eventuais doubles de testes. A regra de negócio continua sem depender diretamente de BCrypt.Net-Next.

## 8. Alterar o contrato de leitura

O professor remove a senha do método de consulta. O banco deve devolver a conta pelo e-mail, e o serviço de segurança verifica a senha separadamente.

```csharp
public interface IUserReadOnlyRepository
{
    Task<bool> ExistsUserWithEmail(string email);

    Task<User?> GetUserByEmail(string email);
}
```

ExistsUserWithEmail permanece para o cadastro. GetUserByEmail é uma operação nova.

### Nullable reference type

User? indica que a operação pode produzir null. Task<User?> é uma tarefa cujo resultado pode ser uma entidade ou uma referência nula; não significa que a própria tarefa seja necessariamente nula.

A ausência de uma conta é um resultado esperado da consulta, e o caso de uso deve tratá-lo antes de acessar user.Password.

**Importante:** o professor termina a aula sem implementar GetUserByEmail em UserRepository. O código do projeto ainda precisa dessa implementação para satisfazer o contrato. Não considerar a consulta concreta nem o login em execução como concluídos nesta etapa.

## 9. InvalidLoginException e mensagem genérica

O professor prepara uma exceção personalizada que representa credenciais inválidas. A mensagem é fixa quanto ao seu significado e está nos recursos de localização para os idiomas do projeto:

```text
E-mail e/ou senha inválidos.
```

A grafia exata do recurso não é confirmada. Exemplo reconstruído conforme o padrão CashFlowException utilizado anteriormente:

```csharp
using System.Net;

public class InvalidLoginException : CashFlowException
{
    public override HttpStatusCode StatusCode
        => HttpStatusCode.Unauthorized;

    public override List<string> GetErrors()
        => new()
        {
            ResourceErrorMessages.EMAIL_OR_PASSWORD_INVALID
        };
}
```

A assinatura dos membros deve corresponder à classe base real do projeto; o exemplo pressupõe StatusCode do tipo HttpStatusCode e GetErrors retornando List<string>. Se o contrato existente usar outro tipo, manter sua assinatura.

A exceção é lançada nos dois cenários:

- E-mail sem conta correspondente.
- Conta encontrada, mas senha não correspondente.

O filtro de exceções existente deve transformar a exceção em uma resposta HTTP 401, conforme a estratégia do curso.

### Por que não informar qual campo está errado?

Distinguir externamente e-mail inexistente e senha incorreta facilita a identificação de contas cadastradas. Utilizar o mesmo status e uma mensagem genérica reduz essa exposição.

**Complemento:** a OWASP também alerta para diferenças perceptíveis no comportamento. A implementação do curso retorna antes de Verify se a conta não existir; essa diferença de processamento pode gerar um canal de temporização. Para sistemas sensíveis, avaliar verificação com hash fictício de custo equivalente no caminho de conta inexistente, limitação de tentativas, monitoramento e respostas consistentes. Não inserir uma espera fixa como se ela garantisse eliminar esse risco.

HTTP 401 indica ausência de credenciais válidas; HTTP 403 representa recusa de acesso, frequentemente após autenticação. A RFC 9110 também exige que respostas 401 tragam um desafio WWW-Authenticate aplicável. O curso documenta a exceção e o status, mas não demonstra esse cabeçalho. A configuração deve ser revisada conforme o mecanismo de autenticação adotado.

## 10. is null e retorno antecipado

O professor obtém o usuário e utiliza o padrão is null:

```csharp
var user = await _userReadOnlyRepository
    .GetUserByEmail(request.Email);

if (user is null)
    throw new InvalidLoginException();
```

Essa guarda encerra o fluxo quando a conta não é encontrada. Depois dela, a análise de nulabilidade pode reconhecer que user não é nulo.

Para tipos de referência comuns, user == null e user is null produzem o mesmo resultado quando não há operadores personalizados relevantes. is null é um padrão de teste de nulidade e não invoca um operador == sobrecarregado.

Em seguida, a senha é verificada:

```csharp
var passwordMatch = _passwordEncryptor.Verify(
    request.Password, user.Password);

if (!passwordMatch)
    throw new InvalidLoginException();
```

O operador ! antes de passwordMatch representa negação booleana. Não confundir com o operador null-forgiving utilizado após uma expressão na aula 165.

Só depois das duas verificações o código retorna o nome e o token.

## 11. Implementação consolidada do caso de uso

Reconstrução do fluxo apresentado, mantendo GetUserByEmail como contrato ainda pendente de implementação na infraestrutura.

```csharp
public class DoLoginUseCase : IDoLoginUseCase
{
    private readonly IUserReadOnlyRepository _userReadOnlyRepository;
    private readonly IPasswordEncryptor _passwordEncryptor;
    private readonly IAccessTokenGenerator _tokenGenerator;

    public DoLoginUseCase(
        IUserReadOnlyRepository userReadOnlyRepository,
        IPasswordEncryptor passwordEncryptor,
        IAccessTokenGenerator tokenGenerator)
    {
        _userReadOnlyRepository = userReadOnlyRepository;
        _passwordEncryptor = passwordEncryptor;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<ResponseRegisteredUserJson> Execute(
        RequestLoginJson request)
    {
        var user = await _userReadOnlyRepository
            .GetUserByEmail(request.Email);

        if (user is null)
            throw new InvalidLoginException();

        var passwordMatch = _passwordEncryptor.Verify(
            request.Password, user.Password);

        if (!passwordMatch)
            throw new InvalidLoginException();

        return new ResponseRegisteredUserJson
        {
            Name = user.Name,
            Token = _tokenGenerator.Generate(user)
        };
    }
}
```

O identificador do usuário já foi criado no cadastro. Não gerar outro GUID em cada login: a identidade persistida precisa continuar associada à mesma conta.

A geração de token é reutilizada sem alterações na biblioteca ou nas configurações da aula 165. Não se envia o hash ao cliente.

```text
POST /api/login
    -> DoLoginUseCase.Execute
    -> GetUserByEmail
       -> null: InvalidLoginException (401)
       -> encontrou: Verify(senha, hash)
          -> false: InvalidLoginException (401)
          -> true: Generate(user)
             -> 200 com Name e Token
```

Não há chamada a Add ou Commit nesta implementação. Em aplicações reais, podem existir operações adicionais, como atualização de último login, rehash de senha ou auditoria; nenhuma é implementada nesta aula.

## 12. Validação do request e segurança — complementos

O professor anuncia para a próxima aula uma discussão sobre a necessidade de validar RequestLoginJson. Não cria LoginValidator nem apresenta suas regras nesta gravação.

É útil distinguir validação estrutural de uma solicitação e autenticação:

- Verificar se os campos têm valores aceitáveis evita processamento de entradas inválidas.
- Verificar credenciais determina se a conta pode ser autenticada.
- Uma política de complexidade para criação de novas senhas não deve ser automaticamente reaplicada no login, pois contas antigas podem utilizar políticas diferentes.

Para além da aula, sistemas reais devem proteger a comunicação com HTTPS, limitar tentativas de login, proteger logs e aplicar estratégias apropriadas de autenticação multifator e gerenciamento de credenciais. Não transformar erros de banco ou falhas na geração do token em falsos sucessos ou em credenciais inválidas indiscriminadamente.

A geração de JWT após autenticação não configura a validação de JWT nas chamadas posteriores. Essa responsabilidade ainda precisa ser implementada.

## 13. Exercícios e testes sugeridos

Os testes a seguir são propostas de estudo, não resultados de execução do professor.

| Cenário | Resultado esperado |
|---|---|
| Usuário não encontrado | InvalidLoginException |
| Usuário encontrado, Verify falso | Mesma InvalidLoginException |
| Usuário encontrado, Verify verdadeiro | Resposta com nome e token |
| Falha de consulta ao banco | Falha de infraestrutura tratada apropriadamente |
| Falha de emissão do JWT | Nenhuma resposta normal de sucesso |

Em testes de unidade do caso de uso, utilizar doubles de IUserReadOnlyRepository, IPasswordEncryptor e IAccessTokenGenerator. Confirmar que a geração do token não é chamada nos caminhos de credenciais inválidas. Testar BCrypt separadamente com hashes gerados para senhas fictícias. Testes de integração deverão verificar a consulta real e os resultados HTTP após completar a infraestrutura.

Perguntas de revisão:

1. Por que buscar a conta por e-mail e não pelo hash de uma senha recém-processada?
2. Como salt permite hashes distintos para senhas iguais?
3. Qual é a diferença entre Encrypt e Verify no contrato do curso?
4. Por que GetUserByEmail retorna Task<User?>?
5. Por que a exceção tem a mesma mensagem nos dois caminhos de falha?
6. Qual a diferença entre is null, == null e a negação !passwordMatch?
7. Por que POST é apropriado sem que uma nova entidade seja inserida?
8. Qual a diferença entre emitir um JWT e aceitar uma requisição autenticada?

**Respostas orientadoras:** a busca localiza a credencial persistida; Verify usa os parâmetros do hash armazenado; um novo salt normalmente produz outra derivação; null representa ausência de conta; mensagens genéricas reduzem enumeração; POST processa a solicitação com corpo; a geração de tokens não substitui a validação dos tokens recebidos.

## 14. Estado ao final da aula

| Etapa | Estado |
|---|---|
| LoginController e RequestLoginJson | Apresentados |
| Contrato do caso de uso e DI | Apresentados, com lembrete de registro |
| Verify na abstração e na implementação BCrypt | Implementado |
| GetUserByEmail na interface | Definido |
| InvalidLoginException e mensagens localizadas | Apresentados |
| Fluxo Execute com emissão de JWT | Implementado |
| GetUserByEmail em UserRepository | Pendente |
| Testes de login no Swagger | Pendentes |
| Discussão de validador do request | Pendente |
| Autenticação e autorização de endpoints protegidos | Não demonstradas |

### Referências verificadas para os complementos

- [BCrypt.Net — documentação da biblioteca e Verify](https://github.com/BcryptNet/bcrypt.net).
- [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110.html), seções 9.3.1, 9.3.3, 9.3.5 e 15.5.2.
- [OWASP Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html).

**Conclusão:** a autenticação por senha não exige recuperar a senha original. O caso de uso encontra a conta, verifica o texto recebido contra o hash armazenado por BCrypt, rejeita credenciais inválidas com uma exceção uniforme e gera JWT somente no caminho de sucesso. A implementação do repositório, os testes e a discussão sobre validação do request serão concluídos na próxima aula.
