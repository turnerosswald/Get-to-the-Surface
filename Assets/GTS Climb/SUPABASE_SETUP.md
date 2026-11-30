# Tracking every player's run with Supabase (optional)

The game always saves runs locally. Uploading is off until you add a config file.

## 1. Create the project
Sign up at supabase.com (the free tier is plenty for this), create a project, and open **SQL Editor**. Run:

```sql
create table public.runs (
  id             bigint generated always as identity primary key,
  created_at     timestamptz default now(),
  player_id      text not null,      -- random GUID made on first launch, no personal info
  run_id         text not null unique,
  started_at     text,
  game_version   text,
  seconds        real,
  best_height_m  real,
  biggest_fall_m real,
  falls          int,
  deaths         int,
  memories       int,
  found_lab      boolean,
  finished       boolean,
  first_run_rules boolean
);

alter table public.runs enable row level security;

-- the game can only ADD rows; it can never read, edit or delete them
create policy "game can insert runs" on public.runs
  for insert to anon with check (true);
```

## 2. Point the game at it
In **Project Settings > API**, copy the Project URL and the `anon` public key. Then create `Assets/Resources/SupabaseConfig.json`:

```json
{ "enabled": true, "url": "https://YOURPROJECT.supabase.co", "anonKey": "YOUR_ANON_KEY", "table": "runs" }
```

A disabled template is in `Assets/Resources/SupabaseConfig.template.json`. The anon key is meant to ship in clients; the insert-only policy above is what keeps the data safe. **Never put the service_role key in the game.**

## 3. Look at the data
Use **Table Editor**, or run SQL such as:

```sql
select count(distinct player_id) players, count(*) filter (where finished) wins,
       percentile_cont(0.5) within group (order by seconds) filter (where finished) median_win_seconds
from runs;
```

## Notes
- Upload failures (offline, timeout) are ignored, and the local copy is kept.
- Unfinished runs are also uploaded when a new run starts or the scene closes normally. Runs cut off by a hard quit stay local only.
- Tell players in a short line on the store page or credits that anonymous run stats are collected.
