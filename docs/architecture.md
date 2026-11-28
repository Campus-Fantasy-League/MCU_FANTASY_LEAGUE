# Architecture

```mermaid
flowchart LR
  B[Browser] --> W[ASP.NET Core MVC app on Render]
  W --> D[(Neon PostgreSQL)]
  P[Python stats-service, later] --> D
```

One app does everything: pages (Razor views + Tailwind + plain JS), login (ASP.NET Core Identity),
game rules, and the database. The Python service is optional and comes later, for data import
and analytics.
