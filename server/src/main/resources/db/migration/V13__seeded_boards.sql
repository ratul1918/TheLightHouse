-- Edition 4.0 deals every room a new board. Lost Memories now has six strips.
-- Records from edition 3.0 stay in coast_results under their own edition.
UPDATE competition_definitions SET min_score = 6, max_score = 6 WHERE game = 'lost-memories';
