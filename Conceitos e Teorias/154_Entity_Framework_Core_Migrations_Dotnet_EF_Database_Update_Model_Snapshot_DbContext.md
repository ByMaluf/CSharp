# Aula 154 — Entity Framework Core: Migrations, dotnet ef, Database Update e evolução do esquema

> **Objetivo:** compreender como o Entity Framework Core transforma alterações no modelo de entidades em migrations versionadas, como utilizar a CLI em soluções com múltiplos projetos e como aplicar as alterações ao banco de dados MySQL.
>
> **Pré-requisito:** [Aula 153 — Entidade User, UserIdentifier, Roles e relacionamento 1:N](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md).
>
> **Fonte:** transcrição de 15min46s, lida integralmente do arquivo fornecido. O professor instala as ferramentas dotnet ef, gera a primeira migration, corrige a ausência de Microsoft.EntityFrameworkCore.Design no projeto de inicialização, aplica a migration a um banco vazio e verifica as tabelas pelo MySQL Workbench. Ao final, explica a descoberta de entidades pelo DbContext e demonstra conceitualmente uma entidade Investment, removida antes de encerrar a aula.
>
> **Fidelidade:** o nome exato da migration e a grafia completa dos caminhos não são visualmente verificáveis. Os comandos são reconstruídos com InitialMigration, CashFlow.Infrastructure e CashFlow.API, coerentes com a narração. A versão dos pacotes, o provider MySQL exato e o código SQL completo não são informados. A explicação sobre os arquivos Designer, Up, Down, Model Snapshot, segurança de dados e restrições é aprofundamento técnico, não transcrição literal. O banco da demonstração foi apagado previamente; não houve migração de dados existentes.

## 1. Por que utilizar migrations?

Na aula anterior, a entidade User foi criada e a entidade Expense recebeu duas propriedades para representar seu relacionamento com o usuário:

```csharp
public long UserId { get; set; }
public User User { get; set; } = default!;
```

Alterar as classes C# não atualiza automaticamente o esquema do banco.

O projeto agora precisa de uma tabela para usuários e de uma coluna de chave estrangeira na tabela de despesas. Antes, o professor havia criado a estrutura de despesas manualmente. Nesta aula, apresenta a alternativa de gerar alterações de esquema utilizando EF Core Migrations.

Uma migration representa um conjunto de operações que permite evoluir o esquema de banco de dados de acordo com o modelo da aplicação.

| Elemento | Responsabilidade |
|---|---|
| Entidades C# | Representar conceitos e propriedades do domínio |
| Modelo EF Core | Definir como entidades, propriedades e relacionamentos são persistidos |
| Migration | Registrar operações de alteração do esquema |
| Banco MySQL | Armazenar fisicamente os dados e aplicar as restrições |

A principal vantagem é versionar a evolução do esquema junto com o código, tornando possível reproduzir mudanças em outros ambientes.

## 2. Fluxo fundamental: gerar não é aplicar

```text
Alteração no modelo de entidades
              |
              v
dotnet ef migrations add
              |
              v
Arquivos de migration + snapshot
              |
              | Revisar e versionar
              v
dotnet ef database update
              |
              v
Banco de dados atualizado
              |
              v
Histórico das migrations aplicadas
```

O comando migrations add gera código no projeto. O comando database update conecta-se ao banco configurado e aplica as migrations necessárias.

Build bem-sucedido não significa que uma migration tenha sido criada ou aplicada com sucesso. A compilação é somente uma etapa do processo.

## 3. Preparar o terminal e instalar a CLI

O professor abre a pasta source do CashFlow no Windows Explorer, digita cmd na barra de endereços e pressiona Enter. Dessa maneira, o terminal inicia no diretório que contém os projetos da solução.

Estrutura ilustrativa:

```text
CashFlow/
└── source/
    ├── CashFlow.API/
    ├── CashFlow.Application/
    ├── CashFlow.Communication/
    ├── CashFlow.Domain/
    ├── CashFlow.Exception/
    └── CashFlow.Infrastructure/
```

O comando dir permite conferir a localização, e cls limpa a tela do terminal. Tab ajuda a completar os nomes das pastas.

Na primeira utilização, o professor instala a ferramenta global do EF Core:

```sh
dotnet tool install --global dotnet-ef
```

dotnet-ef é uma ferramenta .NET que disponibiliza os comandos dotnet ef.

A opção --global instala a ferramenta para o usuário do sistema operacional, permitindo reutilizá-la em projetos diferentes, desde que esteja acessível no PATH.

### Complemento: versão e instalação existente

O professor explica que não é necessário reinstalar a ferramenta a cada projeto. Entretanto, uma instalação global pode precisar ser atualizada ou ajustada à versão do EF Core utilizada.

```sh
dotnet ef --version
dotnet tool list --global
```

Esses comandos complementares ajudam a verificar a instalação. Para atualizar uma ferramenta global já instalada:

```sh
dotnet tool update --global dotnet-ef
```

Não atualizar automaticamente para a versão mais recente sem conferir a compatibilidade com os pacotes EF Core e o provider MySQL da solução. Em projetos de equipe, uma ferramenta local fixada em um manifesto também pode ser uma alternativa reproduzível.

A versão instalada na gravação não é narrada.

## 4. Criar a primeira migration

A partir da pasta source, a reconstrução do comando demonstrado é:

```sh
dotnet ef migrations add InitialMigration --project CashFlow.Infrastructure --startup-project CashFlow.API
```

| Parte | Significado |
|---|---|
| dotnet ef | Aciona as ferramentas do EF Core |
| migrations add | Gera uma migration |
| InitialMigration | Nome descritivo da alteração |
| --project | Projeto de destino da migration |
| --startup-project | Projeto executado pelas ferramentas em tempo de design |

O nome InitialMigration é ilustrativo: a fala alterna singular e plural, e não é possível conferir o texto na tela.

### Por que dois projetos?

No CashFlow, o CashFlowDbContext está em Infrastructure, enquanto API é o projeto executável que contém a composição de serviços e as configurações usadas pela aplicação.

```text
CashFlow.Infrastructure
    ├── CashFlowDbContext
    └── Migrations

CashFlow.API
    ├── Program.cs
    ├── Configuração
    └── Injeção de dependência
```

No cenário demonstrado, Infrastructure é o projeto de destino; API é o projeto de inicialização.

As ferramentas precisam obter uma instância do DbContext em tempo de design para construir o modelo e gerar as operações. Frequentemente utilizam os serviços configurados pelo projeto executável.

--project não significa necessariamente que o DbContext sempre precise estar nesse projeto: projetos separados de migrations podem ser configurados. O professor utiliza a estrutura mais direta para sua solução.

Como complemento, caso existam vários DbContexts, o parâmetro --context permite escolher qual será utilizado.

## 5. Erro de dependência: Microsoft.EntityFrameworkCore.Design

Na primeira tentativa, a compilação termina com sucesso, mas a geração da migration falha porque o projeto de inicialização CashFlow.API não possui a referência de design exigida pelas ferramentas.

O professor copia o nome do pacote, abre Manage NuGet Packages no projeto API, seleciona Browse e instala:

```text
Microsoft.EntityFrameworkCore.Design
```

Depois, volta ao terminal, utiliza a seta para cima para recuperar o comando anterior e repete migrations add.

Dessa vez, a operação termina com a indicação Done.

### Entender a diferença entre ferramenta e pacote

| Componente | Função |
|---|---|
| dotnet-ef | Ferramenta de linha de comando |
| Microsoft.EntityFrameworkCore.Design | Serviços de design usados na geração de migrations e outras operações de tooling |
| EF Core runtime | Operações de mapeamento, consultas e persistência durante a execução |
| Provider MySQL | Integração com o banco MySQL e geração de operações específicas |

Instalar a CLI não substitui as dependências necessárias ao projeto.

Como complemento, a instalação do pacote também pode ser feita pelo CLI, na pasta source:

```sh
dotnet add CashFlow.API package Microsoft.EntityFrameworkCore.Design --version VERSAO_COMPATIVEL
```

Substitua VERSAO_COMPATIVEL pela versão correspondente às dependências EF Core da solução. Não execute o exemplo com o marcador literal.

O professor utiliza a interface do Visual Studio, não esse comando complementar.

## 6. Arquivos de migration gerados

Após o comando terminar, o professor expande Infrastructure e observa a pasta Migrations.

A narração menciona dois arquivos visíveis. A estrutura típica do EF Core inclui um arquivo principal, um arquivo Designer associado (que pode aparecer aninhado no Visual Studio) e um Model Snapshot compartilhado pelo contexto.

```text
Migrations/
├── <timestamp>_InitialMigration.cs
├── <timestamp>_InitialMigration.Designer.cs
└── CashFlowDbContextModelSnapshot.cs
```

Os nomes acima são exemplos, não uma inspeção dos arquivos exatos.

### Arquivo principal: Up e Down

Uma migration normalmente possui dois métodos:

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    // Operações para evoluir o esquema.
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    // Operações para reverter a evolução do esquema.
}
```

Up representa a aplicação da alteração. Down representa as operações de reversão previstas.

O professor abre a migration e observa as operações de criação de tabelas. O código mostra Id do tipo long, não anulável, com chave primária e geração de valor conforme a configuração do provider, e propriedades do usuário como Name, Email, Password e UserIdentifier. A criação da tabela de despesas também está presente.

Uma coluna de identidade ou autoincremento e uma chave primária não são exatamente o mesmo conceito: a primeira descreve geração de valores; a segunda identifica unicamente registros.

### Designer e Model Snapshot

O arquivo Designer contém metadados e o modelo de destino associado à migration. O Model Snapshot registra o estado do modelo representado pelas migrations.

Ao gerar uma nova migration, o EF Core compara o modelo atual com o snapshot anterior, e não simplesmente com todas as tabelas existentes no banco.

O snapshot é atualizado quando novas migrations são geradas. As migrations anteriores normalmente permanecem no histórico do projeto.

Não excluir arbitrariamente esses arquivos. Eles ajudam a manter a sequência de alterações reproduzível. Versioná-los junto com o código que modificou o modelo.

### Revisar a migration

O professor recomenda abrir o arquivo gerado e conferir se as operações fazem sentido.

O EF Core pode gerar operações que precisam de revisão, por exemplo, remover uma coluna quando o desenvolvedor pretendia renomeá-la. Também pode ser necessário incluir SQL ou etapas de transformação de dados.

Editar migrations é possível, mas deve ser feito cuidadosamente, especialmente antes de aplicá-las em ambientes compartilhados. Não reescrever silenciosamente migrations já aplicadas.

## 7. Aplicar a migration ao banco MySQL

O professor informa que apagou o esquema anterior do banco de estudo para testar a criação a partir de um estado vazio.

Ao tentar atualizar o banco, inicialmente recebe um erro indicando que nenhum projeto foi encontrado. Na segunda tentativa, indica Infrastructure, mas não fornece API como projeto de inicialização. As ferramentas reclamam novamente do pacote Design, pois Infrastructure passou a ser o projeto de inicialização selecionado.

O comando final reconstruído é:

```sh
dotnet ef database update --project CashFlow.Infrastructure --startup-project CashFlow.API
```

Após o build, a operação termina com sucesso.

### Resultado observado

No MySQL Workbench, o professor seleciona Refresh All. O esquema CashFlowDB passa a aparecer, com tabelas de usuário e despesa e a tabela de histórico das migrations.

O professor explica que o nome do banco vem da configuração de conexão em appsettings.Development.json.

A grafia do arquivo é normalizada a partir da narração. O conteúdo completo da connection string não é informado.

A ferramenta utiliza a configuração do DbContext obtida em tempo de design. O ambiente de configuração efetivamente selecionado depende do host e das opções de execução; não presumir que toda execução da CLI utilizará Development.

### Cuidado com o banco de destino

Conferir servidor, banco, ambiente e permissões antes de aplicar alterações. Nunca incluir credenciais reais em exemplos ou commits.

O sucesso da demonstração refere-se a um banco vazio. Se a tabela Expenses já existir sem histórico de migrations, uma migration inicial que tente criá-la novamente pode falhar.

Não apagar bancos existentes como procedimento padrão. Para dados reais, preparar backup, estratégia de adoção de migrations e plano de migração dos registros. A introdução de UserId obrigatório exige decidir como associar despesas antigas a usuários legítimos.

## 8. Modelo criado e relacionamento 1:N

Na demonstração, o professor verifica a presença das seguintes propriedades na tabela de usuário:

- Id, Name, Email, Password, UserIdentifier e Role.

Na tabela de despesas, verifica:

- Id, Title, Description, Date, Amount, PaymentType e UserId.

Estrutura conceitual:

```text
User
  Id (PK, long)
  Name
  Email
  Password
  UserIdentifier (Guid)
  Role
       |
       | 1
       |
       | N
Expense
  Id (PK)
  Title
  Description
  Date
  Amount
  PaymentType
  UserId (FK)
```

A chave estrangeira UserId representa a associação com a chave primária de User. A propriedade de navegação User, no código C#, representa a entidade relacionada e não se torna necessariamente uma coluna adicional.

O professor confirma a existência das colunas e tabelas, mas a narração não registra uma inspeção detalhada de todos os índices, tipos SQL, nomes de constraints e regras de exclusão. Esses detalhes devem ser conferidos na migration gerada e no esquema efetivo.

Não presumir que UserIdentifier ou Email possuam índices únicos apenas porque essas propriedades existem.

## 9. Histórico das migrations

O professor chama atenção para a tabela de histórico criada pelo EF Core. O nome padrão usual é:

```text
__EFMigrationsHistory
```

Ela registra as migrations aplicadas, incluindo o identificador da migration e a versão de produto do EF Core.

Exemplo ilustrativo:

| MigrationId | ProductVersion |
|---|---|
| 20240304100000_InitialMigration | versão utilizada |
| 20240305110000_AddInvestments | versão utilizada |

A segunda migration é fictícia e não foi aplicada na aula.

O EF Core utiliza esse histórico para identificar quais migrations já estão registradas no banco. Em condições normais, executar database update novamente não repete as migrations já aplicadas.

```text
Migrations no projeto: A, B, C
Histórico no banco:    A, B
                         |
                         v
database update aplica C
```

Não confundir essa tabela com o Model Snapshot: o snapshot está no código e serve à geração de migrations; a tabela de histórico está no banco e registra a aplicação.

O histórico não garante, sozinho, que ninguém tenha alterado manualmente as tabelas. Divergências entre o esquema real e o histórico continuam possíveis.

Apagar a tabela de histórico sem um procedimento de recuperação pode fazer com que o EF Core tente aplicar migrations já executadas, causando conflitos ou falhas.

## 10. Como o DbContext descobre as entidades?

O professor mostra que o CashFlowDbContext possui somente o DbSet de despesas naquele momento.

Representação ilustrativa:

```csharp
public DbSet<Expense> Expenses { get; set; } = default!;
```

Mesmo sem um DbSet<User> explícito, User passa a integrar o modelo, porque Expense possui uma propriedade de navegação User que permite ao EF Core descobrir a entidade relacionada.

```text
CashFlowDbContext
    |
    +-- DbSet<Expense>
            |
            +-- Navegação User
                    |
                    +-- Entidade User descoberta
```

Isso explica a criação das duas tabelas.

### Exemplo temporário de Investment

O professor cria uma entidade de investimento apenas para demonstrar a descoberta de tipos:

```csharp
public class Investment
{
    public long Id { get; set; }
}
```

A grafia singular Investment é uma reconstrução didática. Criar uma classe isolada no projeto Domain não significa que ela será automaticamente mapeada pelo EF Core.

Como essa entidade não possui relação com as entidades já descobertas, o professor demonstra que poderia registrá-la no DbContext:

```csharp
public DbSet<Investment> Investments { get; set; } = default!;
```

Depois, uma migration poderia representar a nova tabela. Exemplo de comando complementar:

```sh
dotnet ef migrations add AddInvestments --project CashFlow.Infrastructure --startup-project CashFlow.API
```

O professor descreve esse cenário, mas remove o código temporário ao final. Não gera nem aplica uma migration de investimentos nesta aula.

### Outras formas de inclusão no modelo

DbSet não é a única maneira de registrar uma entidade. O EF Core também pode descobri-la por navegações ou configuração explícita em OnModelCreating:

```csharp
modelBuilder.Entity<Investment>();
```

Esse fragmento é complementar, não código adicionado pelo professor.

Portanto, o ponto fundamental é a participação do tipo no modelo EF Core. Nem toda classe de domínio é uma entidade persistida.

## 11. Evolução contínua e comandos auxiliares

O professor explica que, ao modificar o modelo, deve-se gerar uma migration correspondente. Na próxima aula, pretende automatizar a aplicação das migrations.

A precisão técnica é que uma mudança em métodos ou regras C# que não altera o modelo persistido não exige necessariamente uma migration.

| Comando complementar | Finalidade |
|---|---|
| dotnet ef migrations list | Listar migrations conhecidas |
| dotnet ef migrations remove | Remover a última migration, observando seu estado de aplicação |
| dotnet ef migrations script | Gerar SQL de migrations para revisão ou implantação |
| dotnet ef database update NomeDaMigration | Atualizar ou reverter até uma migration especificada |

Em uma solução com múltiplos projetos, acrescentar os parâmetros --project e --startup-project adequados a esses comandos.

A mensagem Done exibida pelo professor menciona migrations remove. A remoção de uma migration aplicada exige cuidado; não se deve utilizá-la para apagar indiscriminadamente parte do histórico.

Reverter o esquema pode destruir dados, por exemplo, quando Down remove uma tabela ou coluna. Uma migration reversível em termos de esquema não implica recuperação automática dos dados perdidos.

Em ambientes de produção, considerar scripts revisados, backups, permissões controladas e coordenação da implantação. Automatizar a aplicação não elimina a necessidade de revisar alterações.

## 12. Aplicação além do CashFlow

Considere uma API de tarefas que começa com Task e posteriormente ganha usuários e categorias.

O fluxo de trabalho pode ser o mesmo:

1. Alterar o modelo de entidades e sua configuração.
2. Gerar uma migration com nome descritivo.
3. Revisar Up, Down e possíveis transformações de dados.
4. Testar em um banco de desenvolvimento.
5. Versionar os arquivos junto com o código.
6. Aplicar as migrations conforme o processo de implantação.

O conceito não depende de MySQL. Providers relacionais diferentes, como PostgreSQL e SQL Server, podem gerar tipos e operações de esquema específicos.

### Exercícios de fixação

1. Explique a diferença entre migrations add e database update.
2. Identifique o projeto de destino e o projeto de inicialização em uma solução com API e Infrastructure.
3. Explique por que dotnet-ef e Microsoft.EntityFrameworkCore.Design são componentes distintos.
4. Diferencie o Model Snapshot da tabela __EFMigrationsHistory.
5. Descreva como User foi descoberto sem um DbSet explícito.
6. Explique por que adicionar uma classe isolada não garante a criação de uma tabela.
7. Planeje a introdução de uma chave estrangeira obrigatória em uma tabela com registros existentes, sem apagar os dados.
8. Em um banco de estudo vazio, revise a migration gerada, aplique-a e confira a estrutura pelo cliente de banco.

**Respostas orientadoras:** migrations add gera arquivos, database update aplica operações; o projeto de destino recebe os arquivos e o startup fornece o ambiente de design; snapshot registra o modelo anterior, enquanto o histórico registra migrations aplicadas; navegações podem incluir entidades relacionadas no modelo; classes isoladas precisam ser descobertas ou registradas; dados existentes exigem uma estratégia explícita de associação e migração.

## 13. Resultado da aula e referências

O professor conclui a geração e aplicação da primeira migration, verificando o banco recriado no MySQL Workbench. Nenhuma migration de Investment permanece no projeto. A automação do database update fica para a próxima aula.

Referências opcionais para aprofundamento:

- Visão geral de migrations: https://learn.microsoft.com/ef/core/managing-schemas/migrations/
- CLI do EF Core: https://learn.microsoft.com/ef/core/cli/dotnet
- Gerenciamento de migrations: https://learn.microsoft.com/ef/core/managing-schemas/migrations/managing
- Aplicação de migrations: https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying
- Criação de DbContext em tempo de design: https://learn.microsoft.com/ef/core/cli/dbcontext-creation

**Conclusão:** migrations permitem transformar alterações do modelo persistido em operações versionadas de evolução do esquema. A geração depende da configuração do DbContext e a aplicação depende do banco de destino e do histórico de migrations. O conhecimento é transferível para outros projetos e bancos relacionais, desde que sejam respeitadas as particularidades dos providers e os cuidados com dados existentes.
