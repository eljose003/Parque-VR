# Zona Segura VR — Parque de barrio low poly

Zona segura para rehabilitación de pacientes con quemaduras y alodinia: un parque tranquilo,
sentado en una banca a la sombra, con un ejercicio de respiración guiada 4-2-6.

---

## 1. Instalación (5 minutos)

1. Copia la carpeta `SafeZone` dentro de la carpeta `Assets/` de tu proyecto Unity.
2. Espera a que Unity compile. Requisitos: **Unity 2021.3 LTS o superior** (probado para 2022.3 y Unity 6),
   paquete **Unity UI (com.unity.ugui)** — viene instalado por defecto.
3. Abre **Tools → Zona Segura VR → Constructor y diagnóstico**.
4. Revisa la sección **Diagnóstico** (solo lectura): versión de Unity, render pipeline, sistema de entrada,
   XR Interaction Toolkit y paquetes XR instalados.
5. (Recomendado) Arrastra a **«Prefab XR Origin»** el rig que ya usa tu proyecto
   (p. ej. `XR Origin (XR Rig)` o el `XR Origin Hands`/`XR Interaction Setup` de los samples de XRI).
6. Pulsa **Construir zona segura (escena nueva)**.
   Se crea `Assets/SafeZone/Scenes/ZonaSegura_Parque.unity`.
7. Pulsa Play. Sin visor verás una cámara de vista previa (clic derecho + ratón para mirar).

**Qué NO se toca:** Project Settings, XR Plug-in Management, Quality, Player, Input, Build Settings
(solo si pulsas el botón explícito «Añadir a Build Settings») ni ninguna escena existente.
Todo lo generado vive en `Assets/SafeZone/Generated/` (mallas y materiales) y en la escena nueva.

---

## 2. Qué hay en la escena

```
ZonaSegura_Root
├─ Lighting/Sun_WarmAfternoon        sol de tarde cálido, sombras suaves (1 sola luz en tiempo real)
├─ Environment
│  ├─ Ground  (Ground_Grass, Lawn_Patches, Plaza_Sand, Plaza_Curb, Paths)
│  ├─ Playground (SwingSet, PlayStructure con tobogán, Seesaw, arenero)
│  ├─ Benches, ParkProps (faroles, papeleras, mesa de picnic)
│  ├─ Trees (Tree_ShadeOverBench + ~50 árboles; copas con brisa muy leve)
│  ├─ Bushes, Flowers_Decorative
│  ├─ Neighborhood (casas low poly del barrio entre los árboles)
│  ├─ Horizon_Hills, Sky_Clouds (nubes que se desplazan muy lentamente)
│  └─ LightDapples (manchas de luz filtrada entre las hojas)
├─ PatientArea
│  ├─ PatientBench
│  ├─ PatientAnchor  ← SeatedRigPlacer (coloca el XR Origin aquí)
│  └─ FocusPoint     (hacia donde mira el paciente al empezar)
├─ BreathingExercise
│  ├─ BreathingController  ← BreathingController + TherapistShortcuts
│  ├─ BreathingOrb         ← Ejercicio 1 (esfera translúcida + aro guía)
│  └─ BreathingFlowerBed   ← Ejercicio 2 (31 flores con BreathingFlower)
├─ UI
│  ├─ EventSystem (XRUIInputModule si hay XRI; si no, Input System o Standalone)
│  ├─ PhaseCanvas   «Inhala / Mantén / Exhala» + barra de progreso del ciclo
│  └─ ControlCanvas Esfera | Parque | Ambos · Comenzar/Pausar/Continuar · Reiniciar ciclo · Terminar
└─ Audio (AmbientAudio y BreathingAudioCues: sin clips por defecto)
```

Distribución (metros, paciente en el origen mirando a +Z): ver `Docs/Plano_ZonaSegura.png`.

| Elemento | Posición | Motivo |
|---|---|---|
| Ojos del paciente | y ≈ 1.15 | persona sentada |
| Panel de control | z 1.1, y 0.72, inclinado 38° | bajo la línea de visión, alcanzable con el rayo |
| Esfera | z 2.3, y 1.25 | a la altura de los ojos, distancia de enfoque cómoda en VR |
| Indicaciones | sobre la esfera | se leen sin apartar la vista del punto focal |
| Flores que respiran | z 2.7–3.7 | visibles bajo la esfera, sin girar la cabeza |
| Árbol de sombra | detrás-izquierda | su sombra cubre la banca; el frente queda iluminado |

---

## 3. Ejercicio de respiración

### Configurar tiempos (Inspector → `BreathingController`)
- **Inhalar** 4 s · **Mantener** 2 s · **Exhalar** 6 s · **Pausa tras exhalar** 0 s (opcional).
- **Total Cycles**: 6 por defecto (0 = sin límite, el terapeuta finaliza).
- **Preparation Seconds**: 3 s de «Prepárate» antes del primer ciclo.
- **Mode**: Esfera (Ej. 1), Parque (Ej. 2) o Ambos. También se cambia en el panel o con 1/2/3.
- **Preset** (opcional): crea patrones reutilizables con
  *Create → Zona Segura VR → Patrón de respiración* (p. ej. «3-1-5 suave para niños»).

Los cambios en el Inspector durante Play se aplican al instante (la barra de progreso se reconstruye sola).

### Controles
| Acción | Panel VR | Mirada (2 s) | Teclado del terapeuta |
|---|---|---|---|
| Comenzar / Pausar / Continuar | botón grande | sí | Espacio |
| Reiniciar ciclo | botón | sí | C |
| Terminar | botón | sí | F |
| Modo esfera / parque / ambos | 3 botones | sí | 1 / 2 / 3 |
| Recentrar la vista del paciente | — | — | R (con fundido) |

- **Selección por mirada**: barra de llenado en el botón; tras activar hay que apartar la vista
  para evitar activaciones repetidas. Útil si el paciente tiene las manos vendadas o con dolor.
- **Rayos de mandos / manos**: si el proyecto tiene XR Interaction Toolkit, los canvas llevan
  `TrackedDeviceGraphicRaycaster` y funcionan con los interactores ya configurados en tu rig.

### Suavidad (diseño)
- Curva seno de entrada/salida en inhalar y exhalar: sin arranques ni frenazos.
- Pausar congela todo exactamente donde estaba; al terminar, la esfera vuelve al reposo en ~1 s.
- Los textos cambian con un fundido de 0.35 s. Los segundos restantes están **ocultos** por defecto
  (`BreathingUI → Show Seconds Remaining`) para no generar presión.
- Flores: rango de apertura pequeño (22°–68°) y retardo distinto por flor. Fuera del ejercicio vuelven
  a su apertura natural: el parque nunca deja de parecer un parque.

### Extender
- `BreathFollower` es la clase base de todo lo que acompaña la respiración. Para que otro elemento
  respire (p. ej. el brillo de un farol, el color del cielo), hereda de ella y lee `controller.Breath01`.
- `BreathingController` expone UnityEvents (`onExerciseStarted`, `onPhaseChanged`, `onExerciseCompleted`…)
  para registrar sesiones o disparar audio.

---

## 4. Integración VR

`SeatedRigPlacer` (en `PatientAnchor`):
- Busca el **XR Origin** existente (no lo reemplaza). Si no hay, usa `Camera.main`; si tampoco, crea una cámara de vista previa.
- **Height Mode**
  - `RespectRigSettings` (por defecto): con el modo *Floor* el paciente ve desde su altura real sentado.
  - `ForceSeatedEyeHeight`: modo *Device* + 1.15 m. Úsalo si el paciente está reclinado o en cama.
- A los 0.7 s recentra la vista hacia la esfera, todo cubierto por un fundido color crema de 2.5 s.
- No hay locomoción, teletransporte ni giro por código: la cámara solo se mueve con la cabeza del paciente.
  **Si tu rig trae locomoción (move/turn/teleport providers), desactívalos en esta escena.**

---

## 5. Rendimiento (Quest / standalone)

Ya aplicado en la escena:
- Una sola luz direccional en tiempo real; ambiente en trilight (sin GI ni light probes).
- Materiales mate de color plano con GPU instancing; mallas compartidas entre árboles/arbustos.
- Entorno marcado como *Batching Static* (excepto copas, nubes y flores animadas).
- Flores, pétalos, cadenas y manchas de luz sin proyectar sombras.

Recomendaciones (no se cambian automáticamente porque son ajustes del proyecto):
- Quality → *Shadow Distance* 25–35 m, 2 cascadas, resolución de sombras media.
- URP Asset: MSAA 4x, *Render Scale* 1.0, *HDR* desactivado en Quest.
- XR Plug-in: *Single Pass Instanced* (el shader del cielo ya lo soporta).
- Si necesitas más rendimiento: desmarca «Casas del barrio» o «Brisa en las copas» en el constructor.

---

## 6. Consideraciones clínicas incorporadas

- Sin fuego, agua (no hay fuentes ni charcos), vapor, humo ni fuentes de calor visibles.
  El sol queda detrás del paciente: no hay deslumbramiento y la banca está a la sombra.
- Sin personas, animales ni objetos que aparezcan de repente; las nubes y las copas se mueven
  de forma lenta y periódica (predecible).
- Sin audio por defecto. Si añades sonido ambiente (`Audio/AmbientAudio`), entra con fundido de 6 s.
  Evita pájaros estridentes, perros, sirenas, voces de niños jugando y cualquier sonido de agua o fuego.
- Sin vibración háptica en ningún componente (importante con alodinia). Revisa que el rig no la active
  al pasar el rayo sobre la UI (en XRI: *Haptic events* de los interactores).
- El paciente puede pausar o terminar en cualquier momento, con la mirada si no puede usar las manos.
- Colores: verdes salvia/menta/oliva, beige, crema, celeste pastel, turquesa suave, lavanda y lila.
  La inspiración aurora se limita a un velo tenue turquesa/lavanda cerca del horizonte, el reflejo menta
  del ambiente y los colores de la esfera.

---

## 7. Pendiente / a validar

- **Imagen de referencia**: no estaba adjunta al encargo; la escena se basó en la descripción.
  Ajusta colores y elementos en el constructor (`SafeZoneParkBuilder.cs`) si quieres acercarte a ella.
- **Audio**: asigna clips propios (licencia libre) en `AmbientAudio` y, si se desea, en `BreathingAudioCues`.
- **Texto**: se usa `UnityEngine.UI.Text` para no depender de TextMeshPro. Si tu proyecto usa TMP,
  puedes sustituir los Text por TextMeshProUGUI y adaptar los campos de `BreathingUI`.
- **Prueba en visor** con el equipo clínico: legibilidad del panel, tamaño de la esfera
  (`BreathingOrb → Exhaled/Inhaled Size`), velocidad de la brisa y tiempo de mirada (`Gaze Dwell Seconds`).
- Para regenerar con otra distribución de árboles, cambia la **Semilla** en el constructor.
