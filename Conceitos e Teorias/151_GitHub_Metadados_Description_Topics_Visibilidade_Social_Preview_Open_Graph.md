# Aula 151 — GitHub: descrição, Topics, visibilidade e Social Preview

> **Objetivo:** aprender a configurar a apresentação de repositórios, facilitar sua descoberta e personalizar a prévia exibida ao compartilhar um link. Os conceitos são aplicáveis a qualquer projeto de software.
>
> **Pré-requisito:** [Aula 150 — Badges e Shields.io](150_Markdown_Badges_ShieldsIO_Built_With_URL_Parametros_Estaticas_Dinamicas.md).
>
> **Fonte:** transcrição de 5min22s fornecida pelo aluno. O professor considera concluído o README, configura a descrição e os tópicos do CashFlow, altera a visibilidade para pública, envia uma imagem de Social Preview e demonstra o compartilhamento pelo Telegram.
>
> **Fidelidade:** a transcrição registra "Udemy" no começo, mas o contexto indica README. A descrição exata e a imagem preparada pelo professor não foram fornecidas. As dimensões, os limites de Topics, os cuidados de segurança e a explicação sobre Open Graph são complementos técnicos, não ensinamentos literalmente narrados. A documentação oficial do GitHub foi consultada em 02/12/2026 para conferir limites e recomendações.

## 1. Encerramento da construção do README

As aulas 145–150 ensinaram a criar um README com descrição do projeto, características, instruções iniciais, imagens, links reutilizáveis e badges.

Nesta aula, o professor considera esse documento pronto dentro do escopo apresentado e incentiva o aluno a personalizá-lo, acrescentando outras seções ou informações de contato, como e-mail e LinkedIn.

O foco passa a ser a apresentação do repositório na plataforma, e não a sintaxe Markdown.

| Elemento | Finalidade |
|---|---|
| README.md | Documentação versionada do projeto |
| Description | Apresentação curta na interface do GitHub |
| Website | Endereço associado ao projeto |
| Topics | Classificação por assuntos |
| Social Preview | Imagem de apresentação no compartilhamento |

Os últimos quatro elementos são configurações do repositório. Não são automaticamente equivalentes a alterações no README e não exigem necessariamente um commit de código.

## 2. Metadados do repositório

Metadados são informações que descrevem outros dados ou recursos.

No contexto do GitHub, o repositório contém código, histórico e documentação; seus metadados ajudam a identificar e apresentar esse conteúdo.

O professor abre a engrenagem na seção About, à direita da página principal do repositório.

Essa área permite configurar descrição, website e tópicos. Os nomes e posições dos controles podem variar conforme idioma e versão da interface.

### Description: descrição resumida

O professor cola uma descrição que havia preparado e recomenda utilizar até 200 caracteres, para que o texto fique conciso na listagem de repositórios.

Esse número é uma recomendação editorial da aula, não um limite técnico confirmado do campo. A interface e o dispositivo podem truncar descrições de tamanhos diferentes.

Exemplo didático, não reprodução literal do texto:

```text
API de controle de despesas em .NET, com MySQL, conceitos de DDD e geração de relatórios PDF e Excel.
```

Uma descrição eficaz informa o que o software faz e, quando relevante, menciona suas tecnologias centrais.

Evitar descrições genéricas, promessas não comprovadas, listas enormes de bibliotecas e informações confidenciais.

### Website: endereço associado

O professor explica que é possível cadastrar o endereço de um website relacionado ao projeto.

Por exemplo, pode-se associar:

- Página de documentação.
- Demonstração hospedada.
- Site institucional.
- Aplicação disponibilizada para utilização.

A gravação não confirma que o professor tenha preenchido esse campo.

**Complemento:** cadastrar um website não realiza deploy, não cria um domínio e não torna uma API acessível. O endereço precisa apontar para um recurso efetivamente disponível.

## 3. Topics: classificação por assuntos

O professor acrescenta tópicos relacionados às tecnologias e conceitos utilizados, mencionando .NET, MySQL, Swagger, DDD e Entity Framework.

Topics são rótulos utilizados para classificar repositórios e facilitar a descoberta de projetos relacionados.

Exemplo de conjunto coerente:

```text
dotnet
mysql
swagger
ddd
entity-framework
```

Os identificadores acima são ilustrativos. A transcrição não permite confirmar a grafia exata de cada tópico selecionado na interface.

Tópicos não são dependências instaladas no projeto. Adicionar mysql não instala um banco de dados; adicionar ddd não transforma a arquitetura em Domain-Driven Design.

### Topics versus outros recursos do GitHub

| Recurso | Responsabilidade |
|---|---|
| Topics | Classificar repositórios por assuntos |
| Labels | Classificar elementos como issues e pull requests |
| Git tags | Identificar referências no histórico Git, frequentemente associadas a versões |
| Badges | Exibir informações compactas por imagens |
| Linguagens detectadas | Apresentar estatísticas sobre linguagens encontradas no código |

O professor utiliza "tags" informalmente para se referir aos Topics. Não confundir esses dois mecanismos.

### Correção técnica verificada

O professor afirma que seria possível adicionar quantas tags se desejasse. A documentação oficial do GitHub estabelece um limite de **20 tópicos por repositório**, com até **50 caracteres por tópico**.

Os tópicos utilizam letras minúsculas, números e hífens, conforme as regras da plataforma. A escolha deve ser precisa, não orientada apenas pela quantidade.

Fonte: [Classifying your repository with topics — GitHub Docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/classifying-your-repository-with-topics).

## 4. Salvar as informações de apresentação

O fluxo demonstrado é:

1. Abrir o repositório.
2. Selecionar a engrenagem de About.
3. Preencher a descrição e os tópicos pertinentes.
4. Opcionalmente preencher Website.
5. Selecionar Save changes.
6. Conferir as informações exibidas na página.

Na gravação, a descrição e os tópicos passam a aparecer na interface do GitHub.

Essa operação altera metadados hospedados pela plataforma, não o código-fonte do projeto. É diferente do fluxo Commit and Push utilizado para editar README.md.

## 5. Alterar a visibilidade de Private para Public

Na aula 144, o repositório foi criado como privado. Nesta aula, o professor deseja compartilhá-lo com outras pessoas e altera sua visibilidade.

Procedimento narrado:

1. Abrir Settings do repositório.
2. Navegar até a opção de alteração de visibilidade, normalmente localizada em General / Danger Zone.
3. Selecionar Change visibility e escolher Public.
4. Ler e confirmar os avisos.
5. Autenticar-se novamente, caso solicitado.
6. Verificar que a visibilidade passou a ser pública.

O professor confirma a operação mediante a autenticação solicitada e observa a indicação de repositório público.

### O que muda?

| Private | Public |
|---|---|
| Acesso restrito às permissões concedidas | Conteúdo público disponível para consulta por terceiros |
| Colaboradores precisam de acesso autorizado | Pessoas podem visualizar e clonar o código público |
| Indicado quando a publicação não foi autorizada ou revisada | Adequado quando há intenção legítima de compartilhar o projeto |

Tornar um repositório público não concede automaticamente permissão de escrita a qualquer visitante.

A alteração depende de permissões administrativas e das políticas da organização, quando aplicáveis.

### Complemento de segurança: antes de publicar

Revisar o conteúdo e o histórico, não somente a versão atual dos arquivos.

- Verificar credenciais, tokens, chaves de API e connection strings.
- Conferir se existem dados pessoais ou arquivos de bancos locais.
- Examinar a autorização para distribuir código, imagens e materiais de terceiros.
- Definir uma licença apropriada quando houver intenção de permitir reutilização.
- Revisar branches, tags, histórico e outras informações que possam ficar expostas.

Um repositório público não é automaticamente um projeto open source: a disponibilidade para leitura não equivale à concessão de todas as permissões de uso e redistribuição.

Se uma credencial foi exposta, revogá-la ou rotacioná-la. Apagar o arquivo em um novo commit não elimina necessariamente os dados anteriores.

Voltar a visibilidade para privada não recupera cópias já obtidas por terceiros. A mudança também pode afetar forks e recursos da plataforma.

O professor não demonstra essa auditoria de segurança; ela é uma orientação complementar essencial.

Fonte: [Setting repository visibility — GitHub Docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/managing-repository-settings/setting-repository-visibility).

## 6. Social Preview: imagem para compartilhamento

O professor explica que, após tornar seu repositório público, passa a ter acesso à opção Social Preview no contexto demonstrado.

Social Preview permite personalizar a imagem associada ao link do repositório quando ele é compartilhado em plataformas que exibem prévias.

Fluxo demonstrado:

1. Abrir Settings.
2. Localizar Social Preview.
3. Selecionar Edit e Upload Image.
4. Escolher a imagem preparada.
5. Conferir a imagem configurada.

A imagem original não acompanha a transcrição, portanto sua composição visual não pode ser descrita nem reproduzida fielmente.

### Social Preview versus Hero Image

| Hero Image (aula 149) | Social Preview |
|---|---|
| Referenciada dentro do README | Configurada nos metadados do repositório |
| Aparece no conteúdo renderizado do documento | Pode aparecer em prévias externas de links |
| Normalmente versionada com os arquivos do projeto | Configuração gerenciada pelo GitHub |
| Depende da sintaxe Markdown de imagem | Não exige inserir Markdown no README |

É possível utilizar a mesma identidade visual, mas as duas imagens possuem funções distintas.

### Dimensões recomendadas — verificação oficial

O professor menciona que a interface informa as dimensões, mas não lê os valores.

A documentação oficial do GitHub recomenda uma imagem de pelo menos **640 × 320 pixels**, preferencialmente **1280 × 640 pixels**, mantendo a proporção 2:1. Os formatos indicados são PNG, JPG ou GIF, com tamanho inferior a 1 MB.

Esses valores são informações complementares verificadas na documentação, não números atribuídos à narração.

Para uma boa apresentação, manter textos essenciais legíveis, evitar poluição visual e considerar que algumas plataformas podem recortar ou redimensionar a imagem.

Fonte: [Customizing your repository's social media preview — GitHub Docs](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/customizing-your-repositorys-social-media-preview).

## 7. Como funcionam as prévias de links?

**Complemento técnico:** a aula demonstra o resultado visual, mas não explica o protocolo de metadados utilizado para produzir a prévia.

Open Graph é um protocolo que permite descrever uma página web com metadados, facilitando sua apresentação em serviços externos.

Uma página HTML pode declarar informações como:

```html
<meta property="og:title" content="Meu Projeto">
<meta property="og:description" content="Descrição do software.">
<meta property="og:image" content="https://example.com/social-preview.png">
<meta property="og:url" content="https://example.com/projeto">
```

O HTML é um exemplo genérico para estudar o mecanismo. Não é o HTML inspecionado no repositório do professor, e example.com é um domínio ilustrativo.

| Propriedade | Função |
|---|---|
| og:title | Título associado à página |
| og:description | Descrição |
| og:image | URL da imagem de apresentação |
| og:url | URL canônica associada ao conteúdo |

Fluxo conceitual:

```text
Pessoa compartilha uma URL
          |
          v
Plataforma de mensagens ou rede social
          |
          v
Obtém informações da página, quando permitido
          |
          v
Interpreta metadados disponíveis
          |
          v
Gera uma prévia com título, descrição e imagem
```

O GitHub gerencia os metadados das páginas de repositório. Configurar Social Preview não exige editar diretamente as tags HTML da plataforma.

Cada serviço pode interpretar, armazenar em cache, cortar ou omitir informações. A disponibilidade da prévia depende de acesso à página e à imagem, das configurações do serviço e das políticas de compartilhamento.

A afirmação de que funcionará em qualquer rede social deve ser entendida como possibilidade, não garantia universal. Nem todo aplicativo exibe prévias e nem todos utilizam exatamente os mesmos metadados.

Esse conceito é relevante também em aplicações web próprias, sites institucionais e produtos que precisam apresentar páginas compartilháveis.

## 8. Verificação em aba anônima e Telegram

O professor abre a listagem de seus repositórios públicos em uma aba anônima e atualiza a página.

Observa o CashFlow acompanhado da descrição e dos tópicos configurados. Em seguida, abre o repositório e confere que o README apresenta informações mais detalhadas.

A aba anônima ajuda a simular a experiência de um visitante sem a sessão autenticada do autor, mas não constitui uma auditoria completa de permissões ou segurança.

Depois, copia o endereço do repositório e compartilha o link pelo Telegram.

A plataforma exibe a imagem configurada e a descrição do projeto. Esse é o teste concreto de Social Preview realizado na gravação.

| Verificação | Resultado observado |
|---|---|
| Descrição e Topics | Exibidos na listagem |
| Visibilidade pública | Confirmada |
| Imagem de Social Preview | Configurada |
| Telegram | Prévia com imagem e descrição |
| WhatsApp e outras plataformas | Possibilidades mencionadas, não testadas |
| Auditoria de segurança | Não demonstrada |

## 9. Aplicação em portfólios e documentação profissional

A apresentação de um repositório deve facilitar a compreensão sem mascarar o estado técnico do software.

Um visitante pode passar por várias etapas:

```text
Listagem de projetos
    -> descrição e Topics
    -> página do repositório
    -> README e demonstrações
    -> código, histórico, testes e documentação
```

Quando o link é compartilhado externamente, Social Preview fornece uma primeira impressão antes mesmo de o leitor acessar a página.

Um bom projeto combina comunicação clara, documentação reproduzível, código consistente e informações verificáveis. Uma apresentação visual não garante empregabilidade, qualidade de código ou completude funcional.

A recomendação de adicionar contatos é opcional. Utilize apenas informações profissionais que deseja divulgar publicamente.

## 10. Revisão do conjunto de aulas de documentação

| Aula | Conteúdo |
|---|---|
| 144 | Git, commits, remotos e publicação |
| 145 | README e Markdown |
| 146 | Títulos, ênfase e editor web |
| 147 | Bullet points e Features |
| 148 | Getting Started, links e código |
| 149 | Imagens, referências e comentários |
| 150 | Badges e Built With |
| 151 | Metadados, visibilidade e Social Preview |

As habilidades aprendidas não dependem do CashFlow: podem ser utilizadas em bibliotecas, APIs, aplicativos, projetos de estudo e produtos profissionais.

## 11. Exercícios de fixação

1. Escreva uma descrição curta para um projeto real ou fictício, explicando seu propósito em até 200 caracteres como exercício editorial.
2. Escolha cinco tópicos coerentes com as tecnologias e características reais do projeto.
3. Explique a diferença entre Git tags, Topics e badges.
4. Prepare uma lista de verificações antes de tornar um repositório privado público.
5. Compare a finalidade de uma Hero Image com a de uma Social Preview.
6. Escreva metadados Open Graph ilustrativos para uma página web própria.
7. Em um repositório de estudo autorizado para publicação, confira a apresentação como visitante e teste o compartilhamento do link.

**Perguntas de revisão:** 200 caracteres é um limite confirmado do GitHub? Quantos Topics são permitidos? Tornar um repositório público autoriza automaticamente modificações por terceiros? O que distingue README de metadados? Por que revisar o histórico? O que é Open Graph? Todas as redes sociais exibem a mesma prévia?

**Respostas centrais:** 200 é recomendação do professor; Topics têm limite oficial de 20 e 50 caracteres cada; leitura pública não concede escrita; README é arquivo versionado e metadados são configurações do repositório; versões anteriores podem conter segredos; Open Graph fornece metadados de páginas; a exibição depende da plataforma.

## 12. Mapa mental e referências

```text
Apresentação de repositório
    ├── README: documentação detalhada
    ├── About
    │   ├── Description
    │   ├── Website (opcional)
    │   └── Topics
    ├── Settings
    │   ├── Revisar segurança e licença
    │   ├── Visibilidade
    │   └── Social Preview
    └── Compartilhamento
        ├── Metadados da página
        ├── Imagem e descrição
        └── Verificação por visitante
```

Referências oficiais consultadas:

- Topics: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/classifying-your-repository-with-topics
- Visibilidade: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/managing-repository-settings/setting-repository-visibility
- Social Preview: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/customizing-your-repositorys-social-media-preview

Referência complementar para aprofundar o protocolo: https://ogp.me/

**Conclusão:** a aula encerra a etapa de apresentação do projeto no GitHub. Descrição, tópicos e Social Preview ajudam a comunicar o propósito do software, enquanto a visibilidade determina quem pode consultá-lo. O conhecimento transferível envolve metadados, organização de documentação, compartilhamento de links e publicação responsável de código-fonte.
