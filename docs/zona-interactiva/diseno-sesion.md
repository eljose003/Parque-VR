# Diseño de la sesión del Modo 1

Este documento define qué ocurre en una sesión de la zona interactiva y con qué elementos, para construir las tarjetas #7 a #16 sobre una base común. Corresponde a la tarjeta [#5](https://github.com/eljose003/Parque-VR/issues/5).

**Estado:** borrador para validar con el grupo.

| Tipo | Qué incluye |
|---|---|
| Decidido | Duración de 9 min sin contar pre y post: entrada y cierre de 45 s, y fases de 1:15 min. Las mediciones pre y post se registran en la companion app. |
| Propuesta | Tiempos de cada fase, colores de flores, niveles de la escalera y reglas para subir o bajar de nivel. |
| Pendiente | Lo listado en [Decisiones abiertas](#decisiones-abiertas). |

No hay indicaciones clínicas de COANIQUEM detrás de los tiempos ni de los niveles. Son valores de partida que hay que validar con el equipo clínico y ajustar después de las pruebas internas (#15 y #16).

## Resumen de la sesión

1. Pre sesión en la companion app, sin visor.
2. Preparación en VR: selección del brazo afectado y calibración.
3. Entrada: passthrough y apertura gradual hacia el parque.
4. Etapa 1 (modo espejo), etapa 2 (brazo propio) y etapa 3 (movimiento atenuado). Cada etapa tiene una fase activa y una fase tranquila.
5. Cierre: el parque se desvanece y vuelve el passthrough.
6. Post sesión en la companion app, sin visor.

La zona segura se puede activar desde cualquier estado de los pasos 3 a 5 (ver [Zona segura](#enganche-con-la-zona-segura)).

## Guion

### Flujo de sesión

```mermaid
stateDiagram-v2
    [*] --> PreSesion
    PreSesion --> Preparacion: terapeuta inicia la sesión
    Preparacion --> Entrada: brazo calibrado
    Entrada --> Etapa1

    state Etapa1 {
        [*] --> Activa1
        Activa1 --> Tranquila1
        Tranquila1 --> [*]
    }
    Etapa1 --> Etapa2

    state Etapa2 {
        [*] --> Activa2
        Activa2 --> Tranquila2
        Tranquila2 --> [*]
    }
    Etapa2 --> Etapa3

    state Etapa3 {
        [*] --> Activa3
        Activa3 --> Tranquila3
        Tranquila3 --> [*]
    }
    Etapa3 --> Cierre
    Cierre --> PostSesion
    PostSesion --> [*]

    Etapa1 --> ZonaSegura: botón, mirada, gesto o terapeuta
    Etapa2 --> ZonaSegura
    Etapa3 --> ZonaSegura
    ZonaSegura --> Etapa1: vuelve al punto exacto
    ZonaSegura --> Cierre: terapeuta termina la sesión
```

El diagrama muestra la vuelta desde la zona segura solo hacia la etapa 1 para no saturarlo. La regla vale para cualquier etapa: la sesión retoma la etapa, la fase y el tiempo restante que tenía al pausarse.

### Tiempos propuestos

| Paso | Duración | Qué ocurre |
|---|---|---|
| Preparación | ~1 min | El terapeuta indica el brazo afectado y el paciente calibra con la mano extendida (#8). No cuenta en los 9 min si se hace en passthrough antes de la entrada. |
| Entrada | 45 s | Passthrough de la sala real. Las paredes se abren de forma gradual hacia el parque (#7). Sin estímulos. |
| Etapa 1, fase activa | 1:15 min | Modo espejo. El paciente mueve el brazo sano y ve moverse el afectado. Recolecta flores. |
| Etapa 1, fase tranquila | 1:15 min | Brazo quieto. Estímulos de nivel 1 y 2. |
| Etapa 2, fase activa | 1:15 min | Brazo propio. El paciente mueve el brazo afectado, que se ve sano. Recolecta flores. |
| Etapa 2, fase tranquila | 1:15 min | Estímulos de nivel 2 y 3. |
| Etapa 3, fase activa | 1:15 min | Movimiento atenuado. El brazo virtual se mueve algo menos que el real. Recolecta flores. |
| Etapa 3, fase tranquila | 1:15 min | Estímulos de nivel 3 y 4. |
| Cierre | 45 s | Los estímulos se detienen, el parque se desvanece y vuelve el passthrough. |
| **Total** | **9 min** | Más el tiempo que se pase en la zona segura, que no se descuenta. |

Cada etapa parte con la fase activa. El movimiento con flores ayuda al paciente a aceptar el brazo virtual como propio antes de que lleguen los estímulos sobre ese brazo.

Las fases terminan por tiempo, no por cantidad de flores. Así la sesión dura lo mismo para todos los pacientes y el orquestador (#13) solo necesita timers. Si un paciente termina sus flores antes, aparecen más flores hasta que se cumpla el tiempo.

### Fase activa

- El paciente recolecta flores al alcance de la mano y las deja en el canasto de su color (#11).
- Al acertar, la flor brilla y suena un tono suave. Al equivocarse, la flor vuelve a su lugar sin sonido de error.
- No hay puntaje visible. El objetivo es el movimiento, no el desempeño.

### Fase tranquila

- Las flores restantes se ocultan con un fundido y los canastos quedan quietos.
- Una voz o texto breve invita al paciente a dejar el brazo apoyado y mirar alrededor.
- Llegan los estímulos según el nivel actual de la escalera (#10).

### Pre y post sesión

Todo se registra en la companion app, sin el visor puesto. La app del Quest no muestra formularios.

| Medición | Pre | Post | Quién la registra |
|---|---|---|---|
| Dolor y ansiedad, 0–10 (hoja *Dolor*) | Sí (A1–A3) | Sí (B1–B5) | Terapeuta, según lo que indica el paciente |
| Experiencia y tolerancia, 0–10 (hoja *Experiencia*) | No | Sí (C1–C4) | Terapeuta, según lo que indica el paciente |
| Presencia y autopresencia, 1–5 (hoja *Presencia y embodiment*) | No | Sí (ítems 1–10) | Terapeuta lee las preguntas y anota las respuestas |
| Umbral táctil | Sí | Sí | Terapeuta |

Las preguntas, las escalas y las fuentes de las tres primeras mediciones están en [`docs/Cuestionario_RV.xlsx`](../Cuestionario_RV.xlsx), descrito en el README. Las adaptaciones y las preguntas propias no forman un instrumento validado. El instrumento de umbral táctil sigue pendiente.

## Catálogo de elementos

Restricciones que aplican a todo el catálogo, tomadas de #7: sin rojos, sin naranjos intensos, sin agua ni fuego. Estética low-poly coherente con el paquete *Playground Low Poly* que ya está en el repo.

### Elementos interactivos

| Elemento | Uso | Propuesta | Asset en el repo |
|---|---|---|---|
| Flores | Fase activa | Flor simple de 5 pétalos, tallo corto, tamaño de una mano. 3 colores, ver tabla de colores. | No hay. `SM_Flowers_01` a `03` son matas decorativas, no flores sueltas para agarrar. |
| Canastos | Fase activa | 3 canastos de mimbre low-poly con una cinta del color que reciben y un símbolo de la flor en la cinta. | No hay. |

### Colores de flores y canastos

| Color | Hex propuesto | Símbolo en la cinta |
|---|---|---|
| Amarillo | `#F2C94C` | Círculo |
| Azul | `#5B8DEF` | Triángulo |
| Lila | `#B39DDB` | Cuadrado |

Se proponen 3 colores para que la tarea sea simple en 1:15 min. El símbolo en la cinta permite distinguir los canastos a pacientes con daltonismo, porque el azul y el lila pueden confundirse. El blanco queda como color de reserva si el grupo prefiere cambiar alguno.

### Estímulos

| Elemento | Comportamiento | Asset en el repo |
|---|---|---|
| Hojas | Caen girando con el viento. Verdes y amarillo claro, sin tonos rojizos ni naranjos de otoño. | No hay. |
| Dientes de león | Semillas blancas que flotan lento y se posan. | No hay. |
| Viento | Sin modelo. Se percibe por el sonido, el movimiento del pasto y la caída de hojas. | Pasto `SM_Grass_01` a `03`. |
| Pájaro | Se posa en una rama cercana. Si el paciente lo mira o le acerca la mano, vuela y sacude hojas del árbol. | No hay. Árboles `SM_Tree_01` a `03`. |
| Mariposa | Vuela alrededor del paciente y se posa sobre el brazo. Alas azul claro o lila, sin rojo ni naranjo. | No hay. |

### Assets candidatos del Asset Store

Cada enlace del Asset Store sirve como referencia visual del elemento. Se buscaron primero assets gratis, low-poly y compatibles con URP, porque el proyecto usa URP 17.6 en Unity 6000.6 y corre en Quest 3. Nadie los ha importado ni probado en el proyecto todavía.

| Elemento | Candidato | Precio | URP | Por qué | Qué revisar al importarlo |
|---|---|---|---|---|---|
| Flores | [DEMO: Low Poly Flower Pack](https://assetstore.unity.com/packages/3d/vegetation/flowers/demo-low-poly-flower-pack-325074) (Emilulz) | Gratis | Sí | Trae margarita, jacinto y diente de león sueltos, de 277 KB. | Las 2 rosas son rojas y negras, no se usan. Hay que recolorear la margarita con los 3 colores de la tabla. |
| Flores, alternativa | [Trees & Flowers (Low Poly)](https://assetstore.unity.com/packages/3d/vegetation/trees/trees-flowers-low-poly-279164) (DHILRUBA) | Gratis | Sí | Flores estilizadas personalizables, más cerca del estilo del parque. | Ver si hay flores sueltas de tamaño de mano o solo matas. |
| Canastos | [3D model Pack Baskets](https://assetstore.unity.com/packages/3d/props/interior/3d-model-pack-baskets-157025) (union3dmodellers) | Gratis | No indica | Canastos de mimbre low-poly, 3.680 polígonos. | Es de 2020 y no declara URP, así que hay que convertir los materiales con el Render Pipeline Converter. Las texturas son de 2K y conviene bajarlas a 512 para el Quest. |
| Hojas | [FREE Stylized Falling Leaves VFX URP](https://assetstore.unity.com/packages/vfx/particles/free-stylized-falling-leaves-vfx-urp-382448) (Green-E) | Gratis | Sí | Sistema de partículas de hojas que caen con viento, de 622 KB. | Usar solo las variantes verde y amarilla, sin la roja ni la café. Ver si las partículas pueden posarse sobre el brazo o si hace falta una hoja con física para los niveles 2 y 3. |
| Dientes de león | Sistema de partículas propio | — | — | Las semillas flotando son partículas blancas simples. El pack de flores de Emilulz trae la planta. | Ninguno, se construye en el proyecto. |
| Viento | [Low Poly Wind](https://assetstore.unity.com/packages/vfx/shaders/low-poly-wind-182586) (Nicrom) | Gratis | Sí | Shader que mueve pasto, flores y árboles low-poly con el viento. | Medir el costo en el Quest 3 con el pasto del parque. |
| Pájaro | [Low Poly Bird](https://assetstore.unity.com/packages/3d/characters/animals/birds/low-poly-bird-114438) (Pulsar Bytes) | USD 12 | Sí | Trae las animaciones que pide el guion: idle, despegue, aterrizaje, salto y vuelo. 552 vértices. | No hay alternativa gratis con despegue y aterrizaje. El [Bird de Zacxophone](https://assetstore.unity.com/packages/3d/characters/animals/birds/bird-330238) es gratis, pero solo trae una animación de vuelo para bandadas de fondo. |
| Mariposa | [AI cartoon butterflies](https://assetstore.unity.com/packages/3d/characters/ai-cartoon-butterflies-127924) (Mixall) | Gratis | Sí | Mariposas animadas con comportamiento según la cercanía del jugador, pensadas para VR. | Ver si el estilo calza con el low-poly del parque y elegir alas azul claro o lila. Hay que programar que se pose sobre el brazo. |

Se descartó [Butterfly (Animated)](https://assetstore.unity.com/packages/3d/characters/animals/insects/butterfly-animated-58355) de INNOWELL aunque es gratis. Es realista, tiene más de 13.000 polígonos y es de 2016.

Todos los candidatos usan la licencia estándar del Asset Store (EULA). Permite usarlos en el proyecto, pero no redistribuirlos sueltos. El repo es privado, así que se pueden versionar. Cada integrante que trabaje con ellos debe agregarlos a su propia cuenta con "Add to My Assets".

## Escalera de estímulos

La escalera ordena los estímulos de menor a mayor contacto con el brazo afectado. Sube en pasos pequeños para que el paciente se acostumbre al contacto de forma gradual.

| Nivel | Qué ocurre | Contacto con el brazo | Frecuencia | Cercanía |
|---|---|---|---|---|
| 0 | Hojas que caen a lo lejos y viento suave. | Ninguno | 1 hoja cada ~4 s | A más de 2 m |
| 1 | Hojas y dientes de león caen alrededor del paciente. | Ninguno | 1 elemento cada ~3,5 s | Entre 0,5 y 1 m |
| 2 | Algunas hojas se posan sobre el brazo y se quedan unos segundos. | Breve | 1 elemento sobre el brazo cada ~8 s, se queda 4 s | Sobre el brazo |
| 3 | Ráfaga de hojas y dientes de león sobre el brazo. El pájaro puede aparecer. | Repetido | 3 a 5 elementos sobre el brazo por ráfaga, escalonados, una ráfaga cada ~16 s | Sobre el brazo |
| 4 | La mariposa vuela cerca y se posa sobre el brazo. | Sostenido | Hasta 2 veces por fase, separadas por al menos 25 s | Se queda entre 5 y 10 s |

Todo lo que va al brazo pasa antes frente al paciente, para que lo vea venir. Las hojas y semillas bajan desde arriba hasta quedar a ~1 m delante, a la altura de los ojos, y desde ahí planean ~6 s hasta el brazo. La mariposa entra por un costado, revolotea ~8 s frente al paciente y luego se posa.

### Reglas de la escalera

- Cada fase tranquila empieza en el nivel más bajo de su rango y sube al siguiente a la mitad de la fase. Por ejemplo, la etapa 2 empieza en nivel 2 y sube a nivel 3 a los ~40 s.
- Si el paciente activa la zona segura, al volver la escalera baja un nivel y no sube hasta la siguiente fase tranquila.
- Si el paciente mueve el brazo de golpe durante un estímulo, el elemento se suelta y cae (#10). No cambia el nivel.
- El nivel 0 no se usa en la sesión normal. Queda como nivel de vuelta para un paciente que necesite bajar la intensidad.

## Enganche con la zona segura

Lo define el diseño de la zona segura (#18) y lo implementan #31 y #23. Desde la zona interactiva aplica lo siguiente:

- Se puede entrar desde la entrada, cualquier etapa y fase, y el cierre.
- Al entrar se congelan los estímulos, los timers de fase y el progreso de flores.
- Al volver, la sesión sigue en la misma fase con el tiempo restante y la escalera baja un nivel.
- El tiempo en la zona segura no se descuenta de la sesión.

## Decisiones abiertas

1. Si la preparación (selección y calibración del brazo) se hace en passthrough y queda fuera de los 9 min.
2. Si el terapeuta puede fijar o saltar niveles de la escalera desde la companion app. Afecta a #13 y al canal con la companion app.
3. Si se descarta el nivel 4 (mariposa) en la etapa 3 cuando el paciente volvió de la zona segura durante esa misma etapa.
4. Instrumento de umbral táctil. Las preguntas del cuestionario de embodiment ya están en `docs/Cuestionario_RV.xlsx`.
5. Elegir los assets entre los candidatos del catálogo y decidir si se compra el pájaro (USD 12).
6. Validación de tiempos y niveles con el equipo clínico de COANIQUEM.

## Criterios de aceptación de #5

- [x] Guion documentado en el repo, con diagrama del flujo de sesión.
- [ ] Catálogo con referencias visuales de cada elemento. Hay un candidato del Asset Store por elemento; falta que el grupo los elija y probarlos en el proyecto.
- [x] Tabla de niveles de la escalera de estímulos.
- [ ] Validado por el grupo.
