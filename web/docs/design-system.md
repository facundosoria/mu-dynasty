# 05 · Sistema de diseño Umbra

Tokens, componentes de `shared/ui` y la regla de qué va en CSS y qué en un componente. Todo
sale del diseño aprobado: `Apertura.dc.html` (portada de escritorio) y `Umbra.dc.html` (tema
base). Lo que el diseño no muestra se deriva de estos tokens; no se inventan colores,
tamaños ni curvas nuevas.

---

## 1. Tokens

### 1.1 Cómo funcionan

- **Fuente:** `frontend/tokens/*.tokens.json`, en el formato DTCG (`$value`, `$type`).
- **Herramienta:** Style Dictionary 4. Genera `src/styles/tokens.generated.css` (propiedades
  en `:root`, dentro de `@layer tokens`) y `src/app/shared/ui/tokens.generated.ts`
  (constantes tipadas, para lo poco que TypeScript necesita: puntos de corte y duraciones).
- **Nombre:** la ruta del token con guiones y el prefijo `mu`:
  `color.text.default` → `--mu-color-text-default`.
- **Dos niveles:** *primitivos* (`color.palette.*`: el color en sí) y *semánticos*
  (`color.bg.*`, `color.text.*`, `color.border.*`, `color.accent.*`: para qué se usa). Los
  componentes usan **solo los semánticos**. Stylelint prohíbe `--mu-color-palette-*` y los
  colores literales fuera de `tokens/`.

### 1.2 Color: paleta (primitivos)

| Token | Valor | Origen en el diseño |
| --- | --- | --- |
| `color.palette.obsidian` | `#0b0912` | Fondo base |
| `color.palette.night` | `#110c1b` | Fondo de secciones, relleno del rombo del logo |
| `color.palette.abyss` | `#07050b` | Pie |
| `color.palette.ink` | `#171124` | Base de paneles (se usa con alfa) |
| `color.palette.violet-deep` | `#2a1a45` | Extremos de la barra de aviso |
| `color.palette.violet-mid` | `#4a2f78` | Centro de la barra de aviso |
| `color.palette.violet` | `#6b4fa0` | Tinte del hero, acento oscuro |
| `color.palette.amethyst-strong` | `#a688f5` | Base del degradado del botón principal |
| `color.palette.amethyst` | `#b79bff` | Acento principal, foco, bordes activos |
| `color.palette.amethyst-light` | `#c9b5ff` | Enlaces, íconos |
| `color.palette.amethyst-pale` | `#d6c6ff` | Tope del degradado del botón principal |
| `color.palette.rose` | `#c2456b` | Acento secundario (PvP, ancient, alertas) |
| `color.palette.rose-light` | `#e8a2b8` | Texto rosa sobre fondo oscuro, etiqueta «a confirmar» |
| `color.palette.white-violet` | `#f3efff` | Títulos |
| `color.palette.silver` | `#e6e8ec` | Eco del logo |
| `color.palette.mist-bright` | `#e6e1f2` | Texto de botones discretos |
| `color.palette.mist` | `#d8d3e6` | Texto |
| `color.palette.mist-body` | `#bfb7d4` | Párrafos |
| `color.palette.mist-soft` | `#a9a1c0` | Texto secundario, etiquetas |
| `color.palette.mist-dim` | `#8f88a6` | Texto del pie |
| `color.palette.green` | `#8fd19e` | Estado en línea |
| `color.palette.amber` | `#e6c27a` | Avisos (derivado; no está en el diseño, se mide en W2a) |

### 1.3 Color: semánticos

| Token | Valor | Uso |
| --- | --- | --- |
| `color.bg.page` | `{color.palette.obsidian}` | Fondo del sitio |
| `color.bg.section` | `{color.palette.night}` | Franjas alternadas |
| `color.bg.footer` | `{color.palette.abyss}` | Pie |
| `color.bg.header` | `rgb(11 9 18 / 0.85)` | Encabezado |
| `color.bg.surface` | `rgb(23 17 36 / 0.75)` | Tarjetas y paneles |
| `color.bg.surface-strong` | `rgb(23 17 36 / 0.78)` | Casillas de la cuenta regresiva |
| `color.bg.surface-quiet` | `rgb(23 17 36 / 0.7)` | Botones discretos |
| `color.bg.strip` | `rgb(17 12 27 / 0.9)` | Franja de datos clave |
| `color.bg.announcement` | `linear-gradient(90deg, #2a1a45, #4a2f78 50%, #2a1a45)` | Barra de aviso |
| `color.bg.action` | `linear-gradient(180deg, #d6c6ff, #a688f5)` | Botón principal |
| `color.bg.tag` | `{color.palette.rose-light}` | Etiqueta sólida |
| `color.text.heading` | `{color.palette.white-violet}` | Títulos y cifras |
| `color.text.default` | `{color.palette.mist}` | Texto general |
| `color.text.body` | `{color.palette.mist-body}` | Párrafos largos |
| `color.text.muted` | `{color.palette.mist-soft}` | Etiquetas, secundario |
| `color.text.dim` | `{color.palette.mist-dim}` | Pie |
| `color.text.link` | `{color.palette.amethyst-light}` | Enlaces |
| `color.text.link-hover` | `{color.palette.white-violet}` | Enlace con hover |
| `color.text.accent` | `{color.palette.amethyst}` | Sobretítulos |
| `color.text.rose` | `{color.palette.rose-light}` | ancient |
| `color.text.on-action` | `{color.palette.obsidian}` | Texto sobre el botón principal y la etiqueta |
| `color.text.success` | `{color.palette.green}` | En línea |
| `color.border.subtle` | `rgb(183 155 255 / 0.14)` | Divisores internos |
| `color.border.default` | `rgb(183 155 255 / 0.2)` | Tarjetas, encabezado (0.18 a 0.22 en el diseño; se unifica en 0.2) |
| `color.border.strong` | `rgb(183 155 255 / 0.28)` | Casillas de la cuenta regresiva y controles que se reconocen por su texto (botones discretos) |
| `color.border.control` | `rgb(183 155 255 / 0.52)` | Controles que se reconocen **por su borde**: casilla de verificación, filtro o interruptor apagado y cualquier control sin texto |
| `color.border.neutral` | `rgb(216 211 230 / 0.41)` | Botón de contorno |
| `color.border.active` | `{color.palette.amethyst}` | Botón con brillo, seleccionado |
| `color.border.rose` | `{color.palette.rose}` | Subrayado rosa |
| `color.focus.ring` | `{color.palette.amethyst}` | Contorno de foco |
| `color.glow.outer` | `rgb(183 155 255 / 0.3)` | Brillo exterior |
| `color.glow.inner` | `rgb(183 155 255 / 0.2)` | Brillo interior de botones |
| `color.glow.inner-soft` | `rgb(183 155 255 / 0.12)` | Brillo interior de casillas |
| `color.status.online` | `{color.palette.green}` | Punto de estado |
| `color.status.offline` | `{color.palette.rose}` | Punto de estado |
| `color.status.maintenance` | `{color.palette.amber}` | Punto de estado |
| `color.item.excellent` | `{color.palette.amethyst}` | Wiki: excellent |
| `color.item.ancient` | `{color.palette.rose-light}` | Wiki: ancient |

**Qué borde usar.** WCAG 1.4.11 (contraste no textual) pide 3:1 en lo que hace falta para
reconocer un control o su estado. Si lo único que muestra que ahí hay un control es el borde,
se usa `border.control`. Si el control ya se reconoce por su texto, o no es un control, se usa
`border.strong`, que queda como en el diseño (0,28) y no llega a 3:1 a propósito.

Los colores del arte del hero (fuego, aura verde y roja, rayos) no son tokens del sistema:
son parte de la ilustración y viven en `features/home/components/hero-scene/hero-scene.css`
como propiedades locales (`--hero-ember: #ffb27a`, etc.), copiadas del diseño.

### 1.4 Pares de contraste que se miden

`scripts/check-contrast.ts` falla si alguno de estos pares no llega al mínimo. W2a lo corre
y deja la tabla con el valor medido en `docs/design-system.md`.

| Texto | Fondo | Mínimo |
| --- | --- | --- |
| `text.default`, `text.body`, `text.muted`, `text.link`, `text.accent`, `text.rose`, `text.success` | `bg.page`, `bg.section` y `bg.surface` compuesto sobre `bg.page` | 4,5:1 |
| `text.dim` | `bg.footer` | 4,5:1 |
| `text.heading` | Los mismos fondos | 4,5:1 |
| `text.on-action` | `#a688f5` (el extremo más oscuro del degradado) y `bg.tag` | 4,5:1 |
| `text.heading` | `#2a1a45` y `#4a2f78` (barra de aviso) | 4,5:1 |
| `border.neutral`, `focus.ring` | `bg.page` | 3:1 |
| `border.control` | `bg.page`, `bg.section`, `bg.surface` y `bg.surface-quiet` compuestos sobre `bg.page`, y `bg.surface-quiet` sobre `bg.section` y sobre `bg.surface` | 3:1 |

`border.strong` no se mide: no identifica ningún control (§1.3).

Regla fija: **`palette.violet` (`#6b4fa0`) y `palette.rose` (`#c2456b`) nunca se usan para
texto.** Sobre obsidiana quedan por debajo de 4,5:1. Para texto rosa se usa `rose-light`.

Si un par no llega, W2a ajusta el valor semántico (no el primitivo) lo mínimo necesario, lo
anota en su informe y el orquestador se lo muestra al usuario.

### 1.5 Tipografía

| Token | Valor |
| --- | --- |
| `font.family.display` | `'Cormorant Unicase', 'Cormorant Garamond', Georgia, serif` |
| `font.family.body` | `'Josefin Sans', 'Segoe UI', system-ui, sans-serif` |
| `font.weight.light` | `300` |
| `font.weight.regular` | `400` |
| `font.weight.semibold` | `600` |
| `font.weight.display-medium` | `500` |
| `font.weight.display-bold` | `700` |

Escala fluida. El primer valor es el de 360 px de ancho; el último, el del diseño de
escritorio (1440 px). El `clamp()` se interpola entre 360 y 1440.

| Token | `clamp()` | Uso | En el diseño |
| --- | --- | --- | --- |
| `font.size.display-xl` | `clamp(4rem, 2.67rem + 5.93vw, 6.5rem)` | Día de la apertura | 104 px |
| `font.size.display-lg` | `clamp(2.5rem, 2.08rem + 1.85vw, 3.75rem)` | Título de hero interior | 60 px |
| `font.size.display-md` | `clamp(2.25rem, 1.83rem + 1.85vw, 3.25rem)` | Cifras de la cuenta regresiva | 52 px |
| `font.size.heading-lg` | `clamp(1.875rem, 1.58rem + 1.3vw, 2.75rem)` | `h2` de sección | 44 px |
| `font.size.heading-md` | `clamp(1.625rem, 1.33rem + 1.3vw, 2.5rem)` | Mes y año, `h1` de páginas interiores | 40 px |
| `font.size.heading-sm` | `clamp(1.375rem, 1.29rem + 0.37vw, 1.625rem)` | `h3`, cifras de datos clave | 26 px |
| `font.size.body-lg` | `clamp(1.0625rem, 1.02rem + 0.19vw, 1.1875rem)` | Bajada | 19 px |
| `font.size.body` | `clamp(1rem, 0.98rem + 0.09vw, 1.0625rem)` | Párrafos | 17 px |
| `font.size.ui` | `0.9375rem` | Botón principal, sobretítulo | 15 px |
| `font.size.ui-sm` | `0.875rem` | Menú, botones secundarios, pie | 14 px |
| `font.size.label` | `0.75rem` | Etiquetas en mayúsculas | 12 px |

| Token | Valor | Uso |
| --- | --- | --- |
| `font.line.tight` | `0.9` | Cifras grandes |
| `font.line.heading` | `1.1` | Títulos |
| `font.line.body` | `1.55` | Párrafos |
| `font.tracking.nav` | `0.08em` | Menú |
| `font.tracking.button` | `0.12em` | Botones |
| `font.tracking.label` | `0.18em` | Etiquetas |
| `font.tracking.eyebrow` | `0.34em` | Sobretítulo («Gran apertura») |

Reglas:

- Los títulos usan `font.family.display`; todo lo demás, `font.family.body`.
- **El peso 300 solo se usa en textos de 18 px o más** (plan §1). El diseño muestra los
  párrafos de 17 px con peso 300; en el sitio van con 400. Es la única diferencia a propósito
  con el lienzo y está anotada en el informe.
- Cifras con `font-variant-numeric: tabular-nums`.
- Mayúsculas por CSS (`text-transform`), nunca escritas en el texto.
- Fuentes propias en `public/fonts/`, `woff2` con subset latino: Cormorant Unicase 500 y
  700, Josefin Sans 300, 400 y 600. `font-display: swap`. Se precarga solo Cormorant
  Unicase 700. Cinzel Decorative y Marcellus SC **no se cargan**: el logo final tiene el
  texto pasado a curvas.
- Cada `@font-face` declara `size-adjust` y `ascent-override` contra su fuente de respaldo,
  para que el cambio de fuente no mueva el layout.

### 1.6 Espacio y medidas

Base de 4 px. Tokens `space.1` a `space.24`:

| Token | Valor | Token | Valor |
| --- | --- | --- | --- |
| `space.1` | `0.25rem` (4) | `space.8` | `2rem` (32) |
| `space.2` | `0.5rem` (8) | `space.10` | `2.5rem` (40) |
| `space.3` | `0.75rem` (12) | `space.12` | `3rem` (48) |
| `space.4` | `1rem` (16) | `space.14` | `3.5rem` (56) |
| `space.5` | `1.25rem` (20) | `space.16` | `4rem` (64) |
| `space.6` | `1.5rem` (24) | `space.20` | `5rem` (80) |
| `space.7` | `1.75rem` (28) | `space.24` | `6rem` (96) |

| Token | Valor | Uso |
| --- | --- | --- |
| `size.gutter` | `clamp(1rem, 0.33rem + 2.96vw, 4rem)` | Margen lateral de la página (16 px a 64 px) |
| `size.content` | `82rem` (1312 px) | Ancho máximo del contenido |
| `size.prose` | `44rem` | Ancho máximo de texto corrido |
| `size.header` | `4.75rem` (76 px) | Alto del encabezado |
| `size.announcement` | `2.5rem` (40 px) | Alto de la barra de aviso |
| `size.bottom-bar` | `3.75rem` (60 px) | Alto de la barra fija inferior |
| `size.touch` | `2.75rem` (44 px) | Objetivo de toque mínimo |
| `size.hero` | `clamp(35rem, 100dvh - 7.25rem, 50rem)` | Alto del hero de la portada (800 px en el diseño) |
| `size.section-gap` | `clamp(2.5rem, 1.83rem + 2.96vw, 5rem)` | Separación entre secciones |

Puntos de corte, solo para el layout de la **página** (los componentes usan container
queries): `breakpoint.sm` 480 px, `breakpoint.md` 768 px, `breakpoint.lg` 1024 px,
`breakpoint.xl` 1440 px, `breakpoint.2xl` 1920 px. Como las media queries no aceptan
propiedades personalizadas, se generan como `@custom-media` (`--mu-md`, `--mu-lg`…) y se
resuelven con Lightning CSS, que ya usa el build de Angular.

### 1.7 Forma

Umbra no tiene esquinas redondeadas. La forma sale de cortes diagonales con `clip-path`.

| Token | Valor | Uso |
| --- | --- | --- |
| `shape.cut.sm` | `0.625rem` (10 px) | Botón con brillo |
| `shape.cut.md` | `0.75rem` (12 px) | Botón principal |
| `shape.cut.lg` | `0.875rem` (14 px) | Casilla de la cuenta regresiva |
| `shape.cut.xl` | `1.125rem` (18 px) | Tarjeta |
| `shape.border` | `1px` | Todos los bordes |
| `shape.focus.width` | `2px` | Contorno de foco |
| `shape.focus.offset` | `3px` | Separación del foco |

Las tres siluetas se definen una vez en `styles/utilities.css`, parametrizadas con `--cut`:

```css
@layer utilities {
  /* Paralelogramo: botones */
  .mu-cut-slant { clip-path: polygon(var(--cut) 0, 100% 0, calc(100% - var(--cut)) 100%, 0 100%); }
  /* Esquina superior derecha: tarjetas */
  .mu-cut-corner { clip-path: polygon(0 0, calc(100% - var(--cut)) 0, 100% var(--cut), 100% 100%, 0 100%); }
  /* Dos esquinas opuestas: casillas */
  .mu-cut-facet { clip-path: polygon(0 0, calc(100% - var(--cut)) 0, 100% var(--cut), 100% 100%, var(--cut) 100%, 0 calc(100% - var(--cut))); }
}
```

Dos consecuencias de `clip-path` que hay que respetar:

1. Recorta el brillo exterior y el contorno de foco. Por eso el foco de un elemento con
   corte se dibuja en un envoltorio (`:focus-visible` sobre el `a` o `button`, corte en un
   `span` interior), y el brillo se resuelve con `inset`.
2. El borde de un elemento recortado no sigue el corte. Las tarjetas dibujan el tramo
   diagonal con un pseudo-elemento (`linear-gradient` de 1 px), una sola vez, en `mu-card`.

### 1.8 Brillos y capas

| Token | Valor |
| --- | --- |
| `glow.button` | `0 0 16px {color.glow.outer}, inset 0 0 10px {color.glow.inner}` |
| `glow.cell` | `inset 0 0 22px {color.glow.inner-soft}` |
| `glow.hover` | `inset 0 0 14px {color.glow.inner}` |

| Token | Valor | Uso |
| --- | --- | --- |
| `layer.base` | `0` | Contenido |
| `layer.raised` | `1` | Franja que se monta sobre el hero |
| `layer.sticky` | `100` | Encabezado, barra inferior |
| `layer.overlay` | `200` | Cajón, diálogo, paleta |
| `layer.toast` | `300` | Avisos |

Los tokens de movimiento están en `02-frontend.md` §7.2.

---

## 2. CSS: arquitectura

### 2.1 Capas

`styles/main.css` declara el orden una sola vez:

```css
@layer tokens, reset, base, motion, components, utilities;
```

| Capa | Contenido | Dónde |
| --- | --- | --- |
| `tokens` | Propiedades personalizadas | `tokens.generated.css` |
| `reset` | Normalización mínima | `reset.css` |
| `base` | Tipografía de elementos, enlaces, foco, `@font-face` | `base.css`, `fonts.css` |
| `motion` | Keyframes, clases de entrada y salida, movimiento reducido | `motion.css` |
| `components` | Estilos de cada componente | El `.css` de cada componente |
| `utilities` | Clases de una sola función | `utilities.css` |

Los estilos de cada componente van dentro de `@layer components { … }` en su propio archivo,
con el encapsulado por defecto de Angular. Así una utilidad siempre le gana a un componente
sin `!important`.

Con movimiento reducido, `motion.css` apaga todas las animaciones salvo las de un elemento
marcado con `data-motion="state"`: las que solo expresan estado (`visibility` y `opacity` en
un paso, sin desplazar nada), como la de `mu-back-to-top` (`02-frontend.md` §7.4).

### 2.2 Qué va en CSS y qué en un componente

| Va en CSS (clase o elemento) | Va en un componente |
| --- | --- |
| Estilos de texto: `.mu-eyebrow`, `.mu-label`, `.mu-display`, `.mu-prose` | Lo que tiene comportamiento, estado o ARIA propio |
| Siluetas: `.mu-cut-slant`, `.mu-cut-corner`, `.mu-cut-facet` | Lo que tiene estructura interna repetida (tarjeta, campo, casilla) |
| Layout: `.mu-container`, `.mu-stack`, `.mu-cluster`, `.mu-grid-auto` | Lo que necesita proyección de contenido con variantes |
| Accesibilidad: `.mu-sr-only`, `.mu-skip-link` | |
| Revelado: `.mu-reveal`; solo animado: `.mu-motion-only` | |
| Elementos nativos con estilo: `table[muTable]`, `input[muInput]`, `a[mu-link]` (directivas sin plantilla) | |

Regla práctica: **si no tiene plantilla propia, no es un componente.** Un botón es un
`<button mu-button>` (selector de atributo sobre el elemento nativo), no un `<mu-button>`
que envuelve otro botón: se conserva la semántica nativa y no se reexpone cada atributo.

### 2.3 Utilidades de layout

| Clase | Qué hace |
| --- | --- |
| `.mu-container` | Centra, limita a `size.content` y aplica `size.gutter` más las áreas seguras laterales |
| `.mu-stack` | Columna con separación `--stack-gap` (por defecto `space.4`) |
| `.mu-cluster` | Fila que envuelve, con `--cluster-gap` |
| `.mu-grid-auto` | Grilla `repeat(auto-fit, minmax(var(--grid-min, 18rem), 1fr))` |
| `.mu-section` | Separación vertical `size.section-gap` |

No hay más utilidades de espaciado ni de color: no es un Tailwind casero. Un componente que
necesita un margen lo declara con un token en su propio CSS.

### 2.4 Responsive

- Los componentes se adaptan con **container queries** (`container-type: inline-size` en su
  envoltorio), no con el ancho de la pantalla. Una tarjeta se ve bien en la portada, en la
  wiki y en una columna lateral con el mismo CSS.
- La página usa los `@custom-media` de §1.6 solo para decidir cuántas columnas hay y qué
  barras se muestran.
- Alturas con `dvh`; áreas seguras con `env(safe-area-inset-*)`.
- Efectos de puntero dentro de `@media (hover: hover)`.
- Sin desplazamiento horizontal desde 320 px.

El diseño de celular y tablet todavía no está aprobado. Existen dos tableros provisorios
(`AperturaCelular.dc.html` y `AperturaTablet.dc.html`): sirven como referencia de orden y
densidad, no como diseño final. Con las reglas de arriba, cuando llegue el diseño definitivo
se ajustan valores, no estructura.

### 2.5 Reglas de Stylelint

`stylelint-config-standard` más: sin colores literales (`color-no-hex`,
`function-disallowed-list: [rgb, rgba, hsl]`) fuera de `tokens/` y de `hero-scene.css`; sin
`!important` fuera de la capa `motion`; sin `z-index` literales; sin `px` en `font-size`;
sin `transition: all`; `declaration-property-value-disallowed-list` para `outline: none`.

---

## 3. Inventario de componentes de `shared/ui`

Convenciones de API:

- Selector con prefijo `mu`. Clases sin sufijo `Component` (`Button`, `Card`).
- Entradas con `input()`, salidas con `output()`, doble enlace con `model()`.
- Variantes como uniones de literales (`'primary' | 'outline'`), nunca booleanos que se
  excluyen entre sí.
- El host lleva las clases de estado (`host: { '[class.is-loading]': 'loading()' }`); no hay
  `ngClass`.
- Todos son `OnPush` (por defecto en Angular 22) y funcionan en el SSR.
- Cada uno tiene: prueba unitaria, sección en `/_kit` con todos sus estados y captura de
  referencia.

Estados que se muestran en `/_kit` cuando aplican: normal, hover, foco, presionado,
deshabilitado, cargando, error, vacío.

### 3.1 Primitivos (unidad W2a)

| Componente | Selector | Entradas | Salidas / proyección | Notas del diseño |
| --- | --- | --- | --- | --- |
| `Button` | `button[mu-button]`, `a[mu-button]` | `variant: 'primary' \| 'glow' \| 'outline' \| 'quiet'` (por defecto `'primary'`); `size: 'sm' \| 'md' \| 'lg'` (`'md'`); `loading: boolean`; `block: boolean` | Contenido; `<mu-icon>` opcional adelante | `primary`: degradado `bg.action`, texto `on-action`, corte `slant` de 12 px, 15 px / 0.12em. `glow`: borde `active` + `glow.button`, corte `slant` de 10 px (el «Crear cuenta» del encabezado). `outline`: borde `neutral`, sin corte. `quiet`: fondo `surface-quiet`, borde `strong`, 44 px de alto (accesos rápidos). Presionado: baja 1 px. `loading` pone `aria-busy` y bloquea el clic sin cambiar el ancho |
| `Link` | `a[mu-link]` | `variant: 'default' \| 'nav' \| 'accent' \| 'rose' \| 'muted'`; `external: boolean` | Contenido | `nav`: mayúsculas, 14 px, `muted` y `heading` cuando `aria-current="page"`. `accent`: mayúsculas 15 px (los «Ver todas»). `rose`: texto `text.rose` con subrayado `border.rose`. `external` agrega `rel` y `target` y un ícono |
| `Icon` | `mu-icon` | `name: IconName` (obligatorio); `size: 'sm' \| 'md' \| 'lg'` (16, 20, 24 px) | — | SVG en línea, trazo de 1,8, `currentColor`, `aria-hidden`. Los trazos están en `icon/icons.ts`, un mapa tipado; `IconName` es la unión de sus claves |
| `Logo` | `mu-logo` | `variant: 'full' \| 'horizontal' \| 'emblem' \| 'mono'`; `animated: boolean` | — | SVG en línea de `arte/logo/`. `animated` activa el aura y el aleteo (`flapL`, `flapR`, 6 s) |
| `Card` | `mu-card` | `tone: 'amethyst' \| 'rose'`; `eyebrow: string \| null`; `href: string \| null` | `[muCardTitle]`, contenido, `[muCardFooter]` | Fondo `surface`, borde `default`, corte `corner` de 18 px, relleno `space.6`. Con `href`, toda la tarjeta es un enlace (un solo `<a>` que cubre la tarjeta) y tiene hover con `glow.hover` |
| `Panel` | `mu-panel` | `padding: 'sm' \| 'md' \| 'lg'`; `tone: 'surface' \| 'strip'` | Contenido | Superficie rectangular con borde, sin corte |
| `Badge` | `mu-badge` | `tone: 'amethyst' \| 'rose' \| 'neutral' \| 'success' \| 'warning'`; `solid: boolean` | Contenido | `solid` + `rose` es la etiqueta «Fecha de ejemplo · a confirmar» |
| `Chip` | `button[mu-chip]` | `selected: boolean` (`model`) | Contenido | Filtro que se activa; `aria-pressed`. Apagado, borde `control`; encendido, `active` |
| `Stat` | `mu-stat` | `label: string`; `value: string` | — | Etiqueta 12 px en mayúsculas + cifra `heading-sm` |
| `StatStrip` | `mu-stat-strip` | `label: string` (nombre accesible) | `<mu-stat>` | Franja `bg.strip` con divisores `border.subtle`; columnas automáticas por container query (5, 3 o 2) |
| `SectionHeader` | `mu-section-header` | `title: string`; `level: 2 \| 3` (`2`) | `[muSectionAction]` (enlace a la derecha) | Título `heading-lg` peso 500; en angosto, la acción baja debajo |
| `Countdown` | `mu-countdown` | `remaining: CountdownParts`; `label: string`; `size: 'md' \| 'lg'` | — | Cuatro casillas con corte `facet` de 14 px. Ver `02-frontend.md` §7.6 |
| `RollingDigit` | `mu-rolling-digit` | `value: string` | — | Uso interno de `Countdown` |
| `Skeleton` | `mu-skeleton` | `shape: 'text' \| 'block' \| 'circle'`; `lines: number` | — | Brillo que se desplaza; quieto con movimiento reducido. `aria-hidden`. El tamaño lo fija quien lo usa desde su CSS, con `--skeleton-inline-size` y `--skeleton-block-size` (sin estilos en línea) |
| `AsyncView` | `mu-async-view` | `state: ViewState<T>` | `(retry)`; plantillas `muReady`, `muLoading`, `muEmpty`, `muError`, `muOffline` | Ver `02-frontend.md` §5.2. Envuelve la región en `aria-busy` |
| `EmptyState` | `mu-empty-state` | `title: string`; `icon: IconName` | Contenido (qué hacer) | |
| `ErrorState` | `mu-error-state` | `title: string`; `action: string | null`; `supportCode: string | null`; `offline: boolean` | `(retry)` | Recibe los textos ya resueltos (no conoce `core`). Muestra el código de soporte (`traceId`) |
| `Alert` | `mu-alert` | `tone: 'info' \| 'success' \| 'warning' \| 'danger'`; `title: string \| null` | Contenido | `role="alert"` en `danger`, `role="status"` en el resto |
| `RichText` | `mu-rich-text` | `html: string` | — | Único lugar con `[innerHTML]`. Aplica `.mu-prose` y enruta por el `Router` los clics en enlaces internos |
| `Picture` | `mu-picture` | `name: string`; `alt: string`; `sizes: string`; `priority: boolean`; `width`, `height` | — | Genera `<picture>` AVIF + WebP con los anchos 640, 1280, 1920 y 2560 |
| `ZonedTime` | `mu-zoned-time` | `instant: string` (ISO); `timeZone: string`; `zoneLabel: string`; `showDate: boolean` | — | Muestra la hora en la zona dada («21:00 hora de Argentina») y, después de hidratar, agrega la del jugador («· 19:00 en tu zona») en un espacio ya reservado. Es el único lugar que resuelve la doble zona horaria |
| `Ornament` | `mu-ornament` | `variant: 'diamond' \| 'line'` | — | Separador decorativo (◆); `aria-hidden` |

`CountdownParts` (en `shared/util`): `{ days: number; hours: number; minutes: number; seconds: number }`.

Íconos iniciales (`IconName`): `download`, `discord`, `whatsapp`, `calendar`, `close`,
`menu`, `search`, `chevron-down`, `chevron-right`, `arrow-up`, `copy`, `check`, `external`,
`alert`, `info`, `clock`, `scroll`, `shield`, `sword`, `crown`, `users`, `offline`,
`refresh`, `eye`, `eye-off`, `filter`, `share`, `heart`. Los tres primeros se copian tal cual
del diseño aprobado; el resto se dibuja con el mismo trazo.

### 3.2 Controles (unidad W2d)

| Componente | Selector | Entradas | Salidas / proyección | Notas |
| --- | --- | --- | --- | --- |
| `Field` | `mu-field` | `label: string`; `hint: string \| null`; `error: string \| null`; `required: boolean` | El control | Genera los `id`, `for` y `aria-describedby`. El error va debajo con ícono, no solo con color |
| `Input` | `input[muInput]`, `textarea[muInput]` | `invalid: boolean` | — | Directiva sin plantilla. 44 px de alto |
| `PasswordInput` | `mu-password-input` | `autocomplete: 'new-password' \| 'current-password'`; valor con `model` | — | Botón mostrar u ocultar con `aria-pressed` |
| `StrengthMeter` | `mu-strength-meter` | `score: 0 \| 1 \| 2 \| 3 \| 4`; `label: string` | — | Cuatro tramos y texto; no depende del color |
| `Checkbox` | `mu-checkbox` | Valor con `model`; `invalid: boolean` | Etiqueta proyectada | `input` nativo con estilo. El borde de la casilla es `border.control` |
| `Select` | `select[muSelect]` | — | — | Nativo con estilo |
| `SearchInput` | `mu-search-input` | `placeholder: string`; `label: string`; valor con `model`; `debounce: number` (ms) | `(search)` | Con botón de limpiar |
| `Slider` | `input[type=range][muSlider]` | — | — | Para el simulador de la wiki |
| `Toggle` | `button[mu-toggle]` | `pressed` con `model` | Contenido | `aria-pressed`. Apagado, el borde es `border.control`; encendido, `border.active` y el rombo relleno |
| `Tabs` | `mu-tabs`, `mu-tab` | `selected: string` con `model`; en `mu-tab`: `value`, `label` | Contenido de cada pestaña | Patrón de pestañas de ARIA, flechas para moverse |
| `Disclosure` | `mu-disclosure` | `summary: string`; `open` con `model`; `group: string \| null` | Contenido | `<details>` nativo; `group` usa el atributo `name` para que se abra uno a la vez |
| `Toc` | `mu-toc` | `entries: TocEntry[]`; `label: string` | — | Índice lateral con seguimiento del scroll (`IntersectionObserver`) y `aria-current` |
| `Table` | `table[muTable]` | `density: 'comfortable' \| 'compact'` | — | Directiva. El envoltorio `.mu-table-wrap` permite scroll horizontal accesible |
| `Pagination` | `mu-pagination` | `page: number`; `totalPages: number`; `label: string` | `(pageChange)` | `<nav>` con anterior, siguiente y páginas |
| `LoadMore` | `mu-load-more` | `loading: boolean`; `hasMore: boolean` | `(more)` | Botón; anuncia cuántos se cargaron |
| `Dialog` | `MuDialog` (servicio) | — | — | Envuelve CDK Dialog con el estilo Umbra |
| `Drawer` | `mu-drawer` | `open` con `model`; `side: 'start' \| 'end'`; `label: string` | Contenido | Cajón con foco atrapado y `Esc` |
| `ToastOutlet` + `ToastService` | `mu-toast-outlet` | — | `show(message, tone)` | Región `aria-live="polite"` |
| `CopyButton` | `button[muCopy]` | `muCopy: string` (el valor) | `(copied)` | Usa `ClipboardService`; confirma con toast |
| `Breadcrumbs` | `mu-breadcrumbs` | `items: { label: string; href: string \| null }[]` | — | `<nav aria-label>` con `aria-current` |
| `BackToTop` | `mu-back-to-top` | — | — | Aparece después de dos pantallas de scroll |

### 3.3 Lo que no es de `shared/ui`

| Pieza | Capa | Por qué |
| --- | --- | --- |
| Tarjeta de noticia, fila de ranking, insignia de clase, escudo de guild, próximo evento, ícono de item, botones de comunidad, cuenta regresiva de apertura | `widgets/` | Conocen el dominio |
| Encabezado, pie, barra de aviso, barra inferior | `layout/` | Son la cáscara |
| Escena del hero, podio del ranking, gráfico de la wiki | La feature | Los usa una sola página |

### 3.4 `/_kit`

Ruta de desarrollo que muestra todos los tokens y componentes. Cada unidad agrega sus
secciones en `features/kit/sections/` y las registra en `kit.sections.ts`. Es lo que se
captura para las pruebas visuales del sistema de diseño (1440 px y 390 px) y lo que revisa
axe. No se incluye en el build de producción.

---

## 4. Logo y arte

- El logo va siempre como SVG en línea (componente `Logo`), nunca como imagen con
  `mix-blend-mode`. Los SVG salen de `arte/logo/`: `mu-dynasty-logo.svg` (`full`),
  `mu-dynasty-logo-horizontal.svg` (`horizontal`), `mu-dynasty-emblema.svg` (`emblem`),
  `mu-dynasty-mono.svg` (`mono`) y `mu-dynasty-favicon.svg`.
- Los degradados del logo usan `id` de SVG. Como puede haber dos logos en la misma página,
  el componente genera los `id` con un sufijo único.
- En el encabezado: `emblem` en la portada y `horizontal` en el resto.
- Arte del hero: `arte/fondo-tormenta-sin-firma.jpg` (2000 × 1125, arte del usuario) y
  `arte/alas/alas-textura.webp`. W4a los convierte a AVIF y WebP en los anchos de §3.1
  (`Picture`). El fondo mide 2000 px: en pantallas de 2560 px se estira un 28 %. Hace falta
  el original a mayor resolución (riesgo anotado en el informe).
- Solo se versiona arte propio o con licencia. Las referencias de terceros no entran al repo.

---

## 5. Contraste medido

Medido con `npm run contrast` (`frontend/scripts/check-contrast.ts`), que compone los colores
con alfa sobre su fondo. Corre dentro de `npm run verify` y falla si algún par no llega.
`--table` imprime la tabla; una prueba exige que sea la de este documento.

Son 53 pares: primero los de §1.4 y después las combinaciones que agregan los componentes
de `shared/ui`. Todos llegan a su mínimo.

| Texto o borde | Fondo | Medido | Mínimo | Resultado |
| --- | --- | --- | --- | --- |
| `text.default` | `bg.page` | 13.54:1 | 4.5:1 | Pasa |
| `text.default` | `bg.section` | 13.17:1 | 4.5:1 | Pasa |
| `text.default` | `bg.page` + `bg.surface` | 12.86:1 | 4.5:1 | Pasa |
| `text.body` | `bg.page` | 10.30:1 | 4.5:1 | Pasa |
| `text.body` | `bg.section` | 10.02:1 | 4.5:1 | Pasa |
| `text.body` | `bg.page` + `bg.surface` | 9.78:1 | 4.5:1 | Pasa |
| `text.muted` | `bg.page` | 8.05:1 | 4.5:1 | Pasa |
| `text.muted` | `bg.section` | 7.82:1 | 4.5:1 | Pasa |
| `text.muted` | `bg.page` + `bg.surface` | 7.64:1 | 4.5:1 | Pasa |
| `text.link` | `bg.page` | 10.86:1 | 4.5:1 | Pasa |
| `text.link` | `bg.section` | 10.56:1 | 4.5:1 | Pasa |
| `text.link` | `bg.page` + `bg.surface` | 10.32:1 | 4.5:1 | Pasa |
| `text.accent` | `bg.page` | 8.61:1 | 4.5:1 | Pasa |
| `text.accent` | `bg.section` | 8.37:1 | 4.5:1 | Pasa |
| `text.accent` | `bg.page` + `bg.surface` | 8.18:1 | 4.5:1 | Pasa |
| `text.rose` | `bg.page` | 9.69:1 | 4.5:1 | Pasa |
| `text.rose` | `bg.section` | 9.42:1 | 4.5:1 | Pasa |
| `text.rose` | `bg.page` + `bg.surface` | 9.20:1 | 4.5:1 | Pasa |
| `text.success` | `bg.page` | 11.09:1 | 4.5:1 | Pasa |
| `text.success` | `bg.section` | 10.79:1 | 4.5:1 | Pasa |
| `text.success` | `bg.page` + `bg.surface` | 10.53:1 | 4.5:1 | Pasa |
| `text.dim` | `bg.footer` | 6.03:1 | 4.5:1 | Pasa |
| `text.heading` | `bg.page` | 17.51:1 | 4.5:1 | Pasa |
| `text.heading` | `bg.section` | 17.03:1 | 4.5:1 | Pasa |
| `text.heading` | `bg.page` + `bg.surface` | 16.63:1 | 4.5:1 | Pasa |
| `text.on-action` | `#a688f5` | 7.03:1 | 4.5:1 | Pasa |
| `text.on-action` | `bg.tag` | 9.69:1 | 4.5:1 | Pasa |
| `text.heading` | `#2a1a45` | 13.96:1 | 4.5:1 | Pasa |
| `text.heading` | `#4a2f78` | 9.45:1 | 4.5:1 | Pasa |
| `border.neutral` | `bg.page` | 3.03:1 | 3:1 | Pasa |
| `focus.ring` | `bg.page` | 8.61:1 | 3:1 | Pasa |
| `border.control` | `bg.page` | 3.04:1 | 3:1 | Pasa |
| `border.control` | `bg.section` | 3.05:1 | 3:1 | Pasa |
| `border.control` | `bg.page` + `bg.surface` | 3.05:1 | 3:1 | Pasa |
| `border.control` | `bg.page` + `bg.surface-quiet` | 3.05:1 | 3:1 | Pasa |
| `text.heading` | `bg.page` + `bg.surface-quiet` | 16.70:1 | 4.5:1 | Pasa |
| `text.default` | `bg.page` + `bg.surface-quiet` | 12.91:1 | 4.5:1 | Pasa |
| `text.link` | `bg.page` + `bg.surface-quiet` | 10.36:1 | 4.5:1 | Pasa |
| `text.heading` | `bg.page` + `bg.surface-strong` | 16.59:1 | 4.5:1 | Pasa |
| `text.muted` | `bg.page` + `bg.surface-strong` | 7.62:1 | 4.5:1 | Pasa |
| `text.heading` | `bg.page` + `bg.strip` | 17.08:1 | 4.5:1 | Pasa |
| `text.muted` | `bg.page` + `bg.strip` | 7.85:1 | 4.5:1 | Pasa |
| `status.maintenance` | `bg.page` | 11.64:1 | 4.5:1 | Pasa |
| `status.maintenance` | `bg.section` | 11.32:1 | 4.5:1 | Pasa |
| `status.maintenance` | `bg.page` + `bg.surface` | 11.05:1 | 4.5:1 | Pasa |
| `text.on-action` | `border.active` | 8.61:1 | 4.5:1 | Pasa |
| `text.on-action` | `text.default` | 13.54:1 | 4.5:1 | Pasa |
| `text.on-action` | `text.success` | 11.09:1 | 4.5:1 | Pasa |
| `text.on-action` | `status.maintenance` | 11.64:1 | 4.5:1 | Pasa |
| `border.active` | `bg.page` | 8.61:1 | 3:1 | Pasa |
| `border.rose` | `bg.page` | 4.10:1 | 3:1 | Pasa |
| `border.control` | `bg.section` + `bg.surface-quiet` | 3.05:1 | 3:1 | Pasa |
| `border.control` | `bg.page` + `bg.surface` + `bg.surface-quiet` | 3.05:1 | 3:1 | Pasa |
