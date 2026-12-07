# Despliegue

La Etapa A: el sitio contra el servidor de mocks, detrás de nginx y por HTTP. El compose real
(con el back) y el de producción (TLS, secretos) llegan en las etapas siguientes; la
estructura prevista está en
[01-estructura.md](../docs/architecture/01-estructura.md#8-webdeploy).

```sh
docker compose -f web/deploy/compose.mock.yaml up --build
```

El sitio queda en <http://localhost:8080>. Cómo configurarlo, ver los logs y abrirlo desde un
celular: [runbook](../docs/runbook.md).

| Archivo | Qué es |
| --- | --- |
| `compose.mock.yaml` | `nginx` (único puerto publicado), `frontend` (SSR) y `mock` |
| `docker/frontend.Dockerfile` | El sitio; `--build-arg CONFIGURATION=mock\|production` |
| `docker/mock.Dockerfile` | El servidor de mocks |
| `docker/nginx.Dockerfile` | La imagen de nginx sin privilegios, con los parches de Alpine |
| `nginx/` | Proxy, encabezados que no dependen del render y compresión |
| `.env.example` | Las variables, con su explicación |
| `smoke.ps1` | Levanta el compose y comprueba salud, encabezados y endurecimiento |
