## URL Shortener System Design Roadmap

- [x] Phase 1 → Requirements & Design
- [x] Phase 2 → Basic API
- [x] Phase 3 → SQL Server & Data Model
- [x] Phase 4 → Short-Code Generation
- [x] Phase 5 → Redirect System
- [x] Phase 6 → Validation & Error Handling
- [ ] Phase 7 → Authentication & User URLs *(Skipped)*
- [x] Phase 8 → Redis Caching
- [x] Phase 9 → Rate Limiting
- [x] Phase 10 → Analytics
- [x] Phase 11 → Background Processing
- [x] Phase 12 → Message Broker
- [x] Phase 12.5 → Dockerization
- [x] Phase 13 → Horizontal Scaling
- [ ] Phase 14 → Database Scaling
- [ ] Phase 15 → Observability
- [ ] Phase 16 → Reliability & Failure Testing
- [ ] Phase 17 → Security
- [ ] Phase 18 → Production Deployment



## Phase 14 — Database Scaling

### 14A — Database Baseline
- [x] Measure SQL Server CPU and memory usage while idle.
- [x] Measure CPU and memory usage under redirect traffic.
- [x] Record baseline request latency and throughput.
- [x] Document current database bottlenecks.

### 14B — Connection Pooling
- [x] Verify EF Core database connection lifecycle.
- [x] Confirm connections are disposed correctly.
- [x] Review SQL Server connection pooling configuration.
- [x] Review maximum connection pool size.
- [x] Verify connection reuse under concurrent requests.

### 14C — Index Audit
- [x] Audit indexes for URL redirects by short code.
- [x] Audit indexes for user-owned URL queries.
- [x] Audit indexes for analytics queries.
- [x] Verify unique constraints for short codes.
- [x] Review index usage and write overhead.

### 14D — Query Performance
- [x] Identify slow database queries.
- [x] Measure query execution time.
- [x] Review logical reads and execution plans.
- [x] Optimize inefficient EF Core queries.
- [x] Verify improvements with repeatable tests.

### 14E — Read/Write Classification
- [x] Identify all database write operations.
- [x] Identify read-only query operations.
- [x] Identify queries requiring primary-database consistency.
- [x] Classify queries that can tolerate stale data.
- [x] Document the read/write routing policy.

### 14F — Read/Write Separation
- [x] Configure separate primary and read connection strings.
- [x] Initially point both connections to the same SQL Server.
- [x] Implement CQRS command and query handlers using EF Core.
- [x] Route writes through the primary DbContext.
- [x] Route eligible reads through the read DbContext.
- [x] Preserve Redis caching and existing business logic.
- [x] Verify immediate read-after-write behavior.
- [x] Verify Kafka analytics processing and idempotency.
- [x] Test routing across all API instances.

### 14G — Read Replica
- [ ] Select and configure a SQL Server read-scaling approach.
- [ ] Configure the read connection to target the secondary database.
- [ ] Verify replication or secondary-database synchronization.
- [ ] Route eligible read queries to the secondary.
- [ ] Keep writes directed to the primary.
- [ ] Verify replica availability and query correctness.

### 14H — Replication Lag
- [ ] Measure replication lag under normal traffic.
- [ ] Measure lag under increased write load.
- [ ] Test reads immediately after URL creation.
- [ ] Verify read-after-write consistency behavior.
- [ ] Define a strategy for stale or missing replica data.
- [ ] Document acceptable staleness for analytics and listing queries.

### 14I — Connection Stress Testing
- [ ] Establish a baseline for concurrent database requests.
- [ ] Increase request concurrency in controlled steps.
- [ ] Monitor connection pool usage and pool exhaustion.
- [ ] Monitor SQL Server CPU, memory, and active connections.
- [ ] Record latency, throughput, and error rates.
- [ ] Identify the point where performance degrades.

### 14J — Database Failure Testing
- [ ] Test behavior when the primary database is unavailable.
- [ ] Verify API error handling and timeouts.
- [ ] Test database reconnection and recovery.
- [ ] Verify Kafka consumer behavior during database outages.
- [ ] Confirm failed analytics events can be retried safely.
- [ ] Verify data consistency after recovery.
- [ ] Document recovery limitations and procedures.

### 14K — Final Scaling Benchmark
- [ ] Repeat the baseline workload against the final architecture.
- [ ] Compare latency before and after database scaling.
- [ ] Compare throughput and error rates.
- [ ] Compare SQL Server CPU, memory, and connection usage.
- [ ] Measure read distribution between primary and secondary.
- [ ] Document bottlenecks that remain.
- [ ] Summarize results and lessons learned.

### Phase 14 Completion
- [ ] All checkpoints completed and verified.
- [ ] Benchmark results documented.
- [ ] Database architecture and consistency trade-offs documented.
- [ ] README updated with final results.
