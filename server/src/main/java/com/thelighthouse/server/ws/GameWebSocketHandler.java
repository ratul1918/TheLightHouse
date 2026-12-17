package com.thelighthouse.server.ws;

import com.fasterxml.jackson.databind.ObjectMapper;
import com.thelighthouse.server.security.JwtService;
import org.springframework.stereotype.Component;
import org.springframework.web.socket.*;
import org.springframework.web.socket.handler.TextWebSocketHandler;

@Component
public class GameWebSocketHandler extends TextWebSocketHandler implements SubProtocolCapable {
    public java.util.List<String> getSubProtocols(){return java.util.List.of("coast.v2");}
    private final BrowserTickets tickets; private final JwtService jwt;private final SessionRegistry sessions;private final ObjectMapper json;
    public GameWebSocketHandler(JwtService jwt,SessionRegistry sessions,ObjectMapper json,BrowserTickets tickets){this.tickets=tickets;this.jwt=jwt;this.sessions=sessions;this.json=json;}
    @Override
    public void afterConnectionEstablished(WebSocketSession socket) throws Exception {
        String header = socket.getHandshakeHeaders().getFirst("Authorization");
        try {
            var identity=header!=null && header.startsWith("Bearer ") ? jwt.validate(header.substring(7))
                : tickets.redeem(new WebSocketHttpHeaders(socket.getHandshakeHeaders()).getSecWebSocketProtocol().stream()
                    .filter(v->v.startsWith("lh.")).findFirst().orElseThrow(IllegalArgumentException::new));
            sessions.register(socket,identity);
        } catch (io.jsonwebtoken.JwtException | IllegalArgumentException invalid) {
            socket.close(CloseStatus.POLICY_VIOLATION);
        } catch (IllegalStateException | java.util.concurrent.RejectedExecutionException busy) {
            socket.close(CloseStatus.SERVICE_OVERLOAD);
        }
    }
    @Override protected void handleTextMessage(WebSocketSession socket,TextMessage message){GameSession session=sessions.get(socket.getId());if(session==null||message.getPayloadLength()>8192)return;try{session.accept(json.readValue(message.getPayload(),SocketEnvelope.class));}catch(Exception ignored){}}
    @Override public void afterConnectionClosed(WebSocketSession socket,CloseStatus status){sessions.remove(socket.getId());}
    @Override public void handleTransportError(WebSocketSession socket,Throwable exception){sessions.remove(socket.getId());}
}
