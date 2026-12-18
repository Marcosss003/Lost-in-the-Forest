# Lost in the Forest · Actividad 2

Un caballero atraviesa el bosque hasta llegar al templo. El terreno y el sendero vienen de la primera actividad. Ahora hay doce goblins repartidos en distintos tramos: el camino sigue siendo el mismo, pero toca decidir cuándo seguir andando, cuándo correr y cuándo apartarse de una patrulla.

## Jugar

Abre `Assets/Scenes/PrincipalForest.unity` y pulsa **Play**. En la versión de Windows, abre `LostInTheForest.exe` sin sacarlo de su carpeta. Si el cursor queda libre, haz clic sobre el juego.

| Tecla | Acción |
| --- | --- |
| WASD o flechas | Mover al caballero |
| Ratón | Orientar la cámara y girar al caballero |
| Mayús izquierda | Correr hacia delante |
| Espacio | Saltar |
| F | Atacar con la espada |
| R | Volver al comienzo |
| Tab | Mostrar u ocultar los controles |
| Esc | Liberar el ratón |

El **explorador** oye mejor y corre más. El **guardián**, más alto y robusto, te ve de más lejos. Los seis exploradores de bufanda violeta caen de un golpe; los seis guardianes con hombrera de hierro resisten dos. Si un goblin levanta el arma, aún puedes esquivar o interrumpir su ataque. Al caer, deja de perseguirte y de atacar. El objetivo es llegar al templo; no tienes que derrotarlos a todos.

## Cómo funciona

- `ForestSession` inicia la partida, reparte las patrullas y gestiona la victoria, la derrota y el reinicio. El golpe se resuelve cuando avanza el movimiento de la espada, no en el instante en que se pulsa **F**.
- `ForestWalker` lleva los controles y la cámara. `ForestSentinel` decide cuándo patrullar, seguir un rastro o atacar. La persecución tiene un límite para que un goblin no te siga por todo el mapa.
- `ForestBlockout` monta la armadura y añade accesorios a los goblins. `ForestWalkCycle` anima al caballero y `ForestGoblinMotion` reproduce la animación de los goblins, incluida su caída. Las poses cambian al correr, saltar, girar o atacar sin cambiar el tamaño de las colisiones.
- Se revisaron 230 elementos del bosque. Se corrigió la altura de 131 pinos y 35 troncos sin moverlos a otro sitio ni ampliar el terreno.

Los modelos externos y sus licencias se detallan en [ART-CC0.md](ART-CC0.md).

## Verificación

Una prueba automática hizo que el caballero recorriera **323 metros con colisiones** y activara la victoria en el templo. También comprobó el reinicio, la alternancia de los pasos, el salto y la carrera del caballero, el seguimiento goblin y la posibilidad de interrumpir un ataque. En la edición de combate se comprobaron por separado los doce enemigos, los golpes necesarios para vencer a cada tipo y el reinicio. Estas pruebas no sustituyen una partida manual con teclado y ratón.

Para el vídeo conviene mostrar el inicio, una persecución, el uso de la espada y la llegada al templo. El vídeo no debe pasar de tres minutos.
