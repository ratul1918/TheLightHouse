package com.thelighthouse.server;

import java.util.Map;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.test.web.client.TestRestTemplate;
import org.springframework.http.*;
import static org.assertj.core.api.Assertions.assertThat;

@SpringBootTest(webEnvironment=SpringBootTest.WebEnvironment.RANDOM_PORT)
class KeeperProfileTest {
    @Autowired TestRestTemplate http;

    private HttpHeaders register() {
        var auth = http.postForEntity("/auth/register",Map.of("username","outfit-"+System.nanoTime(),
            "password","outfit-test-pass"),Map.class);
        HttpHeaders h = new HttpHeaders();
        h.setBearerAuth((String)auth.getBody().get("token"));
        return h;
    }

    @Test void profileIsPrivateValidatedAndRevocable() {
        var first=register();
        var other=register();
        var url="/profile";
        var data=Map.of("jacket",2,"sweater",1,"trousers",4,"boots",3,"difficulty",0);
        assertThat(http.getForEntity(url,String.class).getStatusCode().value()).isEqualTo(401);
        assertThat(http.exchange(url,HttpMethod.PUT,new HttpEntity<>(data,first),Map.class).getBody()).isEqualTo(data);
        assertThat(http.exchange(url,HttpMethod.PUT,new HttpEntity<>(Map.of("boots",8),first),String.class).getStatusCode().value()).isEqualTo(400);
        assertThat(http.exchange(url,HttpMethod.GET,new HttpEntity<>(first),Map.class).getBody()).isEqualTo(data);
        assertThat(http.exchange(url,HttpMethod.GET,new HttpEntity<>(other),Map.class).getBody().get("jacket")).isEqualTo(0);
        http.postForEntity("/auth/logout",new HttpEntity<>(first),Void.class);
        assertThat(http.exchange(url,HttpMethod.GET,new HttpEntity<>(first),String.class).getStatusCode().value()).isEqualTo(401);
    }
}
