# Trans-Logi

Aplicativo mobile de **gestão financeira e controle de frota** para empresas de logística. O gestor acompanha o caixa, os veículos e as viagens em tempo real, e cada pessoa da equipe enxerga apenas as telas do seu cargo.

- **App:** .NET MAUI (testado em Android)
- **Login:** conta Google (OAuth), via Supabase Auth
- **Dados:** PostgreSQL no Supabase, com regras de segurança no próprio banco (RLS e funções SQL)

---

## Sumário

1. Estado do projeto
2. Como o app funciona
3. Navegação
4. Perfis de acesso
5. Telas
6. Arquitetura
7. Banco de dados
8. Como rodar o projeto
9. Gerar o APK
10. Notificações push
11. Estrutura de pastas
12. Custos
13. Limitações e próximos passos

---1---

## Estado do projeto

| Símbolo | Significado |
| --- | --- |
| ✅ | Funcionando e ligado ao banco |
| 🟡 | Existe, mas com limitação (veja a observação) |
| ⏳ | Previsto no escopo, ainda não feito |

| Módulo | Status | Histórias de usuário |
| --- | --- | --- |
| Login com Google | ✅ (sessão não persiste e não há botão Sair nas configurações) | US15 |
| Aprovação de usuários e escolha de perfil | ✅ | US16 |
| Menu contextual por perfil | ✅ | US17 |
| Segurança no banco (RLS e funções) | ✅ | US18 |
| Financeiro: movimentações, financiamentos, saldo e previsão | ✅ | US03, US04, US05 |
| Financeiro: vínculo com viagem e litros | ✅ | US09 |
| Frota: listar e cadastrar veículos | ✅ | US06 |
| Viagens: abrir, fechar e hodômetro | ✅ (somente online) | US08 |
| Rotas | ✅ | US07 |
| Resultado por viagem (resultado, R$/km, km/l) | ✅ | US10 (parcial) |
| Início (dashboard) | 🟡 em desenvolvimento | US11, US12, US13 |
| Exportar relatório | 🟡 gera CSV, mas ainda não compartilha | US14 |
| Notificações push | ✅ ativadas; hoje integradas à tela Equipe (novo usuário e aprovação) | — |
| Categorias e formas de pagamento cadastráveis | ⏳ hoje são listas fixas | US01, US02 |
| Manutenção de frota | ⏳ | US06-b |
| Modo offline (guardar no aparelho e sincronizar) | ⏳ | US08 |

---2---

## Como o app funciona

1. A pessoa abre o app e toca em **Entrar com o Google**.
2. **Primeiro acesso:** o cadastro nasce como *Aguardando aprovação* e cai numa tela de espera.
3. O **administrador recebe uma notificação** no celular (“Novo usuário aguardando aprovação”), abre **Equipe**, toca no nome, **escolhe o perfil** e aprova. O sistema mostra o que cada perfil enxerga antes de confirmar.
4. A pessoa recebe a notificação **“Acesso aprovado”**, toca em **Verificar agora** (ou o app confere sozinho) e entra vendo **somente as telas do perfil escolhido**.
5. Todos os dados ficam no Supabase. As regras importantes (quem pode ver, quem pode alterar, hodômetro válido) são conferidas **no banco**, e não só na tela.

---3---

## Navegação

### Como funciona

O app usa o **Shell** do .NET MAUI com rotas nomeadas e uma **barra de navegação inferior própria** (`BottomNavBar`), mostrada em todas as telas principais.

```
Login ──► (primeiro acesso) ──► Aguardando aprovação ──(aprovado)──┐
  │                                                                 │
  └──(perfil já ativo)──────────────────────────────────────────────┤
                                                                    ▼
              ┌─────────┬────────────┬────────┬──────────┬────────┐
              │ Início  │ Financeiro │ Frota  │ Viagens  │ Equipe │   ← barra inferior
              └─────────┴────────────┴────────┴──────────┴────────┘
                     (cada perfil vê só as abas que pode usar)
```

- **Rotas nomeadas:** `LoginPage`, `PendingApprovalPage`, `HomePage`, `FinanceiroPage`, `FrotaPage`, `ViagensPage` e `EquipePage`. A navegação é sempre por rota absoluta (por exemplo, `//ViagensPage`), então a tela de destino não depende de quem chamou.
- **Barra inferior:** um toque troca de módulo. A aba ativa mostra um ponto amarelo e o ícone “pulsa”.
- **Tela inicial por perfil:** o **Operador/Motorista** abre direto em **Viagens**. Os demais perfis abrem em **Início**.
- **Formulários em painéis:** cadastros e edições abrem num painel que sobe da base da tela (*bottom sheet*), sem sair da tela atual. Para fechar, toque em **Cancelar** ou fora do painel.

### Por que usamos esse modelo

- **Menu que faz sentido para o cargo (US17).** O motorista não vê Financeiro, Início nem Equipe: ele só vê o que usa no dia a dia. Menos opções significa menos erros e um apontamento de hodômetro mais rápido, no celular e muitas vezes em movimento.
- **Navegação inferior é o padrão para 3 a 5 destinos principais** no Material Design, e fica ao alcance do polegar. Como cada perfil mostra no máximo 5 abas, a barra nunca fica poluída.
- **Segurança em três camadas.** Escondemos a aba (interface), cada tela confere o acesso ao abrir e redireciona quem não pode estar ali, e o banco **bloqueia** qualquer consulta ou alteração não autorizada (US18). Burlar a tela não dá acesso aos dados.
- **Rotas nomeadas separam navegação de implementação.** Trocar uma tela por outra não exige mexer no resto do app, e as regras de “para onde ir depois do login” ficam num único lugar (`Sessao`).
- **O Shell mantém as telas já abertas.** Voltar para uma aba é rápido. Como ele não anima a troca de abas sozinho, cada tela faz uma animação de entrada (os blocos sobem em cascata), que dá a sensação de fluidez.
- **Painéis em vez de novas páginas.** A pessoa não perde o contexto (filtro, posição da lista) ao cadastrar algo.

---4---

## Perfis de acesso

O perfil vem da tabela `usuarios` do banco e é definido por um administrador na tela **Equipe**.

| Aba | Administrador | Gestor de Frota | Financeiro | Motorista/Operador |
| --- | --- | --- | --- | --- |
| Início | ✅ | ✅ (blocos de frota) | ✅ (blocos financeiros) | — |
| Financeiro | ✅ | — | ✅ | — |
| Frota | ✅ | ✅ | — | — |
| Viagens | ✅ | ✅ | — | ✅ (só as dele) |
| Equipe | ✅ | — | — | — |
- Sem perfil definido, o app assume o de **menor privilégio** (Operador).
- O **selo no cabeçalho** de cada tela mostra o perfil logado.
- Quem tenta abrir uma tela que não é do seu perfil é redirecionado para a tela inicial dele.

---5---

## Telas

### 1. Login

**Como acessar:** primeira tela do app.

- Botão **Entrar com o Google**. O login abre no **navegador do sistema** (o Google não permite login dentro de uma janela embutida) e volta ao app por um deep link `translogi://auth-callback`.
- Durante o login aparece um indicador de carregamento. Se falhar (sem internet, acesso recusado), uma caixa vermelha mostra uma mensagem amigável.
- Depois do login, o app decide o destino pelo status do cadastro:
    - **ativo:** vai para a tela inicial do perfil;
    - **aguardando aprovação:** vai para a tela de espera;
    - **inativo:** o acesso é recusado, com aviso para falar com o administrador.

### 2. Aguardando aprovação

**Como acessar:** aparece sozinha no primeiro login de cada pessoa.

- Explica que o administrador foi avisado e que o acesso será liberado por ele.
- **Verificar agora:** consulta o cadastro. Se já foi aprovado, entra direto na tela inicial do perfil escolhido. A verificação também acontece sozinha ao abrir a tela e quando chega uma notificação.
- **Sair:** volta ao login.

### 3. Início (dashboard) 🟡

**Como acessar:** aba **Início** (Administrador, Gestor de Frota e Financeiro). Esta tela está **em desenvolvimento**: o layout abaixo é o planejado e os indicadores ainda estão sendo ligados ao banco.

- **Blocos financeiros** (Administrador e Financeiro): saldo em caixa, previsão do fim do mês, a receber e a pagar; gráfico **Entradas × Saídas** com os filtros *Este mês / Este ano / Personalizado*; e **Despesas por categoria**.
- **Blocos de frota** (Administrador e Gestor de Frota): veículos em viagem, custo médio por km e o **ranking de eficiência**, com alternância entre **Rotas** e **Veículos**.

### 4. Financeiro ✅

**Como acessar:** aba **Financeiro** (Administrador e Financeiro).

**Resumo no topo**

- **Saldo atual em caixa (realizado):** entradas menos saídas com status *Pago/Recebido*.
- **Previsão com pendentes:** saldo atual mais o que está pendente.
- **A receber** e **A pagar** (pendentes).

**Lista de movimentações**

- Filtros: **Todas**, **Pendentes** e **Pagas/Recebidas**. Cada linha mostra descrição, categoria, forma de pagamento, status e valor (verde entra, vermelho sai).
- Tocar numa movimentação **pendente** abre uma confirmação para marcá-la como paga/recebida hoje. O saldo se atualiza.

**Nova movimentação (botão +)**

- Campos: tipo (Receita/Despesa), valor, descrição, categoria, forma de pagamento, status (Pendente ou Pago/Recebido), data de pagamento (quando pago), data de vencimento (opcional), **vincular à viagem** (opcional, lista das viagens reais da empresa) e **comprovante**.
- **Litros abastecidos** aparece quando a categoria é *Combustível* e alimenta o consumo km/l da viagem.
- **Comprovante:** foto na hora (câmera) ou da galeria. A imagem fica guardada no aparelho.
- **Validações:** valor numérico maior que zero, descrição obrigatória, litros maiores que zero. O banco também recusa valor negativo. As datas de inclusão e atualização são preenchidas automaticamente.
- Categorias: *Frete, Combustível, Pedágio, Manutenção, Salário, Geral*. Formas de pagamento: *Pix, Boleto, Transferência TED, Cartão corporativo, Dinheiro*.

**Financiamento ou dívida (botão “Cadastrar financiamento / dívida”)**

- Campos: descrição, quantidade de parcelas, valor da parcela, vencimento da 1ª parcela e quitação antecipada (opcional). A **soma total** é calculada na hora.
- Ao confirmar, o banco gera todas as parcelas como despesas **Pendentes**, mês a mês, na categoria *Financiamento*. Tudo acontece numa única transação: se uma parcela falhar, **nada** é gravado (rollback).

**Exportar relatório do mês** 🟡: gera um CSV com as movimentações. Hoje o arquivo fica na pasta interna do app; ainda falta abrir o menu de compartilhar do celular.

### 5. Frota ✅

**Como acessar:** aba **Frota** (Administrador e Gestor de Frota).

- Lista de veículos com marca, modelo, placa e **status** (*Disponível, Em viagem, Em manutenção*). Filtros: **Todos**, **Disponíveis** e **Em viagem**.
- **Cadastrar veículo:** placa, marca, modelo, ano e capacidade (toneladas).
    - Placa nos formatos **ABC1234** (antiga) ou **ABC1D23** (Mercosul), convertida para maiúsculas.
    - O app recusa placa repetida, ano fora da faixa permitida e capacidade menor ou igual a zero.
    - O veículo nasce como **Disponível**.
- O status muda sozinho com as viagens: *Em viagem* ao abrir e *Disponível* ao fechar. O hodômetro (`km_atual`) também é atualizado no fechamento.

### 6. Viagens ✅

**Como acessar:** aba **Viagens** (Administrador, Gestor de Frota e Operador).

- **Lista** com filtros **Todas / Em andamento / Concluídas**. Cada viagem mostra o trecho, veículo, motorista, data e hodômetro. Nas concluídas, quando há lançamentos vinculados, aparece o **resultado** (receitas menos despesas), o **custo por km** e o **consumo km/l**.
- **Abrir nova viagem:**
    - veículo (somente **disponíveis**), rota e motorista;
    - **hodômetro inicial:** já vem com o último registrado do veículo e **não pode ser menor** que ele;
    - o motorista não pode ter duas viagens abertas ao mesmo tempo;
    - o **Operador** abre sempre em nome dele (o campo vem fixo).
- **Fechar viagem em andamento:**
    - escolha a viagem e digite o **hodômetro final**. A tela mostra os **km rodados** na hora;
    - se o final for **menor ou igual ao inicial**, aparece o erro e o botão **Concluir viagem** continua bloqueado;
    - ao concluir, o banco grava os km, marca a viagem como concluída e devolve o veículo para *Disponível*.
- **Cadastrar rota** (Administrador e Gestor de Frota): origem, destino e distância estimada (opcional). Rotas repetidas são recusadas.
- O **Operador** só enxerga as viagens dele (regra do banco).

### 7. Equipe ✅

**Como acessar:** aba **Equipe** (somente Administrador).

- Quando um usuário novo entra, o administrador recebe uma **notificação push**; tocar nela abre esta tela.
- Resumo no topo (“N usuários aguardando aprovação”) e filtros **Aguardando**, **Ativos** e **Todos**.
- Tocar em um usuário abre o painel **Definir perfil de acesso**, que lista os 4 perfis com uma explicação das telas que cada um vê:
    - **Aguardando:** *Aprovar acesso* libera a pessoa com o perfil escolhido.
    - **Ativo:** *Salvar perfil* troca o perfil; *Desativar acesso* bloqueia a pessoa.
    - **Inativo:** *Reativar acesso*.
- **Proteções:** o administrador não consegue remover nem rebaixar o próprio acesso (a tela e o banco impedem), e só administradores conseguem alterar perfis.
- Quem é aprovado entra na **empresa do administrador**. Se o perfil for *Operador*, vira automaticamente um **motorista** cadastrado.
- O perfil novo vale no **próximo login** de quem já estava dentro do app.

### Componentes comuns

- **Cabeçalho** com o título da tela e o selo do perfil.
- **Chips** de filtro, **toasts** de confirmação e erro (entram e saem suavemente) e **painéis** de formulário.
- **Animações** centralizadas em `Helpers/Motion.cs`: entrada das telas em cascata, toque nos botões, painéis que sobem e descem e ícone da aba ativa. Ajustar durações e curvas num só lugar muda o app inteiro.

---6---

## Arquitetura

```
Views (XAML) ──► Controllers / ViewModels ──► Services ──► Data (linhas das tabelas) ──► Supabase
                       │                                                     (Auth + PostgreSQL + RLS)
                       └──► Sessao (perfil logado e regras de acesso por tela)
```

- **Views:** telas em XAML, uma pasta por módulo.
- **Controllers:** regras de tela e conversão para *cards* (`FrotaController`, `ViagensController`). O login usa `LoginViewModel` (MVVM com CommunityToolkit).
- **Services:** conversam com o Supabase (`FinanceiroService`, `FrotaService`, `ViagemService`, `EquipeService`, `SupabaseAuthService`).
- **Data:** classes que espelham as tabelas (`MovimentacaoRow`, `VeiculoRow`, `ViagemRow`…).
- **Models:** objetos de domínio que as telas usam (`MovimentacaoFinanceira`, `Veiculo`, `Viagem`…).
- **Sessao:** guarda o perfil logado, decide quais abas existem e para onde cada perfil vai depois do login.

**Regras no banco** (o app não consegue burlar):

| Função / recurso | O que garante |
| --- | --- |
| `definir_acesso` | só administrador aprova e muda perfis; não deixa o admin tirar o próprio acesso |
| `abrir_viagem` / `fechar_viagem` | hodômetro válido, veículo disponível, motorista sem outra viagem, operador só na própria viagem; atualiza o veículo na mesma transação |
| `registrar_divida_com_parcelas` | dívida e parcelas numa única transação (tudo ou nada) |
| `vw_resumo_viagem` | resultado, custo por km e km/l por viagem, só com números somados |
| RLS por perfil e empresa | cada pessoa lê e altera só o que o seu perfil e a sua empresa permitem |

---7---

## Banco de dados

**Tabelas em uso**

| Tabela | Para que serve |
| --- | --- |
| `Empresas` | empresas clientes (isolamento dos dados) |
| `usuarios` | usuários, perfil, status e empresa |
| `Motorista` | motoristas (podem estar ligados a um usuário do app) |
| `veiculos` | frota, status e hodômetro atual |
| `rotas` | trechos padrão (origem, destino, distância) |
| `viagens` | execução das rotas, com hodômetros e status |
| `movimentacoes` | entradas e saídas do caixa (vinculáveis a uma viagem) |
| `dividas` | financiamentos que geram parcelas |
| `dispositivos` | aparelhos que recebem notificações |

**Tabelas ainda sem uso no app:** `abastecimento`, `manutencoes`, `lancamento_financeiro` e `categorias_finaceiras`. Estão com RLS ligado e **sem políticas**, então o app não acessa nenhuma delas. 

Os perfis do banco são `administrador`, `gestor_frota`, `financeiro` e `operador`. Os status são `aguardando_aprovacao`, `ativo` e `inativo`.

---8---

## Como rodar o projeto

**Pré-requisitos:** Visual Studio com a carga de trabalho *.NET Multi-platform App UI*, um celular ANDROID e conhecimento básico de informática.

1. **Clone** o repositório do Github e abra a solução.
2. Rode no celular ou emulador. Se algo estranho acontecer depois de mudar pacotes ou arquivos, feche o Visual Studio, apague as pastas `bin` e `obj`, abra de novo e use **Recompilar Solução**. Desinstale o app do celular antes de testar de novo.

---9---

## Gerar o APK

Na pasta do projeto (onde fica o `.csproj`) abra o Terminal e rode:

```
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk -p:PublishTrimmed=false -p:RunAOTCompilation=false -p:AndroidEnableProfiledAot=false
```

O arquivo sai em `bin\Release\net10.0-android\publish\` (`...-Signed.apk`). Para instalar: `adb install -r "caminho\do\arquivo-Signed.apk"` ou copie para o celular e permita *instalar apps desconhecidos*.

O APK sai assinado com a chave de depuração, o que serve para testes.

---10---

## Notificações push

As notificações estão **ativadas** e, por enquanto, integradas **somente à tela Equipe** (fluxo de aprovação de usuários):

| Quando | Quem recebe | Mensagem | Ao tocar |
| --- | --- | --- | --- |
| Um usuário novo entra e fica aguardando aprovação | Todos os administradores ativos | “Novo usuário aguardando aprovação” | abre a tela **Equipe** |
| Um administrador aprova o usuário | O usuário aprovado | “Acesso aprovado” | o app confere o cadastro e libera as telas do perfil |

**Como funciona**

- Usa o **Firebase Cloud Messaging** (Android). No login, o aparelho registra o seu token na tabela `dispositivos`, e ele é removido quando a pessoa sai da conta.
- Um gatilho (webhook) na tabela `usuarios` chama a Edge Function `notificar-aprovacao` do Supabase, que envia a mensagem pelo Firebase. Aparelhos que desinstalaram o app são limpos automaticamente.
- A notificação chega **com o app fechado**.

**Limitações**

- Só Android; iPhone exige conta Apple Developer paga.
- Só recebe aviso o celular em que a pessoa já entrou pelo menos uma vez com as notificações ativas.
- Como a sessão não persiste, tocar na notificação com o app fechado abre o login primeiro.
- As demais telas (Financeiro, Viagens, Frota) ainda não enviam notificações

---11---

## Estrutura de pastas

```
Trans-logi/          projeto MAUI
│   ├── Views/                      telas: Auth, Home, Financeiro, Frota, Viagens, Equipe
│   ├── Controllers/                regras de tela (Frota, Viagens)
│   ├── ViewModels/                 MVVM (Login)
│   ├── Models/                     objetos de domínio
│   ├── Data/                       classes que espelham as tabelas do Supabase
│   ├── Services/                   Auth, Equipe, Financeiro, Frota, Viagens, Notifications
│   ├── Controls/                   barra inferior, cabeçalho, painéis, aviso (toast), chips
│   ├── Helpers/                    formatação (moeda, números) e animações (Motion)
│   ├── Platforms/                  código por sistema (retorno do login no Android)
│   ├── Resources/                  fontes, imagens e estilos
│   └── sql/                        scripts do banco
├── docs/                           protótipo clicável e documentação
├── CODEOWNERS
├── CONTRIBUTING.md
└── README.md
```

---12---

## Custos

Para desenvolver e testar no Android, tudo é gratuito: Supabase (plano Free), Firebase Cloud Messaging, login com Google, .NET MAUI e Visual Studio Community.

- O **Supabase Free pausa o projeto após 1 semana sem uso** e não faz backup automático. Para empresas em produção, o recomendado é o plano Pro (cerca de US$ 25 por mês).
- **Publicar nas lojas é pago:** Google Play (taxa única) e App Store (anual).
- Empresas que usam Microsoft 365 e querem entrar com o Google precisam de contas Google para o domínio delas. O Cloud Identity Free cobre até 50 usuários.

---13---

## Limitações e próximos passos

- **Offline-first (US08):** hoje abrir e fechar viagem exige internet.
- **Sessão persistente e Sair (US15):** reabrir o app volta ao login.
- **Início (dashboard):** concluir o desenvolvimento, ligando os indicadores e gráficos ao banco, com filtros de período reais.
- **Notificações em outros módulos:** hoje só a tela Equipe envia avisos.
- **Exportação (US14):** compartilhar o CSV pelo celular e exportar em PDF.
- **Cadastros (US01, US02):** categorias e formas de pagamento editáveis, com desativação.
- **Manutenção (US06-b):** ordem de serviço com lançamento automático no caixa.
- **Perfis na Frota:** hoje o Gestor de Frota gerencia veículos e viagens, mas não vê o caixa.
- **Motoristas sem app:** ainda não há tela para cadastrá-los (usa-se o Table Editor).
- **Login Microsoft:** previsto para empresas que não usam Google.
- 
