package com.thelighthouse.server.run;
import com.thelighthouse.server.player.PlayerRepository; import java.util.UUID;
import org.springframework.http.HttpStatus; import org.springframework.stereotype.Service; import org.springframework.transaction.annotation.Transactional; import org.springframework.web.server.ResponseStatusException;
@Service public class RunService {
 private final RunRepository runs; private final PlayerRepository players;
 private final com.thelighthouse.server.connected.Boards boards;
 public RunService(RunRepository runs,PlayerRepository players,com.thelighthouse.server.connected.Boards boards){this.boards=boards;this.runs=runs;this.players=players;}
 @Transactional(readOnly = true) public java.util.List<RunResponse> history(String username, int page) {
  if (page < 0 || page > 1000) throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Invalid page");
  return runs.findByPlayerUsernameOrderByStartedAtDesc(username, org.springframework.data.domain.PageRequest.of(page, 25))
      .map(RunResponse::from).getContent();
 }
 @Transactional public RunResponse start(String username,Integer difficulty,boolean assisted,String edition){var p=players.findByUsername(username).orElseThrow(()->new ResponseStatusException(HttpStatus.UNAUTHORIZED,"Unknown player"));var run=runs.saveAndFlush(new Run(p));
 if(difficulty!=null) boards.begin(run,difficulty,assisted,edition);
 return RunResponse.from(run);}
 @Transactional
 public RunResponse end(String username, UUID id, RunRequest request) {
  var run = runs.findByIdAndPlayerUsername(id, username)
      .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Run not found"));
  if (run.getEndedAt() != null)
   throw new ResponseStatusException(HttpStatus.CONFLICT, "Run already ended");
  run.end(request.outcome(), Math.max(run.getDeaths(),request.deaths()), request.durationSeconds());
  boards.finish(run);
  return RunResponse.from(run);
 }
}
