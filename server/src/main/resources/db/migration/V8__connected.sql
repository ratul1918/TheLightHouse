CREATE TABLE coast_rooms (
 code VARCHAR(12) PRIMARY KEY, owner_id BIGINT NOT NULL REFERENCES players(id),
 kind VARCHAR(12) NOT NULL, opened BIGINT NOT NULL, due BIGINT NOT NULL, state TEXT NOT NULL
);
CREATE INDEX coast_due ON coast_rooms(due);
CREATE TABLE coast_members (
 code VARCHAR(12) REFERENCES coast_rooms(code) ON DELETE CASCADE,
 player_id BIGINT REFERENCES players(id), PRIMARY KEY(code,player_id)
);
CREATE TABLE coast_commands (
 code VARCHAR(12) REFERENCES coast_rooms(code) ON DELETE CASCADE,
 player_id BIGINT REFERENCES players(id), request_id UUID NOT NULL,
 PRIMARY KEY(code, player_id, request_id)
);
CREATE TABLE ranked_runs (
 run_id UUID PRIMARY KEY REFERENCES runs(id), difficulty INTEGER NOT NULL, assisted BOOLEAN NOT NULL,
 beats INTEGER NOT NULL, retries INTEGER NOT NULL, split_at BIGINT NOT NULL
);
CREATE TABLE coast_results (
 category VARCHAR(40) NOT NULL, source_id VARCHAR(40) NOT NULL, player_id BIGINT REFERENCES players(id),
 difficulty INTEGER NOT NULL, assisted BOOLEAN NOT NULL, elapsed BIGINT NOT NULL CHECK(elapsed>0),
 score INTEGER NOT NULL, recorded BIGINT NOT NULL,
 PRIMARY KEY(category, source_id, player_id)
);
CREATE INDEX coast_board ON coast_results(category,difficulty,assisted,elapsed);
