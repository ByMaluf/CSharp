# Aula 228 — Azure Database for MySQL: Flexible Server, dimensionamento, networking e segurança

> Fonte: transcrição de 11min21s. Pré-requisito: [Aula 227 — Azure Container Registry](227_Azure_Container_Registry_ACR_Repository_Image_Tag_Digest_Push_Pull.md).
> Objetivo: provisionar o servidor MySQL para o CashFlow. A demonstração utiliza infraestrutura econômica de laboratório. Os exemplos de SQL, CLI, arquitetura e segurança abaixo são complementos didáticos, não operações executadas.

## 1. Por que criar um banco na nuvem?

A API precisa persistir informações de usuários, despesas e tags independentemente do ciclo de vida dos contêineres. O MySQL local utilizado no desenvolvimento não é o destino pretendido para a API hospedada no Azure. Um servidor separado permite que a aplicação acesse dados persistentes pela rede.

## 2. Azure Database for MySQL

É um serviço gerenciado de banco relacional (DBaaS, modalidade de PaaS). Flexible Server é a modalidade considerada neste material. A transcrição identifica o serviço MySQL Servers, mas não verbaliza o nome completo da opção selecionada. Não confundir com Azure SQL Database, baseado na família SQL Server.

## 3. IaaS versus PaaS

| Responsabilidade | MySQL em VM própria | MySQL gerenciado |
|---|---|---|
| Sistema operacional | Cliente | Provedor |
| Instalação e manutenção do motor | Cliente | Predominantemente provedor |
| Configuração de acesso e usuários | Cliente | Cliente |
| Schema, índices e consultas | Cliente | Cliente |
| Backups | Cliente configura e opera | Serviço oferece mecanismos gerenciados; cliente define política e testa restauração |

Gerenciado não significa ausência de responsabilidade operacional.

## 4. Servidor, banco, schema e tabela

Um servidor MySQL pode hospedar vários bancos lógicos. No MySQL, DATABASE e SCHEMA são sinônimos no contexto de criação de bancos. Um banco contém tabelas, índices e outros objetos.

```mermaid
flowchart TD
 S[Servidor MySQL gerenciado] --> D[Banco cashflow]
 D --> U[Users]
 D --> E[Expenses]
 D --> T[Tags]
 S --> X[Outros bancos lógicos]
```

A aula provisiona o servidor. Não demonstra CREATE DATABASE, migrations ou criação de tabelas do CashFlow.

## 5. Arquitetura pretendida

```mermaid
flowchart LR
 G[Git e Dockerfile] --> P[Azure Pipelines]
 P -->|Push| R[ACR]
 R -->|Pull| A[Hospedagem CashFlow API]
 A -->|MySQL sobre TLS| M[MySQL Flexible Server]
 C[Cliente HTTP] -->|HTTPS| A
```

O cliente web não deve receber a connection string nem acessar diretamente o banco. A API controla regras de negócio e autorização. A hospedagem ainda não foi criada.

## 6. Acesso ao portal

Pesquisar MySQL no Azure Portal, selecionar Azure Database for MySQL Servers, clicar em Create e escolher a opção de servidor independente, não a solução WordPress. O professor mantém a assinatura existente e o resource group production.

## 7. Configuração demonstrada

| Campo | Valor narrado |
|---|---|
| Subscription | Assinatura existente do CashFlow |
| Resource group | production |
| Nome do servidor | database-cashflow (grafia reconstruída da narração) |
| Região | Padrão do portal, não identificada |
| Versão MySQL | Padrão do portal, não identificada |
| Workload | Desenvolvimento ou hobby |
| Compute | 1 CPU e 1 GB RAM, conforme professor |
| Estimativa | US$ 8,50/mês exibidos na demonstração |
| Administrador | API |
| Senha | 50 caracteres alfanuméricos |
| Rede | Acesso público e permissão ampla para serviços Azure |
| IP local | Não adicionado |
| Provisionamento | Sucesso, aproximadamente 10 minutos |

SKU exato, capacidade de armazenamento, IOPS, versão e região não são identificáveis com segurança pela transcrição.

## 8. Nome do servidor e DNS

O nome identifica o recurso e normalmente participa do hostname, por exemplo database-cashflow.mysql.database.azure.com. Este endereço é ilustrativo; consulte o FQDN real em Overview. A validação do nome não garante conectividade. DNS resolve nomes para endereços de rede; autenticação MySQL é outra etapa.

## 9. Região e versão do motor

A região afeta latência, disponibilidade de SKUs, preços e residência de dados. Em geral, aproximar API e banco reduz latência. A versão do MySQL deve ser compatível com o provider EF Core, migrations e funcionalidades utilizadas. Não escolha uma versão apenas por ser a opção padrão sem verificar compatibilidade.

## 10. Workload de desenvolvimento ou hobby

O professor escolhe uma configuração econômica porque não pretende atender clientes reais. O rótulo production do resource group não transforma um laboratório em infraestrutura dimensionada para produção. Capacidade, segurança, disponibilidade e recuperação devem ser avaliadas separadamente.

## 11. Compute, vCore e memória

Compute representa recursos de processamento. vCore é uma unidade de CPU virtual, não necessariamente um núcleo físico dedicado. RAM sustenta caches, buffers e operações de consulta. O professor escolhe a opção de 1 CPU e 1 GB de memória. O SKU não é verbalizado; não é possível afirmar o modelo exato.

## 12. Burstable versus capacidade sustentada

Como complemento, tiers Burstable são adequados a cargas intermitentes e podem usar créditos de CPU. General Purpose atende cargas mais sustentadas; Business Critical atende necessidades mais exigentes conforme oferta. Não confundir créditos de CPU com créditos promocionais da conta Azure. Verifique métricas de CPU, memória, conexões e latência antes de dimensionar.

## 13. Storage, IOPS e throughput

Storage é capacidade persistente. IOPS mede operações de entrada e saída por segundo; throughput mede volume transferido por unidade de tempo. Consultas podem ser limitadas por disco, CPU, memória, locks ou rede. A aula não informa o armazenamento selecionado. Aumentar RAM não resolve automaticamente consultas sem índices.

## 14. Custos e right-sizing

A estimativa de US$ 8,50/mês é o valor observado pelo professor, não cotação atual nem garantia de fatura. Compute, armazenamento, backups adicionais, tráfego e outras funcionalidades podem influenciar custos. Exemplo puramente aritmético: três meses a US$ 8,50 seriam US$ 25,50, sem considerar outras cobranças. Não extrapole a validade de créditos promocionais.

## 15. Administrador do MySQL

O professor escolhe API como username administrativo, diferentemente do root local. O administrador do serviço gerenciado não é necessariamente equivalente ao superusuário irrestrito de uma instalação própria. Para aplicações reais, separe a identidade administrativa da identidade de runtime.

## 16. Senha forte

A demonstração gera uma senha alfanumérica de 50 caracteres. Comprimento e aleatoriedade ajudam a resistência a tentativas de adivinhação. Não há fundamento para afirmar que todos os símbolos são proibidos: regras dependem do serviço, e caracteres especiais em connection strings podem exigir escaping. Prefira gerador criptograficamente seguro de um gerenciador confiável, em vez de sites desconhecidos.

## 17. Armazenamento de segredos

O professor guarda temporariamente a senha no Notepad++ para uso posterior na configuração. Isso é uma prática demonstrada, não recomendação de segurança. Arquivos em texto puro podem ser copiados, sincronizados ou incluídos no Git. Use gerenciador de senhas ou cofre de segredos, controle acesso e rotacione credenciais expostas. Não reproduzimos a senha real.

## 18. Networking: duas camadas de controle

Uma conexão exige caminho de rede permitido e autenticação/autorização no banco. Firewall não substitui senha; senha não substitui firewall. TLS protege o tráfego em trânsito, não concede acesso.

```mermaid
flowchart TD
 A[Cliente MySQL] --> B{Rede e firewall permitem?}
 B -->|Não| X[Conexão bloqueada]
 B -->|Sim| C[Negociação TLS]
 C --> D{Credenciais válidas?}
 D -->|Não| Y[Autenticação recusada]
 D -->|Sim| E{Privilégio SQL suficiente?}
 E -->|Não| Z[Operação recusada]
 E -->|Sim| F[Consulta autorizada]
```

## 19. Acesso público e regra para serviços Azure

O professor habilita acesso público e a opção que permite conexões de serviços Azure. Essa regra ampla pode admitir origens Azure de outras assinaturas e clientes, não somente os recursos do próprio tenant. A autenticação MySQL continua necessária. Não trate essa configuração como isolamento de produção.

## 20. Firewall e IP público

O portal oferece inclusão do IP público atual do cliente. O professor não adiciona seu IP; portanto, a conexão direta da máquina local não é autorizada pela configuração demonstrada. O IP relevante é o endereço de saída observado pelo servidor, não necessariamente o IP privado do computador. NAT, VPN e IP dinâmico podem alterar esse endereço. Evite liberar intervalos excessivamente amplos.

## 21. Matriz de conectividade

| Origem | Rede na configuração demonstrada | Autenticação |
|---|---|---|
| Serviço Azure abrangido pela regra | Potencialmente permitida | Obrigatória |
| Workbench local sem IP autorizado | Bloqueada pelo firewall, em condições normais | Não basta possuir senha |
| Cliente local com IP autorizado posteriormente | Potencialmente permitida | Obrigatória |
| Cliente web comum | Não deve conectar diretamente | Não deve possuir segredo do banco |

Permissão de rede não garante sucesso: DNS, TLS, credenciais e privilégios também precisam funcionar.

## 22. VNet e acesso privado

O professor menciona redes virtuais como alternativa mais restritiva. VNet fornece isolamento lógico de rede. Conforme modalidade e suporte, MySQL Flexible Server pode utilizar integração privada com subnet delegada ou Private Endpoint. Private DNS permite resolver o hostname para o endereço privado correto. A hospedagem da API precisa de conectividade apropriada. Estar no mesmo resource group não cria essa conectividade.

## 23. Comparação arquitetural

| Laboratório da aula | Produção recomendada, conforme requisitos |
|---|---|
| Endpoint público com regra ampla Azure | Acesso privado ou regras restritas |
| Administrador preparado para connection string | Identidade de aplicação com menor privilégio |
| Senha em editor de texto | Cofre de segredos |
| Compute mínimo | Dimensionamento por métricas e testes |
| Disponibilidade não especificada | RPO, RTO, backups e HA avaliados |

## 24. TLS e porta MySQL

A porta convencional do MySQL é TCP 3306. TLS protege confidencialidade e integridade do transporte. Prefira validação de certificado e hostname, por exemplo SslMode=VerifyFull quando suportado pelo cliente MySQL utilizado. Não desative TLS para contornar erros de configuração; confira cadeia de confiança, hostname e compatibilidade do driver.

## 25. Review + Create

Após configurar rede, o professor seleciona Review + Create e Create. O portal apresenta Deployment is in progress e depois sucesso. O tempo observado é aproximadamente 10 minutos; não é SLA nem prazo garantido. O deployment é do recurso MySQL, não da API.

## 26. Overview e operações administrativas

O professor apresenta opções de parar, reiniciar, excluir e redefinir senha. Reiniciar interrompe conexões; parar pode reduzir compute, mas armazenamento e backups podem continuar gerando custos. O serviço pode ter regras de reinício automático após determinado período. Excluir é operação destrutiva. Redefinir senha exige atualizar consumidores e avaliar conexões existentes.

## 27. Backups, PITR e alta disponibilidade

Complemento: backup gerenciado permite recuperação conforme retenção e modalidade. Point-in-time restore (PITR) recupera dados para um instante elegível, normalmente criando outro servidor. Alta disponibilidade reduz indisponibilidade em certas falhas; não substitui backup. RPO é perda de dados tolerável; RTO é tempo de recuperação tolerável. A aula não demonstra configuração dessas opções.

## 28. Connection string e ASP.NET Core

A próxima aula prepara configuração de produção. O nome correto usual é appsettings.Production.json, apesar das variações fonéticas na transcrição. Exemplo ilustrativo, não configuração real:

```text
Server=<FQDN>;Port=3306;Database=cashflow;User ID=cashflow_app;Password=<SEGREDO>;SslMode=VerifyFull;
```

A chave de configuração deve corresponder à usada pelo projeto. Por exemplo, se o código usa GetConnectionString("Connection"), a variável de ambiente é ConnectionStrings__Connection. O separador duplo underscore representa a hierarquia de configuração. Não versione o segredo em appsettings nem o incorpore à imagem Docker.

## 29. Menor privilégio no banco

Exemplo SQL complementar, executado somente por administrador autorizado após revisar a política de acesso:

```sql
CREATE DATABASE IF NOT EXISTS cashflow;
CREATE USER 'cashflow_app'@'%' IDENTIFIED BY '<SEGREDO_FORTE>';
GRANT SELECT, INSERT, UPDATE, DELETE
ON cashflow.* TO 'cashflow_app'@'%';
```

O host '%' é amplo na camada MySQL e não substitui restrições de rede. O exemplo não é receita universal: revise privilégios e hosts suportados. A identidade de runtime pode precisar de permissões adicionais conforme operações reais. Não use o placeholder como senha. Não foi executado.

## 30. EF Core e migrations

O servidor provisionado não contém necessariamente o schema esperado pelo EF Core. Migrations criam ou alteram objetos do banco. Se a aplicação executa MigrateAsync no startup, a identidade precisa dos privilégios DDL necessários; isso entra em conflito com uma identidade de runtime restrita a DML. Em produção, considere executar migrations separadamente com identidade controlada, antes do deploy. Não foi alterado o código CashFlow nesta aula.

## 31. Inspeção por Azure CLI

Exemplo Bash, não executado:

```bash
az login
az account show --output table
az mysql flexible-server list --resource-group production --output table
az mysql flexible-server show --resource-group production --name "<NOME_REAL>"
az mysql flexible-server firewall-rule list --resource-group production --name "<NOME_REAL>" --output table
```

Confira assinatura e nome reais. Evite compartilhar saídas com informações sensíveis. Nenhuma regra foi criada por estes exemplos.

## 32. Diagnóstico de conectividade

| Sintoma | Investigar |
|---|---|
| Host desconhecido | FQDN e DNS |
| Timeout | Firewall, rota, porta, estado do servidor |
| Access denied | Usuário, senha, host e privilégios |
| Erro de certificado | TLS, CA e hostname |
| Unknown database | Banco lógico ainda não criado ou nome incorreto |
| Table doesn't exist | Migrations e schema |
| Consultas lentas | Índices, locks, compute, IOPS e rede |

Teste a partir do ambiente que realmente executará a API. Um teste local bem-sucedido não prova conectividade da hospedagem.

## 33. Monitoramento e operação

Acompanhe CPU, memória, armazenamento, conexões, latência e falhas de autenticação conforme métricas disponíveis. Configure alertas e revise custos. Connection pooling reduz abertura repetitiva de conexões, mas precisa de limites coerentes com a capacidade do servidor. Não exponha connection strings em logs.

## 34. Estado do CashFlow ao final da aula

| Componente | Estado demonstrado |
|---|---|
| Dockerfile | Criado anteriormente |
| Resource group production | Criado |
| ACR Basic | Criado |
| Servidor MySQL | Provisionado |
| Banco lógico e tabelas | Não demonstrados |
| Connection string de produção | Próxima aula |
| Hospedagem e CI/CD | Ainda não demonstrados |

## 35. Exercícios comentados

1. MySQL gerenciado é igual a uma VM? **Não**, o provedor gerencia parte da infraestrutura e do motor.
2. Criar servidor cria todas as tabelas? **Não**, schema e migrations são etapas distintas.
3. Resource group production define ambiente .NET? **Não.**
4. 1 vCore é necessariamente um núcleo físico dedicado? **Não.**
5. US$ 8,50 é preço atual garantido? **Não**, estimativa observada na aula.
6. Regra de serviços Azure restringe acesso à própria assinatura? **Não.**
7. Firewall permitido dispensa senha? **Não.**
8. IP privado local é necessariamente o IP visto pelo firewall? **Não**, pode existir NAT.
9. TLS substitui autorização SQL? **Não.**
10. Deve-se usar administrador como usuário da API? **Preferencialmente não**, aplique menor privilégio.
11. Senha longa pode ser versionada? **Não**, deve ser protegida como segredo.
12. Parar servidor elimina todos os custos? **Não necessariamente.**
13. Alta disponibilidade substitui backup? **Não.**
14. Migrations podem exigir privilégios diferentes do runtime? **Sim**, especialmente DDL.
15. O professor conectou a API ao banco nesta aula? **Não**, apenas provisionou o servidor.

## 36. Referências e síntese

- [Azure Database for MySQL Flexible Server](https://learn.microsoft.com/azure/mysql/flexible-server/overview)
- [Conectividade e rede](https://learn.microsoft.com/azure/mysql/flexible-server/concepts-networking)
- [Compute e armazenamento](https://learn.microsoft.com/azure/mysql/flexible-server/concepts-compute-storage)
- [Backups e restauração](https://learn.microsoft.com/azure/mysql/flexible-server/concepts-backup-restore)
- [Configuração ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)

Servidor, banco lógico, rede, autenticação, TLS e schema são responsabilidades distintas. A configuração econômica da aula é adequada ao objetivo didático, mas não constitui arquitetura de produção validada. Referências indicadas para aprofundamento sem consulta ao vivo. Nenhum recurso Azure, usuário, senha, banco ou pipeline foi criado pelo autor destas notas. Exemplos não executados; preços e limites atuais não verificados.
