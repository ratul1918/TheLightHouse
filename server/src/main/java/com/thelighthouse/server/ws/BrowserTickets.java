package com.thelighthouse.server.ws;

import com.thelighthouse.server.security.JwtService;
import java.util.*;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;
import org.springframework.http.HttpStatus;

@RestController
public class BrowserTickets {
    private record Ticket(long until,JwtService.Session user) {}
    private final Map<String,Ticket> tickets=new HashMap<>();
    private final JwtService jwt;
    public BrowserTickets(JwtService jwt){this.jwt=jwt;}
    @PostMapping("/v2/ticket")
    public synchronized Map<String,String> issue(@RequestHeader("Authorization") String header) {
        long now=System.currentTimeMillis();
        tickets.values().removeIf(t->t.until<=now);
        if(tickets.size()>=1024) throw new ResponseStatusException(HttpStatus.SERVICE_UNAVAILABLE);
        String id="lh."+UUID.randomUUID();
        tickets.put(id,new Ticket(now+20000,jwt.validate(header.substring(7))));
        return Map.of("ticket",id);
    }
    synchronized JwtService.Session redeem(String id) {
        Ticket t=tickets.remove(id);
        if(t==null || t.until<=System.currentTimeMillis() || !jwt.active(t.user)) throw new IllegalArgumentException();
        return t.user;
    }
}
