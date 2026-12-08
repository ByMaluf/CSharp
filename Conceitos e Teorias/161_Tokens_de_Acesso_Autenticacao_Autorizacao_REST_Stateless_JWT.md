# Aula 161 — Tokens de acesso, autenticação, autorização e REST Stateless

> **Objetivo:** compreender por que uma API precisa identificar o solicitante de operações protegidas, como tokens evitam o envio repetido das credenciais de login e como a identidade se relaciona com permissões e propriedade de recursos.
>
> **Pré-requisito:** [Aula 160 — Persistência de usuários](160_Persistencia_Usuario_UserWriteOnlyRepository_UnitOfWork_Guid_Roles_Migration_User_Users.md).
>
> **Fonte:** transcrição de 6min58s fornecida pelo aluno. O professor apresenta a motivação para tokens, os momentos de cadastro e login, a associação de despesas a usuários, a ausência de estado de sessão nas requisições REST e a estrutura de três segmentos do JWT.
>
> **Escopo:** esta aula é conceitual. Nenhum código de geração ou validação de tokens é implementado. As distinções sobre autenticação, autorização, credenciais Bearer, emissores externos, códigos HTTP e segurança são aprofundamentos complementares, identificados nas seções correspondentes. A composição detalhada do JWT fica para a próxima aula.

## 1. O problema: identificar o solicitante

Na aula anterior, o cadastro passou a persistir usuários com nome, e-mail, hash de senha, UserIdentifier e Role. Entretanto, registrar uma conta não faz com que todas as requisições futuras sejam automaticamente associadas a ela.

O professor apresenta três razões para identificar quem solicita uma operação:

- Impedir que uma pessoa não identificada utilize funcionalidades protegidas.
- Verificar se a identidade possui permissões suficientes para executar determinada regra de negócio.
- Associar recursos criados ao usuário correspondente, como uma despesa no CashFlow.

Esses requisitos não dependem da linguagem C# nem do ASP.NET Core. São comuns em sistemas com múltiplos usuários.

Considere uma API de tarefas. Quando alguém envia uma solicitação de criação de tarefa, o servidor precisa saber a qual conta a tarefa pertence. A mesma necessidade existe em sistemas financeiros, agendamentos e plataformas de documentos.

O professor utiliza a pergunta "quem é você?" para representar a necessidade de identificação do solicitante. Tecnicamente, não basta que o cliente declare um nome ou identificador: o servidor precisa estabelecer uma identidade por um mecanismo confiável.

## 2. Autenticação e autorização

**Fundamentação complementar para os exemplos do professor.**

Autenticação (authentication) é o processo de verificar a identidade apresentada por um solicitante. Autorização (authorization) é o processo de determinar se essa identidade possui permissão para realizar determinada operação.

| Conceito | Pergunta | Exemplo |
|---|---|---|
| Identificação | Qual identidade está sendo apresentada? | Informar um e-mail |
| Autenticação | A identidade apresentada pode ser aceita? | Verificar credenciais válidas |
| Autorização | Essa identidade pode realizar a ação? | Verificar se possui papel de administrador |

Uma identidade autenticada não possui automaticamente todas as permissões.

O professor utiliza o exemplo de um endpoint reservado a administradores. O CashFlow já possui a propriedade Role e constantes para administrador e membro do time. A aula 160 definiu o membro do time como papel inicial dos novos usuários.

Cenário conceitual:

```text
Requisição para endpoint administrativo
        |
        v
Autenticação da identidade
        |
        +-- Não autenticada -> acesso negado
        |
        v
Verificação da permissão
        |
        +-- Permissão insuficiente -> acesso negado
        |
        v
Execução da operação permitida
```

O professor anuncia essas verificações, mas não configura middleware, atributos Authorize, filtros ou políticas nesta aula.

### Códigos HTTP relacionados — complemento

| Situação típica | Status |
|---|---|
| Endpoint protegido sem credencial válida | 401 Unauthorized |
| Identidade autenticada sem permissão suficiente | 403 Forbidden |
| Identidade autenticada e autorizada | Status adequado à operação, se bem-sucedida |

Apesar do nome Unauthorized, o status 401 está relacionado à ausência de credenciais de autenticação válidas. O 403 informa que o servidor se recusa a atender à solicitação; é usual quando a identidade autenticada não possui a autorização necessária.

Em determinados casos, uma API pode responder 404 para não revelar a existência de um recurso protegido. O comportamento deve ser definido de acordo com a política de segurança.

Nem todos os endpoints exigem autenticação prévia: cadastro, login e páginas públicas são exemplos de operações que podem aceitar solicitações anônimas. O professor está descrevendo as operações protegidas.

## 3. Propriedade dos recursos: usuários e despesas

Na aula 153, o professor acrescentou as propriedades UserId e User à entidade Expense:

```csharp
public long UserId { get; set; }
public User User { get; set; } = default!;
```

Uma pessoa pode possuir diversas despesas, enquanto cada despesa pertence a um usuário no modelo escolhido.

O professor explica que a API deve identificar o solicitante do cadastro de uma despesa e associar o registro a ele antes da persistência.

```text
Identidade autenticada
        |
        v
Usuário associado no banco
        |
        v
Expense.UserId
        |
        v
Persistência da despesa
```

Essa associação não será segura se o servidor aceitar qualquer UserId informado pelo cliente sem verificar sua autorização.

**Complemento:** em uma operação de criação de recursos próprios, o servidor pode obter a identidade de um contexto de autenticação validado, localizar o usuário correspondente e atribuir sua chave primária à despesa.

Exemplo conceitual, não implementado nesta aula:

```csharp
// loggedUser foi obtido de uma identidade autenticada e confiável.
expense.UserId = loggedUser.Id;
```

Isso não elimina a necessidade de autorização nas operações posteriores de leitura, atualização, exclusão e geração de relatórios. Conhecer o ID de uma despesa não concede acesso a ela.

Uma chave estrangeira protege a integridade referencial; a autorização protege o acesso. São responsabilidades distintas.

## 4. Cadastro e login: momentos de estabelecer a identidade

O professor identifica dois momentos em que a API recebe dados suficientes para associar uma operação a uma conta:

### Cadastro

O cliente envia nome, e-mail e senha. O servidor valida os dados e, se as condições forem atendidas, cria uma conta. O curso pretende retornar um token após o cadastro.

Até a aula 160, o DTO de resposta continha Name e Token, mas a geração de Token ainda estava pendente.

### Login

O cliente apresenta suas credenciais, normalmente e-mail e senha. O servidor procura a conta e verifica se a senha corresponde à credencial armazenada. Se a autenticação for bem-sucedida, pode emitir um token.

**Precisão técnica:** no cadastro, receber dados declarados não comprova a identidade civil da pessoa nem a titularidade do endereço de e-mail. É possível estabelecer uma sessão autenticada para a conta recém-criada, conforme a política da aplicação, mas verificações adicionais podem ser necessárias. No login, a validação das credenciais estabelece a identidade da conta de acordo com o mecanismo adotado, não uma certeza absoluta sobre a pessoa física que está usando o dispositivo.

A aula não implementa login, confirmação de e-mail ou emissão de tokens.

## 5. Por que não enviar e-mail e senha em todas as requisições?

Depois de entrar na aplicação, uma pessoa pode criar uma despesa, consultar seus registros e realizar várias outras operações.

O professor questiona a necessidade de enviar e-mail e senha a cada chamada.

Repetir a senha em todas as requisições:

- Aumenta as ocasiões em que a credencial de longa duração é manipulada.
- Obriga o cliente a conservar a senha para reutilização contínua.
- Pode exigir repetidas verificações custosas da senha.
- Dificulta separar a autenticação inicial do uso cotidiano da API.

A proposta é utilizar uma credencial de acesso emitida após o cadastro ou login bem-sucedido: o token.

```text
Cadastro ou login
    -> Credenciais iniciais
    -> Verificação pelo servidor
    -> Token emitido

Operações posteriores
    -> Envio do token
    -> Validação da credencial
    -> Identificação e autorização
    -> Execução da operação permitida
```

O token também é uma credencial e deve ser protegido. A substituição da senha por token reduz a necessidade de compartilhar continuamente a credencial original, mas não torna a comunicação automaticamente segura.

## 6. REST e a restrição Stateless

O professor recorda que o CashFlow está sendo desenvolvido como uma API REST. Explica que, após processar uma requisição, a API não deve depender de lembrar o contexto da solicitação anterior para identificar o cliente.

Stateless (sem estado de sessão no servidor, no sentido da restrição REST) significa que cada requisição deve carregar as informações necessárias para sua interpretação, sem depender de um contexto de sessão do cliente armazenado no servidor entre chamadas.

```text
Requisição A: criar despesa + credencial
    -> autenticação, autorização, processamento

Requisição B: consultar despesas + credencial
    -> autenticação, autorização, processamento
```

A requisição B não deve ser considerada autenticada apenas porque A foi autenticada anteriormente.

### Stateless não significa ausência de persistência

| Conceito | Pode existir em uma API Stateless? |
|---|---|
| Banco com usuários e despesas | Sim |
| Configurações do servidor | Sim |
| Logs e métricas | Sim |
| Cache de dados | Sim, desde que respeite as restrições aplicáveis |
| Dependência de contexto de sessão do cliente armazenado entre chamadas | Não, segundo a restrição Stateless estrita de REST |

O estado dos recursos, como o valor de uma despesa armazenada, é diferente do estado de sessão da interação com o cliente.

Tokens são uma solução possível para apresentar credenciais em cada requisição. REST não exige especificamente JWT. Existem diferentes mecanismos de autenticação; a decisão depende da arquitetura e dos requisitos.

Um token também não garante, sozinho, que a aplicação seja Stateless. Uma solução pode manter estado de sessão ou outras dependências de contexto mesmo usando tokens.

## 7. O que é um token de acesso?

O professor descreve o token como uma string especial capaz de permitir a associação da solicitação a um usuário e de ser validada por um mecanismo confiável.

Em termos gerais, um token de acesso representa uma autorização concedida para acessar recursos protegidos. Dependendo do sistema, pode identificar uma conta, uma aplicação cliente ou outro sujeito autorizado.

No CashFlow, a finalidade apresentada é identificar o usuário que solicita uma operação.

O professor enfatiza duas características:

1. Existir uma forma de associar o token à identidade do usuário.
2. Impedir que terceiros não autorizados produzam credenciais que a API aceite como autênticas.

### Relação com UserIdentifier

Nas aulas 153 e 160, o professor preparou uma propriedade Guid separada do Id numérico:

```csharp
public Guid UserIdentifier { get; set; }

// No caso de uso de cadastro:
user.UserIdentifier = Guid.NewGuid();
```

Esse identificador será utilizado nos futuros tokens, conforme anunciado anteriormente. É estável mesmo quando nome ou e-mail mudam, desde que as regras de negócio preservem seu valor.

O token não precisa conter a chave primária numérica nem dados pessoais desnecessários. Um GUID não é um segredo ou prova de identidade: sua confiabilidade dentro do token depende da validação da credencial.

**Complemento:** nem todo token contém diretamente um identificador legível. Tokens opacos podem representar referências que são resolvidas por um serviço autorizado. JWT é um formato que pode transportar declarações estruturadas.

## 8. Quem pode emitir e validar tokens?

O professor descreve uma arquitetura simples em que a própria API gera e valida seus tokens. A preocupação é impedir que um cliente qualquer possa fabricar tokens aceitos pelo servidor.

É necessário distinguir essa decisão arquitetural de uma regra universal.

**Complemento técnico:**

- Um servidor de autorização ou provedor de identidade confiável pode emitir tokens para APIs que não os geraram.
- Com assinaturas assimétricas, a chave privada permite assinar, enquanto a chave pública permite verificar a assinatura. Assim, diferentes serviços podem validar uma assinatura sem possuir a capacidade de emitir tokens válidos.
- A assinatura é somente parte da validação: a API também precisa avaliar as condições de aceitação do token, conforme sua configuração.

Portanto, o objetivo de segurança não é exigir que somente uma API possa validar o token. É aceitar apenas credenciais provenientes de emissores confiáveis, com integridade e demais requisitos verificados.

A aula não escolhe algoritmo de assinatura, configuração de chaves, duração ou emissor concreto.

## 9. Introdução ao JWT

O professor anuncia que o curso utilizará JWT, sigla de JSON Web Token.

Na tela, apresenta uma string formada por três partes separadas por pontos. A representação é:

```text
parte1.parte2.parte3
```

O professor adia a explicação de cada segmento e de como o token será gerado para a próxima aula.

**Antecipação conceitual complementar:** o formato de três partes corresponde à representação compacta JWS normalmente usada para JWT assinado:

```text
header.payload.signature
```

| Segmento | Finalidade geral |
|---|---|
| Header | Metadados sobre o token e sua proteção |
| Payload | Declarações (claims) |
| Signature | Proteção de integridade e autenticidade quando verificada corretamente |

Não se trata de um token válido e não há exemplo real fornecido pela transcrição. JWT também pode ser representado por JWE, cuja serialização compacta possui cinco segmentos. Portanto, não definir todo JWT como obrigatoriamente composto por três partes.

A aula seguinte aprofundará a estrutura e a geração.

## 10. Envio em requisições HTTP e cuidados de segurança

**Complemento, não configuração realizada pelo professor.**

Um modo comum de enviar um token de acesso é por meio do cabeçalho Authorization com o esquema Bearer:

```http
GET /api/expenses HTTP/1.1
Host: api.example.com
Authorization: Bearer TOKEN-DE-EXEMPLO
```

A rota e o endereço são ilustrativos. O valor do token é um marcador fictício.

Bearer significa que a posse do token pode ser suficiente para apresentá-lo como credencial, desde que ele seja aceito pelo servidor. Por isso, é essencial evitar sua exposição.

O cliente não precisa enviar a senha original nesse tipo de chamada. O servidor deve validar a credencial, estabelecer a identidade e verificar permissões apropriadas antes de executar a operação.

Cuidados fundamentais:

- Utilizar HTTPS para proteger credenciais em trânsito.
- Não inserir senhas, hashes de senha ou informações privadas desnecessárias no token.
- Não presumir que o payload de um JWT assinado é confidencial: sua codificação pode ser lida sem conhecer a chave de assinatura.
- Não confiar em claims obtidas somente por decodificação, sem validação.
- Proteger tokens, chaves de assinatura e configurações sensíveis contra exposição em logs, URLs e repositórios.
- Definir validade temporal e estratégia de renovação ou revogação adequadas aos requisitos.

O professor alerta explicitamente contra inserir informações sensíveis no token. Os demais cuidados expandem esse ponto. Nenhum desses mecanismos é configurado nesta aula.

## 11. Aplicação em outros projetos

O padrão apresentado é transferível para aplicações que precisam proteger recursos de múltiplas contas.

Considere um sistema de agendamentos:

- O cliente cria sua conta ou faz login.
- Recebe uma credencial de acesso.
- Envia a credencial em cada operação protegida.
- A API identifica a conta e associa seus agendamentos.
- Operações administrativas exigem uma autorização adicional.

Uma mesma identidade pode ter permissões diferentes dependendo do recurso, do papel e das regras de negócio. A autorização por papel (RBAC) e a autorização por propriedade do recurso são mecanismos complementares.

A finalidade do token não é substituir a modelagem do domínio, mas fornecer uma credencial que permita estabelecer o contexto de segurança de cada requisição.

## 12. Exercícios e revisão

1. Diferencie identificação, autenticação e autorização utilizando um sistema de tarefas.
2. Explique por que uma API não deve associar uma despesa a um UserId arbitrário recebido do cliente.
3. Descreva o fluxo de cadastro/login seguido de duas operações autenticadas.
4. Explique o sentido de Stateless em REST e por que ele não proíbe o uso de banco de dados.
5. Compare a apresentação repetida da senha com a apresentação de um token de acesso.
6. Explique por que o UserIdentifier é útil para uma identidade estável.
7. Diferencie HTTP 401 e HTTP 403 no contexto de um endpoint protegido.
8. Explique por que a API pode validar tokens emitidos por um provedor de identidade confiável.
9. Identifique as três partes da representação compacta assinada de JWT e explique por que decodificar não basta para autenticar.

**Respostas orientadoras:** autenticação verifica a identidade apresentada; autorização verifica permissões; a identidade validada deve orientar a associação dos recursos; Stateless não elimina o estado dos recursos, mas restringe dependências de sessão; tokens evitam a repetição da senha original, porém também são credenciais sensíveis; um identificador estável não deve mudar com o e-mail; 401 indica ausência de credenciais válidas e 403 recusa de acesso; emissão e validação podem ser separadas; uma assinatura e demais requisitos precisam ser verificados.

### Estado ao final da aula

O professor explica a motivação e apresenta o JWT como formato escolhido. O cadastro persistido da aula 160 permanece sem geração de token demonstrada. Não há configuração de autenticação, autorização, login, alteração de endpoints ou teste HTTP novo nesta gravação.

### Referências opcionais para aprofundamento

- REST e Stateless: https://ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm
- JWT — RFC 7519: https://www.rfc-editor.org/rfc/rfc7519
- JWS — RFC 7515: https://www.rfc-editor.org/rfc/rfc7515
- Bearer Token Usage — RFC 6750: https://www.rfc-editor.org/rfc/rfc6750
- HTTP Semantics — RFC 9110: https://www.rfc-editor.org/rfc/rfc9110
- JWT Best Current Practices — RFC 8725: https://www.rfc-editor.org/rfc/rfc8725

**Conclusão:** tokens permitem apresentar uma credencial em cada requisição protegida, sem reenviar continuamente as credenciais originais do login. Identificação, autenticação, autorização e propriedade de recursos são responsabilidades distintas. O JWT é a opção anunciada pelo curso, cuja estrutura e geração serão aprofundadas na próxima aula.
