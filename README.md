# Parque VR

App de realidad virtual para Meta Quest 3 que acompaña la rehabilitación de pacientes con quemaduras y alodinia. Tiene dos zonas:

- **Zona interactiva:** el paciente, sentado en un parque low-poly, recolecta flores y recibe estímulos graduales sobre un brazo virtual. Está en construcción; ver el [plan de desarrollo](docs/zona-interactiva/plan-desarrollo.md).
- **Zona segura:** un parque tranquilo con respiración guiada, al que el paciente puede ir en cualquier momento.

**Para usar Parque VR con pacientes:** el [instructivo para COANIQUEM](docs/instructivo-coaniquem.md) explica qué equipo y aplicaciones se necesitan, cómo prepararlos y cómo conducir una sesión. Este README está pensado para quienes desarrollan el proyecto.

## Requisitos

- **Unity 6000.6.2f1** desde Unity Hub, con el módulo **Android Build Support** (incluye Android SDK, NDK y OpenJDK). Sin ese módulo el proyecto abre, pero no compila para el Quest.
- **Git LFS:** `brew install git-lfs` y luego `git lfs install`, antes de clonar.
- **Meta Quest 3** con el modo desarrollador activo y un cable USB-C.
- **Para ver el panel del terapeuta en un PC:** Windows con el módulo **Windows Build Support** de Unity y la app **Meta Quest Link**. Ver [Usar con un PC Windows y Quest Link](#usar-con-un-pc-windows-y-quest-link).

## Abrir el proyecto

1. Clona el repo y ábrelo desde Unity Hub con la versión 6000.6.2f1.
2. La primera vez, Unity descarga los paquetes de Meta (Meta XR SDK 207) desde el registro de Meta, que ya está configurado en `Packages/manifest.json`. Toma unos minutos.
3. Al abrir aparecen algunos avisos de paquetes de terceros (Nature Pack, Playground, mariposas, Movement SDK). No afectan al proyecto.

## Escenas

Todas en `Assets/ParqueVR/Scenes/`.

| Escena | Para qué |
|---|---|
| `Inicio.unity` | Primera escena del APK. Solo abre la zona interactiva. |
| `ZonaInteractiva_Modo1.unity` | La sesión del Modo 1 completa: brazo virtual, flores, estímulos, apertura desde la sala real y paso a la zona segura. |
| `ZonaSegura_Prueba.unity` | La zona segura sola con el rig de Meta, para probarla aparte en el visor. |

La zona segura original está en `Assets/SafeZone/Scenes/ZonaSegura_Parque.unity`. **No se editan archivos de `Assets/SafeZone/`.** La zona interactiva la precarga apagada y la abre sin modificarla.

**Probar sin visor:** abre `ZonaInteractiva_Modo1` y aprieta Play. La cámara queda a la altura de una persona sentada; mantén el botón derecho del ratón para mirar. La sesión parte en la sala real, que en el editor se ve negra. Los atajos del panel de pruebas son:

| Tecla | Acción | En el Quest |
|---|---|---|
| K | Calibrar con medidas por defecto (empieza la apertura del parque) | — |
| I / D | Brazo afectado izquierdo o derecho | — |
| N | Siguiente paso de la sesión | A |
| Espacio | Pausar o continuar | X |
| Z | Entrar o volver de la zona segura | Y |
| T | Terminar la experiencia desde la zona segura y volver a la sala real | — |
| + / − | Subir o bajar el nivel de estímulos | — |
| B | Mostrar u ocultar el antebrazo del lado sano | — |
| V | En la pantalla del PC, alternar entre la vista amplia y la copia de un ojo del visor | — |
| H | Mostrar u ocultar el panel | — |

El panel del PC muestra un resumen de estos atajos y de los gestos debajo del estado de la sesión.

**Qué ve cada uno:** el paciente ve en el centro una frase simple según el momento (por ejemplo, «Toma las flores y déjalas en el canasto de su color»). La información completa (fase, tiempos, nivel) va solo en la pantalla del PC. En la zona segura la respiración empieza sola y el paciente solo ve Pausar y Terminar; en el PC, el terapeuta ve además el panel completo con los modos.

**Gestos del paciente (con la mano sana, frente al cuerpo):** pulgar arriba 1 s da por hecha la calibración; puño 3 s, con el parque armado, pide la zona segura. Mientras se mantiene, crece sobre la mano un cuadrado verde claro (pulgar) o un círculo azul oscuro (puño). El panel del PC muestra la forma que reconoce en cada mano.

**Cómo termina la experiencia:** al final de la zona interactiva, el cierre encoge el parque hacia el paciente y vuelve la sala real (passthrough). En la zona segura, si la respiración termina sola se vuelve al parque y la sesión sigue; si el paciente pulsa **Terminar** (o se usa la tecla F de la zona segura o la T del panel), tras el fundido crema se ve el parque y el cierre lo desarma de a poco hasta la sala real, como la entrada pero al revés.

## Herramientas (menú *Tools → Parque VR*)

| Opción | Qué hace |
|---|---|
| Configurar Meta XR SDK | Vuelve a aplicar la configuración de Meta: OpenXR, manos y controles, y ajustes recomendados. |
| Construir escena Inicio | Regenera `Inicio.unity`. |
| Construir escena Zona Interactiva | Regenera `ZonaInteractiva_Modo1.unity`. |
| Construir escena ZonaSegura_Prueba | Regenera la escena de prueba de la zona segura. |
| Ordenar escenas del build | Deja Inicio primera y las demás escenas en orden. |
| Compilar APK para Quest | Genera `Builds/Android/ParqueVR.apk`, que arranca en `Inicio`. |
| Compilar APK (empieza en Zona Interactiva) | Genera `Builds/Android/ParqueVR_ZonaInteractiva.apk`, que arranca en la zona interactiva. |
| Compilar para Windows con Quest Link (.exe) | Genera `Builds/Windows/ParqueVR.exe`, que arranca en `Inicio`. Solo funciona en Windows con el módulo de Windows instalado. |

## Compilar e instalar en el Quest

1. Compila desde el menú de arriba, o desde la terminal con el editor cerrado:

   ```bash
   /Applications/Unity/Hub/Editor/6000.6.2f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -nographics -projectPath . -buildTarget Android -executeMethod ParqueVR.Core.EditorTools.ParqueVRBuild.BuildAndroidFromCommandLine -logFile build.log
   ```

2. Conecta el Quest por USB y acepta en el visor el aviso de depuración USB.
3. Instala el APK. `adb` viene con el módulo de Android de Unity:

   ```bash
   /Applications/Unity/Hub/Editor/6000.6.2f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb install -r Builds/Android/ParqueVR.apk
   ```

4. En el visor, abre la app desde *Biblioteca → Orígenes desconocidos*.

En Windows, la ruta de Unity es `C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe`, y `adb` está en `...\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe`.

## Usar con un PC Windows y Quest Link

Con el APK, la app corre dentro del Quest y no hay pantalla del terapeuta: el cable solo carga e instala. Para que el terapeuta vea el panel completo, la app tiene que correr en un PC Windows y enviar la imagen al visor con Quest Link.

**Requisitos**

1. Windows 10 u 11 con una tarjeta gráfica dedicada de la lista de compatibles con Quest Link de Meta.
2. Cable USB 3 de buena calidad, o Air Link por wifi de 5 GHz.
3. App **Meta Quest Link** instalada, con sesión iniciada en la misma cuenta del Quest. En *Configuración → General*, marca Meta Quest Link como **entorno OpenXR activo**.
4. En la misma app, en *Configuración → Beta* (en algunas versiones, *Configuración → Desarrollador*), activa **Funciones de tiempo de ejecución para desarrolladores** (*Developer Runtime Features*). Recién entonces aparece debajo **Passthrough a través de Link** (*Passthrough over Meta Quest Link* o *Passthrough over Meta Horizon Link*, según la versión); actívalo también y reinicia la app de Link. Sin esto, la sala real no llega al visor y la sesión parte en negro. Requiere una cuenta de desarrollador con sesión iniciada tanto en la app del PC como en el visor.
5. Unity 6000.6.2f1 con el módulo **Windows Build Support** (en Unity Hub → *Installs* → *Add modules*), solo para compilar el .exe.

**Compilar el .exe** (una vez, o cada vez que cambie el proyecto): *Tools → Parque VR → Compilar para Windows con Quest Link (.exe)*, o desde la terminal con el editor cerrado:

```bash
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod ParqueVR.Core.EditorTools.ParqueVRBuild.BuildWindowsFromCommandLine -logFile build.log
```

Queda en `Builds/Windows/`. Para llevarla a otro PC, copia la carpeta completa, no solo el .exe.

**Usarla**

1. Conecta el cable y, en el Quest, activa **Link** desde la configuración rápida.
2. En el PC, abre `Builds/Windows/ParqueVR.exe`.
3. El paciente ve el parque en el visor. En el monitor, el terapeuta ve el panel completo (arriba a la izquierda) y, en la zona segura, el panel con todas las opciones (abajo). Los atajos de teclado de la tabla de arriba funcionan con la ventana de la app seleccionada.

La ventana de la app Meta Quest Link solo muestra lo que ve el paciente; el panel está en la ventana de `ParqueVR.exe`.

**Si la sesión parte en negro:** falta el passthrough por Link (requisito 4). Para confirmarlo, levanta el pulgar de la mano sana o aprieta K: si el parque aparece alrededor, la app funciona y solo falta activar esa opción.

## Pruebas

Las pruebas automáticas corren en el editor, sin visor (*Window → General → Test Runner → PlayMode*), o desde la terminal con el editor cerrado:

```bash
/Applications/Unity/Hub/Editor/6000.6.2f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . -buildTarget Android -runTests -testPlatform PlayMode -testResults resultados.xml
```

## Cuestionario de evaluación

`docs/Cuestionario_RV.xlsx` reúne las preguntas que se le hacen al participante antes y después de la sesión, sin el visor puesto. Cada respuesta se anota en la columna *Respuesta*, que tiene una lista desplegable con los valores de la escala.

| Hoja | Cuándo | Qué mide | Escala |
|---|---|---|---|
| Dolor | Antes (A1–A3) y después (B1–B5) | Antes: intensidad y desagrado del dolor actual, y ansiedad por la sesión. Después: intensidad y desagrado del dolor actual y, sobre la sesión, el peor dolor, el desagrado y el tiempo pensando en el dolor. | 0–10 |
| Experiencia | Después (C1–C4) | Molestia por los estímulos, mareo, náuseas y entretenimiento. | 0–10 |
| Presencia y embodiment | Después (ítems 1–10) | Presencia física (ítems 1–5) y autopresencia (ítems 6–10). | 1–5 |
| Fuentes y protocolo | — | Referencia de cada pregunta, orden de aplicación y criterios de análisis. | — |

Las adaptaciones y las preguntas propias no forman un instrumento validado: las referencias respaldan lo que se mide, no el cuestionario completo. El detalle está en la hoja *Fuentes y protocolo*.

## Estructura

```
Assets/ParqueVR/
├─ Scenes/            escenas del proyecto
├─ Core/              común a todo el proyecto: configuración de Meta, compilación y vista sin visor
├─ ZonaSegura/        adaptador que abre la zona segura con el rig de Meta
└─ ZonaInteractiva/   zona interactiva
docs/instructivo-coaniquem.md  instructivo de uso para COANIQUEM
docs/zona-interactiva/  diseño de la sesión y plan de desarrollo
docs/Cuestionario_RV.xlsx  cuestionario de evaluación antes y después de la sesión
```

Las tareas están en el [proyecto de GitHub](https://github.com/users/eljose003/projects/2).
