# Aula 159 — Validação de e-mail duplicado: AnyAsync, repositório de leitura e ValidationFailure

> **Objetivo:** implementar uma consulta de existência de usuário por e-mail, compreender validações que dependem do banco e agregar falhas de diferentes origens ao resultado do FluentValidation.
>
> **Pré-requisito:** [Aula 158 — Segurança de senhas com BCrypt](158_Seguranca_Senhas_BCrypt_Hashing_IPasswordEncryptor_AutoMapper_Ignore_Using_Alias_DI.md).
>
> **Fonte:** transcrição de 8min25s fornecida pelo aluno. O professor apresenta IUserReadOnlyRepository e UserRepository, adiciona DbSet<User> ao contexto, implementa a consulta AnyAsync, injeta o repositório no caso de uso e acrescenta uma ValidationFailure ao resultado da validação.
>
> **Fidelidade:** o nome ExistsUserWithEmail, os campos privados, os namespaces, os inicializadores e a chave EMAIL_ALREADY_REGISTERED do recurso são reconstruções coerentes, pois não são lidos literalmente na narração. A estratégia de consultar o repositório mesmo quando outras regras falham, utilizar string.Empty como nome da propriedade e devolver HTTP 400 corresponde à aula. As observações sobre migrations, índices únicos, concorrência, normalização e enumeração de contas são complementos, não implementações do professor. Nenhuma gravação do usuário, teste HTTP ou teste automatizado é demonstrado.

## 1. Por que verificar e-mail duplicado?

Nas aulas 156–158, o cadastro passou a validar nome, e-mail e senha, mapear os dados para User e gerar um hash da senha. Agora é necessário verificar uma regra que não depende somente do conteúdo do request: a disponibilidade do e-mail.

Uma string pode representar um endereço com formato aceitável e ainda assim não poder ser utilizada no cadastro.

| Regra | Informação necessária |
|---|---|
| E-mail obrigatório | Valor recebido |
| Formato de e-mail | Valor recebido |
| Política de senha | Valor recebido |
| E-mail ainda não cadastrado | Estado persistido no banco |

Exemplo fictício: se pessoa@example.com já pertence a uma conta, outro cadastro com o mesmo endereço deve ser rejeitado segundo a regra do projeto.

Essa verificação é diferente de confirmar se a caixa postal existe ou se o solicitante é seu titular. A aula trata apenas da existência de um registro com aquele e-mail na base de dados.

## 2. Contrato de leitura de usuários

O professor cria uma interface dentro de Domain, seguindo o padrão de repositórios de despesas utilizado anteriormente.

```csharp
namespace CashFlow.Domain.Repositories.User;

public interface IUserReadOnlyRepository
{
    Task<bool> ExistsUserWithEmail(string email);
}
```

O namespace e o nome exato do método são ilustrativos; a assinatura lógica é confirmada pela narração.

O retorno Task<bool> representa uma operação que pode ser aguardada assincronamente e produz um resultado booleano:

- true: existe ao menos um usuário correspondente;
- false: não existe usuário correspondente.

A interface não define SQL, provider, tabela nem estratégia de consulta. Define apenas a capacidade necessária à regra de negócio.

O princípio ISP (Interface Segregation Principle) é relevante: o consumidor que precisa consultar usuários não precisa depender de operações de escrita que não utiliza. Não significa que cada método deva obrigatoriamente ter sua própria interface.

## 3. Adicionar DbSet<User> ao contexto

O professor abre CashFlowDbContext e duplica a declaração do DbSet de despesas, substituindo o tipo e o nome:

```csharp
public DbSet<Expense> Expenses { get; set; } = default!;
public DbSet<User> Users { get; set; } = default!;
```

A sintaxe dos inicializadores é reconstruída. A adição de DbSet<User> Users é o ponto demonstrado.

DbSet<T> representa um conjunto de entidades que pode ser utilizado para construir consultas e realizar operações de persistência com o EF Core.

Na aula 154, User já foi descoberto pelo modelo através da propriedade de navegação Expense.User. Portanto, adicionar DbSet<User> não é condição para que User seja descoberto como entidade persistida neste projeto: é uma maneira explícita de expor o conjunto ao repositório.

### Atenção ao esquema existente — complemento

Por convenção, o EF Core pode utilizar o nome da propriedade DbSet como nome da tabela. Sem DbSet explícito, pode utilizar o nome da classe. Assim, acrescentar Users quando a migration inicial mapeava User pode alterar o nome esperado da tabela.

Antes de executar a aplicação, conferir o modelo, a migration inicial e eventuais alterações pendentes. Se for preciso manter o nome anterior, configurar o mapeamento explicitamente, por exemplo:

```csharp
modelBuilder.Entity<User>().ToTable("User");
```

O nome User acima é um exemplo baseado na aula 154; deve corresponder ao nome real da tabela. Alternativamente, gerar e revisar uma migration para a mudança desejada. A automação de MigrateAsync da aula 155 aplica migrations existentes, mas não gera novas.

A aula 159 não demonstra uma nova migration nem uma consulta executada para confirmar se houve mudança de nome.

## 4. Implementar UserRepository e AnyAsync

O professor apresenta UserRepository em Infrastructure, implementando o contrato de leitura e utilizando CashFlowDbContext.

Reconstrução:

```csharp
using CashFlow.Domain.Repositories.User;
using Microsoft.EntityFrameworkCore;
// Importar os namespaces efetivos do contexto e da entidade.

internal class UserRepository : IUserReadOnlyRepository
{
    private readonly CashFlowDbContext _dbContext;

    public UserRepository(CashFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> ExistsUserWithEmail(string email)
    {
        return await _dbContext.Users
            .AnyAsync(user => user.Email == email);
    }
}
```

O método AnyAsync verifica se existe pelo menos um elemento que satisfaz o predicado informado.

A expressão lambda:

```csharp
user => user.Email == email
```

seleciona a condição a ser avaliada. user é um parâmetro da expressão que representa a entidade consultada; email é o argumento recebido pelo método.

No EF Core, a expressão compõe uma consulta traduzida pelo provider relacional. Conceitualmente, a operação pode resultar em SQL equivalente a:

```sql
SELECT EXISTS (
    SELECT 1
    FROM Users
    WHERE Email = @email
);
```

Esse SQL é ilustrativo, não foi capturado do projeto. Os nomes físicos, a sintaxe e a tradução dependem do provider e do mapeamento. O parâmetro representa o valor consultado.

### Por que AnyAsync em vez de carregar o usuário?

| Operação | Resultado | Quando utilizar |
|---|---|---|
| AnyAsync(predicate) | bool | Verificar existência |
| CountAsync(predicate) | Quantidade | Contar registros |
| FirstOrDefaultAsync(predicate) | Entidade ou null | Obter os dados de um registro |
| ToListAsync() | Coleção | Materializar registros necessários |

Se a regra só precisa saber se existe uma conta, não há necessidade de carregar seu nome, senha armazenada ou outras propriedades.

AnyAsync retorna um escalar booleano e não materializa uma entidade User para essa verificação; portanto não há necessidade de acrescentar AsNoTracking apenas para evitar rastreamento de entidades nessa consulta específica.

## 5. Async, await e Task<bool>

O professor utiliza operações assíncronas, como nas consultas de despesas.

```csharp
public async Task<bool> ExistsUserWithEmail(string email)
{
    return await _dbContext.Users.AnyAsync(
        user => user.Email == email);
}
```

A palavra async permite utilizar await no corpo do método. Ao aguardar a operação de I/O do banco, o fluxo pode ser suspenso sem bloquear uma thread durante toda a espera, conforme o provider e o ambiente.

Isso não torna a consulta SQL automaticamente mais rápida. O benefício está principalmente na utilização dos recursos da aplicação enquanto aguarda I/O.

**Complemento:** quando o método apenas encaminha uma Task, pode retornar diretamente a tarefa:

```csharp
public Task<bool> ExistsUserWithEmail(string email)
    => _dbContext.Users.AnyAsync(user => user.Email == email);
```

A versão com async/await é a ensinada. A alternativa evita uma máquina de estados assíncrona desnecessária neste caso simples. Ambas precisam preservar o comportamento esperado de erros e descarte de recursos.

Em código de produção, considerar propagar CancellationToken até AnyAsync. A aula não introduz esse parâmetro.

## 6. Injeção de dependência

O professor lembra que a implementação deve ser registrada na extensão de DI de Infrastructure. Seguindo o padrão anterior, a reconstrução é:

```csharp
services.AddScoped<IUserReadOnlyRepository, UserRepository>();
```

Isso associa o contrato à implementação. Quando o contêiner construir RegisterUserUseCase, ele poderá resolver o serviço de leitura e suas dependências, incluindo o contexto registrado.

O professor acrescenta uma dependência ao construtor do caso de uso:

```csharp
private readonly IMapper _mapper;
private readonly IPasswordEncryptor _passwordEncryptor;
private readonly IUserReadOnlyRepository _userReadOnlyRepository;

public RegisterUserUseCase(
    IMapper mapper,
    IPasswordEncryptor passwordEncryptor,
    IUserReadOnlyRepository userReadOnlyRepository)
{
    _mapper = mapper;
    _passwordEncryptor = passwordEncryptor;
    _userReadOnlyRepository = userReadOnlyRepository;
}
```

Os dois primeiros serviços foram estudados anteriormente. O terceiro fornece acesso à verificação do e-mail sem introduzir uma dependência direta do EF Core no caso de uso.

## 7. ValidationResult e ValidationFailure

O método Validate existente chama RegisterUserValidator:

```csharp
var result = new RegisterUserValidator().Validate(request);
```

ValidationResult representa o resultado produzido pelo FluentValidation.

| Membro | Finalidade |
|---|---|
| IsValid | Indicar se não há falhas no resultado |
| Errors | Coleção de objetos ValidationFailure |
| ValidationFailure.PropertyName | Identificar a propriedade associada à falha |
| ValidationFailure.ErrorMessage | Conter a mensagem da falha |

O professor aproveita a coleção existente para incorporar uma regra que depende de consulta ao banco. Não cria uma segunda exceção, nem substitui as falhas já encontradas.

A classe ValidationFailure pertence ao namespace:

```csharp
using FluentValidation.Results;
```

O construtor utilizado recebe o nome da propriedade e a mensagem:

```csharp
new ValidationFailure(
    string.Empty,
    ResourceErrorMessages.EMAIL_ALREADY_REGISTERED)
```

O primeiro argumento é vazio porque a aplicação, no fluxo apresentado, extrai apenas as mensagens de erro, e não o nome das propriedades.

A chave do recurso acima é uma reconstrução. A mensagem preparada pelo professor informa que o e-mail já está sendo utilizado.

Uma opção complementar seria associar a falha explicitamente ao campo:

```csharp
new ValidationFailure(
    nameof(request.Email),
    ResourceErrorMessages.EMAIL_ALREADY_REGISTERED)
```

nameof produz o nome do membro como string, neste caso Email. Isso pode ser útil quando a API retorna erros agrupados por propriedade para que a interface destaque o campo inválido. Não é a opção demonstrada na aula.

## 8. Tornar Validate assíncrono e agregar erros

A consulta retorna Task<bool>. Para aguardar o resultado, o professor altera o método auxiliar de validação: ele passa a ser async Task e sua chamada passa a ser aguardada com await.

Implementação consolidada reconstruída:

```csharp
using FluentValidation.Results;

private async Task Validate(RequestRegisterUserJson request)
{
    var result = new RegisterUserValidator().Validate(request);

    var emailExists = await _userReadOnlyRepository
        .ExistsUserWithEmail(request.Email);

    if (emailExists)
    {
        result.Errors.Add(new ValidationFailure(
            string.Empty,
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
    }

    if (!result.IsValid)
    {
        var errorMessages = result.Errors
            .Select(error => error.ErrorMessage)
            .ToList();

        throw new ErrorOnValidationException(errorMessages);
    }
}
```

As classes de recursos e exceções são as utilizadas no padrão anterior do curso. Ajustar a grafia aos arquivos efetivos.

O método Execute também precisa aguardar a validação:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestRegisterUserJson request)
{
    await Validate(request);

    var user = _mapper.Map<User>(request);

    user.Password = _passwordEncryptor.Encrypt(request.Password);

    // Persistência e token ainda não implementados nesta etapa.

    return new ResponseRegisteredUserJson
    {
        Name = user.Name
    };
}
```

O fragmento reaproveita as aulas 156–158. A consulta é executada antes do mapeamento e da derivação do hash. Se a validação lançar a exceção, o restante do caso de uso não será executado.

A exceção continua sendo tratada pelo mecanismo de tratamento de erros desenvolvido anteriormente. O professor define HTTP 400 para falhas de validação, inclusive e-mail já cadastrado.

## 9. Por que IsValid muda ao adicionar uma falha?

O ponto central da técnica é que ValidationResult mantém uma coleção mutável de falhas. IsValid é calculado a partir da ausência de erros nessa coleção, não um booleano imutável fixado no momento de Validate.

Exemplo isolado:

```csharp
using FluentValidation.Results;

var result = new ValidationResult();

Console.WriteLine(result.IsValid); // True

result.Errors.Add(
    new ValidationFailure("Email", "E-mail já cadastrado."));

Console.WriteLine(result.IsValid); // False
```

Esse exemplo é complementar, não um teste executado na gravação.

O fluxo do curso consulta sempre o repositório após validar o objeto. Com isso, pode agregar a falha de duplicidade a falhas de outros campos.

| Falhas iniciais | E-mail existente? | Resultado final |
|---|---|---|
| Nenhuma | Não | Válido |
| Nenhuma | Sim | Uma falha de duplicidade |
| Nome inválido | Não | Falha de nome |
| Senha inválida | Sim | Falhas de senha e duplicidade |

Exemplo de resposta conceitual para o último cenário, sem afirmar a grafia exata do JSON:

```json
{
    "errors": [
        "Senha inválida.",
        "E-mail já cadastrado."
    ]
}
```

O status seria 400 segundo a estratégia demonstrada. O professor não realiza uma requisição para verificar esse resultado nesta aula.

### Fluxo geral

```text
RegisterUserUseCase.Execute
          |
          v
await Validate(request)
          |
          +--> RegisterUserValidator.Validate(request)
          |            |
          |            v
          |       ValidationResult
          |
          +--> await IUserReadOnlyRepository.ExistsUserWithEmail
                       |
                       v
                 EF Core AnyAsync
                       |
                 Se true: Errors.Add(...)
                       |
                       v
                 result.IsValid?
                 /             \
              false             true
                |                 |
         Exceção de          Mapeamento,
         validação (400)     hash e etapas futuras
```

## 10. Alternativas de validação — complemento

O professor prefere reunir todos os erros, mesmo se o request já falhou em outras regras. Isso permite ao consumidor corrigir vários problemas em uma única interação.

Entretanto, consultar o banco para um e-mail vazio, nulo ou claramente inválido pode ser desnecessário. Uma estratégia alternativa é executar a consulta apenas quando o próprio campo de e-mail passou nas regras de preenchimento e formato, sem exigir que os outros campos estejam válidos.

Por exemplo, quando os validadores preservam corretamente o nome da propriedade:

```csharp
var result = new RegisterUserValidator().Validate(request);

bool emailIsValid = !result.Errors.Any(
    error => error.PropertyName == nameof(request.Email));

if (emailIsValid)
{
    bool emailExists = await _userReadOnlyRepository
        .ExistsUserWithEmail(request.Email);

    if (emailExists)
    {
        result.Errors.Add(new ValidationFailure(
            nameof(request.Email),
            ResourceErrorMessages.EMAIL_ALREADY_REGISTERED));
    }
}
```

O exemplo pressupõe as regras de e-mail da aula 156 e não modifica o código efetivamente ensinado. Verificar os nomes de propriedade se houver customização do validador.

Outra alternativa do FluentValidation é uma regra MustAsync ou CustomAsync, com a dependência adequada. Se houver regras assíncronas dentro do próprio validador, utilizar ValidateAsync para executá-lo. Na aula, o validador de objeto continua síncrono: a consulta assíncrona ocorre separadamente no caso de uso.

Separar regras de formato das consultas ao repositório é uma escolha arquitetural, não uma obrigação universal. A versão que será acompanhada nas próximas aulas é a do professor.

## 11. Unicidade real: condições de corrida e índice único

**Complemento fundamental, não implementado na gravação.**

AnyAsync responde se um registro existe no momento da consulta. Não reserva o endereço para o cadastro que está sendo processado.

Imagine duas requisições simultâneas:

| Etapa | Requisição A | Requisição B |
|---|---|---|
| Consulta | Não encontrou o e-mail | Não encontrou o e-mail |
| Validação | Aprovada | Aprovada |
| Tentativa de inserção | Mesmo e-mail | Mesmo e-mail |

Sem uma restrição de unicidade no banco, as duas inserções podem ser bem-sucedidas. Esse é um exemplo de condição de corrida entre verificação e uso (check-then-act).

Para proteger a integridade, o modelo deve ter uma restrição apropriada, por exemplo:

```csharp
modelBuilder.Entity<User>()
    .HasIndex(user => user.Email)
    .IsUnique();
```

A configuração só passa a proteger o banco depois de ser aplicada ao esquema real. Em MySQL, o tipo e comprimento da coluna e os limites do índice precisam ser compatíveis. O exemplo não é uma migration pronta; conferir se existem duplicatas anteriores, revisar o mapeamento, gerar e aplicar uma migration adequada.

O banco rejeita uma inserção ou atualização que viole a unicidade. Na camada de persistência, tratar especificamente essa violação, distinguindo-a de falhas de conexão e de outros erros de banco.

A consulta antecipada ainda pode ser útil para mensagens amigáveis, mas a restrição do banco constitui a garantia de integridade sob concorrência.

### HTTP 400 ou 409?

O professor agrega a duplicidade às falhas de validação e utiliza 400. Em outras APIs, 409 Conflict pode ser uma escolha coerente quando a criação conflita com o estado atual do recurso. A escolha precisa ser documentada e consistente com os contratos e filtros da aplicação.

Não é necessário alterar o padrão do CashFlow nesta etapa.

## 12. Comparação de e-mails e privacidade

**Complemento técnico.**

A expressão user.Email == email não implica necessariamente comparação sensível a maiúsculas e minúsculas no banco. Quando traduzida para SQL, a semântica depende da configuração de collation e do provider.

Definir uma política consistente de comparação e armazenamento de e-mails, aplicá-la em cadastro, login, alteração de e-mail e recuperação de conta. Considerar normalizar o domínio e definir cuidadosamente a política para a parte local, sem remover indiscriminadamente pontos, sinais ou sufixos específicos de provedores.

Se uma representação normalizada for adotada como identidade de comparação, a restrição única deve utilizar a mesma representação ou semântica de equivalência.

**Segurança:** informar explicitamente que um e-mail está cadastrado pode revelar a existência de contas (enumeração de usuários). A decisão depende do risco e dos requisitos do produto. Em aplicações sensíveis, avaliar respostas externas genéricas, consistência de comportamento e limitação de tentativas, preservando diagnósticos internos sem expor informações desnecessárias.

A aula escolhe uma mensagem explícita de duplicidade. Os cuidados acima são orientações adicionais, não modificações realizadas.

## 13. Exercícios de fixação e aplicação em outros projetos

O padrão aprendido vale para qualquer regra que exige consultar dados persistidos: nome de usuário disponível, código de produto único, matrícula escolar ou identificador de um recurso.

Proponha testes de unidade substituindo IUserReadOnlyRepository por uma implementação de teste que retorna true ou false. Não é necessário conectar ao MySQL para verificar a agregação de falhas no caso de uso. Testes de integração com o banco real ou equivalente devem verificar o mapeamento, a comparação de e-mails e a restrição de unicidade.

Casos sugeridos (não executados na aula):

| Cenário | Resultado esperado |
|---|---|
| Request válido, e-mail disponível | Validação aprovada |
| Request válido, e-mail existente | Falha de duplicidade |
| Nome inválido, e-mail existente | Duas falhas, conforme o fluxo do curso |
| Senha inválida, e-mail disponível | Falha de senha |
| Falha de conexão durante consulta | Erro de infraestrutura, não falso resultado de disponibilidade |
| Inserções concorrentes com e-mail equivalente | Banco com restrição única aceita no máximo um registro |

Perguntas de revisão:

1. Qual a diferença entre validar formato e validar disponibilidade?
2. Por que AnyAsync é mais adequado que FirstOrDefaultAsync para verificar existência?
3. Qual é a responsabilidade de IUserReadOnlyRepository?
4. Por que o método Validate passou a retornar Task?
5. O que acontece com IsValid quando uma ValidationFailure é adicionada?
6. Por que passar string.Empty como nome da propriedade funciona no fluxo atual?
7. Por que uma consulta prévia não garante unicidade sob concorrência?
8. O que deve ser conferido ao adicionar DbSet<User> a um modelo já migrado?

Respostas orientadoras: formato é uma regra sobre o valor, disponibilidade depende do estado do banco; AnyAsync retorna somente a existência; o contrato abstrai consultas; Task permite aguardar a operação; IsValid reflete a presença de falhas; a exceção atual utiliza apenas mensagens; a restrição única protege o banco contra inserções concorrentes; a convenção de nomes de tabelas pode alterar o mapeamento.

## 14. Resultado e referências

Nesta aula, o professor apresenta o repositório de leitura, acrescenta o DbSet de usuários, implementa a consulta de existência e integra o resultado à validação assíncrona. A persistência do cadastro, geração do identificador e do token não são demonstradas. Não há evidência de criação de índice único, execução de migrations novas, testes HTTP ou testes automatizados.

Referências oficiais consultadas para os complementos:

- FluentValidation — resultado da validação: https://docs.fluentvalidation.net/en/latest/start.html
- FluentValidation — inclusão de falhas no resultado: https://docs.fluentvalidation.net/en/latest/advanced.html
- EF Core — convenções de mapeamento de entidades: https://learn.microsoft.com/en-us/ef/core/modeling/entity-types
- EF Core — índices únicos: https://learn.microsoft.com/en-us/ef/core/modeling/indexes
- OWASP — comparação de e-mails: https://cheatsheetseries.owasp.org/cheatsheets/Email_Validation_and_Verification_Cheat_Sheet.html
- OWASP — respostas de autenticação e enumeração: https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html

Leitura complementar: https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.entityframeworkqueryableextensions.anyasync

**Conclusão:** a aula combina uma validação local do request com uma consulta ao banco e reutiliza ValidationResult para devolver uma lista consolidada de erros. O aprendizado transferível envolve operações assíncronas, interfaces de repositório, composição de validações e a distinção entre mensagens de erro da aplicação e garantias de integridade do banco. Os fragmentos foram reconstruídos para estudo e não foram compilados independentemente.
