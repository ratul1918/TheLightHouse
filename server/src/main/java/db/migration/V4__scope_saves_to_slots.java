package db.migration;

import org.flywaydb.core.api.migration.BaseJavaMigration;
import org.flywaydb.core.api.migration.Context;

public final class V4__scope_saves_to_slots extends BaseJavaMigration {
    @Override public void migrate(Context context) throws Exception {
        try (var statement = context.getConnection().createStatement()) {
            String oldConstraint;
            try (var rows = statement.executeQuery("""
                    SELECT constraint_name FROM information_schema.table_constraints
                    WHERE lower(table_name) = 'saves' AND upper(constraint_type) = 'UNIQUE'
                    AND lower(table_schema) = lower(current_schema)
                    """)) {
                if (!rows.next()) throw new IllegalStateException("Missing existing saves uniqueness");
                oldConstraint = rows.getString(1);
                if (rows.next()) throw new IllegalStateException("Unexpected saves uniqueness constraints");
            }
            statement.execute("ALTER TABLE saves ADD COLUMN slot_index INTEGER NOT NULL DEFAULT 1 CHECK (slot_index BETWEEN 1 AND 3)");
            statement.execute("ALTER TABLE saves DROP CONSTRAINT \"" + oldConstraint.replace("\"", "\"\"") + "\"");
            statement.execute("ALTER TABLE saves ADD CONSTRAINT saves_player_slot_key UNIQUE (player_id, slot_index)");
            statement.execute("CREATE INDEX idx_runs_player_started ON runs(player_id, started_at)");
            statement.execute("CREATE INDEX idx_telemetry_events_created_at ON telemetry_events(created_at)");
        }
    }
}
