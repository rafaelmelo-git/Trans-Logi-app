# Como contribuir — trans-logi

## Fluxo de branches

- `main` — sempre reflete a última versão **funcional** do app. Ninguém commita direto aqui.
- `feature/nome-da-tela-ou-funcionalidade` — uma branch por tela/funcionalidade nova (ex: `feature/tela-financeiro`, `feature/cadastro-veiculo`).
- `fix/descricao-curta` — para correções de bugs (ex: `fix/validacao-hodometro`).

## Passo a passo para quem for mexer em algo

1. Atualize sua cópia local da `main`:
   ```
   git checkout main
   git pull origin main
   ```
2. Crie sua branch a partir da main:
   ```
   git checkout -b feature/nome-da-sua-tela
   ```
3. Faça os commits normalmente:
   ```
   git add .
   git commit -m "Adiciona tela de cadastro de veículo"
   git push origin feature/nome-da-sua-tela
   ```
4. Abra um Pull Request no GitHub apontando para `main`.
5. Aguarde a aprovação do Project Manager antes do merge — a branch `main` está protegida e não aceita merge sem revisão.

## Padrão de mensagens de commit

Prefira mensagens curtas e no imperativo: `Adiciona`, `Corrige`, `Remove`, `Ajusta`.
