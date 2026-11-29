-- Ajustes para a tela de Frota na tabela "veiculos" que JÁ existe no Supabase.
-- Só acrescenta coisas; não recria nenhuma tabela. Rode DEPOIS do 01 (função meu_perfil()) e do 02.

-- 1) Empresa padrão (só cria se a tabela Empresas estiver vazia)
insert into "Empresas" (nome)
select 'Trans-Logi' where not exists (select 1 from "Empresas");

-- 2) Liga os usuários a uma empresa
alter table public.usuarios add column if not exists empresa_id bigint references "Empresas"(id);
update public.usuarios set empresa_id = (select min(id) from "Empresas") where empresa_id is null;

-- 3) Empresa de quem está logado (security definer: lê usuarios sem esbarrar na RLS dela)
create or replace function public.minha_empresa()
returns bigint language sql security definer set search_path = public stable
as $$ select empresa_id from public.usuarios where id = auth.uid() and status = 'ativo' $$;

-- 4) Ajustes na tabela veiculos
alter table public.veiculos alter column empresa_id set default public.minha_empresa();
alter table public.veiculos add column if not exists capacidade_t numeric(6,2);
alter table public.veiculos alter column status set default 'disponivel';
create unique index if not exists uq_veiculos_placa on public.veiculos (placa);   -- US06
alter table public.veiculos drop constraint if exists veiculos_status_chk;
alter table public.veiculos add constraint veiculos_status_chk
  check (status in ('disponivel', 'em_viagem', 'manutencao'));

-- 5) Permissões (US18). Hoje a tabela não tem nenhuma política.
alter table public.veiculos enable row level security;

-- Qualquer usuário ativo lê a frota da própria empresa (o Operador escolhe o veículo ao abrir viagem).
drop policy if exists "frota_leitura" on public.veiculos;
create policy "frota_leitura" on public.veiculos for select to authenticated
  using (public.meu_perfil() is not null and empresa_id = public.minha_empresa());

-- Só Administrador e Gestor de Frota cadastram, alteram e excluem, e só na própria empresa.
drop policy if exists "frota_escrita" on public.veiculos;
create policy "frota_escrita" on public.veiculos for all to authenticated
  using (public.meu_perfil() in ('administrador', 'gestor_frota') and empresa_id = public.minha_empresa())
  with check (public.meu_perfil() in ('administrador', 'gestor_frota') and empresa_id = public.minha_empresa());
