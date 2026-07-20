# Dockerización de RoomBooking

Guía para levantar el stack completo de RoomBooking (frontend Angular + API .NET 10 + PostgreSQL) en Docker, sin necesidad de instalar Node ni el SDK de .NET localmente.

## Prerrequisitos

- Docker y Docker Compose instalados.
- Una API key de [Groq](https://console.groq.com/) (se usa para el chatbot).

## Primer arranque

1. Copiar la plantilla de variables de entorno:

   ```bash
   cp docker/.env.example docker/.env
   ```

2. Completar `docker/.env` con valores reales:
   - `JWT_KEY`: una clave aleatoria de al menos 32 bytes (256 bits) — por ejemplo `openssl rand -base64 48`. Si es más corta, el login falla con un `500` (`IDX10720`, key size too small).
   - `GROQ_API_KEY`: tu API key real de Groq.
   - El resto de las claves ya traen valores razonables por defecto (podés cambiarlas si querés).

3. Levantar todo:

   ```bash
   docker compose -f docker/docker-compose.yml up --build
   ```

### Qué pasa internamente

1. Se levanta el contenedor `postgres` (Postgres 16) y espera a estar `healthy`.
2. Se construye la imagen del backend (`backend/Dockerfile`, multi-stage: compila con el SDK de .NET 10 y corre con el runtime liviano `aspnet`).
3. Al arrancar, la propia app aplica las migraciones de EF Core pendientes contra la base (`Database.MigrateAsync()` en `Program.cs`) y siembra los usuarios de prueba (`IdentitySeeder`).
4. La API queda escuchando en `http://localhost:8080`, con Swagger UI en `http://localhost:8080/swagger`.
5. Se construye la imagen del frontend (`frontend/roomBookingWeb/Dockerfile`, multi-stage: compila la app Angular con Node 22 y la sirve con `nginx`).
6. El frontend queda disponible en **`http://localhost:4200`**.

### Cómo se conectan frontend y backend

El frontend Angular está compilado con `apiUrl: '/api'` (ruta relativa, ver `src/environments/environment.ts`) — no apunta a ningún host fijo. El `nginx.conf` del contenedor `frontend` hace de reverse proxy: sirve los archivos estáticos del build y reenvía todo lo que llega a `/api/*` hacia `http://backend:8080/api/*` (el nombre `backend` resuelve por la red interna de Docker Compose).

Por esto el navegador ve todo como un solo origen (`http://localhost:4200`) — no hace falta configurar CORS ni hardcodear la URL del backend en ningún lado.

## Apagar / limpiar

```bash
docker compose -f docker/docker-compose.yml down
```

Para además borrar los datos de Postgres (volumen `pgdata`):

```bash
docker compose -f docker/docker-compose.yml down -v
```

## Variables de entorno

Todas se definen en `docker/.env` (nunca se commitea; `docker/.env.example` es la plantilla versionada).

| Variable | Propósito | De dónde sale |
|---|---|---|
| `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | Credenciales del contenedor de Postgres | Las elegís vos; se usan también para armar la connection string del backend |
| `JWT_KEY` | Clave simétrica para firmar/validar los JWT emitidos por la API | Generar una propia, ej. `openssl rand -base64 48` |
| `JWT_ISSUER` / `JWT_AUDIENCE` | Issuer/audience del token JWT | Por defecto `RoomBooking` |
| `JWT_EXPIRY_MINUTES` | Minutos de expiración del token | Por defecto `120` |
| `GROQ_API_KEY` | API key para el cliente de chat contra Groq | [console.groq.com](https://console.groq.com/) |
| `GROQ_MODEL` | Modelo de Groq a usar | Por defecto `llama-3.3-70b-versatile` |

Estas variables llegan al backend vía `docker/docker-compose.yml` (servicio `backend`), que las mapea a la configuración de ASP.NET Core usando la convención de doble guion bajo (`Jwt__Key`, `Groq__ApiKey`, `ConnectionStrings__DefaultConnection`, etc.).

El **frontend no tiene variables de entorno ni secretos propios** — es una app Angular estática, sin `.env`. Su única configuración (`apiUrl`) se compila en build-time y ya apunta al proxy `/api` de nginx (ver arriba), así que no requiere nada en `docker/.env`.

## Seguridad

- `docker/.env` y `backend/RoomBooking/appsettings.Development.json` están en `.gitignore` — **nunca** se deben commitear con valores reales.
- `JWT_KEY` y `GROQ_API_KEY` son secretos: no los compartas fuera del equipo ni los pegues en tickets/chats públicos.

## Troubleshooting

- **El backend no arranca / falla al migrar**: confirmá que el contenedor `postgres` esté `healthy` (`docker compose ps`) y que las credenciales en `docker/.env` coincidan entre `POSTGRES_*` y lo que espera el backend (se arman automáticamente desde las mismas variables, así que no debería desalinearse).
- **Error de conexión con Groq / timeouts**: revisá que el contenedor tenga salida a internet hacia `api.groq.com` y que `GROQ_API_KEY` sea válida.
- **Cambios en el código no se reflejan**: hace falta reconstruir la imagen — `docker compose -f docker/docker-compose.yml up --build`.
- **El frontend carga pero las llamadas a `/api` fallan (errores 502/504 en la consola del navegador)**: confirmá que el contenedor `backend` esté `Up` (`docker compose ps`) y revisá sus logs (`docker compose logs backend`) — nginx solo reenvía, si el backend no está levantado la llamada falla.
- **Una ruta interna (ej. `/dashboard`) da 404 al refrescar el navegador**: revisar que `frontend/roomBookingWeb/nginx.conf` tenga el `try_files $uri $uri/ /index.html;` — es el fallback necesario para el router de Angular (SPA).
