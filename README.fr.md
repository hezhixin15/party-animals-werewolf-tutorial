# Tutoriel Loup-Garou de Party Animals (Projet de fan non officiel)

<p align="center">
  <a href="README.md">English</a> &nbsp;|&nbsp;
  <a href="README.zh-CN.md">简体中文</a> &nbsp;|&nbsp;
  <a href="README.pt-BR.md">Português (Brasil)</a> &nbsp;|&nbsp;
  <a href="README.ja.md">日本語</a> &nbsp;|&nbsp;
  <a href="README.th.md">ไทย</a> &nbsp;|&nbsp;
  <a href="README.zh-TW.md">繁體中文（台灣）</a> &nbsp;|&nbsp;
  <a href="README.es-ES.md">Español (España)</a> &nbsp;|&nbsp;
  <a href="README.ko.md">한국어</a> &nbsp;|&nbsp;
  <strong>Français</strong> &nbsp;|&nbsp;
  <a href="README.de.md">Deutsch</a>
</p>

> **Déclaration non officielle** : Ce projet est un travail non officiel d'enseignement pour les fans réalisé par les joueurs. Il n'a aucun lien avecParty Animals officiel et ses développeurs et éditeurs, et n'a pas été officiellement autorisé ou reconnu. Les droits d'auteur et les marques commerciales du nom deParty Animals, des noms de personnages et des paramètres associés appartiennent à leurs titulaires de droits.
>
> **Entièrement gratuit** : ce projet ne comporte aucun achat intégré, publicité ou contenu payant, **n'accepte aucune forme de don ou de parrainage** et ne dispose d'aucun canal de paiement ; si quelqu'un d'autre facture ou sollicite des dons au nom de ce projet, il s'agit d'une usurpation d'identité.
>
> À des fins d'apprentissage et de communication uniquement. Si le titulaire des droits estime que le contenu est inapproprié, veuillez nous contacter via Issue et je le traiterai immédiatement ou le retirerai des étagères.

À l'aide de couloirs 3D + de personnages contrôlables, les règles du mode d'élimination des loups-garousParty Animals et le gameplay de 24 identités sont transformés en un enseignement interactif qui peut être utilisé par vous-même. Chaque personnage possède un niveau indépendant : carte de rôle → carte explicative → procédure pas à pas de la mission → vote en réunion → 3 quiz.

Actuellement, ne prend en charge que le contrôle du clavier et de la souris

## télécharger

Accédez à la page **Releases(https://github.com/hezhixin15/party-animals-werewolf-tutorial/releases/latest)** pour télécharger (choisissez-en une) :

| Fichier | Taille | Descriptif |
| --- | --- | --- |
| `PartyAnimals_WerewolfTutorial_Setup.exe` | 168,5 Mo | **Recommandé**. Double-cliquez pour installer dans le répertoire utilisateur actuel (aucun droit d'administrateur requis) et créez automatiquement un raccourci bureau/menu Démarrer ; le répertoire d'installation est livré avec` 卸载程序.exe`, qui peut également être désinstallé dans « Paramètres → Applications » ou « Programmes et fonctionnalités » dans le panneau de configuration |
| `PartyAnimals_WerewolfTutorial_Portable.exe` | 58,5 Mo | Fichier unique sans installation, double-cliquez pour jouer. Le premier démarrage sera automatiquement décompressé en`%LOCALAPPDATA%\MengshouParty\Corridor3D`, puis démarrera directement |
| `Corridor3D_Win64.zip` | 46,9 Mo | Package compressé sans installation, double-cliquez sur`Corridor3D.exe`après décompression (tous les fichiers doivent être placés dans le même répertoire) |

- Configuration système requise :Windows10/11 64 bits ; aucune bibliothèque d'exécution supplémentaire ou .NET n'est requise.
- Une fois l'installation terminée, double-cliquez sur le raccourci « Démonstration du didacticielParty Animals ·Werewolf Killing » sur le bureau pour démarrer.
- Le programme n'est pas signé numériquement. Si «Windowsa protégé votre ordinateur » apparaît, cliquez simplement sur « Plus d'informations → Exécuter quand même ».
- Voir`SHA256SUMS.txt`dans la version pour la valeur de contrôle SHA-256 de chaque pièce jointe.



## Contenu et fonctionnalités

- **24 personnages tous entraînables** : Tueur qui change de visage, Peanut Man + 22 essais de personnages (11 bons citoyens, 7 tueurs, 4 neutres).
- **Scène de couloir 3D** : couloir en U (tronçon retour de 14 mètres), 6 PNJ numérotés de 1 à 6, "Bouton de réunion d'urgence" rouge, discours de réunion/vote/vote.
- **Enseignement complet en boucle fermée** : Casting → Carte d'explication (rôle/camp/compétence/objectif/simplification de l'enseignement) → Tâches en 2~3 étapes → Carte de règlement → 3 quiz (vous pouvez sauter une seule question ou tout sauter).
- **Vous pouvez apprendre même si vous mourez au combat** : après avoir été attaqués, Anchorman et Screamer sont entrés en collision, sont tombés au sol et sont devenus gris. Ensuite, ils sont automatiquement entrés dans la réunion. Le bouton de vote des joueurs morts n'était pas sélectionnable et ils ne pouvaient que regarder le vote.
- **Prend en charge 1K / 2K / 4K** : police dynamiqueTMP, échantillonnage de 96 px, jeu d'images uniques de 4 096 ; l'interface est mise à l'échelle selon 1920×1080.
- **10 langues d'interface** : Chinois simplifié, Português (Brésil), Japonais, ไทย, Chinois traditionnel (Taiwan), Español (España), 한국어, Français, Deutsch, English. Appuyez pour la première fois sur la langue du système pour la sélectionner automatiquement (les langues système non prises en charge reviennent à l'anglais) ; appuyez surESCdans le jeu et cliquez sur «语言管理» sous l'icône du globe dans le coin supérieur droit pour basculer à tout moment et mémoriser la sélection ; le programme d'installation et de désinstallation prend également en charge ces 10 langues.
- **Police open source** : L'interface utiliseNoto Sans SC/Noto Sans KR/Noto Sans Thai(tousSIL OFL 1.1), qui peuvent être librement distribués avec le projet.

## fonctionner

| Bouton | Fonction |
| --- | --- |
| --- | --- |
| Faites glisser la souris | Faites pivoter la perspective (Q/E peut être tourné avec le clavier) |
| --- | --- |
| F | Interaction : dialogue, tirez sur le bouton de conférence d'urgence (à moins de 2 mètres) ; Engineer Man/Ordinary Killer appuyez et maintenez à côté du couvercle du trou d'égout pendant environ 1 seconde pour percer |
| V | Clés de compétence : Enquêter/Dessiner/Assassiner/Tuer/Infecter/Placer une bombe/Ouvrir un radar/Dévorer (à moins de 2 mètres de la cible) |
| --- | --- |
| Tab | Ingénieur / Tueur ordinaire Vérifiez l'emplacement du couvercle du trou d'homme |
| --- | --- |
| --- | --- |
| R | Redémarrez ce niveau |
| --- | --- |


## Polices et licences

- **Ce projet adopte une licence personnalisée « Pas d'utilisation commerciale uniquement »** : VoirLICENSE(LICENSE). Vous pouvez librement étudier, rechercher, modifier, créer des œuvres secondaires et partager publiquement. **Sauf qu'il ne peut pas être utilisé à des fins commerciales** (les produits payants, la monétisation publicitaire, les achats intégrés, le financement participatif, l'utilisation commerciale en entreprise, la personnalisation payante, etc. sont tous des fins commerciales).
- Police d'interface : **Noto Sans SC/ KR / Thai**, SIL Open Font License 1.1, voirOFL.txt(小游戏/Corridor3D/Assets/Fonts/OFL.txt) pour le texte intégral de la licence. Les polices sont distribuées sous leur licence d'origine et ne sont pas soumises à la clause d'interdiction d'utilisation commerciale ci-dessus.
- Les ressources propres deUnity/ Unity Engine (policeLiberationSansdeTMP, atlasEmojiOne, etc.) sont également distribuées selon leur licence d'origine, et les instructions d'attribution restent dans`Assets/TextMesh Pro/`.
- Les droits d'auteur du nom deParty Animals, du nom du personnage et des paramètres associés appartiennent à son titulaire des droits et n'entrent **pas dans le champ d'application de la licence ci-dessus**. Ce projet n'a aucun lien avec l'ayant droit.

## Utilisez l'IA pour vous aider à mémoriser les introductions de personnages (facultatif)

Le` 狼人杀/狼人杀人物介绍.xlsx`dans l'entrepôt est la table d'introduction des personnages. Vous pouvez l'envoyer à l'IA avec cette invite :

```text
你现在扮演面试官，只根据我提供的文档内容向我提问。
每次只问一道题；我答错或说不知道时，请直接告诉我正确答案并解释，然后记下这道题。
等我说“可以了”再问下一题。全部考完后，根据我的答题情况打一个 0~100 分的评分，并指出薄弱点；
然后重新开始一轮，专门考上一轮答错或不会的题。现在开始第一题。
```


## Commentaires et contributions

Les problèmes, commentaires de bugs ou suggestions sont les bienvenus. Les PR sont également invités à corriger la copie et à compléter l'enseignement du rôle. Veuillez utiliser votre propre texte/matériel original ou du matériel sous licence open source lorsque vous soumettez du contenu. Ne téléchargez pas d’art officiel, d’audio, de logos ou de matériel non autorisé. Ce projet ne reçoit aucun don ni parrainage.

Une partie du code et des traductions de ce projet ont été générées par l'IA
