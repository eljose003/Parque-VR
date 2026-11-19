# Plan de desarrollo de la zona interactiva

Este plan ordena la construcción de la zona interactiva (Modo 1) en fases pequeñas. Cada fase termina en algo que se puede probar en el Quest 3. Se basa en [diseno-sesion.md](diseno-sesion.md) y en las tarjetas #5 a #17 y #23.

**Estado:** borrador para revisar con el grupo.

## Reglas de trabajo

- **SDK.** Meta XR SDK 207 sobre el plugin OpenXR de Unity: Core SDK (rig, manos, passthrough), Interaction SDK (agarre) y Movement SDK (seguimiento de cuerpo). Reemplaza a Unity OpenXR: Meta, que se quitó. La [sección 8](#8-migración-al-meta-xr-sdk) explica la migración.
- **Zona segura intacta.** No se edita ningún archivo de `Assets/SafeZone/`. La zona interactiva vive en su propia carpeta y en su propia escena. Lo que se tome de la zona segura como referencia visual (colores, luz, cielo) se copia, no se referencia.
- **Visor primero.** Cada fase se cierra con un build en el Quest 3, no solo en el editor.

Cada sección distingue lo observado en el repo, lo que se propone y lo que falta decidir.

## 1. Punto de partida

### Escenas del repo

| Escena | Qué es | Uso en este plan |
|---|---|---|
| `Assets/SafeZone/Scenes/ZonaSegura_Parque.unity` | Zona segura terminada. Parque low-poly generado por código, con paleta pastel propia. | Referencia visual. No se edita. |
| `Assets/ParqueVR/Scenes/ZonaInteractiva.unity` | Primer armado del parque con 80 prefabs de *Playground Low Poly*. Sin rig VR ni lógica. | Referencia de distribución. Se reemplaza por la escena nueva. |
| `Assets/ParqueVR/Scenes/ZonaSegura.unity` | Copia idéntica de `ZonaInteractiva.unity`. | No se usa. El grupo decide si se borra. |

### Línea visual de la zona segura

La zona segura no usa ningún paquete de terceros: todas sus mallas y materiales se generan desde código. Su estilo se resume así:

- **Formas.** Low-poly con caras planas, sin texturas ni detalles finos.
- **Materiales.** Mate, de un solo color, sin brillo ni reflejos (metálico 0, suavidad 0,05) y con GPU instancing.
- **Luz.** Un sol de tarde cálido (`#FFEDD1`, intensidad 1,15) con sombras suaves al 55 %, y luz ambiente de tres colores, sin GI.
- **Cielo.** Degradé de celeste a crema hacia el horizonte, con un velo tenue turquesa y lavanda.
- **Niebla.** Lineal de 45 a 150 m, color `#DBE8E6`, para que el fondo se funda con el cielo.

Paleta extraída de los materiales generados (`Assets/SafeZone/Generated/Materials`):

| Grupo | Colores |
|---|---|
| Pasto y suelo | `#99BA85` pasto, `#A0C99E` pasto menta, `#7DA173` pasto profundo, `#CCB894` sendero, `#DECCA8` plaza, `#8C7A66` tierra |
| Árboles y arbustos | `#9EB594` salvia, `#A4CAAA` menta, `#97A777` oliva, `#7DA173` profundo, `#759980` conífera, `#8F7863` tronco |
| Flores decorativas | `#BDB0E0` lavanda, `#D1B5DE` lila, `#A6DFDF` turquesa, `#F5EDD9` crema, `#F5E09E` centro |
| Mobiliario y juegos | `#CCA880` madera, `#80BDBD` columpio, `#8CCCCC` tobogán, `#617870` metal salvia, `#E8D9B8` arena |
| Casas | `#F5EDD9` crema, `#E0D6E6` lila, `#D1E6D6` menta, `#CCE0E6` celeste; techos `#B8ADDB`, `#9E96AD`, `#8C9C99` |
| Cielo | cenit `#99C9E6`, cielo `#BDDEF0`, horizonte `#EDF0E0`, bajo el horizonte `#B8C7AD` |
| Ambiente | cielo `#C7DEED`, ecuador `#B3DBD1`, suelo `#8C997F` |

### Paquetes de assets frente a esa línea visual

Todos los paquetes importados usan **una textura atlas de colores** por material. Para acercarlos a la paleta basta copiar el atlas a la carpeta de la zona interactiva y repintar sus cuadros con los colores de arriba. No hace falta tocar los modelos.

| Paquete | Qué sirve | Qué evitar | Uso propuesto |
|---|---|---|---|
| *Trees, Flowers* (DHILRUBA) | 17 árboles y flores estilizados, un solo atlas (`colour pallette PNG.png`) | — | Árboles y flores del entorno, con el atlas repintado. Es el más cercano al estilo de la zona segura. |
| *Playground Low Poly* | Bancas, juegos, arenero, faroles, bordes | Revisar colores del atlas `T_Generic_colors` | Mobiliario de fondo, con el atlas repintado. |
| *DEMO Low Poly Flowers* (Emilulz) | Margarita suelta, jacinto azul pastel, diente de león | Rosas roja y negra | Margarita para las flores que se recolectan, diente de león para los estímulos. |
| *LeavesFallEffect* | Partículas de hojas que caen | Variantes roja y café | Solo `GreenLeafFall` y `YellowLeafFall`. |
| *Low Poly Wind* (Nicrom) | Shader de viento para vegetación | — | Movimiento de pasto y copas. Medir el costo en el visor. |
| *AI cartoon butterflies* | Mariposas animadas | Especies con alas rojas o naranjas | Usar la textura *Morpho* (azul) o repintar a lila. |
| *Nature Pack - PBA - URP* | Nubes, canasta de picnic | Fuego, fogatas, agua, rayos | Revisar si `Picnic Basket` sirve como canasto antes de buscar otro. |
| *Park* | — | Agua, fuentes, botes, árboles otoñales, casa naranja | No usar. |
| *Butterfly (Animated)* | — | Realista, 165 MB, descartado en el catálogo | No usar. |

**Choque con la paleta.** Los colores de flores del diseño (amarillo `#F2C94C`, azul `#5B8DEF`, lila `#B39DDB`) son más saturados que la paleta de la zona segura. Para la tarea conviene que las flores destaquen. Hay que validar en el visor que el azul no desentone; si desentona, bajar su saturación sin perder la diferencia con el lila.

### Configuración XR observada

Estado antes de migrar al Meta XR SDK. La sección 8 describe el estado actual.

- **Seguimiento de manos.** Activo en Android (`HandTracking` y `MetaHandTrackingAim`).
- **Passthrough.** Su función en OpenXR no está activa.
- **Voz.** No hay ningún paquete de reconocimiento de voz.
- **Rigs disponibles en los samples de XRI:** `XR Origin Hands (XR Rig)`, con manos e interactores, y `XR Origin (XR Rig)`, con mandos.
- **Modelos de mano.** Los trae el sample de XR Hands (`LeftHand.fbx` y `RightHand.fbx`, con huesos).
- **Versiones de los samples.** Los samples son de versiones anteriores a las de los paquetes: XRI 3.5.1 frente a 3.6.0, y XR Hands 1.8.1 frente a 1.9.0.

## 2. Decisiones

### Tomadas

| Decisión | Resultado |
|---|---|
| SDK | Meta XR SDK 207 sobre el plugin OpenXR de Unity. La migración ya está hecha (sección 8). |
| Zona segura | No se edita. La zona interactiva va en escena y carpeta propias. |
| Línea visual | La de la zona segura: low-poly mate con su paleta pastel. |
| D1. Postura del paciente | Sentado durante toda la sesión. |
| D3. Voz | No se usa. La zona segura se pide con botón, gesto o desde el terapeuta. |
| D4. Paso a la zona segura | Cambio gradual que no sea invasivo para el paciente: sin negro, sin cortes, sin movimientos de cámara visibles y con el sonido bajando de a poco. La zona segura se carga sobre la escena actual. El diseño está en F8. |

### Por tomar

| # | Decisión | Opciones | Recomendación | Se necesita en |
|---|---|---|---|---|
| D2 | Cómo se ubica el antebrazo | Seguimiento de cuerpo del Movement SDK, que entrega codo y antebrazo en el Quest 3, o estimación desde la muñeca y la cabeza | Seguimiento de cuerpo primero, con la estimación como respaldo. Se valida en la prueba corta de F2. | F2 |
| D5 | Escena anterior | Mantener `ZonaInteractiva.unity` como referencia o borrarla | Mantenerla hasta terminar F1 y luego borrarla junto con la copia `ZonaSegura.unity`. | F1 |

Las decisiones abiertas del diseño (preparación dentro o fuera de los 9 min, control del terapeuta sobre la escalera, mariposa tras volver de la zona segura y compra del pájaro) siguen en [diseno-sesion.md](diseno-sesion.md#decisiones-abiertas). Cada fase indica cuál necesita.

## 3. Estructura del proyecto

`Assets/ParqueVR/` separa lo que es de todo el proyecto, el adaptador de la zona segura y la zona interactiva:

```
Assets/ParqueVR/
├─ Scenes/
│  ├─ Inicio.unity                escena de arranque en el Quest (primera en Build Settings)
│  └─ ZonaInteractiva_Modo1.unity escena de la zona interactiva (F0)
├─ Core/                          de todo el proyecto
│  ├─ Runtime/                    ParqueVR.Core.asmdef: vista previa sin visor y piezas comunes
│  └─ Editor/                     ParqueVR.Core.Editor.asmdef: configuración de Meta y compilación del APK
├─ ZonaSegura/                    adaptador de la zona segura, sin tocar Assets/SafeZone
│  ├─ Runtime/                    ParqueVR.ZonaSegura.asmdef: cargador y puntero de manos
│  ├─ Editor/                     construye la escena Inicio
│  ├─ Materials/
│  └─ Tests/PlayMode/
└─ ZonaInteractiva/               zona interactiva (se crea en F0)
   ├─ Runtime/                    ParqueVR.ZonaInteractiva.asmdef
   │  ├─ Session/                 orquestador, escalera, configuración, reloj y pausa común
   │  ├─ Arm/                     calibración, pose del brazo, etapas
   │  ├─ Flowers/                 flores, canastos, reposición
   │  ├─ Stimuli/                 hojas, dientes de león, viento, pájaro, mariposa
   │  ├─ Transition/              passthrough y apertura del parque
   │  ├─ SafeZoneBridge/          entrar y volver de la zona segura (usa ParqueVR.ZonaSegura)
   │  └─ Debug/                   panel y atajos para pruebas
   ├─ Editor/                     ParqueVR.ZonaInteractiva.Editor.asmdef
   ├─ Tests/EditMode/             pruebas de sesión y escalera
   ├─ Config/                     assets con tiempos, niveles y paleta
   ├─ Art/
   │  ├─ Materials/               materiales con la paleta
   │  ├─ Textures/                atlas repintados
   │  ├─ Shaders/                 cielo degradé, disolución del parque
   │  └─ Prefabs/                 prefabs propios y variantes de los paquetes
   └─ Audio/                      sonidos con licencia registrada
```

La escena de la zona interactiva va en `Assets/ParqueVR/Scenes/`, junto a `Inicio`, para que todas las escenas del proyecto estén en un mismo lugar.

### Cómo trabajar la escena en paralelo

Unity no mezcla bien dos cambios a la misma escena. Para evitar conflictos:

- Cada parte vive en su prefab: `Environment`, `Interactive`, `Stimuli`, `Session`, `ArmRig`, `Passthrough`. Cada persona edita su prefab, no la escena.
- La escena solo instancia esos prefabs. Los cambios a la escena los hace una persona por vez y van en su propio PR.

### Estructura de la escena

```
ZonaInteractiva_Modo1
├─ OVRCameraRig           rig de Meta con manos e Interaction SDK, sin locomoción ni giro
├─ PatientAnchor           posición fija del paciente sentado
├─ Session                 orquestador, escalera y configuración
├─ ArmRig                  brazo virtual del lado afectado
├─ Environment             entorno estático con la paleta
├─ Interactive             flores y canastos
├─ Stimuli                 emisores y criaturas
├─ Passthrough             capa de passthrough y apertura del parque
└─ Debug                   panel de pruebas (no va en builds finales)
```

## 4. Fases

Cada fase indica qué tarjeta avanza, de qué depende, qué tareas tiene, qué se entrega y cómo se sabe que está lista.

```mermaid
flowchart LR
    F0[F0 Base técnica] --> F1[F1 Entorno]
    F0 --> F2[F2 Brazo virtual]
    F0 --> F3[F3 Orquestador]
    F1 --> F4[F4 Flores]
    F2 --> F4
    F2 --> F5[F5 Etapas del brazo]
    F1 --> F6[F6 Passthrough]
    F2 --> F7[F7 Estímulos]
    F1 --> F7
    F3 --> F8[F8 Sesión completa]
    F4 --> F8
    F5 --> F8
    F6 --> F8
    F7 --> F8
    F8 --> F9[F9 Refinado]
```

Las fases F1, F2 y F3 pueden avanzar en paralelo una vez cerrada F0.

### F0. Base técnica

**Avance (rama `feat/zona-interactiva-f0-base`):** hechas las tareas 1 a 6 y la 8. La escena `Assets/ParqueVR/Scenes/ZonaInteractiva_Modo1.unity` se arma con *Tools → Parque VR → Construir escena Zona Interactiva (F0)*: rig de Meta en la raíz, manos y controles, sin locomoción, `PatientAnchor`, suelo, sol, luz ambiente y niebla de la zona segura, y passthrough que se alterna con la tecla P o el botón B del control derecho. Pasan 3 pruebas nuevas y el APK compila. La tarea 7 pasó a F3 y el cambio de `Inicio` a F8, porque dependen de esas fases. El grupo lo probó en el Quest el 18 de noviembre de 2026 y funciona.

**Tarjetas:** cierra lo pendiente de #6 y parte de #7. **Depende de:** nada.

Tareas:

1. Fijar en `PatientAnchor` la postura sentada: altura de ojos de referencia 1,15 m, igual que en la zona segura, y el origen de seguimiento del rig de Meta en *Floor Level* para respetar la altura real del paciente.
2. Crear la carpeta `Assets/ParqueVR/ZonaInteractiva/` con la estructura de la sección 3 y sus dos assembly definitions. Lo común (vista previa sin visor, configuración de Meta, compilación) ya está en `Assets/ParqueVR/Core/`.
3. Partir de la escena `Inicio.unity` como referencia de rig: ya tiene el rig de Meta, las manos y los controles configurados.
4. Crear la escena `Assets/ParqueVR/Scenes/ZonaInteractiva_Modo1.unity` con:
   - `OVRCameraRig` en la raíz de la escena, con las manos de Meta y los interactores del Interaction SDK (rayo, pellizco y agarre), sin locomoción ni giro.
   - Sin vibración en ningún interactor ni control, por la alodinia (igual que en la zona segura).
   - `PatientAnchor` en el origen, mirando a +Z.
   - Suelo plano y la luz de la línea visual, sin entorno todavía.
5. Activar el passthrough en la configuración de Meta (*Insight Passthrough*) y agregar un `OVRPassthroughLayer` al rig. En esta fase solo se prueba que funcione, sin transición.
6. Agregar la escena a Build Settings, después de `Inicio`. Para probarla en el visor, *Compilar APK (empieza en Zona Interactiva)* genera un APK que arranca en ella.
7. **Movida a F3 (tarea 9).** El panel de pruebas sirve para saltar de fase y cambiar de nivel, y eso lo maneja el orquestador de F3.
8. Escribir en el README cómo compilar e instalar en el Quest 3. Es un criterio de #6. Hecho: `README.md` en la raíz del repo.

**Entregable:** APK que abre la escena en el Quest 3. Se ven las manos, se puede alternar entre passthrough y el suelo vacío, y la vista no se mueve sola.

**Listo cuando:**

- [ ] Cualquier integrante compila e instala siguiendo el README.
- [x] Las manos aparecen sin mandos y no vibran.
- [x] No hay locomoción ni giro.
- [x] El passthrough se activa y desactiva.

### F1. Entorno con la línea visual

**Avance (rama `feat/zona-interactiva-f1-entorno`):** hechas las tareas 1 a 6 y la 8; la 9 queda a medias.
- **Paleta:** está en `Editor/ParkPalette.cs`. Es una clase y no un asset, porque solo la usan los constructores.
- **Cielo:** el degradé de la zona segura, copiado como `ParqueVR/GradientSky`.
- **Atlas:** los de *Trees, Flowers* y *Playground Low Poly* se copian y repintan con la paleta (`Art/Textures`). Los rojos pasan a lilas y los naranjos intensos a arenas.
- **Distribución:** la arma `Editor/EnvironmentBuilder.cs` con semilla fija. Deja la zona cercana despejada, pone un árbol cercano a la izquierda, flores a los lados y 40 matas de pasto. Los juegos y las bancas quedan entre 8 y 20 m, y 46 árboles de fondo entre 18 y 38 m. Todo queda marcado estático.
- **Revisión de colores:** es automática (`ColorRestrictionTests`) y revisa atlas y materiales propios.
- **Pendiente:**
  - El viento con el shader de Nicrom (tarea 7).
  - Medir el rendimiento en el visor (tarea 9).
  - Que el grupo elija los modelos de árbol: algunos quedaron con copas crema o ramas sin hojas, y el árbol cercano debe tener una copa con rama baja para el pájaro.

**Tarjetas:** #7 (entorno). **Depende de:** F0.

Tareas:

1. **Paleta como asset.** Crear un asset con los colores de la sección 1, para que materiales y scripts lean la misma fuente.
2. **Materiales.** Crear los materiales mate (URP Lit, metálico 0, suavidad 0,05, sin reflejos, con instancing) en `Art/Materials`.
3. **Cielo.** Copiar el shader de cielo degradé a `Art/Shaders` con otro nombre (por ejemplo `ParqueVR/GradientSky`). Crear su material con los colores de la zona segura.
4. **Luz.** Configurar el sol (`#FFEDD1`, 1,15, rotación 38° y 35°, sombras suaves al 55 %), la luz ambiente de tres colores y la niebla lineal de 45 a 150 m.
5. **Atlas repintados.** Copiar el atlas de *Trees, Flowers* y el de *Playground Low Poly* a `Art/Textures`, repintar sus cuadros con la paleta y crear materiales nuevos que los usen. Hacer variantes de prefab que usen esos materiales, sin modificar los prefabs originales.
6. **Distribución.** Armar `Environment` alrededor de `PatientAnchor`:
   - Zona cercana despejada, de unos 1,5 m, para flores, canastos y estímulos.
   - Un árbol cercano a 2 o 3 m, con una rama baja donde se posa el pájaro.
   - Pasto con viento alrededor.
   - Juegos y bancas a media distancia, de 8 a 20 m.
   - Árboles al fondo y niebla.
   - Usar la escena anterior como referencia de qué elementos poner.
7. **Viento.** Aplicar el shader de Nicrom solo al pasto y las copas cercanas.
8. **Revisión de colores.** Recorrer la escena y confirmar que no hay rojos, naranjos intensos, agua ni fuego. Registrar la revisión en el PR.
9. **Rendimiento.** Marcar como estático todo lo que no se mueve y medir en el visor la base de rendimiento.
   - Objetivo inicial, a validar: 72 cuadros por segundo estables, menos de 200 draw calls y menos de 500 mil triángulos.
   - Medir con las herramientas de rendimiento del visor (OVR Metrics Tool) y el Profiler de Unity.
10. Cerrar D5: borrar la escena anterior y la copia `ZonaSegura.unity` si el grupo está de acuerdo.

**Entregable:** el paciente sentado ve un parque con la misma línea visual que la zona segura, con viento suave, a 72 cuadros por segundo.

**Listo cuando:**

- [ ] Una captura de la escena puesta al lado de la zona segura se ve como parte del mismo mundo.
- [ ] Revisión de colores y elementos registrada.
- [ ] Rendimiento medido en el visor y dentro del objetivo.
- [ ] No se modificó ningún prefab original de los paquetes.

### F2. Brazo virtual

**Avance (rama `feat/zona-interactiva-f2-brazo`):** hechas las tareas 3 a 8 en código; falta probarlas en el visor. El código está en `Assets/ParqueVR/ZonaInteractiva/Runtime/Arm/`.
- El codo sale del seguimiento de cuerpo del Movement SDK cuando hay datos confiables; si no, se estima con dos segmentos desde el hombro calibrado. El panel de pruebas muestra cuál se está usando, para comparar los dos enfoques (tarea 1).
- La calibración termina la preparación de la sesión: mano extendida y quieta 2 s.
- El lado afectado lo elige el terapeuta (teclas I y D en el panel de pruebas). El panel con botones para el paciente queda pendiente.
- El antebrazo es un tronco de cono low-poly de 10 caras, en un tono de piel provisorio (`ZI_Skin`), unido a la mano del SDK de Meta. Tiene 8 puntos de apoyo y se desvanece a los 0,5 s de perder la mano.
- La app pide el permiso de seguimiento de cuerpo al abrir.
- Pasan 5 pruebas EditMode nuevas y 1 PlayMode.
- Falta la prueba en el Quest y la prueba interna 1 (#15).

**Tarjetas:** #8 y prueba interna 1 (#15). **Depende de:** F0 y D2. **Riesgo principal del proyecto.**

Tareas:

1. **Prueba corta, antes de construir.** En 2 o 3 días, mostrar un antebrazo simple (una cápsula) entre el codo y la muñeca que entrega el seguimiento de cuerpo del Movement SDK. Para activarlo hay que habilitar *Body Tracking Support* en la configuración de Meta, que pide un permiso al abrir la app. Probarlo en el visor con al menos dos personas y comparar con la estimación desde la muñeca (tarea 3). El grupo elige el enfoque antes de seguir.
2. **Selección del brazo afectado.** Un panel al inicio con dos botones grandes, izquierdo y derecho, que se pueden activar también con la mirada. Queda guardado en la configuración de la sesión.
3. **Calibración.** Sirve para ajustar el largo y el grosor del modelo, y como respaldo si el seguimiento de cuerpo falla.
   - El paciente sentado extiende la mano afectada hacia adelante y la mantiene unos 2 s quieta.
   - Se registran la posición de la cabeza, la orientación del cuerpo (fija desde ese momento, porque el paciente está sentado) y la distancia del hombro estimado a la muñeca.
   - El hombro se estima desde la cabeza: unos 0,25 m más abajo y unos 0,18 m hacia el lado elegido. Son valores a ajustar en las pruebas.
   - El largo total se reparte entre brazo y antebrazo con una proporción configurable.
   - El terapeuta puede ajustar a mano el largo y el grosor del antebrazo.
4. **Pose del brazo.** Con el hombro, la muñeca y los dos largos, se calcula el codo con cinemática inversa de dos segmentos, empujando el codo hacia abajo y afuera. Se dibuja solo antebrazo y mano; el brazo superior queda fuera de la vista.
5. **Modelo.**
   - Mano: el modelo con huesos del sample de XR Hands.
   - Antebrazo: una malla low-poly estilizada con piel sana, en un tono que respete la línea visual.
   - Antebrazo y mano deben unirse sin que se note el corte.
   - Se oculta la mano que dibuja el SDK de Meta en el lado afectado, para que no se vean dos manos.
6. **Puntos de apoyo.** Agregar al antebrazo y al dorso de la mano entre 6 y 10 puntos donde se posarán hojas, semillas y la mariposa en F7.
7. **Pérdida de seguimiento.** Si el visor pierde la mano, el brazo se queda en su última pose y se desvanece suavemente después de unos 0,5 s. Cuando vuelve el seguimiento, reaparece con un fundido.
8. **Latencia.** Leer la pose de las manos en el momento más tardío del cuadro que permita XR Hands, para reducir el desfase.
9. **Prueba interna 1 (#15).** Cada integrante prueba ambos lados. Se registra en issues el desfase percibido, la incomodidad o el mareo.

**Entregable:** el paciente elige su brazo, calibra en menos de 1 minuto y ve un brazo sano que sigue el suyo.

**Listo cuando:**

- [ ] Funciona con el brazo izquierdo y con el derecho.
- [ ] La calibración se ajusta a distintos tamaños de brazo (probado al menos con dos personas de distinta estatura).
- [ ] No hay desfase perceptible en movimientos normales.
- [ ] Hallazgos de #15 registrados como issues.

### F3. Orquestador de la sesión y escalera de estímulos

**Avance (rama `feat/zona-interactiva-f3-orquestador`):** hechas las tareas 1 a 8 y la 9 salvo el menú en la palma. El código está en `Assets/ParqueVR/ZonaInteractiva/Runtime/Session/`, la configuración en `Config/SessionConfig.asset` y el panel en `Runtime/Debug/`. El panel se maneja con N, Espacio, Z y +/- en el editor, y con A, X e Y en los controles. Pasan 9 pruebas EditMode y 4 PlayMode. Mientras no exista la calibración (F2), la preparación se salta al empezar. Falta el menú en la palma y la prueba en el Quest.

**Tarjetas:** #13. **Depende de:** F0. Se puede hacer sin visor.

La tarjeta #13 depende de #9, #10 y #11. Aun así, se propone hacerla antes: se construye contra interfaces, se prueba con tests automáticos y las otras partes se conectan después. Así el resto de las fases tiene una columna vertebral desde el principio.

Tareas:

1. **Configuración.** Crear un asset con:
   - Las duraciones: entrada 45 s, cada fase 1:15 min, cierre 45 s y preparación.
   - El rango de niveles de cada fase tranquila (1–2, 2–3, 3–4) y el momento en que sube de nivel (a la mitad).
   - Lo que todavía no está decidido en el diseño, como valores editables.
2. **Reloj propio.** Un reloj de sesión que avanza solo cuando la sesión corre. Pausar lo congela, y nada depende de `Time.timeScale`.
3. **Pausa común.** Una interfaz que implementan todos los componentes que se mueven o cuentan tiempo (estímulos, flores, audio, animaciones). El orquestador los pausa y reanuda a todos juntos.
4. **Máquina de estados.** Sigue el diagrama del diseño: preparación, entrada, etapas 1 a 3 con su fase activa y tranquila, cierre y fin, más el estado "en zona segura" superpuesto. Publica eventos al cambiar de etapa, de fase y de nivel.
5. **Escalera.** Una clase sin dependencias de Unity con las reglas del diseño:
   - Cada fase tranquila parte en el nivel más bajo de su rango.
   - Sube un nivel a la mitad de la fase.
   - Al volver de la zona segura baja un nivel y no sube hasta la siguiente fase tranquila.
   - El nivel 0 queda disponible como vuelta atrás.
6. **Estado consultable.** Una foto del estado (etapa, fase, tiempo restante, nivel y si está en pausa), lista para enviarla a la companion app cuando exista el canal.
7. **Modos.** Una interfaz común de modo de sesión, para sumar el Modo 2 sin tocar el orquestador.
8. **Pruebas automáticas** (EditMode):
   - Una sesión completa avanza por todos los estados con los tiempos correctos.
   - Pausar en cualquier estado y reanudar conserva el tiempo restante.
   - La escalera sube a la mitad de la fase.
   - Volver de la zona segura baja un nivel y bloquea la subida.
   - El tiempo en la zona segura no descuenta tiempo de la sesión.
9. **Panel de pruebas** (antes en F0). Muestra el estado en vivo y permite saltar de fase y cambiar de nivel, con atajos de teclado en el editor y un menú en la palma.

**Entregable:** en el visor, el panel de pruebas recorre una sesión completa de 9 min con textos de marcador en lugar de contenido, y se puede pausar y reanudar.

**Listo cuando:**

- [x] Todas las pruebas automáticas pasan.
- [x] Pausar y reanudar no pierde el estado.
- [x] El estado se puede leer desde fuera del orquestador.

### F4. Recolección de flores

**Avance (rama `feat/zona-interactiva-f4-flores`):** hechas las tareas 1 a 8, con dos cambios respecto del plan.
- **Agarre propio** (`FlowerGrabber`): pellizco del índice con la mano, o botón de agarre del control. No usa el Interaction SDK: necesita menos piezas en la escena y no vibra. Se puede reemplazar sin tocar la recolección.
- **Flores y canastos propios**, low-poly y generados por código, en vez de la margarita de Emilulz y la canasta de picnic. Así se controlan los colores exactos del diseño. Los canastos llevan una cinta de su color y su símbolo (círculo, triángulo o cuadrado).
- **Jardinera** a 0,68 m frente al paciente. Hay 5 flores en un arco de 70° dentro del 80 % del alcance calibrado, y una flor nueva aparece 1,2 s después de cada acierto.
- **Al acertar**, la flor brilla y suena un tono suave generado por código. Al equivocarse, vuelve sola en 1 s, sin sonido.
- **Conexión con la sesión:** las flores aparecen en la fase activa y se ocultan en la tranquila. Se congelan en pausa y en la zona segura.
- **Pruebas:** pasan 3 pruebas EditMode y 4 PlayMode nuevas.
- **Falta:**
  - Probar el agarre en el Quest con la mano afectada y la sana (tarea 3).
  - Validar la ubicación de la jardinera y los canastos.
  - Decidir en la etapa 1 (modo espejo) qué mano sostiene la flor (F5, tarea 6).

**Tarjetas:** #11. **Depende de:** F1 (entorno) y F2 (alcance medido en la calibración). **Necesita:** elegir los assets de flor y canasto (decisión 5 del diseño).

Tareas:

1. **Flor.**
   - Variante de prefab de la margarita de Emilulz, a tamaño de una mano.
   - Tres materiales con los colores del diseño.
   - Un componente que guarda su color.
2. **Canasto.**
   - Probar primero `Picnic Basket` de *Nature Pack*. Si no sirve, usar el candidato del catálogo.
   - Cinta del color que recibe, con el símbolo de la flor (círculo, triángulo o cuadrado) para pacientes con daltonismo.
3. **Agarre.** Las flores se toman con la mano con el Interaction SDK de Meta (agarre con pellizco o con la palma). Hay que probar que el agarre funcione con la mano afectada en las etapas 2 y 3 y con la mano sana en la etapa 1.
4. **Ubicación.**
   - Las flores aparecen en un arco frente al paciente, dentro del 80 % del alcance medido en la calibración.
   - Propuesta: ponerlas en una jardinera elevada a la altura de una mesa (unos 0,7 m). El paciente está sentado, y agacharse hasta el pasto puede doler con quemaduras.
   - Los canastos quedan a ambos lados, también al alcance.
5. **Reposición.** Siempre hay entre 4 y 6 flores disponibles. Cuando se recolecta una, aparece otra con un fundido. Así la fase dura lo mismo para todos.
6. **Respuesta.**
   - Si acierta, la flor brilla suave, suena un tono suave y desaparece en el canasto.
   - Si se equivoca, la flor vuelve sola a su lugar en 1 s, sin sonido.
   - No hay puntaje visible.
7. **Conexión con la sesión.** Las flores aparecen al entrar a la fase activa y se ocultan con un fundido al pasar a la tranquila. Se pausan con el resto.
8. **Reutilización.** El componente no conoce al orquestador. Recibe "activar", "desactivar" y "pausar" desde fuera, para usarlo en el Modo 2 (#12).

**Entregable:** durante una fase activa, el paciente toma flores y las deja en el canasto de su color.

**Listo cuando:**

- [ ] Agarrar y soltar funciona de forma confiable (al menos 9 de 10 intentos en la prueba).
- [ ] La validación por color es correcta.
- [ ] El componente no depende del orquestador.

### F5. Etapas del brazo

**Avance (rama `feat/zona-interactiva-f5-etapas`):** hechas las tareas 1 a 6 en código; falta validarlas en el visor. El código está en `Runtime/Arm/ArmStageController.cs` y `ArmStageMath.cs`.
- **Espejo (etapa 1):** la mano sana se refleja respecto del plano medio del cuerpo fijado en la calibración. Se oculta la mano real afectada y se dibuja una copia reflejada de la sana. El SDK de Meta no permite mover sus manos a otra pose, por eso se dibuja una copia.
- **Directo (etapa 2):** la mano afectada real. Es la única etapa que usa el seguimiento de cuerpo para el codo, porque describe el brazo real.
- **Atenuado (etapa 3):** desde la pose al empezar la etapa, el brazo recorre el 70 % del movimiento real en posición y rotación. Los dedos se copian sin atenuar.
- **Configuración:** el factor y los segundos de mezcla están en `SessionConfig`.
- **Cambio de etapa:** el brazo se desliza 1 s a la nueva pose. Entre espejo y directo la mano cambia de lado a mitad del deslizamiento, porque una reflexión no se puede interpolar. Hay que ver en el visor si se nota.
- **Decisión de la tarea 6:** en espejo, la flor la sostiene la mano virtual afectada, movida por el pellizco de la mano sana, y la mano sana no agarra. Propuesta por validar con el grupo.
- **Pruebas:** pasan 4 pruebas EditMode y 1 PlayMode nuevas.

**Tarjetas:** #9. **Depende de:** F2 y F3.

Tareas:

1. **Interfaz de fuente de pose.** El brazo virtual pide su pose a una fuente intercambiable.
2. **Fuente directa** (etapa 2): la mano afectada real.
3. **Fuente espejo** (etapa 1):
   - Refleja la mano sana respecto del plano medio del cuerpo fijado en la calibración, tanto la posición como la rotación de cada articulación.
   - Mientras está activa, se oculta la mano real afectada y se muestra la sana.
4. **Fuente atenuada** (etapa 3):
   - Parte de una pose de reposo registrada al inicio de la etapa.
   - El brazo virtual recorre una fracción del movimiento real, con un factor configurable (por ejemplo 0,7).
   - Los dedos se copian sin atenuar.
5. **Cambio de etapa.** El orquestador indica la etapa. Al cambiar, se mezcla la pose anterior con la nueva durante alrededor de 1 s, para que no haya saltos.
6. **Agarre en el modo espejo.** El agarre de flores en la etapa 1 lo hace la mano sana real, pero se ve la mano espejo tomando la flor. Hay que decidir y probar cuál de las dos sostiene la flor en la escena.

**Entregable:** con el panel de pruebas se pasa por las tres etapas sin saltos visuales.

**Listo cuando:**

- [ ] Cada etapa funciona con ambos lados.
- [ ] El factor de atenuación se ajusta sin tocar código.
- [ ] El cambio entre etapas no produce saltos.

### F6. Passthrough y apertura del parque

**Avance (rama `feat/zona-interactiva-f6-passthrough`):** hechas las tareas 1 a 3. La 4, comodidad y rendimiento, falta medirla en el visor.
- **Sala real primero:** la sesión parte en passthrough, durante la preparación.
- **Apertura en la entrada (45 s):** el pasto crece en círculo desde el paciente, de 0,6 a 45 m, y cada objeto (árbol, banca, jardinera, canasto) aparece con una animación de escala cuando el círculo lo alcanza.
- **Cielo:** en el último tercio aparece una cúpula con el degradé de la zona segura. Con el parque completo se cambia al skybox y se apaga el passthrough.
- **Cierre:** ocurre lo mismo al revés.
- **Cambio respecto del plan:** se reemplazó el shader de disolución por esta aparición por objetos, que es más simple y barata en el Quest. Para animar la escala, los objetos del parque dejaron de ser estáticos; hay que medir el costo en draw calls.
- **Reloj:** el progreso sale del reloj de la sesión, así que se pausa con ella y en la zona segura.
- **Pruebas:** pasan 3 pruebas EditMode y 1 PlayMode nuevas.
- **Falta en el Quest:** fluidez, mareo y rendimiento durante la apertura. Probar también el plan B: bajar la opacidad del passthrough.

**Tarjetas:** #7 (transición). **Depende de:** F1. **Necesita:** decisión 1 del diseño (preparación dentro o fuera de los 9 min).

Tareas:

1. **Inicio en passthrough.** La sesión arranca mostrando la sala real, con la cámara en fondo transparente y el parque oculto.
2. **Apertura.**
   - Un shader de disolución en los materiales del parque, que depende de la distancia al paciente.
   - Durante los 45 s de entrada, un radio crece desde el paciente y el parque aparece de cerca hacia lejos.
   - El cielo aparece al final.
   - Como los materiales del parque ya son propios (F1), el shader se agrega sin tocar los paquetes.
3. **Cierre.** Lo inverso: el parque se disuelve hacia el paciente y vuelve la sala.
4. **Comodidad.** La cámara no se mueve; solo cambia lo que se ve. Medir el rendimiento durante la transición, que es el momento más costoso.
5. **Plan B si la disolución es cara.** Bajar de a poco la opacidad del `OVRPassthroughLayer` del SDK de Meta, que mezcla sala y parque sin costo extra de render.

**Entregable:** la sesión parte en la sala real, el parque aparece en 45 s y al final vuelve la sala.

**Listo cuando:**

- [ ] La transición es fluida, sin caídas de cuadros ni mareo, probada con al menos dos personas.
- [ ] Funciona hacia adentro y hacia afuera.

### F7. Estímulos

**Avance (rama `feat/zona-interactiva-f7-estimulos`):** hechos los pasos F7a a F7e en código. Falta probarlos en el visor. El código está en `Runtime/Stimuli/`.
- **Director:** sigue la tabla de niveles del diseño y solo actúa en la fase tranquila. Al salir de ella, lo posado cae con calma y las criaturas se van.
- **Hojas y semillas:** las hojas son verdes y amarillo claro, y las semillas, estrellas color crema. Son objetos con vaivén (no partículas). Se posan sobre los 8 puntos de apoyo del brazo entrando desde arriba y de costado. Si la muñeca supera 1 m/s, se sueltan.
- **Viento:** solo sonido, generado por código, que sube 2 s antes de cada ráfaga. El shader de Nicrom sigue pendiente desde F1.
- **Pájaro y mariposa:** low-poly hechos por código, provisorios hasta decidir los modelos. El pájaro llega a la rama baja del árbol cercano y se va si el paciente lo mira 1,5 s o acerca la mano, soltando hojas. La mariposa, en azul claro, ronda al paciente y se posa entre 5 y 10 s, una vez por fase.
- **Pruebas:** pasan 6 pruebas PlayMode nuevas.
- **Falta:** probarlo en el Quest (que ningún movimiento sea brusco ni sorpresivo y que el rendimiento aguante en el nivel 3) y validar con el grupo el sonido del viento y los modelos.

**Tarjetas:** #10. **Depende de:** F1, F2 y F3. **Necesita:** decisiones 3 y 5 del diseño.

Se construye en pasos, de menor a mayor contacto, siguiendo la escalera. Cada paso es un entregable propio.

Tareas comunes:

- **Director de estímulos.** Lee el nivel de la escalera y programa cada estímulo con la frecuencia y cercanía de la tabla del diseño. Solo actúa en las fases tranquilas.
- **Pausa.** Todos los estímulos implementan la pausa común de F3.
- **Sin sorpresas.** Ningún elemento aparece de golpe en el campo de visión. Todo entra desde arriba o desde los lados, con movimientos lentos.

| Paso | Niveles | Tareas | Entregable |
|---|---|---|---|
| F7a. Hojas y semillas lejanas | 0 y 1 | Partículas de hojas verdes y amarillas y de semillas de diente de león, a más de 2 m (nivel 0) y entre 0,5 y 1 m (nivel 1). Plantas de diente de león de Emilulz en el pasto. | Hojas y semillas que caen alrededor según el nivel. |
| F7b. Elementos que se posan | 2 y 3 | Hojas y semillas como objetos (no partículas) que caen y se pegan a un punto de apoyo libre del brazo. Se quedan 3 s y caen. Si la muñeca supera una velocidad límite, el elemento se suelta y cae. Las ráfagas del nivel 3 posan de 3 a 5 elementos. | Elementos que se posan sobre el brazo y reaccionan si se mueve. |
| F7c. Viento | todos | Sonido de viento suave con licencia registrada, más intensidad del shader de Nicrom sincronizada con las ráfagas. | El viento se oye y se ve en el pasto antes de cada ráfaga. |
| F7d. Pájaro | 3 | Modelo según la decisión de compra. Llega volando a la rama baja del árbol cercano. Si el paciente lo mira o acerca la mano, vuela y la rama suelta hojas. | Pájaro que se posa y desencadena una caída de hojas. |
| F7e. Mariposa | 4 | Mariposa de *AI cartoon butterflies* con alas azul claro o lila. Vuela alrededor del paciente, se acerca despacio y se posa en un punto de apoyo entre 5 y 10 s. Si el brazo se mueve, se levanta y vuelve a intentar más tarde. | Mariposa que se posa sobre el brazo una vez por fase. |

**Listo cuando:**

- [ ] Cada estímulo responde al nivel de la escalera (probado saltando niveles desde el panel de pruebas).
- [ ] Los elementos se posan sobre el brazo y reaccionan de forma natural si se mueve.
- [ ] Ningún movimiento es brusco ni sorpresivo.
- [ ] El rendimiento sigue dentro del objetivo con el nivel 3 activo.

### F8. Sesión completa y zona segura

**Avance (rama `feat/zona-interactiva-f8-sesion-completa`):** hechas las tareas 1 a 6. La 7, prueba interna 2 (#16), se hace en el Quest.
- **`Inicio`:** es la escena de arranque y abre la zona interactiva. La escena que antes abría la zona segura sola quedó como `ZonaSegura_Prueba`, para probarla aparte.
- **Precarga:** la zona interactiva precarga la zona segura al abrir, con la pantalla en crema, y la apaga antes de que corra su inicio. Si su inicio corriera, sentaría al paciente y dejaría su fundido en la cámara.
- **Activación (#31):** se pide con un gesto (puño de la mano sana frente al cuerpo 3 s, con un círculo crema que se llena) o desde el terapeuta (Z en el editor, Y en el control). El gesto solo funciona con el parque armado (fases activa y tranquila) y solo con la mano sana, porque la afectada puede cerrarse sola. Antes era la mano abierta frente a la cara, pero se confundía con la calibración y era muy cotidiano. El botón en la palma quedó reemplazado por el gesto, porque el SDK no indica de forma confiable hacia dónde mira la palma.
- **Entrada:** se congela la sesión, el sonido baja en 3 s y la pantalla se cubre de crema en 3 s. Con la pantalla cubierta se guarda la pose del rig, se oculta el parque y se enciende la zona segura, que sienta al paciente con su propio fundido crema. Los punteros de manos para sus botones solo funcionan ahí.
- **Vuelta:** cuando la zona segura avisa que terminó la respiración, o el paciente pulsa Terminar, pasa lo siguiente:
  - La pantalla se cubre de crema.
  - Se limpia lo que la zona segura agregó a la cámara y se restaura la pose del rig.
  - La zona segura se recarga apagada para la próxima vez.
  - La sesión sigue en la misma fase, con la escalera un nivel más abajo y 5 s de calma.
  - Si el paciente pulsa Terminar (o el terapeuta usa F o T), la experiencia termina: tras el crema se ve el parque y el cierre (45 s) lo desarma de a poco, de lejos hacia cerca, hasta la sala real por passthrough. Solo el fin natural de la respiración devuelve a la fase en curso.
- **Brazo visible:** el antebrazo se dibuja por encima de los fundidos (#21). La mano del SDK de Meta queda tapada durante el fundido.
- **Pruebas:** pasan 2 pruebas EditMode y 1 PlayMode nuevas; esta última recorre la ida y vuelta completa a la zona segura.

**Tarjetas:** #23, #31 (activación sin voz, reemplaza a la #14) y prueba interna 2 (#16). **Depende de:** F3 a F7.

Tareas:

1. **`Inicio` carga la zona interactiva.** Hasta esta fase carga la zona segura, para poder probarla en el visor. Ahora pasa a cargar la zona interactiva y a precargar la zona segura apagada (tarea 6).
2. **Conexión de todo.** El orquestador maneja la apertura, las etapas del brazo, las flores y los estímulos. Una sesión corre de punta a punta sin el panel de pruebas.
3. **Activación de la zona segura**, sin voz:
   - Un botón grande en la palma de la mano sana, que también se activa con la mirada.
   - Un gesto definido con el grupo, por ejemplo la palma abierta hacia la cara durante 2 s.
   - Un atajo del terapeuta en el panel de pruebas.
   - Todos llaman a la misma acción del orquestador. Mientras dura una transición, se ignoran nuevas activaciones.
4. **Transición gradual de entrada** (detalle en la tabla de abajo).
5. **Transición gradual de vuelta** (detalle en la tabla de abajo).
6. **Precarga.** Medir cuánto tarda la carga de la zona segura en el visor. Propuesta:
   - Precargarla durante la preparación, cuando el paciente todavía ve la sala real.
   - Apagar sus objetos apenas termina de cargar. Así su luz y su interfaz no aparecen y su lógica de inicio no corre todavía.
   - Al pedir la zona segura, solo se encienden. Un tirón de carga en medio de la sesión se nota en el visor aunque la pantalla esté cubierta.
7. **Brazo visible** (#21). El brazo vive fuera de la raíz del parque, así que sigue activo en la zona segura. Su material se dibuja por encima de los fundidos, incluido el que agrega la zona segura, para que no desaparezca durante la transición. Esto se resuelve desde el material del brazo, sin tocar la zona segura.
8. **Prueba interna 2 (#16).** Sesión completa, con entradas a la zona segura desde cada etapa y fase, midiendo la duración real.

#### Diseño de la transición gradual

Principios:

- **Nada de golpe.** Sin negro, sin cortes y sin movimientos de cámara visibles.
- **El sonido baja antes que la imagen.**
- **Lo que está sobre el brazo se va solo.** No cae de golpe ni desaparece.
- **El paciente nunca pierde de vista su brazo.**

Usa el mismo color crema que el fundido de la zona segura (`#F5F0E0`). Así el paso de un fundido al otro no se ve. Los tiempos son una propuesta para validar en el visor.

**Entrada a la zona segura** (unos 5 s hasta el crema, más los 2,5 s del fundido propio de la zona segura):

| Tiempo | Qué ve y oye el paciente | Qué pasa por dentro |
|---|---|---|
| 0 s | El botón o gesto responde con un brillo suave. | El orquestador deja de programar estímulos nuevos. |
| 0–2 s | Las hojas y semillas sobre el brazo se elevan despacio y se desvanecen. La mariposa se aleja volando. Las partículas dejan de caer. Las flores se desvanecen. | Los estímulos en curso terminan con su animación de salida, no se cortan. |
| 0–3 s | El viento y el ambiente bajan hasta silencio. | Fundido de audio. |
| 1–2 s | El parque pierde algo de contraste y color. | Ajuste de color en postproceso, de bajo costo. |
| 2–5 s | El parque se cubre de crema. El brazo sigue visible. | Fundido propio al crema. |
| 5 s | Pantalla crema. | Se pausa la sesión y se guarda la posición del rig de Meta. Se ocultan la raíz del parque y su EventSystem, se encienden los objetos precargados de la zona segura y se la marca como escena activa. |
| 5 s en adelante | Sigue crema, y la zona segura aparece en 2,5 s. | La zona segura pone su propio fundido crema, ubica al paciente en su banca y lo orienta hacia la esfera mientras está cubierto. Recién entonces se apaga el fundido propio, así nunca queda un cuadro descubierto. |

**Vuelta a la zona interactiva** (unos 6 s):

| Tiempo | Qué ve y oye el paciente | Qué pasa por dentro |
|---|---|---|
| 0 s | Termina la respiración o el paciente pulsa "Terminar". | El puente escucha los eventos públicos de la zona segura (`onExerciseCompleted` y `onExerciseStopped`). |
| 0–2 s | La zona segura se cubre de crema. El brazo sigue visible. | Fundido propio al crema. |
| 2 s | Pantalla crema. | Se descarga la zona segura. Se quitan de la cámara los componentes que agregó (su fundido y la selección por mirada). Se restaura la posición del rig de Meta, se reactivan el parque y su EventSystem, y se marca la escena propia como activa. Empieza en segundo plano la precarga para una próxima entrada. |
| 2–5 s | El parque aparece desde el crema, con el color y el contraste volviendo a su lugar. | Fundido de salida y ajuste de color inverso. |
| 3–6 s | Vuelven el viento y el ambiente. | Fundido de audio. |
| 6 s | El paciente está en la misma fase, con el tiempo que le quedaba. | La sesión se reanuda con la escalera un nivel más abajo. Propuesta para validar con el grupo: unos 5 s de calma sin estímulos nuevos antes de reanudar el reloj. |

Casos borde:

- **Durante la entrada o el cierre.** Si se pide la zona segura mientras el parque se abre o se cierra, el crema cubre igual la sala y el parque. Al volver, la apertura sigue desde donde estaba.
- **Si el terapeuta termina la sesión desde la zona segura.** El fundido de vuelta lleva directo al cierre y luego a la sala real.
- **Si la precarga todavía no terminó.** El crema se mantiene hasta que la zona segura esté lista. Es preferible esperar en crema a mostrar un tirón.

**Botones de la zona segura.** Su escena usa el módulo de UI del Input System, que no recibe los rayos de las manos. El puntero del adaptador (sección 8) resuelve esto desde fuera, sin editarla.

**Entregable:** una sesión completa del Modo 1, con entradas y salidas de la zona segura.

**Listo cuando:**

- [ ] La sesión corre sin errores de estado.
- [ ] Al volver de la zona segura todo sigue donde quedó.
- [ ] Ningún estímulo ni sonido sigue activo mientras el paciente está en la zona segura.
- [ ] No se modificó ningún archivo de `Assets/SafeZone/`.
- [ ] Hallazgos de #16 registrados como issues.

### F9. Refinado y extras

**Tarjetas:** #17, #12 (opcional). **Depende de:** F8.

Tareas:

1. Resolver los hallazgos de #15 y #16, primero los de precisión del brazo y comodidad.
2. Ajustar tiempos y niveles en el asset de configuración según lo que diga el equipo clínico (decisión 6 del diseño).
3. Modo 2 (#12), solo si hay tiempo. Reutiliza las flores de F4 y agrega un área recorrible con límites visibles.

## 5. Reparto sugerido

Hay cuatro líneas de trabajo que tocan carpetas distintas. Se pueden asignar a una persona cada una.

| Línea | Fases | Carpetas |
|---|---|---|
| Entorno y transición | F1, F6, F7c | `Art/`, `Transition/` |
| Brazo | F2, F5 | `Arm/` |
| Sesión e integración | F3, F8 | `Core/`, `Session/`, `SafeZoneBridge/`, `Debug/` |
| Interacción y estímulos | F4, F7 | `Flowers/`, `Stimuli/` |

F0 conviene hacerla entre todos o por una sola persona en un PR, porque fija la estructura que usan las demás.

## 6. Definición de terminado (todas las fases)

- [ ] Probado en el Quest 3, no solo en el editor.
- [ ] Sin errores en la consola al correr la escena.
- [ ] Rendimiento dentro del objetivo de F1.
- [ ] Sin rojos, naranjos intensos, agua ni fuego.
- [ ] Sin vibración en ningún componente.
- [ ] Sin cambios en `Assets/SafeZone/` ni en los prefabs originales de los paquetes.
- [ ] Audio nuevo con su licencia registrada en el repo.
- [ ] PR revisado por al menos otra persona del grupo.

## 7. Riesgos

| Riesgo | Impacto | Señal temprana | Mitigación |
|---|---|---|---|
| El antebrazo estimado no se siente propio | Se cae el objetivo central de la sesión | Prueba corta de F2 | Si el seguimiento de cuerpo no alcanza, usar la estimación desde la muñeca con más puntos de calibración. |
| La mano se pierde de vista o tiembla con el brazo extendido | Brazo que salta | Prueba interna 1 | Fundido al perder seguimiento y filtro suave de la pose |
| Rendimiento con passthrough, partículas y viento | Mareo, caída de cuadros | Medición de F1 y F6 | Objetivo medido en cada fase, plan B en la transición, partículas con límite |
| La zona segura agrega componentes a la cámara o mueve el rig | Saltos de cámara al volver | Primera prueba de F8 | El puente restaura el rig y limpia la cámara al volver |
| Agarrar flores con la mano afectada es difícil | Frustración en las etapas 2 y 3 | Pruebas de F4 | Área de agarre más grande y flores más cerca |
| Tiempos y niveles sin respaldo clínico | Cambios tardíos | Validación con COANIQUEM | Todo en un asset editable |
| Conflictos al editar la escena en paralelo | Trabajo perdido | Primer conflicto en un PR | Un prefab por línea de trabajo, escena editada por una persona a la vez |

## 8. Migración al Meta XR SDK

La tarjeta #6 planificaba el Meta XR SDK, pero el proyecto quedó con Unity OpenXR: Meta. El grupo decidió volver al plan inicial. La migración se hizo en la rama `feat/migrar-sdk-meta-xr`.

### Qué cambió

| Antes | Ahora |
|---|---|
| Unity OpenXR: Meta 2.6.1 | Quitado. Sus 26 funciones huérfanas se limpiaron de la configuración de OpenXR. |
| — | Meta XR Core SDK 207.0.1, Interaction SDK 207.0.1 (con integración OVR) y Movement SDK 207.0.0, desde el registro de Meta |
| Seguimiento de manos desactivado en la configuración de Meta (solo controles) | Manos y controles |
| — | Función *Meta XR Feature* activa en OpenXR para Android y PC |
| — | Las 39 correcciones obligatorias de la herramienta de configuración de Meta, aplicadas. Entre otras: renderizado estéreo instanciado, MSAA 4x, HDR desactivado, Application SpaceWarp y entrada `GameActivity`. |
| Solo `SampleScene` en Build Settings | `Inicio` y `ZonaSegura_Parque` primero; `SampleScene` queda desactivada |

Se mantienen XR Interaction Toolkit, XR Hands y AR Foundation, porque los usan los samples y el constructor de la zona segura. La zona interactiva nueva no los usa.

Herramientas que quedaron en el proyecto (menú *Tools → Parque VR*, también por terminal):

- **Configurar Meta XR SDK:** vuelve a aplicar la configuración de arriba.
- **Construir escena Inicio:** regenera `Assets/ParqueVR/Scenes/Inicio.unity`.
- **Compilar APK para Quest:** genera `Builds/Android/ParqueVR.apk`.

### La zona segura con el SDK de Meta

No se editó ningún archivo de `Assets/SafeZone/`. Un adaptador externo resuelve lo que no funcionaba en el visor:

| Problema | Cómo se resolvió |
|---|---|
| Su escena no tiene rig VR: la vista no seguía la cabeza | `Inicio.unity` tiene el `OVRCameraRig` en la raíz de la escena y carga la zona segura encima. La zona segura encuentra la cámara del rig, sienta al paciente en la banca y lo orienta hacia la esfera. |
| Sus botones solo respondían a la mirada | Un puntero por mano: se apunta con el rayo de la mano y se pulsa con un pellizco del índice, o con el gatillo del control. Usa los mismos botones que la mirada, así que las dos formas conviven. |
| Pantalla del cielo por defecto mientras carga | La cámara muestra el mismo crema del fundido de la zona segura hasta que termina de cargar. |
| No estaba en Build Settings | Agregada después de `Inicio`, que la carga por nombre. |
| Vibración | Ni el puntero ni los controles vibran. |

| Sin visor, en el editor, la cámara del rig quedaba a la altura del suelo | Una vista previa sube la cámara a 1,15 m y permite mirar con el botón derecho del ratón. Con el visor puesto no hace nada. |

Código: `Assets/ParqueVR/ZonaSegura/` (cargador, puntero y constructor de la escena) y `Assets/ParqueVR/Core/` (vista previa, configuración de Meta y compilación).

Pruebas automáticas (`Assets/ParqueVR/ZonaSegura/Tests/PlayMode`, 8 de 8 pasan en el editor, sin visor):

- La zona segura carga y queda como escena activa.
- El rig de Meta queda en la raíz y la zona segura lo ubica sobre la banca.
- La zona segura agrega su fundido y su selección por mirada a la cámara del rig.
- Hay un puntero por mano, con su mano, su control y su rayo.
- Un rayo hacia el botón Comenzar lo alcanza y el botón inicia el ejercicio.
- Sin visor, la cámara queda a la altura de los ojos de una persona sentada.
- `Inicio` y la zona segura sola tienen una cámara que dibuja en pantalla. Con la variable de entorno `PVR_CAPTURE_DIR`, la prueba guarda una captura de cada escena.

### Build para el Quest

El APK de desarrollo compila (`Builds/Android/ParqueVR.apk`, unos 120 MB). Para lograrlo hubo que corregir un script del paquete *FastMesh* (`SceneViewText.cs`) que usaba funciones del editor y rompía cualquier build para dispositivo. Ese problema ya existía antes de la migración. Su parte de editor quedó dentro de `#if UNITY_EDITOR`.

### Lo que falta verificar en el visor

Las pruebas corren en el editor. En el Quest falta comprobar:

- **Seguimiento de cabeza y altura.** Que el paciente quede sentado en la banca a su altura real.
- **Pellizco y gatillo.** Que pulsen los botones, sin activaciones dobles cuando también se mira el botón.
- **Fundido.** Que se vea correcto en los dos ojos con renderizado estéreo instanciado.
- **Rendimiento.** Que se mantenga estable con los ajustes nuevos.

### Lo que el SDK no resuelve

- **Audio.** La zona segura no tiene clips asignados y su archivo de audio no tiene licencia registrada. No depende del SDK.
- **Atajos del terapeuta.** Funcionan con teclado, que no existe en el visor. Para usarlos con el visor puesto hace falta otro canal, por ejemplo la companion app.
- **Botones al alcance de la mano.** El panel queda a 1,1 m del paciente, fuera del alcance de una persona sentada. Por eso se pulsa con el rayo y no tocándolo.

### Fuentes

- [Unity and OpenXR Compatibility](https://developers.meta.com/vr/documentation/unity/unity-and-openxr-compatibility/) (Meta, consultado el 2026-11-04)
- [Body Tracking for Movement SDK for Unity](https://developers.meta.com/vr/documentation/unity/move-body-tracking/) (Meta)
- [Inside-Out Body Tracking and Generative Legs](https://developers.meta.com/horizon/blog/inside-out-body-tracking-and-generative-legs) (Meta)
- [Interaction SDK: packages and requirements](https://developers.meta.com/horizon/documentation/unity/unity-isdk-packages-and-requirements/) (Meta)
- [OpenXR issue when combining MetaSDK and Unity XR Framework](https://communityforums.atmeta.com/discussions/dev-unity/openxr-issue-when-combining-metasdk-and-unity-xr-framework-unable-to-match-appsp/1258602) (foro de Meta)
- [Unity 6 Meta Core SDK Workaround](https://discussions.unity.com/t/unity-6-meta-core-sdk-workaround/1538217) (foro de Unity)
- [Meta Movement SDK, VR Wiki](https://www.vrwiki.cs.brown.edu/vr-development-software/unity/meta-movement-sdk) (Brown University)
