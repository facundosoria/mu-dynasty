# Contenido editorial

Única fuente de las noticias, las páginas y las preguntas frecuentes. En la Etapa A la lee el
servidor de mocks (`frontend/mocks/content.ts`); en la Etapa B, el módulo `content` del back.
Nadie copia estos textos a fixtures ni a plantillas.

## Archivos

| Qué | Archivo |
| --- | --- |
| Noticias | `noticias/<fecha>-<slug>.md` |
| Páginas | `paginas/sistema.md`, `reglas.md`, `terminos.md`, `privacidad.md` |
| Preguntas frecuentes | `faq.yaml` |

## Encabezado de una noticia

Bloque YAML entre líneas `---` al principio del archivo.

| Campo | Obligatorio | Contenido |
| --- | --- | --- |
| `title` | Sí | Título, 120 caracteres como máximo |
| `slug` | Sí | Minúsculas, números y guiones |
| `date` | Sí | `2026-12-01` o `2026-12-01T15:00:00Z` (UTC) |
| `category` | Sí | `novedades`, `eventos`, `mantenimiento` o `parches` |
| `excerpt` | Sí | Bajada, 240 caracteres como máximo |
| `cover` | No | Ruta de la portada, imagen de 1280 × 720 |
| `coverAlt` | Con `cover` | Texto alternativo |
| `featured` | No | `true` para destacarla |
| `ctaLabel`, `ctaHref` | No | Botón del final; van los dos. Etiqueta de 40 caracteres como máximo |

## Páginas y preguntas

- Una página lleva `title` y `updatedAt` en el encabezado.
- `faq.yaml` es una lista de objetos con `id`, `topic` (`general`, `descargas`, `cuentas` o
  `soporte`), `question`, `answer` (Markdown) y `featured` (opcional).

## Sintaxis admitida

Markdown, con la lista de etiquetas permitidas de
[04-contrato.md §6](../docs/architecture/04-contrato.md#6-html-dentro-del-contrato). Los
enlaces y las imágenes solo aceptan rutas internas (`/…`) o `https://`.

- Enlace a un item de la wiki: `[[item:8-1]]` o `[[item:8-1|Dragon Armor]]`.
- Aviso: una cita que empieza con `[!NOTE]`, `[!WARNING]` o `[!TIP]`.

  ```markdown
  > [!WARNING]
  > El servidor se reinicia a las 10.
  ```
- Los títulos `##` y `###` forman el índice de la página.
