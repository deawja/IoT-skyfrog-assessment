# Skyfrog local development

Use Docker Desktop with Linux containers and Compose 2.24+. The included .env contains public demo credentials for local testing only. Docker generates an internal sa password for new SQL volumes. For older volumes keep the original MSSQL_SA_PASSWORD in .private/sql.conf during migration. Never share .private or the database volume.

Run docker compose up -d from the project root. First startup downloads images and packages. Open http://localhost:5173 and wait for Connected. The page checks /api/health through Vite every five seconds. MVC is available at http://localhost:5080/. The API is also available at http://localhost:5080/api/health.

Connect SSMS to 127.0.0.1,1433 or open CloudBeaver at http://localhost:8978 and connect to db on port 1433. Create a separate CloudBeaver web account on first use. Use SQL authentication with admin / admin and trust the local certificate. The db-init service creates Skyfrog and grants read, write and schema permissions in that database. Password policy is disabled for this local demo login. Use only disposable test data.

Edit frontend or Learn_IoT files directly. Vite and dotnet watch pick up changes. Run docker compose logs -f to inspect startup. Run docker compose down to stop. Data persists in the sql-data volume. Changing .env alone does not rotate the password in an existing database.


## Production image

Provision a SQL Server instance licensed for your deployment with a Skyfrog database and a dedicated application login. Production skips database creation. Use a trusted SQL certificate and a server name reachable from the container.

Copy .env.prod.example to ../.env.prod and replace the example connection string. Store production credentials outside the repository. Git does not exclude .env files. Run from the repository root.

    docker compose --env-file ../.env.prod -f compose.prod.yaml up -d --build --remove-orphans

Kestrel serves the React build from wwwroot in the same container as the API. MVC is available at /, React at http://127.0.0.1:8080/index.html and JSON at /api/health. Set WEB_PORT to change the loopback port. Configure HTTPS at a host reverse proxy before external access. Restrict access to the status endpoints as appropriate.

The build runs npm ci, vite build and dotnet publish. The runtime starts dotnet Learn_IoT.dll. Rebuild after source changes. To stop this stack only, run

    docker compose --env-file ../.env.prod -f compose.prod.yaml down


