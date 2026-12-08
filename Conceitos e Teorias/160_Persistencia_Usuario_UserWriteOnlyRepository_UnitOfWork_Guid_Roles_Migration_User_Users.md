# Aula 160 — Persistência de usuários: Unit of Work, GUID, Roles e correção de migrations

> **Objetivo:** concluir a implementação do cadastro de usuários, compreender a diferença entre adicionar uma entidade ao contexto e confirmar sua persistência, e diagnosticar divergências entre o modelo EF Core e o banco de dados.
>
> **Pré-requisito:** [Aula 159 — Validação de e-mail duplicado e AnyAsync](159_Validacao_Email_Duplicado_IUserReadOnlyRepository_AnyAsync_ValidationResult_ValidationFailure.md).
>
> **Fonte:** transcrição de 15min56s, 611 linhas, lida integralmente. O professor implementa a escrita de usuários, atribui GUID e papel inicial, chama Add e Commit, realiza testes pelo Swagger, identifica o erro de tabela User/Users, corrige a migration inicial em um banco descartável e confirma o primeiro usuário persistido.
>
> **Fidelidade:** os fragmentos são reconstruções didáticas a partir da narração; namespaces, grafia das constantes e identificadores das constraints não foram integralmente lidos na tela. O valor literal do papel e as credenciais de demonstração não são reproduzidos, pois a transcrição é inconsistente nesses pontos. O professor confirma que a validação passou, que o hash e o GUID foram gerados e que o registro foi encontrado no MySQL. A alteração do Designer e do Model Snapshot não é demonstrada. As orientações para migrations compartilhadas, transações, segurança e testes são complementos técnicos, não ações executadas nesta aula.

## 1. O que faltava no cadastro?

O fluxo foi construído progressivamente:

| Aula | Responsabilidade introduzida |
|---|---|
| 153 | Entidade User, papéis e relacionamento com despesas |
| 154–155 | Criação e aplicação de migrations |
| 156–157 | DTOs, caso de uso e validações |
| 158 | Hash de senha e configuração do AutoMapper |
| 159 | Consulta de e-mail já cadastrado |
| 160 | Escrita do usuário e confirmação no banco |

Até a aula anterior, o caso de uso preparava a entidade, mas não a gravava. Nesta aula, a operação passa a chamar o repositório de escrita e a unidade de trabalho.

O professor também prepara o identificador que será utilizado nos futuros tokens e define um papel inicial de menor privilégio.

## 2. Contrato IUserWriteOnlyRepository

No Domain, na área Repositories/User, o professor cria uma interface para as operações de escrita de usuários. Neste momento, ela possui somente o método Add:

```csharp
using CashFlow.Domain.Entities;

public interface IUserWriteOnlyRepository
{
    Task Add(User user);
}
```

A assinatura é reconstruída a partir da chamada assíncrona narrada. O método recebe uma entidade User e retorna Task, pois o consumidor não necessita de um valor de retorno.

O contrato de leitura continua existindo separadamente:

```csharp
public interface IUserReadOnlyRepository
{
    Task<bool> ExistsUserWithEmail(string email);
}
```

A separação permite que o consumidor dependa somente das capacidades necessárias. Isso se relaciona ao Interface Segregation Principle (ISP).

WriteOnly, neste caso, descreve a finalidade da interface. Não impede que a implementação concreta também possua métodos de leitura.

## 3. UserRepository: AddAsync e rastreamento

O professor modifica UserRepository para implementar os dois contratos. O contexto já expõe DbSet<User> Users, acrescentado na aula 159.

Reconstrução consolidada:

```csharp
using CashFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
// Importar os namespaces reais dos contratos e do contexto.

internal class UserRepository
    : IUserReadOnlyRepository, IUserWriteOnlyRepository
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

    public async Task Add(User user)
    {
        await _dbContext.Users.AddAsync(user);
    }
}
```

O método Add não devolve o EntityEntry retornado internamente por AddAsync, pois o contrato não necessita desse objeto.

### AddAsync não equivale a INSERT confirmado

No fluxo normal do EF Core, AddAsync registra a entidade no Change Tracker com estado Added. A inserção será realizada durante SaveChanges ou SaveChangesAsync.

```text
new User()
    |
    v
DbSet.AddAsync(user)
    |
    v
Change Tracker: Added
    |
    v
SaveChangesAsync()
    |
    v
INSERT no banco
```

O método assíncrono AddAsync existe especialmente para permitir geradores de valores que precisam realizar I/O. Para a maioria dos cenários comuns, Add síncrono é suficiente; não há ganho automático de desempenho em transformar toda operação em assíncrona.

O professor prefere AddAsync por consistência com o padrão do projeto. A operação que efetivamente envia as alterações pendentes ao banco é SaveChangesAsync, encapsulada pela unidade de trabalho.

## 4. Unit of Work: confirmar a persistência

O projeto já possui a abstração IUnitOfWork, apresentada no módulo anterior.

Relembrando o contrato:

```csharp
public interface IUnitOfWork
{
    Task Commit();
}
```

Sua implementação utiliza o contexto para gravar as alterações rastreadas. Exemplo reconstruído do padrão anterior:

```csharp
internal class UnitOfWork : IUnitOfWork
{
    private readonly CashFlowDbContext _dbContext;

    public UnitOfWork(CashFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task Commit()
    {
        await _dbContext.SaveChangesAsync();
    }
}
```

Nesta aula, não há criação de uma nova unidade de trabalho: o professor reutiliza a que já existia.

O caso de uso executa duas operações:

```csharp
await _userWriteOnlyRepository.Add(user);
await _unitOfWork.Commit();
```

A primeira prepara a alteração; a segunda solicita sua gravação.

**Complemento:** Commit é o nome escolhido pela abstração do curso. Não significa necessariamente que o código tenha aberto e confirmado explicitamente uma transação SQL. Em providers relacionais com suporte a transações, SaveChanges normalmente agrupa suas alterações em uma transação quando necessário. Se houver uma transação externa já aberta, a confirmação definitiva pode depender dela.

É importante que o repositório de escrita e a unidade de trabalho utilizem o mesmo DbContext dentro da operação. Caso cada um trabalhe com um contexto diferente, Commit pode não encontrar as alterações rastreadas pelo repositório.

## 5. Injeção de dependência

O professor registra a interface de escrita associada a UserRepository na extensão de DI da infraestrutura.

Reconstrução baseada no padrão Scoped do projeto:

```csharp
services.AddScoped<IUserReadOnlyRepository, UserRepository>();
services.AddScoped<IUserWriteOnlyRepository, UserRepository>();
```

O registro de leitura veio da aula anterior. A unidade de trabalho já estava registrada.

Registrar a mesma implementação para duas interfaces não garante que ambos os registros devolvam a mesma instância de UserRepository. No contêiner padrão do .NET, podem existir instâncias distintas por registro, mas ambas podem receber o mesmo DbContext Scoped quando resolvidas dentro do mesmo escopo.

O caso de uso recebe as duas novas dependências: IUserWriteOnlyRepository e IUnitOfWork. As dependências anteriores permanecem.

```csharp
private readonly IMapper _mapper;
private readonly IPasswordEncryptor _passwordEncryptor;
private readonly IUserReadOnlyRepository _userReadOnlyRepository;
private readonly IUserWriteOnlyRepository _userWriteOnlyRepository;
private readonly IUnitOfWork _unitOfWork;

public RegisterUserUseCase(
    IMapper mapper,
    IPasswordEncryptor passwordEncryptor,
    IUserReadOnlyRepository userReadOnlyRepository,
    IUserWriteOnlyRepository userWriteOnlyRepository,
    IUnitOfWork unitOfWork)
{
    _mapper = mapper;
    _passwordEncryptor = passwordEncryptor;
    _userReadOnlyRepository = userReadOnlyRepository;
    _userWriteOnlyRepository = userWriteOnlyRepository;
    _unitOfWork = unitOfWork;
}
```

A ordem dos parâmetros é ilustrativa. O benefício é manter explícitas as dependências do caso de uso, que não precisa conhecer o provider MySQL nem a implementação concreta dos repositórios.

## 6. Responsabilidade de preencher cada propriedade de User

O professor revisa todas as propriedades da entidade.

| Propriedade | Origem do valor |
|---|---|
| Id (long) | Geração pelo banco, conforme a configuração de chave da migration |
| Name | Request, mapeado por AutoMapper |
| Email | Request, mapeado por AutoMapper |
| Password | Hash produzido pelo serviço IPasswordEncryptor |
| UserIdentifier (Guid) | Guid.NewGuid(), atribuído no caso de uso |
| Role | Papel inicial definido na entidade |

A atribuição do GUID é:

```csharp
user.UserIdentifier = Guid.NewGuid();
```

Como a propriedade possui tipo Guid, não é necessário chamar ToString. Uma string seria outro tipo de dado, adequado somente em um contexto que exigisse representação textual.

O professor opta por manter Id numérico para persistência e UserIdentifier para identificar a pessoa no token futuro. Também explica que uma aplicação pode utilizar Guid como sua própria chave primária.

### Precisão sobre identificadores

Um Id numérico não é automaticamente autoincrementado somente por possuir tipo long. O comportamento decorre da configuração do EF Core, do provider e do esquema do banco. A migration do curso utiliza geração numérica de chave.

Guid.NewGuid produz um identificador com baixíssima probabilidade de colisão, não uma garantia matemática absoluta. Quando a identidade precisa ser única no banco, uma restrição de unicidade é adequada.

Não utilizar GUID como substituto de autenticação. A segurança do futuro token dependerá de sua validação e das regras de autorização.

## 7. Role padrão: membro do time

O professor retorna à entidade User e altera o inicializador de Role. Em vez de string.Empty, utiliza a constante que representa membro do time.

Fragmento reconstruído conforme os nomes adotados na aula 153:

```csharp
public string Role { get; set; } = Roles.TEAM_MEMBER;
```

Essa alteração é feita no valor inicial da propriedade da entidade, não em uma atribuição adicional dentro de Execute.

O professor pretende criar um cenário em que pessoas cadastradas normalmente tenham permissões inferiores às de administrador. Anuncia que, posteriormente, o endpoint de geração de relatórios será reservado a administradores.

A regra de autorização ainda não é implementada aqui. O valor de Role isoladamente não protege um endpoint.

**Complemento de segurança:** a decisão aproxima-se do princípio do menor privilégio. O request de cadastro não deve permitir que o solicitante escolha uma role administrativa. A atribuição ou elevação de privilégios deve ocorrer em fluxo autorizado.

O inicializador da propriedade é um comportamento do objeto C#, não um DEFAULT SQL. Ele também não altera automaticamente os papéis de registros já existentes.

A transcrição possui uma fala contraditória sobre administradores terem permissão mais baixa, mas o contexto anterior e posterior estabelece que membros do time são os usuários com menos privilégios.

## 8. Caso de uso consolidado

A sequência implementada combina os conhecimentos das aulas 156–160:

```csharp
public async Task<ResponseRegisteredUserJson> Execute(
    RequestRegisterUserJson request)
{
    await Validate(request);

    var user = _mapper.Map<User>(request);

    user.Password = _passwordEncryptor.Encrypt(request.Password);

    user.UserIdentifier = Guid.NewGuid();

    await _userWriteOnlyRepository.Add(user);
    await _unitOfWork.Commit();

    return new ResponseRegisteredUserJson
    {
        Name = user.Name
    };
}
```

O papel inicial é atribuído pela entidade. O AutoMapper já está configurado para ignorar Password:

```csharp
CreateMap<RequestRegisterUserJson, User>()
    .ForMember(dest => dest.Password, config => config.Ignore());
```

A validação assíncrona da aula 159 é mantida: verifica o request, consulta a existência do e-mail, agrega eventuais falhas e lança ErrorOnValidationException se necessário.

O nome Encrypt pertence ao contrato do curso; tecnicamente, o BCrypt gera um hash de senha, não um valor criptografado reversível.

O token ainda não é produzido. O DTO de resposta mantém sua estrutura anterior, mas a emissão será estudada nas próximas aulas.

### Fluxo de execução

```text
POST de cadastro
    -> Validate(request)
       -> regras do FluentValidation
       -> AnyAsync para e-mail existente
    -> AutoMapper (ignora Password)
    -> geração do hash
    -> atribuição de Guid
    -> entidade com Role padrão
    -> Add(user)
    -> Commit()
    -> resposta com nome; token ainda pendente
```

Se Validate lançar uma exceção, o fluxo não deve chegar à inserção. Se Commit falhar, o fluxo também não deve retornar a resposta normal de sucesso.

## 9. Primeiro teste: erro HTTP 500

O professor executa a API com F5, abre o Swagger e tenta cadastrar o primeiro usuário. Antes da tentativa, verifica que a tabela de usuários não contém registros.

Durante a depuração:

1. Inspeciona o request e observa que a senha recebida é uma string legível em memória.
2. Executa a validação de formato e obtém IsValid verdadeiro.
3. Avança até a consulta de e-mail no repositório.
4. A operação falha e a API devolve HTTP 500, com mensagem de erro desconhecido.
5. Reexecuta e entra no repositório com F11.
6. Observa a mensagem indicando que a tabela cashflowdb.users não existe.

No MySQL Workbench, encontra as tabelas Expenses e User (singular), enquanto o contexto passou a procurar Users (plural).

O defeito ocorre antes de Add e Commit: a consulta de existência do e-mail já depende de uma tabela corretamente mapeada.

Não confundir esse 500 com uma falha de validação da senha. O request havia passado pelas regras iniciais; a infraestrutura não conseguiu executar a consulta.

Os dados de exemplo são omitidos porque a transcrição contém inconsistências nos endereços e símbolos de senha. A aula 157 exigia pelo menos um dos símbolos !, ?, * ou .; nesta gravação há menção a um símbolo diferente na segunda tentativa, mas o professor observa IsValid verdadeiro. Sem acesso à tela ou ao código exato daquele momento, não é possível concluir que a política tenha mudado.

## 10. A causa: convenção de nomes do EF Core

Na aula 154, a migration inicial foi criada quando CashFlowDbContext possuía somente um DbSet explícito:

```csharp
public DbSet<Expense> Expenses { get; set; } = default!;
```

User era descoberto pela navegação existente em Expense:

```csharp
public long UserId { get; set; }
public User User { get; set; } = default!;
```

Sem DbSet<User> explícito, o EF Core utilizou o nome da entidade User como nome da tabela. Para Expense, utilizou Expenses, nome da propriedade DbSet.

Na aula 159, o professor acrescentou:

```csharp
public DbSet<User> Users { get; set; } = default!;
```

Pelas convenções usuais do EF Core, o modelo passou a utilizar Users como nome de tabela. A migration inicial, porém, continuava criando User.

| Momento | DbSet explícito de User | Nome esperado |
|---|---|---|
| Criação da migration | Não | User |
| Após aula 159 | Users | Users |
| Banco ainda não alterado | — | User |

Não é que o EF Core sempre pluralize o nome das classes. Ele usa, por convenção, o nome do DbSet quando disponível; caso contrário, usa o nome da classe. Mapeamentos explícitos podem alterar essa convenção.

MigrateAsync não gera uma nova migration automaticamente. Se nenhuma migration registrada contiver a alteração de nome, não há operação pendente que resolva a divergência.

A documentação oficial da Microsoft confirma a convenção descrita.

## 11. Correção realizada na aula

O professor explica que deixou o defeito intencionalmente para mostrar como investigar e revisar migrations.

Como está trabalhando em um banco de estudo descartável, interrompe a API, exclui o esquema CashFlowDB e edita manualmente a migration inicial.

### Alterações narradas

| Local | Antes | Depois |
|---|---|---|
| Up: criação da tabela de usuários | User | Users |
| Nome da chave primária | PK_User | PK_Users |
| Foreign Key de Expenses: principalTable | User | Users |
| Down: remoção da tabela | User | Users |

Os nomes exatos das constraints são reconstruídos por convenção. O professor também examina a foreign key, o índice e o comportamento de exclusão em cascata.

Trecho ilustrativo da operação que cria a tabela:

```csharp
migrationBuilder.CreateTable(
    name: "Users",
    columns: table => new
    {
        // Manter todas as definições originais das colunas.
        // Id, Name, Email, Password, UserIdentifier e Role.
    },
    constraints: table =>
    {
        // Manter a definição de chave primária com nome coerente.
    });
```

O fragmento acima é somente um esquema explicativo, não código compilável de migration. Não substituir as definições de tipos SQL, geração de valores e constraints geradas pelo provider por esse exemplo reduzido.

A referência da chave estrangeira passa a apontar para a tabela correta:

```csharp
table.ForeignKey(
    name: "FK_Expenses_Users_UserId",
    column: x => x.UserId,
    principalTable: "Users",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

O nome FK_Expenses_Users_UserId é um exemplo de nome coerente; a narração confirma a alteração de principalTable, mas não confirma a renomeação do identificador da constraint.

### Up e Down

Up realiza a evolução do esquema. Down registra a operação inversa prevista pela migration.

Ao reverter a criação inicial, a tabela dependente Expenses precisa ser removida antes da tabela principal Users, considerando a chave estrangeira:

```csharp
migrationBuilder.DropTable(name: "Expenses");
migrationBuilder.DropTable(name: "Users");
```

Essa ordem é um exemplo coerente de reversão. Down pode destruir dados; não equivale a restaurar um backup.

### OnDelete Cascade

A migration observada contém ReferentialAction.Cascade. Isso representa a propagação de exclusão de uma entidade principal para registros dependentes quando a restrição está efetivamente aplicada.

Neste modelo, excluir um usuário pode excluir as despesas associadas. O professor não executa esse cenário. Em um sistema real, avaliar retenção de dados, requisitos de negócio e as consequências dessa configuração.

## 12. Por que não reescrever migrations aplicadas em produção?

**Complemento essencial.** A solução demonstrada funciona no contexto de um banco descartado e recriado, mas não é uma estratégia segura para ambientes com dados ou migrations compartilhadas.

O histórico __EFMigrationsHistory registra as migrations aplicadas. Se uma migration inicial já foi aplicada, alterar seu arquivo e reiniciar a API normalmente não fará com que ela seja executada novamente naquele banco.

Além disso, a migration possui metadados no arquivo Designer e um Model Snapshot utilizado para gerar alterações futuras. Mudar apenas o código de Up e Down pode deixar o snapshot e os metadados inconsistentes com o esquema efetivo.

A transcrição não confirma se esses arquivos auxiliares foram atualizados. Logo, não afirmar que toda a cadeia de migrations ficou consistente.

### Estratégia A — manter a tabela User

Se não há necessidade de trocar o nome físico da tabela, pode-se preservar o DbSet Users e configurar explicitamente o mapeamento:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<User>().ToTable("User");

    // Preservar outras configurações existentes.
}
```

Essa solução alinha o modelo ao nome físico anterior, se esse nome for efetivamente User. Conferir as diferenças do modelo e do snapshot antes de decidir se há necessidade de outra migration.

### Estratégia B — criar uma migration nova para renomear

Para um banco existente que precisa conservar seus usuários, manter a migration inicial e gerar uma migration posterior:

```sh
dotnet ef migrations add RenameUserTable --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Revisar se o código gerado representa corretamente a renomeação e as constraints associadas. Uma possível operação de migration é:

```csharp
migrationBuilder.RenameTable(
    name: "User",
    newName: "Users");
```

O fragmento não constitui uma migration completa. Dependendo do provider, podem ser necessárias alterações complementares nas chaves estrangeiras, índices e nomes das constraints.

Em vez de remover e recriar a tabela, uma renomeação adequadamente planejada pode preservar os registros. Testar com cópia de dados, revisar o SQL, realizar backup e controlar a implantação.

### Estratégia C — recriar a migration inicial em desenvolvimento

Quando a migration inicial ainda não foi compartilhada e todos os bancos envolvidos são descartáveis, pode-se remover a migration seguindo o procedimento das ferramentas do EF Core e gerá-la novamente com o modelo correto. Isso mantém os arquivos gerados e o snapshot alinhados.

Não remover migrations utilizadas por outros ambientes nem apagar um banco com informações importantes para corrigir um nome de tabela.

| Cenário | Abordagem a avaliar |
|---|---|
| Banco de estudo descartável, sem dependentes | Regenerar migration inicial |
| Banco existente e nome físico adequado | Configurar ToTable |
| Banco existente e renomeação necessária | Nova migration revisada |
| Migration compartilhada ou aplicada em produção | Preservar o histórico e planejar mudança incremental |

O professor alerta expressamente para o risco de excluir um esquema em produção. As estratégias acima ampliam essa advertência com alternativas técnicas.

## 13. Segundo teste: usuário persistido

Depois de editar a migration, o professor reinicia a API. A rotina DatabaseMigration.MigrateDatabase, da aula 155, aplica a migration inicial ao banco ausente.

No MySQL Workbench, após Refresh All, confirma as tabelas Users e Expenses.

Realiza uma nova tentativa de cadastro no Swagger e acompanha a execução pelo debugger:

| Etapa | Resultado narrado |
|---|---|
| Validação do request | Aprovada |
| Consulta do e-mail | Executada sem erro; e-mail não encontrado |
| AutoMapper | Nome e e-mail mapeados; Password inicialmente vazia |
| Role | Membro do time |
| Hash de senha | Gerado |
| UserIdentifier | Novo GUID gerado |
| Add e Commit | Executados sem erro observado |
| Resposta | Nome retornado; token ainda pendente |
| Consulta à tabela Users | Primeiro registro encontrado, com Id 1 e demais campos |

O professor observa que a senha armazenada é a representação produzida pelo BCrypt, não o texto original.

O contrato de criação foi definido na aula 156 como HTTP 201. A narração desta aula confirma o retorno do nome, mas não lê explicitamente o status numérico da segunda resposta. Portanto, não afirmar que houve uma verificação visual independente do código 201.

A verificação no banco é uma evidência mais direta de persistência que apenas observar a abertura do Swagger.

## 14. Limites da implementação e aplicação em outros projetos

O cadastro já consegue persistir os dados no cenário demonstrado. Porém, ainda existem etapas importantes:

- Token JWT e autenticação: não implementados nesta aula.
- Autorização dos endpoints por role: anunciada para aulas futuras.
- Unicidade de Email e UserIdentifier: não há demonstração de índices únicos.
- Testes de unidade e integração do cadastro: não demonstrados.
- Migração de dados existentes: não realizada; o banco de estudo foi recriado.

A consulta antecipada AnyAsync não impede cadastros concorrentes com o mesmo e-mail. A aula 159 explicou por que uma restrição única no banco é necessária para garantir integridade sob concorrência.

O padrão Repository + Unit of Work pode ser aplicado a outros sistemas: registrar clientes, produtos ou agendamentos, atribuir valores controlados pelo servidor e confirmar a persistência somente após todas as validações.

Não confundir a independência arquitetural proporcionada pelas interfaces com ausência de dependência operacional do banco. O sistema continua exigindo um esquema compatível, permissões adequadas e conexão válida.

## 15. Exercícios de fixação

1. Crie os contratos de leitura e escrita de uma entidade de agendamento e implemente ambos em um repositório.
2. Explique a diferença entre AddAsync e SaveChangesAsync.
3. Identifique por que repositório e Unit of Work devem compartilhar o contexto nesta implementação.
4. Descreva a origem de cada uma das seis propriedades de User.
5. Explique por que o papel padrão deve ser definido pelo servidor.
6. Reproduza conceitualmente a divergência User/Users em um banco de estudo, sem apagar dados importantes.
7. Proponha uma correção por mapeamento explícito e outra por migration incremental.
8. Explique por que alterar Up e Down não garante a atualização de um banco que já registrou a migration.
9. Planeje testes de cadastro válido, e-mail duplicado, falha de persistência e verificação de hash, sem utilizar credenciais reais.

**Respostas orientadoras:** AddAsync prepara a entidade rastreada; SaveChangesAsync confirma as alterações no cenário habitual; o contexto compartilhado permite que a unidade de trabalho veja as mudanças; GUID e role são definidos pelo servidor; nomes de DbSet influenciam o mapeamento; o histórico de migrations evita reaplicação; a nova migration preserva a sequência de evolução do banco.

### Referências

Documentação oficial consultada para conferir as convenções, o comportamento de AddAsync e o gerenciamento de migrations:

- [Tipos de entidade e nomes de tabela — EF Core](https://learn.microsoft.com/pt-br/ef/core/modeling/entity-types)
- [DbSet<TEntity>.AddAsync — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.addasync)
- [Gerenciamento de migrations — EF Core](https://learn.microsoft.com/pt-br/ef/core/managing-schemas/migrations/managing)
- [Tabela de histórico de migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/history-table)

**Conclusão:** o professor conclui a persistência do usuário com a abstração de escrita e a unidade de trabalho, atribui a identidade estável e o papel inicial, diagnostica um erro de mapeamento e confirma o registro no MySQL. A aula reforça a importância de testar a integração entre modelo, migrations e banco, em vez de presumir que uma compilação bem-sucedida comprova compatibilidade de esquema. Os exemplos reconstruídos não foram compilados ou executados independentemente nesta documentação. As próximas aulas introduzirão tokens de acesso.
