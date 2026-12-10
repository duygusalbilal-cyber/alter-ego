create table if not exists public.ae_snapshots (user_id uuid primary key references auth.users(id) on delete cascade, payload jsonb not null check (jsonb_typeof(payload)='object'));
alter table public.ae_snapshots enable row level security;
revoke all on public.ae_snapshots from anon;
grant select, insert, update, delete on public.ae_snapshots to authenticated;
drop policy if exists own_snapshot on public.ae_snapshots;
create policy own_snapshot on public.ae_snapshots for all to authenticated using (auth.uid()=user_id) with check (auth.uid()=user_id);
