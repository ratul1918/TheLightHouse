package com.thelighthouse.server.run;
import java.util.*; import org.springframework.data.jpa.repository.JpaRepository;
public interface RunRepository extends JpaRepository<Run,UUID> {
    org.springframework.data.domain.Slice<Run> findByPlayerUsernameOrderByStartedAtDesc(String username, org.springframework.data.domain.Pageable page);
}
