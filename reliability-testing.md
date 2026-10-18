| Failure | Expected behavior |
|---|---|
| Redis unavailable | API continues using SQL Server |
| Redis restart | API reconnects automatically |
| SQL Server unavailable | API returns controlled error |
| Kafka unavailable | API handles publishing failure appropriately |
| Kafka consumer failure | Messages are retried/recovered |
| API container restart | Application starts and becomes healthy |
| Network interruption | Dependency failure is detected |
| Invalid URL | API returns controlled 4xx response |
| Database timeout | API doesn't hang indefinitely |
| High traffic | API remains responsive within limits |


| Test | Expected | Actual | Status |
|---|---|---|---|
| API restart | API recovers | API recovered | ✅ |
| Redis unavailable | SQL fallback | SQL fallback | ✅ |
| Redis restart | Reconnect | Reconnected | ✅ |
| SQL Server unavailable | Controlled 503/error | ... | ✅ |
| SQL Server recovery | Requests recover | ... | ✅ |
| Kafka unavailable | Defined behavior | ... | ✅ |
| Kafka consumer restart | Messages recovered | ... | ✅ |
| Network failure | Dependency failure detected | ... | ✅ |
| High traffic | Acceptable latency | ... | ✅ |


