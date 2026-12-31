CREATE TABLE night_reports (
 run_id UUID PRIMARY KEY REFERENCES runs(id) ON DELETE CASCADE,
 player_id BIGINT NOT NULL REFERENCES players(id),
 report TEXT NOT NULL, updated BIGINT NOT NULL
);
CREATE INDEX night_reports_player ON night_reports(player_id,updated);
