package com.thelighthouse.server.run;
import java.util.*; import org.springframework.data.jpa.repository.JpaRepository;
public interface RunRepository extends JpaRepository<Run,UUID> {
    @org.springframework.data.jpa.repository.Lock(jakarta.persistence.LockModeType.PESSIMISTIC_WRITE)
    Optional<Run> findByIdAndPlayerUsername(UUID id, String username);

    org.springframework.data.domain.Slice<Run> findByPlayerUsernameOrderByStartedAtDesc(String username, org.springframework.data.domain.Pageable page);
}
