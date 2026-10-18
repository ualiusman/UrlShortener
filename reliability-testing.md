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