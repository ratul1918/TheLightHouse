ALTER TABLE telemetry_events ADD COLUMN event_id UUID;
CREATE UNIQUE INDEX uq_telemetry_player_event ON telemetry_events(player_id, event_id);
