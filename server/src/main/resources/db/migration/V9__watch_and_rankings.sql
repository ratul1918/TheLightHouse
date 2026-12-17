CREATE TABLE watch_history (
 code VARCHAR(12) REFERENCES coast_rooms(code) ON DELETE CASCADE,
 revision INTEGER NOT NULL, sent BIGINT NOT NULL, actor BIGINT NOT NULL REFERENCES players(id),
 action VARCHAR(16) NOT NULL, detail VARCHAR(200), PRIMARY KEY(code,revision)
);
ALTER TABLE ranked_runs ADD COLUMN edition VARCHAR(20) NOT NULL DEFAULT 'legacy';
ALTER TABLE ranked_runs ADD COLUMN split_retries INTEGER NOT NULL DEFAULT 0;
ALTER TABLE ranked_runs ADD COLUMN eligible BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE coast_results ADD COLUMN edition VARCHAR(20) NOT NULL DEFAULT 'legacy';
ALTER TABLE coast_results ADD COLUMN deaths INTEGER NOT NULL DEFAULT 0;
ALTER TABLE coast_results ADD COLUMN retries INTEGER NOT NULL DEFAULT 0;
ALTER TABLE coast_results ADD COLUMN mistakes INTEGER NOT NULL DEFAULT 0;
CREATE INDEX coast_period ON coast_results(category,edition,difficulty,assisted,recorded);
CREATE INDEX coast_profile ON coast_results(player_id,edition,category);
CREATE TABLE act_times (
 run_id UUID REFERENCES ranked_runs(run_id), act INTEGER NOT NULL,
 started BIGINT NOT NULL, completed BIGINT, retries INTEGER NOT NULL DEFAULT 0,
 PRIMARY KEY(run_id,act)
);
CREATE TABLE race_attempts (
 source_id VARCHAR(40), player_id BIGINT REFERENCES players(id), game VARCHAR(32) NOT NULL,
 started BIGINT NOT NULL, outcome VARCHAR(12) NOT NULL, ended BIGINT,
 PRIMARY KEY(source_id,player_id)
);
