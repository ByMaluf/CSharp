# Aula 229 — AppSettings de produção, Release, Connection String, JWT e segredos

> Fonte: transcrição de 5min43s. Continuação da [Aula 228](228_Azure_Database_for_MySQL_Flexible_Server_Compute_Storage_Firewall_VNet_TLS_Credenciais.md) e revisão da [Aula 165](165_Configuracao_JWT_ConfigurationBinder_GetValue_AddScoped_Factory_SigningKey_Expiracao.md).
> Objetivo: preparar a configuração de produção do CashFlow, apontando para o MySQL Azure e utilizando chave JWT distinta de desenvolvimento. A aula não demonstra execução, conexão bem-sucedida ou publicação da API. Exemplos complementares não foram executados; nenhum segredo real é reproduzido.

## 1. O que muda entre ambientes?

O mesmo código da API pode executar em ambientes diferentes. O que muda é a configuração: destino do banco, credenciais, chaves, expiração de tokens, logging e funcionalidades habilitadas. A ideia é separar configuração de código e promover o mesmo artefato entre ambientes quando possível.

## 2. Release não significa Production

O professor associa dotnet publish -c Release ao carregamento de appsettings.Production.json. Essa associação não é uma regra do ASP.NET Core.

| Dimensão | Exemplos | Responsabilidade |
|---|---|---|
| Build configuration | Debug, Release | Compilação e otimizações |
| Host environment | Development, Staging, Production | Comportamento e configuração em execução |
| Deployment target | Local, contêiner, Azure | Local onde o processo executa |

É possível executar um build Release em Development ou um build Debug em Production. A seleção do JSON depende do ambiente do host, não da configuração de compilação.

## 3. O comando publish

```bash
dotnet publish -c Release -o ./publish
```

-c seleciona a configuração de build; -o indica o diretório de saída. Publish prepara os arquivos necessários à distribuição. Comentários comuns do código-fonte não integram o IL executável em Debug nem em Release. Release normalmente habilita otimizações e pode alterar símbolos de compilação e informações de depuração, conforme projeto. Não implica automaticamente trimming, ausência de PDB ou remoção de todo código de diagnóstico.

## 4. Ambiente do host

No modelo padrão de ASP.NET Core, DOTNET_ENVIRONMENT e ASPNETCORE_ENVIRONMENT podem definir o ambiente. Se ambos estiverem ausentes, o padrão é Production. A precedência entre eles depende do modelo de hosting; com WebApplication.CreateBuilder, DOTNET_ENVIRONMENT tem precedência sobre ASPNETCORE_ENVIRONMENT. Evite valores conflitantes.

Exemplo Bash, executando a mesma DLL:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet ./publish/CashFlow.Api.dll
ASPNETCORE_ENVIRONMENT=Production dotnet ./publish/CashFlow.Api.dll
```

Execute separadamente e sem DOTNET_ENVIRONMENT conflitante. O caminho é ilustrativo. Não foram realizados testes nesta aula.

## 5. Nome e capitalização dos arquivos

- appsettings.json: configuração base.
- appsettings.Development.json: sobreposição de desenvolvimento.
- appsettings.Production.json: sobreposição de produção.

Em Linux, nomes de arquivos são sensíveis a maiúsculas e minúsculas. Use Production com P maiúsculo quando o ambiente se chama Production. Um arquivo appsettings.production.json pode não ser encontrado no contêiner Linux. O arquivo de ambiente é normalmente opcional na configuração padrão; sua ausência não garante erro imediato.

## 6. Precedência dos provedores

Na configuração padrão de aplicação com WebApplication.CreateBuilder, em ordem simplificada de menor para maior prioridade:

```mermaid
flowchart TD
 A[appsettings.json] --> B[appsettings.Environment.json]
 B --> C[User Secrets em Development]
 C --> D[Variáveis de ambiente]
 D --> E[Argumentos de linha de comando]
 E --> F[IConfiguration]
```

Provedores posteriores sobrescrevem valores de mesma chave. Configuração personalizada pode mudar essa ordem. O ambiente do host é determinado separadamente, antes da seleção do JSON específico.

## 7. Procedimento demonstrado

O professor copia appsettings.Development.json no projeto CashFlow.Api, renomeia a cópia para Production e edita três valores: connection string, chave de assinatura JWT e duração do token. A duração passa de 1000 para 30 minutos. O arquivo é retirado da pasta do projeto ao final, para não ser enviado ao Git.

## 8. Valores confirmados e reconstruídos

| Item | Development | Production demonstrado |
|---|---|---|
| Servidor MySQL | Local | Servidor Azure database-cashflow |
| Database | cache-flow-db | cache-flow-db |
| Usuário | Configuração local | API (administrador) |
| Senha | Local | Senha gerada na aula 228 |
| Signing key | Chave de desenvolvimento | Nova chave de 32 caracteres |
| Expiração JWT | 1000 minutos | 30 minutos |
| TLS | Não especificado | SslMode=Required |

O FQDN e a grafia exata das chaves JSON não são lidos integralmente. Usamos as convenções reconstruídas na aula 165. Não reproduzimos credenciais.

## 9. Obtendo a connection string

No recurso MySQL Azure, o professor abre Settings > Connect e copia o exemplo para conexão por aplicação. O portal fornece um modelo, não uma garantia de conectividade. É preciso selecionar o driver correto, substituir placeholders e conferir servidor, usuário, banco e TLS.

## 10. Anatomia da connection string

Exemplo ilustrativo, não utilizável sem configuração:

```text
Server=<FQDN>;Port=3306;Database=cache-flow-db;User ID=<USUARIO>;Password=<SEGREDO>;SslMode=Required;
```

| Campo | Finalidade |
|---|---|
| Server | Hostname do servidor |
| Port | Porta TCP, normalmente 3306 |
| Database | Banco lógico inicial |
| User ID | Identidade MySQL |
| Password | Credencial |
| SslMode | Política TLS do cliente |

O nome do banco não cria o banco automaticamente por si só. A criação do schema depende de provisionamento e migrations. O curso não testa a conexão nesta aula.

## 11. Aspas, JSON e escaping

O professor remove aspas do modelo copiado. Não generalize essa operação: aspas podem ser necessárias para representar valores com caracteres especiais. JSON e connection strings possuem regras de escaping distintas. Uma senha com ponto e vírgula, aspas ou barra invertida pode exigir tratamento específico.

Para construir uma string com MySqlConnector, por exemplo:

```csharp
var cs = new MySqlConnector.MySqlConnectionStringBuilder
{
    Server = host,
    Database = "cache-flow-db",
    UserID = user,
    Password = password,
    SslMode = MySqlConnector.MySqlSslMode.VerifyFull
}.ConnectionString;
```

Fragmento ilustrativo, pressupõe variáveis e pacote disponíveis. Não registre cs em logs. O builder ajuda a serializar valores corretamente.

## 12. TLS: Required versus VerifyFull

O professor mantém SslMode=Required e remove SslCa. Em clientes como MySqlConnector, Required exige criptografia, mas não garante validação da identidade do servidor.

| Modo | Comportamento típico no MySqlConnector |
|---|---|
| Disabled | Não usa TLS |
| Preferred | Tenta TLS, pode aceitar conexão sem TLS |
| Required | Exige TLS, sem validação completa do servidor |
| VerifyCA | Valida cadeia do certificado |
| VerifyFull | Valida cadeia e hostname |

Verifique a documentação do driver efetivamente utilizado. Em produção, prefira VerifyFull com cadeia de confiança adequada. Remover SslCa pode ser aceitável se a CA já estiver no trust store e o cliente usar essa fonte; não é uma regra universal. TLS sem validação de identidade não oferece a mesma proteção contra intermediários maliciosos.

## 13. Rede e autenticação

Mesmo uma connection string correta pode falhar devido a DNS, firewall, rota, TLS, credenciais ou privilégios. A aula 228 não autorizou o IP local. O acesso a partir da futura hospedagem precisa ser validado. Não confunda autenticação do banco com autenticação JWT dos usuários da API.

## 14. Menor privilégio

A demonstração usa API, o administrador MySQL. Para produção real, prefira identidade de runtime limitada às operações necessárias e identidade separada para migrations. Se o projeto executa MigrateAsync no startup, avalie o impacto dos privilégios DDL. O usuário da API não deve receber privilégios administrativos apenas por conveniência.

## 15. Configuração JWT

O professor substitui a signing key de desenvolvimento por uma nova chave e reduz a duração. Em JWT assinado com HMAC, a chave simétrica é compartilhada entre emissor e validador. Quem obtém essa chave pode produzir assinaturas válidas. Não confundir com senha do usuário, hash BCrypt ou criptografia do payload.

## 16. Caracteres, bytes e entropia

32 caracteres não são necessariamente 32 bytes, pois UTF-8 usa comprimentos variáveis. Tampouco garantem 256 bits de entropia. Para HS256, use chave com pelo menos 256 bits de tamanho e geração criptograficamente segura. Uma sequência previsível de 32 caracteres continua insegura.

## 17. Geração criptograficamente segura

Exemplo C# para gerar 32 bytes aleatórios e codificar em Base64:

```csharp
using System.Security.Cryptography;

byte[] key = RandomNumberGenerator.GetBytes(32);
string encodedKey = Convert.ToBase64String(key);
```

O resultado Base64 possui 44 caracteres, incluindo padding. Guarde-o diretamente em fonte protegida. Se a aplicação adotar essa representação, emissor e validador devem concordar sobre decodificar com Convert.FromBase64String ou tratar a representação como texto. Alterar apenas um lado quebra validação. Não foi modificado o gerador do curso.

## 18. Separação de chaves por ambiente

Usar chaves distintas reduz o impacto de exposição de uma chave de desenvolvimento e impede que tokens assinados com ela sejam aceitos em produção apenas por compartilharem o mesmo segredo. Validação de issuer, audience e algoritmo também deve ser configurada conforme arquitetura. Todas as réplicas do mesmo ambiente precisam de configuração de assinatura/validação compatível.

## 19. Expiração JWT

1000 minutos equivalem a 16h40min; 30 minutos equivalem a meia hora. A redução é de 97% na duração nominal. O claim exp indica o instante de expiração. O tempo real de aceitação depende também da validação de lifetime e ClockSkew. Se ClockSkew for zero, não há tolerância adicional configurada; o padrão de bibliotecas pode admitir tolerância.

## 20. Expiração não é revogação

Um token assinado pode permanecer válido até expirar, salvo mecanismos adicionais de revogação ou invalidação. Reduzir a duração diminui a janela de uso de um token roubado, mas não elimina esse risco. Refresh tokens, revogação e rotação exigem desenho próprio; não foram implementados nesta aula.

## 21. Rotação da signing key

Trocar uma chave simétrica sem manter mecanismo de validação da anterior pode invalidar tokens existentes imediatamente. Planeje rotação coordenada entre réplicas. Uma estratégia possível utiliza identificadores de chave (kid), período de transição e retirada controlada da chave antiga. Em comprometimento, a prioridade pode ser revogação imediata.

## 22. JSON seguro para versionamento

Exemplo de appsettings.Production.json sem segredos, com nomes reconstruídos conforme aulas anteriores:

```json
{
  "ConnectionStrings": {
    "Connection": ""
  },
  "Settings": {
    "JWT": {
      "SigningKey": "",
      "ExpiresMinutes": 30
    }
  }
}
```

Valores vazios são marcadores, não configuração funcional. A chave Connection deve corresponder ao argumento real de GetConnectionString no projeto. Não copie cegamente outras configurações de Development, como logging excessivo ou flags de testes.

## 23. Variáveis de ambiente

| Caminho IConfiguration | Variável de ambiente |
|---|---|
| ConnectionStrings:Connection | ConnectionStrings__Connection |
| Settings:JWT:SigningKey | Settings__JWT__SigningKey |
| Settings:JWT:ExpiresMinutes | Settings__JWT__ExpiresMinutes |

O duplo underscore é convertido em separador hierárquico. Valores podem ser injetados pela plataforma de hospedagem, sem reconstruir a imagem. Variáveis de ambiente também exigem proteção contra inspeção indevida, dumps e logs.

## 24. Leitura e validação de configuração

Exemplo complementar de fail-fast:

```csharp
var connection = builder.Configuration.GetConnectionString("Connection");
var signingKey = builder.Configuration["Settings:JWT:SigningKey"];
var expires = builder.Configuration.GetValue<int>("Settings:JWT:ExpiresMinutes");

if (string.IsNullOrWhiteSpace(connection) ||
    string.IsNullOrWhiteSpace(signingKey) || expires <= 0)
{
    throw new InvalidOperationException(
        "Configuração obrigatória ausente ou inválida.");
}
```

Não inclua valores secretos na exceção. O exemplo não valida toda a semântica da conexão ou força criptográfica. Options pattern com ValidateOnStart é outra abordagem. Fragmento não compilado independentemente.

## 25. Git e arquivos secretos

O professor recorta o arquivo Production para fora do projeto. Isso evita sua inclusão imediata no repositório, mas não constitui gerenciamento seguro de segredos. Um arquivo Production sem valores secretos pode ser versionado normalmente. O problema é o conteúdo sensível, não o nome do arquivo.

Exemplo de regra para arquivo local secreto:

```gitignore
appsettings.Production.local.json
.env
```

O arquivo local adicional não é carregado automaticamente pelo host padrão. gitignore não remove arquivos já rastreados nem apaga histórico. Se um segredo foi publicado, rotacione-o e avalie limpeza de histórico e cópias.

## 26. Docker e vazamento de segredos

Se um JSON com credenciais entra no contexto e é copiado pelo Dockerfile, pode aparecer em camadas, cache, artefatos ou imagem final. Apagar o arquivo em uma instrução posterior não garante remoção de camadas anteriores. Multi-stage build não resolve o problema se o publish copiar o JSON para a imagem final.

Use .dockerignore para excluir arquivos secretos específicos e injete valores no runtime. Não use ARG ou ENV no Dockerfile para gravar segredos. BuildKit secret mounts atendem necessidades de build, não substituem configuração secreta de runtime.

## 27. Azure DevOps Secure Files versus runtime secrets

O professor anuncia que mostrará como armazenar o arquivo de forma segura no Azure DevOps. Nesta aula não cria Secure Files, Variable Groups ou Service Connections. Secure Files protege armazenamento e acesso ao arquivo no pipeline, mas não protege automaticamente seu conteúdo depois de baixado ou copiado para uma imagem. Para configuração de runtime, prefira mecanismos de segredos da hospedagem ou Key Vault com identidade gerenciada quando suportado.

## 28. Fluxo recomendado

```mermaid
flowchart LR
 G[Git: código e JSON sem segredos] --> P[Pipeline: build e testes]
 P --> R[ACR: imagem sem segredos]
 R --> H[Hospedagem]
 K[Cofre de segredos] -->|Identidade autorizada| H
 H --> D[MySQL Azure]
```

A imagem pode ser promovida entre ambientes sem incorporar credenciais. O cofre e a identidade são propostas complementares, não recursos criados pelo professor nesta aula.

## 29. Diagnóstico

| Sintoma | Investigar |
|---|---|
| JSON Production não carregado | Ambiente efetivo, capitalização, diretório e publicação |
| API conecta ao banco local | Precedência de configuração e chave correta |
| Access denied | Credenciais e privilégios |
| Erro TLS | CA, hostname e modo do driver |
| Unknown database | Provisionamento e migrations |
| JWT retorna 401 | Assinatura, expiração, issuer, audience e relógio |
| Token antigo falha após deploy | Rotação de chave e consistência entre réplicas |

## 30. Checklist antes de publicar

- Conferir ambiente efetivo sem registrar segredos.
- Confirmar FQDN, banco lógico, firewall e TLS.
- Validar configuração obrigatória no startup.
- Garantir chaves distintas por ambiente e consistentes entre réplicas.
- Revisar Git, contexto Docker, artefatos e logs.
- Definir identidade de runtime e estratégia de migrations.
- Testar conectividade e autenticação a partir da hospedagem real.

## 31. Estado do curso

Servidor MySQL e ACR foram provisionados nas aulas anteriores. Nesta aula o professor prepara e retira o arquivo de produção da pasta do projeto. Ainda não demonstra integração do repositório, armazenamento protegido no Azure DevOps, publicação de imagem, deploy ou conexão funcional ao MySQL.

## 32. Exercícios comentados

1. Release seleciona Production? **Não**, são dimensões independentes.
2. Debug pode executar em Production? **Sim.**
3. Qual ambiente padrão sem configuração explícita? **Production**, no host padrão.
4. Variáveis de ambiente podem sobrescrever JSON? **Sim**, na configuração padrão.
5. Linux distingue Production de production no nome do arquivo? **Sim.**
6. SslMode=Required valida necessariamente hostname? **Não**, no MySqlConnector.
7. Database na connection string cria o banco? **Não por si só.**
8. 32 caracteres garantem 256 bits de entropia? **Não.**
9. Base64 é criptografia? **Não**, é codificação.
10. Quanto dura 1000 minutos? **16h40min.**
11. Expiração de 30 minutos revoga tokens roubados imediatamente? **Não.**
12. gitignore apaga segredos do histórico? **Não.**
13. Apagar arquivo em camada Docker posterior elimina segredo anterior? **Não necessariamente.**
14. Secure Files garante que imagem final não contenha segredo? **Não.**
15. É possível alterar credenciais sem reconstruir a imagem? **Sim**, usando configuração de runtime.

## 33. Referências e síntese

- [Ambientes ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/environments)
- [Configuração ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)
- [Segredos de aplicação](https://learn.microsoft.com/aspnet/core/security/app-secrets)
- [MySqlConnector connection options](https://mysqlconnector.net/connection-options/)
- [RFC 7518 — JSON Web Algorithms](https://www.rfc-editor.org/rfc/rfc7518)
- [Docker build secrets](https://docs.docker.com/build/building/secrets/)
- [Azure Pipelines Secure Files](https://learn.microsoft.com/azure/devops/pipelines/library/secure-files)

Compile uma vez, configure por ambiente e mantenha segredos fora do artefato. Referências indicadas para aprofundamento, não consultadas ao vivo. Exemplos não executados; nenhum recurso Azure, arquivo de configuração real ou código da API foi modificado.
