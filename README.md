# Sobreviviendo a la Carrera

Roguelite de acción en tiempo real con cámara isométrica y pixel art, hecho en **Unity 6 (6000.6.4f1)** como
proyecto final de la asignatura **Programación de Videojuegos**.

**Alumno:** Christopher Payero Estrella · **Matrícula:** 1-21-0909

**Jugar en línea:** https://christ2723.github.io/SobreviviendoCarrera/ (computadora con teclado y ratón)

![Inicio del nivel en el campus](Documentacion/capturas/05_inicio_nivel1.png)

## De qué trata

Un estudiante de Ingeniería en Sistemas tiene que sobrevivir a la carrera en un recinto UTESA ficticio. Cada intento
recorre **5 niveles**. Cada nivel es una zona del campus con salas de enemigos (bugs, virus y equipos dañados) y un
profesor como jefe al final. Si pierdes, vuelves a la **sala de mejoras** con tus monedas y empiezas otra vez en el
nivel 1, con un mapa nuevo.

### Protagonistas

Se elige uno por intento. Se puede cambiar en el siguiente intento.

| Personaje | Especialidad | Vida | Daño | Defensa | Velocidad |
|---|---|---|---|---|---|
| **Stanley** | Defensa | 125 | 10 | 18 % | 5.3 |
| **Christopher** | Velocidad (también esquiva y dispara más rápido) | 95 | 9 | 5 % | 6.6 |
| **Raidimil** | Daño | 95 | 14.5 | 5 % | 5.5 |

![Personajes](Documentacion/hoja_personajes.png)

### Zonas y jefes

Los niveles 1 a 4 son las cuatro primeras zonas en **orden aleatorio**. El **Auditorio** es siempre el nivel 5.

| Zona | Jefe | Habilidades | Especial |
|---|---|---|---|
| Laboratorio de Programación | **Fausto** | Ventanas de código violetas; llaves `{ }` que se cierran sobre la zona marcada; bucle que se repite | **Programación 2**: repite la secuencia con una variación |
| Biblioteca | **Iván** | Pila de libros LIFO (el último en caer es el primero en salir); ventanas violetas; árbol de nodos dorados que se encienden en orden | **Paralelo**: dos copias atacan a la vez |
| Laboratorio de Redes | **Gioberty** | Rutas de paquetes marcadas en el piso; antena con ondas azules | **Ciberseguridad**: escudo que bloquea, parpadea antes de apagarse y deja una ventana de contraataque (daño ×1.6) |
| Centro de Cómputos | **Santana** | Cronograma en el piso con barras verdes y espacios seguros marcados con ✓; lista de tareas de Gestión | **Ingeniería de Software 1 y 2**: combina las dos en dos etapas |
| Auditorio de Graduación | **Defensa Final** | Los cuatro profesores forman el jurado. Una barra de progreso con 4 fases; en cada fase un profesor hace una versión breve de su habilidad | Fase final: combina dos patrones y siempre deja una ruta visible para esquivar |

Al ganar la Defensa Final, el **Profesor del Proyecto Integrador** entrega el diploma: **"¡Completaste la carrera!"**.

![Defensa Final](Documentacion/capturas/10_defensa_fase4.png)
![Graduación](Documentacion/capturas/12_graduacion_resumen.png)

### Diseño de los profesores y del campus

Los profesores y el campus siguen las hojas de referencia de `Documentacion/referencias/`:

| Profesor | Aspecto | Ataques (como en la hoja) | Especial |
|---|---|---|---|
| **Fausto** | Calvo con pelo a los lados, traje azul marino, corbata roja | Código (ventana violeta) · Sintaxis (`{ }`) | Programación 2: un "2" violeta, anillo y ventanas de código |
| **Iván** | Pelo rizado corto, suéter crema | Código (ventana `</>`) · Estructuras (árbol de nodos dorados) | Paralelo: copias lilas y un chip sobre la cabeza |
| **Gioberty** | Calvo con barba, traje azul marino, corbata azul | Red (cable de red) · Telecom (antena parabólica con ondas) | Ciberseguridad: escudo azul con candado y bits |
| **Santana** | Canoso peinado hacia atrás, saco caqui, camisa celeste | Proyecto (diagrama de Gantt) · Gestión (lista de chequeo) | Ingeniería de Software 1 y 2: tarjetas IS 1 e IS 2 y diagramas verdes |

Cada profesor tiene las animaciones de la hoja: reposo con los brazos cruzados ×4, caminar ×4, cada ataque ×4,
especial ×6, recibir daño ×2 y derrota ×3. El campus usa edificios blancos con franjas verdes y amarillas,
adoquines grises, bancos verdes, faroles de dos globos, árboles, palmeras, jardineras, zafacones, banderas, el mapa
del campus, una carpa verde de UTESA y el monumento blanco con el nombre de cada zona.

![Fausto](Documentacion/hoja_profesor_fausto.png)
![Iván](Documentacion/hoja_profesor_ivan.png)
![Gioberty](Documentacion/hoja_profesor_gioberty.png)
![Santana](Documentacion/hoja_profesor_santana.png)

### Mapas

Cada nivel junta **salas hechas a mano** (8 plantillas de combate, la arena de cada jefe, la entrada del campus y
una cafetería opcional con café que cura). El generador las combina de forma procedimental en cada intento.
El recorrido es lineal: entrada → salas de enemigos → sala del jefe.

- Siempre hay un camino garantizado hasta el jefe; la prueba automática lo comprueba en 750 mapas.
- Las puertas de una sala se cierran hasta vencer a todos sus enemigos.
- La salida del nivel solo se abre al derrotar al jefe.

### Dificultad

Sube un **30 % por nivel** y un **4 % por minuto de juego activo** (hasta +60 %). El tiempo se detiene en pausa.
Los ataques fuertes de enemigos y jefes avisan antes con marcas en el suelo. Todos los jefes tienen barra de vida.

### Monedas y mejoras permanentes

Los enemigos y los jefes sueltan monedas. Las monedas se guardan aunque pierdas. Hay 4 mejoras de 10 niveles cada
una. Se comparten entre los tres personajes y se guardan en el equipo.

| Mejora | Efecto por nivel | Precio |
|---|---|---|
| Salud máxima | +12 % vida máxima | 25 + 20·n + 5·n² |
| Daño | +10 % daño | ídem |
| Defensa | −4 % daño recibido | ídem |
| Velocidad | +4 % velocidad | ídem |

El guardado es un JSON en
`%USERPROFILE%\AppData\LocalLow\Christopher Payero Estrella\Sobreviviendo a la Carrera\progreso.json`.

![Sala de mejoras](Documentacion/capturas/03_sala_de_mejoras.png)

## Controles

| Acción | Tecla |
|---|---|
| Moverse (relativo a la pantalla) | W A S D o flechas |
| Apuntar | Ratón |
| Ataque principal | Clic izquierdo (mantener = ráfaga) |
| Esquivar (invulnerable un instante) | Espacio |
| Pausa (Continuar · Controles · Abandonar intento) | Esc o P (en el navegador a pantalla completa, Esc sale de la pantalla completa: usa P) |

## Cómo abrirlo y jugar

**En el navegador:** https://christ2723.github.io/SobreviviendoCarrera/. El progreso (monedas y mejoras) se guarda en
el navegador. La versión web se compila con el menú **Carrera › Compilar WebGL**, que usa la página propia
`Assets/WebGLTemplates/Carrera` (se ajusta a la ventana y trae botón de pantalla completa).

**Ejecutable de Windows:** `Builds/Windows/SobreviviendoCarrera.exe`. La carpeta `Builds` no se sube al
repositorio; se genera con el menú **Carrera › Compilar Windows**.

**En Unity:**

1. Abre Unity Hub → *Add project from disk* → la carpeta `SobreviviendoCarrera`, con el editor **6000.6.4f1**.
2. Abre la escena `Assets/Scenes/00 Menu.unity` y pulsa **Play**.
3. **Jugar** → elige protagonista y compra mejoras → **COMENZAR INTENTO**.

Escenas: `00 Menu` → `01 Sala de Mejoras` → `02 Partida` (los 5 niveles) → `03 Final` (resumen de victoria o derrota).

## Cómo está hecho

El contenido lo generan scripts de editor desde código: sprites en pixel art, atlas de tiles, música y efectos de
sonido sintetizados, materiales, shaders y escenas. Se reconstruye todo con el menú **Carrera › Construir todo**.

| Archivo | Qué hace |
|---|---|
| `Assets/Editor/ConstructorProyecto.cs` | Ajustes del proyecto, materiales, biblioteca de recursos, escenas y compilación |
| `Assets/Editor/Constructor.Personas.cs` | Estudiantes y profesores (todas las poses) |
| `Assets/Editor/Constructor.Cosas.cs` | Enemigos, efectos, objetos, decoración e iconos |
| `Assets/Editor/Constructor.Atlas.cs` | Pisos, paredes y muebles de cada zona |
| `Assets/Editor/Constructor.Audio.cs` | 26 efectos y 10 pistas de música (merengue, electro, marcha…) |
| `Assets/Editor/Constructor.Escenas.cs` | Interfaz y escenas |
| `Assets/Scripts/Mapa/` | Plantillas de salas, generador procedimental y construcción del mapa |
| `Assets/Scripts/Jefes/` | Los cuatro profesores y la Defensa Final |
| `Assets/Scripts/Mundo/` | Jugador, enemigos, proyectiles, peligros y cámara isométrica |

### Desde la línea de comandos

```bash
UNITY="C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor/Unity.exe"
P="C:/Users/christ23/SobreviviendoCarrera"
# Construir todo
"$UNITY" -batchmode -nographics -projectPath "$P" -executeMethod ConstructorProyecto.ConstruirTodo -quit
# Prueba automática (sin -nographics ni -quit: la prueba cierra Unity al terminar)
"$UNITY" -batchmode -projectPath "$P" -executeMethod PruebaAutomatica.Ejecutar -logFile "$P/Logs/prueba.log"
# Persistencia: segundo proceso, después de la prueba anterior
"$UNITY" -batchmode -projectPath "$P" -executeMethod PruebaAutomatica.Persistencia -logFile "$P/Logs/persistencia.log"
# Ejecutable de Windows
"$UNITY" -batchmode -nographics -projectPath "$P" -buildTarget Win64 -executeMethod ConstructorProyecto.CompilarWindows -quit
```

Los resultados quedan en `Logs/prueba.txt` y `Logs/prueba_persistencia.txt`, y las capturas en
`Documentacion/capturas/`. La prueba usa su propio archivo de guardado (`progreso_prueba.json`), así que no toca
el progreso real.

## Qué se probó

La **prueba automática** juega el juego dentro de Unity simulando teclado y ratón. Pasan **98 de 98**
comprobaciones, más **4 de 4** de persistencia:

- **Menú:** Jugar, Controles y Salir. La sala de mejoras muestra precio, nivel y efecto. Comprar sube el nivel,
  descuenta monedas y se guarda en el disco al instante. Sin monedas no se puede comprar.
- **Selección de personaje:** cada uno de los tres empieza el intento con su sprite y sus estadísticas, con las
  mejoras aplicadas.
- **Controles:** W/D mueven en la dirección correcta de la pantalla, el disparo va hacia el ratón y la esquiva funciona.
- **Combate:** una sala de combate real cierra sus puertas, se completa, las vuelve a abrir y suelta monedas.
  Las monedas de la cafetería esperan allí: no vuelan solas hacia el jugador desde la entrada.
- **Cada jefe desbloquea el siguiente nivel:**
  - La salida está cerrada antes de vencer al jefe.
  - Cada jefe usa todas sus habilidades y su especial.
  - El escudo de Gioberty bloquea y luego abre la ventana de contraataque.
  - Al morir el jefe se abre la salida, y el siguiente nivel es la zona siguiente del orden aleatorio.
- **El quinto jefe lleva a la graduación:**
  - Las 4 fases de la Defensa Final, cada una con su profesor.
  - La fase combinada tiene franjas seguras marcadas.
  - Al final sale el diploma con "¡Completaste la carrera!" y el resumen.
- **Derrota:**
  - La pausa detiene el reloj.
  - Al morir aparece el resumen y se conservan las monedas.
  - El nuevo intento empieza en el nivel 1 con otra semilla y otro mapa.
- **Persistencia (segundo proceso de Unity, como cerrar y abrir el juego):** las mejoras compradas siguen ahí, la
  sala las muestra y Christopher empieza con 118 de vida (95 base + 24 %).
- **Generador:** 750 mapas (150 semillas × 5 niveles) con camino a la sala del jefe y a la salida. Los mapas
  cambian entre intentos. En 30 órdenes de zonas, el Auditorio queda siempre de quinto.
- **El nivel 1 es accesible a los tres:** cada protagonista sin mejoras limpia una sala del nivel 1 con un bot
  que dispara pero nunca esquiva.

## Qué no está verificado

- **Pruebas de juego con personas.** La prueba automática comprueba que todo funciona, pero no si la dificultad
  *se siente* justa ni si los avisos se entienden a la primera. El balance (vida de los jefes, precios) puede
  necesitar ajustes después de jugarlo.
- **Estudiantes y Profesor del Proyecto Integrador.** No vienen en las hojas de referencia; Stanley, Christopher,
  Raidimil y el presidente del jurado se diseñaron a partir de la descripción de texto.
- El ejecutable se compiló y se probó en este equipo con Windows 11, no en otros equipos.
- **Versión web:** se comprobó que la página de GitHub Pages descarga el juego y llega al menú sin errores en
  Microsoft Edge. No se jugó un intento completo en el navegador ni se probó en Chrome, Firefox o Safari, ni en
  computadoras con menos memoria.
