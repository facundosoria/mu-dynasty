# 0006 · Todo corre en Docker; dominio y hosting se deciden después

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D6 del plan

## En dos frases

Cada parte de la web es una imagen de Docker y se levanta con un `compose`, sin atarse a un
proveedor. El dominio y el hosting se eligen más adelante y nada se publica sin pedido
explícito.

## Contexto y problema

Todavía no hay dominio ni servidor. El proyecto tiene que poder correrse en la máquina de un
entrevistador con un comando, y OpenMU ya se despliega con compose.

## Opciones consideradas

1. Imágenes y compose, neutros respecto del proveedor.
2. Una plataforma gestionada desde el día uno.

## Decisión

La opción 1: `compose.mock.yaml` (Etapa A), `compose.yaml` (Etapa B) y `compose.prod.yaml`
(Fase 8). Imágenes multi-stage, usuario sin root, sistema de archivos de solo lectura.

## Consecuencias

- **Bueno:** reproducible; la red interna separa lo público (nginx) del resto; entra en el
  compose de OpenMU.
- **Malo:** TLS, copias y actualizaciones quedan por resolver en la Fase 8; el dominio de
  los `type` de ProblemDetail es provisorio.

## Cómo se verifica

La CI levanta `compose.mock.yaml` y corre el e2e de humo contra él. Trivy escanea cada
imagen.
