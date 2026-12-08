# Aula 162 — JWT: Header, Payload, Claims, Base64URL, HMAC-SHA256 e validação

> **Objetivo:** compreender a estrutura de um JWT assinado, a transformação de JSON em segmentos textuais, a função da assinatura e os limites de segurança do token.
>
> **Pré-requisito:** [Aula 161 — Tokens de acesso, autenticação, autorização e REST Stateless](161_Tokens_de_Acesso_Autenticacao_Autorizacao_REST_Stateless_JWT.md).
>
> **Fonte:** transcrição de 16min27s, com 599 linhas, lida integralmente. O professor apresenta Header, Payload e Signature; explica Base64, claims, timestamp, emissão e expiração; descreve HMAC-SHA256 e demonstra a leitura e a modificação do conteúdo de um token em ferramentas web.
>
> **Fidelidade:** a aula é conceitual, não implementa JWT no CashFlow. Os JSONs e valores deste documento são exemplos reconstruídos, pois as telas originais não acompanham a transcrição. Os nomes exatos de todas as claims do exemplo visual e a URL do conversor de timestamp não são confirmados. Base64URL, a natureza do HMAC, os requisitos de chave e a validação completa são esclarecimentos técnicos, conferidos nas RFCs indicadas ao final. Não foi gerado nem validado um token real da aplicação nesta documentação.

## 1. JWT e o contexto de segurança da API

JWT significa JSON Web Token. É um formato de token que permite representar declarações estruturadas, normalmente sobre um sujeito, como uma conta de usuário.

O professor compara o token a um cartão de identidade: o cliente apresenta esse cartão ao realizar uma operação protegida, e a API verifica se pode aceitar a identidade e executar a regra de negócio.

A analogia é útil, mas um JWT não é uma prova automática de identidade. O servidor precisa validar a credencial, estabelecer a identidade e aplicar a autorização adequada à operação.

No CashFlow, o cadastro de uma despesa exigirá saber a qual usuário ela pertence. Em endpoints administrativos, também poderá ser necessário verificar o papel do solicitante. Cadastro e login poderão ser públicos, enquanto operações sobre despesas serão protegidas conforme a configuração futura.

A aula descreve JWT como leve, compacto e amplamente utilizado. Sua segurança, porém, depende da implementação, do gerenciamento das chaves, das regras de aceitação e da proteção do próprio token. Não há dados na gravação que permitam estabelecer um ranking de popularidade entre formatos.

## 2. Estrutura de três segmentos

O professor divide a string em três segmentos separados por pontos:

```text
header.payload.signature
```

| Segmento | Função |
|---|---|
| Header | Metadados sobre a proteção e o tipo |
| Payload | Declarações sobre o sujeito e o contexto do token |
| Signature | Evidência criptográfica usada para verificar integridade e autenticidade |

A estrutura apresentada corresponde à serialização compacta JWS de um JWT protegido por assinatura ou MAC. Um JWT criptografado com JWE, por exemplo, possui cinco segmentos na serialização compacta. Nem todo JWT tem obrigatoriamente o formato mostrado.

JWT é o formato das declarações. JWS (JSON Web Signature) fornece proteção de integridade e autenticidade, enquanto JWE (JSON Web Encryption) permite proteger a confidencialidade. A distinção será importante para entender por que o payload do exemplo é legível.

## 3. Header: metadados e algoritmo

O professor apresenta um objeto JSON com duas propriedades. Reconstrução ilustrativa:

```json
{
  "typ": "JWT",
  "alg": "HS256"
}
```

- typ (type) indica o tipo de conteúdo; JWT é um valor convencional.
- alg (algorithm) identifica o algoritmo de proteção. HS256 identifica HMAC com SHA-256.

O header não está limitado a duas propriedades. Outros parâmetros podem existir, como kid, usado para identificar uma chave.

O valor de alg não é uma autorização para escolher arbitrariamente qualquer algoritmo. O servidor deve configurar quais algoritmos aceita, de acordo com seu modelo de confiança.

### Serialização e compactação

O professor explica que a biblioteca remove espaços e quebras de linha de formatação, produzindo um JSON compacto:

```json
{"typ":"JWT","alg":"HS256"}
```

A compactação reduz o tamanho, mas não é um requisito de que todo JSON de JWT seja escrito dessa forma. O importante é preservar a sequência de bytes usada para calcular a proteção criptográfica.

Espaços que fazem parte do valor de uma string não devem ser removidos. Por exemplo, "Ana Silva" não pode se transformar em "AnaSilva".

A etapa seguinte é transformar a representação textual do JSON em bytes UTF-8 e codificá-los em Base64URL.

## 4. Base64 versus Base64URL

O professor utiliza o termo Base64 e anuncia uma aula específica sobre esse assunto. Para o JWT compacto, a variante precisa é Base64URL sem preenchimento final.

Base64 representa bytes por meio de caracteres de texto. É codificação, não criptografia, compressão ou hashing.

| Aspecto | Base64 tradicional | Base64URL usada em JWS compacto |
|---|---|---|
| Caracteres especiais | + e / | - e _ |
| Padding | Pode utilizar = | Omitido ao final |
| Confidencialidade | Nenhuma | Nenhuma |

Uma transformação conceitual:

```text
Objeto JSON
    -> serialização JSON
    -> bytes UTF-8
    -> codificação Base64URL
    -> segmento textual do token
```

Exemplo complementar em C#, sem biblioteca JWT e sem geração de credenciais:

```csharp
using System.Text;

string headerJson = """{"typ":"JWT","alg":"HS256"}""";

byte[] bytes = Encoding.UTF8.GetBytes(headerJson);

string header = Convert.ToBase64String(bytes)
    .TrimEnd('=')
    .Replace('+', '-')
    .Replace('/', '_');
```

Esse fragmento demonstra apenas a codificação de um header fictício. Não produz um JWT completo nem configura a autenticação. A forma de literal raw string exige C# 11 ou posterior.

A biblioteca JWT realizará essas etapas quando for utilizada no projeto. Não é necessário implementar uma biblioteca de tokens do zero.

## 5. Payload: as informações do token

O professor apresenta um payload com um nome, uma indicação booleana de administrador e a informação de quando o token foi gerado.

Exemplo reconstruído:

```json
{
  "name": "Pessoa Exemplo",
  "admin": true,
  "iat": 1516239022
}
```

Cada declaração é uma claim. Em JSON, ela é representada por um membro identificado por nome, associado a um valor.

Uma claim pode carregar uma string, número, booleano ou outro valor JSON apropriado ao contrato. A representação de claims em bibliotecas .NET também pode exigir conversões ou mapeamentos específicos.

As claims de nome e administrador são ilustrativas. A aula não determina que esses sejam os nomes adotados na implementação do CashFlow.

### Identidade estável

A propriedade UserIdentifier, criada nas aulas 153 e 160, foi preparada para representar uma identidade que não muda quando o usuário altera seu e-mail.

Uma claim padronizada que pode representar esse sujeito é sub (subject). A escolha exata da claim no curso ainda não é demonstrada.

Exemplo complementar de payload:

```json
{
  "sub": "11d0fd69-8375-4a4e-a71c-b95a1e093ff1",
  "role": "TeamMember",
  "iat": 1516239022,
  "exp": 1516242622
}
```

O GUID e o nome do papel são fictícios. As datas representam um exemplo histórico, não a validade de uma credencial atual. O intervalo de uma hora foi escolhido apenas para ilustrar a relação entre emissão e expiração.

O payload passa pelo mesmo processo de serialização em JSON, codificação UTF-8 e Base64URL do header.

## 6. Claims temporais e timestamp

O professor apresenta iat e explica que a biblioteca poderá preencher essa informação, enquanto o desenvolvedor define a expiração.

O valor temporal de JWT segue NumericDate, baseado em segundos contados a partir de 1º de janeiro de 1970, à meia-noite UTC. Não confundir com milissegundos Unix, comuns em outras APIs.

| Claim | Significado |
|---|---|
| iat — issued at | Instante de emissão |
| exp — expiration time | Instante a partir do qual a credencial não deve ser aceita |
| nbf — not before | Instante antes do qual não deve ser aceita, quando presente |

A claim nbf é um complemento, não um elemento descrito detalhadamente pelo professor nesta aula.

### Conversão no C#

Exemplo didático com o timestamp narrado, interpretado como 1516239022:

```csharp
long timestamp = 1516239022;

DateTimeOffset issuedAt =
    DateTimeOffset.FromUnixTimeSeconds(timestamp);

Console.WriteLine(issuedAt.ToString("O"));
```

O instante corresponde a 18/01/2018, 01:30:22 UTC. Para converter um instante para segundos Unix, utilizar ToUnixTimeSeconds().

Exemplo complementar de cálculo de expiração:

```csharp
DateTimeOffset issuedAt = DateTimeOffset.UtcNow;
DateTimeOffset expiration = issuedAt.AddHours(1);

long iat = issuedAt.ToUnixTimeSeconds();
long exp = expiration.ToUnixTimeSeconds();
```

O tempo de uma hora é uma decisão ilustrativa. O professor ainda não configura o tempo de validade do CashFlow.

A presença e o preenchimento automático de iat dependem da biblioteca e da configuração utilizada. O padrão JWT não obriga que todos os tokens tenham todas essas claims; os perfis e políticas da aplicação determinam as exigências.

Outras claims padronizadas úteis são iss (emissor), aud (destinatário) e jti (identificador do token).

## 7. Signature: HMAC-SHA256

O professor apresenta a terceira parte como resultado de uma operação criptográfica sobre as duas primeiras partes e uma chave secreta.

### A entrada correta

Primeiro, construir os dois segmentos codificados:

```text
H = Base64URL(UTF8(headerJson))
P = Base64URL(UTF8(payloadJson))

Mensagem = H + "." + P
```

A mensagem protegida é a representação exata dos segmentos codificados, incluindo o ponto que os separa. Não se deve decodificar o JSON, reorganizar suas propriedades e serializá-lo novamente para verificar a assinatura.

Com HS256, calcular HMAC-SHA256 utilizando a chave secreta e os bytes ASCII dessa mensagem. Em seguida, codificar os bytes resultantes com Base64URL.

```text
S = Base64URL(HMAC-SHA256(chaveSecreta, ASCII(H + "." + P)))

Token = H + "." + P + "." + S
```

HMAC-SHA256 produz 32 bytes, ou 256 bits. Não devolve necessariamente texto: a codificação posterior é justamente o que permite representar esse resultado no token.

### HMAC não é criptografia reversível

HMAC significa Hash-based Message Authentication Code. Combina uma função de hash e uma chave para produzir um código de autenticação da mensagem.

| Mecanismo | Principal responsabilidade |
|---|---|
| Base64URL | Representar bytes em texto |
| SHA-256 | Calcular um digest sem chave secreta |
| HMAC-SHA256 | Autenticar a mensagem com uma chave compartilhada |
| Criptografia | Proteger a confidencialidade do conteúdo |
| Assinatura assimétrica | Permitir verificação com chave pública e emissão com chave privada |

A palavra assinatura é empregada no formato JWS também para o segmento produzido por HMAC. Tecnicamente, HS256 é um MAC simétrico, não uma assinatura digital assimétrica.

Ao contrário do BCrypt estudado na aula 158, HMAC-SHA256 não é um mecanismo de armazenamento de senhas. Seu propósito aqui é proteger a integridade e a autenticidade da mensagem.

## 8. Chave secreta e modelo de confiança

O professor afirma que a chave deve ser conhecida apenas pela API. Essa explicação corresponde ao modelo de uma única aplicação que emite e valida seus próprios tokens HS256.

Qualquer serviço que possua a mesma chave HMAC poderá calcular MACs válidos. Se houver vários serviços com acesso a ela, todos precisarão ser considerados confiáveis para emitir credenciais.

Para HS256, a RFC 7518 estabelece chave de pelo menos 256 bits. Utilizar material aleatório adequado, não uma senha humana curta ou um valor previsível.

A chave não deve fazer parte do header, payload, código-fonte público, logs ou respostas HTTP. A aplicação precisa de configuração segura de segredos e estratégia de rotação quando necessário.

O curso ainda não gera uma chave, não configura appsettings e não instala uma biblioteca JWT nesta aula.

**Complemento arquitetural:** algoritmos assimétricos, como RS256, permitem distribuir a chave pública para serviços verificadores, sem distribuir a chave privada utilizada na emissão. A escolha depende do modelo de confiança e da arquitetura.

## 9. Como a validação detecta alterações

Na demonstração, o professor utiliza jwt.io para visualizar um token de exemplo e observar que editar um valor do payload modifica seu segmento codificado. Também utiliza um decodificador Base64 para mostrar o JSON legível.

A conclusão é que modificar o texto não é o mesmo que produzir uma credencial aceita.

Considere uma mensagem original M e seu MAC S. Se o conteúdo for alterado e produzir uma mensagem M2, a verificação de S contra M2 deverá falhar, exceto em circunstâncias criptográficas negligenciáveis com uma implementação correta.

```text
Token recebido
      |
      v
Verificação de formato e algoritmo permitido
      |
      v
Calcular MAC esperado com a chave confiável
      |
      v
Verificar o MAC recebido
      |
      +-- Não corresponde -> rejeitar
      |
      +-- Corresponde -> verificar demais requisitos
```

A proteção criptográfica não impede fisicamente a modificação dos caracteres. Permite detectar modificações e rejeitar a mensagem adulterada.

A narração utiliza a expressão "criptografar novamente". Para HS256, a operação correta é recalcular o HMAC e verificar sua correspondência com o MAC recebido. A implementação deve usar rotinas de verificação criptográfica apropriadas, incluindo comparação resistente a ataques de temporização, em vez de desenvolver uma validação manual ingênua.

Modificar o segmento da assinatura também não produz automaticamente um token válido. Se alguém conseguir emitir uma credencial adulterada aceita, pode haver comprometimento de chave, uso de chave fraca ou falha na validação. Não é correto concluir que toda aceitação indevida prova necessariamente um vazamento da chave.

## 10. Assinatura válida não é validação completa

**Complemento técnico.**

O professor concentra-se na integridade do token. Entretanto, para autenticar requisições protegidas, verificar apenas a assinatura não é suficiente.

| Verificação | Finalidade |
|---|---|
| Algoritmo permitido | Restringir os mecanismos aceitos |
| Chave e emissor confiáveis | Estabelecer origem autorizada |
| Assinatura/MAC | Validar a integridade e autenticidade |
| exp e nbf, conforme a política | Impedir uso fora do período válido |
| aud, quando exigida | Restringir o uso ao destinatário pretendido |
| Claims necessárias | Estabelecer identidade e contexto esperados |
| Autorização | Verificar acesso à operação e ao recurso |

Um token autêntico, porém expirado, pode ser rejeitado. Um token válido de um usuário comum não deve conceder acesso administrativo. Um token emitido para outra aplicação não deve ser aceito indiscriminadamente.

Informações como papéis podem ficar desatualizadas após emissão. Definir duração e estratégias de revalidação conforme os requisitos do sistema.

## 11. Confidencialidade, ferramentas e segurança prática

O professor enfatiza que header e payload são legíveis, pois foram codificados, e não criptografados.

Isso significa que senhas, hashes de senhas, chaves privadas, dados financeiros detalhados ou outras informações privadas desnecessárias não devem ser colocados no payload.

Mesmo quando o token é protegido por assinatura, a posse de um Bearer Token pode permitir seu uso durante sua validade. Assinatura não impede o roubo ou a reutilização de um token válido.

HTTPS protege o transporte, mas também é necessário proteger o token no armazenamento, nos logs e na aplicação cliente.

Ferramentas mencionadas na aula:

- https://jwt.io/ — visualização e experimentação com tokens.
- https://www.base64decode.org/ — decodificação Base64.

A demonstração utiliza exemplos. Para estudar, utilizar somente dados e tokens fictícios, preferencialmente ferramentas locais. Nunca colar tokens de produção, credenciais de acesso ou chaves secretas em serviços de terceiros. Um indicador visual de assinatura em uma ferramenta não substitui a validação completa pela API.

## 12. Aplicação além do CashFlow e exercícios

O mesmo mecanismo pode representar identidades em APIs de agendamentos, lojas virtuais e sistemas de tarefas. As claims devem corresponder às necessidades do domínio, enquanto a verificação criptográfica deve obedecer ao modelo de segurança da aplicação.

Exercícios:

1. Escreva um header JSON fictício com typ e alg e produza sua representação Base64URL.
2. Crie um payload de exemplo contendo um identificador estável e um papel de usuário.
3. Converta uma data UTC em segundos Unix e faça a operação inversa.
4. Explique por que alterar um payload sem atualizar corretamente sua proteção resulta em falha de integridade.
5. Diferencie Base64URL, HMAC-SHA256, criptografia reversível e BCrypt.
6. Explique por que um token com assinatura válida ainda pode ser rejeitado.
7. Planeje quais claims seriam necessárias em uma API de tarefas, evitando dados pessoais desnecessários.

**Respostas orientadoras:** Base64URL é codificação reversível; NumericDate utiliza segundos; HMAC autentica os segmentos exatos com uma chave; criptografia protege confidencialidade; BCrypt deriva hashes de senhas; validade criptográfica não implica validade temporal, identidade apropriada ou autorização.

## 13. Resultado da aula e referências

O professor conclui a explicação dos três segmentos, a demonstração de que o conteúdo é legível e a justificativa da proteção criptográfica. A implementação do JWT no projeto, a configuração das chaves, a validação no middleware e os testes dos endpoints ainda não são demonstrados.

Referências normativas consultadas para os esclarecimentos:

- [RFC 7515 — JSON Web Signature (JWS)](https://www.rfc-editor.org/rfc/rfc7515.html), seções 2, 3 e 5: representação compacta e entrada da operação criptográfica.
- [RFC 7518 — JSON Web Algorithms (JWA)](https://www.rfc-editor.org/rfc/rfc7518.html), seção 3.2: HMAC e requisitos de chave.
- [RFC 7519 — JSON Web Token (JWT)](https://www.rfc-editor.org/rfc/rfc7519.html), seções 2, 4 e 5: NumericDate, claims e header.
- [RFC 8725 — JWT Best Current Practices](https://www.rfc-editor.org/rfc/rfc8725.html): critérios de validação e cuidados criptográficos.

**Conclusão:** no formato estudado, o JWT reúne dois segmentos de JSON codificados e um terceiro segmento de proteção criptográfica. O conteúdo continua legível, enquanto alterações não autorizadas devem ser detectadas pelo verificador. A segurança depende de chaves adequadas, validação rigorosa e autorização dos recursos. O conhecimento é transferível para aplicações que utilizem tokens, independentemente da linguagem ou do projeto.
