# Aula 195 — Relatórios PDF e Excel: autorização por roles, ClaimTypes.Role, HTTP 403, FilterByMonth, decimal e F2

> **Objetivo:** restringir os endpoints de relatórios a administradores, incluir a role do usuário no JWT, garantir que os relatórios contenham apenas despesas da conta autenticada e personalizar os documentos, corrigindo a apresentação dos valores monetários.
>
> **Pré-requisitos:** [Aula 123 — FilterByMonth](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md), [Aula 126 — Formatação no Excel](126_Relatorio_Excel_ClosedXML_AdjustToContents_Const_CurrencySymbol_NumberFormat_Format.md), [Aula 132 — Metadados do PDF](132_Relatorio_PDF_MigraDoc_Document_CreateDocument_Metadata_Styles_Normal_Interpolacao.md), [Aula 134 — Total de despesas](134_Relatorio_PDF_MigraDoc_AddParagraph_AddFormattedText_String_Format_LINQ_Sum.md), [Aula 141 — Formatação do valor de cada despesa](141_Relatorio_PDF_Segunda_Linha_DateTime_ToString_LongDate_ShortTime_Amount_String_Interpolation.md), [Aula 153 — Entidade User e Roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md), [Aula 164 — JWT e claims](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md), [Aula 168 — Autenticação JWT](168_Autenticacao_JWT_AddAuthentication_AddJwtBearer_Middleware_TokenValidationParameters_ClockSkew.md) e [Aula 194 — Isolamento das despesas](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md).
>
> **Fonte:** transcrição TXT fornecida pelo aluno, lida diretamente, 500 linhas, último marcador em 17min32s. O professor promove manualmente a conta 2 para administradora, aplica Authorize com Roles no controller de relatórios, inclui ClaimTypes.Role no gerador JWT, demonstra HTTP 403 para membro do time e acesso ao endpoint pela administradora, filtra despesas por mês e usuário, substitui nomes fixos nos documentos e formata valores do PDF com F2. Ao final, gera o PDF de maio de 2024 para a administradora e verifica cinco despesas próprias.
>
> **Fidelidade:** os exemplos são reconstruídos da narração e dos materiais anteriores, não extraídos do código-fonte. A constante Roles.ADMIN segue a convenção documentada na aula 153; seu valor textual exato não é reproduzido como fato, porque a transcrição atual pronuncia administrator e a aula 153 utilizou um valor ilustrativo diferente. Os nomes dos métodos auxiliares e a ordem dos parâmetros de FilterByMonth e CreateDocument são adotados de forma consistente para fins didáticos. Não se reproduzem credenciais ou tokens reais da demonstração. O código de intervalo mensal preserva a intenção do filtro anterior; limites semiabertos são apresentados como alternativa complementar. A gravação contém uma troca verbal entre PDF e Excel na explicação de F2; o contexto deixa claro que a correção de interpolação se aplica ao PDF, enquanto o Excel já tem formato numérico. Os testes observados são manuais: PDF 403 para membro do time, entrada no endpoint pela administradora e PDF final 200 com cinco despesas. Não há geração final de Excel demonstrada nem execução de testes automatizados. Os complementos técnicos foram identificados separadamente e conferidos com referências oficiais onde indicado. Nenhum fragmento foi compilado independentemente.

## 1. Continuação da adequação dos casos de uso

Nas aulas 193 e 194, os cinco casos de uso CRUD passaram a considerar o usuário autenticado.

Restavam os relatórios em PDF e Excel.

O professor observa que o controller responsável pelos relatórios ainda não contém o atributo Authorize. Consequentemente, a proteção declarativa utilizada no controller de despesas ainda não foi aplicada a esse controller.

A aula resolve quatro responsabilidades:

| Responsabilidade | Implementação pretendida |
|---|---|
| Identificar a conta | JWT Bearer |
| Restringir o acesso ao endpoint | Role de administrador |
| Restringir os dados do relatório | Filtro por mês e UserId |
| Personalizar o documento | Nome da conta e formatação dos valores |

As duas regras de autorização são cumulativas: o usuário deve possuir a role necessária e os dados devem pertencer à própria conta.

## 2. Autenticação versus autorização

Autenticação estabelece a identidade associada à requisição.

Autorização decide se essa identidade pode executar determinada ação.

Um membro do time pode autenticar-se corretamente e, ainda assim, não possuir a permissão necessária para gerar relatórios.

```text
Credencial válida
    -> identidade autenticada

Identidade autenticada + role exigida
    -> autorização para o endpoint

Identidade autorizada + filtro de propriedade
    -> dados acessíveis à conta
```

É importante não confundir autorização do endpoint com autorização sobre todos os recursos manipulados dentro dele.

## 3. Role: papel de um usuário no sistema

Uma role representa um papel atribuído a uma identidade.

No CashFlow, o professor utiliza dois níveis:

| Papel | Comportamento pretendido nesta aula |
|---|---|
| Membro do time | Pode utilizar os fluxos de despesas permitidos, mas não gerar relatórios |
| Administrador | Pode acessar os endpoints de relatórios, limitados às próprias despesas |

A propriedade User.Role foi introduzida anteriormente no modelo de usuários.

A aula 153 documentou essa propriedade como string e uma classe estática Roles contendo constantes.

O professor utiliza a expressão enum durante a explicação, porém a implementação retomada é uma classe estática com constantes string. Não se deve confundir esse padrão com um enum real de C#.

## 4. RBAC — Role-Based Access Control

**Complemento conceitual.**

RBAC é um modelo de controle de acesso baseado nos papéis atribuídos aos usuários.

Em vez de definir individualmente a permissão de cada pessoa para cada endpoint, a aplicação pode definir quais papéis permitem determinadas operações.

```text
Usuário -> Role -> Permissões
```

Nesta aula:

```text
Membro do time -> não pode gerar relatório
Administrador -> pode gerar relatório
```

Esse é um exemplo simples de autorização baseada em roles, não uma implementação completa de um sistema corporativo de RBAC.

Não foram introduzidos hierarquia de papéis, múltiplas roles por conta, tabelas de permissões granulares ou administração de permissões pela API.

## 5. Alterando o papel de uma conta no banco

Inicialmente, as três contas existentes possuem o papel de membro do time.

O professor utiliza o editor de registros do MySQL Workbench para alterar a coluna Role da conta de ID 2 para o valor correspondente ao administrador.

Depois da alteração:

| Conta | Papel |
|---|---|
| ID 1 | Membro do time |
| ID 2 | Administrador |
| ID 3 | Membro do time, sem alteração narrada |

A ferramenta apresenta a consulta de atualização para confirmação, e o professor aplica a mudança.

Um SQL conceitual equivalente é:

```sql
UPDATE Users
SET Role = @administratorRole
WHERE Id = 2;
```

O parâmetro representa o valor textual efetivo de Roles.ADMIN na solução. O SQL não foi capturado literalmente.

Essa manipulação manual prepara um cenário didático de teste.

## 6. Por que o cadastro público não cria administradores?

O professor explica que a API de cadastro cria membros do time.

Para preparar a demonstração, imagina que outro software ou processo autorizado possa provisionar contas administrativas.

A mudança manual não representa uma nova funcionalidade de administração de usuários implementada na API.

**Complemento de segurança:** o cliente não deve conseguir elevar sua própria role simplesmente enviando um campo adicional no request de registro ou atualização de perfil.

A atribuição de privilégios deve ser controlada pelo servidor, com autorização adequada, auditoria e regras de provisionamento.

O projeto ainda não implementa esse processo administrativo nesta aula.

## 7. Aplicando Authorize ao ReportController

A autorização simples poderia ser declarada assim:

```csharp
[Authorize]
public class ReportController : ControllerBase
{
    // Endpoints existentes.
}
```

Nesse cenário, o requisito padrão de autorização exige uma identidade autenticada, conforme a configuração existente.

O professor, porém, acrescenta uma restrição de role:

```csharp
[Authorize(Roles = Roles.ADMIN)]
public class ReportController : ControllerBase
{
    // Endpoints de PDF e Excel existentes.
}
```

Os demais atributos, rotas e métodos do controller permanecem preservados.

O requisito aplicado ao controller afeta suas actions, salvo modificações explícitas na configuração efetiva, como AllowAnonymous. Não foi demonstrada nenhuma exceção desse tipo no controller de relatórios.

## 8. O significado de Roles = Roles.ADMIN

O primeiro Roles é a propriedade do atributo AuthorizeAttribute.

O segundo Roles é o nome da classe estática definida na solução.

ADMIN é uma constante que representa a role administrativa.

```text
AuthorizeAttribute.Roles
        recebe
Roles.ADMIN
```

A propriedade do atributo aceita uma string contendo a role ou uma lista de roles separadas por vírgulas.

O uso de uma constante evita repetir manualmente o mesmo literal em vários pontos do código.

A grafia e o valor exato da constante precisam coincidir com a implementação real de Roles.cs e com os valores persistidos em User.Role.

## 9. Const versus static readonly

**Complemento de linguagem C#.**

Argumentos de atributos precisam ser expressões permitidas em metadados, resolvíveis em tempo de compilação.

Uma constante string é apropriada para essa configuração:

```csharp
public const string ADMIN = "Administrator";
```

O valor Administrator acima é apenas ilustrativo. Não confirma o literal do curso.

Uma referência static readonly não pode ser utilizada da mesma forma como argumento de atributo:

```csharp
public static readonly string ADMIN = "Administrator";

// Não é uma constante de compilação para o atributo.
```

Além de reduzir strings espalhadas, const atende à necessidade sintática do atributo.

Em soluções com múltiplos assemblies, constantes podem ser incorporadas ao código compilado dos consumidores. Alterações exigem recompilar os consumidores para refletir o novo valor.

## 10. Múltiplas roles e combinação de requisitos

**Complemento, não implementado na aula.**

Um atributo com roles separadas por vírgula expressa uma alternativa entre elas:

```csharp
[Authorize(Roles = "Administrator,Auditor")]
```

A identidade precisa satisfazer pelo menos uma das roles desse requisito.

Dois atributos separados normalmente representam requisitos cumulativos:

```csharp
[Authorize(Roles = "Administrator")]
[Authorize(Roles = "Auditor")]
```

A identidade deve satisfazer ambos, considerando as demais políticas aplicadas.

O curso utiliza apenas uma role administrativa no controller.

Quando a autorização se torna mais complexa, políticas nomeadas e handlers de autorização podem expressar requisitos de forma mais flexível. Isso não foi acrescentado à implementação narrada.

## 11. Por que precisamos modificar o JWTTokenGenerator?

Antes da aula, o gerador incluía claims de nome e identificador do usuário.

Reconstrução parcial da configuração anterior:

```csharp
new Claim(ClaimTypes.Name, user.Name),
new Claim(ClaimTypes.Sid, user.UserIdentifier.ToString())
```

O token fornecia identidade, mas ainda não transportava a role necessária à autorização declarativa do relatório.

A simples presença de User.Role no banco não faz essa informação aparecer automaticamente no principal autenticado.

O professor decide incluir a role na emissão do JWT.

## 12. Adicionando ClaimTypes.Role

A alteração central é acrescentar uma terceira claim:

```csharp
new Claim(ClaimTypes.Role, user.Role)
```

Reconstrução da identidade usada na geração:

```csharp
var identity = new ClaimsIdentity(new[]
{
    new Claim(ClaimTypes.Name, user.Name),
    new Claim(
        ClaimTypes.Sid,
        user.UserIdentifier.ToString()),
    new Claim(ClaimTypes.Role, user.Role)
});
```

Essa identidade continua sendo utilizada pelo mecanismo de emissão estudado na aula 164, como Subject de SecurityTokenDescriptor.

| Claim | Conteúdo no curso |
|---|---|
| ClaimTypes.Name | Nome do usuário |
| ClaimTypes.Sid | Identificador GUID convertido em string |
| ClaimTypes.Role | Papel recuperado de User.Role |

O restante da configuração de assinatura e expiração do JWT não é alterado nesta gravação.

## 13. Claim de role, ClaimsPrincipal e IsInRole

Após validar o JWT, o mecanismo de autenticação constrói uma identidade e um ClaimsPrincipal para a requisição.

A autorização por roles verifica se o principal possui o papel exigido.

Um equivalente conceitual da verificação é:

```csharp
bool isAdministrator = User.IsInRole(Roles.ADMIN);
```

Aqui User representa o ClaimsPrincipal disponível no contexto do controller, e não a entidade User de Domain.

A propriedade RoleClaimType da identidade determina qual tipo de claim é utilizado na identificação de roles.

**Complemento:** o tipo textual da claim no JWT pode diferir da constante ClaimTypes.Role em razão do mapeamento de claims. Caso a role esteja presente no payload, mas a autorização falhe, é necessário verificar a configuração de mapeamento e RoleClaimType.

Não foi demonstrada alteração nessa configuração porque a estratégia funcionou na execução observada.

A existência de uma claim no token bruto não comprova autenticidade. A confiança vem da validação do JWT pelo esquema configurado.

## 14. Pipeline: por que o breakpoint não é atingido?

O professor coloca um breakpoint na action de geração de PDF.

A autorização é verificada antes da execução normal da action.

```text
Requisição HTTP
      |
      v
Autenticação JWT Bearer
      |
      v
Autorização: role administrativa?
      |
      +-- Não -> resposta de recusa
      |
      +-- Sim -> executa action
```

Se a identidade válida não atender ao requisito administrativo, o pipeline retorna a resposta de proibição sem executar a lógica da action.

Essa é a razão pela qual o breakpoint no endpoint de PDF não é atingido para o membro do time.

## 15. Diferença entre HTTP 401 e HTTP 403

| Status | Significado geral | Exemplo no CashFlow |
|---|---|---|
| 401 Unauthorized | Credencial válida para o recurso não fornecida | Token ausente, inválido ou expirado, conforme o esquema |
| 403 Forbidden | Requisição compreendida, acesso recusado | Token válido de membro do time em endpoint administrativo |
| 404 Not Found | Recurso inexistente ou existência não revelada | Despesa alheia em caso de uso protegido por propriedade |
| 200 OK | Solicitação processada com sucesso | PDF gerado e disponibilizado |

O nome Unauthorized do status 401 pode induzir a confusão. Em um fluxo JWT Bearer típico, ele se relaciona à falha de autenticação, enquanto 403 corresponde a uma identidade autenticada que não satisfaz um requisito de acesso.

A resposta 401 deve conter um desafio de autenticação apropriado, conforme o protocolo HTTP. A configuração concreta do esquema determina os detalhes.

A aula demonstra 403; não realiza um novo teste de 401 nesta gravação.

## 16. Primeiro teste: membro do time tenta gerar PDF

O professor realiza novo login com a conta de ID 1.

Depois, fornece o token recebido ao Swagger e solicita o PDF referente a maio de 2024.

Resultado observado:

| Etapa | Resultado |
|---|---|
| Login | Bem-sucedido |
| Role da conta | Membro do time |
| Endpoint solicitado | Relatório PDF |
| Breakpoint na action | Não atingido |
| Resposta | HTTP 403 Forbidden |

Ele repete a chamada e confirma novamente que a action não é executada.

O resultado demonstra a proteção administrativa no endpoint de PDF para o cenário observado.

Não é uma falha de geração do PDF: a geração nem chega a ser iniciada.

## 17. Segundo teste: administradora acessa o endpoint

O professor realiza novo login com a conta de ID 2, cujo papel foi modificado no banco.

Substitui a credencial no Swagger e solicita o mesmo endpoint.

Dessa vez, a execução atinge o breakpoint dentro da action.

O requisito de role foi atendido.

O professor interrompe a execução para continuar as alterações nos casos de uso. Essa etapa demonstra que a autorização permitiu a entrada na action, mas ainda não constitui a confirmação do PDF final.

O documento completo será gerado no fim da aula.

## 18. A role do JWT representa o momento da emissão

**Complemento de segurança.**

Um JWT autocontido normalmente carrega uma fotografia das claims no instante de emissão.

Alterar User.Role no banco não reescreve automaticamente tokens anteriormente emitidos.

Exemplo:

```text
T0: conta possui role de administrador
T1: token é emitido com essa role
T2: role da conta é removida no banco
T3: token antigo ainda pode ser aceito até expirar,
    se não houver verificação adicional ou revogação
```

Na gravação, o professor obtém tokens novos depois de modificar as roles e o gerador.

Para ambientes reais, mudanças de privilégios podem exigir estratégias como validade curta, revogação, versão de credencial ou validação adicional de autorização. Cada estratégia possui custos e requisitos arquiteturais.

A implementação da aula não adiciona revogação nem reconsulta obrigatória da role no banco a cada autorização do controller.

## 19. Autorização administrativa não significa acesso global

O requisito Roles.ADMIN controla quem pode invocar o endpoint.

Ele não altera automaticamente o conjunto de despesas que deve compor o documento.

O professor estabelece explicitamente que o relatório deve conter apenas despesas do próprio usuário.

```text
Administrador da conta 2
    |
    +-- pode chamar o endpoint
    |
    +-- relatório contém apenas UserId = 2
```

Essa é a regra de negócio do CashFlow nesta aula.

Em outros sistemas, um administrador pode ter permissão para emitir relatórios consolidados de várias contas. Não é o comportamento implementado aqui.

## 20. ILoggedUser nos casos de uso de relatório

O professor já havia preparado a injeção de ILoggedUser nos casos de uso de geração de PDF e Excel.

A dependência segue o padrão:

```csharp
private readonly ILoggedUser _loggedUser;

// Receber ILoggedUser no construtor e atribuir o campo.
```

No início da execução:

```csharp
var loggedUser = await _loggedUser.Get();
```

A entidade retornada fornece:

- Id: utilizado para restringir a consulta.
- Name: utilizado para personalizar o documento.

O caso de uso não deve aceitar livremente outro proprietário informado pelo cliente.

## 21. Alterando FilterByMonth

A consulta anterior recebia apenas o mês de referência:

```csharp
Task<List<Expense>> FilterByMonth(DateOnly date);
```

O novo contrato também recebe User:

```csharp
Task<List<Expense>> FilterByMonth(
    User user, DateOnly date);
```

A ordem User, date é adotada para manter consistência com GetById(User, id) das aulas anteriores. A transcrição não permite confirmar a ordem literal.

No PDF e no Excel:

```csharp
var expenses = await _repository
    .FilterByMonth(loggedUser, month);
```

A mudança exige atualizar a interface, o repositório e todos os consumidores pertinentes.

## 22. Acrescentando a condição de propriedade ao filtro mensal

O professor modifica o Where existente para exigir que Expense.UserId corresponda ao ID do usuário recebido.

A mudança essencial é:

```csharp
.Where(expense =>
    expense.Date >= startDate &&
    expense.Date <= endDate &&
    expense.UserId == user.Id)
```

O trecho exemplifica a composição com os limites mensais da consulta anterior.

Os nomes startDate e endDate e a comparação de limites são ilustrativos; preservar os limites e a ordenação efetivamente utilizados na solução.

O objetivo é satisfazer simultaneamente o período e a propriedade da despesa.

| Critério | Pergunta |
|---|---|
| Data de início | A despesa pertence ao período? |
| Data de fim | A despesa está dentro do limite final? |
| UserId | A despesa pertence à conta autenticada? |

Nenhum dos critérios substitui os demais.

## 23. Complemento: intervalos de datas semiabertos

Uma maneira robusta de expressar um mês inteiro é utilizar o início do mês inclusive e o início do mês seguinte exclusivo.

```csharp
var start = new DateTime(
    month.Year, month.Month, 1);

var endExclusive = start.AddMonths(1);

var expenses = await _dbContext.Expenses
    .AsNoTracking()
    .Where(e =>
        e.UserId == user.Id &&
        e.Date >= start &&
        e.Date < endExclusive)
    .ToListAsync();
```

Essa variante evita precisar calcular o último instante representável do último dia do mês.

Preservar a ordenação da consulta anterior quando ela fizer parte do contrato do relatório.

Se os dados estiverem armazenados em UTC, a definição do mês e de seus limites precisa respeitar a política de fuso horário da aplicação.

A aula 195 não refatora a estratégia de limites temporais; acrescenta somente a propriedade ao filtro existente.

## 24. Consulta SQL conceitual

Uma representação possível da consulta com limites semiabertos é:

```sql
SELECT e.*
FROM Expenses AS e
WHERE e.UserId = @userId
  AND e.Date >= @start
  AND e.Date < @endExclusive;
```

O SQL é ilustrativo e não foi capturado na gravação.

Aplicar as condições antes da materialização evita carregar as despesas de outras contas para depois descartá-las em memória.

O mesmo conjunto filtrado deve alimentar o cálculo do total e a geração das linhas do relatório.

Se o total fosse calculado a partir de uma consulta sem UserId, o documento ainda poderia revelar informações de outros usuários mesmo que suas linhas estivessem filtradas.

## 25. PDF: personalizando CreateDocument

O professor identifica um autor fixo nos metadados do documento.

Ele altera CreateDocument para receber o nome do autor.

Reconstrução parcial:

```csharp
private Document CreateDocument(
    DateOnly month, string author)
{
    var document = new Document();

    document.Info.Author = author;

    // Preservar título, estilos e demais metadados.

    return document;
}
```

No caso de uso:

```csharp
var document = CreateDocument(
    month, loggedUser.Name);
```

A ordem e os nomes dos parâmetros são ilustrativos, preservando a finalidade narrada.

Info.Author é um metadado do documento PDF. Ele não corresponde necessariamente a um texto visível na página.

## 26. PDF: personalizando o cabeçalho

O professor encontra também um nome fixo no método que cria o cabeçalho com foto de perfil e nome.

Ele passa a receber string name e utiliza interpolação:

```csharp
$"Hey {name}"
```

A saudação Hey corresponde à pronúncia registrada. O literal e o nome exato do método auxiliar não são confirmados integralmente.

Exemplo de chamada conceitual:

```csharp
CreateHeader(section, loggedUser.Name);
```

O nome passa a refletir a conta autenticada.

A aula altera o texto e os metadados, mas não demonstra obtenção dinâmica de uma foto de perfil de cada usuário. A imagem existente não deve ser descrita como personalizada sem evidência.

## 27. Estrutura consolidada do fluxo PDF

O seguinte pseudocódigo C# reúne as alterações sem reconstruir todos os métodos de layout das aulas 132 a 143:

```csharp
var loggedUser = await _loggedUser.Get();

var expenses = await _repository
    .FilterByMonth(loggedUser, month);

// Preservar o retorno antecipado de relatório vazio,
// se previsto pelo contrato existente.

var document = CreateDocument(
    month, loggedUser.Name);

// Criar página e cabeçalho com loggedUser.Name.
// Calcular total a partir de expenses.
// Gerar as linhas das despesas filtradas.
// Renderizar o documento e devolver os bytes.
```

O professor percorre os métodos auxiliares existentes e conclui que não precisa alterar sua maior parte.

As mudanças efetivas concentram-se na consulta, no nome e na formatação monetária.

## 28. Excel: removendo o nome fixo

No caso de uso de Excel, o professor também recupera o usuário atual e passa a entidade para FilterByMonth.

O nome fixo anteriormente utilizado no documento é substituído por:

```csharp
loggedUser.Name
```

O Visual Studio novamente introduz uma referência com underline, e o professor corrige para a variável que representa a entidade.

| Variável | Tipo | Uso |
|---|---|---|
| _loggedUser | ILoggedUser | Recuperar a conta |
| loggedUser | User | Acessar Id e Name |

Não foi demonstrada a alteração completa de endereços de células ou a assinatura exata do método de cabeçalho.

A intenção é manter a estrutura do Excel existente e substituir o nome fixo pelo valor dinâmico.

A geração final do Excel não é executada no trecho fornecido.

## 29. O problema das casas decimais

Ao inspecionar Expenses no banco, o professor observa valores com grande quantidade de zeros após o separador decimal.

A migration inicial define a coluna de valor como:

```sql
DECIMAL(65,30)
```

No MySQL, os parâmetros representam precisão e escala.

| Parâmetro | Significado |
|---|---|
| 65 | Número máximo total de dígitos decimais |
| 30 | Número de dígitos após o separador decimal |
| 35 | Quantidade máxima de dígitos da parte inteira nessa definição |

A quantidade de zeros apresentada é compatível com a escala da coluna.

Isso não significa que o valor tenha aumentado numericamente.

## 30. Precisão e escala: exemplos

| Tipo SQL | Precisão | Escala | Dígitos inteiros máximos |
|---|---:|---:|---:|
| DECIMAL(65,30) | 65 | 30 | 35 |
| DECIMAL(18,2) | 18 | 2 | 16 |
| DECIMAL(10,2) | 10 | 2 | 8 |

Um DECIMAL(10,2) pode representar valores até 99.999.999,99 em magnitude.

A definição da precisão deve considerar os valores reais que o domínio precisa armazenar.

**Complemento:** o tipo decimal do .NET possui capacidade menor que DECIMAL(65,30) do MySQL. A capacidade do tipo SQL não garante que qualquer valor permitido por ele possa ser materializado em System.Decimal sem perda ou falha. Os zeros e a escala observados na representação C# dependem do valor e do provedor de dados.

A aula não realiza um teste de valores extremos nem modifica o tipo CLR.

## 31. Duas estratégias apresentadas pelo professor

O professor considera duas maneiras de lidar com os valores:

1. Alterar a escala da coluna na migration inicial e recriar o banco.
2. Manter a coluna e formatar os valores na apresentação do PDF.

A segunda opção é implementada na gravação.

| Estratégia | Camada afetada |
|---|---|
| Alteração de DECIMAL | Persistência e esquema do banco |
| Formatação F2 | Apresentação textual |

Essas estratégias não são equivalentes.

A primeira define quais precisões de valores serão armazenadas. A segunda apenas determina como um valor já obtido será exibido.

## 32. Cuidados ao alterar migrations

**Complemento de engenharia.**

Editar uma migration inicial e apagar o banco pode ser aceitável em um ambiente descartável de estudo.

Em bancos que possuem dados relevantes ou migrations já aplicadas em diferentes ambientes, essa estratégia pode causar perda de dados e inconsistência no histórico.

Uma alternativa é configurar explicitamente a precisão no modelo do EF Core:

```csharp
modelBuilder.Entity<Expense>()
    .Property(expense => expense.Amount)
    .HasPrecision(18, 2);
```

O valor 18,2 é apenas um exemplo; a precisão apropriada depende das regras financeiras do produto.

Depois, criar uma nova migration, revisar a alteração de coluna e avaliar valores existentes que excedem a nova escala ou capacidade.

O professor não executa essa alternativa nem recria o banco na aula.

A decisão adotada é corrigir a formatação de apresentação.

## 33. Por que o Excel já apresenta duas casas decimais?

Nos relatórios de Excel, o projeto já configura o estilo numérico das células por meio do ClosedXML.

Na aula 126, foi estudado NumberFormat.Format.

Exemplo ilustrativo sem moeda específica:

```csharp
cell.Value = expense.Amount;

cell.Style.NumberFormat.Format = "#,##0.00";
```

A célula contém um valor numérico, enquanto seu formato define a aparência na planilha.

Assim, a exibição pode apresentar duas casas decimais sem substituir o conteúdo por uma string.

Isso preserva a possibilidade de utilizar fórmulas e operações numéricas no Excel, sujeito às características de representação numérica da planilha.

A formatação não elimina eventual precisão adicional do valor subjacente.

O professor explica que essa configuração já existia, de modo que a correção adicional de interpolação é necessária no PDF.

## 34. PDF e interpolação de strings

O PDF utiliza texto formatado para apresentar valores.

Quando uma interpolação é feita sem um formato explícito:

```csharp
$"{totalExpenses}"
```

a representação resultante segue as regras padrão do tipo e da cultura.

Para exibir exatamente duas casas decimais, o professor acrescenta o especificador F2:

```csharp
$"{totalExpenses:F2}"
```

Ele aplica a mesma estratégia ao valor de cada despesa:

```csharp
$"{amount:F2}"
```

O restante dos textos, símbolos monetários e estilos existentes deve ser preservado.

## 35. Anatomia do especificador F2

A interpolação de C# admite a sintaxe:

```csharp
$"{expression:format}"
```

No exemplo:

```text
{totalExpenses:F2}
       |       ||
       |       |+-- quantidade de casas decimais
       |       +--- Fixed-point
       +----------- expressão formatada
```

F representa o formato de ponto fixo (Fixed-point).

2 especifica duas casas decimais na string resultante.

| Valor decimal | F2 em pt-BR |
|---:|---|
| 20m | 20,00 |
| 20.5m | 20,50 |
| 20.123m | 20,12 |
| 20.129m | 20,13 |

Os exemplos são complementares e não valores específicos das despesas do curso.

F2 produz texto com duas casas e arredonda a representação quando necessário. Não trunca indiscriminadamente os dígitos excedentes.

## 36. F2 versus N2 versus C2

**Complemento de formatação numérica.**

| Formato | Finalidade |
|---|---|
| F2 | Ponto fixo com duas casas, sem agrupamento de milhares |
| N2 | Número com duas casas e separadores de agrupamento conforme a cultura |
| C2 | Representação monetária com duas casas e símbolo de moeda conforme a cultura |

Exemplo com 3600.5m, cultura pt-BR:

| Expressão | Representação típica |
|---|---|
| amount.ToString("F2", culture) | 3600,50 |
| amount.ToString("N2", culture) | 3.600,50 |
| amount.ToString("C2", culture) | R$ 3.600,50 |

Espaços e símbolos de moeda dependem dos dados culturais e da versão do ambiente.

O professor escolhe F2 porque o código já controla outros componentes da apresentação, como texto e símbolo monetário. Substituí-lo por C2 pode introduzir um símbolo diferente ou duplicar um símbolo existente.

## 37. CurrentCulture e separador decimal

A formatação de números depende de CultureInfo.CurrentCulture quando não se fornece uma cultura explicitamente.

Exemplo:

```csharp
decimal amount = 3600.5m;

var br = amount.ToString(
    "F2", new CultureInfo("pt-BR"));

var us = amount.ToString(
    "F2", new CultureInfo("en-US"));
```

Resultado esperado:

```text
pt-BR -> 3600,50
en-US -> 3600.50
```

A aula de localização já distinguiu CurrentCulture de CurrentUICulture.

CurrentCulture influencia formatação de números e datas. CurrentUICulture é utilizada na seleção de recursos localizados.

A aula 195 não altera o middleware de cultura.

## 38. Formatar não significa alterar o valor armazenado

Considere:

```csharp
decimal amount = 12.3456m;

string displayed = $"{amount:F2}";
```

O conteúdo de amount permanece 12.3456m.

A string displayed contém uma representação com duas casas decimais, de acordo com a cultura.

Caso a regra de negócio exija arredondamento monetário real, é preciso definir uma política explícita, por exemplo:

```csharp
decimal rounded = Math.Round(
    amount, 2, MidpointRounding.ToEven);
```

Esse exemplo não foi implementado pelo professor. A política de arredondamento deve atender aos requisitos financeiros do sistema.

A formatação F2 não substitui validação de escala, precisão do banco nem arredondamento de negócio.

Também não garante que a soma visual de linhas arredondadas coincida com o total calculado a partir dos valores originais quando há frações de centavo.

## 39. Terceiro teste: geração final do PDF

Depois das alterações, o professor reinicia a API e realiza novo login com a conta de ID 2.

Solicita o PDF do mês de maio de 2024.

Resultado observado:

| Informação | Resultado |
|---|---|
| Conta | ID 2 |
| Role | Administrador |
| Mês de referência | Maio de 2024 |
| Status HTTP | 200 OK |
| Arquivo | PDF disponibilizado para download |
| Valores | Duas casas decimais exibidas |
| Despesas | Cinco registros próprios |

O professor abre o arquivo e compara seu conteúdo com o banco.

O relatório contém:

| Despesa | UserId |
|---|---:|
| Luz | 2 |
| Água | 2 |
| Internet | 2 |
| Roupas | 2 |
| Cinema | 2 |

As despesas da conta 1 — academia, restaurante, transporte, supermercado, aluguel e Macbook — não aparecem.

O resultado demonstra, nesse cenário, a combinação da autorização por role e da filtragem de propriedade, além da formatação monetária.

A gravação não descreve separadamente uma inspeção dos metadados de autor do arquivo, embora o código tenha sido alterado para personalizá-los.

## 40. Matriz de comportamento e testes sugeridos

| Cenário | Resultado esperado | Demonstrado? |
|---|---|---|
| Membro autenticado solicita PDF | 403 | Sim |
| Administradora solicita PDF | Action executada | Sim |
| Administradora com despesas solicita PDF | 200 e despesas próprias | Sim |
| Membro autenticado solicita Excel | 403 pelo requisito do controller | Não |
| Administradora solicita Excel | Relatório limitado à conta | Não |
| Requisição sem credencial válida | Rejeição pelo pipeline | Não nesta aula |
| Administradora sem despesas no mês | Contrato de relatório vazio existente | Não |
| Role removida após emissão | Depende da validade e estratégia de revogação | Não |

Testes automatizados futuros devem verificar tanto a permissão do endpoint quanto o conteúdo do documento.

Uma resposta HTTP 200 não comprova, isoladamente, que o relatório esteja livre de dados de outras contas.

Para validar o PDF ou Excel, é útil preparar registros de contas distintas e períodos diferentes, inspecionar os dados resultantes e verificar os casos de acesso negado.

Não foram escritos testes automatizados nessa gravação.

## 41. Situação final da adequação dos casos de uso

| Fluxo | Situação |
|---|---|
| RegisterExpenseUseCase | Refatorado na aula 193; cadastro manual bem-sucedido |
| UpdateExpenseUseCase | Refatorado na aula 193; atualização alheia rejeitada |
| DeleteExpenseUseCase | Refatorado na aula 194; não reexecutado naquela aula |
| GetAllExpensesUseCase | Refatorado e testado com duas contas na aula 194 |
| GetExpenseByIdUseCase | Refatorado na aula 194; não reexecutado naquela aula |
| Relatório PDF | Role e filtro aplicados; geração manual bem-sucedida |
| Relatório Excel | Role do controller e caso de uso alterados; geração final não demonstrada |

As alterações narradas completam a adequação dos fluxos conhecidos ao contexto do usuário autenticado, com requisito administrativo adicional nos relatórios.

Não há base para declarar que toda a aplicação está livre de falhas de autorização ou que todos os testes passaram.

## 42. Exercícios de revisão

1. Qual a diferença entre autenticação, autorização por role e autorização por recurso?
2. O que significa RBAC?
3. Por que o controller de relatórios precisa de Authorize?
4. Qual requisito é representado por Authorize(Roles = Roles.ADMIN)?
5. Por que utilizar uma constante string no argumento do atributo?
6. Uma classe estática com constantes é um enum de C#?
7. Qual claim foi acrescentada ao JWT?
8. Qual a relação entre ClaimTypes.Role e User.Role?
9. O que RoleClaimType determina?
10. Por que uma role existente no banco não aparece automaticamente em um JWT antigo?
11. Por que o breakpoint não é atingido pelo membro do time?
12. Qual a diferença entre HTTP 401 e 403?
13. A administradora pode gerar relatórios de todos os usuários no contrato estudado?
14. Por que FilterByMonth recebe a entidade User?
15. Como a consulta combina o período e a propriedade?
16. Qual a diferença entre metadado Info.Author e um texto no cabeçalho?
17. O que significa DECIMAL(65,30)?
18. Qual é o máximo de dígitos inteiros nesse tipo?
19. Alterar uma migration inicial aplicada é uma estratégia segura para qualquer banco?
20. O que significa F2?
21. Qual a diferença entre F2, N2 e C2?
22. Qual cultura determina o separador decimal?
23. F2 modifica o valor decimal ou apenas sua representação?
24. Qual a diferença entre NumberFormat do Excel e converter uma célula em texto?
25. Quais resultados foram efetivamente observados?
26. O Excel foi gerado e inspecionado depois da refatoração?
27. Por que um HTTP 200 não basta para comprovar autorização correta dos dados?

## 43. Mapa mental e conclusão

```text
Relatórios autenticados e autorizados
  |
  +-- Role do usuário
  |     +-- membro do time
  |     +-- administrador
  |     +-- User.Role
  |     +-- ClaimTypes.Role no JWT
  |
  +-- ReportController
  |     +-- [Authorize(Roles = Roles.ADMIN)]
  |     +-- membro do time -> 403
  |     +-- administrador -> action permitida
  |
  +-- PDF e Excel
  |     +-- ILoggedUser.Get()
  |     +-- FilterByMonth(user, month)
  |     +-- período AND UserId
  |     +-- loggedUser.Name
  |
  +-- Formatação
  |     +-- DECIMAL(65,30): precisão e escala
  |     +-- Excel: NumberFormat
  |     +-- PDF: interpolação com F2
  |     +-- apresentação != persistência
  |
  +-- Resultado observado
        +-- PDF maio/2024
        +-- HTTP 200
        +-- cinco despesas da conta 2
        +-- duas casas decimais
```

A principal evolução de segurança é combinar autorização por papel com restrição de propriedade dos dados. A role permite acessar a funcionalidade, enquanto o filtro impede que o documento contenha registros de outras contas.

A principal evolução de apresentação é substituir nomes fixos e formatar os valores do PDF com F2, sem modificar a precisão do banco.

O professor demonstra o resultado esperado no PDF. A geração final do Excel e os testes automatizados não são demonstrados.

## Referências e continuidade

- [Aula 123 — Filtro mensal e LINQ](123_Relatorio_Excel_FilterByMonth_DateTime_DaysInMonth_LINQ_Where_OrderBy_ThenBy.md)
- [Aula 126 — Formatação numérica no Excel](126_Relatorio_Excel_ClosedXML_AdjustToContents_Const_CurrencySymbol_NumberFormat_Format.md)
- [Aula 132 — Metadados do PDF](132_Relatorio_PDF_MigraDoc_Document_CreateDocument_Metadata_Styles_Normal_Interpolacao.md)
- [Aula 134 — Total de despesas e interpolação](134_Relatorio_PDF_MigraDoc_AddParagraph_AddFormattedText_String_Format_LINQ_Sum.md)
- [Aula 141 — Formatação de valores do PDF](141_Relatorio_PDF_Segunda_Linha_DateTime_ToString_LongDate_ShortTime_Amount_String_Interpolation.md)
- [Aula 153 — User e Roles](153_Entidade_User_UserIdentifier_Guid_Roles_OneToMany_Foreign_Key_Default_Null_Forgiving.md)
- [Aula 164 — JWT e claims](164_Geracao_JWT_IAccessTokenGenerator_SecurityTokenDescriptor_SigningCredentials_ClaimsIdentity.md)
- [Aula 193 — Autorização por recurso](193_Despesas_RegisterExpense_UpdateExpense_ILoggedUser_UserId_Autorizacao_Proprietario_BOLA_IDOR_HTTP404.md)
- [Aula 194 — Isolamento das despesas](194_Despesas_Delete_GetAll_GetById_ILoggedUser_FindAsync_AsNoTracking_Where_AnyAsync_Isolamento.md)
- [Microsoft Learn — Role-based authorization](https://learn.microsoft.com/aspnet/core/security/authorization/roles)
- [Microsoft Learn — Mapeamento de claims e RoleClaimType](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/claims)
- [Microsoft Learn — Standard numeric format strings](https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings)
- [Microsoft Learn — Formatação de tipos](https://learn.microsoft.com/en-us/dotnet/standard/base-types/formatting-types)
- [Microsoft Learn — Precision and scale no EF Core](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties#precision-and-scale)
- [MySQL Reference Manual — DECIMAL](https://dev.mysql.com/doc/refman/8.0/en/precision-math-decimal-characteristics.html)
- [RFC 9110 — Semântica HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-15.5)

As referências complementam os conceitos de segurança, formatação e persistência; os resultados atribuídos ao professor estão limitados ao que a transcrição relata.
