CREATE TABLE revoked_sessions (
    token_id VARCHAR(36) PRIMARY KEY,
    expires_at TIMESTAMP WITH TIME ZONE NOT NULL
);
CREATE INDEX idx_revoked_sessions_expiry ON revoked_sessions(expires_at);
