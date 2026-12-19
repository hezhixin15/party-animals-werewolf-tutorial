# Tutorial de Hombres Lobo de Party Animals (Proyecto de Fan No Oficial)

<p align="center">
  <a href="README.md">English</a> &nbsp;|&nbsp;
  <a href="README.zh-CN.md">简体中文</a> &nbsp;|&nbsp;
  <a href="README.pt-BR.md">Português (Brasil)</a> &nbsp;|&nbsp;
  <a href="README.ja.md">日本語</a> &nbsp;|&nbsp;
  <a href="README.th.md">ไทย</a> &nbsp;|&nbsp;
  <a href="README.zh-TW.md">繁體中文（台灣）</a> &nbsp;|&nbsp;
  <strong>Español (España)</strong> &nbsp;|&nbsp;
  <a href="README.ko.md">한국어</a> &nbsp;|&nbsp;
  <a href="README.fr.md">Français</a> &nbsp;|&nbsp;
  <a href="README.de.md">Deutsch</a>
</p>

> **Declaración no oficial**: Este proyecto es un trabajo de enseñanza no oficial realizado por jugadores. No tiene ninguna conexión con el funcionarioParty Animals y sus desarrolladores y editores, y no ha sido autorizado ni reconocido oficialmente. Los derechos de autor y las marcas comerciales del nombre deParty Animals, los nombres de los personajes y las configuraciones relacionadas pertenecen a sus titulares de derechos.
>
> **Completamente gratis**: este proyecto no tiene compras dentro de la aplicación, publicidad ni contenido pago, **no acepta ninguna forma de donación o patrocinio** y no tiene ningún canal de pago; Si alguien más cobra o solicita donaciones en nombre de este proyecto, todo es suplantación.
>
> Sólo para fines de aprendizaje y comunicación. Si el titular de los derechos cree que el contenido es inapropiado, comuníquese con nosotros a través de Issue y lo manejaré de inmediato o lo eliminaré de los estantes.

Usando corredores 3D + personajes controlables, las reglas del modo de matar hombres loboParty Animals y la jugabilidad de 24 identidades se convierten en una enseñanza interactiva que usted mismo puede manejar. Cada personaje tiene un nivel independiente: tarjeta de rol → tarjeta de explicación → recorrido de la misión → votación de la reunión → 3 pruebas.

Actualmente solo admite control de teclado y mouse

## descargar

Vaya a la página **Versiones(https://github.com/hezhixin15/party-animals-werewolf-tutorial/releases/latest)** para descargar (elija una):

| Archivo | Tamaño | Descripción |
| --- | --- | --- |
| `PartyAnimals_WerewolfTutorial_Setup.exe` | 168,5 MB | **Recomendado**. Haga doble clic para instalar en el directorio de usuario actual (no se requieren derechos de administrador) y cree automáticamente un acceso directo en el escritorio/menú de inicio; el directorio de instalación viene con` 卸载程序.exe`, que también se puede desinstalar en "Configuración → Aplicaciones" o "Programas y características" en el panel de control |
| `PartyAnimals_WerewolfTutorial_Portable.exe` | 58,5 MB | Archivo único sin instalación, haga doble clic para reproducir. El primer inicio se descomprimirá automáticamente a`%LOCALAPPDATA%\MengshouParty\Corridor3D`y luego comenzará directamente |
| `Corridor3D_Win64.zip` | 46,9 MB | Paquete comprimido sin instalación, haga doble clic en`Corridor3D.exe`después de la descompresión (todos los archivos deben colocarse en el mismo directorio) |

- Requisitos del sistema:Windows10/11 de 64 bits; no se requieren bibliotecas de tiempo de ejecución adicionales ni .NET.
- Una vez completada la instalación, haga doble clic en el acceso directo "Party Animals ·Demostración del tutorial sobre matanza de hombres lobo" en el escritorio para comenzar.
- El programa no está firmado digitalmente. Si aparece el mensaje "Windowsha protegido su computadora", simplemente haga clic en "Más información → Ejecutar de todos modos".
- Consulte`SHA256SUMS.txt`en la versión para conocer el valor de verificación SHA-256 de cada archivo adjunto.



## Contenido y características

- **24 personajes entrenables**: Asesino que cambia de cara, Peanut Man + 22 pruebas de personajes (11 buenos ciudadanos, 7 asesinos, 4 neutrales).
- **Escena del corredor 3D**: corredor en forma de U (sección de retorno de 14 metros), 6 NPC numerados del 1 al 6, "Botón de reunión de emergencia" rojo, discurso/votación/votación de la reunión.
- **Ciclo cerrado de enseñanza completo**: Casting → Tarjeta de explicación (rol/campamento/habilidad/objetivo/simplificación de la enseñanza) → Tareas de 2 a 3 pasos → tarjeta de liquidación → 3 pruebas (puede omitir una sola pregunta o omitir todas).
- **Puedes aprender incluso si mueres en la batalla**: Después de ser atacados, Anchorman y Screamer chocaron, cayeron al suelo y se volvieron grises. Luego entraron automáticamente a la reunión. El botón de votación de los jugadores muertos no era seleccionable y solo podían ver la votación.
- **Admite 1K / 2K / 4K**: fuente dinámicaTMP, muestreo de 96 píxeles, conjunto de 4096 imágenes individuales; la interfaz está escalada según 1920×1080.
- **10 idiomas de interfaz**: chino simplificado, portugués (Brasil), japonés, ไทย, chino tradicional (Taiwán), español (España), 한국어, francés, alemán, inglés. Presione el idioma del sistema por primera vez para seleccionar automáticamente (los idiomas del sistema no admitidos vuelven al inglés); presionaESCen el juego y haz clic en "语言管理" debajo del ícono del globo en la esquina superior derecha para cambiar en cualquier momento y recordar la selección; el instalador y el desinstalador también admiten estos 10 idiomas.
- **Fuente de código abierto**: la interfaz utilizaNoto Sans SC/Noto Sans KR/Noto Sans Thai(todasSIL OFL 1.1), que se pueden distribuir gratuitamente con el proyecto.

## funcionar

| Botón | Función |
| --- | --- |
| --- | --- |
| Desliza el ratón | Girar la perspectiva (Q/E se puede girar con el teclado) |
| --- | --- |
| F | Interacción: diálogo, presione el botón de conferencia de emergencia (a menos de 2 metros); Ingeniero/Asesino ordinario presione y mantenga presionado junto a la tapa de registro durante aproximadamente 1 segundo para perforar |
| --- | --- |
| --- | --- |
| --- | --- |
| --- | --- |
| ESC | Menú de pausa: continúa el juego / reinicia este nivel / selecciona otro personaje; el ícono de tierra "语言管理" en la esquina superior derecha puede cambiar entre 10 idiomas de interfaz |
| R | Reiniciar este nivel |
| --- | --- |


## Fuentes y licencias

- **Este proyecto adopta una licencia personalizada "Solo sin uso comercial"**: consulteLICENSE(LICENSE). Puedes estudiar, investigar, modificar, crear trabajos secundarios y compartir públicamente libremente. **Excepto que no se puede utilizar con fines comerciales** (los productos pagos, la monetización de publicidad, las compras dentro de la aplicación, el crowdfunding, el uso comercial corporativo, la personalización paga, etc. son todos fines comerciales).
- Fuente de interfaz: **Noto Sans SC/ KR / Thai**, Licencia de fuente abierta SIL 1.1; consulteOFL.txt(小游戏/Corridor3D/Assets/Fonts/OFL.txt) para obtener el texto completo de la licencia. Las fuentes se distribuyen bajo su licencia original y no están sujetas a la cláusula de no uso comercial anterior.
- Los recursos propios deUnity/Unity Engine (fuenteLiberationSansdeTMP, atlasEmojiOne, etc.) también se distribuyen de acuerdo con su licencia original, y las instrucciones de atribución permanecen en`Assets/TextMesh Pro/`.
- Los derechos de autor del nombre deParty Animals, el nombre del personaje y las configuraciones relacionadas pertenecen a su titular de derechos y **no están dentro del alcance de la licencia anterior**. Este proyecto no tiene conexión con el titular de los derechos.

## Usa IA para ayudarte a memorizar las presentaciones de los personajes (opcional)

El` 狼人杀/狼人杀人物介绍.xlsx`en el almacén es la tabla de introducción de personajes. Puedes enviarlo a la IA con este mensaje:

```text
你现在扮演面试官，只根据我提供的文档内容向我提问。
每次只问一道题；我答错或说不知道时，请直接告诉我正确答案并解释，然后记下这道题。
等我说“可以了”再问下一题。全部考完后，根据我的答题情况打一个 0~100 分的评分，并指出薄弱点；
然后重新开始一轮，专门考上一轮答错或不会的题。现在开始第一题。
```


## Comentarios y contribuciones

Se aceptan problemas, comentarios sobre errores o sugerencias. Los RP también pueden corregir la copia y complementar la enseñanza de roles. Utilice sus propios textos/materiales originales o materiales con licencia de código abierto al enviar contenido. No cargue arte, audio, logotipos o materiales no autorizados oficiales. Este proyecto no recibe donaciones ni patrocinios.

Parte del código y las traducciones de este proyecto fueron generados por IA
