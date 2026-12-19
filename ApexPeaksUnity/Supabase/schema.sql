-- Run this once in your Supabase SQL Editor (https://supabase.com/dashboard/project/ukqiggxjdcnhhktgjgeo/sql)
-- Enables complete persistence for every player profile, vehicle, mission, stat, setting & shop transaction.

create table if not exists public.player_profiles (
  player_id text primary key,
  player_name text not null default 'Driver',
  avatar_index int not null default 0,
  level int not null default 1,
  xp int not null default 0,
  coins int not null default 250,
  hunger real not null default 100,
  thirst real not null default 100,
  health real not null default 100,
  energy real not null default 100,
  selected_world text not null default 'stage_01',
  selected_vehicle text not null default 'trail_suv',
  unlocked_worlds jsonb not null default '["stage_01"]'::jsonb,
  unlocked_vehicles jsonb not null default '["compact_hatch","trail_suv"]'::jsonb,
  updated_at timestamptz not null default now()
);

create table if not exists public.player_statistics (
  player_id text primary key references public.player_profiles(player_id) on delete cascade,
  total_distance real not null default 0,
  total_drive_time real not null default 0,
  max_speed_kmh real not null default 0,
  total_crashes int not null default 0,
  missions_completed int not null default 0,
  total_coins_earned int not null default 250,
  fuel_consumed real not null default 0,
  refuels_done int not null default 0,
  garage_visits int not null default 0,
  shops_visited int not null default 0,
  food_purchased int not null default 0,
  updated_at timestamptz not null default now()
);

create table if not exists public.vehicle_progress (
  id text primary key, -- format: player_id + ':' + vehicle_id
  player_id text not null references public.player_profiles(player_id) on delete cascade,
  vehicle_id text not null,
  paint_index int not null default 0,
  engine_lvl int not null default 0,
  suspension_lvl int not null default 0,
  tires_lvl int not null default 0,
  brakes_lvl int not null default 0,
  nitro_lvl int not null default 0,
  fuel_lvl int not null default 0,
  updated_at timestamptz not null default now()
);

create table if not exists public.mission_progress (
  id text primary key, -- format: player_id + ':' + mission_key
  player_id text not null references public.player_profiles(player_id) on delete cascade,
  stage_index int not null,
  vehicle_id text not null,
  mission_number int not null,
  mission_id text not null,
  completed boolean not null default false,
  best_value real not null default 0,
  updated_at timestamptz not null default now()
);

create table if not exists public.player_settings (
  player_id text primary key references public.player_profiles(player_id) on delete cascade,
  graphics_quality int not null default 2,
  master_volume real not null default 1,
  engine_volume real not null default 0.8,
  env_volume real not null default 0.6,
  music_volume real not null default 0.5,
  steering_sensitivity real not null default 1,
  camera_sensitivity real not null default 1,
  sound_enabled boolean not null default true,
  weather_enabled boolean not null default true,
  manual_transmission boolean not null default false,
  updated_at timestamptz not null default now()
);

create table if not exists public.shop_transactions (
  id bigserial primary key,
  player_id text not null references public.player_profiles(player_id) on delete cascade,
  shop_type text not null,
  item_name text not null,
  cost int not null,
  world_id text not null,
  created_at timestamptz not null default now()
);

-- Open client access policies for publishable key gameplay persistence
alter table public.player_profiles enable row level security;
alter table public.player_statistics enable row level security;
alter table public.vehicle_progress enable row level security;
alter table public.mission_progress enable row level security;
alter table public.player_settings enable row level security;
alter table public.shop_transactions enable row level security;

create policy "allow_all_profiles" on public.player_profiles for all using (true) with check (true);
create policy "allow_all_stats" on public.player_statistics for all using (true) with check (true);
create policy "allow_all_vehicles" on public.vehicle_progress for all using (true) with check (true);
create policy "allow_all_missions" on public.mission_progress for all using (true) with check (true);
create policy "allow_all_settings" on public.player_settings for all using (true) with check (true);
create policy "allow_all_tx" on public.shop_transactions for all using (true) with check (true);
