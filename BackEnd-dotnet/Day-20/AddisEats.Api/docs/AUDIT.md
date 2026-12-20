# Day 70 Audit

| Capability | Current implementation/evidence | Status and identified gap |
|---|---|---|
| Menu API | MenuController, MenuService, Menu seed | PASS |
| Restaurants API | RestaurantsController, RestaurantService, seeded restaurants | PASS |
| Orders API | OrdersController, IOrderService, in-memory order store | PARTIAL - state is not durable |
| Validation | Data annotations and custom attributes | PASS |
| Middleware | Correlation, timing, security headers, exception middleware | PASS |
| Structured logging | ILogger message templates and correlation scope | PASS |
| Swagger/OpenAPI | SwaggerGen and SwaggerUI | PASS |
| JWT authentication | JwtBearer, access and refresh tokens | PARTIAL - ephemeral key unless configured |
| Role authorization | Role claims and policy/fallback setup | PARTIAL - menu mutation role enforcement needs further endpoints |
| Resource authorization | OrderOwnerHandler and IAuthorizationService | PASS |
| CORS | Explicit configured origins | PASS |
| Security headers | X-Content-Type-Options, X-Frame-Options, Referrer-Policy, CSP | PASS |
| File storage | LocalFileStorage outside project | PARTIAL - delivery-confirmation endpoints need full implementation |
| Email notifications | FileEmailSender and bounded notification queue | PARTIAL - .eml only, no external SMTP |
| SignalR | OrderHub with Watch and owner authorization | PASS |
| AI classification | Complaint endpoint and fake IAiClient | PARTIAL - real provider optional |
| Background workers | NotificationWorker and bounded Channel | PASS for in-memory queue |
| Health checks | Liveness and readiness routes | PARTIAL - readiness has no external dependency checks |
| Regression tests | Live HTTP validation performed | PARTIAL - Newman collection not committed |
| Audit and documentation | README and this audit | PASS |
