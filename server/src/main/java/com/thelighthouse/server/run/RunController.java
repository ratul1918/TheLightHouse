package com.thelighthouse.server.run;
import jakarta.validation.Valid; import java.util.UUID; import org.springframework.security.core.Authentication; import org.springframework.web.bind.annotation.*;
@RestController public class RunController {
 private final RunService service; public RunController(RunService service){this.service=service;}
 @GetMapping("/runs") public java.util.List<RunResponse> history(Authentication auth, @RequestParam(defaultValue="0") int page) {
  return service.history(auth.getName(), page);
 }
 @PostMapping("/runs/start") public RunResponse start(Authentication auth,@RequestParam(required=false) Integer difficulty,@RequestParam(defaultValue="false") boolean assisted,@RequestParam(defaultValue="2.1") String edition){return service.start(auth.getName(),difficulty,assisted,edition);}
 @PostMapping("/runs/{id}/end") public RunResponse end(Authentication auth,@PathVariable UUID id,@Valid @RequestBody RunRequest request){return service.end(auth.getName(),id,request);}
}
