# Aula 153 — Entidade User, UserIdentifier, GUID, Roles e relacionamento One-to-Many

> **Objetivo:** compreender a modelagem de usuários, distinguir identidade persistente de dados de cadastro mutáveis, preparar a autorização por papéis e modelar um relacionamento obrigatório entre entidades.
>
> **Pré-requisito:** [Aula 152 — Introdução ao módulo de usuários, segurança e testes](152_Introducao_Modulo_Usuarios_Seguranca_JWT_Relacionamentos_Testes.md).
>
> **Fonte:** transcrição de 10min33s, lida integralmente do arquivo fornecido. O professor cria a entidade User no Domain, inclui UserIdentifier do tipo Guid e Role do tipo string, apresenta constantes de Roles na pasta Enums e acrescenta UserId e User à entidade Expense.
>
> **Fidelidade:** a narração não lê integralmente o código gerado pelo IDE nem os nomes e valores exatos das constantes. A grafia de Role, os inicializadores de strings e as constantes ADMIN e TEAM_MEMBER nos exemplos são reconstruções convencionais. Não houve execução da API, migration, geração de JWT ou cadastro de usuário demonstrado. As correções sobre GUID, null-forgiving, segurança e convenções do EF Core são complementos técnicos identificados.

## 1. Evolução do domínio

Na aula anterior, o professor anunciou que cada usuário poderá possuir várias despesas. Nesta aula, começa a preparar o modelo de domínio para esse requisito.

A entidade User representa a pessoa cadastrada na aplicação. A entidade Expense já existente passará a possuir informações que permitam associá-la a um usuário.

A criação dessas classes constitui uma etapa de modelagem. Não cria automaticamente endpoints, não autentica usuários e não altera por si só o esquema do banco de dados existente.

Estrutura ilustrativa:

```text
CashFlow.Domain/
├── Entities/
│   ├── Expense.cs
│   └── User.cs
└── Enums/
    └── Roles.cs
```

O professor adiciona uma classe User na pasta de entidades do projeto Domain. A transcrição registra "Edits", expressão interpretada como Entities pelo contexto. Altera internal para public, remove usings desnecessários com Ctrl+R, Ctrl+G no Visual Studio e salva as alterações.

## 2. A entidade User

O professor define seis propriedades: identificador numérico, nome, e-mail, senha, identificador GUID e papel de autorização.

Uma reconstrução didática da classe é:

```csharp
namespace CashFlow.Domain.Entities;

public class User
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public Guid UserIdentifier { get; set; }
    public string Role { get; set; } = string.Empty;
}
```

A propriedade Role é narrada como "regra", mas a explicação subsequente sobre cargos e a classe Roles indicam que se trata de um papel de autorização. O inicializador de Role não é confirmado na narração. A classe acima exemplifica a estrutura sem definir uma permissão inicial.

| Propriedade | Tipo | Responsabilidade |
|---|---|---|
| Id | long | Identificador utilizado na persistência |
| Name | string | Nome do usuário |
| Email | string | Endereço de e-mail |
| Password | string | Propriedade relacionada à credencial |
| UserIdentifier | Guid | Identidade estável a ser utilizada nos tokens |
| Role | string | Papel de autorização |

O professor utiliza long, como já havia feito na entidade Expense. Não inclui uma propriedade para confirmação de e-mail. Isso não equivale a definir se a aplicação verificará a titularidade do e-mail futuramente.

### Inicialização de strings e nulabilidade

Quando nullable reference types estão habilitados, o compilador pode emitir CS8618 caso uma propriedade de referência não anulável não receba um valor inicial.

```csharp
public string Name { get; set; } = string.Empty;
```

O inicializador atribui uma string vazia ao construir o objeto, evitando esse aviso.

Uma string vazia não é null, mas também não é necessariamente um nome válido. A inicialização não substitui validação de regras de negócio.

Complemento de segurança: o nome Password não determina como a senha é armazenada. A aula não implementa o armazenamento de senhas. Uma implementação segura deve guardar um hash de senha apropriado, nunca a senha em texto puro, nem expor a credencial ou o hash em DTOs de resposta.

## 3. Por que existem Id e UserIdentifier?

O professor utiliza dois identificadores com finalidades distintas.

| Aspecto | Id | UserIdentifier |
|---|---|---|
| Tipo | long | Guid |
| Papel no modelo | Identificador de persistência e relacionamento | Identificador estável do usuário no token |
| Geração | Conforme a configuração de persistência | Regra de cadastro anunciada |
| Exemplo | 42 | 11d0fd69-8375-4a4e-a71c-b95a1e093ff1 |

O módulo pretende gerar UserIdentifier no registro do usuário e mantê-lo inalterado mesmo quando seus dados de perfil mudarem.

### GUID

Guid é um tipo de valor do .NET que representa um identificador de 128 bits. Pode ser utilizado para gerar identificadores com probabilidade extremamente baixa de colisão.

Exemplo complementar da geração anunciada:

```csharp
var identifier = Guid.NewGuid();
```

O professor não executa esse código na aula. Explica que a geração ocorrerá na regra de cadastro futuramente.

A simples declaração de uma propriedade Guid não gera automaticamente um identificador aleatório:

```csharp
var user = new User();

// Antes de atribuir um valor, UserIdentifier é Guid.Empty.
bool isEmpty = user.UserIdentifier == Guid.Empty;
```

### Precisão técnica

GUID não significa garantia matemática absoluta de unicidade. Quando a unicidade é um requisito persistente, o banco deve impor a restrição adequada.

Também não é obrigatório que toda aplicação tenha dois identificadores. Um Id numérico estável pode identificar o usuário em um token, desde que a arquitetura e os requisitos permitam. O professor escolhe um GUID separado para distinguir a identidade utilizada externamente da chave numérica de persistência.

Um GUID não é uma senha, não concede autorização e não deve ser considerado um segredo. Conhecer um identificador não comprova identidade.

## 4. Por que não identificar o usuário pelo e-mail dentro do JWT?

Esta é a principal justificativa arquitetural apresentada na aula.

O professor explica que, quando o usuário se cadastrar ou efetuar login, o sistema deverá gerar um token e retorná-lo ao aplicativo cliente.

O aplicativo enviará o token nas requisições posteriores. A API precisará descobrir a identidade associada a esse token para executar operações, como registrar uma despesa.

### Cenário problemático: e-mail utilizado como identidade

Considere um usuário cujo e-mail inicial seja ana@exemplo.invalid.

1. O usuário faz login.
2. A API emite um token contendo o e-mail inicial.
3. O usuário altera seu perfil, inclusive o e-mail, para novo@exemplo.invalid.
4. O aplicativo continua utilizando o token já emitido.
5. A API procura o usuário pelo e-mail antigo e pode não encontrá-lo.

```text
Login
  |
  v
Token: email antigo
  |
  v
Atualização do perfil
  |
  +-- Banco: email novo
  +-- Token: email antigo
  |
  v
Nova requisição -> busca pelo email antigo -> possível falha
```

Os endereços são fictícios. O problema ocorre quando o sistema utiliza exclusivamente o valor antigo da claim de e-mail para localizar a identidade atual.

Alterar um registro no banco não altera automaticamente um token já emitido. Dependendo da estratégia de validação e consulta, o token pode continuar criptograficamente válido, mas conter informações desatualizadas.

### Solução proposta pelo professor

Utilizar UserIdentifier como identificador persistente e preservar seu valor ao atualizar o perfil.

```text
Antes da alteração
  Nome: Ana
  Email: ana@exemplo.invalid
  UserIdentifier: GUID-X

Depois da alteração
  Nome: Ana Silva
  Email: novo@exemplo.invalid
  UserIdentifier: GUID-X
```

O token continua associado à mesma identidade, independentemente da alteração de nome ou e-mail.

### Complemento: estabilidade e segurança da identidade

JWT é um formato de token que pode conter claims. Uma claim frequentemente utilizada para representar o sujeito é sub (subject), embora a aula ainda não especifique qual nome de claim o curso adotará.

É possível incluir e-mail como informação auxiliar; o problema não é sua mera presença no token, mas depender dele como identificador permanente quando pode mudar.

A estabilidade de UserIdentifier precisa ser garantida pelo fluxo de atualização. Na classe demonstrada, o setter público não impede alterações:

```csharp
public Guid UserIdentifier { get; set; }
```

A regra de negócio deve gerar o valor no cadastro e não permitir que atualizações comuns o substituam. Um setter restrito, construtor ou método de domínio são alternativas de design, não mudanças realizadas pelo professor.

A validação de assinatura, expiração, emissor e demais requisitos do token continua necessária. O identificador não substitui a autenticação.

## 5. Role: autorização por papéis

O professor adiciona uma propriedade string para representar o papel do usuário. Pretende demonstrar endpoints restritos a administradores e outros acessíveis aos usuários autorizados de forma mais ampla.

Os dois papéis anunciados são administrador e membro do time.

Role significa papel ou função. Em sistemas de autorização, pode representar um agrupamento de permissões.

| Papel ilustrativo | Exemplo de política futura |
|---|---|
| Administrador | Acesso a operações administrativas |
| Membro do time | Acesso às operações comuns permitidas |

A aula não define a lista efetiva de endpoints, nem quais permissões cada papel possuirá.

### Autenticação versus autorização

Autenticação responde: quem é o usuário?

Autorização responde: o que esse usuário pode fazer?

Uma pessoa pode possuir um token válido e mesmo assim não estar autorizada a executar uma operação administrativa.

A abordagem baseada em papéis é conhecida como Role-Based Access Control (RBAC).

Exemplo complementar de sintaxe no ASP.NET Core:

```csharp
[Authorize(Roles = Roles.ADMIN)]
```

Esse fragmento pressupõe a configuração adequada da autenticação, da autorização e do mapeamento da claim de papel. Não foi implementado nesta aula.

O papel não deve ser aceito livremente de um request de cadastro, pois permitir que o cliente escolha ser administrador pode causar elevação de privilégios.

Em tokens que carregam informações de autorização, alterações de papel no banco podem não se refletir imediatamente nos tokens já emitidos. A estratégia de expiração ou revalidação será relevante ao projetar esse mecanismo.

## 6. Classe Roles, constantes e hardcode

O professor cria ou apresenta uma classe Roles dentro da pasta Enums contendo constantes para os dois papéis. Apesar de estar na pasta Enums, o recurso descrito é uma classe com constantes, não um enum C#.

Exemplo reconstruído:

```csharp
namespace CashFlow.Domain.Enums;

public static class Roles
{
    public const string ADMIN = "Admin";
    public const string TEAM_MEMBER = "TeamMember";
}
```

Os nomes e valores exatos não são lidos na gravação. A classe estática e os identificadores acima são escolhas ilustrativas que precisam ser confirmadas nas aulas posteriores.

Uma constante const possui valor definido em tempo de compilação. Constantes de classe são implicitamente estáticas e podem ser acessadas pelo nome do tipo.

```csharp
string role = Roles.TEAM_MEMBER;
```

### Por que evitar strings repetidas?

Compare:

```csharp
if (user.Role == "Admin")
{
    // Operação administrativa
}
```

Com:

```csharp
if (user.Role == Roles.ADMIN)
{
    // Operação administrativa
}
```

A segunda forma reduz a repetição de literais, melhora a consistência e facilita localizar usos do conceito.

Um erro de digitação em um identificador de constante tende a ser detectado na compilação. Um erro em uma string literal pode passar despercebido e resultar em uma comparação que nunca é verdadeira.

Centralizar constantes não significa que qualquer string de Role será automaticamente válida. A aplicação ainda deve controlar os valores aceitos, a atribuição de papéis e a consistência com dados persistidos e tokens.

## 7. Relacionamentos entre entidades

O professor consulta a documentação da Microsoft sobre relacionamentos no Entity Framework Core e apresenta três categorias:

| Cardinalidade | Significado | Exemplo ilustrativo |
|---|---|---|
| 1:1 | Um para um | Conta e perfil exclusivo |
| 1:N | Um para muitos | Usuário e despesas |
| N:N | Muitos para muitos | Alunos e disciplinas |

O CashFlow utilizará um relacionamento 1:N.

O exemplo da documentação utiliza Blog e Post. O professor compara Blog à entidade User e Post à entidade Expense.

### Principal e dependente

No relacionamento proposto:

- User é a entidade principal (principal/parent).
- Expense é a entidade dependente (dependent).
- Uma despesa deve possuir um usuário associado.
- Um usuário pode possuir zero ou muitas despesas.

```text
Users                        Expenses
+----------------+           +----------------+
| Id (PK)        |  1 --- N  | Id (PK)        |
| UserIdentifier |           | UserId (FK)    |
| ...            |           | ...            |
+----------------+           +----------------+
```

A chave estrangeira referencia a chave primária numérica do usuário. O UserIdentifier utilizado nos tokens não é a chave estrangeira escolhida pelo professor.

## 8. Alterar a entidade Expense

O professor acrescenta duas propriedades ao final da entidade Expense:

```csharp
public long UserId { get; set; }
public User User { get; set; } = default!;
```

Essas linhas correspondem à alteração narrada. As propriedades anteriores da despesa são preservadas.

| Propriedade | Responsabilidade |
|---|---|
| UserId | Valor da chave estrangeira |
| User | Propriedade de navegação de referência |

UserId armazena o identificador do usuário associado. User representa a referência ao objeto User no modelo orientado a objetos.

### Exemplo de dados relacionais

Users:

| Id | Name |
|---:|---|
| 1 | Ana |
| 2 | Bruno |

Expenses:

| Id | Title | UserId |
|---:|---|---:|
| 101 | Aluguel | 1 |
| 102 | Transporte | 1 |
| 103 | Alimentação | 2 |

Os registros são ilustrativos. Não representam dados reais do curso.

### Coleção no lado principal

O professor explica que uma coleção de despesas na entidade User é opcional para o modelo proposto.

Exemplo complementar de navegação inversa, não adicionado na gravação:

```csharp
public ICollection<Expense> Expenses { get; set; }
    = new List<Expense>();
```

Essa propriedade permitiria navegar de um objeto User para uma coleção de despesas, quando os dados correspondentes estivessem carregados.

O EF Core pode modelar relacionamentos unidirecionais. A existência de uma coleção de navegação no principal não é obrigatória, nem a presença de uma propriedade de navegação no dependente é universalmente necessária quando o relacionamento está configurado de outra forma.

O professor escolhe explicitamente UserId e User na despesa, sem demonstrar a criação da coleção no usuário.

### Relacionamento obrigatório

A propriedade UserId possui tipo long, não long?. Pelas convenções usuais do EF Core, uma chave estrangeira não anulável representa um relacionamento obrigatório.

Isso não significa que qualquer número atribuído a UserId será válido. O valor deve corresponder a um usuário existente e a restrição deve estar efetivamente criada no banco.

Um usuário principal não precisa possuir pelo menos uma despesa para existir.

## 9. Entender default! e o operador null-forgiving

O professor observa um aviso de nulabilidade na propriedade User e utiliza a seguinte sintaxe:

```csharp
public User User { get; set; } = default!;
```

É importante separar os dois componentes.

- default produz o valor padrão do tipo.
- !, nessa posição, é o operador null-forgiving.

Para tipos de referência como User, default é null. O operador ! suprime o aviso da análise estática de nulabilidade naquela expressão.

Ele não altera o valor em tempo de execução.

Exemplo complementar:

```csharp
User user = default!;

// O valor continua sendo null em tempo de execução.
Console.WriteLine(user is null); // True
```

Portanto, a afirmação de que default! garante que User nunca será nulo precisa ser corrigida: a sintaxe somente comunica ao compilador que o desenvolvedor assume a responsabilidade pela nulabilidade.

Se uma despesa for instanciada diretamente sem preencher a propriedade de navegação, ela poderá permanecer nula:

```csharp
var expense = new Expense();

// A propriedade de navegação pode ainda não estar carregada.
```

O relacionamento obrigatório no banco não garante que toda consulta tenha materializado a entidade relacionada em memória. O acesso à navegação depende de como a entidade foi criada, carregada e configurada.

Como complemento, consultas que necessitem dos dados do usuário podem carregar a navegação com Include, quando apropriado. Esse mecanismo não foi demonstrado nesta aula.

Evitar utilizar ! indiscriminadamente: ele pode ocultar avisos úteis sem resolver a causa da nulabilidade.

## 10. O que ainda precisa ser implementado?

O professor encerra a aula com as entidades preparadas. A modelagem é o primeiro passo, não a implementação integral do módulo.

Ainda será necessário, conforme as próximas aulas:

- Configurar o modelo de persistência e atualizar o esquema do banco.
- Definir como tratar despesas já existentes sem associação a usuários.
- Implementar cadastro e geração de UserIdentifier.
- Proteger o armazenamento de senhas.
- Definir autenticação, emissão e validação de tokens.
- Implementar autorização por papéis e por propriedade do recurso.
- Testar regras e endpoints.

Não foram demonstrados migration, DbSet de User, índice único, configuração de exclusão em cascata ou validação de tokens nesta gravação. Não presumir que essas alterações já existem.

## 11. Aplicação além do CashFlow

A escolha de identificadores estáveis é útil em sistemas de tarefas, e-commerce, agendamentos e serviços com contas de usuários.

Por exemplo, uma plataforma de agendamentos pode manter Appointment.UserId associado à chave interna de uma conta e utilizar um identificador estável nas credenciais de acesso. A pessoa pode mudar seu e-mail sem alterar a associação dos agendamentos.

A arquitetura deve distinguir:

```text
Identidade: quem é o usuário?
Cadastro: quais dados atuais descrevem a pessoa?
Relacionamento: a quem pertence o recurso?
Autorização: quem pode executar a ação?
```

Uma chave estrangeira garante integridade referencial quando aplicada no banco. Ela não garante isolamento entre usuários. Os casos de uso e as consultas precisam respeitar as permissões do solicitante.

## 12. Exercícios e revisão

1. Recrie a entidade User com as seis propriedades apresentadas.
2. Explique por que o identificador do token não deve depender de um e-mail mutável.
3. Descreva o valor inicial de uma propriedade Guid não inicializada.
4. Crie constantes de papéis de autorização para um projeto fictício.
5. Modele User e Task em um relacionamento 1:N, identificando principal, dependente e chave estrangeira.
6. Explique a diferença entre chave estrangeira e propriedade de navegação.
7. Compare string.Empty, null e default! em termos de valor e análise de nulabilidade.
8. Liste as verificações necessárias antes de permitir que um usuário consulte recursos associados a outro.

**Respostas orientadoras:** o identificador estável evita depender de dados mutáveis; Guid inicia com Guid.Empty; const centraliza valores; o dependente referencia a chave do principal; a navegação representa a entidade relacionada; string.Empty não é null, enquanto default! pode produzir null; autorização deve ser verificada separadamente da integridade referencial.

### Referências para aprofundamento

A aula utiliza a documentação da Microsoft sobre relacionamentos. As referências abaixo permitem estudar os conceitos apresentados e as correções complementares:

- https://learn.microsoft.com/ef/core/modeling/relationships/one-to-many
- https://learn.microsoft.com/ef/core/modeling/relationships/one-to-one
- https://learn.microsoft.com/ef/core/modeling/relationships/many-to-many
- https://learn.microsoft.com/dotnet/csharp/language-reference/operators/null-forgiving
- https://learn.microsoft.com/dotnet/api/system.guid.newguid

**Conclusão:** User prepara a identidade e os papéis de autorização do sistema. UserIdentifier fornece uma identidade estável para os futuros tokens; UserId e User modelam a associação da despesa ao usuário. As propriedades são apenas a base da implementação: integridade, persistência, autenticação, autorização e testes exigirão etapas adicionais.
