# Despliegue a producción (Google Cloud Run + Neon)

Guía para desplegar RoomBooking a producción desde cero. Complementa [doc/DOCKER.md](DOCKER.md) (que cubre el entorno local) — acá el foco es la nube.

## Arquitectura de producción

- **Frontend**: Cloud Run, imagen `frontend/roomBookingWeb/Dockerfile` (Angular + nginx estático, sin proxy).
- **Backend**: Cloud Run, imagen `backend/Dockerfile` (.NET 10).
- **Base de datos**: [Neon](https://neon.tech) — Postgres gestionado, plan gratis, fuera de Cloud Run (una base de datos con estado no es apta para un runtime serverless que escala a cero).
- **Secretos**: Google Secret Manager (`db-connection-string`, `jwt-key`, `groq-api-key`) — nada de esto vive en el repo.
- **Frontend ↔ Backend**: el navegador le pega **directo** a la URL pública del backend (no hay proxy de nginx entre ambos Cloud Run). El backend habilita CORS para el dominio del frontend. Ver la sección "Por qué no hay proxy nginx acá" más abajo — es una decisión de arquitectura, no un descuido.

## Prerrequisitos

- Cuenta de Google Cloud con facturación habilitada (un plan gratis/trial no alcanza si la cuenta quedó suspendida por revisión de riesgo — armar un proyecto nuevo con una cuenta de facturación propia si eso pasa).
- [`gcloud` CLI](https://cloud.google.com/sdk/docs/install) instalado y autenticado (`gcloud auth login`).
- Cuenta en [Neon](https://neon.tech) con un proyecto/base creada (sin activar "Neon Auth" — eso es un servicio de auth aparte que no usamos, tenemos el nuestro).
- API key de [Groq](https://console.groq.com/).

## 1. Proyecto y facturación

```bash
gcloud projects list                      # confirmar el project ID real (puede tener sufijo, ej. roombooking-503014)
gcloud config set project <PROJECT_ID>

gcloud billing accounts list              # confirmar que hay una cuenta con OPEN: True
gcloud billing projects link <PROJECT_ID> --billing-account=<BILLING_ACCOUNT_ID>
```

## 2. Habilitar APIs

```bash
gcloud services enable run.googleapis.com cloudbuild.googleapis.com artifactregistry.googleapis.com secretmanager.googleapis.com --project=<PROJECT_ID>
```

## 3. Base de datos (Neon)

1. Crear el proyecto/base en Neon, copiar el connection string que da (formato `postgresql://usuario:password@host/db?sslmode=require`).
2. Convertirlo al formato que espera Npgsql (Neon exige SSL):
   ```
   Host=<host-neon>;Port=5432;Database=<db>;Username=<usuario>;Password=<password>;SSL Mode=Require
   ```
3. (Opcional) Validar la conexión antes de seguir:
   ```bash
   docker run --rm postgres:16-alpine psql "postgresql://usuario:password@host/db?sslmode=require" -c "SELECT version();"
   ```

## 4. Secrets en Secret Manager

```bash
# Connection string (formato Npgsql del paso 3)
printf '%s' "Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require" | \
  gcloud secrets create db-connection-string --project=<PROJECT_ID> --replication-policy=automatic --data-file=-

# JWT key — generar una NUEVA (no reusar la de docker/.env local), mínimo 256 bits
openssl rand -base64 48 | gcloud secrets create jwt-key --project=<PROJECT_ID> --replication-policy=automatic --data-file=-

# Groq API key
printf '%s' "gsk_..." | gcloud secrets create groq-api-key --project=<PROJECT_ID> --replication-policy=automatic --data-file=-
```

Para actualizar un secret más adelante (nueva versión, sin cambiar el nombre): `gcloud secrets versions add <nombre> --data-file=-`.

## 5. Permisos: Cloud Run necesita poder leer los secrets

La cuenta de servicio default de Cloud Run (`<PROJECT_NUMBER>-compute@developer.gserviceaccount.com`) necesita el rol `Secret Manager Secret Accessor`:

```bash
gcloud projects add-iam-policy-binding <PROJECT_ID> \
  --member="serviceAccount:<PROJECT_NUMBER>-compute@developer.gserviceaccount.com" \
  --role="roles/secretmanager.secretAccessor" \
  --condition=None
```

Si te salteás este paso, el deploy del backend falla en el paso "Creating Revision" con un error de `Permission denied on secret`.

## 6. Desplegar el backend

```bash
gcloud run deploy roombooking-backend \
  --source=backend \
  --region=southamerica-east1 \
  --project=<PROJECT_ID> \
  --allow-unauthenticated \
  --set-env-vars="ASPNETCORE_ENVIRONMENT=Development,Jwt__Issuer=RoomBooking,Jwt__Audience=RoomBooking,Jwt__ExpiryMinutes=120,Groq__Model=llama-3.3-70b-versatile" \
  --set-secrets="ConnectionStrings__DefaultConnection=db-connection-string:latest,Jwt__Key=jwt-key:latest,Groq__ApiKey=groq-api-key:latest"
```

Notas:
- `--source=backend` hace que Cloud Build compile la imagen usando `backend/Dockerfile` (y `backend/.gcloudignore` para no subir `bin/`/`obj/` locales al build).
- `ASPNETCORE_ENVIRONMENT=Development` es intencional: en `Program.cs`, Swagger y CORS solo se habilitan con `IsDevelopment()`. Queremos ambos en este MVP (Swagger para poder probar la API desplegada, CORS para que el frontend le pueda hablar). No es "ambiente de desarrollo" en el sentido de datos de prueba — la app corre igual en Release.
- El puerto no requiere configuración: el `Dockerfile` ya fija `ASPNETCORE_URLS=http://+:8080`, que coincide con el default de Cloud Run (8080).
- Al arrancar, el propio backend aplica las migraciones de EF Core pendientes y siembra los usuarios — mismo comportamiento que en local, sin pasos manuales.
- Guardá la **Service URL** que devuelve el comando — la necesitás para el paso 8 (CORS) y para desplegar el frontend.

## 7. Habilitar CORS para el dominio del frontend

Antes de desplegar el frontend necesitás saber su URL final. Como Cloud Run asigna URLs predecibles (`https://<servicio>-<project-number>.<region>.run.app`), podés desplegar el frontend una vez para obtener la URL y ajustar CORS después, o precalcularla. En `backend/RoomBooking/Program.cs`:

```csharp
options.AddPolicy(AngularDevCors, policy => policy
    .WithOrigins(
        "http://localhost:4200",
        "https://<tu-frontend>.run.app")
    .AllowAnyHeader()
    .AllowAnyMethod());
```

Si la URL del frontend cambia (por ejemplo, si borrás y recreás el servicio), hay que actualizar este origin y redesplegar el backend.

## 8. Desplegar el frontend

El build de Angular necesita saber, **en tiempo de build**, a qué backend pegarle — está hardcodeado en `frontend/roomBookingWeb/src/environments/environment.ts` (ver sección siguiente sobre por qué). Antes de desplegar, confirmá que ese archivo tenga la URL real del backend del paso 6.

```bash
gcloud run deploy roombooking-frontend \
  --source=frontend/roomBookingWeb \
  --region=southamerica-east1 \
  --project=<PROJECT_ID> \
  --allow-unauthenticated \
  --port=80
```

`--port=80` le dice a Cloud Run que el contenedor escucha en el puerto 80 (nginx), no en el 8080 default.

## Por qué no hay proxy nginx acá

La primera versión de este deploy reutilizaba el mismo patrón que local Docker Compose: `environment.ts` con `apiUrl: '/api'` (relativo), y el `nginx.conf` del frontend haciendo `proxy_pass` hacia la URL del backend — así el navegador ve todo como un solo origen, sin necesidad de CORS.

Eso **funciona perfecto en local** (contenedores en la misma red de Docker Compose), pero en Cloud Run falló de forma persistente: nginx no lograba conectarse de forma confiable al backend (otro servicio de Cloud Run), con cuelgues y `502`/`504` que sobrevivieron a varios intentos de ajuste (buffers, resolver DNS explícito, forzar IPv4). Todo apuntaba a una limitación de red entre dos servicios de Cloud Run comunicándose vía su URL pública, no a un error de configuración nuestro.

La solución fue arquitectónica: **el navegador le pega directo al backend**, y el backend habilita CORS para el origen del frontend. Esto simplificó todo (nginx del frontend hoy solo sirve archivos estáticos) al costo de que la URL del backend queda hardcodeada en el build de Angular — ver el punto siguiente sobre cómo esto convive con el desarrollo local.

## Cómo conviven el build local y el de producción

El mismo `Dockerfile` del frontend se usa para `docker compose build` (local) y para este deploy (producción), pero cada uno necesita apuntar a un backend distinto. Se resuelve con configuraciones de build de Angular:

- `ng build --configuration=production` (default, sin build-arg) → usa `environment.ts` → apunta al backend de Cloud Run. Es lo que corre este `gcloud run deploy`, sin flags extra.
- `ng build --configuration=production,docker` (pasado como build-arg `NG_BUILD_CONFIG` en `docker/docker-compose.yml`) → usa `environment.docker.ts` → apunta a `http://localhost:8080/api`.

Si el backend de producción cambia de URL, hay que actualizar `frontend/roomBookingWeb/src/environments/environment.ts` y volver a desplegar el frontend.

## Variables de entorno y secrets — tabla de referencia

| Nombre | Tipo | Servicio | Valor |
|---|---|---|---|
| `ConnectionStrings__DefaultConnection` | Secret (`db-connection-string`) | backend | Connection string de Neon, formato Npgsql |
| `Jwt__Key` | Secret (`jwt-key`) | backend | Clave aleatoria ≥256 bits, **distinta** a la de local |
| `Jwt__Issuer` / `Jwt__Audience` | Env var | backend | `RoomBooking` |
| `Jwt__ExpiryMinutes` | Env var | backend | `120` |
| `Groq__ApiKey` | Secret (`groq-api-key`) | backend | API key real de Groq |
| `Groq__Model` | Env var | backend | `llama-3.3-70b-versatile` |
| `ASPNETCORE_ENVIRONMENT` | Env var | backend | `Development` (habilita Swagger + CORS, ver paso 6) |

El frontend no tiene variables de entorno — su única configuración (`apiUrl`) se compila en build-time.

## Actualizar un servicio ya desplegado

Cualquier cambio de código: volver a correr el mismo `gcloud run deploy` del servicio correspondiente (pasos 6 u 8) — Cloud Build reconstruye la imagen y Cloud Run enruta el 100% del tráfico a la nueva revisión automáticamente, sin downtime perceptible.

## Troubleshooting

- **Login da `500` con `IDX10720` (key size too small)**: el `Jwt__Key` configurado es más corto que 256 bits. Regenerar con `openssl rand -base64 48` y actualizar el secret (`gcloud secrets versions add jwt-key --data-file=-`).
- **El frontend carga pero las llamadas a la API fallan por CORS**: confirmar que la URL exacta del frontend (con `https://`, sin `/` final) está en `WithOrigins(...)` en `Program.cs`, y que el backend fue redesplegado después de agregarla.
- **El deploy del backend falla en "Creating Revision" con `Permission denied on secret`**: falta el paso 5 (rol `secretmanager.secretAccessor` para la service account de Cloud Run).
- **`gcloud run deploy --source` sube carpetas `bin/`/`obj/` locales y tarda mucho**: falta `backend/.gcloudignore` (o `frontend/roomBookingWeb/.gcloudignore` para el frontend) — deberían existir en el repo; si no, copiar el contenido del `.dockerignore` correspondiente.
