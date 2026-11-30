# 🎓 El Foráneo de Tula: Misión Colegiatura

![Unity](https://img.shields.io/badge/Unity-6000.3.23f1-000000?logo=unity&logoColor=white)
![Lenguaje](https://img.shields.io/badge/Lenguaje-C%23-512BD4)
![Plataforma](https://img.shields.io/badge/Plataforma-Windows%2064%20bits-0078D6)
![Género](https://img.shields.io/badge/Género-Aventura%20y%20acción%202D-2E7D32)

> Es el último día de reinscripción en la UTTT y el sistema cierra a las **6:00 PM**. Reúne **2,000 UTcoins**, evita a los policías y paga tu colegiatura antes de que se acabe el tiempo.

Videojuego 2D en pixel art con vista superior, desarrollado en Unity para la materia **Creación de Videojuegos** de la **Universidad Tecnológica de Tula-Tepeji (UTTT)**.

![Cinemática del pago a la Rectora, con el sello ¡Inscrito!](docs/capturas/cinematica.png)

## 📑 Contenido

- [Historia](#historia)
- [Cómo se juega](#como-se-juega)
- [Controles](#controles)
- [Niveles](#niveles)
- [Mecánicas](#mecanicas)
- [Capturas](#capturas)
- [Instalación](#instalacion)
- [Crear el ejecutable](#crear-el-ejecutable)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Arquitectura](#arquitectura)
- [Ajustar la dificultad](#ajustar-la-dificultad)
- [Trabajo en equipo](#trabajo-en-equipo)
- [Solución de problemas](#solucion-de-problemas)
- [Equipo](#equipo)
- [Créditos y licencias](#creditos-y-licencias)

<a id="historia"></a>

## 📖 Historia

Un estudiante foráneo descubre que no ha pagado su colegiatura y que el sistema está por cerrar. Como no tiene dinero, recorre el campus para recoger objetos y cumple encargos en los edificios de las carreras. **Duni**, una compañera, le compra lo que encuentra, mientras los policías intentan atraparlo. Al reunir el dinero, debe llegar a Rectoría y pagarle a la **Rectora**.

<a id="como-se-juega"></a>

## 🎯 Cómo se juega

1. Completa las misiones de los cuatro edificios.
2. Recoge botellas, piedras y palos, y véndeselos a Duni.
3. Evita a los policías o usa un palo para aturdirlos.
4. Reúne 2,000 UTcoins para abrir el portón de Rectoría.
5. Págale a la Rectora antes de las 6:00 PM.

| Resultado | Condición |
|---|---|
| 🏆 **Victoria** | Le pagas a la Rectora |
| ⏰ **Game Over** | Dan las 6:00 PM antes de que pagues |
| 📝 **Game Over** | Pierdes toda tu salud y repruebas el examen remedial; puedes volver a intentarlo |

### ¿De dónde salen las UTcoins?

| Fuente | UTcoins |
|---|---:|
| 4 misiones | 1,650 |
| 5 botellas (25 c/u) | 125 |
| 5 piedras (20 c/u) | 100 |
| 5 palos (35 c/u) | 175 |
| **Total al completar las misiones y vender los 15 objetos del campus** | **2,050** |

Las misiones por sí solas no alcanzan: también necesitas recoger y vender objetos.

<a id="controles"></a>

## 🎮 Controles

| Tecla | Acción |
|---|---|
| `W` `A` `S` `D` o flechas | Moverse en 8 direcciones |
| `E` | Interactuar, recoger objetos, avanzar diálogos y cerrar introducciones |
| `Espacio` o clic izquierdo | Golpear con el palo hacia donde apunta el mouse |
| `Enter` o `Espacio` | Avanzar diálogos y cerrar introducciones |
| `Esc` | Abrir o cerrar la pausa, cerrar la tienda o saltar la cinemática (hasta antes del diálogo final) |

En el examen remedial puedes responder con las flechas, `W` `A` `S` `D` o el mouse.

<a id="niveles"></a>

## 🏫 Niveles

| Nivel | Lugar | Misión | Recompensa |
|:---:|---|---|---:|
| 1 | **TICs** | Reiniciar 3 terminales que perdieron la conexión | 400 |
| 2 | **Química** | Recoger 3 frascos y acomodarlos en el estante | 400 |
| 3 | **Contabilidad** | Archivar documentos en 3 archiveros | 400 |
| 4 | **Desarrollo de Negocios** | Entregar cuestionarios en 3 puestos | 450 |
| Especial | **Aula del remedial** | Aprobar el examen para recuperar la salud | — |
| Final | **Rectoría** | Pagar 2,000 UTcoins | 🎓 |

Los cuatro niveles tienen una pantalla de introducción. Al completar uno, su entrada se cierra y se marca con una palomita. Todas las entradas se vuelven a abrir en una partida nueva.

<a id="mecanicas"></a>

## ⚙️ Mecánicas

### ⏱️ Tiempo

El reloj va de **2:00 a 6:00 PM** y dura 12 minutos reales. Se pausa en los diálogos, la tienda, las introducciones, el menú de pausa, la cinemática y el examen. Hay avisos a las 5:00 y a las 5:30 PM; desde las 5:30, la hora se muestra en rojo.

### 👮 Policías

Dos policías patrullan el campus. Los edificios y las paredes les tapan la vista, pero pueden rodear obstáculos para perseguirte. **Solo uno puede perseguirte a la vez.** Si te alcanza, te regaña, te golpea con su macana, te quita medio termo de salud y te empuja.

### 🪵 Palo

Cuando tienes al menos un palo, puedes golpear hacia el mouse y **aturdir a los policías durante 1.5 segundos**. El palo no se gasta al golpear, pero ya no podrás atacar si vendes todos los que tienes.

### 🛒 Duni

Duni recorre el campus con un letrero que muestra su nombre. Al hablar con ella, puedes vender objetos de uno en uno, todos los de un tipo o todo tu inventario.

### 📝 Examen remedial

Si te quedas sin salud, debes aprobar un examen de **75 segundos**:

1. **Memoria:** repite secuencias de 5 y 7 botones.
2. **Cálculo rápido:** responde correctamente 4 preguntas, con 6 segundos para cada una.
3. **Al revés:** repite una secuencia de 5 botones en orden inverso.

Repruebas si acumulas **3 faltas** o se acaba el tiempo. El reloj del examen se detiene mientras se muestran las secuencias y los mensajes. Si apruebas, recuperas toda tu salud y conservas tus UTcoins.

<a id="capturas"></a>

## 📸 Capturas

| Nivel 1: TICs | Nivel 2: Química |
|:---:|:---:|
| ![Terminales con alertas en TICs](docs/capturas/nivel1-tics.png) | ![Frasco sobre una mesa y estante vacío en Química](docs/capturas/nivel2-quimica.png) |
| **Nivel 3: Contabilidad** | **Nivel 4: Desarrollo de Negocios** |
| ![Archiveros desordenados y papeles en el suelo](docs/capturas/nivel3-contabilidad.png) | ![Personal esperando sus cuestionarios](docs/capturas/nivel4-negocios.png) |
| **Policía con macana y Duni** | **Rectoría** |
| ![Golpe de un policía en el campus, cerca de Duni](docs/capturas/policia.png) | ![Rectora en su escritorio](docs/capturas/rectoria.png) |

![Pantalla de victoria](docs/capturas/victoria.png)

<a id="instalacion"></a>

## 🚀 Instalación

### Requisitos

- [Unity Hub](https://unity.com/download) y **Unity 6000.3.23f1**
- [Git](https://git-scm.com/) y [Git LFS](https://git-lfs.com/)
- Conexión a internet la primera vez, para descargar los paquetes
- Para crear el ejecutable, soporte de compilación para Windows en Unity

> [!IMPORTANT]
> Las imágenes se guardan con **Git LFS**. Instálalo antes de clonar el proyecto. Si descargas el repositorio desde **Code > Download ZIP**, es posible que no se incluyan las imágenes.

### Pasos

1. Elige una ruta corta, por ejemplo `C:\Juegos`, y clona el repositorio. Si es privado, necesitas tener acceso:

   ```bash
   git lfs install
   git clone https://github.com/Elrorro334/El_foraneo_tula.git
   cd El_foraneo_tula
   git lfs pull
   ```

2. En Unity Hub, selecciona **Add > Add project from disk** y elige la carpeta `El_foraneo_tula`.
3. Abre el proyecto con **Unity 6000.3.23f1**. La primera importación puede tardar varios minutos.
4. Abre `Assets/Scenes/MenuPrincipal.unity` y presiona **Play**.

<a id="crear-el-ejecutable"></a>

## 📦 Crear el ejecutable

1. En Unity, abre **File > Build Profiles**.
2. Selecciona **Windows** con arquitectura de 64 bits.
3. Comprueba que estén activas las 10 escenas y que `MenuPrincipal` sea la primera.
4. Selecciona **Build** y elige una carpeta vacía llamada `Builds`, que Git ya ignora.

Para compartir el juego, incluye **todos los archivos generados**, excepto las carpetas cuyo nombre termine en `DoNotShip`. El `.exe` no funciona por sí solo.

<a id="estructura-del-proyecto"></a>

## 🗂️ Estructura del proyecto

```text
El_foraneo_tula/
├── Assets/
│   ├── Palettes/               Paleta para dibujar los mapas
│   ├── Resources/              Jugador y sprites que se cargan por código
│   ├── Scenes/                 Escenas del juego
│   ├── Scripts/                Scripts de C#
│   ├── Settings/               Configuración de URP
│   ├── Sprites/                Personajes, misiones, letreros e interfaz
│   ├── Tiles/                  Tiles usados en los mapas
│   └── TopDown 2D RPG BE3/     Paquete de sprites de Goldmetal
├── Packages/                   Paquetes de Unity
├── ProjectSettings/            Configuración del proyecto
├── docs/capturas/              Imágenes de este README
└── README.md
```

### Escenas

| Escena | Función |
|---|---|
| `MenuPrincipal` | Objetivo, controles e inicio |
| `MundoExterior` | Campus, Duni, policías y objetos |
| `EdificioTics`, `EdificioQuimica`, `EdificioConta` y `EdificioNegocios` | Niveles 1 a 4 |
| `EdificioRectoria` | Pago y cinemática final |
| `AulaRemedial` | Segunda oportunidad |
| `Victoria` y `GameOver` | Pantallas finales |

<a id="arquitectura"></a>

## 🧩 Arquitectura

`GameManager` conserva los datos de la partida al cambiar de escena. Cuando cambian las monedas, la salud, los objetos o las misiones, avisa a los demás sistemas mediante **eventos**. Todos los elementos con los que puede interactuar el jugador usan la interfaz `IInteractable`.

```mermaid
flowchart LR
    Jugador[PlayerMovement y PlayerInteractor] -->|tecla E| Interfaz[IInteractable]
    Interfaz --> Objetos[CollectibleItem]
    Interfaz --> Duni[DuniMerchant]
    Interfaz --> Misiones[MissionObjective]
    Interfaz --> Rectora[RectoraNPC]
    Misiones --> Encargado[BuildingMissionManager]
    Objetos --> GM[(GameManager)]
    Duni --> Tienda[DuniShopUI] --> GM
    Encargado --> GM
    Rectora --> Cinematica[PaymentCutscene]
    Rectora --> GM
    Policia[PoliceAI] -->|daño| Jugador
    Jugador --> GM
    GM -->|eventos| HUD[GameHUD]
    GM -->|eventos| Accesos[ScenePortal y CoinGate]
    Reloj[GameClock] -->|6:00 PM| GM
```

| Sistema | Scripts |
|---|---|
| **Partida** | `GameManager`, `GameClock` |
| **Jugador y cámara** | `PlayerMovement`, `PlayerInteractor`, `PlayerStickAttack`, `PlayerWalkAnimator`, `CameraFollow` |
| **Interacción y tienda** | `IInteractable`, `CollectibleItem`, `DuniMerchant`, `DuniShopUI` |
| **Misiones** | `BuildingMissionManager`, `MissionObjective`, `MissionObjectiveVisual`, `LevelIntroUI` |
| **Policías** | `PoliceAI`, `PoliceBaton` |
| **Recorridos** | `CampusNavigator`, `CampusRoamer` |
| **Accesos** | `ScenePortal`, `SpawnPoint`, `CoinGate` |
| **Remedial y final** | `RemedialMinigame`, `RectoraNPC`, `PaymentCutscene` |
| **Interfaz** | `GameHUD`, `DialogueSystem`, `GameMenusUI`, `SceneMenuController`, `UIHelper`, `PixelText`, `PixelFont` |
| **Animaciones y letreros** | `NPCSpriteAnimator`, `BobbingMarker`, `WorldSign` |

### Detalles técnicos

- **Búsqueda de caminos:** `CampusNavigator` crea una cuadrícula a partir de las colisiones de la escena y usa el algoritmo **A\***. Las rutas se adaptan al mapa.
- **Comportamiento de los policías:** `PoliceAI` usa una máquina de estados: `Patrol`, `Noticing`, `Chase` y `Confused`.
- **Textos en pixel art:** `PixelText` y `PixelFont` usan una fuente propia de 5×7, con acentos y signos en español.
- **Mapas:** los Tilemaps separan el piso, las paredes o los edificios, y los adornos.

### Tecnologías

| Tecnología | Uso |
|---|---|
| Unity 6.3 (6000.3.23f1) | Motor del juego |
| C# | Programación |
| Universal Render Pipeline 17.3.0 | Renderizado 2D |
| Tilemaps y Physics 2D | Escenarios y colisiones |
| uGUI | Interfaz |
| Git y Git LFS | Control de versiones |

<a id="ajustar-la-dificultad"></a>

## 🎚️ Ajustar la dificultad

| Elemento | Dónde se cambia |
|---|---|
| **Velocidad, visión, reacción y persecución** | Componente `Police AI` de `Policia_1` y `Policia_2`, en `MundoExterior` |
| **Duración de la partida** | `RealSecondsPerHour`, en [`GameClock.cs`](Assets/Scripts/GameClock.cs): `180f` equivale a 12 minutos |
| **Tiempo, faltas y fases del examen** | Componente `Remedial Minigame`, en `AulaRemedial` |
| **Recompensa de cada nivel** | `MissionManager`, en la escena de cada edificio |
| **Precios de los objetos** | Constantes de [`DuniShopUI.cs`](Assets/Scripts/DuniShopUI.cs) |

> [!NOTE]
> Los valores guardados en una escena tienen prioridad sobre los valores iniciales del script. Si cambias las recompensas o los precios, comprueba que el jugador aún pueda reunir 2,000 UTcoins.

<a id="trabajo-en-equipo"></a>

## 🤝 Trabajo en equipo

1. Antes de empezar, guarda tu trabajo y descarga los cambios del equipo:

   ```bash
   git pull
   ```

2. Al terminar, guarda las escenas y el proyecto en Unity. Después revisa y guarda tus cambios en Git:

   ```bash
   git status
   git add .
   git commit -m "Describe tus cambios"
   ```

3. Descarga los cambios más recientes y sube los tuyos:

   ```bash
   git pull
   git push
   ```

**Recomendaciones:**

- Incluye siempre los archivos `.meta`; Unity los usa para conservar las referencias.
- Eviten editar la misma escena al mismo tiempo, porque los conflictos son difíciles de resolver.
- Si `git pull` marca un conflicto, resuélvelo antes de hacer `git push`.
- No uses `git push --force` en `main`.
- No agregues `Library`, `Temp`, `Logs` ni `UserSettings`.

<a id="solucion-de-problemas"></a>

## 🛠️ Solución de problemas

| Problema | Qué hacer |
|---|---|
| **Faltan imágenes** | Cierra Unity, ejecuta `git lfs install` y `git lfs pull`, y vuelve a abrir el proyecto |
| **Unity no encuentra archivos de sus paquetes** | Cierra Unity y mueve el proyecto a una ruta corta, por ejemplo `C:\Juegos` |
| **Faltan referencias a scripts o sprites** | Comprueba que se hayan descargado todos los archivos `.meta` |
| **Unity pide cambiar la versión del proyecto** | Cancela y ábrelo con Unity 6000.3.23f1 |
| **El `.exe` no abre** | Comprueba que esté junto a los demás archivos generados |
| **Windows muestra "Windows protegió su PC"** | El juego no tiene firma digital. Si lo descargaste de la entrega oficial del equipo, selecciona **Más información > Ejecutar de todas formas** |

<a id="equipo"></a>

## 👥 Equipo

- **Diego Parra Cruz**
- **Omar Picazo Aranzolo**
- **Rodrigo Sánchez Cruz**

**Materia:** Creación de Videojuegos<br>
**Maestro:** Alejandro Castillo Martínez<br>
**Universidad Tecnológica de Tula-Tepeji (UTTT), 2026**

<a id="creditos-y-licencias"></a>

## 📜 Créditos y licencias

- **Top-Down 2D RPG (BE3):** © 2021 [Goldmetal](https://www.goldmetal.co.kr). El paquete permite su uso con la condición de dar crédito a Goldmetal.
- Los demás recursos gráficos pertenecen a sus respectivos autores y pueden tener sus propias condiciones de uso.

Este es un proyecto académico. El repositorio no incluye una licencia general para reutilizar su código o sus recursos.
