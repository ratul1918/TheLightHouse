ALTER TABLE ranked_runs ADD COLUMN answered_at INTEGER;
CREATE TABLE watch_badges (
    player_id BIGINT NOT NULL REFERENCES players(id),
    badge INTEGER NOT NULL CHECK (badge BETWEEN 0 AND 7),
    earned_at BIGINT NOT NULL,
    PRIMARY KEY (player_id,badge)
);
