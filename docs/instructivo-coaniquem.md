# Instructivo de uso de Parque VR para COANIQUEM

Este instructivo explica cómo preparar el equipo y conducir una sesión de Parque VR. Está pensado para el terapeuta que acompaña la sesión y para quien instala el equipo la primera vez.

Parque VR es un prototipo de realidad virtual para Meta Quest 3. El paciente, sentado, recolecta flores con un brazo virtual de piel sana y luego observa cómo hojas, semillas y una mariposa se posan sobre ese brazo, sin que nada toque su piel. Una zona segura con respiración guiada está disponible en todo momento. El terapeuta sigue y ajusta la sesión desde un PC.

**Antes de usarlo con pacientes:** los tiempos de la sesión y los niveles de estímulos son valores iniciales definidos por el equipo de desarrollo y no tienen validación clínica. El prototipo solo se probó con personas sin dolor. Su uso con pacientes debe decidirlo y supervisarlo el equipo clínico de COANIQUEM.

## 1. Qué se necesita

### Equipo

| Elemento | Detalle |
|---|---|
| Visor Meta Quest 3 | Con la batería cargada. Los controles son opcionales: la sesión se maneja con las manos y desde el teclado del PC. |
| PC con Windows 10 u 11 | Con una tarjeta gráfica dedicada que esté en la lista de equipos compatibles con Quest Link que publica Meta en su sitio de ayuda. |
| Cable USB-C a USB 3 | De buena calidad, para conectar el visor al PC. Como alternativa, Air Link funciona por wifi de 5 GHz, pero el cable es más estable. |
| Monitor, teclado y ratón | El terapeuta ve el panel de la sesión en el monitor y la controla con el teclado. |
| Silla estable | El paciente pasa toda la sesión sentado y necesita un lugar donde apoyar el brazo afectado. |
| Espacio libre | Espacio despejado alrededor de la silla, para que el paciente pueda estirar los brazos sin golpearse. |

### Aplicaciones y cuentas

| Elemento | Para qué |
|---|---|
| App **Meta Quest Link** en el PC | Envía la imagen de Parque VR desde el PC al visor. Se descarga desde el sitio de Meta. En versiones recientes puede llamarse **Meta Horizon Link**. |
| Cuenta de Meta con **modo desarrollador** | Es necesaria para ver la sala real a través del visor al inicio y al final de la sesión. La misma cuenta debe tener la sesión iniciada en el visor y en la app del PC. |
| App **Meta Horizon** en un teléfono | Se usa una sola vez, para activar el modo desarrollador del visor. |
| Carpeta **ParqueVR para Windows** | La aplicación de Parque VR. Contiene `ParqueVR.exe` y sus archivos. La entrega el equipo de desarrollo; si hay que generarla, las instrucciones están en el [README](../README.md#usar-con-un-pc-windows-y-quest-link). |

Pendiente: el equipo de desarrollo debe definir dónde publica la carpeta para Windows, porque hoy no está en el repositorio.

## 2. Preparación inicial (una sola vez)

Estos pasos los hace quien instala el equipo. No hay que repetirlos antes de cada sesión.

1. Inicia sesión en el visor con la cuenta de Meta que se va a usar.
2. Activa el modo desarrollador del visor desde la app Meta Horizon del teléfono, en la configuración del visor, opción **Modo de desarrollador**. Si la opción no aparece, primero hay que registrar la cuenta como desarrolladora en el sitio de Meta para desarrolladores. Los nombres de los menús cambian entre versiones de la app.
3. Instala la app Meta Quest Link en el PC e inicia sesión con la misma cuenta.
4. En la app Meta Quest Link, entra a *Configuración → General* y marca Meta Quest Link como **entorno OpenXR activo**.
5. En la misma app, entra a *Configuración → Beta* (en algunas versiones, *Configuración → Desarrollador*) y activa **Funciones de tiempo de ejecución para desarrolladores**. Debajo aparece **Passthrough a través de Link**; actívalo también.
6. Cierra y vuelve a abrir la app Meta Quest Link para que se apliquen los cambios.
7. Copia la carpeta **ParqueVR para Windows** completa en el PC, por ejemplo en el Escritorio. Copia la carpeta entera, no solo el archivo `ParqueVR.exe`, porque la aplicación no funciona sin el resto de los archivos.
8. Haz una sesión de prueba sin paciente, siguiendo las secciones 3 y 4, para confirmar que la sala real y el parque se ven en el visor.

Si se omiten los pasos 5 y 6, la sesión parte con la pantalla en negro en vez de mostrar la sala real.

## 3. Antes de cada sesión

1. Revisa que el visor tenga batería y que los lentes estén limpios. Limpia el visor según el protocolo de higiene del centro.
2. Ubica al paciente sentado, con espacio libre alrededor y un lugar donde apoyar el brazo afectado.
3. Explícale qué va a ver: un parque, flores para recolectar, y hojas o una mariposa que se posan sobre su brazo virtual sin tocarlo. Explícale también que puede ir a un lugar tranquilo en cualquier momento cerrando el puño de la mano sana durante 3 segundos.
4. Registra las mediciones previas, sin el visor (ver sección 7).
5. Conecta el visor al PC con el cable. En el visor, abre la configuración rápida y activa **Link**.
6. En el PC, abre `ParqueVR.exe` desde la carpeta de Parque VR.
7. Haz clic en la ventana de Parque VR para seleccionarla. Los atajos de teclado solo funcionan con esa ventana activa.
8. Pon el visor al paciente y ajusta las correas hasta que vea nítido.

## 4. Conducir la sesión

### Cómo se ve la pantalla del PC

En el monitor, el terapeuta ve lo mismo que el paciente y, arriba a la izquierda, un panel con el estado de la sesión:

- el modo y la etapa o fase en que va la sesión;
- el tiempo que queda de esa fase y el tiempo total de sesión;
- el nivel de estímulos;
- el brazo afectado y cómo se está siguiendo;
- el gesto que reconoce en cada mano;
- las flores recolectadas;
- quién pidió la zona segura, si se usó;
- un resumen de los atajos y gestos.

El paciente no ve este panel. En el visor solo aparece una frase corta con lo que tiene que hacer.

### Pasos de la sesión

| Paso | Duración | Qué hace el paciente | Qué hace el terapeuta |
|---|---|---|---|
| Preparación | Hasta calibrar | Ve la sala real. Extiende la mano afectada, la mantiene quieta y luego levanta el pulgar de la mano sana durante 1 segundo. | Elige el brazo afectado con `I` (izquierdo) o `D` (derecho) y verifica en el panel que la calibración se complete. |
| Entrada | 45 s | Ve cómo el parque aparece alrededor, a partir de la sala real. No hay estímulos. | Observa. |
| Etapa 1, espejo | 2 fases de 1 min 15 s | En la fase activa mueve la mano sana y ve moverse el brazo virtual del lado afectado, como en un espejo, mientras recolecta flores. En la fase tranquila deja el brazo apoyado y observa los estímulos (niveles 1 y 2). | Observa y ajusta el nivel si hace falta. |
| Etapa 2, brazo propio | 2 fases de 1 min 15 s | Usa la mano afectada, que en el parque se ve sana, para recolectar flores. Luego observa los estímulos (niveles 2 y 3). | Igual que en la etapa 1. |
| Etapa 3, movimiento atenuado | 2 fases de 1 min 15 s | Usa la mano afectada; el brazo virtual se mueve un poco menos que el real. Luego observa los estímulos (niveles 3 y 4). | Igual que en la etapa 1. |
| Cierre | 45 s | El parque se desarma de a poco hasta volver a la sala real. Al final ve «Terminamos. Puedes quitarte el visor». | Retira el visor al paciente. |

La sesión dura unos 9 minutos en el visor, sin contar la preparación ni el tiempo en la zona segura. Cada fase termina por tiempo, aunque el paciente no haya recolectado todas las flores. Si las recolecta antes, aparecen más.

### Recolectar flores

El paciente junta el pulgar y el índice sobre una flor para tomarla, la lleva al canasto de su color (amarillo, lila o azul) y abre los dedos para soltarla. Cada canasto tiene además un símbolo, para que el color no sea la única pista. Si acierta, la flor brilla y suena un tono suave. Si se equivoca, la flor vuelve sola a su lugar, sin sonido de error. No hay puntaje ni apuro.

### Niveles de estímulos

En cada fase tranquila, la sesión parte en el nivel más bajo de esa etapa y sube uno a la mitad de la fase. Antes de llegar al brazo, cada estímulo pasa frente al paciente, para que lo vea venir. Si el paciente mueve el brazo de golpe, lo que estaba posado cae.

| Nivel | Qué ve el paciente | Contacto con el brazo |
|---|---|---|
| 0 | Hojas que caen a lo lejos. Solo se usa si el terapeuta baja el nivel. | Ninguno |
| 1 | Hojas y dientes de león que caen cerca, a menos de un metro. | Ninguno |
| 2 | Algunas hojas se posan sobre el brazo unos 4 segundos. | Breve |
| 3 | Ráfagas de 3 a 5 hojas y semillas sobre el brazo. Puede aparecer un pájaro. | Repetido |
| 4 | Una mariposa se posa sobre el brazo entre 5 y 10 segundos, hasta dos veces por fase. | Sostenido |

Los estímulos son solo visuales, acompañados del sonido del viento. Ningún componente vibra.

### Atajos del terapeuta

| Tecla | Acción | Botón del control |
|---|---|---|
| `I` / `D` | Elegir el brazo afectado: izquierdo o derecho. Se usa en la preparación. | — |
| `K` | Dar por hecha la calibración con medidas por defecto, si el gesto del pulgar no se reconoce. | — |
| `N` | Pasar al siguiente paso de la sesión. | A |
| `Espacio` | Pausar o continuar. El visor muestra «En pausa». | X |
| `+` / `-` | Subir o bajar el nivel de estímulos. | — |
| `Z` | Enviar al paciente a la zona segura, o hacerlo volver. | Y |
| `T` | Terminar la sesión. Solo funciona con el paciente en la zona segura. | — |
| `B` | Mostrar u ocultar el antebrazo virtual del lado sano. | — |
| `V` | Alternar entre la vista amplia y la vista de un ojo del visor. | — |
| `H` | Ocultar o mostrar el panel. | — |

### Gestos del paciente

El paciente hace los gestos con la **mano sana**, frente al cuerpo. Mientras mantiene el gesto, aparece sobre la mano una figura que crece:

- **Pulgar arriba durante 1 segundo**, con un cuadrado verde claro: confirma la calibración al inicio.
- **Puño cerrado durante 3 segundos**, con un círculo azul oscuro: lleva a la zona segura. Funciona desde que el parque está armado hasta el cierre.

Los gestos de la mano afectada no se toman en cuenta, para que un cierre involuntario de esa mano no saque al paciente de la sesión.

## 5. Si el paciente se siente mal: la zona segura

El paciente puede ir a la zona segura de tres formas: cerrando el puño de la mano sana durante 3 segundos, apretando el botón Y del control, o cuando el terapeuta pulsa `Z`.

Al entrar, la sesión se detiene, el sonido baja, la imagen se cubre de un color crema (sin pasar por negro) y el paciente aparece sentado en una banca de otro parque. Una esfera guía 6 ciclos de respiración: inhalar 4 segundos, mantener 2 y exhalar 6. Abajo aparecen los botones **Pausar** y **Terminar**, que el paciente activa mirándolos 2 segundos o apuntándolos con el rayo de la mano y juntando el pulgar y el índice.

Hay tres formas de salir de la zona segura:

- **Volver a la sesión:** al terminar la respiración, el paciente vuelve a la misma fase, con el tiempo que le quedaba. Los primeros 5 segundos no hay estímulos y la escalera queda un nivel más abajo hasta la siguiente fase tranquila. El terapeuta también puede hacerlo volver antes con `Z`.
- **Terminar la sesión:** el paciente pulsa **Terminar** o el terapeuta pulsa `T`. El parque se desarma hasta la sala real y la sesión termina.
- **Quitar el visor:** si el malestar es intenso, retira el visor directamente. No hace falta esperar a que la aplicación termine.

## 6. Después de la sesión

1. Retira el visor cuando aparezca «Terminamos. Puedes quitarte el visor».
2. Registra las mediciones posteriores, sin el visor (ver sección 7).
3. Para la sesión de otro paciente, cierra `ParqueVR.exe` y vuelve a abrirlo, para que la sesión parta desde la preparación.
4. Limpia el visor y déjalo cargando.

## 7. Mediciones antes y después

Las preguntas están en el cuestionario [`docs/Cuestionario_RV.xlsx`](Cuestionario_RV.xlsx). Se hacen sin el visor puesto: el terapeuta lee cada pregunta y anota la respuesta en la columna *Respuesta*, que tiene una lista desplegable con los valores de la escala.

| Hoja | Cuándo | Qué mide | Escala |
|---|---|---|---|
| Dolor | Antes (A1 a A3) y después (B1 a B5) | Antes: intensidad y desagrado del dolor actual, y ansiedad por la sesión. Después: intensidad y desagrado del dolor actual y, sobre la sesión, el peor dolor, el desagrado y el tiempo pensando en el dolor. | 0 a 10 |
| Experiencia | Después (C1 a C4) | Molestia por los estímulos, mareo, náuseas y entretenimiento. | 0 a 10 |
| Presencia y embodiment | Después (ítems 1 a 10) | Presencia en el parque (ítems 1 a 5) y si el brazo virtual se sintió propio (ítems 6 a 10). | 1 a 5 |

La hoja *Fuentes y protocolo* indica el origen de cada pregunta y el orden en que se aplican. Las preguntas son adaptaciones de escalas publicadas o preguntas propias, y el cuestionario completo no está validado como instrumento.

El diseño de la sesión contempla además medir el umbral táctil antes y después. El instrumento para hacerlo todavía no está definido.

## 8. Cambiar tiempos y niveles

Los tiempos de cada paso, los niveles de estímulos de cada etapa y cuánto se atenúa el movimiento en la etapa 3 están en un archivo de configuración del proyecto: `Assets/ParqueVR/ZonaInteractiva/Config/SessionConfig.asset`. Para cambiarlos no hay que programar, pero sí abrir el proyecto en Unity, editar los valores y volver a generar la carpeta para Windows. Por eso conviene pedir los cambios al equipo de desarrollo.

| Valor | Valor actual |
|---|---|
| Duración de la entrada | 45 s |
| Duración de cada fase activa | 75 s |
| Duración de cada fase tranquila | 75 s |
| Duración del cierre | 45 s |
| Niveles de la fase tranquila en las etapas 1, 2 y 3 | 1 a 2, 2 a 3 y 3 a 4 |
| Momento en que sube el nivel dentro de la fase tranquila | A la mitad |
| Movimiento del brazo virtual en la etapa 3 | 70 % del movimiento real |
| Calma sin estímulos al volver de la zona segura | 5 s |

Durante la sesión, el terapeuta puede ajustar el nivel con `+` y `-` y pausar con `Espacio` sin cambiar este archivo.

## 9. Problemas frecuentes

| Problema | Qué hacer |
|---|---|
| La sesión parte con la pantalla negra en el visor. | Falta activar el passthrough por Link (sección 2, pasos 5 y 6). Para confirmar que la aplicación funciona, pulsa `K` o pide al paciente que levante el pulgar de la mano sana: si el parque aparece, solo falta esa configuración. |
| Los atajos de teclado no responden. | Haz clic en la ventana de `ParqueVR.exe`. Los atajos solo funcionan con esa ventana activa, no con la de la app Meta Quest Link. |
| El panel del terapeuta no aparece. | Pulsa `H`. Revisa que estés mirando la ventana de `ParqueVR.exe`, porque la ventana de Meta Quest Link solo muestra la imagen del visor. |
| El visor no reconoce las manos o el gesto. | Pide al paciente que deje las manos frente al cuerpo, a la vista del visor, y revisa que la sala tenga buena luz. En el panel se ve qué gesto reconoce en cada mano. Si la calibración no avanza, pulsa `K`. |
| El brazo virtual desaparece. | El visor perdió de vista la mano, por ejemplo con el brazo muy estirado o fuera del campo de visión. El brazo se desvanece y reaparece cuando el visor vuelve a ver la mano. |
| La imagen se corta o se congela. | Revisa el cable y que Link siga activo en el visor. Si persiste, cierra `ParqueVR.exe`, vuelve a activar Link y abre la aplicación de nuevo. |
| El paciente se marea. | Pausa con `Espacio` o envíalo a la zona segura con `Z`. Si el mareo continúa, termina la sesión y retira el visor. |

## 10. Usar Parque VR solo con el visor

Parque VR también puede instalarse directamente en el visor como aplicación, sin PC. En ese modo no hay pantalla ni panel para el terapeuta, y el control se limita a los botones del control (A, X e Y). Por eso, para las sesiones con pacientes se recomienda usarlo con el PC. La instalación en el visor está descrita en el [README](../README.md#compilar-e-instalar-en-el-quest).
