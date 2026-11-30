# Aula 144 — Git e GitHub: controle de versão, repositórios, staging, commits, branches e publicação

> **Objetivo de aprendizagem:** compreender o fluxo fundamental de controle de versão distribuído e publicar um projeto local no GitHub, independentemente da linguagem ou do projeto utilizado. O CashFlow é o exemplo prático da aula, não o limite de aplicação dos conceitos.
>
> **Fonte:** transcrição de 11min57s, lida integralmente. O professor cria um repositório remoto privado vazio, inicializa uma cópia local do CashFlow, gera o .gitignore, prepara os arquivos, configura a identidade de commits, renomeia a branch e publica o código mediante autenticação no navegador. Confirma que bin e obj não aparecem no GitHub.
>
> **Fidelidade:** os comandos de adição do remoto e push são reconstruídos a partir do fluxo padrão exibido pelo GitHub, pois a narração não lê seus argumentos integralmente. O aviso de diretório não confiável é compatível com safe.directory, mas o texto exato não aparece na transcrição. Os endereços, usuários e e-mails dos exemplos são fictícios. Os esclarecimentos técnicos e exercícios adicionais não são apresentados como demonstrações realizadas pelo professor.

## 1. Por que utilizar controle de versão?

Ao desenvolver software, o código sofre alterações continuamente. Sem controle de versão, uma estratégia comum seria duplicar pastas como projeto-v1, projeto-v2 e projeto-final.

Essa abordagem dificulta responder perguntas fundamentais: o que mudou, quando mudou, quem alterou e por que uma mudança foi feita?

Um sistema de controle de versão registra estados do projeto e permite consultar seu histórico, comparar alterações e organizar trabalhos simultâneos.

Git é um sistema de controle de versão distribuído: o repositório local contém seu histórico e pode registrar commits sem conexão com um servidor remoto.

GitHub é uma plataforma de hospedagem de repositórios Git, colaboração e outros serviços de desenvolvimento. Não é necessário utilizar GitHub para utilizar Git. Também é possível hospedar repositórios em outras plataformas ou trabalhar somente localmente.

| Conceito | Responsabilidade |
|---|---|
| Git | Controle de versão |
| GitHub | Hospedagem e colaboração em repositórios |
| Repositório local | Histórico e metadados Git na máquina |
| Repositório remoto | Repositório acessível por outro endereço |
| Commit | Registro de um estado versionado e seus metadados |
| Branch | Referência móvel para uma linha de desenvolvimento |

A publicação de código no GitHub não equivale a publicar a API em produção. Hospedar o código-fonte e implantar uma aplicação em um ambiente de execução são atividades diferentes.

## 2. Modelo mental do Git

Para compreender os comandos da aula, é importante distinguir as regiões em que o Git trabalha.

```text
Working directory       Staging area       Repositório local      Remoto
Arquivos editados       Próximo estado     Histórico de commits   GitHub
      |                       |                    |                 |
      +------ git add ------->+---- git commit --->+--- git push --->+
```

- Working directory (árvore de trabalho): arquivos disponíveis para edição.
- Staging area (index): representa o conteúdo preparado para o próximo commit.
- Repositório local: armazena objetos, referências e histórico.
- Remoto: outro repositório com o qual se pode sincronizar alterações.

Git registra snapshots do conteúdo versionado. A implementação pode reaproveitar objetos e armazenar dados eficientemente; isso não significa que cada commit seja uma duplicação física completa da pasta.

Git add não envia arquivos à internet. Git commit não publica automaticamente o código. Git push transfere os objetos necessários e solicita a atualização das referências remotas.

### Estado dos arquivos

Um arquivo pode estar não rastreado (untracked), rastreado sem alterações, modificado ou preparado (staged). Um mesmo arquivo pode ter alterações preparadas e outras ainda não preparadas.

Exemplo: editar arquivo A, executar git add A e editá-lo novamente. O commit incluirá a versão preparada no index, não necessariamente a última edição na árvore de trabalho.

## 3. Criar o repositório remoto no GitHub

O professor utiliza uma conta temporária para demonstrar a criação de um repositório vazio chamado cashflow.

Procedimento da gravação:

1. Acessar a conta do GitHub.
2. Iniciar a criação de um novo repositório.
3. Informar o nome cashflow.
4. Selecionar a visibilidade privada.
5. Criar o repositório e abrir as instruções apresentadas.

O nome precisa estar disponível no namespace da conta ou organização que será proprietária do repositório. Pessoas diferentes podem possuir repositórios com o mesmo nome.

O ícone de cadeado representa a visibilidade privada.

### Público versus privado

| Visibilidade | Acesso ao código |
|---|---|
| Public | Qualquer pessoa pode consultar o conteúdo público |
| Private | Proprietários, colaboradores e outras pessoas ou integrações autorizadas, conforme permissões |

O professor recomenda começar com Private e mudar para Public posteriormente, se necessário.

**Precisão técnica:** a visibilidade privada não é um requisito para configurar Git, remotos ou autenticação, nem impede por si só bugs de configuração. É uma escolha prudente quando o conteúdo ainda não foi revisado. Um repositório privado pode ser compartilhado com colaboradores autorizados; um público pode ser descoberto sem que a pessoa receba o link diretamente.

Mudar de público para privado não recolhe cópias feitas anteriormente. Antes de tornar público, revisar licenças, dados pessoais, credenciais e histórico.

### Repositório vazio

Como já existem arquivos localmente, o professor cria um remoto sem commit inicial. Isso evita ter dois históricos independentes, por exemplo, um README criado no GitHub e um primeiro commit criado localmente.

Se o remoto já contiver commits, será necessário integrar seu histórico ou escolher outra estratégia adequada. Não utilizar push forçado apenas para contornar essa situação.

## 4. Abrir o terminal e verificar os pré-requisitos

No Windows, o professor abre a pasta raiz do projeto no Explorador de Arquivos, digita cmd na barra de endereço e pressiona Enter.

O terminal já é aberto no diretório correspondente.

```bat
dir
cls
```

dir lista arquivos e pastas; cls limpa a tela. São comandos do Prompt de Comando, não comandos do Git. Em outros shells, os equivalentes podem ser ls e clear.

A pasta de demonstração é uma cópia chamada cashflow2. O nome da pasta local não precisa ser igual ao nome do repositório remoto.

Como complemento, confirme os pré-requisitos antes de iniciar:

```bash
git --version
dotnet --version
```

Git deve estar instalado e acessível pelo PATH. O SDK .NET é necessário para o comando dotnet new utilizado posteriormente.

Se git não for reconhecido, instale o Git para o sistema operacional, usando https://git-scm.com/downloads. Depois, abra um novo terminal para carregar o ambiente atualizado. A gravação menciona instaladores Windows de 32 e 64 bits disponíveis no contexto da aula; escolha uma distribuição compatível com seu ambiente.

## 5. git init: inicialização local

Na raiz do projeto:

```bash
git init
```

O comando inicializa a estrutura do repositório Git, normalmente criando o diretório oculto .git.

```text
meu-projeto/
├── .git/
├── src/
├── tests/
└── MeuProjeto.sln
```

.git contém informações internas como objetos, referências, configuração e, quando criado, o index. Não é necessário editar esses arquivos manualmente.

A inicialização não cria um commit, não cria um repositório no GitHub e não envia arquivos.

O professor já possui os arquivos de código, mas cria o repositório Git naquele momento. É importante distinguir um projeto existente de um projeto que já possui histórico versionado.

**Complemento:** git init -b main permite escolher o nome inicial da branch em versões compatíveis do Git. O professor utiliza git init e renomeia a branch depois.

## 6. O que não deve ser versionado: .gitignore

Em uma solução .NET, bin contém saídas de build, enquanto obj contém arquivos intermediários, metadados e outros artefatos utilizados pela compilação.

O professor abre essas pastas na Application e na API e demonstra que contêm muitos arquivos desnecessários para a publicação do código-fonte.

**Precisão:** esses arquivos são gerados durante restore, build e outras etapas do SDK, não simplesmente pela execução em tempo de execução da API. Pressionar F5 pode disparar uma compilação antes de iniciar o processo.

Normalmente, deve-se versionar os arquivos necessários para reconstruir a solução: código-fonte, projetos .csproj, solução, recursos, configurações não sensíveis e dependências declaradas.

Não é necessário versionar cópias de DLLs e arquivos intermediários que possam ser recriados.

### Gerar o template .NET

```bash
dotnet new gitignore
```

Esse comando do SDK .NET cria um arquivo chamado .gitignore com padrões adequados ao ecossistema .NET e ferramentas de desenvolvimento.

O professor abre o arquivo em um editor de texto e mostra que ele contém regras de exclusão.

Exemplo didático de regras, não uma reprodução integral do template:

```gitignore
# Saídas de compilação
[Bb]in/
[Oo]bj/

# Estado local do IDE
.vs/

# Arquivos locais específicos
*.user
.env
```

Uma barra ao final de um padrão indica diretórios; um asterisco permite correspondência de caracteres conforme as regras do Git. Uma linha iniciada por # é comentário. Os padrões são relativos ao contexto do arquivo .gitignore.

O próprio .gitignore deve normalmente ser versionado para compartilhar as regras com a equipe.

### Limitações importantes

.gitignore atua principalmente sobre arquivos não rastreados. Não faz o Git esquecer automaticamente um arquivo que já foi incluído no histórico.

Se um arquivo gerado foi rastreado indevidamente, uma estratégia possível é git rm --cached, que o retira do index sem apagar a cópia local. Revise a alteração antes de commitar.

```bash
git rm -r --cached caminho/do/diretorio
```

Esse é um exemplo adicional para um diretório conhecido, não um comando executado pelo professor.

Também não é um mecanismo de segurança. Se um segredo já foi enviado, removê-lo do próximo commit não o elimina do histórico anterior.

Em projetos .NET, revisar appsettings, connection strings, tokens, senhas, bancos locais e dados pessoais. Utilizar configuração externa, Secret Manager durante desenvolvimento ou um gerenciador de segredos apropriado. Caso uma credencial tenha sido exposta, revogá-la ou rotacioná-la, além de tratar o histórico quando necessário.

## 7. git add: preparar as alterações

O professor utiliza:

```bash
git add .
```

O ponto representa o diretório atual. Executado na raiz do projeto, prepara as alterações elegíveis sob essa raiz, incluindo novas inclusões, modificações e remoções. Arquivos não rastreados ignorados pelo .gitignore normalmente não são adicionados.

O comando não cria um commit.

### Conferir o que será registrado

Complementos de uso geral:

```bash
git status
git diff
git diff --staged
```

git status mostra o estado da árvore de trabalho e do index. git diff, sem argumentos, mostra alterações rastreadas ainda não preparadas; git diff --staged mostra o que foi preparado em relação ao commit atual, inclusive antes do primeiro commit.

É uma boa prática conferir o index antes de gravar o histórico. Para mudanças independentes, pode-se preparar arquivos específicos com git add caminho/do/arquivo.

### Aviso de diretório não confiável

No primeiro git add, o professor encontra um aviso e executa a configuração sugerida para confiar naquela localização. A narração não fornece o comando literal.

Uma situação compatível é o erro de propriedade suspeita do repositório (dubious ownership). Em um diretório que você verificou ser legítimo e confiável, uma exceção específica pode ser configurada:

```bash
git config --global --add safe.directory "C:/Workspace/meu-projeto"
```

Esse comando é uma reconstrução explicativa, não uma transcrição do terminal.

Antes de aplicá-lo, verificar a propriedade do diretório e a razão do aviso. Preferir corrigir permissões ou propriedade quando apropriado. Não desabilitar essa proteção globalmente com um curinga.

## 8. Identidade de autoria e primeiro commit

A aula executa:

```bash
git commit -m "first commit"
```

O argumento -m fornece a mensagem do commit diretamente no terminal.

O primeiro commit falha porque o Git não consegue determinar a identidade do autor. O professor configura nome e e-mail.

```bash
git config --global user.name "Seu Nome"
git config --global user.email "seu-email@example.com"
```

O e-mail e nome são ilustrativos. Utilize seus dados apropriados; o GitHub também oferece endereço noreply para usuários que desejam preservar a privacidade do endereço pessoal nos commits.

### Escopo da configuração

| Opção | Escopo |
|---|---|
| --global | Configuração do usuário do sistema operacional |
| --local | Configuração daquele repositório |

Exemplo para projetos de organizações diferentes:

```bash
git config --local user.email "dev@example.com"
```

Para conferir:

```bash
git config --get user.name
git config --get user.email
```

A configuração de autoria não autentica a conta do GitHub e não comprova, por si só, a identidade de uma pessoa.

São aspectos distintos:

- Autoria: metadados registrados no commit.
- Autenticação: comprovação de acesso à conta ou serviço remoto.
- Autorização: permissões para executar a operação.

Após configurar os dados, o professor repete git commit -m "first commit" e obtém sucesso.

Um commit contém a referência ao snapshot preparado, metadados, mensagem e referência ao commit pai, quando existente.

Como complemento, git log --oneline permite consultar o histórico resumido.

## 9. Branches: renomear para main

O professor utiliza o comando sugerido pelo GitHub:

```bash
git branch -M main
```

A transcrição descreve a opção como menos m, sem distinguir a capitalização. -M é a opção padrão normalmente exibida nas instruções de inicialização do GitHub; -m também renomeia quando não há conflito.

**Correção técnica:** o comando não cria uma nova linha de desenvolvimento independente. Renomeia a branch atual para main.

-M equivale à renomeação com força e pode substituir uma referência de destino existente. Em um repositório recém-inicializado, normalmente não existe conflito. Em projetos existentes, verificar as branches antes de utilizar a opção.

main é uma convenção de nome. Git não atribui um significado especial obrigatório a esse nome.

Para consultar a branch atual:

```bash
git branch --show-current
```

Uma branch é uma referência móvel para um commit, e não uma cópia física de todos os arquivos.

## 10. Configurar o remoto origin

O professor utiliza o comando exibido pelo GitHub para associar o repositório local ao remoto. O endereço literal não é narrado integralmente.

Reconstrução do comando padrão:

```bash
git remote add origin https://github.com/SEU-USUARIO/cashflow.git
```

Substitua SEU-USUARIO pelo proprietário do repositório criado.

origin é o nome convencional do remoto. Poderia ser outro nome. A URL identifica a localização remota.

Esse comando apenas registra a configuração local do endereço. Não transmite os commits.

Conferir:

```bash
git remote -v
```

Se origin já existir, não execute remote add repetidamente. Inspecione o endereço configurado e, quando necessário, utilize:

```bash
git remote set-url origin https://github.com/SEU-USUARIO/cashflow.git
```

O professor comenta que já havia feito uma etapa anteriormente; a transcrição não mostra o estado exato da configuração. Esses comandos adicionais ajudam a diagnosticar esse cenário.

## 11. git push e autenticação no navegador

A última etapa publica os commits.

```bash
git push -u origin main
```

O comando é reconstruído a partir das instruções padrão do GitHub e do resultado demonstrado.

| Argumento | Finalidade |
|---|---|
| push | Enviar os objetos necessários e atualizar uma referência remota |
| -u | Configurar upstream para a branch enviada com sucesso |
| origin | Remoto de destino |
| main | Branch a enviar |

O upstream associa a branch local à correspondente remota. Nos usos seguintes, git push ou git pull podem utilizar a configuração existente, conforme as demais opções do Git.

Na gravação, o terminal solicita autorização. O professor escolhe a autenticação pelo navegador, autoriza a operação e retorna ao terminal.

Essa autenticação é independente de user.name e user.email. Em ambientes com Git Credential Manager configurado, o fluxo de autenticação HTTPS pode ser realizado pelo navegador. Dependendo da configuração, podem existir outros métodos, como SSH ou tokens apropriados.

Não inserir senhas ou tokens diretamente no código, em commits ou na URL armazenada no remoto.

Após a autorização, o professor atualiza a página do GitHub e confirma que o código está disponível.

## 12. Guia prático consolidado para qualquer projeto

### Pré-requisitos

Criar um repositório remoto vazio no GitHub e abrir o terminal na raiz do projeto local.

```bash
git init

# Para projetos .NET:
dotnet new gitignore

# Conferir antes de preparar:
git status

git add .
git status
git diff --staged

# Configurar caso ainda não exista identidade:
git config --global user.name "Seu Nome"
git config --global user.email "seu-email@example.com"

git commit -m "first commit"

git branch -M main

git remote add origin https://github.com/SEU-USUARIO/SEU-REPOSITORIO.git

git push -u origin main
```

Os comandos de inspeção são complementos recomendados; o professor não demonstra todos eles. Revise arquivos e credenciais antes de git add e novamente antes do commit.

Se o projeto já possuir um .gitignore, revise-o em vez de sobrescrevê-lo automaticamente. Se já possuir um repositório, commits ou um remoto, não repita cegamente a inicialização e configuração.

### Próximas alterações — complemento

Após editar o projeto, um fluxo comum é:

```bash
git status
git add caminho/do/arquivo
git diff --staged
git commit -m "feat: adiciona funcionalidade"
git push
```

A mensagem deve explicar a intenção da mudança. O prefixo feat é uma convenção possível, não uma exigência de Git.

Git fetch e git pull são operações distintas do push: fetch recupera dados e referências do remoto; pull busca e integra mudanças conforme a configuração. Não foram demonstrados nesta aula.

## 13. Teste realizado e diagnóstico

O professor abre o GitHub, atualiza a página e verifica os arquivos do projeto. Ao navegar pela pasta da API, confirma a ausência de bin e obj.

| Problema | Interpretação / ação |
|---|---|
| git não reconhecido | Verificar instalação e PATH; reabrir terminal |
| Aviso de propriedade suspeita | Verificar propriedade e confiança do diretório |
| Author identity unknown | Configurar user.name e user.email |
| origin already exists | Conferir remoto existente; não duplicá-lo |
| Falha de autenticação | Verificar conta, método de autenticação e permissões |
| Push rejeitado por histórico remoto | Inspecionar e integrar histórico; não forçar sem entender |
| bin ou obj aparecem no histórico | Verificar regras de ignore e arquivos já rastreados |

Os dois primeiros problemas de configuração e a identidade de autoria são abordados pelo professor; os demais diagnósticos são orientações complementares.

A gravação demonstra uma publicação bem-sucedida em um repositório de teste privado. Não demonstra clone em outra máquina, pull, resolução de conflitos, mudança efetiva da visibilidade ou implantação da aplicação.

## 14. Aplicação além do CashFlow

O fluxo de controle de versão independe da linguagem.

| Tipo de projeto | Exemplos de arquivos normalmente ignorados |
|---|---|
| C#/.NET | bin/, obj/, .vs/ |
| JavaScript/TypeScript | node_modules/, saídas de build, segredos locais |
| Python | __pycache__/, ambientes virtuais locais |
| Java | saídas de build e estado local do IDE |

As regras devem ser escolhidas de acordo com o projeto, pois alguns artefatos podem ser intencionalmente versionados.

Independentemente da tecnologia, os fundamentos permanecem:

1. Inicializar ou obter o repositório.
2. Definir regras de exclusão.
3. Preparar alterações coerentes.
4. Criar commits descritivos.
5. Sincronizar com o remoto.
6. Revisar o histórico e colaborar.

Git é uma ferramenta de engenharia de software, e não apenas um mecanismo de upload de código.

## 15. Exercícios e revisão

**Exercício 1:** crie um projeto de estudo vazio em uma pasta descartável, inicialize Git, crie um arquivo README.md, prepare-o e registre um primeiro commit. Observe git status antes e depois de cada etapa.

**Exercício 2:** crie um arquivo temporário e uma regra para ignorá-lo. Confirme que ele não aparece entre as alterações preparadas. Utilize git check-ignore -v caminho/do/arquivo para investigar a regra aplicada.

**Exercício 3:** modifique o README depois de executar git add. Compare git diff e git diff --staged. Explique qual versão será incluída no commit.

**Exercício 4:** crie um remoto privado vazio, configure origin e publique a branch main. Verifique os arquivos publicados e a ausência de artefatos desnecessários. Não utilize dados ou credenciais reais no projeto de estudo.

Perguntas para responder sem consultar:

1. Qual a diferença entre Git e GitHub?
2. Git precisa de internet para criar commits?
3. O que git init cria?
4. Qual a diferença entre working directory, staging area e repositório local?
5. Git add envia arquivos para o GitHub?
6. O que um commit registra?
7. Qual a finalidade do .gitignore?
8. Por que normalmente ignoramos bin e obj?
9. Um arquivo já rastreado é removido do histórico ao entrar no .gitignore?
10. Por que revisar segredos mesmo em repositórios privados?
11. Qual a diferença entre autoria e autenticação?
12. Qual o escopo de git config --global?
13. O que git branch -M main faz?
14. O que representa origin?
15. Qual o papel de -u em git push?
16. Qual a diferença entre hospedar código e implantar uma aplicação?
17. Como verificar o conteúdo preparado antes de commitar?
18. O que ocorre se o remoto tiver um histórico diferente?
19. O professor testou o download ou clone em outra máquina?
20. Como aplicar o fluxo a um projeto que não seja .NET?

## 16. Resumo e mapa mental

```text
                  CONTROLE DE VERSÃO
                          |
                 Git (local e distribuído)
                          |
                       git init
                          |
                  arquivos de trabalho
                          |
                     .gitignore
                          |
                       git add
                          |
                    Staging area
                          |
                     git commit
                          |
                 Histórico local / main
                          |
                git remote add origin
                          |
                  autenticação remota
                          |
                 git push -u origin main
                          |
                   GitHub (hospedagem)
```

### Referências para aprofundamento

- Livro Pro Git: https://git-scm.com/book/en/v2
- Comandos Git: https://git-scm.com/docs
- GitHub — documentação de repositórios: https://docs.github.com/en/repositories
- SDK .NET — dotnet new: https://learn.microsoft.com/dotnet/core/tools/dotnet-new

**Conclusão:** o professor demonstra como transformar um projeto local existente em um repositório Git e publicá-lo no GitHub, excluindo artefatos de compilação. O conhecimento central é o modelo de controle de versão: selecionar mudanças, registrar snapshots locais, organizar referências e sincronizar históricos. Esses fundamentos são transferíveis para qualquer projeto de software, não apenas o CashFlow.
