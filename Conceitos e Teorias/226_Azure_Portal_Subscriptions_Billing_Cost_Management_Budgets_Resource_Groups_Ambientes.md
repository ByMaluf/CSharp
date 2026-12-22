# Aula 226 — Azure Portal: Subscriptions, Cost Management e Resource Groups

> Fonte: transcrição de 15min48s. Pré-requisito: [Aula 225 — Conta Azure e custos](225_Microsoft_Azure_Conta_Assinatura_Free_Tier_Creditos_Resource_Groups_Custos.md).
> Objetivo: navegar pelo portal, organizar a assinatura do CashFlow, consultar faturamento e criar o grupo production. Exemplos de CLI, arquitetura e custos são complementos não executados.

## 1. Visão geral do portal

O professor acessa https://portal.azure.com/ com a conta criada anteriormente. A Home apresenta serviços recentes, atalhos para serviços, catálogo, pesquisa global e materiais introdutórios. Recentes facilita voltar a recursos acessados; não representa inventário completo. A pesquisa permite localizar serviços pelo nome sem percorrer todo o catálogo.

## 2. Catálogo versus recursos existentes

Um serviço é uma oferta da plataforma; um recurso é uma instância provisionada dessa oferta. Encontrar um serviço no catálogo não significa que já exista um recurso nem que ele esteja disponível gratuitamente na assinatura. Região, SKU, quotas e políticas podem restringir a criação.

## 3. Pesquisa do banco de dados

A transcrição menciona SQL Database ao falar do futuro banco MySQL. Não confunda Azure SQL Database (família SQL Server) com Azure Database for MySQL — Flexible Server (MySQL gerenciado). O CashFlow utiliza MySQL; a escolha concreta será confirmada na aula de provisionamento. Não são serviços intercambiáveis sem adaptações de provider, SQL e migrations.

## 4. Os três pontos da aula

| Área | Finalidade |
|---|---|
| Subscriptions | Escopo administrativo, quotas e associação ao faturamento |
| Cost Management + Billing | Acompanhamento de consumo, créditos e faturas |
| Resource Groups | Agrupamento lógico e ciclo de vida dos recursos |

## 5. Subscription

Uma assinatura Azure é um escopo administrativo que contém recursos e está associado a uma estrutura de faturamento. O professor encontra Azure Subscription 1, criada automaticamente no cadastro. A assinatura possui um identificador próprio (Subscription ID) e um nome de exibição.

A explicação de que assinatura é a pessoa que paga a conta é uma simplificação. A assinatura não é uma pessoa nem uma conta bancária: ela vincula consumo a uma estrutura de cobrança e delimita administração, políticas e quotas.

## 6. Identidade, diretório e faturamento

| Conceito | Papel |
|---|---|
| Identidade | Autenticação de usuário ou workload |
| Tenant Entra ID | Diretório de identidades |
| Subscription | Escopo de recursos e consumo |
| Billing account | Relação comercial e administração de cobrança |
| Billing profile / invoice section | Agrupamentos de faturamento em contratos que os suportam |

A estrutura exata depende do contrato (por exemplo MCA, EA ou outras ofertas). Permissão de Owner na assinatura não equivale automaticamente a administrador de faturamento.

## 7. Hierarquia administrativa

```mermaid
flowchart TD
 T[Tenant Entra ID] --> M[Management group]
 M --> S[Subscription]
 S --> R1[Resource group production]
 S --> R2[Resource group test]
 R1 --> A[API produção]
 R1 --> B[Banco produção]
 R2 --> C[API teste]
 R2 --> D[Banco teste]
```

Management groups organizam assinaturas; resource groups não são aninhados. O tenant fornece o contexto de identidade. A estrutura de faturamento é relacionada, mas não é necessariamente a mesma árvore administrativa.

## 8. Hierarquia de faturamento

```mermaid
flowchart TD
 A[Billing account] --> B[Billing profile]
 B --> C[Invoice section]
 C --> D[Subscription A]
 C --> E[Subscription B]
```

Exemplo de estrutura Microsoft Customer Agreement (MCA), não universal. Uma fatura pode agregar consumo de várias assinaturas. Não presuma uma fatura independente por assinatura.

## 9. Cenário de consultoria para clientes

O professor sugere separar projetos e clientes por assinaturas. É possível administrar recursos de terceiros com autorização adequada. Porém, cadastrar dados de outra empresa não transfere automaticamente responsabilidade financeira. Criação, transferência de cobrança e acesso dependem do contrato, permissões e consentimento do cliente.

Para projetos corporativos, prefira assinatura e tenant sob controle do cliente, com acesso delegado ao prestador. Azure Lighthouse pode ser considerado para administração delegada entre tenants, quando aplicável. Evite dependência de uma conta pessoal do desenvolvedor.

## 10. Criando uma assinatura

Na demonstração: pesquisar Subscriptions, selecionar Add, informar nome e escolher conta de faturamento disponível. As opções dependem da oferta e das permissões. Uma nova assinatura não implica automaticamente novo crédito promocional. Nesta aula não é criada uma segunda assinatura.

## 11. Renomeando a assinatura

O professor seleciona Rename e adota a convenção pessoa_projeto_Subscription. Exemplo reconstruído: Ellison_CashFlow_Subscription. O portal indica possível demora de dois a dez minutos; na demonstração, atualizar a página exibe o novo nome.

Renomear altera o nome de exibição, não o Subscription ID. Integrações devem preferir identificadores estáveis. O prazo observado não é garantia de propagação.

## 12. Convenções de nomenclatura

| Escopo | Exemplo complementar |
|---|---|
| Assinatura | sub-cashflow-lab |
| Grupo de produção | rg-cashflow-prod |
| Grupo de teste | rg-cashflow-test |
| Grupo compartilhado | rg-cashflow-shared |

O professor utiliza production como nome real do grupo. Os nomes acima são sugestões, não alterações feitas no curso. Restrições de nomes variam por tipo de recurso; alguns exigem unicidade global.

## 13. Separação por assinatura ou grupo?

Assinaturas separadas podem fornecer limites administrativos, quotas, políticas e isolamento de faturamento conforme contrato. Grupos separados organizam recursos dentro da mesma assinatura e facilitam acesso, custos e ciclo de vida. Não é necessário criar uma assinatura para cada projeto pequeno. Em organizações maiores, produção e não produção podem justificar assinaturas distintas.

## 14. Azure Cost Management + Billing

O professor pesquisa Cost Management e acessa a área de faturamento. Observa créditos restantes, faturas e consumo corrente. A moeda exibida é euro devido ao cadastro em Portugal. A moeda e conversão efetivas dependem da oferta e conta de faturamento; não são determinadas pela região do recurso.

## 15. Cost Analysis

Permite analisar custos por período e escopo, com agrupamentos por serviço, recurso, resource group, assinatura e tags quando disponíveis. O custo exibido pode sofrer atraso e ajustes. Fatura consolidada, custo acumulado e previsão são conceitos diferentes.

| Métrica | Significado |
|---|---|
| Actual cost | Custo atribuído conforme dados de cobrança |
| Forecast | Projeção baseada em dados disponíveis |
| Amortized cost | Distribuição de determinados compromissos ao longo do período |
| Credit balance | Saldo de créditos elegíveis |

## 16. Budget

Um orçamento define um valor de referência para acompanhar consumo em determinado período e escopo. Pode configurar alertas por percentual de custo real ou previsto, conforme suporte. O professor demonstra a opção de alerta a 70%.

Exemplo hipotético: orçamento de R$ 100, alerta a 70% = R$ 70. O valor não é cotação nem configuração realizada.

## 17. Correção crítica: orçamento não é bloqueio de cobrança

O professor afirma que o Azure interrompe serviços quando o orçamento é excedido. Isso não é comportamento padrão de Azure Budgets. O orçamento normalmente envia notificações; recursos continuam executando e podem gerar custos.

| Mecanismo | Comportamento |
|---|---|
| Budget | Monitora e notifica |
| Spending limit | Limita consumo em ofertas elegíveis conforme regras da assinatura |
| Automação | Pode executar ações configuradas, como desligar recursos |
| Azure Policy | Restringe configurações ou provisionamento conforme políticas |

Automação requer configuração, permissões e tratamento de falhas. Mesmo desligar um recurso pode não eliminar todos os custos. Alertas e dados de cobrança podem chegar com atraso.

## 18. Exemplo de alertas

Para um orçamento hipotético de R$ 200: 50% = R$ 100; 70% = R$ 140; 90% = R$ 180; 100% = R$ 200. Configure destinatários responsáveis e revise o escopo. Não presuma que o e-mail seja enviado exclusivamente ao pagador; os destinatários dependem da configuração.

## 19. Resource Group

Um grupo de recursos é um contêiner lógico para recursos gerenciados pelo Azure Resource Manager. Cada grupo pertence a uma assinatura. Recursos normalmente pertencem a um único grupo por vez; existem também recursos em escopos de assinatura, tenant ou management group, portanto nem todo objeto Azure pertence obrigatoriamente a um grupo.

O grupo não é uma rede virtual, uma máquina, um servidor nem um ambiente ASP.NET Core.

## 20. Ciclo de vida e isolamento

Agrupe recursos com ciclo de vida relacionado. Excluir um grupo pode excluir seus recursos, inclusive bancos e dados. Recursos compartilhados podem exigir grupos próprios. Locks, dependências e permissões podem impedir exclusões.

Separar grupos não cria automaticamente isolamento de rede ou dados. Use redes, firewall, RBAC, identidades e configurações apropriadas.

## 21. Ambientes de desenvolvimento

| Ambiente | Finalidade |
|---|---|
| Development | Implementação e testes locais ou compartilhados |
| Test / QA | Validação funcional e integração |
| Staging / Homologação | Validação próxima da produção e aceite |
| Production | Atendimento aos usuários reais |

Os nomes e etapas variam por organização. Teste automatizado não exige necessariamente ambiente cloud permanente. Homologação pode envolver usuários convidados e dados sintéticos ou anonimizados.

## 22. Promoção de versões

```mermaid
flowchart LR
 A[Desenvolvimento] --> B[CI: build e testes]
 B --> C[Artefato versionado]
 C --> D[Teste / QA]
 D --> E[Homologação]
 E --> F[Produção]
```

Uma prática recomendada é promover o mesmo artefato imutável entre ambientes, alterando configuração externa, não recompilando versões diferentes sem necessidade. Aprovações e verificações podem controlar a promoção. Estratégias de entrega contínua podem variar.

## 23. Resource Group versus ambiente .NET

Um grupo chamado production não configura ASPNETCORE_ENVIRONMENT. O ambiente do host ASP.NET Core deve ser definido na configuração da aplicação ou hospedagem. Da mesma forma, Azure Pipelines Environments é um recurso de CI/CD para representar destinos e controles de deploy, distinto de Resource Groups.

## 24. Banco de dados por ambiente

O professor recomenda bancos distintos para teste e produção. Isso reduz risco de alterações acidentais, contaminação de dados e exposição de informações reais. Separe credenciais e permissões. Não copie dados pessoais de produção para testes sem tratamento e autorização adequados.

## 25. Exemplo de análise por grupo

Valores fictícios:

| Grupo | API | Banco | Total |
|---|---:|---:|---:|
| production | R$ 80 | R$ 120 | R$ 200 |
| test | R$ 30 | R$ 40 | R$ 70 |
| Total | R$ 110 | R$ 160 | R$ 270 |

O agrupamento facilita atribuição de custos. Nem todo custo compartilhado pode ser atribuído automaticamente a um único grupo; tags e regras de alocação podem complementar a análise.

## 26. Criando o grupo production

Passos demonstrados:
1. Pesquisar Resource Groups.
2. Selecionar Create.
3. Escolher a assinatura renomeada do CashFlow.
4. Informar production como nome.
5. Conferir região e demais campos exigidos.
6. Selecionar Review + Create.
7. Confirmar Create e verificar a notificação.

O professor confirma a criação do grupo. A região selecionada não é identificada na transcrição. O grupo ainda não contém API ou banco. A validação verde não garante que todo recurso futuro será permitido.

## 27. Região do grupo

A região de um resource group determina onde seus metadados são armazenados. Os recursos podem estar em outras regiões, conforme disponibilidade e políticas. Para reduzir latência e custos de tráfego, avalie colocar API e banco próximos, sem ignorar requisitos de disponibilidade e residência de dados.

## 28. Complemento: Azure CLI

```bash
az login
az account list --output table
az account set --subscription "<SUBSCRIPTION_ID>"
az account show --output table
az group list --output table
```

Exemplo de criação, somente após conferir a assinatura e região:

```bash
az group create --name production --location brazilsouth
az group show --name production --output table
```

brazilsouth é uma escolha ilustrativa, não a região confirmada do professor. Os comandos não foram executados. Criar um grupo não provisiona automaticamente recursos de computação.

## 29. Segurança e governança

RBAC permite atribuir permissões no escopo do grupo ou assinatura. Azure Policy pode restringir regiões, SKUs e configurações. Tags auxiliam organização e relatórios, mas não são fronteiras de segurança. Locks podem proteger contra exclusões acidentais, sem substituir backups. Para CI/CD, conceda à identidade de deploy apenas as permissões necessárias.

## 30. Estado do CashFlow ao final da aula

| Item | Estado demonstrado |
|---|---|
| Conta Azure | Criada na aula anterior |
| Assinatura | Existente e renomeada |
| Cost Management | Consultado |
| Budget | Opção apresentada, criação não confirmada |
| Resource group production | Criado |
| Banco MySQL | Ainda não criado |
| Hospedagem da API | Ainda não criada |

## 31. Exercícios comentados

1. Subscription é a pessoa que paga? **Não**, é um escopo administrativo associado ao faturamento.
2. Renomear assinatura altera seu ID? **Não.**
3. Budget de R$ 100 impede gasto superior? **Não**, normalmente apenas monitora e notifica.
4. Grupo production configura ambiente .NET? **Não.**
5. Um grupo pode conter recursos em regiões diferentes? **Sim**, conforme políticas e suporte.
6. Grupos separados garantem isolamento de rede? **Não.**
7. Azure SQL Database é MySQL? **Não.**
8. Uma assinatura nova garante US$ 200 adicionais? **Não.**
9. Excluir grupo pode excluir banco? **Sim**, verifique dependências e backups.
10. O banco CashFlow foi criado nesta aula? **Não.**
11. É possível analisar custo por grupo? **Sim**, conforme escopo e dados disponíveis.
12. É obrigatório recompilar para promover a produção? **Não**, prefira promover artefato validado quando aplicável.

## 32. Referências oficiais e síntese

- [Resource groups](https://learn.microsoft.com/azure/azure-resource-manager/management/manage-resource-groups-portal)
- [Azure subscriptions](https://learn.microsoft.com/azure/cloud-adoption-framework/ready/azure-setup-guide/organize-resources)
- [Budgets](https://learn.microsoft.com/azure/cost-management-billing/costs/tutorial-acm-create-budgets)
- [Spending limit](https://learn.microsoft.com/azure/cost-management-billing/manage/spending-limit)
- [Azure Database for MySQL](https://learn.microsoft.com/azure/mysql/flexible-server/overview)
- [Azure CLI group](https://learn.microsoft.com/cli/azure/group)

Assinaturas delimitam administração e consumo; Cost Management acompanha custos; grupos organizam recursos e ciclo de vida. Ambientes exigem isolamento e configuração próprios. Referências indicadas para aprofundamento, sem consulta ao vivo. Nenhum recurso Azure foi criado ou modificado durante a elaboração deste documento.
