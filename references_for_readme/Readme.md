# Práctica 9 - Micrófono y Cámara

**Asignatura:** Interfaces Inteligentes  
**Universidad:** Universidad de La Laguna  
**Titulación:** Grado en Ingeniería Informática  
**Curso:** 2026/2027  
**Fecha:** 27 de noviembre de 2026

## Índice

1. [Descripción](#descripción)
2. [Requisitos y ejecución](#requisitos-y-ejecución)
3. [Estructura del proyecto](#estructura-del-proyecto)
4. [Ejercicio 1 - Sonidos en la escena de los guerreros](#ejercicio-1---sonidos-en-la-escena-de-los-guerreros)
5. [Ejercicio 2 - Reproducir el micrófono por los altavoces](#ejercicio-2---reproducir-el-micrófono-por-los-altavoces)
6. [Ejercicio 3 - Mostrar la cámara en la pantalla](#ejercicio-3---mostrar-la-cámara-en-la-pantalla)
7. [Ejercicio 4 - Nombre de la cámara en consola](#ejercicio-4---nombre-de-la-cámara-en-consola)
8. [Ejercicio 5 - Captura de fotogramas](#ejercicio-5---captura-de-fotogramas)
9. [Controles](#controles)
10. [Recursos utilizados](#recursos-utilizados)

## Descripción

El objetivo de esta práctica es trabajar con **componentes de entrada** en Unity: el **micrófono** y la **cámara** del ordenador. Para ello se usan las clases `Microphone`, `AudioSource`/`AudioClip`, `WebCamTexture` y `Texture2D` del paquete `UnityEngine`.

El enunciado completo está en [`Docs/Pract_CamaraMicro.pdf`](Docs/Pract_CamaraMicro.pdf).

## Requisitos y ejecución

- **Unity** 6000.5.11f1 (Unity 6).
- Un micrófono y una webcam conectados al equipo. En macOS hay que conceder permiso de micrófono y cámara a Unity la primera vez.

Para probar cada ejercicio, abrir la escena correspondiente en `Assets/Scenes/` y pulsar *Play*:

| Escena | Ejercicios |
|---|---|
| `AudioScene.unity` | 1 |
| `MicrophoneScene.unity` | 2 |
| `CamaraScene.unity` | 3, 4 y 5 (además incluye el micrófono del ejercicio 2) |

## Estructura del proyecto

```
Assets/
├── Scenes/        AudioScene, MicrophoneScene, CamaraScene
├── Scripts/       CylinderCollision.cs, Movement.cs, Sound.cs, Recorder.cs, TV.cs
├── Sounds/        Clips de audio del ejercicio 1
└── ...            Assets importados (guerreros, altavoces, televisión)
Clips/             Vídeos de demostración de cada ejercicio
Docs/              Enunciado de la práctica
Screenshots/       Fotogramas capturados con la webcam (ejercicio 5)
```

| Script | Función |
|---|---|
| `CylinderCollision.cs` | Lanza el evento `OnCubeHit` cuando el cilindro choca con el cubo. |
| `Movement.cs` | Al recibir `OnCubeHit`, el guerrero empieza a moverse hacia su objetivo. |
| `Sound.cs` | Reproduce un sonido distinto según el objeto con el que choca el guerrero. |
| `Recorder.cs` | Graba el micrófono y lo reproduce por el `AudioSource` de los altavoces. |
| `TV.cs` | Muestra la webcam en la pantalla de la televisión y guarda fotogramas en PNG. |

## Ejercicio 1 - Sonidos en la escena de los guerreros

> *Utilizar la escena de los guerreros y activar la reproducción de alguno de los sonidos de la carpeta adjunta cuando un guerrero alcanza algún objetivo.*

En `AudioScene` hay dos grupos de guerreros (los *Footman*, con la etiqueta `Knight`, y los *Lich*, con la etiqueta `Villain`), un cubo (`Cube`) y un cilindro que el jugador mueve.

- Cuando el cilindro golpea el cubo, `CylinderCollision` lanza el evento `OnCubeHit`.
- Todos los guerreros están suscritos a ese evento mediante `Movement`, y en ese momento empiezan a desplazarse hacia su objetivo con `Rigidbody.MovePosition`.
- Cada guerrero tiene un `AudioSource` y el script `Sound`. En `OnCollisionEnter` se comprueba la etiqueta del objeto alcanzado y se reproduce el clip correspondiente con `PlayOneShot`:

| Objeto alcanzado | Sonido |
|---|---|
| Cubo (`Cube`) | `relaxing-music-viking-horn` (cuerno vikingo) |
| Caballero (`Knight`) | Espada (`sword-slash` o `katana`, según el guerrero) |
| Villano (`Villain`) | Espada (`katana` o `sword-slash`, según el guerrero) |

Los clips se asignan desde el Inspector arrastrando los assets de `Assets/Sounds/`.

**Demostración:** [`Clips/exercise_1.mp4`](Clips/exercise_1.mp4)

## Ejercicio 2 - Reproducir el micrófono por los altavoces

> *Crear una escena en un espacio abierto con una pantalla central y altavoces que, al pulsar la tecla R, reproduzcan el sonido que se obtenga por el micrófono.*

`MicrophoneScene` contiene un plano, una televisión central y dos altavoces. El objeto `Speakers` lleva un `AudioSource` y el script `Recorder`.

Funcionamiento de `Recorder.cs`:

1. En `Start` se obtiene el `AudioSource` y se **listan los micrófonos disponibles** con `Microphone.devices`, tal como recomienda la nota del enunciado. Si no hay ninguno se muestra un error y el script se desactiva; si hay varios se elige el indicado en `microphoneIndex`.
2. Se consulta `Microphone.GetDeviceCaps` para ajustar la frecuencia (por defecto 44100 Hz) al rango que admite el dispositivo.
3. Hay dos modos, seleccionables con la variable `liveMode` del Inspector:
   - **Grabar y reproducir** (por defecto): mientras se mantiene pulsada **R** se graba con `Microphone.Start`. Al soltarla se llama a `Microphone.End`, el clip se recorta a los muestreos realmente grabados (`Microphone.GetPosition`) y se reproduce por los altavoces.
   - **Directo**: al pulsar **R** el micrófono se reproduce en bucle por los altavoces casi en tiempo real.
4. Con **E** se detiene la reproducción y se finaliza la captura con `Microphone.End`.

Parámetros configurables desde el Inspector: `microphoneIndex`, `recordSeconds` (duración máxima, 10 s), `frequency` y `liveMode`.

**Demostración:** [`Clips/exercise_2.mp4`](Clips/exercise_2.mp4)

## Ejercicio 3 - Mostrar la cámara en la pantalla

> *Usar lo que capta la cámara para reproducirlo en una pantalla ubicada en la escena anterior.*

`CamaraScene` parte de la escena del ejercicio 2 y añade el script `TV` a la pantalla de la televisión.

- En `Start` se obtiene el material mediante `GetComponent<Renderer>().material` y se crea un `WebCamTexture` con la cámara seleccionada, que se asigna a `material.mainTexture`.
- En `Update` se controla la captura:
  - **S** → `webcamTexture.Play()` (inicia la imagen en la pantalla).
  - **Espacio** → `webcamTexture.Pause()`.
  - **P** → `webcamTexture.Stop()`.

Igual que con el micrófono, primero se recuperan los dispositivos con `WebCamTexture.devices`, se gestiona el caso de que no haya ninguno y se elige uno con `cameraIndex`.

## Ejercicio 4 - Nombre de la cámara en consola

> *Se debe mostrar el nombre de la cámara en la consola.*

Al arrancar, `TV.cs` escribe en la consola la lista de cámaras disponibles con su índice y después la cámara seleccionada:

```
Cámara disponible [0]: ...
Cámara disponible [1]: ...
Cámara seleccionada: ...
```

## Ejercicio 5 - Captura de fotogramas

> *Debe ser posible capturar fotogramas aislados y conservarlos como imágenes fijas, usando un `Texture2D` y guardándolo en un fichero.*

Al pulsar **X** se llama a `TakeSnapshot()`:

1. Se comprueba que la cámara esté emitiendo imagen (si no, se avisa de que hay que pulsar S primero).
2. Se crea un `Texture2D` del tamaño de la webcam, se copian los píxeles con `SetPixels(webcamTexture.GetPixels())` y se llama a `Apply()`.
3. Se codifica a PNG con `EncodeToPNG()` y se guarda con `File.WriteAllBytes` en la carpeta `Screenshots/` de la raíz del proyecto, con nombres consecutivos (`1.png`, `2.png`, ...) gracias a `captureCounter`.
4. Se libera la textura temporal con `Destroy`.

La ruta completa de cada fotograma guardado se muestra en la consola.

### Capturas obtenidas

| | |
|---|---|
| ![Captura 1](Screenshots/1.png) | ![Captura 2](Screenshots/2.png) |
| ![Captura 3](Screenshots/3.png) | ![Captura 4](Screenshots/4.png) |

**Demostración de los ejercicios 3, 4 y 5:** [`Clips/exercise_345.mp4`](Clips/exercise_345.mp4)

## Controles

| Tecla | Escena | Acción |
|---|---|---|
| **R** | Micrófono / Cámara | Grabar (mantener) y reproducir al soltar · en modo directo, escuchar el micrófono |
| **E** | Micrófono / Cámara | Parar el micrófono y la reproducción |
| **S** | Cámara | Iniciar la imagen de la webcam en la televisión |
| **Espacio** | Cámara | Pausar la imagen |
| **P** | Cámara | Detener la imagen |
| **X** | Cámara | Guardar un fotograma en `Screenshots/` |

## Recursos utilizados

- Documentación de Unity: [Microphone](https://docs.unity3d.com/ScriptReference/Microphone.html) y [WebCamTexture](https://docs.unity3d.com/ScriptReference/WebCamTexture.html).
- Assets de la Unity Asset Store: *Mini Legion Footman PBR HP Polyart*, *Mini Legion Lich PBR HP Polyart*, *Speakers PBR* y *TV LED 30"*.
- Sonidos de la carpeta adjunta del enunciado: `katana`, `sword-slash` y `relaxing-music-viking-horn`.
