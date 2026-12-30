# Registro de cambios

Traducción al español de [CHANGELOG.md](CHANGELOG.md), versión por versión, a
partir de la 0.3.0. Cada sección se adjunta a la publicación
con el nombre `notes.es.md`: es la que la aplicación muestra en español.

Los apartados siguen los del inglés: `### Añadido`, `### Cambiado`,
`### Eliminado`, `### Corregido`.

Cada entrada cabe en una línea corta que dice lo que gana el jugador; el
porqué queda en los commits y en `docs/DECISIONS.md`.

## [Unreleased]

### Cambiado

- La herramienta adb de Android pasa a platform-tools 37.0.4, descargada de Google en el primer arranque.
- La herramienta que instala la ventana del iPhone pasa a uv 0.14.0.

## [0.15.10] - 2026-12-13

### Corregido

- Una copia de DOFUS Touch desinstalada del teléfono, o una aplicación añadida con «+» y luego desinstalada, ya no se queda en la lista, donde al abrirla salía una ventana negra.

## [0.15.9] - 2026-12-11

### Corregido

- La ventana «Esperando al teléfono» ya no tapa el juego por un tropiezo del Wi-Fi de unos segundos; ahora aparece tras unos seis segundos sin respuesta, y el registro anota cuándo.

## [0.15.8] - 2026-12-08

### Cambiado

- Cuando el teléfono no abre su pantalla virtual a tiempo, el mensaje aconseja ahora reiniciarlo por completo.
- La herramienta adb de Android pasa a platform-tools 37.0.3, descargada de Google en el primer arranque.
- Si Google retira la versión de adb esperada, DT Hub usa la que ya había instalado en lugar de impedir abrir el juego.

### Corregido

- La ventana «Esperando al teléfono» ya no aparece un instante delante del juego cuando DT Hub está ocupado (al abrir otras cuentas, por ejemplo) mientras el enlace Wi-Fi sigue bien.

## [0.15.7] - 2026-11-29

### Añadido

- La ventana de guías tiene una rama Guías: las guías, tutoriales, páginas de oficios y de armas legendarias de Papycha, ordenadas por tema, y cinco misiones que faltaban en la lista (Troubles à Bonta, Troubles à Brâkmar, La fête aux tire-fesses, La source des sentiments, Vols à la charrette).

### Cambiado

- La búsqueda de guías también encuentra una misión por su PNJ inicial o sus objetivos («kanniboul» encuentra «T'as les boules»), una mazmorra por su jefe, su PNJ o su llave, y una guía por su tema. Los títulos que coinciden siguen saliendo primero; los demás dicen por qué se encontraron.

## [0.15.6] - 2026-11-27

### Añadido

- En un Samsung donde el juego se ve borroso en el PC, los ajustes de la cuenta pueden desactivar la optimización de juegos de Samsung, que lo dibujaba con una resolución reducida, y volver a activarla.

### Cambiado

- En un Samsung que cierra su Carpeta segura al PC, el consejo propone ahora DTCloner, la app gratuita de Lomitall que crea una copia del juego por cuenta, en lugar de Parallel Space.

### Corregido

- Un dispositivo que no consigue enviar la imagen de una ventana más (su codificador de vídeo falla, visto en una Galaxy Tab A9+) ya no reabre esa ventana sin fin, con el juego parpadeando en su pantalla: la ventana se reabre una vez más pequeña y luego DT Hub explica por qué se cerró y qué hacer, en lugar de una conexión perdida.

## [0.15.5] - 2026-11-20

### Corregido

- En un PC sin salida de sonido (ni altavoces ni auriculares), cada ventana de juego se cerraba nada más abrirse, con «Ha ocurrido un error al comunicarse con el teléfono»: el juego se abre ahora sin sonido, y DT Hub explica por qué.
- Guías > Recomendadas ya no se queda bloqueado una vez por semana en «Leyendo los datos del juego»: los datos de la semana anterior clasifican las misiones al instante mientras se hace la nueva lectura.

## [0.15.4] - 2026-11-14

### Corregido

- Algunas tabletas Samsung (visto en una Galaxy Tab A8 con Android 14) ya no abrían el juego desde la 0.15.3, con «El teléfono se ha desconectado durante la sesión»: DT Hub vuelve a intentar la apertura al instante sin la opción que bloqueaba la tableta.

## [0.15.3] - 2026-11-14

### Cambiado

- Con «Cerrar también el juego en el teléfono» desmarcado, reabrir la ventana de una cuenta recupera el juego que seguía abierto, con el personaje aún conectado, en lugar de reiniciarlo.

### Corregido

- Un corte breve del enlace con el teléfono (USB o Wi-Fi) ya no desconecta las cuentas: sus ventanas se reabren sobre el juego que siguió abierto en el teléfono, incluso en pleno combate.
- Ctrl+Tab y los demás atajos ya no se quedan inactivos cuando las ventanas de juego se abren o reabren mientras DT Hub no está en primer plano; ya no hace falta hacer clic en otro sitio y volver.
- Un teléfono que Windows lee sin su número de serie, señal de un cable o puerto USB defectuoso, recibe ahora el consejo de cambiar de cable o de puerto.
- iPhone y iPad: una instalación interrumpida de las herramientas de iPhone ya no las deja averiadas para siempre; el siguiente intento las vuelve a instalar.

## [0.15.2] - 2026-11-12

### Añadido

- iPhone y iPad: un ajuste «Imagen HD» muestra la pantalla en su resolución completa por el cable USB, mucho más nítida; instala una vez un pequeño controlador USB en el dispositivo, con el permiso de Windows. Solo lo ven los jugadores con un iPhone o un iPad.
- «Mostrar las novedades tras una actualización» se puede desmarcar, y «Ver las novedades» las muestra en GitHub, en su idioma.

### Cambiado

- Un iPhone y un iPad abiertos a la vez reciben ahora la misma altura con un tamaño (Ctrl+1 a Ctrl+4, el control deslizante) y al recolocarlas desde «Recolocar las ventanas de juego», cada uno con su forma.

### Corregido

- La imagen de un iPhone o un iPad ya no muestra una franja fina a lo largo de un borde, y un clic cerca de ese borde cae donde se hace.

## [0.15.1] - 2026-11-12

### Corregido

- DT Hub abre y cierra DOFUS Touch en el iPhone y el iPad: cada orden fallaba.
- En un iPad en horizontal, un clic cae donde se pulsa, y ya no solo en el centro de la pantalla.
- El sonido del iPad vuelve a salir por el PC.

## [0.15.0] - 2026-11-11

### Añadido

- Un iPhone o un iPad es una cuenta de la lista de dispositivos, como un teléfono Android: abrir, cerrar, renombrar, color, candado, tecla F, tiempo de juego de la semana y línea de estado.
- Las cuentas de iPhone y iPad se abren al inicio y con los teams; cerrada con su cruz, una cuenta sale del siguiente inicio, como en Android.
- Las ventanas de iPhone y iPad siguen Ctrl+Tab, F1-F8, Apilar, Lado a lado, En cuadrícula, los tamaños y la pantalla completa con las demás ventanas de juego.
- Un iPhone o un iPad puede entrar en el marco con pestañas, junto a las cuentas Android.
- DT Hub abre DOFUS Touch en el iPhone o el iPad al abrir su ventana, y el botón de reinicio de la fila reinicia allí el juego.
- «Cerrar también el juego en el teléfono» también cierra DOFUS Touch en el iPhone o el iPad.
- Una ventana de iPhone o iPad detenida por un error se vuelve a abrir sola, como una ventana Android; si no lo consigue, el panel dice por qué.

### Corregido

- En iPad, la pantalla se abre sin sonido para que los clics vuelvan a funcionar.

## [0.14.6] - 2026-11-11

### Corregido

- Las cuentas del marco con pestañas tienen todas el mismo tamaño de imagen: una pestaña era unos píxeles más estrecha y el marco saltaba en cada cambio.
- Ctrl+E y los demás atajos funcionan cuando la ventana del iPhone está en primer plano.
- Ocultar el panel durante «Reabrir ahora» ya no cierra DT Hub.
- Una ventana de juego cerrada con su cruz mientras un equipo aún se abre ya no vuelve en el siguiente inicio.
- Una ventana de juego minimizada se une al marco con pestañas al pulsar su botón de pestañas.
- Cerrar una ventana en un teléfono ya no espera a una apertura lenta en otro teléfono.
- Lanzar DT Hub mientras aún se cierra lo abre en lugar de no hacer nada.
- La posición de las ventanas y los ajustes se guardan aunque un antivirus retenga el archivo de ajustes un instante.
- Los atajos ya no se quedan apagados, con el panel en primer plano, tras abrir un equipo.
- Cambiar el modo de juego y comprobar la imagen del juego funcionan en un teléfono conectado por Wi-Fi con su nombre de red.
- DT Hub ya no acumula conexiones cerradas durante una larga noche de cortes de Wi-Fi, y sus atajos aguantan las sesiones muy largas.

## [0.14.5] - 2026-11-10

### Añadido

- El sonido del iPhone sale por el PC.
- «Apagar la pantalla del teléfono», Ctrl+E en la ventana del iPhone y un botón ☾ bajan el brillo del iPhone al mínimo: iOS no permite apagar la pantalla mientras se muestra.
- Un iPhone o iPad demasiado antiguo muestra su versión, que necesita iOS o iPadOS 27 y cómo actualizarlo.
- En Linux, se anuncia una nueva versión, con la línea que la instala.

### Corregido

- Un iPhone desconectado ya no deja una imagen congelada: la ventana pide volver a conectarlo y se vuelve a abrir sola en su sitio.
- Ctrl+L, Ctrl+S y Ctrl+H en la ventana del iPhone ya no bloquean el iPhone ni abren Siri o la pantalla de inicio.
- Los caracteres escritos con AltGr (@, #, {, }) llegan al iPhone.
- Los mensajes del iPhone sobre un micrófono o una cámara ocupados, un montaje sin Internet o un tiempo agotado están traducidos.
- La lista de dispositivos ya no se bloquea mientras se prepara un iPhone.
- En Linux, volver a abrir DT Hub despierta el que ya está abierto en lugar de abrir cada cuenta por segunda vez.
- En Linux, las ventanas de juego también se colocan en Wayland, se oculta el botón de pestañas que abría un marco vacío y la entrada del menú conserva su icono en el dock.

## [0.14.4] - 2026-11-10

### Añadido

- Los iPhone y iPad aparecen en la lista de dispositivos, con un botón Abrir/Cerrar, y la cuadrícula coloca sus ventanas después de las de los teléfonos.

### Corregido

- La ventana del iPhone toma la forma de la pantalla, sin bandas negras, y un botón sobre la pantalla pone DOFUS Touch derecho, en horizontal.
- Un clic derecho en la pantalla del iPhone ya no lo manda a la pantalla de inicio, y escribir «?» ya no bloquea el teclado.

## [0.14.2] - 2026-11-09

### Corregido

- En modo pestañas, el juego ya no se congela a ratos cuando el panel está abierto: los clics pasan tan rápido como en ventanas flotantes.
- La ventana del iPhone muestra toda la pantalla, y no solo su parte superior.
- Cuando la instalación de las herramientas del iPhone falla, el siguiente intento las vuelve a descargar en lugar de fallar igual.
- La ventana del iPhone indica cuándo el componente WebView2 de Microsoft falta o está dañado, y cómo repararlo.

## [0.14.1] - 2026-11-09

### Corregido

- La aplicación vuelve a descargar la herramienta adb de Android: Google retiró platform-tools 37.0.2, DT Hub vuelve a la 37.0.1 y la descarga ya no falla.

## [0.14.0] - 2026-11-08

### Añadido

- En el modo Logros de las misiones recomendadas, una serie que completa su logro cuenta también la XP que da el logro; los kamas que el juego da a la cuenta se muestran aparte, al pasar el ratón.
- El modo Logros muestra también una sola misión cuando completa su logro, con la recompensa.

### Cambiado

- La herramienta adb de Android pasa a platform-tools 37.0.2, descargada de Google en el primer arranque.

### Corregido

- Las misiones de un logro siguen el orden del juego: algunas aparecían demasiado pronto cuando Papycha no les daba requisito previo, como «Le Fil d'Adrian» antes de «Dédale au pluriel» (36 logros de 96).
- Las dos páginas «L'Ascension» tienen cada una su misión, sus ganancias ya no se suman, y ocho misiones que los datos del juego no alcanzaban, cinco de ellas añadidas desde entonces por Papycha, toman del juego sus nombres, niveles y recompensas. «Ixchelonia, la tortue-lune» ya no se propone antes de «Chaklaplok», y «La destinée» puede volver a proponerse.
- Una misión ya no se oculta por debajo del nivel óptimo de su primera etapa sino por debajo del nivel mínimo del juego: 68 misiones reaparecen en el nivel 193, como «Distribution de marrons», posible desde el nivel 20.
- «Realizables» conserva las misiones repetibles (diarias, semanales, de temporada): se pueden hacer. Siguen fuera de las misiones recomendadas.

## [0.13.2] - 2026-11-05

### Corregido

- Arrastrar una cuenta en la lista la deja donde aparece la línea azul, se suelte donde se suelte en la lista: soltada sobre un nombre, un botón o entre dos filas, el movimiento se perdía y había que repetirlo.

## [0.13.1] - 2026-11-05

### Cambiado

- Cuando las cuentas de un teléfono quedan separadas por las de otro en la lista, la segunda parte muestra «↳ teléfono · continuación» en lugar de parecer un segundo teléfono; su información emergente explica qué controla el orden de la lista.

## [0.13.0] - 2026-11-05

### Añadido

- DT Hub en Mac (chip de Apple, macOS 14 o posterior): una línea en Terminal lo instala y luego se actualiza solo. Instrucciones en dthub.app.
- DT Hub en Linux (64 bits): una línea en una terminal lo instala; vuelve a ejecutarla para actualizar. Todavía sin atajos globales ni pestañas.

### Cambiado

- La web ofrece la descarga adecuada para tu ordenador: Windows, Mac o Linux.

### Corregido

- Las 32 misiones «On recherche…» ya no aparecen entre las mazmorras.

## [0.12.2] - 2026-11-01

### Corregido

- Un teléfono frío ya no muestra «Teléfono demasiado caliente, muy limitado»: Android puede mantener ese estado mucho después de la última partida.
- «Este teléfono rechaza los clics» desaparece en 30 s una vez activado el ajuste, sin desconectar el teléfono.

## [0.12.1] - 2026-10-28

### Corregido

- En Android 14 y anteriores, el teléfono o la tableta ya no entra en reposo mientras juegas: dormido, dejaba de pasar tus clics al juego.

## [0.12.0] - 2026-10-27

### Añadido

- Cuando se corta la conexión Wi-Fi de un teléfono, su pestaña o ventana muestra «Esperando al teléfono» en lugar del juego, y el juego vuelve ahí.
- Un juego que se cuelga o que Android cierra en el teléfono se relanza en su ventana; si vuelve a colgarse en 10 minutos, el panel lo indica.

### Cambiado

- Un corte de Wi-Fi ya no hace aparecer el panel: el teléfono se reconecta en segundo plano.

### Corregido

- Tras un corte de Wi-Fi, el teléfono vuelve solo, sin tener que desactivar y reactivar la depuración inalámbrica (roto desde la 0.10.0).
- Una conexión Wi-Fi que deja de responder se reabre a los 15 s en lugar de dejar una ventana gris.
- Una ventana de juego cerrada por un fallo de la réplica de pantalla se reabre, y la cuenta sigue en el próximo inicio.
- Al iniciar, una cuenta cuyo teléfono aún no está reconectado tiene un intento de reconexión más.
- Con varias pantallas, las ventanas en pantalla completa se reabren en la pantalla donde estaban.
- Los mensajes sobre un corte de Wi-Fi ya no piden detener el juego.
- La ayuda abierta desde un teléfono desconectado empieza en el primer paso.

## [0.11.1] - 2026-10-24

### Corregido

- La lista «Al iniciar» vuelve a mostrar tu elección y ya no se cierra sola cuando está abierta.

## [0.11.0] - 2026-10-24

### Añadido

- Las guías de misión muestran sus recompensas (XP, kamas, objetos) calculadas para el nivel de tu personaje, con una casilla de nivel y de Bonus Pack.
- Cada lista de misiones da la XP, los kamas y un tiempo estimado de cada misión; un icono de regalo enumera las demás recompensas.
- Pasa el ratón por una misión para ver dónde encontrar los objetos que pide: monstruos, recolección, fabricación, archimonstruos y sus zonas.
- Nueva vista «Recomendadas»: las misiones más rentables para hacer ahora, en pestañas XP y Kamas, ordenadas por ganancia por minuto.
- «Recomendadas» tiene un modo «Logros», la continuación de una serie con ganancias y tiempos sumados, una línea por vía cuando el juego deja elegir, y una vista «Equipo» para varios personajes.
- Las mazmorras que completan varias misiones recomendadas aparecen en la lista, con el número de misiones que completan.
- Un solo botón «Realizables» sustituye a «Por hacer» y «Accesibles»: solo las misiones que tu personaje puede hacer ahora.
- Marcar muchas misiones como terminadas de una vez, por selección o para un logro entero.
- Un juego abierto en ventana que conserva bandas negras en pantalla completa propone reabrirse.

### Cambiado

- El candado de requisitos solo aparece si falta uno, y las líneas de las listas son más compactas y alineadas.
- «Reabrir ahora» también reabre las herramientas (DTStuff, OcrApp…) con los nuevos ajustes.

### Corregido

- Ocultar y volver a mostrar la guía con su atajo vuelve a la misión que leías en lugar de la lista.
- En una serie con vías a elegir, como «Agriculture ou alchimie», las misiones anterior y siguiente y las posiciones siguen tu vía.
- Cerrar el juego que lleva el sonido con DTStuff abierto ya no reproduce el sonido dos veces, y cerrar una cuenta o salir ya no espera al relé de sonido.
- Una actualización interrumpida reanuda su descarga, y un reemplazo fallido ya no deja DT Hub sin su programa.
- Se acabó la falsa alerta de «juego mudo» al reabrir un teléfono.
- La opción «Al iniciar» y el giro de DTStuff ahora avisan cuando fallan.
- Un marco con pestañas creado durante la pantalla completa se abre en pantalla completa.
- Más espacio bajo «Vincular un aparato nuevo».

## [0.10.5] - 2026-10-22

### Añadido

- DTStuff puede abrirse en horizontal: el nuevo botón en su icono del menú de herramientas lo cambia y lo reabre si está abierto.

## [0.10.4] - 2026-10-22

### Añadido

- Una resolución de 1366 x 768 en la calidad personalizada.

### Cambiado

- Cambiar un ajuste ya no reabre las ventanas de juego ni desconecta las cuentas: un botón «Reabrir ahora» lo aplica cuando lo decidas.

## [0.10.3] - 2026-10-22

### Corregido

- Las listas de guías ya no dejan un espacio vacío antes del nombre de las misiones cuando ninguna tiene nivel ni marca de seguimiento.

## [0.10.2] - 2026-10-22

### Corregido

- La lista de guías ya no deja un gran espacio entre el nivel de una misión y su nombre.
- Las guías se abren al instante con la lista guardada la vez anterior, en lugar de esperar la respuesta de papycha.fr.

## [0.10.1] - 2026-10-22

### Añadido

- Una nueva opción «No abrir nada» al iniciar permite que DT Hub arranque sin abrir ningún juego, para quienes prefieren iniciar sus cuentas ellos mismos.

### Corregido

- El equipo de inicio conserva ahora la calidad y los ajustes de pantalla que elegiste por última vez, en lugar de restablecer los que tenía al guardarse.

## [0.10.0] - 2026-10-22

### Añadido

- En inglés y en español, la lista de guías muestra misiones, mazmorras y logros con los nombres del juego, el nivel de las misiones aparece en la lista en todos los idiomas, y las zonas y los encabezados de logros muestran su rango de niveles.
- Un botón «Pasos oficiales» muestra los pasos de una misión tal como los escribe el juego, en inglés y en español.
- Un cuadrado de parada en el encabezado de un teléfono cierra de golpe todas sus cuentas abiertas, sin tocar los demás teléfonos.
- Cada equipo tiene un botón Actualizar que reemplaza su contenido por lo que está abierto, conservando su nombre y su lugar; crear un equipo dice ahora lo que hará su apertura.
- Un enlace «Encender la pantalla» o «Apagar la pantalla» en el encabezado del teléfono, visible en cuanto una de sus cuentas está abierta y que hace lo que hace Ctrl+E, con un indicador mientras cambia la pantalla.
- Las cuentas perdidas con su teléfono se reabren solas en cuanto vuelve, y el panel indica que esperan.
- Un inicio fallido muestra ahora un enlace a la carpeta de registros bajo su aviso.
- La calidad personalizada ofrece una resolución de 1600 x 900, entre 720 y 1080.
- Cuando el juego deja de reproducir sonido en el teléfono, DT Hub ahora lo indica y sugiere reiniciar el teléfono.

### Modificado

- Los mensajes del registro siguen ahora el idioma de la aplicación: inglés, francés o español.
- Cerrar una ventana de juego o una pestaña con su cruz quita la cuenta del próximo inicio, como el botón Cerrar.
- Los perfiles de inicio se llaman ahora equipos, y una lista «Al iniciar» dice exactamente qué se abre al arrancar DT Hub.
- En la ventana más, las aplicaciones Dofus van primero, las ya mostradas dejan de ofrecerse y un perfil distinto del del teléfono se nombra con un candado.
- Los consejos emergentes y los textos de ayuda son más cortos, con los pasos uno por línea, y las notas de batería por marca se muestran en la ayuda de suspensión.
- El consejo sin conexión sigue el enlace que tenía el teléfono y sugiere acercarlo al router si se corta sin cesar.
- El título «Cuentas de Dofus Touch» desaparece y el espacio bajo la línea de vinculación es más estrecho.

### Corregido

- Al abrirse, la pantalla del juego se adapta al área interior de la ventana, evitando los márgenes negros causados por el marco.
- Los juegos en pestañas aparecen directamente en su marco restaurado, sin mostrar brevemente una ventana independiente grande.
- Encender la pantalla y Ctrl+E funcionan ahora de forma fiable: las pulsaciones rápidas se conservan en orden, y el teléfono se despierta y se mantiene encendido en su pantalla de bloqueo.
- Una pantalla Samsung encendida se lee como encendida, así que su línea y Ctrl+E funcionan.
- Un teléfono en Wi-Fi que juegas ya no deja dormitar su radio, lo que causaba picos de lag en el juego.
- Un teléfono en USB y en Wi-Fi a la vez ya no se reconecta cada 30 segundos.
- Los enlaces inalámbricos muertos que quedaban bajo el nombre mDNS de un teléfono se eliminan ahora.
- El aviso sobre la Carpeta segura ya no sigue visible para quien ya juega fuera de ella.
- Apagar una pantalla, la ventana más y los reinicios ya no atenúan los botones de juego de todo el teléfono.
- Un teléfono que recupera algo de memoria sin lag ya no se llama saturado.
- Una cuenta cerrada durante su reconexión, o dejada al abrir otro equipo, ya no vuelve unos segundos después.
- Instalar una actualización ya no puede dejar un DtHub.exe dañado cuando DT Hub está en otro disco y el PC se apaga.
- Desmarcar la actualización automática impide también instalar al salir una versión ya descargada.
- Los informes de incidencia ocultan también el número de serie de los teléfonos sin juego abierto.

## [0.9.6] - 2026-10-21

### Añadido

- Una nueva calidad Alta, en 1080 a 60 imágenes por segundo en lugar de 30,
  entre Media y la antigua Alta: para la cuenta que juegas, mientras las
  demás siguen en Media.

### Modificado

- La antigua calidad Alta se llama ahora Muy alta. Sus ajustes no cambian,
  y las cuentas que la usaban la conservan.

## [0.9.5] - 2026-10-20

### Corregido

- Una ventana de juego reabierta en pantalla completa funciona ahora a la
  definición de la pantalla, y ya no a la de su tamaño anterior.

## [0.9.4] - 2026-10-19

### Corregido

- Bajo los ajustes finos de la calidad, la nota dice cómo conseguir una
  definición más alta: agrandar la ventana del juego y volver a abrirla, o
  pasar a una pantalla más grande si ya la llena. Ya no
  llama inútil al tope cuando es él quien limita una cuenta con el formato del
  teléfono.

- La tasa de bits de los ajustes finos se calcula con la definición de la
  ventana abierta, y ya no con un tope que esa ventana no alcanza.

## [0.9.3] - 2026-10-18

### Añadido

- Un botón Traducir en las guías, el Portal DT y Calcofus, que solo existen
  en francés: la página se abre en tu navegador, traducida al idioma de la
  aplicación.

- Cuando el teléfono ejecuta un juego a una resolución reducida, borroso (el
  modo «rendimiento» de Game Booster, por ejemplo), un triángulo en la línea
  de la cuenta vuelve al modo estándar con un clic. El modo de juego del
  teléfono también se elige en los ajustes de la cuenta.

- «Vincular un nuevo dispositivo» y la Ayuda tienen cada uno una pestaña Cable
  y una pestaña Wi-Fi, en pocos pasos cortos. Por cable, la ventana espera el
  teléfono y se cierra en cuanto está. «¿No aparece nada?» lleva directo a las
  soluciones, para tu marca.

### Corregido

- Cambiar la calidad o la imagen más nítida ya no relanza los juegos al
  instante: primero esperan unos segundos. Si el sonido sigue sin volver, el
  panel lo dice y te aconseja reiniciar el teléfono.

- En inglés o en español con un Windows en francés, el Almanax muestra su
  ofrenda, su bonificación y sus días en el idioma de la aplicación.

- El indicador de carga de una cuenta, y el de las demás cuentas del mismo
  teléfono, ya no se apaga y vuelve a empezar mientras se abre.

- Los atajos con dos teclas modificadoras, como Ctrl+Mayús+Tab, las conservan
  tras un reinicio, y Ctrl+Mayús+Tab vuelve a funcionar tras cerrar ventanas.

- Unos ajustes bloqueados un instante al arrancar, por un antivirus por
  ejemplo, ya no se sustituyen por los ajustes por defecto.

- Un juego abierto después de DTStuff o de Play Store tiene su sonido en el
  PC, y dos cuentas del mismo teléfono reabiertas a la vez ya no hacen eco.

- Importar ajustes los aplica al instante, atajos incluidos, sin reiniciar.

- Un teléfono con la Carpeta segura bloqueada ya no aparece como «juego no
  instalado».

- Añadir una cuenta ya no se rechaza de entrada en los teléfonos sin varios
  usuarios.

- Con dos teléfonos, la vinculación ya no se equivoca de teléfono, y un
  teléfono que recibe la dirección de otro ya no toma su nombre.

- El códec de vídeo sigue la calidad elegida para cada cuenta.

- El Almanax sigue el día del juego, a la hora de París, estés donde estés, y
  dos pulsaciones rápidas ya no lo abren dos veces.

- Cerrar el marco con pestañas ya no muestra el juego un instante, y las
  pestañas mantienen el orden de la lista.

- Una descarga de herramienta que se bloquea falla al cabo de un minuto en
  lugar de girar sin fin, y una actualización bloqueada por un antivirus ya no
  deja DT Hub sin su programa.

## [0.9.2] - 2026-10-17

### Corregido

- Las cuentas reabiertas en pestañas al arrancar vuelven a mostrar el botón de
  pantalla completa del panel.

## [0.9.1] - 2026-10-17

### Añadido

- Cuando un teléfono dibuja el juego a resolución reducida, un aviso nombra
  la cuenta y dice que el desenfoque viene de un ajuste del teléfono, no de
  DT Hub.
- El registro anota los picos de latencia Wi-Fi hacia cada teléfono, para
  distinguir un lag de la red de uno del teléfono.

### Cambiado

- La imagen de las ventanas de juego la decodifica la tarjeta gráfica del PC
  (scrcpy 5.0.1): unas cuatro veces menos procesador por ventana.
- Una ventana de juego pequeña se dibuja a 1080 como mínimo, y se ve nítida.
- El botón de pantalla completa queda junto a Salir; apilar, lado a lado y la
  cuadrícula se abren con la flechita de al lado, desde dos ventanas.
- Conectar o desconectar el cargador se ve en pocos segundos, en el panel y
  en el título de las ventanas.
- El paso del ratón sobre un juego ya no llega al teléfono, y el teclado de
  Android ya no se abre sobre el juego (Android 12 y posteriores).
- Cuando un teléfono no aparece para vincularlo, la ventana remite al paso 5
  de la Ayuda antes de escribir su dirección a mano, sin el cual no se
  volvería a conectar solo.

### Corregido

- Cerrar la ventana que llevaba el sonido de un teléfono ya no silencia las
  demás cuentas de ese teléfono en el PC.
- Lado a lado, la cuadrícula y apilar salen bien de la pantalla completa:
  Esc, el siguiente Ctrl+5 y el lugar de las ventanas vuelven a funcionar.
- Un teléfono con Android 11 ya no añade un aviso de memoria al registro cada
  treinta segundos.

## [0.9.0] - 2026-10-17

### Añadido

- Las misiones repetibles muestran su ritmo en las listas de guías: diaria,
  semanal, repetible o de temporada.
- En pantalla completa, Esc sale de ella, y el panel gana un botón de
  pantalla completa.
- Cada atajo tiene una cruz para dejarlo sin tecla.

### Cambiado

- La pantalla completa pasa primero entre los atajos de las ventanas.
- Los encabezados de logros de las guías ya no muestran un rango de niveles:
  el sitio lo da para muy pocas misiones.
- Los caminos de misiones encabezan la zona a la que llevan, y el camino de
  una mazmorra queda justo encima de ella.
- DT Hub usa mucho menos procesador con el panel visible, y casi nada cuando
  está minimizado.
- Cada ventana de juego ocupa unos 160 MB menos de memoria en el teléfono.
- Un teléfono apartado desde hace días ya no ralentiza el panel.

### Corregido

- La línea de una cuenta conserva su altura al abrirse su ventana: las
  líneas de abajo ya no saltan.
- Una cuenta arrastrada ocupa su nuevo lugar en la lista en cuanto se
  suelta, incluso varias veces seguidas.
- El sonido del juego ya no se corta con un Wi-Fi cargado: guarda su propia
  reserva, como la imagen.

## [0.8.22] - 2026-10-16

### Cambiado

- La ayuda sobre la Carpeta segura de Samsung cubre también un inicio de
  sesión bloqueado en Island, y Parallel Space para una cuenta más.

### Corregido

- En Android 14 y anteriores, un clic en un juego cuyo teléfono se durmió
  despierta el teléfono, y los clics siguientes vuelven a llegar.

## [0.8.21] - 2026-10-16

### Cambiado

- Los atajos se agrupan en tres partes, y las cuentas 1 a 8 y los tamaños 1 a
  4 caben cada uno en una línea que se despliega.

## [0.8.20] - 2026-10-16

### Añadido

- F1 a F8 ponen en primer plano la cuenta de esa línea de la lista, en su
  pestaña si está en el marco. Su tecla aparece en el título de la ventana y
  junto a la cuenta. Se cambian en Atajos.

### Corregido

- Un error inesperado ya no abre una ventana nueva cada medio segundo: un solo
  informe, y DT Hub sigue usable detrás.
- El tiempo de juego ahora cuenta las ventanas cerradas desde DT Hub: la cruz
  de una pestaña, un atajo, Salir.
- Una ventana cerrada mientras se abría ya no sigue marcada como abierta, y su
  juego ya no sigue funcionando en el teléfono.
- Una misma cuenta ya no puede abrirse dos veces al lanzarla durante el
  arranque.
- Un teléfono lento en responder ya no cierra todas las ventanas de juego.
- Cerrar el marco de pestañas ya no hace aparecer las pestañas ocultas, y un
  ligero deslizamiento sobre la cruz de una pestaña cierra la cuenta en lugar
  de mover la pestaña.
- Ordenar las ventanas ya no le da el teclado a cada ventana minimizada.
- Un icono de cuenta dañado ya no provoca errores repetidos.
- Salir siempre cierra DT Hub, y relanzarlo mientras se cierra ya no lo hace
  fallar.
- Un ajuste que no se pudo guardar ahora lo dice en la banda.
- Tras una descarga demasiado larga, la ventana de las herramientas vuelve a
  ofrecer «Reintentar» y «Continuar sin».

## [0.8.19] - 2026-10-16

### Añadido

- Cada pestaña lleva una cruz que cierra solo su cuenta.

### Cambiado

- Ctrl + E apaga la pantalla del teléfono aunque «Apagar la pantalla del
  teléfono mientras se juega» esté desmarcado: la del juego en primer plano, o
  la de todos los teléfonos desde otra ventana de DT Hub.
- «En cuadrícula» aparece a partir de tres ventanas de juego.

### Corregido

- Tras «Apagar», la línea que indica que la pantalla del teléfono está
  encendida ya no vuelve durante unos segundos.

## [0.8.18] - 2026-10-15

### Añadido

- Si enciendes la pantalla del teléfono durante el juego, para una llamada o un
  mensaje, una línea bajo el teléfono permite volver a apagarla, igual que
  Ctrl + E desde una ventana de juego.
- «En cuadrícula» coloca cuatro ventanas de juego en los cuatro cuartos de
  la pantalla, también con Ctrl + G.
- Una opción muestra la batería, el calentamiento, el lag y el tiempo de
  juego en el título de cada ventana de juego.

## [0.8.17] - 2026-10-15

### Cambiado

- Las ventanas de juego y las pestañas muestran solo el nombre de la cuenta,
  sin «DT Hub» delante.

### Corregido

- En una pestaña, el icono de una cuenta sin color vuelve a pegarse al borde
  izquierdo.

## [0.8.16] - 2026-10-15

### Añadido

- «Todas las versiones», en Novedades, abre las notas de cada versión en
  GitHub, en el idioma de la aplicación.

### Cambiado

- La casilla de cuenta «Corregir un juego desplazado» pasa a ser «Formato
  del teléfono (si el juego se desplaza)», y su descripción dice dejarla sin
  marcar en la mayoría de los casos.

## [0.8.15] - 2026-10-15

### Corregido

- Bitdefender ya no señala los anuncios del mapa mostrado en el Portal DT:
  sus dominios quedan inaccesibles desde todas las ventanas de DT Hub.
- Los campos de la vinculación muestran un ejemplo de lo que hay que escribir.

## [0.8.14] - 2026-10-15

### Añadido

- Con tu seguimiento de Papycha vinculado, cada zona de misiones muestra
  cuántas misiones están hechas sobre su total, y cuántas están en curso.
- Al pasar el ratón, «Por hacer» y «Accesibles» dicen qué deja cada filtro.

### Cambiado

- Con un filtro activo, el número junto a una zona es el de las misiones que
  siguen mostrándose.
- Las zonas de misiones ya no muestran rangos de niveles.

## [0.8.13] - 2026-10-15

### Corregido

- La ventana del Portal DT ya no dispara la alerta de Bitdefender: sus
  anuncios se rechazan, como en el mapa.
- El nivel del personaje queda alineado con su nombre en las guías.

### Cambiado

- «¿Dónde encuentro mi frase?» lleva directamente a tu página de seguimiento
  de Papycha y dice exactamente qué copiar.

## [0.8.12] - 2026-10-15

### Corregido

- La pantalla completa (Ctrl+5) en modo pestañas cubre toda la pantalla, sin
  barra de pestañas ni franjas negras.
- El mapa y DofusRoom se abren en el idioma de DT Hub y no en el de Windows;
  las herramientas que solo existen en francés lo indican.

### Añadido

- Seguimiento de misiones de Papycha en las guías: vincula tu seguimiento,
  una misión pasa a «en curso» cuando sigues sus etapas, se marca terminada
  con un clic, y la lista muestra el estado de cada misión con filtros.
- «Mis misiones» abre tu panel de Papycha.
- Un botón «Portal DT» abre lomitall.fr en una ventana de DT Hub.
- Un botón junto a la cruz minimiza el panel; Ctrl+P lo hace volver.
- La distancia «Algo lejana», entre Lejana y Normal.
- Al pasar el ratón, una calidad o una distancia muestra lo que ajusta:
  definición, imágenes por segundo, tasa de bits, densidad.

### Cambiado

- El botón de Discord pasa a la fila de herramientas de DOFUS Touch.

## [0.8.11] - 2026-10-14

### Corregido

- El juego vuelve a llenar la pantalla del PC, como antes de la 0.8.10, que
  le daba el formato del teléfono con franjas alrededor.

### Añadido

- «Corregir un juego desplazado», en el menú de una cuenta: para un
  dispositivo que dibuja el juego desplazado o cortado en tu pantalla, como
  una Galaxy Tab S10 Ultra en una pantalla ultrapanorámica, el juego conserva
  el formato de la pantalla del teléfono o la tableta.
- El panel de DT Hub se estira en altura por su borde inferior.

## [0.8.10] - 2026-10-14

### Corregido

- El juego se muestra con el formato de la pantalla del teléfono, sea cual
  sea la pantalla del PC: en una pantalla ultrapanorámica ya no se dibuja
  desplazado con su panel cortado, como en una Galaxy Tab S10 Ultra. La
  ventana del juego también toma ese formato.

### Eliminado

- El relanzamiento automático añadido en 0.8.9: el fallo al que apuntaba no
  era este. El informe de diagnóstico sigue diciendo cómo coloca el teléfono
  cada juego.

## [0.8.9] - 2026-10-14

### Corregido

- Un juego que el teléfono deja con un tamaño incorrecto en su ventana,
  desplazado con una franja negra y su panel cortado, se relanza una vez a
  tamaño completo.

### Cambiado

- El informe de diagnóstico dice cómo coloca el teléfono cada juego abierto,
  para encontrar lo que falla en un dispositivo que no podemos probar.

## [0.8.8] - 2026-10-13

### Corregido

- DofusRoom: el editor de mapa queda justo bajo la barra de título, y la
  lista ya no se desplaza al vacío cuando un anuncio queda vacío.

### Cambiado

- El menú de herramientas dice para qué sirve DofusRoom: las líneas de
  visión de los mapas de combate.

## [0.8.7] - 2026-10-13

### Añadido

- DofusRoom se suma a las herramientas de DOFUS Touch: las líneas de visión
  de los mapas de combate de Touch, en una ventana junto al juego.
- Una alerta de batería se puede ocultar desde su página de ayuda, en un
  dispositivo que no tiene ese ajuste, y volver a mostrar desde la ayuda.
- Un teléfono sin el juego puede mostrar igualmente sus otras aplicaciones,
  con el «+».

### Cambiado

- La ayuda para un dispositivo que sigue sin conexión tras el emparejamiento
  nombra las causas habituales: banda wifi, red pública, cortafuegos, VPN.

## [0.8.6] - 2026-10-13

### Añadido

- La calidad personalizada ofrece 90 y 120 imágenes por segundo, para los
  teléfonos con pantalla rápida.

## [0.8.5] - 2026-10-12

### Corregido

- Cambiar de pestaña en el marco con pestañas ya no hace parpadear en blanco
  una parte de la ventana.

## [0.8.4] - 2026-10-12

### Cambiado

- La opción «Imagen más nítida» ya no aumenta el ancho de banda Wi-Fi, que
  hacía ir el juego a tirones con varias cuentas abiertas.

### Corregido

- Ctrl+5, pulsado una segunda vez, sale de la pantalla completa y devuelve a
  las ventanas su tamaño y su sitio.
- El panel de ajustes ya no se puede maximizar arrastrándolo a la parte de
  arriba de la pantalla, y un panel que se quedó maximizado vuelve a abrirse a
  su tamaño normal.
- El marco con pestañas sale de la pantalla completa al tamaño que tenía.

## [0.8.3] - 2026-10-12

### Añadido

- Una casilla «Imagen más nítida» bajo los niveles de calidad dibuja el juego
  al doble del tamaño de la ventana: el texto de color, como el rojo sobre
  gris, queda tan nítido como el blanco.

## [0.8.2] - 2026-10-11

### Corregido

- En tableta, el juego se abre a pantalla completa en su ventana en lugar de
  una ventana flotante dentro de ella, y el chat vuelve a verse.

## [0.8.1] - 2026-10-11

### Corregido

- La densidad de la calidad personalizada por fin llega al juego: se ignoraba
  en todas las cuentas. Su lista también muestra su valor, se puede escribir y
  se aplica en cuanto se elige.
- Un ajuste cambiado mientras las ventanas se reabren ya no se pierde.
- La ventana de Dofus Touch Map ya no envía sus ventanas publicitarias al
  navegador.
- Los lectores de pantalla nombran los botones de icono del panel y leen las
  opciones de sus listas tal como se muestran.

## [0.8.0] - 2026-10-11

### Añadido

- Un menú de herramientas de DOFUS Touch en la pestaña Dispositivos: Dofus Touch
  Map y Calcofus se abren en una ventana de DT Hub, DTStuff y OcrApp se
  instalan y se abren desde el PC, DofusBook se abre en el navegador.
- Cada línea de alerta tiene un enlace Ayuda, adaptado a la aplicación en
  cuestión y a la marca del teléfono.
- Un teléfono Honor o Huawei conectado pero no detectado recibe los pasos de
  sus propios menús.
- Un controlador que retiene la depuración del teléfono sin pasársela a DT Hub
  se nombra, con los pasos para sustituirlo.
- Un juego guardado en una Carpeta segura de Samsung bloqueada se indica, con
  cómo desbloquearla y mantenerla abierta.
- La vinculación inalámbrica acepta la dirección escrita a mano cuando el
  teléfono no aparece.
- La calidad personalizada permite ajustar la densidad de la pantalla del
  juego: la interfaz mantiene su tamaño cuando la ventana es más pequeña.
- El Almanax lista las ofrendas de la semana, cada una lista para copiar en la
  búsqueda del mercadillo, y la ofrenda del día se copia con un clic.
- Buscar un oficio en el Almanax, como Minero, lista sus días de bonus en los
  próximos dos meses, recolección y fabricación.
- El Almanax señala los días que tienen además una misión repetible especial
  o una bendición, con adónde ir.

### Cambiado

- Un atajo puede ser una sola tecla, como Tab; solo las teclas que escriben
  en el chat del juego reciben un aviso.
- El clic derecho hace Atrás en las ventanas de juego, como en scrcpy.
- La tarjeta «Ningún aparato detectado» y el mensaje de controlador ausente
  dan la causa real y qué hacer.
- La ventana Dofus Touch Map se carga sin los anuncios que activaban los
  antivirus, y ofrece abrir el sitio en el navegador o hacer una donación.
- Una Carpeta segura que Samsung cierra al PC se dice tal cual, y el consejo
  de Samsung ahora lleva a un perfil de trabajo creado con Island.

### Eliminado

- La línea del perfil Android bajo una cuenta renombrada.

### Corregido

- El panel sigue visible tras salir con cuentas en pestañas.

## [0.7.11] - 2026-10-10

### Cambiado

- La ayuda de Samsung indica qué hacer cuando la depuración USB aparece en
  gris por el Bloqueador automático.

### Corregido

- Kaspersky eliminaba DT Hub como troyano: ahora busca sus actualizaciones
  sin la API de GitHub, y ya no reescribe sus accesos directos cuando ya son
  correctos.

## [0.7.10] - 2026-10-10

### Cambiado

- La ayuda del botón de vinculación y la confirmación de eliminación indican
  que la vinculación solo sirve para la conexión inalámbrica, y cómo recuperar
  un aparato eliminado.

### Corregido

- Un aparato eliminado vuelve en cuanto se conecta de nuevo su cable USB.
- La pastilla de ajustes y los botones de cada cuenta quedan alineados de una
  fila a otra, sea cual sea la distancia o la calidad mostrada, y junto a una
  aplicación añadida.
- Los botones de la derecha ya no se desplazan cuando la lista de aparatos
  empieza a desplazarse.

## [0.7.9] - 2026-10-04

### Añadido

- La ventana de informe de problemas también lleva al servidor Discord, con
  el informe copiado, para recibir ayuda sin cuenta de GitHub.

### Corregido

- En una pestaña, é, à, ? y las demás teclas que no son letras vuelven a
  escribir en el juego.

## [0.7.8] - 2026-10-04

### Cambiado

- Un aviso de lag aparece en un minuto aproximadamente en lugar de dos, y
  los avisos de calor y memoria se actualizan cada treinta segundos.

### Corregido

- Un teléfono que pierde el Wi-Fi sale del panel en un segundo
  aproximadamente, y ya no en varios.
- Un teléfono conectado durante un barrido ya no espera al siguiente para
  aparecer.

## [0.7.7] - 2026-10-03

### Añadido

- El título del marco con pestañas recuerda los atajos, como las ventanas
  libres.
- Seis nuevos colores de cuenta, un tono claro para cada uno de los seis.

### Cambiado

- Una ventana solo lleva el color de su cuenta en el borde, suavizado, en
  el marco como en ventana libre; la barra de título queda como la dibuja
  Windows.
- Las pestañas pierden su fondo teñido, y la activa se subraya con el color
  de su cuenta.
- Los colores de cuenta son más vivos.

### Corregido

- Una cuenta sacada del marco recupera el color de su borde.

## [0.7.6] - 2026-10-03

### Corregido

- Tras un Alt+Tab, el teclado sigue llegando al juego: una ventana de juego
  podía creer que Alt seguía pulsado y quedarse con todas las teclas.

## [0.7.5] - 2026-10-03

### Cambiado

- La calidad media pasa a 30 imágenes por segundo: alrededor de medio núcleo
  menos en el teléfono, y la mitad de tasa de bits.

### Corregido

- Un teléfono que se ralentiza porque su superficie está demasiado caliente
  ahora se indica, en teléfonos como los Xiaomi que solo lo dicen por ese
  sensor.
- Ctrl+Tab pulsado en las guías, el panel o el almanax devuelve el marco con
  pestañas y cambia de cuenta.

## [0.7.4] - 2026-10-03

### Corregido

- En el marco con pestañas, Ctrl+Tab sigue cambiando de cuenta tras volver
  a él con Alt+Tab.

## [0.7.3] - 2026-10-03

### Añadido

- El panel indica cuándo el teléfono, su Wi-Fi o el PC hacen que el juego
  vaya a tirones, y qué hacer.

### Cambiado

- Un teléfono muestra una sola línea de avisos: el más grave, con el número
  de los demás, todos visibles al pasar el ratón.
- Los consejos de Wi-Fi pasan a la casilla de conexión junto al nombre, que
  solo se pone ámbar por un problema en curso.

### Corregido

- Un teléfono conectado a la vez por su nombre y por su dirección ya no
  muestra sus avisos dos veces.

## [0.7.2] - 2026-10-02

### Cambiado

- Una fila de mazmorra empieza por su nivel, termina con su llave y vuelve a
  mostrar su piedra de alma, con su icono.

### Corregido

- Todas las posiciones de mazmorra se escriben con una coma.

## [0.7.1] - 2026-10-02

### Cambiado

- Las filas de mazmorras son más ligeras: la cabecera del tramo indica la
  piedra de alma común, y una fila solo muestra el tamaño si es distinto.
- Los botones con marco toman un leve contorno azul al pasar el ratón, el
  foco del teclado se ve como un anillo redondeado y cada botón responde al
  clic.

### Corregido

- El nivel de las mazmorras de nivel 200 ya no aparece cortado.

## [0.7.0] - 2026-10-01

### Cambiado

- El informe de error indica la dirección de la página tras el lugar del
  error, para que Papycha la abra directamente.

### Corregido

- La barra superior de Papycha ya no tapa las guías ni el informe de error
  desde la actualización de octubre del sitio.

## [0.6.2] - 2026-09-30

### Corregido

- Cerrar la ventana de pestañas ya no olvida sus cuentas ni su lugar: todo
  vuelve en el siguiente inicio.

## [0.6.1] - 2026-09-28

### Corregido

- Quitar una app añadida muestra una carga en lugar de parecer que no hace
  nada.

## [0.6.0] - 2026-09-28

### Añadido

- Opción para apagar la pantalla del teléfono mientras juegas: se calienta
  menos y la batería dura más.
- El botón + puede mostrar cualquier app ya instalada, como un DOFUS Touch
  clonado, o clonar el juego en una cuenta nueva como antes.
- Una app añadida así se quita con la papelera de su fila.

### Cambiado

- Las pestañas toman el color de su cuenta.

## [0.5.2] - 2026-09-27

### Añadido

- La fila de cada teléfono avisa cuando su memoria está llena, el momento en
  que las acciones empiezan a ir lentas.

## [0.5.1] - 2026-09-27

### Corregido

- Tras un Ctrl+Tab, una cuenta podía dejar de mover a su personaje.

## [0.5.0] - 2026-09-27

### Añadido

- El panel muestra qué hace cada cuenta, y desde hace cuánto.
- Cada teléfono muestra su batería y su Wi-Fi, y su temperatura o su espacio
  libre cuando importa.
- Cada cuenta tiene un color, en su fila, su pestaña y su ventana (Windows 11
  para la ventana).
- Un teléfono que no responde indica dónde mirar, con los pasos para su marca.
- Un botón al pie del panel abre el Discord de DT Hub.

### Cambiado

- Filas más claras: iniciar y detener en el mismo sitio, los ajustes de la
  cuenta en una sola etiqueta.

### Corregido

- El idioma elegido se aplica en todas partes, y un teléfono ya no aparece dos
  veces.

## [0.4.0] - 2026-09-14

### Añadido

- La distancia en el juego se ajusta por cuenta, como la calidad.

### Eliminado

- El ajuste «Registrar las imágenes por segundo».

### Corregido

- Las ventanas de juego ya no se quedan en negro, y el primer inicio ya no
  pide un segundo clic.
- Una cuenta renombrada conserva su nombre y su lugar en la lista.
- Un teléfono cuya dirección cambió se vuelve a conectar, y vincular un
  teléfono nuevo vuelve a funcionar.
- Un inicio o una acción que falla se indica y sigue siendo legible.

### Cambiado

- La lista de teléfonos aparece más rápido.

## [0.3.0] - 2026-09-12

### Añadido

- El final de una misión indica lo que desbloquea.

### Cambiado

- El panel muestra la batería y el resumen de cada teléfono, y el tiempo de
  juego de la semana por cuenta.
- Un nivel de calidad por cuenta, con sus propias imágenes por segundo.
- Un ratón simulado, como último recurso para los teléfonos que rechazan los
  clics.
- Los ajustes se pueden guardar y restaurar.

### Corregido

- La aplicación se abre cuatro veces y media más rápido y ya no falla al
  arrancar.
- Una conexión perdida ya no cierra la aplicación.
- Cerrar una ventana también cierra el juego en el teléfono.
- El ajuste de idioma funciona, y el español ya no mezcla tú y usted.
