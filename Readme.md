# Práctica - Sensores del móvil (Interfaces Multimodales, parte 2)

**Asignatura:** Interfaces Inteligentes  
**Universidad:** Universidad de La Laguna  
**Titulación:** Grado en Ingeniería Informática  
**Curso:** 2026/2027  
**Fecha:** 15 de diciembre de 2026

## Índice

1. [Descripción](#descripción)
2. [Resultado final](#resultado-final)
3. [Requisitos y ejecución](#requisitos-y-ejecución)
4. [Estructura del proyecto](#estructura-del-proyecto)
5. [Ejercicio 1 - Valores de todos los sensores](#ejercicio-1---valores-de-todos-los-sensores)
6. [Ejercicio 2 - Personaje controlado con los sensores](#ejercicio-2---personaje-controlado-con-los-sensores)
7. [Montaje automático y compilación de las APK](#montaje-automático-y-compilación-de-las-apk)
8. [Controles](#controles)
9. [Recursos utilizados](#recursos-utilizados)

## Descripción

El objetivo de esta práctica es usar los **sensores del móvil** desde Unity a través del nuevo **Input System**: acelerómetro, giroscopio, magnetómetro, sensor de luz, de proximidad, etc., junto con la **brújula** y el **GPS** (`Input.compass` e `Input.location`).

El proyecto genera dos aplicaciones Android:

| APK | Escena | Orientación | Qué hace |
|---|---|---|---|
| [`Apk/Sensores.apk`](Apk/Sensores.apk) | `Sensores.unity` | Vertical | Muestra en la UI los valores de todos los sensores del móvil, la brújula y el GPS. |
| [`Apk/Personaje.apk`](Apk/Personaje.apk) | `Personaje.unity` | Horizontal izquierda | Un personaje que mira al norte, se mueve inclinando el móvil, se detiene fuera de una zona GPS, ataca al tocar la pantalla y salta con un golpe hacia arriba. |

El enunciado completo está en [`Docs/Pract_Sensores-2025.pdf`](Docs/Pract_Sensores-2025.pdf).

## Resultado final

**Vídeo de demostración:** [`Media/Video.mp4`](Media/Video.mp4)

![Valores de los sensores](Media/Screenshot_1.jpg)

## Requisitos y ejecución

- **Unity** 6.6 (`6000.6.3f1`) con el módulo **Android Build Support**.
- **Universal Render Pipeline** (el personaje usa los materiales URP del pack).
- **Input System** con *Active Input Handling* = **Both**: los sensores se leen con el Input System y la brújula y el GPS con la clase `Input` clásica.
- Un móvil Android con ubicación activada. La primera vez la app pide permiso de **ubicación precisa** (`FineLocation`).

### Instalar las APK

Las APK ya compiladas están en la carpeta [`Apk/`](Apk). Se pueden instalar copiándolas al móvil o con:

```bash
adb install Apk/Sensores.apk
adb install Apk/Personaje.apk
```

### Abrir el proyecto

1. Clonar el repositorio y abrirlo con **Unity 6.6 (6000.6.3f1)** desde Unity Hub.
2. Abrir `Assets/Scenes/Personaje.unity` o `Assets/Scenes/Sensores.unity`.
3. Pulsar *Play*. En el editor no hay sensores reales, por lo que el personaje se puede probar con el teclado (ver [Controles](#controles)).

## Estructura del proyecto

```
Assets/
├── Editor/
│   └── MontarPractica.cs      # Monta las escenas y el Animator y compila las APK
├── RFA/                       # Pack del personaje (modelo y animaciones)
├── Scenes/
│   ├── Sensores.unity         # Ejercicio 1
│   └── Personaje.unity        # Ejercicio 2
├── Scripts/
│   ├── SensoresUI.cs          # Ejercicio 1
│   └── PersonajeSensores.cs   # Ejercicio 2
├── Personaje.controller       # Animator Controller generado
├── Suelo.mat / Norte.mat      # Materiales del suelo y de la marca del norte
└── InputSystem_Actions.inputactions
Apk/                           # APK compiladas
Docs/                          # Enunciado de la práctica
Media/                         # Capturas y vídeo de demostración
```

| Script | Función |
|---|---|
| `SensoresUI.cs` | Crea su propia UI y muestra cada frame los valores de todos los sensores, la brújula y el GPS. |
| `PersonajeSensores.cs` | Controla el personaje: orientación al norte, movimiento por inclinación, rango GPS, ataque y salto. |
| `MontarPractica.cs` | Script de editor que genera escenas, materiales y Animator Controller, y compila las dos APK. |

## Ejercicio 1 - Valores de todos los sensores

> *Crear una aplicación en Unity que muestre en la UI los valores de todos los sensores disponibles en tu móvil. Incluir en el Readme una medida de los valores en el laboratorio y otra en el jardín de la ESIT.*

Basta con añadir `SensoresUI` a un GameObject vacío: el script crea por código un `Canvas` con un `CanvasScaler` (referencia 1080×1920), un fondo semitransparente y un `Text` que se ajusta al tamaño de la pantalla.

Funcionamiento:

1. En `Awake` se fija la orientación vertical y se evita que la pantalla se apague (`SleepTimeout.NeverSleep`).
2. En `Start` se activa la brújula (`Input.compass.enabled = true`) y se pide el permiso `FineLocation` si no está concedido.
3. En `Update`:
   - Cuando el permiso está concedido se arranca el GPS con `Input.location.Start(1f, 1f)`.
   - Se recorren **todos** los dispositivos de `InputSystem.devices` y se filtran los que son `Sensor`. Como los sensores vienen deshabilitados, se habilitan con `InputSystem.EnableDevice()`. Esto se comprueba en cada frame porque **Android los deshabilita al perder el foco** (por ejemplo, al mostrarse el diálogo de permisos).
   - De cada sensor se muestran todos sus controles (`device.children`) con `ReadValueAsObject()`, formateando `Vector3`, `Quaternion` y `float`.
   - Al final se añaden la brújula (norte real y magnético) y el GPS (estado, latitud, longitud, altitud y precisión).
4. En `OnDisable` se deshabilitan los sensores con `InputSystem.DisableDevice()` y se paran el GPS y la brújula.

Al recorrer `InputSystem.devices` en lugar de leer una lista fija de sensores, la app muestra exactamente los que tiene cada móvil.

### Sensores detectados

Móvil Samsung con los siguientes sensores:

| Sensor (nombre en el dispositivo) | Tipo del Input System | Control |
|---|---|---|
| ICM42632M Accelerometer | `Accelerometer` | `acceleration` |
| AK09918C Magnetometer | `MagneticFieldSensor` | `magneticField` |
| ICM42632M Gyroscope | `Gyroscope` | `angularVelocity` |
| TMD4913 Light | `LightSensor` | `lightLevel` |
| Step Counter | `StepCounter` | `stepCounter` |
| Palm Proximity Sensor version 2 | `ProximitySensor` | `distance` |
| Samsung Game Rotation Vector Sensor | `AttitudeSensor` | `attitude` |
| Samsung Gravity Sensor | `GravitySensor` | `gravity` |
| Samsung Linear Acceleration Sensor | `LinearAccelerationSensor` | `acceleration` |
| Samsung Rotation Vector Sensor | `AttitudeSensor` | `attitude` |

El móvil no tiene sensores de presión, humedad ni temperatura ambiente, por lo que no aparecen.

### Medidas

| Sensor | Medida 1 | Medida 2 |
|---|---|---|
| Acelerómetro | (0.02, -0.89, -0.04) | (-0.02, -1.04, -0.02) |
| Magnetómetro (μT) | (-21.42, 24.84, 12.84) | (-17.46, -16.08, 27.00) |
| Giroscopio (rad/s) | (-0.05, 0.22, -0.06) | (-0.10, -0.11, -0.01) |
| Luz (lx) | 0 | 1 |
| Contador de pasos | 0 | 0 |
| Proximidad (cm) | 5 | 5 |
| Game Rotation Vector | (-0.05012, 0.70712, 0.70333, -0.05296) | (-0.51628, -0.51205, -0.47181, -0.49865) |
| Gravedad | (0.00, -1.00, 0.01) | (0.02, -1.00, 0.06) |
| Aceleración lineal | (0.03, 0.11, -0.04) | (-0.04, -0.04, -0.08) |
| Rotation Vector | (-0.36508, 0.60765, 0.60299, -0.36589) | (0.18410, 0.70345, 0.65984, 0.18939) |
| GPS (lat, lon) | 28.512620, -16.299170 | 28.512650, -16.299230 |
| Altitud / precisión | 638.3 m / 100.0 m | 633.0 m / 7.1 m |

| Medida 1 | Medida 2 |
|---|---|
| ![Medida 1](Media/Screenshot_1.jpg) | ![Medida 2](Media/Screenshot_4.jpg) |

Otras capturas: [`Screenshot_2.jpg`](Media/Screenshot_2.jpg) y [`Screenshot_3.jpg`](Media/Screenshot_3.jpg).

## Ejercicio 2 - Personaje controlado con los sensores

La escena `Personaje.unity` contiene un suelo, un cubo rojo (`MarcaNorte`) situado en +Z como referencia visual del norte, la cámara y el objeto `Personaje`, que lleva el modelo del pack RFA con su `Animator` y el script `PersonajeSensores`.

La cámara **sigue al personaje sin girar con él** (en `LateUpdate` se mantiene el desplazamiento inicial), de modo que se aprecia cómo el personaje se reorienta.

### Animator Controller

`Personaje.controller` se genera desde `MontarPractica.cs` con estos parámetros:

| Parámetro | Tipo | Uso |
|---|---|---|
| `Direccion` | Int | 0 Idle · 1 RunForward · 2 RunBackward · 3 RunLeft · 4 RunRight · 5 RunForwardLeft · 6 RunForwardRight |
| `Muerto` | Bool | Activa `Death`; al ponerse a `false` vuelve a `Idle` |
| `Attack` | Trigger | Ataque al tocar la pantalla |
| `Jump` | Trigger | Salto al detectar un golpe hacia arriba |

- Los 7 estados de movimiento están conectados entre sí, sin *exit time*, con la condición `Direccion == n`.
- `Attack` y `Jump` entran desde *Any State* (solo si no está muerto) y vuelven a `Idle` al 90 % de la animación.
- `Death` entra desde *Any State* cuando `Muerto` es `true`.
- Las animaciones de movimiento del pack no tenían bucle, así que se activa `loopTime` en sus importadores.

### a. Mirar siempre al norte

- En `Awake` se fuerza `Screen.orientation = ScreenOrientation.LandscapeLeft`.
- Se activa `Input.compass.enabled = true` y, con el permiso concedido, `Input.location.Start()`.
- Cada frame se lee el rumbo con `Input.compass.trueHeading` (si el GPS aún no está en marcha se usa `magneticHeading`) y se gira el personaje a `-(rumbo + offsetBrujula)` en Y, interpolando con **`Quaternion.Slerp`** para que el giro sea suave.
- `trueHeading` se mide respecto a la parte superior del móvil en vertical. En horizontal izquierda la parte superior de la pantalla es el lado derecho del móvil, por eso `offsetBrujula = -90°`.
- Como la rotación no cambia `Direccion`, mientras solo se reorienta el personaje sigue en **Idle**.

### b. Movimiento según la inclinación

- La inclinación se obtiene del **acelerómetro** (`Accelerometer.current`) filtrado con un paso bajo para quedarse con la gravedad.
- **Eje x** (izquierda/derecha): `gravedad.x`.
- **Eje z** (adelante/atrás): por defecto `gravedad.y`, que toma como posición neutra el móvil plano. Marcando `usarEjeZ` se usa `-gravedad.z` (valor invertido), tal como indica el enunciado para el móvil en vertical.
- **Zona muerta**: si `|valor| < 0.1` se considera 0, para que las vibraciones no muevan al personaje.
- El desplazamiento se hace con `transform.Translate(..., Space.Self)` con una velocidad proporcional a la inclinación (máximo `velocidadMaxima = 4`), así que el personaje se mueve lateralmente **sin dejar de mirar al norte**.

| Inclinación del dispositivo | Animación |
|---|---|
| Plano, dentro de la zona muerta | Idle |
| Hacia delante | RunForward |
| Hacia atrás | RunBackward |
| Hacia la izquierda | RunLeft |
| Hacia la derecha | RunRight |
| Adelante + izquierda | RunForwardLeft |
| Adelante + derecha | RunForwardRight |

### c. Rango de latitud y longitud

- La posición se lee con `Input.location.lastData`.
- Hay dos formas de definir el rango válido:
  - **`rangoDesdeInicio = true`** (por defecto): el rango se centra en la primera lectura del GPS, ± `margenMetros` (100 m), convirtiendo metros a grados de latitud y longitud.
  - **`rangoDesdeInicio = false`**: se usan los límites fijos del Inspector (`latitudMin/Max`, `longitudMin/Max`), configurados por defecto en la zona de la ESIT.
- Si el dispositivo sale del rango, se ignora el acelerómetro y el personaje pasa a **Idle**.
- Si permanece fuera más de `segundosHastaMorir` (5 s), se activa `Muerto` y se reproduce **Death**.
- Al volver al rango, `Muerto` vuelve a `false` y el personaje se reinicia en **Idle**.
- Mientras el GPS no tiene señal no se considera que esté fuera de rango.

### d. Attack y Jump

- **Attack**: al tocar la pantalla (`Touchscreen.current.primaryTouch.press.wasPressedThisFrame`, o `Input.GetTouch` como alternativa) se dispara el trigger `Attack`.
- **Jump**: se resta a cada lectura del acelerómetro la gravedad filtrada y se proyecta sobre su dirección para obtener la aceleración vertical. Si supera `umbralSalto` (0.6 g, configurable) se dispara el trigger `Jump`, con una espera mínima de 1 s entre saltos.
- La animación de salto del pack no eleva al personaje, así que la altura se aplica por código con una corrutina que describe una parábola (`alturaSalto = 0.9`).

### Datos de depuración

Con `mostrarDatos` activado se muestra en pantalla la lectura del acelerómetro, el rumbo, la posición GPS, el rango válido y el tiempo que lleva fuera de él, lo que facilita ajustar los parámetros en el móvil.

## Montaje automático y compilación de las APK

`Assets/Editor/MontarPractica.cs` añade el menú **Practica** al editor:

- **Practica → 1. Montar escenas**: pone en bucle las animaciones de movimiento, crea el `Personaje.controller`, las escenas `Sensores` y `Personaje` con sus materiales, y las añade a *Build Settings*. Se ejecuta automáticamente al abrir el proyecto si la escena `Personaje.unity` no existe.
- **Practica → 2. Compilar APKs**: genera dos APK independientes, cada una con su escena, su identificador y su orientación:

| APK | Identificador | Orientación |
|---|---|---|
| `Personaje.apk` | `com.ull.ii.personaje` | Horizontal izquierda |
| `Sensores.apk` | `com.ull.ii.sensores` | Vertical |

Las APK se generan en `Builds/` y se copian a `Apk/`. El registro del proceso se guarda en `Builds/practica_log.txt`.

## Controles

| Entrada | Dónde | Acción |
|---|---|---|
| Girar sobre uno mismo | Móvil | El personaje sigue mirando al norte |
| Inclinar el móvil | Móvil | Mover al personaje |
| Tocar la pantalla | Móvil | Attack |
| Golpe brusco hacia arriba | Móvil | Jump |
| Salir de la zona GPS | Móvil | Idle y, pasados 5 s, Death |
| Flechas | Editor | Mover al personaje |
| Espacio | Editor | Jump |
| Clic izquierdo | Editor | Attack |
| Q / E | Editor | Simular el giro de la brújula |
| O | Editor | Alternar dentro / fuera del rango GPS |

## Recursos utilizados

- Documentación de Unity: [Input System](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest), [LocationService.Start](https://docs.unity3d.com/ScriptReference/LocationService.Start.html) y [Compass](https://docs.unity3d.com/ScriptReference/Compass.html).
- Pack de personaje **RFA** (modelo y animaciones), en `Assets/RFA`.
