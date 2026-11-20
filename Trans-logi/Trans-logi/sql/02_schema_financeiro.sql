-- Tabelas do módulo Financeiro (US03, US04, US05) + segurança por linha (US18).
-- Rode DEPOIS do 01_fix_usuarios_rls.sql (ele cria a função public.meu_perfil()).

create table if not exists public.dividas (
  id uuid primary key default gen_random_uuid(),
  descricao text not null check (length(trim(descricao)) > 0),
  quantidade_parcelas int not null check (quantidade_parcelas > 0),
  valor_parcela numeric(14,2) not null check (valor_parcela > 0),
  valor_quitacao_antecipada numeric(14,2),
  data_primeiro_vencimento date not null,
  criado_em timestamptz not null default now()
);

create table if not exists public.movimentacoes (
  id uuid primary key default gen_random_uuid(),
  tipo text not null check (tipo in ('receita', 'despesa')),
  descricao text not null check (length(trim(descricao)) > 0),
  valor numeric(14,2) not null check (valor > 0),                 -- nunca aceita valor negativo
  categoria text not null,
  forma_pagamento text not null,
  status text not null default 'pendente' check (status in ('pendente', 'pago')),
  data_vencimento date,
  data_pagamento date,
  comprovante_caminho text,
  viagem_descricao text,
  divida_id uuid references public.dividas(id) on delete cascade,
  numero_parcela int,
  criado_em timestamptz not null default now(),                    -- US03: data de inclusão
  atualizado_em timestamptz not null default now(),                -- US03: data de atualização
  constraint pago_exige_data_pagamento check (status <> 'pago' or data_pagamento is not null)
);

create index if not exists idx_mov_status on public.movimentacoes (status);
create index if not exists idx_mov_vencimento on public.movimentacoes (data_vencimento);
create index if not exists idx_mov_divida on public.movimentacoes (divida_id);

-- Atualiza "atualizado_em" automaticamente a cada alteração.
create or replace function public.set_atualizado_em()
returns trigger language plpgsql as $$
begin
  new.atualizado_em = now();
  return new;
end;
$$;

drop trigger if exists trg_mov_atualizado_em on public.movimentacoes;
create trigger trg_mov_atualizado_em
  before update on public.movimentacoes
  for each row execute procedure public.set_atualizado_em();

-- US04: dívida + N parcelas na MESMA transação. Se qualquer insert falhar, o Postgres desfaz tudo.
-- "security invoker" = roda com as permissões de quem chamou, então a RLS abaixo continua valendo.
create or replace function public.registrar_divida_com_parcelas(
  p_id uuid,
  p_descricao text,
  p_quantidade int,
  p_valor_parcela numeric,
  p_primeiro_vencimento date,
  p_quitacao numeric default null
) returns void
language plpgsql
security invoker
set search_path = public
as $$
begin
  insert into dividas (id, descricao, quantidade_parcelas, valor_parcela, valor_quitacao_antecipada, data_primeiro_vencimento)
  values (p_id, p_descricao, p_quantidade, p_valor_parcela, p_quitacao, p_primeiro_vencimento);

  insert into movimentacoes (tipo, descricao, valor, categoria, forma_pagamento, status, data_vencimento, divida_id, numero_parcela)
  select 'despesa',
         p_descricao || ' (' || n || '/' || p_quantidade || ')',
         p_valor_parcela,
         'Financiamento',
         'Boleto',
         'pendente',
         (p_primeiro_vencimento + make_interval(months => n - 1))::date,
         p_id,
         n
  from generate_series(1, p_quantidade) as n;
end;
$$;

-- US18: só Administrador e Financeiro enxergam/alteram o fluxo de caixa. O Gestor de Frota e o Operador
-- recebem lista vazia / erro de permissão, mesmo que alguém burle a interface do app.
alter table public.dividas enable row level security;
alter table public.movimentacoes enable row level security;

drop policy if exists "financeiro_dividas" on public.dividas;
create policy "financeiro_dividas"
  on public.dividas for all to authenticated
  using (public.meu_perfil() in ('administrador', 'financeiro'))
  with check (public.meu_perfil() in ('administrador', 'financeiro'));

drop policy if exists "financeiro_movimentacoes" on public.movimentacoes;
create policy "financeiro_movimentacoes"
  on public.movimentacoes for all to authenticated
  using (public.meu_perfil() in ('administrador', 'financeiro'))
  with check (public.meu_perfil() in ('administrador', 'financeiro'));
