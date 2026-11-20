-- RODE ESTE ARQUIVO PRIMEIRO (se você já rodou o schema_usuarios.sql do kit anterior).
--
-- Correção de um erro meu: as políticas "admin_ve_todos" e "admin_atualiza_perfis" consultavam a própria
-- tabela "usuarios" dentro da política de "usuarios", o que o Postgres rejeita com
-- "infinite recursion detected in policy for relation usuarios".
-- A solução é uma função "security definer" que lê o perfil sem passar pelas políticas.

create or replace function public.meu_perfil()
returns perfil_usuario
language sql
security definer
set search_path = public
stable
as $$
  select perfil from public.usuarios where id = auth.uid() and status = 'ativo'
$$;

drop policy if exists "admin_ve_todos" on public.usuarios;
drop policy if exists "admin_atualiza_perfis" on public.usuarios;

create policy "admin_ve_todos"
  on public.usuarios for select
  using (public.meu_perfil() = 'administrador');

create policy "admin_atualiza_perfis"
  on public.usuarios for update
  using (public.meu_perfil() = 'administrador');
