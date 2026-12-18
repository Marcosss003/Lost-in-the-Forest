# Lost in the Forest · Actividad 2

Cambios sobre la base de GitHub `232cb6a`. Se conserva la escena y todo el arte de la Actividad 1. No se añade HUD, banda sonora, animaciones ni se amplía el mapa.

## Jugar

Abre el proyecto con la versión indicada en Unity Hub y abre `Assets/Scenes/PrincipalForest.unity`. Pulsa **Play** y, si el ratón no queda capturado, haz clic en la vista Game.

- **WASD o flechas:** mover. **Ratón:** mirar. **Espacio:** saltar. **Mayús izquierda:** correr hacia delante.
- Sigue el camino hasta el templo. El vigilante patrulla cerca de su marcador: evita su campo de visión y no corras cerca de él. Si te alcanza, vuelves al inicio.
- Al llegar al marcador del templo se muestra el final. **R** reinicia; **Esc** libera el ratón.

## Cómo está conectado

`ForestSession` inicia la partida al cargar PrincipalForest y enlaza PlayerSpawn, EnemySpawn, LevelEnd y la cámara de la escena. `ForestWalker` usa el Input System del proyecto y un CharacterController. `ForestSentinel` alterna entre patrullar y perseguir según distancia, ángulo, visibilidad y si corres. Los marcadores de inicio siguen en la escena para poder recolocarlos; se ocultan durante la partida. Los mensajes son carteles del mundo, no un HUD.

## Prueba de juego antes de entregar

1. Abrir la consola sin errores, entrar en Play y comprobar que la cámara aparece sobre el terreno, junto al inicio.
2. Recorrer a pie el camino íntegro y saltar un desnivel bajo. Revisar que no haya árboles, pendientes o colisiones que bloqueen el recorrido principal.
3. Probar cerca del vigilante: pasar sin correr fuera de su campo visual, luego correr cerca. Si te alcanza, deben reiniciarse tanto el jugador como la patrulla.
4. Llegar a la marca del templo, comprobar el cartel final y probar R. Comprobar también Esc y clic para recuperar el ratón.
5. En **File → Build Profiles → perfil activo → Scene List**, confirmar que PrincipalForest figura primero; un perfil local puede tener su propia lista. Exportar a una carpeta vacía y repetir una partida completa en el ejecutable o en la versión web. Confirmar el enlace de itch.io en una ventana de incógnito antes de entregar.

Esta copia no incluye un ejecutable ni una publicación en GitHub o itch.io.
