# Connected Survival load test

On 18 December 2026 a Node harness opened authenticated WebSockets to Spring Boot on loopback, with a disposable PostgreSQL 16 database and Java 21 capped at a 320 MiB heap. Every account was registered through the service. The clients were simulated. No external network or production accounts were used.

Each stage opened fresh sockets, paired alternating private Power Rush rooms and approved companion watches, sent 14 application pings per client, submitted progress or vitals twice a second and sent periodic radio messages. The unpaired fifth client pinged and received weather. Room creation, join and readiness occurred before the seven-second measurement window. HTTP figures include setup and radio writes, through commit and response. They are not isolated SQL execution times. CPU and resident KiB are single ps samples, not peaks.

| Clients | Inbound to clients / s | Ping P50 / P95 / P99 ms | Missing replies / sent | HTTP writes | HTTP P50 / P95 / P99 ms | JVM CPU % | RSS KiB |
|---:|---:|---|---:|---:|---|---:|---:|
|2|13|3.20 / 6.04 / 6.31|0 / 28|5|8.76 / 25.73 / 25.73|1.4|345312|
|5|27|5.73 / 17.47 / 17.73|0 / 70|12|5.06 / 26.18 / 26.18|5.0|350752|
|10|58|6.11 / 17.00 / 17.53|0 / 140|29|4.65 / 21.72 / 23.90|2.9|356784|
|20|116|2.32 / 10.89 / 14.12|0 / 280|60|4.23 / 14.08 / 15.27|1.5|178080|
|50|298|5.85 / 52.70 / 56.71|0 / 700|149|6.31 / 67.87 / 98.68|14.6|167408|

[Original measurements](docs/reference-previews/phase34/baseline.txt) and [repeat measurements](docs/reference-previews/phase34/stress.txt) include active sockets, duration and incoming envelopes. No unexpected socket closures occurred in the repeat. The baseline processed PING on the one-second world tick. At 50 clients P95 was 639.78 ms and 50 replies were outstanding at cutoff. GameSession now answers valid sequenced PING directly via its bounded outbound queue. The repeat had different Editor and memory pressure. This comparison cannot isolate the effect size. Outstanding pings are not necessarily packet loss. We did not measure every discarded progress message, queue high-water mark or sustained capacity.

Four single-worker FIFO queues of 32 tasks preserve order per socket and permit unrelated rooms to progress concurrently. Saturation drops samples and increments the server metric. The watch worker keeps a bounded queue of 64 and discards oldest samples. RoomClock coalesces excess ticks and selects at most 32 due rooms using skip locked. The existing virtual senders isolate slow readers. On shutdown workers stop and durable room deadlines survive. The [Power Rush trace](docs/reference-previews/phase34/power-trace.txt) records the initial shared-pool implementation. The [additional trace](docs/reference-previews/phase34/concurrency.txt) samples the FIFO run.

For a repeat use a disposable loopback instance only. Install ws outside the project and make it available through NODE_PATH. Run `node tools/connected/stress.cjs PORT JVM_PID`. The script creates accounts and cancels its rooms. The load test does not simulate full campaign players. The [browser recovery log](docs/reference-previews/phase34/browser.txt) covers one real browser recovery. No throughput claim extends to a LAN or a long session.
