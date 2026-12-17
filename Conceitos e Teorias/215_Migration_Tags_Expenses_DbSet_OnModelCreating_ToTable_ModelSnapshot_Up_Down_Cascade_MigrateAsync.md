# Aula 215 — Migration de tags no CashFlow e a tentativa de renomear uma tabela que já existe

> **Objetivo**  
> Criar a tabela `Tags` no MySQL, associá-la a `Expenses` e explicar por que o EF Core também propôs alterações em `Users`. Ao final, você deve conseguir revisar uma migration antes de aplicá-la e identificar qual evidência consultar quando o modelo e o banco parecem discordar.
>
> **Resultado demonstrado**  
> O professor configurou `ToTable("Tags")` sem expor uma propriedade `DbSet<Tag>`, gerou a migration, retirou operações redundantes de `Up` e `Down` e iniciou a API. No MySQL Workbench, conferiu a nova tabela e suas chaves. Uma migration temporária mostrou que a renomeação de `User` deixou de aparecer. O registro de despesas com tags ficou para a aula seguinte.
>
> **Fonte e fidelidade**  
> Transcrição de aproximadamente 18min39s. O texto transcrito traz `TagsIntoExpanses`. Neste material, os exemplos adotam `TagsIntoExpenses` para acompanhar o nome da entidade `Expense`. Confira a grafia real ao referenciar uma migration existente. Os trechos em C# reconstroem a demonstração e as aulas anteriores. Nomes de constraints, detalhes do provedor e comandos de inspeção são ilustrativos. A solução e o banco do professor não foram executados durante a elaboração destas notas.

**Leituras relacionadas**

- [Aula 214 — Enum, entidade Tag e coleção Expense.Tags](214_Tags_Despesas_Enum_Tag_Entidade_Tag_ExpenseId_ICollection_Relacionamento_OneToMany_EF_Core.md)
- [Aula 154 — Primeira migration, CLI e model snapshot](154_Entity_Framework_Core_Migrations_Dotnet_EF_Database_Update_Model_Snapshot_DbContext.md)
- [Aula 155 — MigrateAsync na inicialização da API](155_EF_Core_MigrateAsync_Startup_CreateAsyncScope_GetRequiredService_Internal_DbContext.md)
- [Aula 160 — Correção manual de User para Users](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md)
- [Aula 185 — Por que a API ignora migrations nos testes em memória](185_Testes_de_Integracao_ConfigurationExtensions_IsTestEnvironment_InMemoryTest_GetValue_Migrations_AddDbContext.md)

## 1. O problema que a aula resolve

A despesa de R$ 38,00 da aula anterior representa uma corrida até o hospital. Em memória, ela já pode ter duas classificações, Saúde e Transporte. Falta criar no banco um lugar para guardar os dois vínculos.

| Estado | Despesas | Ocorrências de tags |
|---|---|---|
| Antes da migration | A corrida pode existir em `Expenses`. | A tabela `Tags` ainda não existe. |
| Logo após aplicar a migration | A corrida permanece cadastrada. | A nova tabela existe e começa vazia. |
| Depois de a aplicação gravar as classificações | A corrida continua sendo uma única despesa. | Duas linhas apontam para a mesma corrida. |

O professor chega ao segundo estado. A terceira linha antecipa o comportamento esperado após implementar o cadastro.

A surpresa aparece ao gerar o código. Além de criar `Tags`, o EF Core propõe uma operação equivalente a renomear `User` para `Users`. O banco do professor **já possui `Users`**. Para entender como isso aconteceu, vamos acompanhar o que o EF Core usa em cada etapa.

## 2. Roteiro para acompanhar a gravação

| Trecho | Assunto | Pergunta de revisão |
|---|---|---|
| 00:00–01:17 | Revisão da entidade | Quais membros viram colunas? |
| 01:17–03:13 | Descoberta de entidades | Como o EF encontra `Tag` por meio de `Expense`? |
| 03:13–06:10 | Convenções de `DbSet` | Por que o professor evita expor `Tags` no contexto? |
| 06:10–07:54 | `OnModelCreating` e `ToTable` | Como escolher o nome físico da tabela? |
| 07:54–10:36 | Geração via terminal | Qual é a função de cada projeto no comando? |
| 10:36–11:49 | Revisão da tabela | Quais são a PK, a FK, a ação de exclusão e o índice? |
| 11:49–14:41 | Operações inesperadas | Por que a alteração anterior em `Users` reaparece? |
| 14:41–16:23 | Aplicação e inspeção | O que o F5 dispara nessa solução? |
| 16:23–18:33 | Experimento com `Test` | Por que a renomeação desaparece da migration seguinte? |
| 18:33–18:39 | Próxima etapa | O que falta para cadastrar uma despesa com tags? |

## 3. Da entidade às colunas

A entidade da aula 214 tem quatro propriedades relevantes. A tabela demonstrada tem três colunas.

```csharp
namespace CashFlow.Domain.Entities;

public class Tag
{
    public long Id { get; set; }
    public Enums.Tag Value { get; set; }
    public long ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;
}
```

| Propriedade | Tipo em C# | Papel no banco |
|---|---|---|
| `Tag.Id` | `long` | Chave primária da ocorrência de tag. |
| `Tag.Value` | `Enums.Tag` | Código da classificação. A migration mostrada usa `int`. |
| `Tag.ExpenseId` | `long` | Chave estrangeira que referencia `Expenses.Id`. |
| `Tag.Expense` | `Expense` | Navegação para a despesa associada. O vínculo usa a coluna `ExpenseId`. |

A narração começa usando “inteiro” em sentido amplo. Aos 10min56s, a leitura da migration confirma `long` para as duas chaves e `int` para o valor. Em um mapeamento MySQL usual, correspondem a `BIGINT` e `INT`, respectivamente. O DDL gerado pelo provedor confirma os tipos físicos.

O tipo integral subjacente padrão de um enum em C# é `int`. Um enum também pode ter outro tipo integral permitido, e o EF Core admite conversões de valor. Neste projeto, a evidência é o `Column<int>` que o professor descreve.

### Como ler a relação

```mermaid
erDiagram
    EXPENSES ||..o{ TAGS : possui
    EXPENSES {
        long Id PK
        string Title
        decimal Amount
    }
    TAGS {
        long Id PK
        int Value
        long ExpenseId FK
    }
```

Uma despesa pode ter zero ou várias linhas em `Tags`. Cada linha em `Tags` precisa apontar para uma despesa. Por isso, `ExpenseId` pode ser obrigatório sem exigir que despesas antigas recebam classificações durante a migração.

## 4. Como o EF Core encontra Tag sem um DbSet próprio?

O ponto de partida é uma entidade que já pertence ao modelo do contexto.

```csharp
// CashFlowDbContext
public DbSet<Expense> Expenses { get; set; } = default!;
```

Na classe `Expense`, o professor acrescentou a navegação de coleção na aula anterior.

```csharp
// CashFlow.Domain.Entities.Expense
public ICollection<Tag> Tags { get; set; } = new List<Tag>();
```

Ao construir o modelo, o EF Core identifica `Expense`, examina as navegações candidatas e encontra a entidade `Tag`. Na outra direção, `Tag.Expense` fornece a referência para a despesa e `ExpenseId` tem nome e tipo compatíveis com a chave.

| Caminho de inclusão no modelo | Exemplo |
|---|---|
| Propriedade de conjunto no contexto | `DbSet<Expense> Expenses` |
| Navegação de uma entidade já descoberta | `Expense.Tags` leva a `Tag`. |
| Configuração explícita | `modelBuilder.Entity<Tag>()` inclui a entidade e permite configurá-la. |

Os dois últimos caminhos coexistem na versão final da aula. Antes de escrever a configuração explícita, a coleção já era suficiente para descobrir `Tag` nesse modelo.

**Experimento mental.** Crie uma classe comum em `Domain/Entities` sem navegação, sem `DbSet` e sem qualquer registro no modelo. A pasta, por si só, não faz o EF Core criar uma tabela. A organização dos arquivos ajuda o desenvolvedor a localizar o código.

## 5. Quem decide se a tabela se chama Tag ou Tags?

No mapeamento relacional simples da aula, o EF Core usa por convenção o nome da propriedade `DbSet` que expõe a entidade. Na ausência dessa propriedade, usa o nome da classe. Uma configuração explícita pode substituir a convenção.

| Configuração no contexto | Nome esperado | Origem do nome |
|---|---|---|
| `Tag` descoberta por navegação, sem mapeamento explícito | `Tag` | Nome da classe. |
| `DbSet<Tag> Tags` | `Tags` | Nome da propriedade. |
| `DbSet<Tag> Classificacoes` | `Classificacoes` | Nome escolhido para a propriedade. |
| Sem propriedade de conjunto e com `ToTable("Tags")` | `Tags` | Configuração explícita do modelo. |

O terceiro caso explica a demonstração em que o professor sugere um nome arbitrário. O plural de `Expenses` e `Users` resulta da escolha dos nomes das propriedades. O EF Core não precisa conhecer regras gramaticais de pluralização em inglês.

Também vale separar os dois usos da palavra `Tags`.

- `expense.Tags` é a coleção de ocorrências ligadas àquela instância de despesa.
- `context.Tags` seria uma propriedade de consulta ao conjunto de entidades mapeadas pelo contexto, se fosse declarada.

A existência da primeira propriedade não determina que a tabela física tenha o nome `Tags`.

## 6. Por que o professor decidiu omitir DbSet<Tag>?

O fluxo planejado começa por uma despesa específica. O usuário localiza uma despesa sua e, dentro dela, adiciona, remove ou edita classificações. Expor apenas `Expenses` e `Users` no contexto torna esse caminho mais evidente para quem implementa os repositórios.

A decisão tem um limite importante. Como `Tag` faz parte do modelo, um código com acesso ao contexto ainda consegue obter o conjunto diretamente.

```csharp
var tags = context.Set<CashFlow.Domain.Entities.Tag>();
```

O trecho devolve um `DbSet<Tag>`. Obter o conjunto não executa imediatamente uma consulta nem concede autorização para modificar determinada despesa. Omitir uma propriedade pública é uma escolha de organização da API do contexto.

### Complemento — respeitar o proprietário da despesa

```csharp
var expense = await context.Expenses
    .Include(e => e.Tags)
    .SingleOrDefaultAsync(e =>
        e.Id == expenseId && e.UserId == loggedUser.Id);
```

A condição `e.Id == expenseId` seleciona o lançamento. A condição `e.UserId == loggedUser.Id` restringe o acesso ao proprietário no fluxo do CashFlow. `Include` solicita as tags vinculadas. Se a consulta não encontrar uma despesa permitida, o caso de uso deve tratar a ausência antes de modificar qualquer coleção.

Essa consulta ilustra a intenção arquitetural. O professor ainda não implementa o fluxo de gravação nesta aula.

## 7. Configuração explícita com OnModelCreating

A solução mantém a tabela no plural e dispensa a propriedade `DbSet<Tag> Tags`.

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<Tag>().ToTable("Tags");
}
```

| Trecho | Função |
|---|---|
| `protected` | Preserva a acessibilidade do método herdado. |
| `override` | Fornece a implementação do contexto derivado para o método virtual de `DbContext`. |
| `ModelBuilder` | Permite configurar o modelo utilizado pelo EF Core. |
| `Entity<Tag>()` | Seleciona a entidade do domínio que receberá a configuração. |
| `ToTable("Tags")` | Define a tabela relacional usada para essa entidade. |

A chamada a `base.OnModelCreating(modelBuilder)` foi incluída na reconstrução para preservar eventual configuração herdada. A narração destaca a chamada a `ToTable`.

O EF Core usa o mapeamento tanto para gerar operações de migration quanto para produzir comandos relacionais durante a execução da aplicação. O método participa da construção do modelo, que o EF normalmente reutiliza. Chamar `ToTable` não executa um `CREATE TABLE` naquele momento.

## 8. CashFlowDbContext consolidado

O exemplo abaixo usa um alias para deixar explícito que o parâmetro genérico é a entidade `Tag`. A aula 214 também tem um enum chamado `Tag`.

```csharp
using CashFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TagEntity = CashFlow.Domain.Entities.Tag;

namespace CashFlow.Infrastructure.DataAccess;

internal class CashFlowDbContext : DbContext
{
    public CashFlowDbContext(DbContextOptions<CashFlowDbContext> options)
        : base(options)
    {
    }

    public DbSet<Expense> Expenses { get; set; } = default!;
    public DbSet<User> Users { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TagEntity>()
            .ToTable("Tags");
    }
}
```

O namespace e o construtor são uma reconstrução compatível com injeção de dependências. Ao integrar a mudança em um contexto existente, preserve as outras configurações e acrescente o mapeamento ao `OnModelCreating` já existente, se houver.

O enum continua sendo o tipo de `Tag.Value`. Tentar usá-lo como parâmetro de `Entity<T>` seria incorreto, pois essa sobrecarga exige um tipo de referência.

## 9. Preparação do terminal e geração da migration

No Windows, o professor abre a pasta `source` da solução, digita `cmd` na barra de endereço do Explorador de Arquivos e pressiona Enter. A vantagem é iniciar o terminal no diretório a partir do qual os nomes dos dois projetos podem ser resolvidos.

```powershell
dotnet ef migrations add TagsIntoExpenses --project CashFlow.Infrastructure --startup-project CashFlow.API
```

| Argumento | O que faz nesta solução |
|---|---|
| `dotnet ef` | Inicia as ferramentas de linha de comando do EF Core. |
| `migrations add` | Gera uma nova migration a partir das diferenças de modelo. |
| `TagsIntoExpenses` | Dá um nome descritivo à mudança. |
| `--project CashFlow.Infrastructure` | Seleciona o projeto de destino que recebe os arquivos. Nesse projeto também está o contexto. |
| `--startup-project CashFlow.API` | Indica o projeto que as ferramentas usam para obter a configuração necessária em tempo de design. |

Os dois papéis são diferentes. Em outra solução, as migrations podem ficar em um assembly separado do contexto. No CashFlow, ambos residem em `CashFlow.Infrastructure`.

Os caminhos são relativos ao diretório atual. Se o terminal estiver na raiz da solução, uma forma equivalente, considerando a estrutura descrita, é a seguinte.

```powershell
dotnet ef migrations add TagsIntoExpenses --project ./source/CashFlow.Infrastructure --startup-project ./source/CashFlow.API
```

**Execute apenas uma das formas** para gerar a mesma migration. Na gravação, o professor observa a compilação terminar com sucesso e a ferramenta exibir `Done`. Isso comprova a geração dos arquivos. A criação da tabela será verificada em outra etapa.

## 10. Quais arquivos mudam?

Além da alteração feita à mão no `CashFlowDbContext`, o professor identifica dois arquivos novos e a atualização do snapshot.

| Arquivo típico em `CashFlow.Infrastructure/Migrations` | Alteração | O que conferir |
|---|---|---|
| `<timestamp>_TagsIntoExpenses.cs` | Criado | Operações para avançar e reverter o esquema. |
| `<timestamp>_TagsIntoExpenses.Designer.cs` | Criado | Identificação da migration e modelo de destino associado a ela. |
| `CashFlowDbContextModelSnapshot.cs` | Atualizado | Representação do modelo usada como base para calcular a próxima diferença. |

O prefixo de tempo participa do identificador da migration. A extensão `.Designer.cs` pode aparecer agrupada sob o arquivo principal no Visual Studio.

Ao revisar o Git, veja o conjunto completo. É possível editar apenas `Up` e `Down` e deixar a representação do modelo em outro estado. Foi o que tornou a alteração em `Users` relevante novamente.

## 11. Modelo, snapshot, histórico e banco físico

Há quatro fontes de informação. Cada uma responde a uma pergunta diferente.

| Fonte | Onde está | Pergunta respondida |
|---|---|---|
| Modelo atual | Entidades, convenções e configurações do contexto | Como a aplicação espera mapear os dados hoje? |
| Model snapshot | Arquivo versionado no projeto | Qual modelo foi registrado na geração anterior? |
| Histórico de migrations | Por padrão, `__EFMigrationsHistory` no banco | Quais identificadores de migrations foram registrados como aplicados nesta base? |
| Esquema físico | Tabelas, colunas, índices e FKs do MySQL | Quais objetos existem de fato nesta conexão? |

```mermaid
flowchart TD
    A["Modelo atual"] --> C["Gerar migration"]
    B["Snapshot anterior"] --> C
    C --> D["Up, Down e Designer"]
    C --> E["Snapshot atualizado"]
```

Para gerar a nova migration, o EF Core compara o modelo atual com o snapshot anterior. Uma configuração do provedor pode precisar de conexão durante o design, mas essa comparação não equivale a uma inspeção completa das tabelas físicas.

Na aplicação, o EF consulta o histórico para identificar migrations pendentes. Depois de aplicada uma migration, seu identificador é registrado no banco. Uma alteração manual em uma tabela pode deixar esse histórico intacto.

**Consequência prática.** Uma base pode registrar a migration inicial como aplicada e ainda ter o nome de tabela diferente do snapshot. A tabela de histórico não guarda uma cópia completa do esquema.

## 12. O que deve aparecer no Up?

Antes de ler o código gerado, descreva o que a mudança pede.

1. Criar a tabela `Tags`.
2. Definir `Id` como chave primária.
3. Armazenar o código da classificação em `Value`.
4. Fazer `ExpenseId` apontar para `Expenses.Id`.
5. Remover as ocorrências dependentes quando a despesa for excluída.
6. Criar um índice para a coluna da chave estrangeira.

Não há mudança de negócio em usuários. Por isso, qualquer operação envolvendo `User`, `Users` ou a FK que liga despesas a usuários merece investigação.

### Leitura da chave estrangeira

```csharp
table.ForeignKey(
    name: "FK_Tags_Expenses_ExpenseId",
    column: tag => tag.ExpenseId,
    principalTable: "Expenses",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

A propriedade `column` indica a coluna da tabela que está sendo criada. `principalTable` e `principalColumn` indicam o destino da referência. A direção é **`Tags.ExpenseId` → `Expenses.Id`**.

Uma tag com `ExpenseId = 41` depende da existência da despesa 41. A coluna `Tags.Id` distingue as ocorrências de tag e tem outra finalidade.

## 13. O efeito de ON DELETE CASCADE

O professor mantém `ReferentialAction.Cascade` porque as classificações da despesa deixam de ter utilidade quando ela é excluída.

| Tags.Id | ExpenseId | Classificação | Depois de excluir a despesa 41 |
|---:|---:|---|---|
| 101 | 41 | Transporte | Removida |
| 102 | 41 | Saúde | Removida |
| 103 | 42 | Saúde | Preservada |

O banco identifica as linhas dependentes pela chave estrangeira. A ocorrência de Saúde da despesa 42 permanece porque aponta para outra despesa. A opção Saúde continua disponível no enum.

A cascata tem direção. Excluir a ocorrência 101 isoladamente não remove a despesa 41 nem a ocorrência 102.

### Relação com a exclusão de conta

A aula 212 mostrou a cascata entre usuários e despesas. Se as duas chaves estrangeiras estiverem configuradas e aplicadas com `ON DELETE CASCADE`, a exclusão física de uma conta pode propagar-se pelas duas relações.

```mermaid
flowchart TD
    A["Excluir a conta A"] --> B["Remover despesas de A"]
    B --> C["Remover tags dessas despesas"]
    D["Manter a conta B"] --> E["Preservar despesas e tags de B"]
```

Essa é uma consequência do esquema sob essas condições. O professor não executa uma exclusão de conta com tags na gravação. Alterar apenas um campo como `Active = false` tampouco dispara uma ação de exclusão da FK.

## 14. Qual índice foi gerado?

Após o `CreateTable`, o professor mantém um `CreateIndex`. A forma convencional para essa FK é a seguinte.

```csharp
migrationBuilder.CreateIndex(
    name: "IX_Tags_ExpenseId",
    table: "Tags",
    column: "ExpenseId");
```

Esse índice pode ajudar o banco a localizar as ocorrências vinculadas a uma despesa. O otimizador decide se vale a pena usá-lo em cada consulta.

**Teste de raciocínio.** Se já existe Saúde para a despesa 41, esse índice impede inserir Saúde outra vez para a mesma despesa?

Não. Um índice comum sobre `ExpenseId` admite várias linhas com a mesma chave estrangeira. Essa repetição é necessária para cadastrar Saúde e Transporte na mesma despesa.

| Configuração | Efeito |
|---|---|
| Índice comum em `ExpenseId` | Facilita a busca de ocorrências por despesa. |
| Índice único em `ExpenseId` | Permitiria no máximo uma ocorrência por despesa. |
| Índice único em `Value` | Impediria reutilizar a mesma classificação em outra despesa. |
| Índice único em `(ExpenseId, Value)` | Impediria repetir uma classificação na mesma despesa. |

A última linha retoma uma possibilidade discutida na aula 214. A transcrição não demonstra a criação desse índice composto. A regra de negócio contra repetições ainda precisa de tratamento.

## 15. Por que aparece RenameTable de User para Users?

Este é o ponto central da aula. A chave para entender a operação inesperada está na [correção registrada na aula 160](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md).

### Linha do tempo

| Momento | Mapeamento esperado pela aplicação | Snapshot usado ou gerado | Esquema observado no projeto de estudo |
|---|---|---|---|
| Geração inicial, sem `DbSet<User> Users` | `User` | `User` | A migration cria `User` quando aplicada em sua versão inicial. |
| Inclusão de `DbSet<User> Users` | `Users` | Ainda `User` | O nome antigo causa divergência. |
| Edição da migration inicial e recriação da base de estudo | `Users` | O comportamento posterior indica que ainda registrava `User`. | A tabela física passa a se chamar `Users`. |
| Geração da migration de tags | `Users` e `Tags` | A ferramenta compara com o snapshot antigo e grava o novo. | Antes de aplicar, já existem `Users` e `Expenses`. |

Na aula 160, o professor ajustou manualmente as operações da migration inicial para criar a tabela no plural. Ao gerar a próxima migration, o EF Core não reexecuta o corpo de `Up` da migration antiga para reconstruir o snapshot.

A diferença de nomes detectada é compatível com a seguinte operação.

```csharp
// Operação inesperada no banco da demonstração.
migrationBuilder.RenameTable(
    name: "User",
    newName: "Users");
```

O código pede uma tabela de origem chamada `User`. No Workbench, a tabela já se chama `Users`. Executar a renomeação nessas condições pode falhar porque a origem não existe e o destino já está ocupado.

O mesmo descompasso explica por que o EF pode propor remover e recriar chaves que dependem da tabela renomeada. A fala confirma operações extras envolvendo a FK. A sequência exata de chamadas e os nomes físicos das constraints devem ser verificados no código gerado.

## 16. Como decidir o que retirar da migration

O professor compara a nova migration com a inicial e constata que a FK de despesas para usuários já foi criada. No ambiente demonstrado, ele mantém somente as operações relacionadas às tags.

A conclusão depende da situação do banco de destino. Antes de repetir a correção em outro ambiente, confirme o nome físico da tabela, a FK e a cadeia de migrations que criou a base.

| Situação encontrada | Decisão fundamentada |
|---|---|
| Existe apenas `Users` e a FK de `Expenses` já aponta para ela com a definição esperada. A migration inicial versionada também cria esse estado. | A renomeação e a recriação equivalente da FK são redundantes nesse cenário. Revise os dois sentidos da nova migration. |
| Existe apenas `User` e o modelo espera `Users`. | A mudança de nome pode ser necessária. Revise a operação e suas dependências antes de aplicá-la. |
| Existem `User` e `Users`. | Descubra qual contém dados válidos e quais tabelas dependem de cada uma. Planeje a reconciliação antes de renomear ou excluir algo. |
| Bases compartilhadas foram criadas com versões diferentes da migration inicial. | Compare os esquemas por ambiente. Planeje uma correção compatível com os estados de partida e teste em cópias isoladas. |

### Duas verificações que se complementam

- **Atualização de uma base existente.** Em uma cópia de teste no estado anterior, aplique somente a mudança nova e confira a preservação dos dados e das chaves.
- **Criação desde o início.** Em uma base de teste vazia, execute a sequência versionada inteira e confirme que o resultado também contém `Users`, `Expenses` e `Tags` com os relacionamentos esperados.

O primeiro teste encontra problemas de atualização. O segundo encontra dependências de ajustes manuais que nunca foram registrados nos arquivos versionados.

Em uma base compartilhada, reescrever uma migration já aplicada pode criar resultados diferentes para o mesmo identificador. Uma migration corretiva versionada costuma preservar melhor o histórico.

## 17. Revisão de Up e Down

O método `Up` descreve como avançar um passo. `Down` descreve como voltar ao esquema anterior. Depois de remover uma operação redundante do primeiro, verifique se ainda existe uma operação inversa no segundo.

| Elemento | `Up` revisado | `Down` revisado |
|---|---|---|
| Tabela `Tags` | Criar | Remover |
| PK de `Tags` | Definir na criação | Desaparece com a tabela |
| FK de `Tags` para `Expenses` | Definir na criação | Desaparece com a tabela dependente |
| Índice de `Tags.ExpenseId` | Criar | Desaparece com a tabela |
| Tabela de usuários e FK anterior | Preservar | Preservar |

Se `Down` continuasse contendo uma operação para renomear `Users` de volta para `User`, reverter uma funcionalidade de tags poderia quebrar o acesso às contas.

No MySQL, ao remover `Tags`, os índices pertencentes a ela também são removidos. Não é necessário escrever um `DropIndex` separado para esse índice. Caso outra tabela venha a referenciar `Tags` no futuro, a ordem de remoção das dependências deverá ser revista.

**O que o rollback perde?** Após cadastrar duas tags na corrida, executar um `Down` que remova `Tags` apaga essas linhas. Reaplicar a migration recria a estrutura vazia. Para recuperar os dados antigos, seria necessário um mecanismo adicional de preservação ou restauração.

## 18. Migration consolidada após a revisão

A classe abaixo ilustra o arquivo principal. Ela reúne as operações mantidas pelo professor e usa como exemplo a sintaxe de identidade do provedor Pomelo para MySQL. O provedor, os nomes exatos e as anotações de versão não podem ser determinados apenas pela fala. Preserve os metadados, a estratégia de geração de chave e as configurações de charset que a ferramenta gerar para a sua solução.

```csharp
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CashFlow.Infrastructure.Migrations;

public partial class TagsIntoExpenses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tags",
            columns: table => new
            {
                Id = table.Column<long>(
                        type: "bigint", nullable: false)
                    .Annotation(
                        "MySql:ValueGenerationStrategy",
                        MySqlValueGenerationStrategy.IdentityColumn),

                Value = table.Column<int>(
                    type: "int", nullable: false),

                ExpenseId = table.Column<long>(
                    type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tags", tag => tag.Id);

                table.ForeignKey(
                    name: "FK_Tags_Expenses_ExpenseId",
                    column: tag => tag.ExpenseId,
                    principalTable: "Expenses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tags_ExpenseId",
            table: "Tags",
            column: "ExpenseId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Tags");
    }
}
```

O arquivo `.Designer.cs` acompanha a classe parcial. No projeto real, o nome da classe e o namespace precisam coincidir nas duas partes. A migration gerada já inclui esses detalhes.

### Exercício de leitura

Localize no código a linha que decide cada aspecto da tabela.

- O argumento `name: "Tags"` em `CreateTable` define o nome na operação de criação.
- `table.PrimaryKey` identifica cada ocorrência.
- `principalTable: "Expenses"` e `principalColumn: "Id"` definem o destino do vínculo.
- `ReferentialAction.Cascade` determina o efeito da exclusão da despesa.
- `column: "ExpenseId"` em `CreateIndex` informa a chave usada na busca.

O nome foi estabelecido no modelo por `ToTable` antes de gerar a migration. Alterar só a string do `CreateTable` sem atualizar o modelo poderia reproduzir a divergência que motivou esta aula.

## 19. Como inspecionar o SQL antes de aplicar

Este é um complemento à demonstração. Depois de revisar os métodos da migration, é possível pedir ao provedor o SQL do intervalo que interessa.

Primeiro, descubra como os identificadores aparecem no seu projeto.

```powershell
dotnet ef migrations list --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Se os nomes forem `InitialMigration` e `TagsIntoExpenses`, gere o script entre esses dois pontos.

```powershell
dotnet ef migrations script InitialMigration TagsIntoExpenses --project CashFlow.Infrastructure --startup-project CashFlow.API --output revisar-tags.sql
```

A migration inicial é o ponto de partida já aplicado. A de tags é o destino a alcançar. Ajuste os nomes se a listagem mostrar outra grafia. Gerar o arquivo permite inspecionar os comandos antes da aplicação.

No cenário do professor, procure a criação de `Tags`, a referência a `Expenses.Id`, o `ON DELETE CASCADE` e o índice de `ExpenseId`. Também podem aparecer operações de controle do histórico de migrations. Investigue uma eventual alteração de `Users` ou da FK de usuários antes de prosseguir.

## 20. Por que pressionar F5 foi suficiente?

O F5 do Visual Studio inicia o projeto configurado para depuração. No CashFlow, a API já executa uma rotina própria para aplicar migrations pendentes. Essa rotina foi construída na aula 155 e adaptada aos testes na aula 185.

### Recorte reconstruído de Program.cs

```csharp
app.MapControllers();

if (builder.Configuration.IsTestEnvironment() == false)
{
    await MigrateDatabase();
}

app.Run();

async Task MigrateDatabase()
{
    await using var scope = app.Services.CreateAsyncScope();

    await DatabaseMigration.MigrateDatabase(
        scope.ServiceProvider);
}
```

### Rotina na infraestrutura

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CashFlow.Infrastructure.DataAccess;

namespace CashFlow.Infrastructure.Migrations;

public static class DatabaseMigration
{
    public static async Task MigrateDatabase(
        IServiceProvider serviceProvider)
    {
        var context = serviceProvider
            .GetRequiredService<CashFlowDbContext>();

        await context.Database.MigrateAsync();
    }
}
```

A rotina cria um escopo de serviços para resolver o contexto e aguarda a atualização antes de encerrar o escopo. O método `IsTestEnvironment()` é uma extensão do projeto para identificar a configuração de testes em memória.

| Ação | Resultado esperado |
|---|---|
| Alterar uma classe de domínio | Modifica o modelo que a aplicação pode construir. |
| Executar `dotnet ef migrations add` | Gera os arquivos da alteração e atualiza o snapshot. |
| Iniciar essa API com a rotina habilitada | `MigrateAsync()` aplica migrations pendentes à base configurada. |
| Executar `dotnet ef database update` | Outra forma de aplicar migrations pela CLI. |
| Atualizar a árvore do Workbench | Recarrega a visualização do esquema. |

O professor usa a inicialização da API. A alternativa pela CLI, quando apropriada para o ambiente, seria a seguinte.

```powershell
dotnet ef database update --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Não é necessário aplicar a mesma migration por dois caminhos. Sempre confira a conexão e o ambiente selecionados antes de usar um comando que altere o banco.

### Observação sobre versões e produção

`MigrateAsync()` não transforma automaticamente toda mudança de propriedade em uma migration nova. A partir do EF Core 9, mudanças pendentes entre o modelo e a última migration podem gerar uma exceção ao tentar aplicar migrations. A versão da aula não é identificada na transcrição.

Para produção, considere scripts revisados ou bundles aplicados em uma etapa controlada da implantação. Isso permite examinar operações destrutivas e separar as permissões de alteração do esquema das permissões usadas pela aplicação em funcionamento.

## 21. Como confirmar o resultado no MySQL

Na demonstração, o professor atualiza o Workbench antes de iniciar a API e vê as tabelas de negócio `Users` e `Expenses`. Depois do F5, aguarda a abertura do Swagger, atualiza a lista e inspeciona `Tags` pela opção **Alter Table**.

Ele identifica `Id` como chave primária, `Value` como coluna da própria tabela e `ExpenseId` como chave estrangeira. As marcações visuais do Workbench ajudam, mas a definição da tabela fornece os detalhes necessários para conferir a direção da FK e a regra de exclusão.

### Complemento — inspeção com consultas de leitura

```sql
SELECT DATABASE() AS banco_atual;

SHOW TABLES;

SHOW CREATE TABLE `Tags`;
SHOW INDEX FROM `Tags`;

SHOW CREATE TABLE `Expenses`;

SELECT `MigrationId`, `ProductVersion`
FROM `__EFMigrationsHistory`
ORDER BY `MigrationId`;
```

Use a grafia real das tabelas na conexão selecionada. O nome da tabela de histórico acima é o padrão do EF Core e pode ser personalizado.

| Verificação | Evidência esperada |
|---|---|
| `SELECT DATABASE()` | Nome da base que a API deveria ter atualizado. |
| `SHOW TABLES` | `Tags` ao lado de `Expenses` e `Users`. |
| `SHOW CREATE TABLE Tags` | PK, três colunas, FK para `Expenses.Id` e ação de exclusão. |
| `SHOW INDEX FROM Tags` | Índice da PK e índice correspondente à FK. Para o índice comum, `Non_unique = 1`. |
| `SHOW CREATE TABLE Expenses` | A referência ao proprietário aponta para a tabela esperada. |
| Consulta ao histórico | Identificador da migration de tags registrado como aplicado. |

Se o Swagger abrir e `Tags` não aparecer, compare primeiro a base selecionada no Workbench com a configuração efetiva da API. Verifique se a rotina de migração foi executada, consulte os logs e veja o histórico. A abertura da interface HTTP, isoladamente, não confirma o esquema de uma conexão específica.

## 22. Por que a alteração de User não volta a aparecer?

Depois de conferir o banco, o professor interrompe a aplicação e registra no Git a alteração do contexto e os arquivos da migration de tags. Esse registro cria um ponto de comparação para o experimento que vem em seguida.

### O experimento temporário

1. O professor adiciona à classe `Expense` uma propriedade de texto chamada `Test`.
2. Gera outra migration, agora com o nome `Test`.
3. Abre o método `Up` e encontra apenas a adição da coluna em `Expenses`.
4. Desfaz a mudança temporária e remove os arquivos criados para a demonstração.

```csharp
// Propriedade temporária ilustrativa dentro de Expense.
public string Test { get; set; } = string.Empty;
```

```powershell
dotnet ef migrations add Test --project CashFlow.Infrastructure --startup-project CashFlow.API
```

O comando reproduz o experimento e é dispensável para concluir a aula. O professor não mostra a aplicação dessa migration temporária ao banco.

### O que mudou entre as duas gerações?

| Geração | Snapshot de entrada | Modelo atual | Diferenças relevantes |
|---|---|---|---|
| Migration de tags | `User` e `Expenses`, sem `Tags` | `Users`, `Expenses` e `Tags` | Renomeação aparente e tabela nova. |
| Migration temporária | `Users`, `Expenses` e `Tags` | Mesmo modelo acrescido de `Expense.Test` | Somente a coluna `Test`. |

Ao gerar a migration de tags, a ferramenta atualizou o snapshot com o modelo que já incluía `Users` no plural. O professor removeu operações redundantes dos métodos sem desfazer essa representação do modelo atual. Na geração seguinte, os nomes dos dois lados da comparação já coincidiam.

**O commit ajudou a isolar a experiência.** A atualização do snapshot durante a geração da migration explica o resultado técnico. Um commit, por si só, não modifica a comparação feita pelo EF Core.

## 23. Como desfazer o experimento sem deixar resíduos

Na gravação, o professor usa o controle de versão para desfazer alterações e exclui os arquivos temporários. Se você decidir reproduzir o exercício, confira também o snapshot. Apagar apenas os dois arquivos novos pode deixar `Test` registrado nele.

Para uma migration local que seja **a última, ainda não aplicada e não compartilhada**, a ferramenta oferece uma operação específica.

```powershell
dotnet ef migrations remove --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Antes de executar, confirme que a última migration realmente é `Test`. Esse comando age sobre a última migration do projeto. Quem não reproduziu o experimento poderia remover a própria migration de tags.

Depois de retirar a migration temporária, remova a propriedade de demonstração em `Expense` e confira o estado final.

- [ ] A classe `Expense` continua contendo `Tags` e não contém a propriedade temporária `Test`.
- [ ] Os arquivos da migration de tags permanecem no projeto.
- [ ] Os arquivos da migration `Test` foram removidos.
- [ ] O snapshot conserva `Users` e `Tags`, sem a coluna temporária.
- [ ] O contexto ainda mapeia `Tag` para `Tags`.

Em versões a partir do EF Core 8, uma verificação complementar compara o modelo atual com o snapshot.

```powershell
dotnet ef migrations has-pending-model-changes --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Esse comando não verifica se uma determinada base já recebeu todas as migrations. Para isso, consulte o histórico daquela base. Se a migration temporária tiver sido aplicada ou compartilhada, avalie o estado dos ambientes antes de planejar a reversão.

## 24. Diagnóstico rápido

| Sintoma | Hipótese a verificar | Próximo passo |
|---|---|---|
| A migration propõe `Tag` no singular. | O contexto usado em tempo de design não está aplicando `ToTable("Tags")`. | Confira o projeto de inicialização, o contexto e o tipo passado a `Entity<T>`. |
| A migration sugere renomear a tabela de usuários. | O snapshot anterior ainda representa `User`. | Compare snapshot anterior, migration inicial e `SHOW CREATE TABLE`. |
| O comando gera arquivos, mas `Tags` não aparece. | Apenas a geração foi concluída ou outra conexão foi usada. | Confira o histórico e a execução da rotina de aplicação. |
| O índice de `ExpenseId` existe, mas há classificações repetidas. | O índice é comum e aceita repetições. | Examine a regra de unicidade por despesa e valor. |
| A próxima migration quer remover uma coluna `Test` que nunca existiu no MySQL. | O snapshot reteve parte do experimento. | Compare os arquivos com o ponto anterior ao teste e reconcilie a última migration local. |
| A tabela existe, mas `expense.Tags` parece vazia. | Não há linhas gravadas ou a consulta não carregou a navegação. | Confira os vínculos por `ExpenseId` e revise a consulta. |

## 25. Exercícios de revisão

1. Se a classe `Tag` estiver em `Entities`, mas não for referenciada por nenhuma entidade ou configuração, o EF Core necessariamente a incluirá no modelo?
2. Antes da chamada a `ToTable`, que caminho permite descobrir `Tag` no CashFlow?
3. Se um contexto expuser `DbSet<Tag> Classificacoes` sem outro mapeamento, qual nome de tabela será esperado no cenário simples da aula?
4. Como manter o nome `Tags` sem declarar uma propriedade `DbSet<Tag>`?
5. Por que a ausência de `context.Tags` não constitui uma regra de autorização?
6. Quais são as funções de `--project` e `--startup-project` no comando mostrado?
7. Se `dotnet ef migrations add` terminou com sucesso, a tabela já existe na base da aplicação?
8. Qual é a diferença entre `CashFlowDbContextModelSnapshot.cs` e `__EFMigrationsHistory`?
9. Por que a nova migration propôs renomear `User` se o Workbench já mostrava `Users`?
10. Que evidências você procuraria antes de remover a renomeação e as alterações na FK?
11. A despesa 41 e a 42 têm a classificação Saúde. O que ocorre ao excluir fisicamente a 41 com a cascata configurada?
12. Por que um índice comum sobre `ExpenseId` permite tags repetidas? Qual par permitiria reforçar a unicidade?
13. Por que o `Down` da aula contém somente `DropTable("Tags")`?
14. O que acontecerá com os vínculos gravados se a tabela for removida e criada novamente?
15. Qual código explica a atualização do banco quando o professor inicia a API?
16. O que fez a migration `Test` propor apenas a nova coluna?
17. Qual é o risco de executar `migrations remove` sem ter reproduzido o experimento?
18. Uma aplicação sem mudanças pendentes de modelo pode estar conectada a um banco desatualizado? Explique.

<details>
<summary><strong>Gabarito comentado — 18 respostas</strong></summary>

1. **Não.** A pasta organiza o código. A inclusão depende de um caminho de descoberta ou de uma configuração do modelo.
2. **`CashFlowDbContext.Expenses` → `Expense.Tags` → entidade `Tag`.** A navegação leva a uma classe ainda não exposta em um conjunto próprio.
3. **`Classificacoes`.** Nesse cenário, a convenção usa o nome da propriedade de conjunto.
4. **`modelBuilder.Entity<Tag>().ToTable("Tags")`** dentro de `OnModelCreating`, com o tipo da entidade.
5. **O conjunto ainda pode ser obtido por `context.Set<Tag>()`.** A aplicação deve verificar o acesso à despesa e limitar as operações permitidas.
6. **Destino e inicialização.** `CashFlow.Infrastructure` recebe os arquivos e `CashFlow.API` fornece o projeto usado pelas ferramentas para criar e configurar o contexto.
7. **Ainda não há essa garantia.** O comando gera os arquivos. É preciso aplicar a migration ao banco desejado.
8. **O snapshot registra o modelo de referência no código.** A tabela de histórico registra quais migrations foram aplicadas a uma base específica.
9. **A comparação usou uma representação antiga.** A edição manual da migration inicial mudou as operações que criaram a tabela física, mas a diferença de nomes continuou aparecendo na comparação com o snapshot.
10. **Confira origem, destino e dependências.** Examine o nome físico, as definições das FKs, o histórico e a cadeia de criação de uma base nova. Em bases distintas, a operação pode ser necessária.
11. **As ocorrências que apontam para 41 desaparecem.** A classificação da 42 continua porque possui outro `ExpenseId`.
12. **O índice comum não exige valores únicos.** O par `(ExpenseId, Value)` com unicidade impediria repetir uma mesma opção na mesma despesa.
13. **A tabela contém a própria PK, a FK e o índice.** Ao excluir `Tags` no esquema mostrado, esses objetos são removidos com ela. As tabelas anteriores devem ser preservadas.
14. **Os registros são perdidos.** A criação restaura a estrutura. Os vínculos só voltam se houver restauração ou reinserção dos dados.
15. **A rotina `MigrateDatabase()` chama `Database.MigrateAsync()`.** A configuração de teste em memória pode impedir a execução desse caminho.
16. **O snapshot atualizado já continha `Users` e `Tags`.** A única diferença nova era `Expense.Test`. O commit serviu para separar o trabalho definitivo da experiência.
17. **Remover a migration errada.** O alvo é a última migration. Se `Test` não foi gerada, o alvo pode ser a migration definitiva de tags.
18. **Sim.** O modelo e o snapshot podem coincidir porque os arquivos foram gerados, enquanto o histórico da base ainda não contém a migration de tags.

</details>

## 26. Mapa mental e conclusão

```mermaid
mindmap
  root((Migration de tags))
    Modelo
      Expense.Tags
      Entidade Tag
      ToTable no plural
    Geração
      Infrastructure recebe arquivos
      API fornece configuração
      Comparação com snapshot
    Revisão
      Criar Tags
      FK para Expenses
      Cascade e índice
      Conferir User e Users
    Aplicação
      MigrateAsync
      Histórico da base
      Inspeção no MySQL
    Experimento
      Coluna Test
      Snapshot alinhado
      Limpeza dos arquivos temporários
```

A tabela `Tags` foi criada e conferida no ambiente mostrado pelo professor. A descoberta da entidade veio da navegação e a escolha do nome físico ficou explícita no contexto. A operação inesperada em `Users` revelou uma diferença entre o snapshot anterior e o esquema que a migration inicial editada havia produzido.

Ao revisar uma migration, pergunte **“qual estado este código pressupõe encontrar no banco?”** Aqui, o comando de renomeação pressupunha uma tabela `User`. Conferir a origem antes de executar evitou aplicar uma operação incompatível com a base de estudo.

Na próxima aula, o fluxo de cadastro deverá transformar as classificações recebidas em ocorrências vinculadas à despesa.

### Referências técnicas

- [EF Core — Tipos de entidade, descoberta e nomes de tabela](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types)
- [EF Core — Configuração do modelo e Fluent API](https://learn.microsoft.com/en-us/ef/core/modeling/)
- [EF Core — DbContext.Set()](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbcontext.set?view=efcore-10.0)
- [EF Core — Convenções de descoberta de relacionamentos](https://learn.microsoft.com/en-us/ef/core/modeling/relationships/conventions)
- [EF Core — Índices simples, compostos e únicos](https://learn.microsoft.com/en-us/ef/core/modeling/indexes)
- [EF Core — Exclusão em cascata](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete)
- [EF Core — Visão geral das migrations e comparação com o snapshot](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [EF Core — Gerenciamento de migrations e revisão do código gerado](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/managing)
- [EF Core — CLI do EF Core, projeto de destino e projeto de inicialização](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
- [EF Core — Aplicação de migrations e cuidados em produção](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)
- [EF Core — Tabela de histórico de migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table)
- [EF Core — Mudanças pendentes de modelo a partir do EF Core 9](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-9.0/breaking-changes)
- [MySQL — SHOW CREATE TABLE](https://dev.mysql.com/doc/refman/8.4/en/show-create-table.html)
- [MySQL — SHOW INDEX](https://dev.mysql.com/doc/refman/8.4/en/show-index.html)
- [MySQL — Restrições de chave estrangeira](https://dev.mysql.com/doc/refman/8.4/en/create-table-foreign-keys.html)
- [MySQL — DROP TABLE](https://dev.mysql.com/doc/refman/8.4/en/drop-table.html)
- [Pomelo — Geração de SQL para operações de migration no MySQL](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql/blob/main/src/EFCore.MySql/Migrations/MySqlMigrationsSqlGenerator.cs)
