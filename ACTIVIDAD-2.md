# Lost in the Forest · Actividad 2

Un caballero atraviesa el bosque hasta llegar al templo. El escenario es el de la Actividad 1: se conservan el terreno, el sendero y el punto de llegada. La diferencia es que ahora se puede jugar de principio a fin: cinco goblins patrullan distintos tramos del camino y el jugador decide cuándo rodearlos, cuándo correr y cuándo usar la espada para ganar espacio.

## Arrancar y jugar

Abre `Assets/Scenes/PrincipalForest.unity` en la versión de Unity indicada por el proyecto y pulsa **Play**. Si el cursor queda libre, haz clic en la vista Game.

| Control | Acción |
| --- | --- |
| WASD o flechas | Desplazarse |
| Ratón | Orientar la cámara |
| Espacio | Saltar |
| Mayús izquierda | Correr hacia delante |
| F | Aturdir con la espada al goblin más cercano que tengas enfrente |
| R | Volver al comienzo |
| Esc | Liberar el ratón |

El **guardián**, más ancho y con hombrera, ve desde más lejos. El **explorador**, con capucha violeta, reacciona antes al esprint y persigue más deprisa. Si te alcanzan, la partida se reinicia. Al llegar al templo aparece el aviso de victoria; no hace falta derrotar a todos los enemigos.

## Qué cambié y por qué

- **Lectura de los personajes.** El caballero se reconoce de espaldas por la capa carmesí y de perfil por el escudo y el yelmo. Los goblins tienen orejas puntiagudas, colmillos y perfiles distintos. Las cinco patrullas se reparten junto al sendero, con espacio para esquivarlas. Son modelos provisionales hechos con geometría en Unity, sin animaciones ni recursos de personajes de terceros.
- **Apoyo con el terreno.** Se revisaron 230 pinos, troncos y tocones de la escena. Se bajaron 131 pinos y 35 troncos que quedaban separados del suelo. Se mantuvieron sus posiciones horizontales, el tamaño del terreno y el recorrido de la Actividad 1.
- **Código.** `ForestSession` inicia la partida y comprueba la victoria; `ForestWalker` lleva los controles y la cámara; `ForestSentinel` se encarga de las patrullas y persecuciones; `ForestBlockout` construye los modelos. Los avisos son elementos del escenario, no un HUD.

## Comprobar antes de entregar

1. Abrir la escena y verificar el inicio, el movimiento, el giro de cámara y el salto.
2. Seguir el sendero hasta el templo. Comprobar que no hay colisiones que impidan terminar la partida y que las patrullas se pueden rodear.
3. Probar un aturdimiento con **F** y una captura. Comprobar el reinicio automático y, después de ganar, probar **R**.
4. Capturar gameplay real en un vídeo de máximo tres minutos. La entrega requiere también los enlaces públicos al proyecto y a la versión jugable; comprobar que se abren sin iniciar sesión antes de entregarlos.

Para la fase siguiente quedan las animaciones, el HUD, el sonido y el arte definitivo.
