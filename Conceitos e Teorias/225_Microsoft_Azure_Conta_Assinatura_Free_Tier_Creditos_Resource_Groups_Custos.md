# Aula 225 — Microsoft Azure: conta, assinatura, créditos e custos

> Fonte: transcrição de 8min35s. Pré-requisito: [Aula 224 — Dockerfile](224_Dockerfile_MultiStage_Runtime_COPY_From_ENTRYPOINT_Production_Swagger.md).
> Objetivo: preparar a conta de nuvem para hospedar o CashFlow. Nesta aula o professor conclui o cadastro, mas ainda não provisiona banco ou servidor. Os conceitos administrativos e exemplos de custos são complementos didáticos. Condições comerciais não foram verificadas ao vivo.

## 1. Azure versus Azure DevOps

| Plataforma | Responsabilidade | Portal |
|---|---|---|
| Azure DevOps Services | Código, planejamento, CI/CD | https://dev.azure.com/ |
| Microsoft Azure | Recursos de nuvem, execução, armazenamento e rede | https://portal.azure.com/ |

A mesma identidade pode acessar ambos, mas uma organização DevOps não é uma assinatura Azure. Criar a conta DevOps não provisiona infraestrutura Azure. Uma integração de deploy precisa de autorização própria.

## 2. Arquitetura pretendida

```mermaid
flowchart LR
 A[Git / Azure Repos] --> B[Azure Pipelines]
 B --> C[Build e testes]
 C --> D[Imagem Docker]
 D --> E[Registry]
 E --> F[Hospedagem da API no Azure]
 F --> G[Banco de dados]
 H[Clientes HTTP] --> F
```

O registry, serviço de hospedagem e modalidade de banco ainda não foram definidos nesta aula. O desenho representa a arquitetura conceitual, não recursos existentes.

## 3. Computação em nuvem

Cloud computing disponibiliza recursos computacionais sob demanda, com provisionamento por interfaces ou APIs, medição de consumo e possibilidade de escalabilidade. Não significa ausência de servidores: a infraestrutura física continua existindo e é administrada pelo provedor conforme o modelo contratado.

## 4. IaaS, PaaS e SaaS

| Modelo | Exemplo | Responsabilidade do cliente |
|---|---|---|
| IaaS | Azure Virtual Machines | SO convidado, aplicação, configuração |
| PaaS | App Service, banco gerenciado | Aplicação, dados, identidade e configuração |
| SaaS | Azure DevOps Services | Uso, dados e permissões da organização |

Um servidor para API não precisa necessariamente ser uma VM. Um serviço gerenciado pode executar contêineres sem administração direta do sistema operacional. A responsabilidade pela segurança permanece compartilhada.

## 5. Identidade, tenant e assinatura

A conta de usuário autentica uma identidade. Um tenant Microsoft Entra ID representa um diretório de identidades. A assinatura Azure é uma unidade administrativa e de faturamento associada a um tenant. Uma identidade pode ter acesso a várias assinaturas, dependendo das permissões.

Não confunda assinatura com organização Azure DevOps nem com cartão de crédito.

## 6. Hierarquia de recursos

```text
Tenant Microsoft Entra ID
└── Management groups (quando utilizados)
    └── Subscription
        └── Resource group
            ├── Serviço de hospedagem
            ├── Banco de dados
            └── Outros recursos
```

O desenho é uma visão administrativa simplificada. Management groups organizam assinaturas; não são pastas de arquivos. Cada resource group pertence a uma assinatura.

## 7. Resource Groups

Um grupo de recursos reúne recursos relacionados para gerenciamento de ciclo de vida, acesso e organização. Exemplo didático: rg-cashflow-lab. Recursos de um grupo podem estar em regiões diferentes. A localização do grupo se refere aos seus metadados, não obriga todos os recursos a compartilhar a região.

Excluir um grupo pode excluir todos os recursos contidos nele. Verifique dependências, backups, locks e recursos compartilhados antes da exclusão.

## 8. Azure Resource Manager

ARM é a camada de gerenciamento dos recursos Azure. O portal, CLI e ferramentas de infraestrutura como código interagem com APIs de gerenciamento. Criar um recurso pelo portal é uma forma de provisionamento; não é a única. Bicep e Terraform permitem descrever infraestrutura de maneira reproduzível, assunto complementar não implementado nesta aula.

## 9. Região, disponibilidade e SKU

Região é uma área geográfica de infraestrutura Azure. Zonas de disponibilidade são agrupamentos fisicamente separados dentro de regiões compatíveis. SKU identifica uma modalidade de produto ou capacidade; tier indica uma categoria de serviço, conforme o produto.

Escolher país no cadastro não equivale a escolher região de hospedagem. Considere latência, residência de dados, disponibilidade de serviços e preços.

## 10. Right-sizing

O professor recomenda escolher configurações básicas para estudo. Right-sizing é dimensionar recursos conforme demanda, requisitos e medições. Uma API pequena não exige automaticamente 32 GB de RAM, mas a configuração mínima também não é universalmente suficiente. Observe CPU, memória, conexões, armazenamento, latência e requisitos do serviço.

## 11. Oferta gratuita: três conceitos distintos

| Benefício | Significado |
|---|---|
| Crédito promocional | Saldo temporário para consumo elegível |
| Serviços gratuitos por 12 meses | Franquias específicas para clientes elegíveis |
| Serviços sempre gratuitos | Franquias recorrentes sujeitas a limites e condições |

O professor mostra US$ 200 e mais de 55 serviços sempre gratuitos. Esses números descrevem a oferta exibida na gravação, não uma garantia comercial permanente. Gratuito não significa uso ilimitado.

## 12. Correção importante: validade do crédito

O professor afirma que os US$ 200 duram um ano. Na oferta padrão tradicional da conta gratuita Azure, o crédito de US$ 200 é válido por 30 dias, enquanto determinados serviços possuem franquias gratuitas por 12 meses. São benefícios independentes. Consulte as condições atuais e a elegibilidade no momento do cadastro: https://azure.microsoft.com/free/.

Não confunda esse crédito com os 1.800 minutos de Azure Pipelines da Aula 222.

## 13. Fim do crédito e conversão para cobrança

Na oferta gratuita padrão, ao terminar o crédito ou seu prazo, é necessário optar pela atualização para uma assinatura paga para continuar utilizando serviços conforme as condições aplicáveis. Sem essa atualização, serviços podem ser desabilitados. Após a conversão, consumos fora das franquias podem gerar cobranças. Outras modalidades de assinatura podem ter regras diferentes.

## 14. Cadastro demonstrado

1. Acessar https://azure.microsoft.com/free/.
2. Selecionar a opção de começar gratuitamente.
3. Autenticar-se com uma conta Microsoft.
4. Preencher país, nome, endereço e telefone reais.
5. Ler e aceitar os termos aplicáveis.
6. Validar telefone por SMS quando solicitado.
7. Informar meio de pagamento elegível quando exigido.
8. Completar verificações de identidade e recuperação.
9. Acessar https://portal.azure.com/.

A interface, documentos exigidos e opções de pagamento podem variar. O professor escolhe Portugal; isso não é requisito do curso. Use o país correspondente à sua situação de faturamento.

## 15. Sessão autenticada

O professor reutiliza a conta do Azure DevOps porque o navegador já possui sessão autenticada. Tecnicamente, cookies e tokens de sessão permitem SSO quando aplicável; não é simplesmente o cache de arquivos do navegador. A reutilização da identidade não concede automaticamente permissões entre serviços.

## 16. Cartão e verificação

O professor relata uma autorização de US$ 1 e estorno em um ou dois dias. Uma autorização temporária pode ocorrer para validar o cartão, mas valor, moeda e prazo dependem do emissor e do processo vigente. Não é possível garantir esse prazo. Nunca compartilhe número do cartão, CVV, senha ou código SMS em repositórios ou chats.

## 17. Segurança da conta

Use MFA, métodos de recuperação protegidos e menor privilégio. Em ambiente corporativo, prefira identidades administradas e RBAC. Não use a conta pessoal de administrador como credencial permanente do pipeline. Service connections podem utilizar identidades de workload com permissões delimitadas, conforme suporte da integração.

## 18. Azure RBAC

RBAC controla ações autorizadas sobre recursos em determinado escopo. Uma atribuição combina identidade, função e escopo. Reader permite leitura de gerenciamento; Contributor permite administrar recursos, com restrições; Owner também pode administrar atribuições de acesso. Permissões de gerenciamento não equivalem automaticamente a permissões sobre dados do banco.

## 19. Como custos são gerados

O custo pode depender de tempo provisionado, SKU, armazenamento, operações, tráfego de saída, backups, logs e licenças. Cada serviço possui medidores próprios. Uma API sem requisições ainda pode gerar custo se a capacidade estiver provisionada. Um banco pode cobrar computação e armazenamento separadamente.

## 20. Simulação de custos

Exemplo fictício, não cotação Azure:

| Item | Cálculo | Total |
|---|---|---:|
| Hospedagem | US$ 0,04 × 720 h | US$ 28,80 |
| Banco | US$ 0,03 × 720 h | US$ 21,60 |
| Armazenamento | Valor hipotético | US$ 5,00 |
| Total | | US$ 55,40 |

Saldo teórico de um crédito de US$ 200: US$ 144,60, se todos os consumos forem elegíveis e ocorrerem dentro da validade. Um mês de 30 dias possui 720 horas. O exemplo não inclui impostos, câmbio ou outros medidores.

## 21. Calculadora e Cost Management

Antes de provisionar, consulte https://azure.microsoft.com/pricing/calculator/. Selecione região, SKU e quantidade. Depois, use Cost Management para analisar custos por serviço, assinatura, grupo e tags. Estimativa não é fatura; dados de consumo podem ter atraso.

## 22. Budgets e alertas

Configure orçamento e alertas de consumo. Exemplo didático: alertas em 50%, 80% e 100% de um orçamento. Budgets normalmente notificam e não interrompem automaticamente recursos. Spending limit é outro mecanismo, disponível apenas em modalidades elegíveis. Não presuma que um alerta impede cobranças.

## 23. Parar versus excluir

| Ação | Consequência possível |
|---|---|
| Parar aplicação | Plano de hospedagem pode continuar cobrando |
| Parar VM dentro do SO | Capacidade pode continuar alocada |
| Desalocar VM | Computação pode deixar de cobrar, discos podem continuar |
| Excluir recurso | Encerra seu consumo futuro conforme regras, mas dependências podem permanecer |

O professor recomenda excluir recursos após estudar. É adequado para laboratórios descartáveis, não para dados de produção sem backup e autorização.

## 24. Checklist de limpeza

- Identificar todos os recursos criados para o laboratório.
- Exportar dados ou configurações necessários.
- Verificar se existem recursos compartilhados.
- Excluir recursos descartáveis ou grupo dedicado, após conferir o escopo.
- Conferir discos, IPs, backups, registries e workspaces remanescentes.
- Revisar Cost Management após o processamento dos dados.

Tags como project=CashFlow e environment=lab ajudam a identificar recursos, mas não impõem limites de custo.

## 25. Relação com o Dockerfile

O Dockerfile define como construir a imagem. Azure Pipelines automatiza build e testes. O registry armazena imagens. A hospedagem Azure executa a aplicação. O banco fornece persistência. Configurações e segredos devem ser injetados de forma protegida, não incorporados à imagem.

## 26. Exercícios comentados

1. Criar organização DevOps cria assinatura Azure? **Não.**
2. O mesmo login pode acessar os dois portais? **Sim**, conforme permissões.
3. Crédito promocional e franquia de 12 meses são iguais? **Não.**
4. US$ 200 duram necessariamente um ano? **Não**, a oferta padrão tradicional prevê 30 dias.
5. Budget impede automaticamente cobranças? **Não**, normalmente gera alertas.
6. Uma API ociosa pode custar dinheiro? **Sim**, conforme a modalidade provisionada.
7. Excluir uma VM elimina todos os custos associados? **Não necessariamente**, discos e outros recursos podem permanecer.
8. É obrigatório usar VM para hospedar API? **Não**, existem serviços gerenciados.
9. País de cadastro determina região de todos os recursos? **Não.**
10. O professor já criou o banco de produção nesta aula? **Não**, apenas concluiu o cadastro.

## 27. Síntese e referências

Azure hospeda recursos; Azure DevOps gerencia o ciclo de desenvolvimento. Identidade, assinatura, grupo e recurso são níveis distintos. Créditos, franquias e orçamento não são equivalentes. Dimensione, monitore e limpe recursos de laboratório.

- [Conta gratuita Azure](https://azure.microsoft.com/free/)
- [FAQ da conta gratuita](https://azure.microsoft.com/free/free-account-faq/)
- [Calculadora de preços](https://azure.microsoft.com/pricing/calculator/)
- [Azure Resource Manager](https://learn.microsoft.com/azure/azure-resource-manager/management/overview)
- [Azure RBAC](https://learn.microsoft.com/azure/role-based-access-control/overview)
- [Budgets](https://learn.microsoft.com/azure/cost-management-billing/costs/tutorial-acm-create-budgets)

Referências para consulta, sem validação comercial ao vivo. Nenhuma conta, assinatura ou recurso Azure foi criado nesta elaboração. Os valores da simulação são fictícios e não representam preços atuais.
