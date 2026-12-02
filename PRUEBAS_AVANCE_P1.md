# Diablo Huma: Guardián de los Andes · Proyecto Final

*(Empezó como el documento del Avance Parcial 1; las secciones de las Fases 1 a 8 son del Proyecto Final.)*

## Idea del juego
Plataformas 2D con identidad andina ecuatoriana. Durante el **Inti Raymi**, los **Supay** (espíritus de la oscuridad) roban los **Inti**, los soles sagrados. El **Diablo Huma**, guardián de los Andes, usa su **látigo sagrado** para vencerlos, recuperar todos los Inti y devolver la luz a su pueblo.

**Flujo:** Menú principal → Historia (6 escenas narradas, solo la primera vez) → Mapa de los Andes → Nivel 1 (Gran Supay) → recompensa: látigo gancho y se abre el Nivel 2 → Nivel 2 (bosque, persecución y Ukuku) → ¡Juego completado! → Créditos.

## Cómo se cumple cada punto de la rúbrica

| Punto | Implementación | Archivos |
|---|---|---|
| **Idea del juego** | Menú con título y personajes, e historia con texto animado letra por letra, fundidos y zoom del fondo | `MenuPrincipal.cs`, `Historia.cs` |
| **Movimiento fluido** | Aceleración y frenado, salto variable, *coyote time*, *jump buffer*, caída rápida, detector de suelo con `OverlapBox`, Rigidbody interpolado y material sin fricción | `MovimientoJugador.cs` |
| **Animaciones** | Personaje: idle, caminar, saltar y latigazo. Supay: flotar, herido y disparar (Animator con 3 estados). Cóndor que aletea. Bola de fuego animada. Monedas que giran | `Generados/Animaciones/*` |
| **Colisiones y detectores** | Látigo con hitbox (`IGolpeable`), pisotón sobre enemigos, daño con empuje, pinchos, caída al vacío, monedas, power-ups, puntos de control y meta bloqueada hasta tener todos los Inti | `EnemigoSupay.cs`, `Pinchos.cs`, `PuntoControl.cs`, `MetaNivel.cs` |
| **Mecánica original: máscara de dos caras** | Tecla C: cara **Inti** (sol, látigo normal) o **Killa** (luna: látigo de fuego con doble daño, más salto y más velocidad). Nace del Aya Huma real, cuya máscara tiene dos caras | `MascaraDual.cs` |
| **Gráficos** | Suelo de piedra andina (muro inca) con pasto, en mosaico; HUD con Canvas e íconos (máscara = vidas, sol = Inti, sol/luna = cara actual) y botones en pausa y final | `HUDJuego.cs`, `HUD_Canvas` |
| **Jefe final** | Gran Supay con 3 ataques (abanico de fuego, embestida y lluvia de rocas), fase 2 furiosa, barra de vida y arena que se cierra | `JefeSupay.cs`, `ZonaJefe.cs` |
| **Ambiente** | Fondo parallax de 4 capas (cielo, nubes, colinas con terrazas y pasto en primer plano), *hit-stop*, sacudida de cámara, polvo y 10 sonidos sintetizados por código | `CapaParallax.cs`, `Audio/Generados` |
| **Instanciación** | Rocas que caen (generador), bolas de fuego del Supay tirador, power-ups que sueltan los enemigos y efectos de partículas (`Destello`) | `GeneradorRocas.cs`, `ProyectilFuego.cs`, `PowerUp.cs`, `Destello.cs` |
| **Pruebas y depuración** | Lista de pruebas (abajo), errores corregidos y *Gizmos* para ver en la escena el área del látigo, el detector de suelo, la patrulla y el rango de visión | |

## Errores encontrados y corregidos
1. **Detección de suelo:** `OnCollisionExit2D` ponía `enSuelo = false` al dejar de tocar *cualquier* objeto (por ejemplo, una pared), lo que impedía saltar. Ahora se usa una caja bajo los pies.
2. **`ReaparicionJugador`:** daba `NullReferenceException` si `puntoInicio` no estaba asignado. Ahora usa la posición inicial.
3. **Rendimiento:** se recorrían los parámetros de todos los Animator en cada frame. Ahora se revisan una sola vez en `Awake`.
4. **Látigo decorativo:** solo hacía la animación y el sonido. Ahora daña enemigos, rocas y bolas de fuego.
5. **El personaje se pegaba a las paredes** en el aire por la fricción. Se agregó un material sin fricción.
6. **La cámara temblaba** al seguir al jugador. Se activó la interpolación y se añadieron límites.
7. **API obsoleta de Unity 6.6:** `FindFirstObjectByType` se reemplazó por `FindAnyObjectByType`.
8. **El juego se congelaba al perder todas las vidas:** un HUD de una versión anterior daba `NullReferenceException` y nunca aparecía el Game Over. Ahora el HUD comprueba cada referencia.
9. **"Scene 'Creditos' couldn't be loaded":** las escenas nuevas no estaban en el Build. El constructor las registra (también en el Build Profile Web) y, si falta una escena, el juego abre otra de respaldo en vez de trabarse (`Progreso.EscenaSegura`).
10. **El constructor corría con código viejo** cuando Unity no había terminado de compilar. Ahora detecta scripts sin compilar y avisa (`CodigoSinCompilar`).
11. **Los botones "Probar..." fallaban** si faltaba la escena o el juego estaba en Play: ahora detienen el Play y construyen solos.
12. **El látigo de fuego vaciaba la vida del Ukuku en un solo aturdimiento:** se agregó un tope de daño por aturdimiento.
13. **La llegada de los jefes se veía extraña:** los muros aparecían de golpe, el Ukuku "corría en el aire" y los mensajes se encimaban. Ahora es una cinemática: los muros suben desde el suelo, tiembla la tierra, el oso cae con impacto y la cámara hace un primer plano.
14. **Objetos que se creaban y destruían sin parar** (destellos, partículas, rocas, bolas de fuego): ahora se reutilizan con un reciclador (*object pooling*).
15. **Nombre del juego equivocado** en la versión web ("Taller Animación simple..."): corregido a "Diablo Huma: Guardián de los Andes".
16. **Poses del oso con piezas cruzadas** (correr, golpe y liberación): se corrigieron con una vista previa antes de pasarlas a Unity.
17. **Rayos de luz opacos en el cielo del bosque:** se dibujaban sin transparencia; ahora se mezclan en una capa aparte.

## Rendimiento (Fase 8)
**Cómo medir:** en cualquier nivel pulsa **F1** (panel de depuración) y **F7** (prueba de 10 s). El resultado aparece en pantalla y en la Console. También se puede abrir el **Profiler** de Unity (*Window → Analysis → Profiler*) y guardar una captura de las zonas más pesadas.

| Zona | Dónde | FPS promedio | FPS en el peor cuadro | Memoria (MB) |
|---|---|---|---|---|
| Nivel 1 · inicio | Editor | | | |
| Nivel 1 · Gran Supay | Editor | | | |
| Nivel 2 · persecución | Editor | | | |
| Nivel 2 · Ukuku | Editor | | | |
| Nivel 2 · persecución | Web (Chrome) | | | |

**Optimizaciones aplicadas:**
- **Reciclador (*object pooling*):** destellos, partículas, rocas y bolas de fuego se reutilizan. El panel F1 muestra cuántos se crearon y cuántas veces se reutilizaron.
- Los fondos se repiten con solo 3 copias que se recolocan (`CapaParallax`), en vez de cubrir todo el nivel.
- Las luces 2D son pocas y pequeñas (luz global, jugador, látigo, Inti, fuego y portal).
- Animator: los parámetros se revisan una sola vez en `Awake` (antes, en cada cuadro).

## Compatibilidad web (marca al probar el .zip en itch.io)
| Navegador | Carga | Controles | Sonido | Pantalla completa | Guarda el progreso |
|---|---|---|---|---|---|
| Chrome | | | | | |
| Edge | | | | | |
| Firefox | | | | | |

## Herramientas de prueba (dentro del juego)
| Tecla | Función |
|---|---|
| **F1** | Panel de depuración: FPS, posición, velocidad, si está en el suelo, cara, vidas, Inti, rocas y fuegos activos |
| **F2** | Teletransporte al siguiente punto de control |
| **F3** | Restaura las vidas |
| **F4** | Abre la puerta del sol y teletransporta a la arena del jefe |
| **F6** | Suma 3 Inti para probar las etapas del amanecer |

En la vista *Scene*, al seleccionar un objeto se dibujan *Gizmos* con el área del látigo, el detector de suelo, la patrulla de los Supay, el rango de los tiradores, la zona de rocas y la altura del jefe.

## Lista de pruebas (marca ✔ al probar)

### Mejoras · Bloque 4: experiencia de juego
- [ ] Nivel 2: suena la música propia del bosque (huayno con quena, charango y bombo)
- [ ] Persecución: la música cambia con un fundido a la pista rápida; al terminar vuelve la del bosque
- [ ] Gran Supay y Ukuku: suena la música del jefe (grave y solemne); al vencerlos vuelve la del nivel
- [ ] Las pistas se repiten sin cortes ni saltos
- [ ] Opciones (menú y pausa): fila "Dificultad" Normal / Fácil
- [ ] Fácil: se empieza con todas las vidas, la protección tras un golpe dura más, el Gran Supay y el Ukuku tienen menos vida y la persecución es más suave
- [ ] Pausa: botón "Opciones" (o tecla O) abre el panel; el volumen cambia al momento; ESC cierra el panel sin quitar la pausa
- [ ] Al vencer al Gran Supay: cámara lenta y la cámara se acerca al jefe
- [ ] Gamepad: stick o cruceta para moverse, A saltar, X látigo/gancho, Y máscara, Start pausa; también navega el menú, el mapa, la historia y las opciones
- [ ] El panel de Controles del menú muestra el gancho y los botones del gamepad

### Mejoras · Bloque 3: historia completa
- [ ] La primera vez que se entra al Nivel 2 desde el mapa aparece el prólogo (4 diapositivas, bosque marchito, Ukuku corrompido); las siguientes veces va directo al nivel
- [ ] En el prólogo: ESPACIO avanza el texto y ESC lo salta; al terminar carga el Nivel 2
- [ ] Al liberar al Ukuku, su cara cambia a una expresión tranquila
- [ ] Al ganar el Nivel 2 el botón dice "Ver el final" y lleva al epílogo (bosque vivo, Ukuku libre, Inti Raymi)
- [ ] Al terminar el epílogo empiezan los créditos y después vuelve al menú
- [ ] "Borrar progreso" también hace que el prólogo se vuelva a mostrar

### Mejoras · Bloque 2: coherencia visual
- [ ] Menú: panel izquierdo con marco andino, nada encimado; Diablo Huma a la derecha y Supay arriba
- [ ] Controles, Opciones y la caja de texto de la Historia tienen el mismo marco andino
- [ ] Mapa ilustrado: el sendero dorado sigue el camino dibujado; medallones de los niveles; cartel del título y ficha con marco andino
- [ ] Entre escenas aparece la pantalla de carga: Inti girando, un dato cultural o consejo al azar y "Cargando..."
- [ ] HUD: el panel de contadores y el de la máscara tienen franjas tejidas; el cartel del nivel aparece sobre un marco andino
- [ ] Pausa, victoria y Game Over se muestran en una tarjeta con marco andino; las estrellas quedan arriba sin tocarla
- [ ] El Diablo Huma, los Supay y el Gran Supay tienen sombra en el suelo que se achica al saltar o volar
- [ ] Créditos: Mateo Cuascota, Julian Gordon y Miguel Zambrano en cada sección; Desarrollo de Videojuegos; Ing. Patricio Andrés León

### Mejoras · Bloque 1: estabilidad
- [ ] Nivel 2: llegar al portal (con el Ukuku liberado) sin todos los Inti termina el nivel; solo se pierde la estrella de los Inti
- [ ] Nivel 1: la meta sigue pidiendo los 15 Inti, igual que antes
- [ ] Game Over: aparecen Continuar, Reintentar y Mapa; ENTER o Continuar vuelve a la última bandera con las vidas recargadas
- [ ] Game Over durante un jefe: Continuar te deja dentro de la arena y la pelea sigue (el jefe conserva su vida)
- [ ] Game Over durante la persecución: Continuar vuelve a la bandera y el oso reaparece detrás
- [ ] Si se usó Continuar, no se gana la estrella de las vidas
- [ ] Las estrellas del final dicen "Todos los Inti", "Vidas: 4+ sin continuar" y el tiempo (Nivel 2: 7:00)
- [ ] La barra de recorrido del Nivel 2 termina en la cabeza del Ukuku; el cartel inicial menciona al Ukuku
- [ ] La pantalla de victoria muestra cuántos Inti se recuperaron

### Fase 8: optimización, rendimiento y llegada de los jefes
- [ ] F1 muestra FPS (y el mínimo), ms por cuadro, memoria y los datos del reciclador
- [ ] F7 mide 10 segundos y muestra el resultado en pantalla y en la Console
- [ ] Al jugar un rato, en F1 los "reusos" crecen mucho más que los "creados" (el reciclador funciona)
- [ ] Destellos, polvo, partículas, rocas y bolas de fuego se ven igual que antes
- [ ] Gran Supay: al entrar a la arena los muros suben desde el suelo y tiembla la tierra; luego primer plano, rugido y nombre
- [ ] Ukuku: muros que suben, temblor con hojas, el oso cae con los brazos en alto, impacto con polvo, primer plano de su cara con rugido y nombre, y la cámara se aleja para mostrar la arena
- [ ] Los mensajes de la entrada no se enciman
- [ ] Ya no se nota ningún tirón al caer muchas rocas o al disparar el Supay

### Fase 7: liberar al Ukuku y final del juego
- [ ] Al terminar la persecución el oso ruge y se adelanta de un salto hacia el claro
- [ ] Antes del claro hay una bandera y el aviso "el Ukuku te espera"
- [ ] Al entrar a la arena: se cierran los muros morados, la cámara muestra toda la arena, el oso cae de un salto, golpea el suelo, ruge y aparece "UKUKU · GUARDIÁN DEL BOSQUE"; se recuperan las vidas
- [ ] Aparece la barra de vida del Ukuku
- [ ] Mientras está furioso, el látigo rebota y avisa "¡Atúrdelo primero!"
- [ ] Fase 1: ruge y embiste; desde una rama (o con salto KILLA) no te alcanza; al chocar con el árbol queda aturdido con estrellas
- [ ] Aturdido, el látigo le quita vida (KILLA quita más) y parpadea; tras varios golpes se recupera
- [ ] Fase 2: camina bajo los troncos y golpea el suelo (caen rocas)
- [ ] El látigo normal no corta la cuerda del tronco; el de fuego la quema y el tronco cae
- [ ] Si el tronco le cae encima, pierde vida y queda aturdido; el tronco vuelve a aparecer
- [ ] Fase 3: la barra se pone roja ("¡FURIOSO!") y ataca más rápido
- [ ] Con la vida en cero se queda aturdido: el fuego no lo cura y aparece el aviso de usar INTI
- [ ] Con INTI: cámara lenta, la calavera se rompe, el oso se sienta tranquilo, +1 vida y "¡Liberaste al Ukuku!"
- [ ] Se abren los muros y el portal se enciende (con los 15 Inti)
- [ ] Al entrar al portal: "¡JUEGO COMPLETADO!", estrellas, "Ukuku liberado ✔" y el botón "Créditos" lleva a los créditos
- [ ] F4 en el Nivel 2 lleva justo antes de la arena

### Fase 6: persecución del Ukuku (Nivel 2, después del bosque)
- [ ] Antes de la persecución aparece el aviso "El suelo tiembla..." y hay una bandera
- [ ] Al pasar la zona: el jugador se detiene, la cámara se acerca, el Ukuku llega corriendo, ruge y aparece su nombre en grande
- [ ] Empieza la persecución: "¡CORRE!", la música se acelera y la pantalla tiembla en cada pisada (más fuerte cuanto más cerca)
- [ ] El oso no se aleja ni se pega demasiado: acelera si el jugador se adelanta mucho y afloja si está muy cerca
- [ ] Caen árboles delante del jugador: tiemblan, caen hacia él (si lo tocan, golpean) y quedan como tronco para saltar
- [ ] El oso golpea el suelo y caen rocas delante del jugador
- [ ] El puente de madera se derrumba cuando llega el oso (y hay una rama de respaldo)
- [ ] El oso rompe la rama del segundo pozo al pasar por debajo
- [ ] El oso salta los pozos y aplasta los árboles caídos
- [ ] Si el oso alcanza al jugador: pierde una vida, sale empujado hacia adelante y el oso tropieza un momento
- [ ] Al caer a un pozo, el jugador vuelve a la bandera y el oso reaparece detrás de él
- [ ] Al final de la persecución el oso se detiene y ruge: "¡Escapaste!"; la música vuelve a la normalidad
- [ ] El portal ahora está al final de la persecución; F4 en el Nivel 2 lleva justo antes de la persecución

### Fase 5: Nivel 2, el Bosque Marchito
- [ ] Con el Nivel 1 ganado, en el mapa el Nivel 2 ya no dice "Próximamente" y ENTER lo abre
- [ ] Aparece el cartel "NIVEL 2 · El Bosque de Ukuku" y el bosque se ve gris y seco
- [ ] Cada 3 Inti el bosque recupera color por capas (cielo, árboles lejanos, árboles cercanos y musgo, helechos) con su mensaje
- [ ] A los 6 Inti se gana +1 vida y a los 9 el látigo alcanza más lejos
- [ ] Primer pozo: el cartel enseña el gancho y la rama dorada permite cruzar
- [ ] Los troncos crujen, tiemblan y caen al pisarlos; vuelven a aparecer después
- [ ] La repisa de arriba se alcanza con la rama (soltando con ESPACIO) o con la pluma de doble salto
- [ ] Las lianas de la repisa solo se queman con KILLA y esconden 3 Inti
- [ ] Se pueden encadenar las dos ramas del pozo largo
- [ ] La rama seca se rompe al poco tiempo
- [ ] El portal del final se enciende con los 15 Inti y al entrar se gana el nivel (estrellas y récord del Nivel 2)
- [ ] La barra de recorrido del HUD avanza hasta el portal
- [ ] En KILLA el bosque anochece y aparecen luciérnagas

### Fase 4: látigo gancho (escena PracticaGancho)
- [ ] Cerca de una rama dorada aparece un anillo dorado que late sobre ella
- [ ] Al saltar, una línea guía tenue une al Diablo Huma con la rama al alcance
- [ ] En el aire, X engancha el látigo: suena, sale un destello y aparece la cuerda
- [ ] En el suelo, X sigue dando el latigazo normal
- [ ] Colgado, ← → impulsan el balanceo y ↑ ↓ acortan o alargan la cuerda
- [ ] Al soltar X sale impulsado conservando la velocidad; con ESPACIO salta más alto
- [ ] Se pueden encadenar dos ramas seguidas sin tocar el suelo
- [ ] La rama seca tiembla, cruje y se rompe a los 1.5 s; el jugador cae y la rama vuelve a crecer
- [ ] En KILLA la cuerda se ve naranja (látigo de fuego)
- [ ] El látigo normal no corta las lianas (se sacuden y aparece el aviso); el de fuego las quema
- [ ] Al caer a un pozo vuelve al último suelo pisado
- [ ] Al llegar a la bandera aparece "¡Práctica completada!"
- [ ] En el Nivel 1 el juego funciona igual que antes (no hay ramas)
- [ ] Al desbloquear el Nivel 2 en el mapa, el aviso menciona la recompensa LÁTIGO GANCHO

### Fase 3: Ukuku, el oso guardián (escena PruebaOso)
- [ ] El oso aparece armado por piezas (cabeza, torso, brazos con armadura, piernas) sin huecos entre ellas
- [ ] 1 Idle: respira, balancea los brazos y mueve la cabeza
- [ ] 2 Correr: levanta las piernas una y otra, la cámara tiembla en cada paso
- [ ] 3 Rugido: abre los brazos, echa la cabeza atrás, ruge y la cámara tiembla; luego vuelve a Idle
- [ ] 4 Golpe al suelo: sube los brazos sobre la cabeza y los baja; polvo, sonido y sacudida al impactar
- [ ] 5 Aturdido: se tambalea con estrellas girando sobre la cabeza y a los 3 s vuelve a Idle
- [ ] 6 Liberación: la calavera tiembla y se rompe, la luz morada pasa a dorada y el oso se sienta tranquilo
- [ ] La calavera del Supay late en morado mientras el oso está corrompido
- [ ] Las animaciones se pueden abrir y editar en la ventana Animation (Assets/Sprites/Oso/Animaciones)

### Fase 2: juego completo (mapa, guardado, opciones, créditos)
- [ ] El menú tiene JUGAR, OPCIONES, CONTROLES, CRÉDITOS y SALIR, y muestra las estrellas ganadas
- [ ] La primera vez, JUGAR muestra la historia y al terminarla abre el Mapa de los Andes; después va directo al mapa
- [ ] En el mapa, ← → mueve al Diablo Huma por el sendero y ENTER (o clic dos veces) entra al nivel
- [ ] El panel muestra nombre, descripción, estado, estrellas y mejor tiempo del nivel elegido
- [ ] El Nivel 2 aparece con candado; al intentar ir, el candado tiembla y aparece el aviso
- [ ] Al ganar el Nivel 1 y volver al mapa, el sendero se enciende punto por punto y el candado se rompe
- [ ] Con el Nivel 2 desbloqueado, ENTER muestra "¡Próximamente!"
- [ ] H en el mapa vuelve a mostrar la historia; ESC vuelve al menú
- [ ] Pausa, victoria y Game Over tienen el botón "Mapa", y M vuelve al mapa
- [ ] Las estrellas y el mejor tiempo se conservan al cerrar y volver a abrir el juego
- [ ] OPCIONES: las barras de música y efectos cambian el volumen al momento (teclado y mouse)
- [ ] OPCIONES: pantalla completa se activa y desactiva
- [ ] OPCIONES: "Borrar progreso" pide confirmación y luego borra estrellas, tiempos y desbloqueos
- [ ] CRÉDITOS: el texto sube solo, ESPACIO lo acelera y ESC vuelve al menú

### Fase 1: salto visual (luces, post-procesado, partículas)
- [ ] El nivel empieza con un círculo negro que se abre desde el Diablo Huma
- [ ] Al reiniciar (R) o ir al menú (M) el círculo se cierra sobre el Diablo Huma antes de cambiar de escena
- [ ] La luz del mundo es fría y apagada al inicio, y se vuelve cálida con cada etapa del amanecer
- [ ] Al subir de etapa hay un destello dorado y el resplandor (bloom) aumenta un momento
- [ ] Los Inti brillan e iluminan a su alrededor; las bolas de fuego también
- [ ] En KILLA cae la noche: todo se oscurece, el Diablo Huma lleva luz propia, el látigo ilumina y aparecen luciérnagas
- [ ] Con más etapas del amanecer flotan más motas de polen dorado
- [ ] Al recibir un golpe la pantalla se tiñe de rojo y los colores se separan un instante
- [ ] En la pelea con el Gran Supay los bordes de la pantalla se oscurecen en morado
- [ ] En pausa y Game Over el mundo pierde el color detrás del menú
- [ ] Al recoger un Inti sale un estallido dorado; al vencer a un Supay, humo morado
- [ ] El látigo de fuego suelta brasas que suben
- [ ] Al correr sale polvo de los pies
- [ ] El Diablo Huma se estira al saltar y se aplasta al caer (más cuanto más alto), sin hundirse en el suelo
- [ ] El portal se ilumina y suelta chispas doradas al abrirse
- [ ] La versión web mantiene buenos FPS con las luces (F1 muestra los FPS)

### El Amanecer del Inti
- [ ] El nivel empieza gris, con el sol apagado y la música lenta y bajita; el Diablo Huma, los enemigos y los Inti conservan su color
- [ ] Cada Inti hace subir el sol, lanza una onda de luz y la música gana velocidad y volumen
- [ ] 3 Inti: el cielo empieza a recuperar el color
- [ ] 6 Inti: vuelven el color del paisaje y las nubes, y se gana +1 vida
- [ ] 9 Inti: las colinas y el pasto reverdecen y el látigo alcanza más lejos (chispas doradas en la punta)
- [ ] 12 Inti: vuelven las flores y los cóndores, y desaparece la puerta dorada de la arena
- [ ] 15 Inti: el sol llega a lo más alto y el látigo hace 1 de daño extra al Gran Supay
- [ ] Al llegar a la puerta con menos de 12 Inti, aparece el mensaje y el cóndor regresa al jugador al inicio
- [ ] Al recibir un golpe, el sol tiembla y el color parpadea, pero no se pierde lo recuperado
- [ ] En cara Killa la noche se aplica sobre el mundo, esté gris o con color

### Cierre del nivel y puntaje
- [ ] La meta es un portal inca apagado y se enciende al tener todos los Inti y vencer al jefe
- [ ] Al entrar al portal cae confeti, el Diablo Huma salta y suena la música antes de la pantalla final
- [ ] Aparecen de 1 a 3 estrellas una por una, según Inti, vidas y tiempo
- [ ] Cada Inti muestra +100 y cada Supay +500, y el puntaje sube en el HUD
- [ ] La barra del recorrido avanza con el Diablo Huma hacia el Gran Supay
- [ ] Al entrar a la arena la cámara se acerca, aparece GRAN SUPAY en grande y ruge; el jugador recupera el control después
- [ ] Al ganar se guarda el mejor tiempo y aparece en el menú; las partidas con teclas F no cuentan

### Máscara de dos caras
- [ ] C cambia entre INTI y KILLA: cambia el ícono del HUD, el escenario anochece en KILLA y suena el cambio
- [ ] La cabeza del Diablo Huma gira al cambiar de cara
- [ ] Con INTI el látigo es normal: un Supay cae en 2 golpes
- [ ] Con KILLA el látigo brilla en naranja, lanza llamas y hace doble daño: un Supay cae en 1 golpe
- [ ] Con KILLA el Diablo Huma corre más rápido y salta más alto
- [ ] Los carteles del tutorial aparecen una vez (x≈8, x≈25 y la entrada a la arena)
- [ ] El Gran Supay tiene 6 de vida: con látigo de fuego cae en 3 golpes
- [ ] Las plataformas de la arena se alcanzan con un salto normal desde el suelo

### Gráficos y HUD
- [ ] Los suelos y plataformas son de piedra con pasto y no se ven cortes en el mosaico
- [ ] Las vidas son máscaras que se oscurecen al perderlas y el choclo las recupera
- [ ] En pausa, victoria y derrota los botones Continuar, Reintentar y Menú funcionan con el mouse

### Menú e historia
- [ ] El juego inicia en el menú y suena la música
- [ ] ↑ ↓ y el mouse cambian el botón seleccionado
- [ ] "Controles" abre el panel y ESC lo cierra
- [ ] "Jugar" hace un fundido y pasa a la historia
- [ ] ESPACIO completa el texto y luego avanza a la siguiente escena
- [ ] ESC salta la historia y carga el Nivel 1

### Movimiento
- [ ] Acelera y frena suave, sin deslizarse demasiado
- [ ] Un toque corto de salto da un salto bajo; mantenerlo da un salto alto
- [ ] Puede saltar justo después de salir de un borde (coyote time)
- [ ] Si presiona saltar un poco antes de aterrizar, el salto igual sale (buffer)
- [ ] No se queda pegado a las paredes de las plataformas
- [ ] Las animaciones de idle, caminar y saltar cambian correctamente

### Combate y colisiones
- [ ] El látigo (X) vence a un Supay en 2 golpes y a un tirador en 3
- [ ] Al saltar sobre un Supay muere y el jugador rebota
- [ ] Tocar un Supay quita 1 vida, empuja al jugador y lo hace parpadear
- [ ] Durante el parpadeo no recibe más daño
- [ ] El tirador dispara solo cuando el jugador está cerca
- [ ] El látigo destruye bolas de fuego y rocas
- [ ] Las rocas tiemblan antes de caer y se rompen al tocar el suelo
- [ ] Pinchos y caída al vacío regresan al último punto de control

### Objetos
- [ ] Cada Inti suma al contador y desaparece con animación
- [ ] La bandera cambia a la del Ecuador y aparece "¡Punto de control!"
- [ ] El jugador empieza con 5 vidas, el choclo da +1 (máximo 6) y al entrar a la arena del jefe recupera todas
- [ ] La pluma de cóndor da doble salto por 10 s (se ve el contador)
- [ ] Los enemigos a veces sueltan power-ups

### Fondo con profundidad (parallax)
- [ ] Al caminar, el cielo se mueve muy lento, las colinas más rápido y el pasto del frente más rápido que el jugador
- [ ] Las nubes avanzan solas aunque el jugador esté quieto
- [ ] El fondo cubre todo el nivel, sin bordes ni cortes visibles

### Sensación de golpe y sonidos
- [ ] Al golpear o vencer a un Supay la imagen se congela un instante y la cámara tiembla
- [ ] Al recibir daño se oye el sonido de daño y la cámara se sacude
- [ ] Al saltar y al aterrizar desde lo alto sale polvo de los pies y se oye un sonido
- [ ] Se escuchan los sonidos de disparo, roca rota, punto de control y power-up

### Jefe final: Gran Supay
- [ ] Al entrar en la arena aparecen los muros morados, la cámara se fija y el jefe ruge
- [ ] Aparece la barra de vida del jefe y la música se acelera
- [ ] Abanico: tiembla y luego lanza 5 bolas de fuego hacia el jugador
- [ ] Embestida: tiembla encima del jugador, cae en picada y queda aturdido
- [ ] Lluvia de rocas: caen rocas por toda la arena
- [ ] El látigo le quita 1 de vida y el pisotón (desde las plataformas) le quita 2
- [ ] Con la mitad de vida aparece el mensaje "¡furioso!" y ataca un poco más rápido
- [ ] Al morir explota varias veces, suelta un choclo y los muros desaparecen

### Fin del nivel
- [ ] La meta sin todos los Inti muestra cuántos faltan y el cóndor regresa al jugador al inicio
- [ ] La meta con el jefe vivo dice "Derrota al Gran Supay para abrir la meta"
- [ ] Con todos los Inti y el jefe vencido aparece "¡Nivel completado!" con el tiempo y los Supay vencidos
- [ ] Con 0 vidas aparece "Game Over"
- [ ] R reinicia, M vuelve al menú y ESC pausa o continúa
