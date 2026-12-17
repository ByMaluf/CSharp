# Aula 212 — Exclusão de conta do usuário: DeleteUserAccountUseCase, FindAsync, Remove, Unit of Work, foreign keys e ON DELETE CASCADE

> **Objetivo:** concluir o fluxo de gerenciamento de usuários do CashFlow com a exclusão da própria conta, compreender a identidade autenticada, a recuperação de entidade para exclusão, a persistência com Entity Framework Core e a eliminação automática das despesas associadas por meio de uma chave estrangeira com ON DELETE CASCADE. Diferenciar NO ACTION, RESTRICT, CASCADE, SET NULL e SET DEFAULT, considerando as particularidades do MySQL/InnoDB e a prevenção de exclusões acidentais.
>
> **Pré-requisitos:** [Aula 85 — Schema e tabela de despesas no MySQL](85_Criacao_do_schema_CashFlowDB_e_tabela_expenses_MySQL.md), [Aula 115 — DELETE de despesa](115_Endpoint_DELETE_Despesa_Repository_Remove_UnitOfWork_Documentacao_XML_HTTP_204_404.md), [Aula 153 — User, UserId e relacionamento](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 160 — Repositório de User, Unit of Work e migration](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md), [Aula 191 — ILoggedUser e identificação](191_Despesas_ForeignKey_UserId_Usuario_Logado_ILoggedUser_ReadJwtToken_ClaimTypes_Sid_Guid_FirstAsync.md), [Aula 194 — Exclusão de despesa com FindAsync](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md), [Aula 202 — Testes de exclusão e isolamento](202_Testes_DeleteExpense_NotThrowAsync_DoDelete_HTTP204_404_xUnit_Fixtures_Paralelismo_Isolamento.md), [Aula 208 — Atualização do perfil e tracking](208_Atualizar_Perfil_Usuario_UpdateUserUseCase_Validacao_Email_Duplicado_Tracking_IUserUpdateOnlyRepository_UnitOfWork_HTTP204_400.md), [Aula 210 — Alteração de senha](210_Alterar_Senha_ChangePasswordUseCase_PasswordValidator_BCrypt_Verify_Encrypt_Colisao_Rotas_PUT_JWT_HTTP204_400.md) e [Aula 211 — Testes de alteração de senha](211_Testes_ChangePasswordValidator_ChangePasswordUseCase_PasswordEncryptorBuilder_DoPut_Login_HTTP204_401_200_Isolamento_Fixtures.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida integralmente (550 linhas contabilizadas por wc; última fala iniciada em 17min16s). O professor implementa DELETE /api/user, apresenta DeleteUserAccountUseCase, acrescenta Delete(User user) ao repositório write-only, recupera a entidade com FindAsync, utiliza Remove e Commit e demonstra HTTP 204. No MySQL Workbench observa que o usuário e suas despesas desapareceram. Em seguida examina ReferentialAction.Cascade da migration e explica as cinco ações referenciais, inclusive a rejeição de SET NULL na coluna não anulável e o cuidado com exclusões acidentais.
>
> **Fidelidade:** os trechos C# e SQL são reconstruções didáticas da narração e das aulas anteriores; a grafia exata da action, variáveis locais, nomes de namespaces, ordem dos argumentos do construtor e conteúdo completo da migration não são integralmente verbalizados. DeleteUserAccountUseCase, IUserWriteOnlyRepository, ILoggedUser, IUnitOfWork, FindAsync, Remove e ReferentialAction.Cascade são identificáveis. A migration da aula 160 apresenta FK_Expenses_Users_UserId. Os dados pessoais, senhas, tokens e registros reais exibidos na gravação não são reproduzidos; todos os exemplos de dados são fictícios. As precisões sobre a exclusão de entidades detached, NO ACTION, SET DEFAULT no MySQL/InnoDB, concorrência, migrações, privacidade, segurança e testes são complementares, não alterações realizadas pelo professor. Nenhum código foi compilado ou executado, nenhum banco foi consultado ou modificado por esta documentação. A demonstração manual é relatada apenas conforme a transcrição.

## 1. A última funcionalidade do fluxo de usuários

O projeto já oferece cadastro, login, consulta de perfil, atualização de nome e e-mail e alteração de senha.

Agora o usuário poderá excluir a própria conta.

| Funcionalidade | Estado ao final da aula |
|---|---|
| Registro | Implementado e testado |
| Login | Implementado e testado |
| Consulta de perfil | Implementada e testada |
| Atualização de perfil | Implementada e testada |
| Alteração de senha | Implementada e testada |
| Exclusão da própria conta | Implementada e demonstrada manualmente |
| Testes automatizados de exclusão da conta | Não demonstrados nesta gravação |

A contagem automatizada anterior, na aula 211, foi de 121 testes aprovados. Não foi apresentada uma nova contagem nesta aula.

## 2. Exclusão de conta e privacidade: a motivação

O professor ressalta a importância de oferecer um mecanismo que permita ao usuário solicitar a exclusão de seus dados.

**Precisão jurídica no contexto brasileiro:** a LGPD, especialmente arts. 15, 16 e 18, estabelece direitos relativos à eliminação de dados e também prevê hipóteses em que a conservação é permitida. Por exemplo, o art. 18 prevê eliminação de dados desnecessários, excessivos ou tratados em desconformidade, bem como solicitação de eliminação de dados tratados com consentimento, ressalvadas as hipóteses do art. 16. Obrigações legais ou regulatórias podem justificar a conservação de determinados dados.

Assim, não é correto generalizar que todo sistema deve apagar imediatamente todos os dados sempre que a conta for encerrada. É necessário avaliar a finalidade, a base legal, o prazo de retenção e as obrigações específicas do serviço.

O CashFlow é um projeto didático em que a opção escolhida é excluir a conta e as despesas diretamente associadas.

Um endpoint DELETE, isoladamente, não comprova conformidade com a LGPD. Um produto real deve definir como atender solicitações de titulares, considerando também serviços externos, backups, logs e outros dados eventualmente sujeitos à eliminação ou retenção.

Referências: [Lei nº 13.709/2018 — LGPD](https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm) e [ANPD — Direitos dos titulares](https://www.gov.br/anpd/pt-br/assuntos/titular-de-dados/direito-dos-titulares). A explicação é técnica e geral, não um parecer jurídico.

## 3. O que significa excluir a própria conta?

O objetivo do endpoint é que a pessoa autenticada encerre a sua conta, e não que escolha arbitrariamente outra pessoa para excluir.

A identidade da conta será recuperada através de ILoggedUser.

| Operação | Identificação |
|---|---|
| Excluir uma despesa específica | ID da despesa, contextualizado pelo usuário autenticado |
| Excluir a própria conta | Identidade recuperada do token autenticado |

Não há motivo para o cliente enviar UserId, e-mail ou a entidade User inteira no corpo da requisição deste endpoint.

Uma exclusão administrativa de contas de terceiros seria outro caso de uso, com políticas de autorização próprias. Essa funcionalidade não foi implementada nesta aula.

## 4. Contrato do endpoint DELETE

| Elemento | Valor |
|---|---|
| Método HTTP | DELETE |
| Rota | /api/user |
| Acesso | Autenticado, com Authorize |
| Corpo | Não necessário |
| Parâmetro de rota | Não necessário |
| Dependência da action | IDeleteUserAccountUseCase |
| Sucesso declarado | HTTP 204 No Content |

A rota acompanha os outros endpoints de UserController:

```text
GET    /api/user                   Consultar o próprio perfil
PUT    /api/user                   Atualizar nome e e-mail
PUT    /api/user/change-password   Alterar a senha
DELETE /api/user                   Excluir a própria conta
```

O GET, PUT e DELETE podem compartilhar o caminho /api/user porque representam métodos HTTP diferentes. Não existe a colisão de duas operações PUT iguais observada na aula 210.

## 5. Fluxo completo de exclusão

```mermaid
flowchart TD
    A["DELETE /api/user"] --> B["Middleware: autenticação e autorização"]
    B --> C["UserController"]
    C --> D["DeleteUserAccountUseCase.Execute"]
    D --> E["ILoggedUser.Get"]
    E --> F["IUserWriteOnlyRepository.Delete(User)"]
    F --> G["FindAsync: buscar entidade pela chave"]
    G --> H["Remove: marcar para exclusão"]
    H --> I["IUnitOfWork.Commit"]
    I --> J["MySQL: DELETE da conta"]
    J --> K["ON DELETE CASCADE: despesas dependentes"]
    K --> L["Commit concluído"]
    L --> M["HTTP 204"]
```

O fluxo utiliza uma única regra de negócio principal: identificar a conta autenticada e solicitar a exclusão dela.

A remoção das despesas decorre da configuração de integridade referencial do banco, já existente na migration.

## 6. Action no UserController

A nova action é semelhante à exclusão de despesas e não possui DTO de entrada.

```csharp
[HttpDelete]
[Authorize]
[ProducesResponseType(StatusCodes.Status204NoContent)]
public async Task<IActionResult> DeleteAccount(
    [FromServices] IDeleteUserAccountUseCase useCase)
{
    await useCase.Execute();

    return NoContent();
}
```

DeleteAccount é um nome reconstruído para a action. O comportamento narrado é o mesmo: receber o use case do contêiner, executar e retornar 204.

O atributo Authorize protege a operação, enquanto HttpDelete define o verbo.

O controller só devolve NoContent depois de aguardar Execute. Caso a execução lance um erro, o fluxo de tratamento de erros da API será utilizado.

## 7. Por que não utilizar um DTO de exclusão?

Neste contrato, o objeto a excluir é completamente determinado pela identidade autenticada.

```http
DELETE /api/user
Authorization: Bearer <token-de-teste>
```

A requisição ilustrativa não precisa informar uma ID nem um corpo.

Sem um parâmetro de usuário arbitrário, reduz-se a superfície de ataques que tentam trocar identificadores para atingir contas alheias. Isso não elimina a necessidade de verificar corretamente a autenticidade do token e de aplicar a autorização.

**Complemento de segurança:** aplicações reais podem exigir uma confirmação recente de identidade, senha ou outro fator antes de uma operação irreversível. Caso o desenho inclua um desafio adicional, convém utilizar um mecanismo de confirmação com contrato bem definido. A ação DELETE da aula permanece sem corpo.

## 8. Organização em Application

O professor cria uma pasta Delete em Users.

```text
Application/
└── UseCases/
    └── Users/
        ├── Register/
        ├── Profile/
        ├── Update/
        ├── ChangePassword/
        └── Delete/
            ├── IDeleteUserAccountUseCase.cs
            └── DeleteUserAccountUseCase.cs
```

Não foi criado um novo validator, pois o endpoint não recebe um DTO de entrada.

A regra de identificação e exclusão é executada pelo caso de uso, enquanto o acesso ao banco continua encapsulado no repositório.

## 9. Interface IDeleteUserAccountUseCase

```csharp
public interface IDeleteUserAccountUseCase
{
    Task Execute();
}
```

Execute não recebe argumentos, porque o use case obtém a conta de ILoggedUser.

Retorna Task sem valor de resposta. Não precisa retornar o usuário excluído, nem o número de despesas eliminadas, no contrato mostrado.

O retorno HTTP é responsabilidade do controller. A camada Application não precisa depender de IActionResult ou StatusCodes.

## 10. Dependências do caso de uso

São três, conforme a aula:

| Dependência | Responsabilidade |
|---|---|
| ILoggedUser | Recuperar a conta que solicitou a exclusão |
| IUserWriteOnlyRepository | Preparar a exclusão da entidade |
| IUnitOfWork | Persistir as alterações |

O caso de uso não depende de IUserUpdateOnlyRepository ou de um repositório de despesas porque o banco está configurado para eliminar as despesas associadas em cascata.

Essa escolha faz sentido no modelo atual. Se o requisito de domínio mudar e algumas entidades precisarem de consentimento, arquivamento, anonimização ou tratamento próprio, o fluxo deve ser revisto.

## 11. Implementação de DeleteUserAccountUseCase

```csharp
// Importar os namespaces de ILoggedUser,
// IUserWriteOnlyRepository e IUnitOfWork.

public class DeleteUserAccountUseCase
    : IDeleteUserAccountUseCase
{
    private readonly ILoggedUser _loggedUser;
    private readonly IUserWriteOnlyRepository
        _userWriteOnlyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteUserAccountUseCase(
        ILoggedUser loggedUser,
        IUserWriteOnlyRepository userWriteOnlyRepository,
        IUnitOfWork unitOfWork)
    {
        _loggedUser = loggedUser;
        _userWriteOnlyRepository = userWriteOnlyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Execute()
    {
        var loggedUser = await _loggedUser.Get();

        await _userWriteOnlyRepository.Delete(loggedUser);

        await _unitOfWork.Commit();
    }
}
```

O código não precisa fazer um foreach sobre todas as despesas.

A sequência é curta porque as responsabilidades anteriores foram preparadas e porque a regra de cascata existente no banco produz o efeito sobre os dependentes.

A ordem do construtor é reconstruída conforme os três serviços narrados.

## 12. Registro do caso de uso na injeção de dependência

```csharp
services.AddScoped<
    IDeleteUserAccountUseCase,
    DeleteUserAccountUseCase>();
```

Essa linha deve ser incorporada ao método de extensão de registro dos use cases do projeto.

As demais dependências já precisam estar registradas, por exemplo IUserWriteOnlyRepository associado a UserRepository, a implementação de ILoggedUser e IUnitOfWork.

O lifetime Scoped segue a convenção anteriormente documentada para operações com DbContext por requisição.

Esquecer esse registro pode gerar erro na resolução da dependência FromServices, ainda que o código C# compile.

## 13. Recuperando o usuário autenticado

```csharp
var loggedUser = await _loggedUser.Get();
```

Conforme as aulas anteriores, o serviço ILoggedUser lê a identidade associada ao token e busca o usuário correspondente.

Fragmento do comportamento já implementado:

```csharp
return await _dbContext.Users
    .AsNoTracking()
    .FirstAsync(user =>
        user.UserIdentifier == userIdentifier);
```

O identificador externo estável UserIdentifier (Guid) é utilizado para encontrar a conta. O objeto retornado tem também sua chave primária interna Id.

A requisição não fornece a chave a excluir. O caso de uso obtém o Id da entidade identificada pelo serviço de autenticação.

A leitura de uma claim deve ocorrer no contexto de um token devidamente autenticado; decodificação do token por si só não valida sua assinatura e demais requisitos.

## 14. Expandindo IUserWriteOnlyRepository

O contrato existente já possui Add, utilizado no registro de contas.

Agora o professor acrescenta Delete recebendo a entidade User.

```csharp
public interface IUserWriteOnlyRepository
{
    Task Add(User user);

    Task Delete(User user);
}
```

Apesar do nome write-only, a implementação de Delete pode realizar uma consulta interna para localizar uma entidade antes de marcá-la para remoção.

A finalidade pública do método continua sendo uma operação de escrita.

Uma alternativa de contrato seria Task Delete(long id). A aula adota User como parâmetro, aproveitando a entidade retornada por ILoggedUser.

## 15. Repositório: FindAsync e Remove

```csharp
public async Task Delete(User user)
{
    var entity = await _dbContext.Users
        .FindAsync(user.Id);

    _dbContext.Users.Remove(entity!);
}
```

A variável entity representa a instância obtida do contexto de persistência, associada à chave primária do usuário autenticado.

FindAsync pode devolver a entidade já rastreada ou buscá-la na base, anexando-a ao contexto se ela for encontrada.

O professor utiliza o operador null-forgiving (!) porque pressupõe que o usuário existente e recém-recuperado não será nulo.

A função Delete não chama SaveChanges. Ela prepara o estado da entidade para persistência; Commit permanece a responsabilidade da unidade de trabalho.

## 16. Entendendo FindAsync

FindAsync é apropriado para uma busca pela chave primária da entidade.

```csharp
var entity = await _dbContext.Users.FindAsync(user.Id);
```

Seu comportamento pode ser resumido assim:

```mermaid
flowchart TD
    A["FindAsync(id)"] --> B{"Entidade já rastreada?"}
    B -- Sim --> C["Retorna instância rastreada"]
    B -- Não --> D["Consulta pela chave primária"]
    D --> E{"Encontrou?"}
    E -- Sim --> F["Rastreia e retorna a entidade"]
    E -- Não --> G["Retorna null"]
```

Isso significa que FindAsync não emite uma nova consulta SQL em todos os casos; ele pode reaproveitar o objeto já conhecido pelo change tracker.

A operação utiliza a chave primária. Não confunda com uma consulta por e-mail ou por UserIdentifier, que exige um predicado apropriado ou outro mecanismo de consulta.

Fonte: [Microsoft Learn — DbSet.FindAsync](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.findasync).

## 17. Por que o professor faz outra consulta?

ILoggedUser foi desenvolvido para recuperar uma entidade para leitura, por isso utiliza AsNoTracking.

O professor escolhe obter novamente a entidade por FindAsync, desta vez de forma associada ao contexto de atualização.

| Origem | Comportamento | Finalidade |
|---|---|---|
| ILoggedUser.Get | AsNoTracking | Identificar a conta autenticada |
| Users.FindAsync | Retorna entidade rastreada quando encontrada | Preparar remoção |
| Users.Remove | Marca a entidade persistida para remoção | Alterar estado da entidade |
| Commit | Solicita persistência | Efetivar exclusão |

Esse fluxo acompanha a explicação de tracking da aula 208.

Entretanto, é importante corrigir a afirmação de que uma entidade obtida com AsNoTracking nunca poderia ser excluída.

## 18. Precisão técnica: entidades AsNoTracking podem ser removidas?

Sim. O EF Core consegue excluir uma entidade previamente não rastreada desde que seja associada corretamente ao contexto e marcada para remoção.

Por exemplo, num contexto que não rastreia outra instância da mesma chave:

```csharp
var user = await dbContext.Users
    .AsNoTracking()
    .SingleAsync(u => u.Id == id);

// Remove pode anexar a entidade e marcá-la como Deleted.
dbContext.Users.Remove(user);

await dbContext.SaveChangesAsync();
```

Outra possibilidade é construir uma entidade com a chave primária e configurar apenas seu estado:

```csharp
var user = new User { Id = id };

dbContext.Entry(user).State =
    EntityState.Deleted;

await dbContext.SaveChangesAsync();
```

Os exemplos são alternativas técnicas e não são recomendação para remover registros por uma ID fornecida sem autorização. Eles também exigem cuidado com valores de concorrência, entidades associadas e a presença de outra instância com a mesma chave no contexto.

Se o contexto já rastrear uma instância do mesmo usuário, anexar outra pode causar conflito de identidade.

A solução do curso, buscando a entidade por FindAsync antes de remover, é válida e facilita o controle da instância rastreada. O que não é um requisito universal é a necessidade de uma nova consulta antes de toda exclusão.

Fonte: [Microsoft Learn — DbSet.Remove](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.remove).

## 19. O que o operador ! realmente faz?

```csharp
_dbContext.Users.Remove(entity!);
```

O null-forgiving operator informa ao compilador que o programador assume que a expressão não será nula. É um recurso de análise estática de nulabilidade.

Ele não faz uma validação em runtime, não cria a entidade ausente e não transforma null em um objeto válido.

Na prática, se FindAsync retornar null, o operador ! não evitará que Remove rejeite esse valor.

O professor utiliza ! por considerar que ILoggedUser recuperou uma conta existente. Essa premissa é razoável no fluxo normal, mas não é absoluta.

Por exemplo, outra operação pode excluir a conta entre a primeira consulta e FindAsync.

## 20. Complemento: tratar o caso de entidade não encontrada

Uma alternativa explícita é decidir o comportamento quando a conta já não existir.

```csharp
public async Task Delete(User user)
{
    var entity = await _dbContext.Users.FindAsync(user.Id);

    if (entity is null)
    {
        // Decisão ilustrativa: exclusão já alcançada.
        return;
    }

    _dbContext.Users.Remove(entity);
}
```

Esse exemplo considera a ausência como uma operação sem efeito no repositório. Outra política pode retornar um resultado específico ou lançar uma exceção de domínio, que depois será tratada pelo caso de uso.

A escolha precisa ser coerente com a API. Observe que ILoggedUser.Get pode lançar uma exceção antes mesmo de o repositório ser chamado quando o usuário não existir. Portanto, apenas esse guard não resolve todos os casos de exclusão repetida.

O tratamento de conta inexistente, identidade desativada e requisições concorrentes é uma melhoria de robustez, não código exibido na gravação.

## 21. Remove prepara uma alteração; Commit efetiva

```csharp
_dbContext.Users.Remove(entity!);
```

Para uma entidade persistida, Remove normalmente a coloca no estado Deleted no change tracker.

A alteração ainda precisa ser salva:

```csharp
await _unitOfWork.Commit();
```

Implementação aproximada de UnitOfWork vista anteriormente:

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

| Etapa | Estado |
|---|---|
| FindAsync encontra entidade | Normalmente Unchanged, se não houve outra alteração |
| Remove | Deleted |
| SaveChangesAsync bem-sucedido | Exclusão persistida e entidade removida do conjunto rastreado |

Se SaveChanges falhar, não se deve retornar 204 como se a exclusão estivesse concluída.

## 22. Unit of Work e integridade transacional

A unidade de trabalho permite agrupar as operações pendentes no DbContext.

Em um provider relacional que suporte transações, o comportamento padrão de SaveChanges é aplicar as alterações de forma atômica dentro de uma chamada, conforme necessário.

No cenário da aula, o banco aplica também a ação referencial de exclusão em cascata. Se outra restrição impedir a operação, a exclusão não deve ser confirmada como bem-sucedida.

É importante que o repositório e a unidade de trabalho utilizem o mesmo contexto por unidade de execução. Caso Remove utilize um contexto e Commit outro, as mudanças podem não ser persistidas como pretendido.

Fonte: [Microsoft Learn — Transactions no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions).

## 23. Demonstração antes da exclusão

O professor mostra no MySQL Workbench uma conta que possui despesas associadas.

Para visualizar a relação, utilize dados fictícios. Considere o exemplo:

### Users (antes)

| Id | Name |
|---:|---|
| 10 | Usuário A |
| 20 | Usuário B |
| 30 | Usuário C |

### Expenses (antes)

| Id | Descrição ilustrativa | UserId |
|---:|---|---:|
| 101 | Despesa A1 | 10 |
| 102 | Despesa A2 | 10 |
| 103 | Despesa A3 | 10 |
| 201 | Despesa B1 | 20 |
| 301 | Despesa C1 | 30 |

O usuário A possui três despesas vinculadas pela coluna UserId.

O número de despesas e os IDs acima são exemplos didáticos, não a quantidade nem os registros reais exibidos na gravação.

## 24. Demonstração no Swagger e no debugger

A sequência executada pelo professor é:

1. Possui token de uma conta de teste obtido no login.
2. Consulta seu perfil no Swagger para confirmar a sessão.
3. Abre DELETE /api/user.
4. Executa a requisição sem corpo.
5. Acompanha a entrada na action e no DeleteUserAccountUseCase.
6. Recupera a conta com ILoggedUser.
7. Entra no repositório, que utiliza FindAsync e Remove.
8. Executa Commit.
9. Observa HTTP 204 No Content.

No MySQL Workbench, consulta novamente as duas tabelas e observa que a conta e as suas despesas foram excluídas.

O professor mostra essa verificação manual; não há execução independente nem nova execução de testes automatizados nesta documentação.

## 25. Resultado da exclusão no exemplo relacional

### Users (depois)

| Id | Name |
|---:|---|
| 20 | Usuário B |
| 30 | Usuário C |

### Expenses (depois)

| Id | Descrição ilustrativa | UserId |
|---:|---|---:|
| 201 | Despesa B1 | 20 |
| 301 | Despesa C1 | 30 |

As linhas do usuário A foram removidas; as despesas dos outros usuários permanecem.

Não há um comando de exclusão sem filtro para a tabela de despesas. A ação referencial atinge os registros cuja foreign key corresponde à conta removida.

Essa distinção é central: excluir as despesas de uma conta não equivale a excluir todas as despesas do banco.

## 26. Como a aplicação conseguiu excluir as despesas sem buscá-las?

O código do caso de uso só remove o usuário.

A explicação está na definição da foreign key de Expenses, que aponta para Users e contém uma ação referencial de exclusão em cascata.

Quando o banco recebe a remoção de uma linha da tabela referenciada, avalia a regra associada às chaves estrangeiras que apontam para ela.

Com CASCADE, as linhas dependentes são eliminadas conforme a regra da restrição.

A aplicação não precisa materializar uma lista de todas as despesas apenas para que essa ação do banco funcione.

## 27. Relembrando o relacionamento um-para-muitos

Uma pessoa pode ter várias despesas, mas cada despesa pertence a uma pessoa no modelo atual.

```mermaid
erDiagram
    USERS ||--o{ EXPENSES : possui
    USERS {
        bigint Id PK
        string Name
        string Email
        string Password
        uuid UserIdentifier
    }
    EXPENSES {
        bigint Id PK
        bigint UserId FK
        string Title
        decimal Amount
    }
```

USERS é a entidade principal (referenciada). EXPENSES é a entidade dependente (referenciante).

O vínculo é representado por Expenses.UserId, que aponta para Users.Id.

No modelo atual, UserId é obrigatório. Um usuário pode ter nenhuma ou várias despesas, mas uma despesa persistida deve apontar para uma conta válida.

## 28. Primary key, foreign key e integridade referencial

| Termo | Significado no CashFlow |
|---|---|
| Primary Key | Users.Id identifica unicamente um usuário |
| Foreign Key | Expenses.UserId referencia a chave de uma conta |
| Principal | Usuário referenciado |
| Dependente | Despesa que referencia o usuário |
| Integridade referencial | Impede referências inválidas segundo a restrição configurada |

Uma foreign key não é apenas uma coluna de número inteiro. É uma restrição que relaciona o valor ao registro correspondente da tabela referenciada.

Exemplo: se a conta com Id 10 não existir, uma despesa com UserId = 10 não poderá ser criada no banco relacional com a constraint ativa.

O benefício principal é a consistência. Índices, por sua vez, podem melhorar a eficiência de consultas e da verificação de relacionamentos.

O MySQL/InnoDB exige índices compatíveis com suas foreign keys e pode criá-los quando necessário. Não confunda a regra de integridade com a estratégia de acesso aos dados.

## 29. Onde a foreign key é configurada?

A constraint está na tabela que contém a referência, não necessariamente na tabela principal.

```text
Users.Id       <-- Expenses.UserId
 principal          dependente
                     foreign key
                     ON DELETE CASCADE
```

A regra diz o que acontecerá às linhas dependentes quando a linha referenciada do usuário for excluída.

No CashFlow, é a tabela Expenses que possui UserId. Portanto, a foreign key e sua ação ON DELETE são definidas em Expenses.

Se amanhã existir uma tabela Addresses contendo UserId, essa tabela precisará da sua própria foreign key e da sua própria ação referencial.

## 30. O trecho da migration com ReferentialAction.Cascade

Na aula 160 foi documentada a migration que cria a relação entre despesas e usuários:

```csharp
table.ForeignKey(
    name: "FK_Expenses_Users_UserId",
    column: x => x.UserId,
    principalTable: "Users",
    principalColumn: "Id",
    onDelete: ReferentialAction.Cascade);
```

| Argumento | Finalidade |
|---|---|
| name | Nome da restrição |
| column | Coluna da tabela dependente |
| principalTable | Tabela referenciada |
| principalColumn | Chave referenciada |
| onDelete | Regra aplicada quando a linha principal é removida |

O SQL correspondente, em representação simplificada, é:

```sql
CONSTRAINT FK_Expenses_Users_UserId
    FOREIGN KEY (UserId)
    REFERENCES Users (Id)
    ON DELETE CASCADE
```

A migration cria essa restrição no banco quando é aplicada. A existência do trecho no arquivo de código não garante sozinha que todo ambiente já tenha executado a migration.

## 31. O enum ReferentialAction

O professor abre as opções disponíveis para o argumento onDelete na migration.

Em EF Core, esse enum pertence ao namespace Microsoft.EntityFrameworkCore.Migrations.

```csharp
public enum ReferentialAction
{
    NoAction,
    Restrict,
    Cascade,
    SetNull,
    SetDefault
}
```

Os valores representam opções que podem ser traduzidas para ações referenciais do banco relacional.

**Importante:** a existência de todas as opções no enum do EF Core não implica que todo SGBD implemente todas da mesma maneira. A migration será interpretada pelo provider, e o banco precisa aceitar a definição resultante.

O MySQL/InnoDB empregado no curso possui particularidades que serão destacadas nesta comparação.

## 32. As cinco ações referenciais visualmente

Considere a conta A referenciada por duas despesas, todas fictícias. A tentativa é excluir A.

```mermaid
flowchart TD
    A["Excluir conta A: existem despesas vinculadas"] --> B["CASCADE"]
    A --> C["RESTRICT ou NO ACTION no InnoDB"]
    A --> D["SET NULL"]
    A --> E["SET DEFAULT"]
    B --> F["Conta e despesas removidas"]
    C --> G["Exclusão rejeitada: registros preservados"]
    D --> H["Conta removida e FK das despesas vira NULL, se permitido"]
    E --> I["FK vira o default, somente em SGBD compatível"]
```

SET DEFAULT aparece como conceito relacional geral; não é aceito pelo InnoDB na definição de uma foreign key.

O estado final depende da regra configurada em cada relacionamento e de outras restrições existentes.

## 33. ON DELETE NO ACTION

O nome significa que não existe uma ação automática de remoção ou alteração dos registros dependentes quando a linha principal é excluída.

```sql
FOREIGN KEY (UserId)
REFERENCES Users (Id)
ON DELETE NO ACTION
```

Isso não significa que a integridade referencial seja ignorada.

Se o banco permitisse excluir a conta sem tratar as despesas, o UserId dessas despesas apontaria para uma conta inexistente.

No MySQL/InnoDB, NO ACTION tem o mesmo efeito que RESTRICT: a exclusão do principal é rejeitada se ainda houver dependentes referenciando-o.

| Estado antes | Tentativa | Estado após a rejeição |
|---|---|---|
| Usuário A existe e possui despesas | DELETE de A | A e suas despesas continuam existentes |

Se não houver dependentes, a exclusão pode ocorrer normalmente, desde que nenhuma outra regra impeça a operação.

A explicação informal de "não fazer nada" refere-se à ausência de uma ação automática sobre os dependentes, e não à ausência de validação.

## 34. ON DELETE RESTRICT

RESTRICT impede uma remoção do registro principal quando ainda existe uma linha dependente que referencia sua chave.

```sql
FOREIGN KEY (UserId)
REFERENCES Users (Id)
ON DELETE RESTRICT
```

Exemplo com dados fictícios:

```text
Users:
  Id 10

Expenses:
  UserId 10
  UserId 10
```

Se a aplicação tentar remover exclusivamente o usuário 10, o banco rejeitará a operação.

Para excluir a conta nesse desenho, o sistema deve primeiro decidir o que fazer com as despesas vinculadas, de acordo com a regra de negócio.

Isso pode significar excluir as despesas específicas, transferir registros quando houver requisito e autorização, ou manter a conta encerrada de outra forma. Não significa excluir todas as despesas do sistema.

## 35. Comparando NO ACTION e RESTRICT

| Aspecto | NO ACTION | RESTRICT |
|---|---|---|
| Propaga exclusão automaticamente | Não | Não |
| Permite manter referências inválidas | Não | Não |
| Permite excluir principal sem dependentes | Sim, se outras regras permitirem | Sim, se outras regras permitirem |
| MySQL/InnoDB | Impede a exclusão quando ainda há dependentes | Mesmo efeito |
| SGBDs com verificações diferíveis | Pode depender do momento de verificação definido | Em sistemas que distinguem os comportamentos, tende a impedir a ação imediatamente |

Em alguns SGBDs, NO ACTION e RESTRICT podem ter diferenças relacionadas ao momento em que a restrição é verificada. O InnoDB não diferencia essas ações nesse cenário; o comportamento é de rejeição imediata.

Portanto, escolher NO ACTION em vez de RESTRICT no MySQL/InnoDB não cria uma permissão para apagar o usuário sem suas despesas.

Fonte: [MySQL 8.0 Reference Manual — FOREIGN KEY Constraints](https://dev.mysql.com/doc/refman/8.0/en/create-table-foreign-keys.html).

## 36. O que ocorre no EF Core quando RESTRICT bloqueia o DELETE?

O professor explica que a operação de persistência poderia lançar uma exceção e resultar em erro 500 no tratamento genérico atual do CashFlow.

Essa é uma possibilidade coerente com o fluxo mostrado. A exceção exata depende do modelo, do estado do change tracker e do provider.

| Cenário | Possível comportamento |
|---|---|
| Dependentes não carregados, constraint restritiva no banco | Falha do comando SQL, normalmente encapsulada em DbUpdateException durante SaveChanges |
| Dependentes obrigatórios carregados e relacionamento se torna inválido | EF Core pode detectar a inconsistência e lançar InvalidOperationException |
| Nenhum dependente | A exclusão pode ser persistida |

A chamada Remove não é necessariamente o momento em que o banco rejeita o comando. A restrição de banco costuma ser avaliada na execução efetiva de SaveChanges.

Na aula, a hipótese de erro com RESTRICT é explicada, não executada. O retorno 500 depende da infraestrutura de tratamento de exceções existente, que trata erros desconhecidos de forma genérica.

## 37. Complemento: como tratar um conflito previsto

Se a regra de negócio exigir que uma conta com dependências não possa ser excluída, é preferível comunicar antecipadamente essa condição quando possível.

Exemplo conceitual:

```csharp
if (await repository.HasBlockingDependents(userId))
{
    throw new AccountDeletionConflictException(
        "A conta possui vínculos que impedem a exclusão.");
}
```

Os nomes HasBlockingDependents e AccountDeletionConflictException são fictícios; não foram criados pelo professor.

Para uma API que representa conflitos de estado com HTTP 409, esse poderia ser um retorno explícito do tratamento de domínio. Outras APIs podem definir outro contrato coerente.

Ainda é necessário lidar com a possibilidade de um dependente ser criado entre a checagem e a exclusão. A restrição do banco continua sendo uma salvaguarda.

Não converta indiscriminadamente todo DbUpdateException em conflito de conta. A exceção pode indicar outros problemas técnicos (conexão, restrições diferentes, concorrência etc.). O tratamento deve reconhecer a condição específica sem expor detalhes sensíveis da infraestrutura ao cliente.

## 38. ON DELETE CASCADE

CASCADE determina que as linhas dependentes relacionadas ao registro removido também sejam excluídas.

```sql
FOREIGN KEY (UserId)
REFERENCES Users (Id)
ON DELETE CASCADE
```

No CashFlow essa é a estratégia escolhida.

```mermaid
flowchart TD
    A["Conta A"] --> B["Despesa A1"]
    A --> C["Despesa A2"]
    A --> D["Despesa A3"]
    E["Conta B"] --> F["Despesa B1"]
    G["DELETE da conta A"] --> H["CASCADE"]
    H --> I["Remove A, A1, A2 e A3"]
    F --> J["Permanece vinculada à conta B"]
```

A exclusão em cascata é direcional: ocorre da chave principal removida para as linhas dependentes referenciadas pela constraint.

Excluir uma despesa não implica excluir o usuário correspondente. Essa regra não opera automaticamente no sentido inverso.

O professor demonstra a eliminação da conta e das despesas relacionadas, preservando o modelo de integridade.

## 39. Por que o CASCADE é adequado ao modelo didático?

O curso trata as despesas como registros pertencentes exclusivamente à conta de usuário.

A relação de domínio sugerida é de dependência do ciclo de vida:

- A conta pode existir sem despesas.
- A despesa, no modelo atual, precisa pertencer a uma conta.
- A exclusão definitiva da conta implica a exclusão definitiva das despesas exclusivamente dela.

Nessa situação, a cascata simplifica a implementação e mantém a integridade referencial.

Todavia, uma associação obrigatória não significa automaticamente que todos os objetos devam ser eliminados junto com o principal. Existem entidades dependentes cuja conservação é exigida por motivos de negócio, auditoria ou obrigações legais.

A estratégia precisa acompanhar os requisitos reais.

## 40. Cascata pode atravessar mais de um relacionamento

Considere uma futura estrutura hipotética:

```mermaid
erDiagram
    USERS ||--o{ EXPENSES : possui
    USERS ||--o{ ADDRESSES : possui
    EXPENSES ||--o{ ATTACHMENTS : possui
```

Cada foreign key tem uma ação ON DELETE própria.

| Relação | Configuração hipotética | Efeito esperado |
|---|---|---|
| Users → Expenses | CASCADE | Despesas removidas |
| Users → Addresses | CASCADE | Endereços removidos |
| Expenses → Attachments | CASCADE | Anexos dependentes removidos na base relacional |

A exclusão pode se propagar por uma cadeia de relacionamentos, desde que as constraints e o SGBD permitam essa propagação.

Essas entidades adicionais não existem necessariamente no projeto atual; o professor utiliza endereços para ilustrar uma relação futura.

CASCADE não executa automaticamente código de aplicação para remover, por exemplo, um arquivo armazenado em um serviço de objetos externo ao banco.

## 41. E se apenas um relacionamento utilizar RESTRICT?

Agora suponha:

```text
Users → Expenses   ON DELETE CASCADE
Users → Addresses  ON DELETE RESTRICT
```

Se existirem endereços que referenciam a conta, a exclusão do usuário poderá ser bloqueada.

A presença de CASCADE na relação com Expenses não elimina a restrição existente em Addresses.

Em um banco relacional transacional como o MySQL/InnoDB, a tentativa rejeitada não deve resultar em uma conta parcialmente excluída com despesas removidas como efeito confirmado do mesmo comando rejeitado.

A aplicação precisa resolver o vínculo restritivo conforme a regra de negócio, antes de tentar novamente a exclusão.

Isso demonstra por que as regras devem ser avaliadas em conjunto. Não basta verificar uma única foreign key.

## 42. ON DELETE SET NULL

SET NULL mantém a linha dependente, mas remove a associação com o principal excluído.

```sql
FOREIGN KEY (UserId)
REFERENCES Users (Id)
ON DELETE SET NULL
```

Exemplo conceitual:

| Despesa | UserId antes | UserId após exclusão da conta |
|---|---:|---|
| A1 | 10 | NULL |
| A2 | 10 | NULL |
| B1 | 20 | 20 |

A conta 10 é removida, as despesas A1 e A2 permanecem, porém sem vínculo com ela.

O exemplo pressupõe que a coluna UserId aceite NULL. Caso a propriedade e a coluna sejam obrigatórias, a ação é incompatível com o modelo.

## 43. Por que SET NULL foi rejeitado no CashFlow?

No MySQL Workbench, o professor observa que UserId da tabela de despesas está marcado como não anulável. Ao tentar configurar SET NULL, a definição é rejeitada.

O modelo C# da aula 153 apresenta:

```csharp
public long UserId { get; set; }

public User User { get; set; } = default!;
```

Um long não anulável é normalmente mapeado como coluna obrigatória.

SQL conceitual:

```sql
UserId BIGINT NOT NULL
```

Se a ação de exclusão exige atribuir NULL à coluna, mas esta possui NOT NULL, há uma contradição no esquema.

A definição da constraint pode ser rejeitada pelo MySQL antes mesmo de haver uma exclusão.

O professor mantém CASCADE como configuração final.

## 44. Quando SET NULL pode fazer sentido?

Imagine um sistema de gestão de projetos em que uma tarefa pode existir sem um responsável atribuído.

```text
Tasks.AssigneeId -> Users.Id
```

Se o responsável sair do sistema, preservar a tarefa como "sem responsável" pode ser uma regra de negócio válida.

Uma modelagem possível:

```csharp
public long? AssigneeId { get; set; }

public User? Assignee { get; set; }
```

A relationship é opcional, a coluna deve aceitar NULL e a aplicação precisa saber lidar com tarefas sem responsável.

Configuração ilustrativa com EF Core:

```csharp
builder.HasOne(task => task.Assignee)
    .WithMany()
    .HasForeignKey(task => task.AssigneeId)
    .OnDelete(DeleteBehavior.SetNull);
```

O exemplo é de um domínio hipotético, não uma alteração de Expenses do CashFlow.

Além disso, retirar a chave estrangeira não garante anonimização dos demais dados. Uma despesa sem UserId ainda pode conter detalhes capazes de identificar uma pessoa. O comportamento técnico e o tratamento de privacidade são responsabilidades relacionadas, mas distintas.

## 45. ON DELETE SET DEFAULT

No conceito relacional geral, SET DEFAULT atribui à chave estrangeira dependente o valor padrão definido para a coluna quando o principal é removido.

Por exemplo, em um SGBD que suporte essa ação, poderia existir um valor padrão direcionando os dependentes a uma categoria ou responsável padrão.

```sql
-- Exemplo conceitual para um SGBD compatível.
-- NÃO é uma definição válida para MySQL/InnoDB.

FOREIGN KEY (OwnerId)
REFERENCES Owners (Id)
ON DELETE SET DEFAULT
```

Se o valor padrão for não nulo, ele precisa satisfazer a foreign key. Um default igual a zero não é automaticamente válido: deve existir o registro referenciado por zero, se essa for a chave definida como valor padrão.

Escolher um valor padrão também precisa fazer sentido semântico. Atribuir automaticamente dados de uma conta excluída a outra pessoa pode causar problemas de segurança e de propriedade dos dados.

## 46. Precisão técnica: MySQL/InnoDB não aceita SET DEFAULT

O professor explica o conceito de SET DEFAULT por meio das opções encontradas no enum e do default value de colunas do Workbench.

No contexto do MySQL utilizado no curso, há uma limitação importante: o servidor reconhece a sintaxe SET DEFAULT, mas os storage engines InnoDB e NDB rejeitam a definição de foreign keys com essa ação.

Isso significa que selecionar ReferentialAction.SetDefault no EF Core não garante uma migration aplicável ao MySQL/InnoDB.

| Elemento | SET DEFAULT disponível? |
|---|---|
| Enum ReferentialAction do EF Core | Sim |
| Default de uma coluna no MySQL | Sim |
| ON DELETE SET DEFAULT na foreign key InnoDB | Não |

O default normal de uma coluna (utilizado, por exemplo, ao inserir uma linha sem informar um valor) não equivale à ação referencial SET DEFAULT.

Para um sistema MySQL que precise reatribuir vínculos após uma exclusão, seria necessário desenhar uma operação explícita, transacional e validada, ou adotar outra regra referencial adequada.

Fonte: [MySQL 8.0 Reference Manual — Referential Actions](https://dev.mysql.com/doc/refman/8.0/en/create-table-foreign-keys.html).

## 47. Tabela comparativa das cinco opções

| Ação | Dependentes quando se exclui o principal | Condição / particularidade |
|---|---|---|
| Cascade | São excluídos | Relacionamento configurado para propagação |
| Restrict | Impedem a exclusão enquanto existirem referências | Protege contra remoção inconsistente |
| NoAction | Não são alterados automaticamente; a restrição pode rejeitar a exclusão | No InnoDB equivale a Restrict |
| SetNull | São preservados com a FK anulada | A coluna deve aceitar NULL |
| SetDefault | São preservados com o valor padrão da FK | Requer suporte do SGBD e referência válida; InnoDB não aceita |

No CashFlow, ON DELETE CASCADE permanece como regra aplicada para Expenses.UserId.

A escolha seguinte não precisa ser a mesma para todas as tabelas do sistema. Cada relacionamento pode ter uma finalidade diferente.

## 48. DeleteBehavior versus ReferentialAction

EF Core expõe conceitos relacionados em dois níveis.

| Tipo | Onde aparece | Finalidade |
|---|---|---|
| DeleteBehavior | Configuração do modelo, por exemplo OnDelete | Comportamento do EF Core e sua tradução para a restrição do banco |
| ReferentialAction | Operações de migration, por exemplo AddForeignKey | Ação referencial da constraint relacional |

Configuração do modelo, exemplo coerente com a entidade da aula 153:

```csharp
modelBuilder.Entity<Expense>()
    .HasOne(expense => expense.User)
    .WithMany()
    .HasForeignKey(expense => expense.UserId)
    .OnDelete(DeleteBehavior.Cascade);
```

WithMany() sem indicar uma coleção é adequado quando User não tem uma propriedade de navegação inversa configurada, conforme o modelo anterior.

A migration pode traduzir essa escolha para:

```csharp
onDelete: ReferentialAction.Cascade
```

Apesar da relação entre os enums, os conjuntos de valores não são idênticos. DeleteBehavior possui opções de comportamento no lado cliente, como ClientCascade, ClientSetNull e ClientNoAction. O enum ReferentialAction inclui SetDefault, que não possui um membro correspondente de configuração de DeleteBehavior.

## 49. Cascata no EF Core versus cascata no banco

É possível ter duas formas de propagação de exclusão:

1. O EF Core conhece os dependentes por estarem carregados e rastreados e marca essas entidades para exclusão.
2. O banco possui uma constraint ON DELETE CASCADE que elimina as linhas dependentes quando a linha principal é excluída.

Esses mecanismos são relacionados, mas distintos.

| Configuração | Dependentes não carregados | Observação |
|---|---|---|
| DeleteBehavior.Cascade + FK ON DELETE CASCADE aplicada | O banco pode eliminar dependentes | Corresponde ao desenho demonstrado |
| DeleteBehavior.ClientCascade + FK não cascata | A remoção pode falhar se os dependentes não estiverem carregados | A propagação precisa ser realizada pelo EF Core |
| Restrict/NoAction com relação obrigatória | A operação pode ser rejeitada | Depende do estado e da constraint efetiva |

Isso explica por que o professor consegue remover as despesas sem consultar todas elas no DeleteUserAccountUseCase.

A configuração de banco é especialmente relevante quando o caso de uso não carrega a coleção de dependentes.

Fonte: [Microsoft Learn — Cascade Delete](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete).

## 50. Por que o relacionamento obrigatório gerou CASCADE?

Pelas convenções do EF Core, relacionamentos obrigatórios normalmente são configurados com DeleteBehavior.Cascade, enquanto relacionamentos opcionais normalmente utilizam ClientSetNull por padrão.

O modelo do CashFlow possui Expense.UserId do tipo long obrigatório e uma navegação User. A migration anteriormente observada contém ReferentialAction.Cascade.

É importante distinguir convenção de requisito de negócio: uma relação não anulável não significa que CASCADE seja sempre a melhor opção. Se a regra exigir impedir exclusões, configure explicitamente o comportamento apropriado.

Verifique sempre o modelo, a migration gerada e a definição efetivamente aplicada ao banco.

## 51. Como conferir a configuração real do banco?

Consultas somente de leitura podem ajudar a confirmar qual ação ON DELETE está configurada no ambiente que se pretende estudar.

Exemplos para um banco MySQL de desenvolvimento, com nomes de tabela conforme o schema:

```sql
SHOW CREATE TABLE Expenses;
```

Ou:

```sql
SELECT
    CONSTRAINT_NAME,
    TABLE_NAME,
    REFERENCED_TABLE_NAME,
    DELETE_RULE,
    UPDATE_RULE
FROM information_schema.REFERENTIAL_CONSTRAINTS
WHERE CONSTRAINT_SCHEMA = DATABASE()
  AND TABLE_NAME = 'Expenses';
```

A segunda consulta permite observar DELETE_RULE e UPDATE_RULE. O nome e a capitalização da tabela precisam corresponder à instalação utilizada.

Para verificar a nulabilidade da coluna:

```sql
SELECT COLUMN_NAME, IS_NULLABLE, COLUMN_DEFAULT
FROM information_schema.COLUMNS
WHERE TABLE_SCHEMA = DATABASE()
  AND TABLE_NAME = 'Expenses'
  AND COLUMN_NAME = 'UserId';
```

Essas consultas são sugestões de inspeção e não foram executadas por esta documentação.

A regra ON UPDATE é independente da regra ON DELETE. Não confunda a exclusão do registro principal com a alteração do valor da sua chave referenciada.

## 52. Complemento: como alterar a ação em uma migration nova

Se o projeto decidir trocar Cascade por Restrict em um ambiente já migrado, não é suficiente alterar o arquivo histórico da migration ou apenas mudar a opção no Workbench.

Uma abordagem consistente com o controle de versão é:

1. Alterar o comportamento no mapeamento do modelo, conforme os requisitos.
2. Gerar uma nova migration.
3. Revisar a remoção e recriação da constraint.
4. Testar a migration na infraestrutura apropriada.
5. Aplicar a alteração de forma controlada em cada ambiente.

Exemplo ilustrativo da configuração do modelo:

```csharp
modelBuilder.Entity<Expense>()
    .HasOne(expense => expense.User)
    .WithMany()
    .HasForeignKey(expense => expense.UserId)
    .OnDelete(DeleteBehavior.Restrict);
```

Uma migration correspondente pode conter:

```csharp
migrationBuilder.DropForeignKey(
    name: "FK_Expenses_Users_UserId",
    table: "Expenses");

migrationBuilder.AddForeignKey(
    name: "FK_Expenses_Users_UserId",
    table: "Expenses",
    column: "UserId",
    principalTable: "Users",
    principalColumn: "Id",
    onDelete: ReferentialAction.Restrict);
```

A sequência precisa ser revisada e ajustada ao provider real, inclusive quanto ao Down da migration, permissões, integridade existente e efeitos de implantação. Esse exemplo não foi executado nem representa uma mudança solicitada no curso.

Não se recomenda desativar a verificação das foreign keys para contornar uma exclusão que foi legitimamente rejeitada pelo banco. Deve-se tratar os vínculos conforme os requisitos.

## 53. Risco de CASCADE: exclusões acidentais

O professor encerra destacando a facilidade e o risco da propagação automática.

Uma única exclusão de usuário pode eliminar muitas linhas de despesas, e, dependendo das outras relações, linhas em diversas tabelas.

CASCADE oferece um mecanismo de integridade, não uma avaliação da intenção humana.

| Estratégia | Benefício | Risco |
|---|---|---|
| CASCADE | Simplifica a remoção de dependentes exclusivos | Uma exclusão equivocada pode propagar-se |
| RESTRICT | Bloqueia a remoção enquanto existirem vínculos | Exige tratamento explícito dos dependentes |
| SET NULL | Preserva dependentes quando o vínculo é opcional | Pode deixar registros que precisam de nova interpretação no domínio |

A "camada extra de segurança" mencionada pelo professor é uma proteção contra exclusões inadequadas em tabelas relacionadas, não autenticação, autorização, criptografia ou backup.

Uma conta sem dependentes ainda pode ser excluída sob RESTRICT.

## 54. Complemento: salvaguardas em aplicações reais

Para uma operação potencialmente irreversível, controles adicionais podem ser adequados conforme o risco:

- Confirmar claramente a intenção de encerrar a conta e o efeito sobre seus registros.
- Solicitar reautenticação recente ou confirmação de uma credencial conforme a política.
- Restringir a operação ao titular autenticado; administrar exclusões de terceiros por fluxo separado.
- Registrar eventos de auditoria necessários, sem guardar senhas ou dados pessoais desnecessários.
- Definir a política de retenção, recuperação e revogação de sessões.
- Testar as constraints e a existência de dependentes antes de mudanças em ambientes compartilhados.
- Planejar monitoramento, operação transacional e tratamento de falhas.
- Considerar o volume e o custo das exclusões em cascata, inclusive bloqueios e impacto em operações concorrentes.

Aula 212 não implementa esses controles adicionais. Authorize e a identificação da conta via ILoggedUser já são partes importantes do fluxo, mas não encerram toda a análise de segurança.

## 55. Complemento: hard delete, soft delete e anonimização

O código da aula efetua hard delete: a remoção física da linha da conta e das despesas conforme a cascata.

Outras estratégias existem.

| Estratégia | Comportamento | Consideração |
|---|---|---|
| Hard delete | Elimina as linhas da base ativa | Dependentes e réplicas exigem tratamento adequado |
| Soft delete | Mantém a linha e altera um flag/status | ON DELETE não é disparado por um UPDATE de flag |
| Anonimização | Busca retirar a possibilidade de identificar a pessoa | Não equivale apenas a ocultar o nome ou remover UserId |
| Retenção controlada | Mantém dados exigidos por finalidade/obrigação válida | Exige política e controle de acesso adequados |

Soft delete pode auxiliar recuperação operacional, mas não significa que o dado pessoal foi eliminado. A estratégia deve respeitar as obrigações aplicáveis.

No CashFlow didático, Remove e SaveChanges produzem a exclusão física no banco observado.

## 56. Complemento: o que acontece com tokens após excluir a conta?

O JWT já emitido não deixa automaticamente de ter uma assinatura válida apenas porque a linha do usuário foi removida.

Na configuração anterior do projeto, ILoggedUser procura a entidade correspondente à claim UserIdentifier. Após a exclusão, uma requisição que tente recuperá-la pode não encontrar nenhuma conta.

Como a implementação reconstruída utiliza FirstAsync, isso pode produzir uma exceção se o usuário não existir.

É importante definir explicitamente o comportamento de um token autenticável criptograficamente que aponta para uma conta encerrada:

- Impedir o acesso de usuários inexistentes ou desativados.
- Invalidar sessões ou tokens conforme a política.
- Tratar ausências de forma coerente, evitando erros genéricos inesperados.
- Não confiar somente em claims para permitir operações que dependam de uma conta ativa.

Uma resposta como 401, 403 ou 404 vai depender do desenho de autenticação, autorização, privacidade e do contrato da API. A gravação não demonstra nova requisição com o token antigo após excluir a conta.

Esse cuidado complementa o estudo de revogação de tokens da aula 210.

## 57. DELETE e idempotência

O método DELETE tem semântica idempotente: repetir a mesma requisição não deve produzir novas exclusões diferentes daquelas pretendidas originalmente.

Isso não exige que todas as repetições retornem exatamente o mesmo status.

No caso da exclusão da própria conta, a primeira requisição pode retornar 204. Uma repetição pode ser rejeitada porque a conta deixou de existir, a sessão foi revogada ou a identidade já não é válida para aquela operação.

O estado pretendido — conta inexistente — permanece alcançado. A política de resposta para ausência deve ser definida de forma coerente pela aplicação.

O fluxo atual utiliza ILoggedUser e FindAsync; não se deve afirmar que ele trata todas as repetições sem erros, pois a transcrição não mostra esse cenário.

Referência: [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110.html).

## 58. Preparando os testes unitários da próxima etapa

A aula demonstra a execução manual. Os testes automatizados constituem uma etapa natural posterior.

Cenário unitário sugerido:

```csharp
[Fact]
public async Task Success()
{
    var user = UserBuilder.Build();

    var writeRepo =
        new Mock<IUserWriteOnlyRepository>();

    writeRepo.Setup(repo => repo.Delete(user))
        .Returns(Task.CompletedTask);

    var unitOfWork = new Mock<IUnitOfWork>();

    unitOfWork.Setup(uow => uow.Commit())
        .Returns(Task.CompletedTask);

    var useCase = new DeleteUserAccountUseCase(
        LoggedUserBuilder.Build(user),
        writeRepo.Object,
        unitOfWork.Object);

    await useCase.Execute();

    writeRepo.Verify(
        repo => repo.Delete(user),
        Times.Once());

    unitOfWork.Verify(
        uow => uow.Commit(),
        Times.Once());
}
```

Esse teste comprovaria que o caso de uso encaminha a entidade do usuário logado para exclusão e solicita a persistência.

Um mock de repositório não executa a constraint do MySQL. Portanto, esse teste não prova que as despesas foram removidas em cascata. Isso exige a integração com armazenamento apropriado.

É um exemplo adicional, não um teste já apresentado ou aprovado na gravação.

## 59. Preparando os testes de integração

O caso de exclusão de conta modifica o estado da fixture de maneira destrutiva. Relembre o problema de alteração de senha discutido na aula 211: não se pode presumir que uma conta excluída por um método continua existente para outro.

Cenários recomendados:

| Cenário | Verificação |
|---|---|
| Conta sem despesas | DELETE autenticado retorna 204 e a conta é removida |
| Conta com despesas | DELETE retorna 204 e as despesas daquela conta são removidas |
| Duas contas diferentes | Os registros da outra conta permanecem |
| Solicitação sem autenticação | A action protegida não é acessível |
| Repetição da exclusão | Comportamento coerente com o contrato de autenticação e ausência |
| Login ou sessão após exclusão | Conta encerrada não pode continuar utilizando operações protegidas |
| Constraint restritiva, se aplicável | Exclusão rejeitada sem efeito parcial |

Para testar a cascata real do MySQL, é necessário exercitar um ambiente de teste relacional com as constraints aplicadas. As fixtures anteriores utilizam EF Core InMemory, que não reproduz todas as ações de integridade referencial de um banco real.

Em particular, uma cascata de entidades rastreadas no EF Core pode funcionar em alguns testes InMemory, sem comprovar a existência e o comportamento da constraint ON DELETE CASCADE no MySQL.

Utilize dados descartáveis e isolados. Nunca execute testes destrutivos de exclusão sobre contas de produção.

## 60. Resultado observado e evolução do projeto

| Verificação | Resultado narrado |
|---|---|
| Consulta do perfil antes da exclusão | Usuário autenticado encontrado |
| DELETE /api/user | 204 No Content |
| Consulta de Users após a exclusão | Conta removida |
| Consulta de Expenses após a exclusão | Despesas da conta removidas |
| Teste de configuração SET NULL com UserId obrigatório | Configuração rejeitada |
| Configuração final da foreign key | CASCADE preservado |

A gravação não demonstra a execução de um DELETE com RESTRICT ou NO ACTION, nem uma operação funcional SET DEFAULT. Essas ações foram explicadas conceitualmente.

A última contagem automatizada confirmada permanece 121 testes aprovados na aula 211.

## 61. Armadilhas comuns e correções

| Armadilha | Correção |
|---|---|
| Receber arbitrariamente o ID de uma conta a excluir | Usar a identidade autenticada para o endpoint de exclusão própria |
| Presumir que Authorize garante existência permanente da conta | Tratar o estado atual da conta e a possibilidade de concorrência |
| Afirmar que AsNoTracking impede qualquer exclusão | Uma entidade detached pode ser anexada e marcada como Deleted |
| Acreditar que ! impede null em runtime | O operador altera apenas a análise estática |
| Chamar Remove e esquecer Commit | Persistir a unidade de trabalho |
| Afirmar que NO ACTION permite referências órfãs | A constraint continua sendo aplicada |
| Tratar RESTRICT e NO ACTION como diferentes no InnoDB | Nesse contexto, ambos rejeitam a exclusão com dependentes |
| Configurar SET NULL em uma coluna NOT NULL | Modelar a relação como opcional, se fizer sentido |
| Presumir suporte de SET DEFAULT porque existe no enum | Verificar o SGBD; InnoDB rejeita essa ação |
| Aplicar CASCADE indiscriminadamente | Avaliar o ciclo de vida dos dados por relacionamento |
| Confundir Cascade no EF Core com constraint efetivamente aplicada | Conferir modelo, migration e schema real |
| Alterar migration histórica já aplicada | Criar migration controlada para mudar a constraint |
| Testar cascata apenas com mock ou InMemory | Complementar com integração no banco relacional |
| Equiparar exclusão de conta a conformidade integral com LGPD | Avaliar direitos, retenção e os demais tratamentos de dados |

## 62. Exercícios de revisão

**1. Qual endpoint é utilizado para excluir a própria conta?**

DELETE /api/user.

**2. Por que a requisição não precisa enviar o ID do usuário?**

Porque a identidade é recuperada pelo serviço ILoggedUser a partir da conta autenticada.

**3. Quais dependências são utilizadas por DeleteUserAccountUseCase?**

ILoggedUser, IUserWriteOnlyRepository e IUnitOfWork.

**4. Qual método foi acrescentado ao repositório write-only?**

Task Delete(User user).

**5. Por que o professor chama FindAsync antes de Remove?**

Para obter uma entidade associada ao contexto de persistência, a partir da chave primária do usuário autenticado.

**6. FindAsync sempre executa SQL?**

Não. Pode retornar uma instância que o contexto já rastreia.

**7. O que FindAsync retorna quando não encontra uma entidade?**

Null.

**8. O operador ! impede que uma variável contenha null?**

Não. Ele suprime advertências da análise estática de nulabilidade.

**9. Uma entidade consultada com AsNoTracking não pode ser excluída?**

Pode ser excluída se for associada corretamente ao contexto e marcada para remoção.

**10. Qual é a função de Remove?**

Preparar a exclusão da entidade no change tracker.

**11. Qual etapa efetiva a persistência da exclusão?**

IUnitOfWork.Commit, que utiliza SaveChangesAsync na implementação do curso.

**12. Qual é o relacionamento entre Users e Expenses?**

Um-para-muitos: uma conta pode ter várias despesas; cada despesa atual aponta para uma conta.

**13. Qual coluna representa a foreign key?**

Expenses.UserId, que referencia Users.Id.

**14. Em qual tabela a ação ON DELETE está definida?**

Na tabela dependente Expenses, na restrição de foreign key que referencia Users.

**15. Qual regra foi aplicada no CashFlow?**

ON DELETE CASCADE, representada por ReferentialAction.Cascade na migration.

**16. Por que as despesas foram excluídas sem um foreach no caso de uso?**

Porque o banco propagou a exclusão da conta para as linhas dependentes configuradas em cascata.

**17. Excluir uma despesa remove automaticamente a conta?**

Não. A cascata descrita é da tabela referenciada para a tabela dependente.

**18. Qual o efeito de RESTRICT quando existem despesas vinculadas?**

Impede a exclusão da conta enquanto os dependentes ainda a referenciarem.

**19. NO ACTION permite deixar foreign keys inválidas no MySQL/InnoDB?**

Não. No InnoDB equivale a RESTRICT nesse contexto.

**20. O que SET NULL faz em um relacionamento compatível?**

Preserva a linha dependente e atribui NULL à chave estrangeira quando o principal é eliminado.

**21. Por que o Workbench rejeitou SET NULL?**

Porque Expenses.UserId não permite valores nulos.

**22. SET DEFAULT é aceito pelo MySQL/InnoDB?**

Não para uma ação referencial de foreign key, embora exista no enum do EF Core e o MySQL suporte defaults normais de colunas.

**23. Se outra relação da conta estiver em RESTRICT, CASCADE em Expenses garante a exclusão?**

Não. A constraint restritiva adicional pode impedir a operação.

**24. Qual é a diferença entre DeleteBehavior.Cascade e ReferentialAction.Cascade?**

DeleteBehavior configura o comportamento do modelo do EF Core; ReferentialAction descreve a ação referencial em operações da migration.

**25. Basta um teste unitário com mock comprovar que as despesas foram removidas no MySQL?**

Não. Ele comprova as interações com as dependências. Uma integração relacional pode verificar a constraint real.

**26. O DELETE da conta invalida automaticamente todos os JWTs já emitidos?**

Não necessariamente. A política de validação, a existência da conta e a revogação de sessões precisam ser tratadas.

**27. Qual foi o HTTP observado no Swagger ao excluir a conta?**

204 No Content.

**28. Por que a escolha de CASCADE envolve risco de exclusão acidental?**

Porque a remoção de uma linha principal pode propagá-la para muitas linhas dependentes.

**29. Encerrar uma conta exige apagar imediatamente todos os dados em qualquer situação sob a LGPD?**

Não. Devem ser considerados os direitos de eliminação, as finalidades do tratamento e as hipóteses legais de conservação.

**30. Qual foi o resultado de testes automatizados da aula 212?**

Ela não apresenta uma nova execução da suíte. O último resultado relatado na aula anterior foi de 121 testes aprovados.

## 63. Mapa mental e conclusão

```mermaid
mindmap
  root((Excluir conta do usuario))
    API
      DELETE api/user
      Authorize
      Identidade do titular
      HTTP 204
    Application
      DeleteUserAccountUseCase
      ILoggedUser
      IUserWriteOnlyRepository
      IUnitOfWork
    EF Core
      FindAsync
      AsNoTracking
      Remove
      Deleted
      SaveChanges
      Null-forgiving
    Banco relacional
      Users.Id
      Expenses.UserId
      Relacao um-para-muitos
      Foreign key
      ReferentialAction
        Cascade
        Restrict
        NoAction
        SetNull
        SetDefault
    Demonstracao
      Conta removida
      Despesas associadas removidas
      SetNull rejeitado
      Cascade mantido
    Complementos
      MySQL InnoDB
      DeleteBehavior
      Privacidade e retencao
      Exclusoes acidentais
      Revogacao de sessoes
      Integracao relacional
```

A exclusão de conta encerra o conjunto básico de funcionalidades de gerenciamento de usuário do CashFlow. A implementação é curta porque reutiliza os serviços de identidade, o repositório de escrita e a unidade de trabalho.

A ação em cascata demonstra a importância das decisões de modelagem do banco: comportamentos definidos nas constraints podem repercutir em toda a aplicação, mesmo quando o código do caso de uso não menciona as entidades dependentes.

A principal lição é escolher ações referenciais conscientemente, compreender as particularidades do SGBD e verificar tanto os efeitos esperados quanto as exclusões que não devem acontecer.

### Referências técnicas e jurídicas complementares

- [Microsoft Learn — DbSet.FindAsync](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.findasync)
- [Microsoft Learn — DbSet.Remove](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.dbset-1.remove)
- [Microsoft Learn — Cascade Delete no EF Core](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete)
- [Microsoft Learn — Enum DeleteBehavior](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.deletebehavior)
- [Microsoft Learn — Enum ReferentialAction](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.migrations.referentialaction)
- [Microsoft Learn — Transações no EF Core](https://learn.microsoft.com/pt-br/ef/core/saving/transactions)
- [Microsoft Learn — Estratégias de testes com EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- [MySQL 8.0 Reference Manual — FOREIGN KEY Constraints](https://dev.mysql.com/doc/refman/8.0/en/create-table-foreign-keys.html)
- [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110.html)
- [OWASP — Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [Lei nº 13.709/2018 — Lei Geral de Proteção de Dados Pessoais](https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm)
- [ANPD — Direitos dos titulares](https://www.gov.br/anpd/pt-br/assuntos/titular-de-dados/direito-dos-titulares)
