# trans-logi

Aplicativo mobile de gestão financeira e controle de frota para empresas de logística.

## Tecnologias

- C# com .NET MAUI (Visual Studio)
- Supabase (PostgreSQL) como banco de dados, com a camada de dados já preparada

## Estrutura deste repositório

```
trans-logi/
├── docs/
│   └── translogi-prototipo.html     # protótipo clicável das telas (abrir no navegador)
├── Telas/
│   ├── Telas.slnx                   # solução do Visual Studio
│   └── Telas/                       # projeto .NET MAUI
│       ├── Paginas/                 # telas (Login, Início, Financeiro, Frota, Viagens, Equipe)
│       ├── Controles/               # componentes reutilizáveis (barra inferior, listas, avisos)
│       ├── Modelos/                 # entidades e resultados de cálculo
│       ├── Servicos/                # motor financeiro, sessão e configuração
│       └── Dados/                   # repositórios (dados simulados e Supabase)
├── CODEOWNERS                       # define quem revisa obrigatoriamente os PRs
├── CONTRIBUTING.md                  # fluxo de branches e Pull Requests da equipe
└── README.md
```

## Papéis

- **Project Manager**: única pessoa com permissão para aprovar e mergear Pull Requests na `main`.
- **Equipe**: cria branches `feature/...` ou `fix/...`, abre Pull Requests, aguarda aprovação.

## Branch main

Contém somente a versão funcional e testada do app. Está protegida — veja `CONTRIBUTING.md` para o fluxo de trabalho.

## Aba Financeiro

Módulo de fluxo de caixa da Trans-Logi. Acessível aos perfis **Administrador** e **Financeiro**.

### 1. Lançamento de movimentações

- Registro de **entradas (receitas)** e **saídas (despesas)** com valor, descrição, categoria, forma de pagamento e data de vencimento.
- **Status** Pendente ou Pago/Recebido. Ao marcar como pago, a **data do pagamento é obrigatória** e não pode ser futura.
- **Comprovante em imagem**, capturado pela câmera ou escolhido na galeria (JPG, PNG, WEBP ou HEIC, até 5 MB), com miniatura e opção de remover.
- **Validações:** valor maior que zero e com no máximo 2 casas decimais, descrição obrigatória (até 120 caracteres) e data de pagamento coerente com o status.

### 2. Dívidas e financiamentos

- Cadastro com descrição, valor da parcela, quantidade de parcelas (1 a 360), vencimento da 1ª parcela e valor de quitação antecipada (opcional, nunca maior que o total).
- Ao salvar, o sistema **gera automaticamente N parcelas pendentes**, uma por mês.
- **Operação transacional (tudo ou nada):** se qualquer parcela falhar, nada é gravado.
  - No Supabase, a função `cadastrar_financiamento` grava o financiamento e as parcelas na mesma transação do PostgreSQL.
  - Nos dados simulados, as parcelas só são confirmadas depois que todas forem aceitas.

### 3. Saldo e previsão de caixa

- **Saldo atual** = soma das entradas pagas/recebidas menos as saídas pagas. Lançamentos pendentes nunca entram no saldo.
- **Previsão de caixa por mês:** saldo atual somado aos lançamentos pendentes, agrupados pelo mês de vencimento e acumulados mês a mês. Pendências atrasadas entram no mês atual.
- A tela Início usa o mesmo motor para o saldo, o a receber, o a pagar e a previsão do fim do mês.
