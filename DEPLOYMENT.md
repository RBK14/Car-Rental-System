# Deployment

This guide deploys the Car Rental System to a single Linux VM with Docker Compose:

```
browser ──HTTPS──> Caddy (TLS, security headers)
                     ├─ /api/*, /media/*  → api container (ASP.NET Core, port 8080)
                     └─ everything else   → Angular SPA (static files)
api ──> Azure Database for PostgreSQL (Flexible Server)
VM managed identity ──> Azure Key Vault (secrets)
```

- The API image is built by the .NET SDK (no Dockerfile) and pushed to GitHub Container Registry (GHCR) by hand.
- The SPA is built locally and copied to the VM; Caddy serves it.
- Nothing runs migrations on API startup outside Development. Each deployment runs the `migrate` command of the
  same image first (migrations and seed), then starts the new version.

## Prerequisites

Already in place:

- **VM:** Ubuntu 24.04 with a public IP that has a DNS name label (Azure gives it a name such as
  `my-vm.polandcentral.cloudapp.azure.com`), inbound ports 80 and 443 open, and a system-assigned managed identity
  with the **Key Vault Secrets User** role on the Key Vault.
- **Azure Database for PostgreSQL Flexible Server** (PostgreSQL 18) with a firewall rule for the VM's IP.
- **Azure Key Vault.**
- **A domain** whose DNS you can edit.
- **Locally:** .NET SDK 10, Node.js, Docker (only for `docker login`), Azure CLI.

The examples use the following names. Replace them with your own:

| Item | Example |
|---|---|
| Domain | `rental.example.com` |
| VM | `my-vm.polandcentral.cloudapp.azure.com`, SSH alias `rental-vm` |
| PostgreSQL server | `my-pg` in resource group `my-rg` (`my-pg.postgres.database.azure.com`) |
| Key Vault | `my-kv` |
| Image | `ghcr.io/rbk14/car-rental-api` (set in `backend/src/CarRental.Api/CarRental.Api.csproj`) |
| Version | `v1.0.0` |

## 1. DNS

Point the domain at the DNS name of the VM's public IP rather than at the IP itself, so the record stays valid if
the IP changes:

- a subdomain (`rental.example.com`): a `CNAME` record pointing to `my-vm.polandcentral.cloudapp.azure.com`;
- the apex domain (`example.com`), where a `CNAME` is not allowed: an `ANAME`/`ALIAS` record, if your DNS
  provider supports it, pointing to the same name.

Caddy obtains the TLS certificate from Let's Encrypt on first start, so the record must resolve before step 8.

## 2. Database

1. Allow the `btree_gist` extension, which the migrations create. The change takes effect without a restart:

   ```bash
   az postgres flexible-server parameter set -g my-rg --server-name my-pg \
     -n azure.extensions --value "BTREE_GIST"
   ```

   If the parameter already lists other extensions, keep them, for example `POSTGIS,BTREE_GIST`.

2. Connect as the server administrator, for example from the VM:

   ```bash
   docker run --rm -it postgres:18 psql "host=my-pg.postgres.database.azure.com user=<admin> dbname=postgres sslmode=require"
   ```

   Then create two roles and the database. `rental_migrator` owns the schema and runs the migrations.
   `rental_app` is the API's runtime role and can only read and write data.

   ```sql
   CREATE ROLE rental_migrator LOGIN PASSWORD '<migrator password>';
   CREATE ROLE rental_app LOGIN PASSWORD '<app password>';
   GRANT rental_migrator TO <admin>;
   CREATE DATABASE car_rental OWNER rental_migrator;
   REVOKE ALL ON DATABASE car_rental FROM PUBLIC;
   GRANT CONNECT ON DATABASE car_rental TO rental_app;
   ```

   Run `\c` on its own line, because psql treats the rest of the line as its arguments:

   ```
   \c car_rental
   ```

   ```sql
   -- On Azure, the public schema of a new database is not owned by the database owner.
   GRANT CREATE ON SCHEMA public TO rental_migrator;
   ALTER DEFAULT PRIVILEGES FOR ROLE rental_migrator GRANT USAGE ON SCHEMAS TO rental_app;
   ALTER DEFAULT PRIVILEGES FOR ROLE rental_migrator GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO rental_app;
   ALTER DEFAULT PRIVILEGES FOR ROLE rental_migrator GRANT USAGE, SELECT ON SEQUENCES TO rental_app;
   ```

## 3. Secrets

Store four secrets in Key Vault:

| Secret | Value |
|---|---|
| `rental-pg-app` | `Host=my-pg.postgres.database.azure.com;Database=car_rental;Username=rental_app;Password=<app password>;SSL Mode=Require` |
| `rental-pg-migrator` | The same connection string with `Username=rental_migrator` and its password |
| `rental-admin-password` | Password of the first administrator (`admin@auto.local`) |
| `rental-demo-password` | Password of every demo account |

```bash
az keyvault secret set --vault-name my-kv -n rental-pg-app --value "<connection string>"
```

Passwords of the administrator and the demo accounts must satisfy the password policy: at least 8 characters, an
uppercase and a lowercase letter, a digit and a special character.

## 4. Build the API image and the SPA

Build from a clean checkout of the tagged commit. `dotnet publish` packs the files on disk, so uncommitted changes
would end up in the image.

```bash
git switch --detach v1.0.0

# Token with write:packages
docker login ghcr.io -u <github user>

cd backend
dotnet publish src/CarRental.Api -c Release -t:PublishContainer -p:ContainerImageTags=v1.0.0

cd ../web
npm ci
npm run build          # output: web/dist/car-rental-web/browser
```

## 5. Prepare the VM

Install Docker (with the Compose plugin) and `jq`:

```bash
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker $USER      # sign in again afterwards
sudo apt-get install -y jq
```

If the GHCR package is private, sign in with a token with `read:packages`:

```bash
docker login ghcr.io -u <github user>
```

Create `/opt/car-rental` with the files below:

```bash
sudo install -d -o $USER -g $USER /opt/car-rental /opt/car-rental/www
cd /opt/car-rental
```

**`docker-compose.yml`**

```yaml
name: car-rental

services:
  caddy:
    image: caddy:2
    restart: unless-stopped
    ports:
      - "80:80"
      - "443:443"
      - "443:443/udp"
    volumes:
      - ./Caddyfile:/etc/caddy/Caddyfile:ro
      - ./www:/srv:ro
      - caddy-data:/data
      - caddy-config:/config
    mem_limit: 64m

  api:
    image: ghcr.io/rbk14/car-rental-api:${TAG}
    restart: unless-stopped
    env_file: [common.env, secrets/api.env]
    volumes:
      - media:/app/media
    mem_limit: 192m

  # Migrations and seed; deploy.sh runs it before starting a new version.
  migrate:
    image: ghcr.io/rbk14/car-rental-api:${TAG}
    command: ["migrate"]
    profiles: [ops]
    env_file: [common.env, secrets/migrator.env]
    volumes:
      - media:/app/media
    mem_limit: 256m

networks:
  default:
    ipam:
      config:
        - subnet: 172.31.0.0/24

volumes:
  caddy-data:
  caddy-config:
  media:
```

**`.env`**: the deployed version.

```
TAG=v1.0.0
```

**`common.env`**: settings shared by the API and the migrator.

```
ASPNETCORE_ENVIRONMENT=Production
DOTNET_ENVIRONMENT=Production
DOTNET_gcServer=0
DOTNET_GCConserveMemory=5
Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Warning
# Caddy reaches the API from the compose network; forwarded headers are trusted only from it.
ForwardedHeaders__KnownNetworks__0=172.31.0.0/24
# Demo accounts, photos and reservations on top of the base data.
Seed__DemoData=true
```

**`Caddyfile`**

```
{
	email admin@example.com
}

rental.example.com {
	encode zstd gzip
	header {
		Content-Security-Policy "default-src 'self'; script-src 'self' 'sha256-<hash>'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; img-src 'self' data: blob:; font-src 'self' https://fonts.gstatic.com; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'"
		Referrer-Policy "strict-origin-when-cross-origin"
		X-Content-Type-Options "nosniff"
		Strict-Transport-Security "max-age=31536000"
		Permissions-Policy "camera=(), microphone=(), geolocation=()"
	}
	handle /api/* {
		reverse_proxy api:8080
	}
	handle /media/* {
		reverse_proxy api:8080
	}
	handle {
		root * /srv
		try_files {path} /index.html
		file_server
	}
}
```

The Angular build adds an inline `<script>` to `index.html` that switches the main stylesheet on. The CSP must allow
it by its hash; otherwise the page loads without styles. Compute the hash from the built `index.html`:

```bash
sed -n 's/.*<script>\(.*\)<\/script>.*/\1/p' web/dist/car-rental-web/browser/index.html \
  | tr -d '\n' | openssl dgst -sha256 -binary | openssl base64
```

**`fetch-secrets.sh`** (`chmod 700`): reads the secrets with the VM's managed identity and writes them to
`secrets/`, readable only by the owner.

```sh
#!/bin/sh
set -e
KV="my-kv"
cd /opt/car-rental

TOKEN=$(curl -sf -H Metadata:true \
  "http://169.254.169.254/metadata/identity/oauth2/token?api-version=2018-02-01&resource=https%3A%2F%2Fvault.azure.net" \
  | jq -r .access_token)

secret() {
  value=$(curl -sf -H "Authorization: Bearer $TOKEN" "https://$KV.vault.azure.net/secrets/$1?api-version=7.4" | jq -r .value)
  if [ -z "$value" ] || [ "$value" = "null" ]; then echo "Secret $1 missing in Key Vault" >&2; exit 1; fi
  echo "$value"
}

PG_APP=$(secret rental-pg-app)
PG_MIGRATOR=$(secret rental-pg-migrator)
ADMIN_PASSWORD=$(secret rental-admin-password)
DEMO_PASSWORD=$(secret rental-demo-password)

umask 077
mkdir -p secrets

cat > secrets/api.env <<END
ConnectionStrings__car-rental-db=$PG_APP
END

# The migrator owns the schema; the seeder also needs the administrator and demo passwords.
cat > secrets/migrator.env <<END
ConnectionStrings__car-rental-db=$PG_MIGRATOR
Seed__AdminPassword=$ADMIN_PASSWORD
Seed__DemoPassword=$DEMO_PASSWORD
END

echo "Secrets fetched."
```

**`deploy.sh`** (`chmod 700`)

```sh
#!/bin/sh
set -e
cd /opt/car-rental
docker compose --profile ops pull
# Migrations and seed with the image version that is about to start. Re-running is a no-op.
docker compose run --rm migrate
docker compose up -d --remove-orphans
docker image prune -f > /dev/null
echo "Deployed version $(grep '^TAG=' .env | cut -d= -f2)."
```

## 6. Copy the SPA

From the repository root on your machine:

```bash
scp -r web/dist/car-rental-web/browser/* rental-vm:/opt/car-rental/www/
```

## 7. First deployment

On the VM, in `/opt/car-rental`:

```bash
./fetch-secrets.sh

# Once: the API runs as the non-root user app (UID 1654), which must own the photo volume.
docker compose run --rm --user 0 --entrypoint chown migrate 1654:1654 /app/media

./deploy.sh
```

On the first run the migrator logs two harmless messages:

- `libgssapi_krb5.so.2: cannot open shared object file`: Npgsql checks for Kerberos support, which is not used.
- `Failed executing DbCommand ... __ef_migrations_history`: the migration history table does not exist yet.

## 8. Verify

```bash
docker compose ps                                          # caddy and api are Up
docker compose logs caddy | grep "certificate obtained"
curl -s https://rental.example.com/api/catalog/fleet | head -c 200
```

In the browser:

- the home page loads with styles and fonts, and the fleet shows car photos;
- `admin@auto.local` (password from `rental-admin-password`) and a demo account, for example
  `jan.kowalski@auto.local` (password from `rental-demo-password`), can sign in.

The demo accounts are listed in the [backend README](backend/README.md#seed-and-demo-data).

## Updating

1. Locally: tag the release, then build and push the image with the new tag and run `npm run build` (step 4).
2. Copy the SPA (step 6). If the inline script in `index.html` changed, update its hash in the CSP and run
   `docker compose exec caddy caddy reload --config /etc/caddy/Caddyfile`.
3. On the VM: set the new `TAG` in `.env` and run `./deploy.sh`.

To roll back, set the previous `TAG` and run `./deploy.sh`. Migrations are not reverted, so roll back only to a
version that works with the current schema.

Run `./fetch-secrets.sh` again after changing a secret in Key Vault, then `docker compose up -d --force-recreate api`.
