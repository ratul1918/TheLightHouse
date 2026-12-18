CREATE TABLE competition_definitions (
 game VARCHAR(32) PRIMARY KEY, rule VARCHAR(24) NOT NULL, seconds INTEGER NOT NULL,
 min_score INTEGER NOT NULL, max_score INTEGER NOT NULL, earliest INTEGER NOT NULL
);
INSERT INTO competition_definitions VALUES
 ('circuit-runner','time',180,3,3,2500), ('fuel-flow','transfer',180,5,20,1500),
 ('gear-factory','time',180,1,1,1200), ('power-rush','charge',20,0,100,0),
 ('signal-escape','time',180,6,6,2000), ('mechanical-labyrinth','time',180,3,3,1500),
 ('lost-memories','time',180,4,4,2000), ('beacon-survival','survival',30,0,100,0);
CREATE TABLE daily_competitions (
 day_id VARCHAR(10) PRIMARY KEY, game VARCHAR(32) REFERENCES competition_definitions(game),
 difficulty INTEGER NOT NULL, config VARCHAR(32) NOT NULL, resets BIGINT NOT NULL
);
ALTER TABLE race_attempts ADD COLUMN edition VARCHAR(20) DEFAULT '2.1' NOT NULL;
ALTER TABLE race_attempts ADD COLUMN difficulty INTEGER DEFAULT 1 NOT NULL;
ALTER TABLE race_attempts ADD COLUMN rule VARCHAR(24);
ALTER TABLE race_attempts ADD COLUMN score INTEGER;
ALTER TABLE race_attempts ADD COLUMN mistakes INTEGER;
ALTER TABLE race_attempts ADD COLUMN place INTEGER;
ALTER TABLE race_attempts ADD COLUMN assisted BOOLEAN;
ALTER TABLE race_attempts ADD COLUMN entrants INTEGER;
CREATE INDEX attempts_history ON race_attempts(player_id,started);
CREATE INDEX active_lobbies ON coast_rooms(kind,opened);
