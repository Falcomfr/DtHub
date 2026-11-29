# Décisions d'architecture

Une entrée par décision structurante : le contexte, le choix retenu et ce
qu'il coûte. Les entrées ne sont pas réécrites ; si une décision est
remplacée, on ajoute une entrée qui l'annule explicitement.

---

## D1 - Le dépôt vit sur le disque Windows

**2026-08-29 - Acceptée**

Le développement se pilote depuis WSL, mais WPF ne se compile et ne s'exécute
que sous Windows. Compiler via `\\wsl.localhost\...` expose à des problèmes de
chemins UNC dans MSBuild et NuGet, à des lenteurs, et rend l'exécution de
l'application publiée bancale.

Le dépôt est donc à `C:\Dev\DTHub`, compilé par le SDK Windows appelé en
interopérabilité (`dotnet.exe`). Un lien symbolique `~/dev/DT Hub` le rend
accessible depuis WSL.

Conséquence : les accès disque depuis WSL passent par `/mnt/c` et sont plus
lents. C'est acceptable au regard du gain de fiabilité.

---

## D2 - Quatre projets, dépendances orientées vers le noyau

**2026-08-29 - Acceptée**

`Core` ne dépend de rien et concentre les modèles et les fonctions pures,
notamment les parseurs de sortie ADB. C'est ce qui rend l'essentiel testable
sans téléphone, sans réseau et sans Windows.

`Infrastructure` implémente les contrats de `Core` : exécution de processus,
ADB, scrcpy, Win32, persistance. `App` ne contient que de l'interface.

`Core` et `Infrastructure` ciblent `net10.0` et non `net10.0-windows` : les
appels Win32 se font par `DllImport`, qui ne réclame pas la cible Windows. Le
projet de tests reste ainsi compilable et exécutable partout, ce qui simplifie
l'intégration continue.

---

## D3 - Identité produit centralisée

**2026-08-29 - Acceptée**

Le nom « DT Hub » est provisoire. Il n'apparaît qu'à deux endroits dans le
code : `Directory.Build.props` côté MSBuild et `ProductInfo.cs` côté C#. Les
espaces de noms `DtHub.*` restent des identifiants techniques et ne suivent
pas les changements de nom commercial.

---

## D4 - ADB et scrcpy téléchargés depuis leurs sources officielles

**2026-08-29 - Acceptée**

Le contrat de licence du SDK Android n'autorise pas la redistribution des
platform tools. ADB n'est donc pas embarqué : il est téléchargé depuis l'URL
officielle Google au premier lancement, vérifié, et installé dans le dossier
de données de l'utilisateur. Il est ensuite toujours invoqué par chemin
absolu, jamais via le `PATH`, pour ne pas dépendre d'une installation tierce
ni entrer en conflit avec elle.

scrcpy est sous Apache 2.0 et pourrait être embarqué. Il est tout de même
téléchargé, par le même mécanisme : l'installateur reste léger et il n'y a
qu'un seul chemin de mise en place à maintenir et à tester. Le `LICENSE.txt`
fourni dans l'archive amont est extrait tel quel.

L'archive Windows de scrcpy contient sa propre copie d'`adb.exe`. Elle n'est
pas utilisée : DT Hub garde celle de Google, dont il maîtrise la version, et
l'indique à scrcpy par la variable d'environnement `ADB`.

Conséquence : le premier lancement nécessite une connexion internet. C'est
annoncé à l'utilisateur.

---

## D5 - Lancer sur un utilisateur Android secondaire sans forker scrcpy

**2026-08-29 - Acceptée, vérifiée sur scrcpy v4.1**

Le besoin : ouvrir une application sur l'utilisateur Android 0, 10, 999 ou
n'importe quel autre identifiant valide, chacun dans sa propre fenêtre.

L'option `--start-app` de scrcpy ne prend pas d'identifiant d'utilisateur.
Plutôt que de maintenir un fork du serveur scrcpy, qui imposerait une chaîne
de compilation Java et Android SDK et un suivi permanent de l'amont, la
stratégie retenue est :

1. demander à scrcpy de créer un afficheur virtuel (`--new-display`) ;
2. lire l'identifiant de cet afficheur dans la sortie de scrcpy ;
3. lancer l'application nous-mêmes via ADB, avec l'utilisateur voulu :
   `am start --user <id> --display <displayId> -n <composant>`.

Cette voie ne modifie ni scrcpy ni l'application Android ciblée, et accepte
n'importe quel identifiant d'utilisateur entier.

Vérifications effectuées sur scrcpy v4.1 :

- `--new-display=<taille>/<densité>` est documenté et crée bien un afficheur
  virtuel détruit à la fermeture ;
- `NewDisplayCapture.java` journalise `New display: <taille>/<densité>
  (id=<identifiant>)`, relayé au client, donc lisible sur la sortie du
  processus ;
- `--start-app` ne prend aucun identifiant d'utilisateur, ce qui confirme
  qu'il ne peut pas répondre au besoin seul ;
- `--no-vd-system-decorations` permet de partir d'un afficheur vide plutôt que
  du lanceur du téléphone.

Reste à vérifier sur matériel réel, en phase 13 : le comportement sur un
utilisateur secondaire arrêté, et les applications qui refusent de s'ouvrir
sur un afficheur secondaire.

Le service de lancement reste conçu avec des stratégies interchangeables, de
sorte qu'un repli par patch du serveur scrcpy demeure possible. La procédure
qu'imposerait un tel patch est écrite dans
`third_party/scrcpy/MODIFICATIONS.md`.

---

## D6 - Pas d'icônes réelles d'applications dans le cycle 0.x

**2026-08-29 - Acceptée, à rouvrir. Rouverte le 2026-09-02, voir D67.**

Le sélecteur d'applications gagnerait à montrer les vraies icônes. Aucune voie
raisonnable ne le permet aujourd'hui :

- ADB n'expose pas les icônes. `dumpsys package` et `cmd package
  resolve-activity` ne rendent que des identifiants de ressource, pas les
  images.
- `scrcpy --list-apps` donne les noms mais pas les icônes.
- Extraire l'icône de l'APK supposerait de récupérer le fichier, qui pèse
  souvent des centaines de mégaoctets, puis de décoder les ressources
  Android. Le coût est sans rapport avec le bénéfice.
- Un assistant installé sur le téléphone est exclu : DT Hub ne modifie pas
  l'appareil au-delà de ce que fait scrcpy.

Le sélecteur affiche donc une pastille portant l'initiale du nom, colorée de
façon déterministe à partir du nom de paquet. Deux applications se
distinguent, ce qui est l'usage réel de l'icône dans une liste.

Ce que la décision préserve : les vrais noms d'applications, qui portent
l'essentiel de la reconnaissance, sont bien récupérés.

À rouvrir si scrcpy publie les icônes, ou si une extraction ciblée d'entrée
d'APK devient possible sans transférer le fichier entier.

---

## D7 - Raccourcis par RegisterHotKey, activés seulement sur nos fenêtres

**2026-08-29 - Acceptée**

Le cahier des charges demande que Ctrl+Tab reste disponible dans les autres
logiciels. Deux voies existaient :

- un crochet clavier de bas niveau, qui voit toutes les frappes du système et
  décide au cas par cas de les avaler. Techniquement souple, mais
  disproportionné : le programme observerait tout ce que l'utilisateur tape,
  et un tel crochet est indiscernable d'un enregistreur de frappe, pour un
  antivirus comme pour un lecteur du code ;
- `RegisterHotKey`, qui ne capte que les combinaisons déclarées, associé à un
  enregistrement conditionnel.

C'est la seconde qui est retenue. Un crochet d'événement système signale les
changements de fenêtre active ; aucune frappe n'y transite. Quand une fenêtre
de DT Hub prend le focus, les raccourcis sont enregistrés ; quand elle le
perd, ils sont retirés et les combinaisons reviennent aux autres logiciels.

Conséquences assumées :

- un raccourci déjà pris par un autre logiciel est refusé par Windows. Le
  refus est détecté et remonté à l'utilisateur plutôt que d'échouer en
  silence ;
- les raccourcis ne fonctionnent pas depuis une autre application, ce qui est
  précisément l'effet recherché.

---

## D8 - Pas de mode de globalisation invariant

**2026-08-29 - Acceptée**

`InvariantGlobalization` avait été activé par réflexe, pour réduire la taille
de la publication. C'est incompatible avec WPF : la liaison de données appelle
`XmlLanguage.GetSpecificCulture()`, qui échoue sans données de culture, et
chaque liaison lève alors une exception. Constaté au premier lancement réel.

Le réglage est retiré. L'interface est en français et affichera des dates et
des nombres localisés : les données de culture sont de toute façon
nécessaires.

Enseignement retenu : un réglage de publication ne se valide pas à la
compilation. Il faut lancer l'application.

---

## D9 - Une application dédiée à DOFUS Touch, pas un outil générique

**2026-08-29 - Acceptée, remplace le cadrage initial**

Le cahier des charges de départ demandait un outil générique, capable de
lancer n'importe quelle application Android. À l'usage, cette généralité ne
servait personne : elle imposait un catalogue d'applications, un sélecteur, des
profils de lancement et une navigation à six pages, pour un besoin qui tient
en une phrase, ouvrir plusieurs comptes du même jeu.

L'application est donc recentrée. La découverte ne cherche qu'un paquet, celui
du jeu, et rend une instance par profil Android où il est installé. Le paquet
reste un réglage, pour survivre à un changement côté éditeur, mais rien dans
l'interface ne propose de choisir une autre application.

Ce que la décision supprime : profils de lancement, catalogue d'applications,
fournisseur de noms d'applications, favoris, vues Favoris et Système, barre de
navigation, presets de taille et leurs raccourcis.

Ce qu'elle garde intact : tout le noyau technique, qui n'a jamais rien su du
jeu. ADB, l'appairage, les profils Android, les sessions scrcpy et la gestion
des fenêtres sont inchangés.

Limite non négociable, indépendante de cette décision : aucune automatisation
de jeu. Une entrée utilisateur correspond à une action, sur un compte, et à
une seule.

---

## D10 - Un fichier unique, pas d'installateur

**2026-08-29 - Acceptée, remplace la décision d'empaqueter avec Velopack**

L'usage visé est personnel : un fichier qu'on lance. Mesuré sur cette base de
code, la publication autonome en fichier unique donne un `DtHub.exe` de 60 Mo,
runtime .NET compris, qui démarre sans installation ni droits administrateur.

Velopack et l'installateur sont abandonnés. Mettre à jour revient à remplacer
le fichier.

Deux conséquences assumées :

- le premier lancement nécessite une connexion internet, le temps de
  télécharger ADB et scrcpy. La licence du SDK Android interdit d'embarquer
  ADB, donc ce téléchargement ne peut pas disparaître ;
- Windows affiche un avertissement SmartScreen au premier lancement, le
  fichier n'étant pas signé. Un certificat Authenticode le supprimerait, pour
  un coût annuel qui ne se justifie que si le programme est distribué
  largement.

---

## D11 - Deux fenêtres, et un configurateur qui se cache

**2026-08-29 - Acceptée**

L'application n'a pas d'écran d'accueil permanent. Une fenêtre de mise en
route apparaît une seule fois, à la première utilisation, pour demander
quelles instances ouvrir. Ensuite il ne reste qu'un configurateur flottant,
masqué et rappelé par un raccourci affiché dans son propre bandeau.

Les fenêtres de jeu se superposent exactement, ancrées sur une des neuf
positions d'une grille. Le configurateur se pose à l'opposé de ce bloc, pour
ne pas le recouvrir.

Fermer le configurateur ne quitte pas l'application : le jeu continue. Le
mode d'arrêt de WPF est donc explicite, et un bouton Quitter existe dans le
configurateur.

---

## D12 - Android seulement, iOS est hors d'atteinte

**2026-08-29 - Acceptée**

La question a été posée : peut-on ajouter un iPhone ? Non, et ce n'est pas un
manque d'effort.

Le fonctionnement de DT Hub repose sur trois briques : créer un écran virtuel
supplémentaire sur l'appareil, y lancer une application, et lui transmettre
clavier et souris. Android les expose au compte `shell` via ADB, ce dont
scrcpy se sert.

iOS n'en expose aucune. Il n'y a pas d'écran secondaire créable, l'injection
d'entrées demande un outil de test signé à réinstaller régulièrement, et
surtout une même application ne peut pas être installée deux fois sur un
iPhone. Or c'est précisément ce qui donne son intérêt à l'outil : plusieurs
comptes sur un même téléphone.

Même en réussissant le mirroring d'écran, qui est partiellement faisable, il
n'y aurait qu'un compte par iPhone. L'onglet de choix de plateforme a donc été
retiré ; une phrase l'explique dans la fenêtre d'ajout.

---

## D13 - Ne pas construire une liste d'appareils à partir des seules annonces réseau

**2026-08-29 - Acceptée, tirée d'une observation sur matériel**

La fenêtre d'ajout listait les téléphones à partir des annonces mDNS. Elle
restait désespérément vide alors qu'un téléphone était connecté.

Vérification faite avec ADB : **un téléphone cesse d'annoncer
`_adb-tls-connect._tcp` dès qu'une connexion est établie**. Une liste bâtie
sur les seules annonces se vide donc exactement quand tout fonctionne, ce qui
est le pire moment pour paraître vide.

La liste est désormais construite à partir des appareils connus d'ADB,
connectés ou non, complétée par les annonces qui ne correspondent à aucun
d'eux. Le bouton de connexion agit selon l'origine de la ligne : connexion
directe pour une annonce, reconnexion complète pour un appareil mémorisé.

## D14 - Les fenêtres de mirroring vivent et meurent avec l'application

Une fin anormale de DT Hub, un plantage ou un arrêt par le gestionnaire des
tâches laissaient les processus scrcpy en vie. Au lancement suivant, ces
fenêtres n'étaient pas reconnues et de nouvelles venaient s'y ajouter : après
quelques incidents, l'écran portait plusieurs jeux de fenêtres identiques. Le
cas a été observé avec huit fenêtres pour deux comptes.

Deux garde-fous, complémentaires.

Chaque processus lancé est rattaché à un objet de travail Windows portant
l'option de terminaison à la fermeture. Quand le dernier descripteur se ferme,
ce qui arrive même si le processus est tué, Windows arrête les enfants. Aucune
élévation n'est nécessaire, et rien n'est demandé à l'utilisateur.

Au démarrage, les processus issus de notre propre copie de scrcpy sont arrêtés
avant tout lancement. Ce second filet couvre ce que le premier ne peut pas :
les orphelins laissés par une version antérieure, et le cas où le rattachement
échoue. La comparaison porte sur le chemin complet de l'exécutable : une copie
de scrcpy installée par l'utilisateur n'est jamais touchée.

Vérifié : huit orphelins ramassés au démarrage, et zéro survivant après un
arrêt brutal de l'application.

## D15 - L'afficheur naît à la hauteur du plus grand écran (corrigée par D16)

Le jeu laissait une bande noire dès qu'une fenêtre dépassait 1416 pixels de
haut. Ce chiffre a été pris pendant des semaines pour une limite du jeu, et
tout a été bâti autour : plafonner la fenêtre, verrouiller son rapport, mettre
l'image à l'échelle. Aucun de ces contournements n'était satisfaisant, et
chacun retirait quelque chose à l'utilisateur.

La mesure a montré que ce n'en était pas une. Sur un afficheur né en 2760x2000,
le jeu remplit les 2000 pixels. Né en 2820x2160, il remplit 2076 en plein
écran. La règle réelle est ailleurs : **le jeu ne dessine jamais au-delà de la
hauteur qu'avait son afficheur quand son activité a démarré.** Descendre
ensuite ne lui pose aucun problème, remonter non plus tant qu'on reste sous
cette hauteur. Nous lui donnions nous-mêmes 1416, et il s'y tenait.

Trois mesures ont écarté les explications concurrentes. Rétrécir puis
réagrandir remplit toujours : ce n'est pas le redimensionnement qui abîme.
Toucher l'écran après une naissance à 1416 fait réapparaître la bande, alors
que la même manipulation après une naissance à 2160 ne la fait pas : c'est
bien la hauteur de naissance qui compte, et une interaction suffit à révéler
le plafond. Trois secondes suffisent entre le démarrage de l'activité et le
premier redimensionnement.

L'afficheur naît donc à la hauteur du plus haut des écrans, et la fenêtre est
garée hors écran le temps de sa naissance, pour ne pas paraître à cette taille
avant d'être ramenée à la sienne. La largeur reste libre, elle l'a toujours
été.

Vérifié sur un Xiaomi 13T, sans aucune bande et sans rechargement : 978x644,
1178x744, 1578x944, 2378x1144, 2820x1844 et 3818x2032.

La densité de l'afficheur, restée à 240 pour toutes ces mesures, n'entre pas
en jeu. L'hypothèse d'un plafond exprimé en points d'interface, 1416 pixels à
240 ppp valant exactement 944 dp, était séduisante et fausse.

## D16 - Le jeu fige la hauteur de sa mise en page à son initialisation

D15 concluait que le jeu ne dessine jamais au-delà de la hauteur de naissance
de son afficheur, et faisait naître celui-ci à la hauteur du plus grand écran.
La mesure était juste, la conclusion trop étroite, et le remède a rendu les
choses pires : né en 2160 puis ramené à 1192, le jeu dessinait toujours sa
mise en page de 2160 et l'image se retrouvait **rognée**, on perdait le bas et
la droite.

La règle exacte est plus simple. **Le jeu fige la hauteur de sa mise en page
quand il s'initialise, sur la hauteur qu'a l'afficheur à cet instant. La
largeur, elle, se recalcule à tout moment.** Trois mesures sur un Xiaomi 13T,
jeu arrêté avant chaque essai pour qu'il s'initialise vraiment :

| Afficheur à la naissance | Fenêtre ensuite | Résultat |
|---|---|---|
| 2280x1192 | inchangée | mise en page complète, pied de page compris |
| 2280x1192 | 1378x844 | mise en page refaite en largeur, rognée en bas |
| 1378x844 | 2280x1192 | mise en page refaite en largeur, bande noire en bas |

Ce que D15 prenait pour un plafond de 1416 pixels n'était que la hauteur que
nous donnions nous-mêmes à l'afficheur.

Deux conséquences.

L'afficheur naît à la taille **exacte de la zone client** de la fenêtre, cadre
déduit. Le cadre est mesuré par `AdjustWindowRectExForDpi` avant qu'aucune
fenêtre n'existe : compter le rectangle extérieur rendrait l'afficheur trop
haut d'une barre de titre, et l'image serait rognée d'autant. Redimensionner
la fenêtre après coup pour corriger ne rattrape rien : mesuré, le jeu s'était
déjà initialisé.

Aucun rattrapage n'est possible sans recharger le jeu. Une variation de deux
pixels, essayée et mesurée, ne provoque aucune remise en page : la fenêtre
Android du jeu suit pourtant parfaitement l'afficheur, `dumpsys window` le
montre, et c'est bien la mise en page interne du jeu qui ne bouge plus.

Reste donc une limite assumée : **changer la hauteur d'une fenêtre en cours de
partie dégrade l'image**, en bande si on l'agrandit, en rognage si on la
réduit. La largeur reste libre, d'où le nom du mode. Seul le mode à définition
fixe, où l'image est mise à l'échelle, accepte toute hauteur sans rien perdre.

## D17 - Un seul mode d'affichage : l'image mise à l'échelle de la fenêtre

D16 établit que le jeu fige la hauteur de sa mise en page à son initialisation.
Le mode « largeur libre », qui faisait épouser la fenêtre par l'afficheur, ne
pouvait donc pas tenir sa promesse : élargir marchait, mais changer la hauteur
rognait l'image ou laissait une bande, et il n'existe aucun moyen de le
rattraper sans recharger le jeu, ce qui déconnecterait le compte en pleine
partie.

Le réglage est retiré, et avec lui toute la branche flexible : plus de
`--flex-display`, plus de plafond de hauteur, plus de fenêtre garée hors écran
le temps de l'ouverture.

L'afficheur virtuel prend désormais la définition entière de l'écran retenu, et
l'image est mise à l'échelle de la fenêtre. Toute taille est alors acceptée,
l'image reste complète et juste, et le plein écran est net. La fenêtre garde le
rapport de l'écran : tirer un bord ajuste l'autre, ce qui est le prix, et le
seul.

La taille transmise à scrcpy est celle de la zone client, cadre déduit :
scrcpy dimensionne sa fenêtre par l'intérieur.

Vérifié sur un Xiaomi 13T, image complète et sans bande à 978x550, 1378x775,
1578x888, 2378x1338 et 3818x2130.

Le fichier de réglages passe en version 5 : `freeWidthResize` disparaît, sans
que rien ne soit à décider pour l'utilisateur.

## D18 - La définition de l'afficheur suit la taille de la fenêtre, par paliers

L'image étant mise à l'échelle de la fenêtre (D17), un afficheur toujours pris
à la définition de l'écran rendait l'interface du jeu minuscule dans une petite
fenêtre : sur un écran 4K, une fenêtre de 550 pixels de haut réduisait l'image
d'un facteur quatre. À l'inverse, un afficheur toujours petit l'aurait rendue
énorme et floue en plein écran.

La définition suit donc la fenêtre, mais par paliers de 180 pixels de haut,
`DisplayLadder` retenant le premier palier au-dessus d'elle. Deux raisons de ne
pas coller au pixel près : la définition est figée pour toute la session, et
une échelle qui changerait à chaque relance serait déroutante. Le palier étant
toujours au-dessus, l'image est réduite et jamais agrandie, donc nette.

Mesuré sur un écran 3840x2160 : une fenêtre de 700 de haut ouvre un afficheur
1280x720 et l'interface reste parfaitement lisible ; une fenêtre plein écran
ouvre un afficheur 3840x2160 et montre le maximum de terrain.

La définition ne change qu'à l'ouverture d'une session. Redimensionner
longuement une fenêtre puis relancer l'instance la fait passer au palier
correspondant.

## D19 - Le configurateur ne replace plus les fenêtres en relisant ses réglages

Défaut ancien, trouvé en instrumentant le placement. `OnGameAnchorChanged` et
`OnPreferredMonitorChanged` déclenchaient un replacement sans passer par le
garde-fou de chargement, contrairement à l'enregistrement. Relire les réglages
au démarrage replaçait donc toutes les fenêtres sur l'ancrage et effaçait leur
géométrie mémorisée, avant même que l'utilisateur ait touché à quoi que ce
soit.

C'est ce qui faisait revenir les fenêtres empilées au même endroit à chaque
lancement, quoi qu'on ait fait de leur position la veille.

## D20 - Une définition de repli quand l'encodeur de l'appareil plafonne

L'afficheur virtuel est créé à la définition et à la densité que nous
demandons. Un appareil en 1220x2712 peut parfaitement porter un afficheur
3840x2160 en paysage. Son **format**, lui, suit l'écran du téléphone depuis
D197.

Une seule dépendance au matériel subsiste : **l'encodeur vidéo annonce une
définition maximale**, et elle varie beaucoup. Relevée dans
`/vendor/etc/media_codecs_c2.xml` du Xiaomi 13T, elle vaut 160x128 à 7680x4320
pour l'encodeur AVC matériel. Beaucoup d'appareils d'entrée de gamme ou plus
anciens s'arrêtent à 1920x1088, et une tablette modeste refuserait alors la
définition demandée sur un grand écran.

Plutôt que de renoncer, une session refusée est retentée une fois en 1080 de
haut, puis en 720, au format de l'afficheur et dans 1920 de large : 1920x1080
en 16:9, 1920x864 pour un téléphone en 20:9, définitions qu'aucun appareil
capable de faire tourner scrcpy ne refuse. Le
journal en garde trace. L'affichage y perd en finesse sur un grand écran, rien
d'autre.

## D21 - L'ordre des instances est global, les appareils ne se trient plus

Les instances étaient groupées par appareil et ne franchissaient jamais cette
frontière. Elles se trient désormais librement entre elles, et le nom du
téléphone n'apparaît qu'aux endroits où il change : deux instances qui se
suivent n'en portent qu'un, un téléphone coupé en deux morceaux en reçoit un
par morceau. Ce qui vaut pour l'appareil lui-même, comme rompre l'association,
ne paraît que sur son premier morceau.

`DeviceOrder` disparaît des réglages : le rang de chaque instance porte tout
l'ordre, et une liste d'identifiants d'appareils ne saurait pas exprimer un
ordre entrelacé. Deux sources dont l'une ne peut pas représenter l'autre, c'est
la garantie d'une dérive.

Les déplacements se disent par clés et non plus par décalage. La liste affichée
ne montre que les appareils joignables alors que les réglages portent toutes
les instances : un décalage compté sur les positions visibles désignait la
mauvaise destination dès qu'une instance cachée s'intercalait.

Conséquence assumée : le parcours au clavier suit ce nouvel ordre, entrelacé
compris.

## D22 - Ce qui rouvre est un état explicite, pas l'état du moment où l'on quitte

L'ensemble des instances à rouvrir était recalculé à la sortie, à partir des
sessions vivantes à cet instant. Fermer une fenêtre à la main la retirait donc
de l'ensemble, ce qui est l'inverse de ce qu'on attend d'un geste banal.

Deux écritures, et deux seulement : lancer une instance l'y met, le bouton
« Fermer » l'en retire. Quitter l'application, fermer une fenêtre de jeu ou
perdre le téléphone n'y touchent pas.

Il y en avait une troisième, la case de la fenêtre de mise en route, disparue
avec elle le 2 septembre : voir [D68](#d68---le-premier-lancement-va-droit-aux-appareils).

## D23 - Relancer redémarre le jeu, pas la fenêtre

La relance fermait la session scrcpy et la rouvrait : la fenêtre disparaissait
et revenait. Elle se contente maintenant d'arrêter le jeu côté Android et de le
redémarrer sur le même afficheur, la session et sa fenêtre étant conservées. Un
repli ferme et rouvre tout si le redémarrage court échoue.

Un cas reste indétectable et figure dans l'infobulle du bouton : si le
démarrage réussit mais que le jeu se ferme juste après, la fenêtre reste
ouverte sur un afficheur vide.

L'afficheur étant conservé, changer de palier de définition passe désormais par
« Fermer » puis « Lancer », et non plus par « Relancer ». Cela corrige la
dernière phrase de D18.

## D24 - Redimensionner garde la position relative dans l'écran

Les raccourcis de taille et le curseur gardaient le coin haut-gauche puis
reprenaient la fenêtre dans l'écran : elle était poussée dès qu'elle
grandissait près d'un bord. La part d'espace libre à gauche et au-dessus reste
maintenant constante, si bien qu'une fenêtre collée à un bord y reste, une
fenêtre au milieu grandit autour de son centre, et une fenêtre dans un coin
grandit depuis ce coin.

Le plein écran retient d'où vient chaque fenêtre et le lui rend en sortant, au
lieu de les empiler sur l'ancrage, et il couvre l'écran qui porte la fenêtre.

## D25 - Un réglage de qualité, et le vrai coût qui n'était pas l'image

Trois valeurs, moyenne par défaut et identique au comportement d'avant. Basse
allège tout : trente images par seconde, débit réduit, définition d'afficheur
bornée à 720, et sondages espacés.

Le poste le plus lourd n'était pas l'image mais la redécouverte des instances,
qui demandait deux commandes par profil et par appareil toutes les trois
secondes, dès que le configurateur était visible. Elle ne se refait plus que si
l'ensemble des appareils a changé, ou après un long moment ; lister les
appareils, bon marché, garde son rythme.

Les images par seconde et le débit ne viennent plus que de la qualité : deux
sources pour un même réglage auraient fini par diverger.

## D26 - Le réglage d'écran disparaît, l'afficheur suit la fenêtre

Chaque fenêtre retrouve la place où elle a été laissée, second écran compris :
désigner un écran de référence ne servait plus.

Un piège allait avec : la définition de l'afficheur se calculait sur cet écran
unique, si bien qu'une fenêtre mémorisée sur un second écran de forme
différente naissait mal formée. Elle se calcule désormais sur l'écran où la
fenêtre va réellement s'ouvrir, instance par instance.

L'ancrage reste, pour une fenêtre sans géométrie mémorisée et pour la grille
3x3 qui regroupe volontairement toutes les fenêtres.

## D27 - Une fenêtre peut sortir des placements automatiques

Demande initiale : un petit bouton sur la barre de titre de la fenêtre de jeu.
Impossible tel quel, cette barre appartenant à scrcpy. Deux replis ont été
proposés, une pastille flottante posée par-dessus et une marque dans le titre ;
l'utilisateur a retenu le plus simple, une case sur la ligne de l'instance,
cochée par défaut.

Décochée, la fenêtre est ignorée par le parcours au clavier, le replacement, le
côte à côte et les changements de taille. Elle s'ouvre, se ferme et se souvient
de sa place comme les autres : c'est un retrait des placements, pas une mise à
l'écart.

### Reprise : le verrou ne disait rien du cadre à onglets, et ne protégeait rien

Les deux bascules d'une ligne sont indépendantes : un compte peut être
verrouillé et logé. Le cadenas promet alors que la fenêtre « ne bougera plus
lors d'un empilement, d'une mise côte à côte ou d'un changement de taille », et
le cadre la redimensionnait sans le consulter. Le verrou n'y était pas
seulement redondant, il était trompeur.

Un compte logé n'a pas de géométrie à lui : c'est le cadre qui commande, et le
redimensionner redimensionne tout ce qu'il loge. Trois lectures étaient
possibles, et la question a été posée. Retenue : **un seul compte logé
verrouillé fige le cadre entier**. Un verrou est une protection, et un voisin ne
lève pas la protection d'un autre. Le prix est assumé et dit dans l'infobulle :
un seul cadenas immobilise le cadre de tous ceux qui s'y trouvent.

Les deux autres lectures sont écartées pour la même raison. Faire du cadenas
une décoration tant que le compte est logé rendrait la protection illusoire au
moment précis où l'on croit l'avoir posée ; le faire sortir du cadre ferait
deux choses d'un seul geste.

La règle est ensembliste, donc elle vit dans le noyau et s'éprouve sans écran.
Deux comptages qui la suivaient de travers sont corrigés du même coup : le pied
du configurateur cachait ses deux touches dès que tout était logé, alors qu'il y
avait bien deux fenêtres à ranger ; et le rapport d'incident, qui déduisait les
logés des rangeables, comptait les verrouillés parmi les onglets.


## D28 - Un rangement côte à côte

Le replacement empile toutes les fenêtres au même endroit, ce qui sert à en
consulter une à la fois. Le rangement côte à côte partage l'écran en deux
moitiés, la fenêtre active à droite, ce qui sert à en suivre deux.

Au-delà de deux, les suivantes se rangent derrière celle de gauche : l'écran ne
se partage plus utilement, et un empilement reste préférable à des fenêtres
devenues trop étroites.

La hauteur suit le rapport de l'afficheur. La remplir davantage laisserait une
bande, l'image étant mise à l'échelle.

## D29 - Un suivi de quêtes adossé à papycha.fr

Jouer plusieurs comptes suppose de suivre plusieurs quêtes, et le guide de
référence est papycha.fr. Une fenêtre de plus, toujours au-dessus, ouverte par
Ctrl+Q, affiche leur page telle quelle dans un navigateur embarqué.

C'est un ajout d'affichage. Rien n'automatise le jeu : la limite du projet
n'est pas approchée.

Leur page n'est pas découpée, elle est cadrée : la vue est fixée sur l'article
et ne peut pas remonter au-dessus, mais rien n'est retiré, ni bandeau ni
signature. La source est citée en clair, avec un bouton qui ouvre la page dans
le vrai navigateur. Leur logo seulement s'ils l'accordent.

Le catalogue est bâti en huit requêtes sur leur API REST, mises en cache sept
jours. Les champs sont demandés nommément, sans le corps des articles : 650 Ko
au lieu de 13 Mo.

Le succès dont une quête fait partie n'est pourtant lisible que dans ce corps.
Le lire à chaque indexation, sur chaque poste, coûterait ces 13 Mo par semaine
pour une information qui ne bouge qu'aux mises à jour du jeu. Il est donc relevé
une fois, par `build/extract-successes.py`, et livré avec l'application dans
`assets/quest-successes.json` : 37 Ko. Les intertitres des pages de rubrique
restent lus à chaque indexation et rattrapent les quêtes ajoutées depuis.

Mesuré : les intertitres seuls rattachent 380 quêtes, la carte 505, et le
catalogue en rattache 498 sur 782. Les autres n'ont pas de succès, ce que
confirme la liste officielle du site, qui n'en annonce que 475 au total.

La fenêtre n'emploie pas AllowsTransparency. Un WebView2 est une surface native
et ne se dessine pas dans une fenêtre transparente.

## D30 - La compatibilité est vérifiée, non supposée

L'application était bâtie et éprouvée sur un seul appareil. Rien n'y était
faux, mais plusieurs exigences n'étaient écrites nulle part dans le code : le
code les supposait, et l'utilisateur d'un autre appareil découvrait l'écart
sous la forme d'une attente de trente secondes suivie d'un message deviné.

Trois principes en sont sortis.

**Ce qu'on sait déjà, on ne le redécouvre pas par l'échec.** Le niveau d'API
était lu à la découverte et comparé nulle part. Un appareil trop ancien va
maintenant au refus immédiat, en disant sa version.

**Un repli sait ce qu'il répare.** Le repli de définition se déclenchait sur
n'importe quel échec et ne connaissait qu'une marche. Les refus sont rangés en
catégories et seuls ceux qu'une définition plus modeste peut réparer sont
retentés, en descendant les paliers.

**Un repli silencieux ment par omission.** Quand la liste des profils Android
n'est pas lisible, l'appareil rendait une instance et ressemblait trait pour
trait à un appareil qui n'en a qu'une. Le repli est dit.

Ce qui reste supposé est dit ici plutôt que caché : que « am start --user N
--display D » soit autorisé sur un profil secondaire n'est vérifié que sur le
Xiaomi 13T, et les chemins de menu des fiches de marques ne sont vérifiés que
pour Xiaomi.

## D31 - Windows x64 seulement, et pourquoi

La publication vise win-x64. Windows sur ARM n'est pas visé, non par choix mais
parce que scrcpy n'y est pas distribué : porter DT Hub sans lui ne donnerait
rien à ouvrir.

Le socle est Windows 10 version 1809, imposé par WebView2 et par .NET 10, et
déclaré dans le manifeste de l'application. Ce manifeste déclare aussi la
conscience de la mise à l'échelle écran par écran : sans elle, Windows livre
les coordonnées virtualisées du moniteur principal, et les fenêtres déplacées
vers un écran d'un autre facteur sont redimensionnées d'office.

## D32 - Ce que la fenêtre de quêtes emprunte au site, et ce qu'elle en refait

Le site range et nomme pour un lecteur qui arrive par un moteur de recherche.
L'application affiche à quelqu'un qui joue. Les deux ne demandent pas la même
chose, et trois écarts ont été assumés.

**Les noms.** Une rubrique perd son préfixe « Quêtes » quand un article le suit,
parce que ce qui reste est alors un lieu. Sans article, le mot fait partie du
nom : « Quêtes principales » ne désigne pas un endroit.

**L'ordre.** Le tableau du site classe ses pages ; il ne suit pas la progression
du jeu. L'ordre affiché est écrit à la main, d'Albuera à Frigost, et ce qui ne
relève pas de la progression passe sous un intertitre. Une zone que la table
ignore se range en fin de progression, jamais au milieu.

**Les voisines d'une quête.** Le site publie en pied d'article une chaîne de
prérequis qui saute d'un succès à l'autre et se ramifie. Ce n'est pas ce qu'on
parcourt : la précédente est celle qu'on voit au-dessus dans la liste du succès,
la suivante celle d'en dessous.

**Le départ.** C'est une étape, la première, et non une manière de décrire le
premier paragraphe du guide. Les deux avaient été confondus, en supposant que ce
paragraphe disait où commencer ; relevé sur seize guides, treize ouvrent sur un
préambule qui n'a rien à voir, « Cette quête est répétable », « La quête se lance
à la suite de la précédente », « Divers : ». Le bandeau annonçait donc une
adresse au-dessus d'un texte parlant d'autre chose. Le départ a désormais son
rang, ancré en haut du guide, et chaque autre étape est résumée par son propre
paragraphe.

Ce résumé se compose, pour le départ, des métadonnées de la quête, renseignées
sur près de neuf quêtes sur dix, plutôt que de la prose du site. Les autres
passent par des règles sur le texte ; quand aucune ne s'applique, la première
phrase raccourcie. Jamais de vide : une étape sans résumé laisserait croire
qu'il n'y a rien à faire.

**Les voisines, fin de série.** La suite d'un succès ne pend pas toujours à sa
dernière quête : sur les cent quinze succès, la première quête de douze d'entre
eux a pour prérequis une quête du milieu du succès précédent. « Médiation
expéditive » se prolonge depuis sa cinquième quête sur six, si bien que la
sixième n'avait aucune suite. On cherche donc dans tout le succès courant, ce qui
en pourvoit sept ; deux en ouvrent plusieurs et restent muets.

**Les voisines, suite.** La liste d'un succès s'arrête à ses bornes, et le site
ne s'y arrête pas : à Albuera, « Bien débuter » mène à « Une arrivée
mouvementée », qui mène à « Le début des problèmes », laquelle ouvre un succès.
Quand la liste ne dit rien, le graphe des prérequis prend le relais - cent
soixante-huit suivantes et cent quatre-vingt-dix-sept précédentes gagnées. Une
seule candidate, sinon rien : treize suites se ramifient, et en désigner une
mentirait. Le bouton nomme la série d'arrivée dès qu'on en change de succès ou
de zone, faute de quoi on croirait poursuivre la même.

**Les icônes.** Elles disent la nature d'une ligne, non ce que le clic fera :
deux branches se déplient de la même façon sans désigner la même chose. Une
épingle pour un endroit du monde, un marque-page pour une famille de quêtes -
alignements, saisons, répétables, et « Quêtes principales », qui ouvre la
progression sans être un lieu. Cinq teintes, pas une de plus : au-delà, une
liste de soixante lignes se lit comme un vitrail. Elles ne réemploient pas les
couleurs d'état, qui annoncent autre chose.

Deux dessins ont été refaits après mesure à l'écran, la taille utile étant de
quinze pixels : un parchemin à deux rouleaux s'y refermait en tache, et une clé
se lisait comme une loupe à quelques centimètres du champ de recherche.

Le bouton « Ouvrir dans le navigateur » suit la même règle : il ouvre ce que la
fenêtre montre. La page qui énumère les zones quand on les parcourt, celle d'une
rubrique quand on y est entré, la quête sinon. Le tableau de « Quêtes » ne nomme
ses rubriques ni comme les catégories du site ni comme nous : « Quêtes de
Frigost » d'un côté, « Île de Frigost » de l'autre. Le rapprochement se fait
donc sur le nom d'abord, treize rubriques sur vingt-cinq, puis sur le contenu,
qui ne ment pas, ce qui en donne vingt-deux. Les trois qui restent n'ont pas de
page à elles, et l'on retombe alors sur celle qui les énumère toutes.

Enfin, un lien cliqué dans un guide. Le catalogue tranche : s'il connaît
l'adresse, la fenêtre la suit sur place et se remet à jour, exactement comme si
l'on avait pressé « précédente » ; les cinq cent onze liens de quête de la
colonne des prérequis passent par là. Sinon elle ouvre une fenêtre à part,
parce qu'elle tient un état - titre, succès, étapes, voisines - qu'une
navigation qu'elle n'a pas demandée rendrait faux sans qu'elle le sache.

## D33 - Cadrer une page du site sans la casser

Le site est fait pour un grand écran et pour quelqu'un qui le parcourt. Nos
fenêtres sont étroites et affichent une seule page à la fois. Le pont enlève
donc le décor, et quatre règles gouvernent ce retrait.

**Le masquage passe par une feuille, pas par des styles en ligne.** Le greffon
du site rappelle certains éléments au premier défilement avec un fondu, et un
fondu réaffecte `style.display`, ce qui perd le `!important` d'un style en
ligne. Les éléments reçoivent un attribut, et une règle de notre feuille les
masque : une déclaration `!important` de feuille l'emporte sur un style en ligne
ordinaire, l'inverse n'est pas vrai.

**Le point d'ancrage est le contenu, pas une liste de choses à retirer.** On
part du contenu de la page et l'on masque ses frères en remontant : la règle ne
nomme rien et survit aux changements du thème. Le contenu, c'est
`.entry-content` quand la page est un article, sinon le repère de contenu du
thème. Sans ce recours, la carte, qui n'est pas un article, gardait l'en-tête et
la bannière du site, soit le quart haut de la fenêtre.

**Ce qui flotte n'est retiré que si l'on sait où est le contenu.** Sans ancrage,
masquer tout ce qui est fixe ôterait à la carte ses propres commandes.

**Ce qui arrive après coup est rattrapé.** Un observateur de mutations réapplique
le cadrage : un nombre fini de passes ne suffit pas quand le site pose des blocs
quand il veut.

Deux emplois en découlent. La fenêtre de quêtes retire ce qu'elle refait
elle-même : le titre, repris dans son bandeau ; le succès, l'étape et la phrase
de départ, que ce bandeau donne en plus court ; et les quêtes précédentes, que
son pied donne en boutons. Il ne reste alors du bandeau d'intro que la
récurrence, et seulement sur les quêtes qui en ont une ; quand il ne reste rien,
c'est le bandeau entier qui part, sans quoi sa seule bordure ouvrirait le guide
sur une bande vide. La fenêtre des pages liées, elle, ne prend que le cadrage,
sans le suivi d'étapes qui n'aurait aucun sens sur une carte, et garde le titre,
qui y est le seul repère.

## D34 - Retenir la place des fenêtres, sur plusieurs écrans

Deux écrans de densités différentes suffisent à rendre fausse toute mesure
naïve. Trois choix en découlent, chacun tranché par la mesure.

**Les coordonnées sont celles du bureau, prises à GetWindowRect.** Le rectangle
« normal » de WINDOWPLACEMENT, qui semblait fait pour cela, est exprimé dans la
densité de l'écran principal : une fenêtre de 780 x 1140 posée sur un second
écran à cent cinquante pour cent revenait à 570 x 761. Les coordonnées WPF ont
le même défaut, aggravé : elles dépendent de l'écran qui porte la fenêtre.

**La place est appliquée deux fois.** Le premier appel déplace la fenêtre, ce
qui la fait changer d'écran donc de densité ; la taille vient d'être posée dans
la densité de départ, et WPF la reproportionne en encaissant le changement.
Mesuré : 800 x 620 revenaient à 533 x 413. Le second appel, différé d'un tour de
boucle de messages, rend la bonne taille. La position, elle, était juste dès le
premier.

**Une place hors de tout écran n'est pas rendue.** Un écran débranché laisserait
la fenêtre ouverte, présente dans la barre des tâches, et invisible. Il faut
qu'un écran en laisse voir au moins cent vingt pixels dans les deux dimensions,
de quoi saisir la barre de titre.

Les outils de développement du dépôt ont dû être recalibrés pour le vérifier :
ils se déclaraient conscients de la densité du système quand l'application l'est
par écran, et mesuraient donc des coordonnées mises à l'échelle. Ils ont montré
un déplacement là où l'application était juste, ce qui a coûté un aller-retour.

## D35 - Ce que le bandeau d'étape promet, et comment il le tient

Le bandeau dit trois choses : à quelle étape on est, ce qu'elle demande, et où
l'on va ensuite. Chacune s'est révélée fausse dans un cas courant, et chacune
a demandé une règle plutôt qu'un correctif.

**Ce qui compte pour une étape.** Le gras seul ne suffit pas. Relevé sur
cinquante-cinq guides, cinq cent trente-deux paragraphes en gras ne donnent que
trois cent cinquante-sept consignes : le reste décrit les sorts d'un boss,
commente un choix de dialogue sans effet, ou titre une liste. Ceux-là se
retrouvaient résumés par leur première phrase, faute d'avoir quoi que ce soit à
résumer.

La marque retenue est grammaticale et non lexicale : l'impératif de la deuxième
personne du pluriel, terminaison en « -ez » hors pronom sujet, plus six
irréguliers. Une liste de verbes avait été essayée d'abord ; elle jetait « Faites
votre lit. », « Consultez la lettre de Mériana. », « Protégez Juzie et
Mériana ! », et il s'en serait trouvé d'autres à chaque guide. Deux pièges au
passage : le découpage en mots doit être unicode, sans quoi « Protégez » se casse
en deux à l'accent, et le seuil de longueur doit laisser passer « Tuez ».

**Le rang.** Le départ porte le rang zéro et son ancrage est le haut du guide ;
le premier paragraphe se trouvant à une cinquantaine de pixels en dessous, il
passait la marque de lecture avant qu'on ait rien fait défiler. Le départ vaut
donc tant que la page n'a pas bougé, et la marque ne gouverne que les
paragraphes.

**Le rang choisi.** Une étape désignée au bouton est retenue jusqu'au prochain
défilement de la main. Sans cela, le défilement qu'on demande traverse les
étapes intermédiaires et les rapporte une à une ; et sur un guide trop court
pour défiler, l'étape visée n'atteint jamais la marque et le bandeau revenait
aussitôt en arrière, le clic passant pour n'avoir rien fait.

**Le résumé.** Le nom capturé est borné par la classe fermée des mots-outils -
conjonctions, prépositions, déterminants, pronoms - et non par une liste tirée
des cas rencontrés, qui s'allongerait à chaque guide. Les particules qui
appartiennent aux noms en sont exclues : « Gardien du Donjon de Belladone » doit
survivre là où « Grand jarl Ordyn et en vous mettant en route » doit être coupé.
Un plafond de six mots ferme la porte au reste.

Les amorces qui annoncent un personnage sont relevées, pas devinées, et ce
qu'on refuse compte autant que ce qu'on accepte : « vous emmène à Astrub » et
« vous êtes à Albuera » introduisent des lieux, et accepter « à » suivi d'une
majuscule ferait parler à une ville.

Une majuscule ne borne rien sans précaution : en .NET, l'indifférence à la casse
s'applique aussi aux catégories Unicode, et « \p{Lu} » accepte alors les
minuscules. Elle est donc rendue sensible à la casse explicitement.

**L'attente.** Une fenêtre native se dessine au-dessus de tout élément WPF du
même châssis : un voile posé sur la vue resterait invisible. La vue est donc
retirée le temps du chargement et l'indicateur prend sa place, comme le fait
déjà la liste déroulante. C'est aussi ce qu'on veut : le guide périmé resté à
l'écran est précisément ce qui trompait.

Toutes les navigations ne sont pas les nôtres, et il faut les distinguer par
leur identifiant. Un lien de quête cliqué dans le guide est refusé, puis relancé
par nos soins : la navigation refusée signale sa fin, et elle le fait après que
la nôtre a commencé. L'attente s'éteignait alors aussitôt, sur le chemin même où
elle servait le plus.

La ligne d'étape, enfin, tient sa place pendant le chargement. Elle disparaissait
faute d'étapes connues, et le bandeau perdait une ligne pour la reprendre une
seconde plus tard. Ce qu'elle montre en attendant est le départ, qui vient des
métadonnées et n'attend pas la page.

## D36 - Les donjons, et pourquoi ils ne se lisent pas comme les quêtes

Le site publie ses donjons dans un format bien plus régulier que ses quêtes, et
ce format commande la façon de les montrer.

**Tout tient en une requête.** Le niveau, la position et le personnage sont dans
les métadonnées ; la clef et la pierre d'âme ne vivent que dans le corps de
l'article. Demander le contenu rendu avec le reste coûte quatre mégaoctets une
fois par indexation, contre quatre-vingt-trois requêtes autrement.

**On lit les classes, jamais les libellés.** « Clef : » est un texte à l'usage
des lecteurs d'écran et peut être réécrit ; « pcd-info__row--key » est du code.
La même règle vaut déjà pour les quêtes.

**Ce qu'on ne prend pas.** Les vignettes de boss et de clefs viennent des
serveurs d'Ankama. Elles s'affichent dans la page, qui est celle du site, mais
rien n'en est extrait : notre liste reste du texte.

**Le classement par palier.** Quatre-vingt-trois lignes ne se parcourent pas
d'un œil, et l'on n'y cherche pas un nom mais ce qui est à sa portée. Les
paliers de cinquante niveaux coupent la liste comme les succès coupent celle des
quêtes. Les trois donjons dont le site ne donne pas le niveau ferment la marche
sous leur propre intertitre : les ranger au niveau zéro les mettrait en tête, ce
qui serait faux.

**Les sections plutôt qu'un résumé.** Une page de donjon n'ordonne rien, elle
expose : les monstres, les salles, le boss, la mécanique, les succès. Ses titres
sont réguliers - « Boss » sur 82 pages, « Liste des salles » sur 81 - là où une
page de quête n'a aucun titre de section, vérifié sur six guides. Les deux
affichages ne se gênent donc pas, et le pont distingue les deux au bloc
d'en-tête, qui est du code du site.

Le départ garde son rang et sa règle : la position et le gardien du donjon
passent par le même composeur que celui des quêtes, sans qu'on ait rien à écrire.

## D37 - Les chemins, les raids et les tanières

**Un raid, une tanière et un donjon sont la même chose** : un lieu qu'on nettoie,
à un niveau donné. Un genre porté par le même type, donc, et non trois types
presque identiques ; ce qui les sépare est la section où on les cherche, pas leur
forme. Une tanière emploie d'ailleurs le bloc structuré des donjons.

**Le niveau se lit à deux endroits.** Les donjons le mettent dans leurs
métadonnées ; les raids et les tanières, sauf une, l'écrivent en clair dans leur
première ligne, « Niveau : 190 ». On lit les métadonnées d'abord, la prose
ensuite, ce qui couvre les dix.

**Les chemins ne forment pas une famille.** Certains mènent à un donjon, les
autres à une île, un zaap ou un souterrain, et servent alors une quête. Ils se
rangent donc dans la branche qu'ils servent, sous une sous-branche à eux : un
chemin ne se compare ni à une zone ni à un donjon, et les mêler allongerait une
liste qu'on parcourt déjà longuement.

Le site ne dit pas de quel côté ils vont : ses catégories ne donnent que la
zone, et les liens de ses pages sont presque toujours absents. Le titre suffit,
à deux conditions : le mot « donjon » écrit en toutes lettres, ou au moins deux
mots distinctifs partagés avec un donjon du catalogue. Un seul mot commun ne
suffit pas, et c'est ce qui écarte les faux - « Zaap du village de la canopée »
ne partage que « canopée » avec « Canopée du Kimbo ». Vérifié sur les vingt et
un chemins publiés, qui sont les cas de test.

**Une page se lit par ses titres quand elle en a.** La règle qui distinguait le
dossier de la consigne s'appuyait sur le bloc des donjons ; elle s'appuie
désormais sur la présence de titres de sections, ce qui couvre du même coup les
tanières et les chemins, dont les titres sont les étapes du trajet. Une page de
quête n'ayant aucun titre de section, rien ne change pour elles.

## D38 - Les icônes de la racine

**La couleur dit le genre, la forme dit lequel.** Un donjon, un raid et une
tanière sont le même genre de lieu et gardent donc la même teinte ; ce qui les
sépare est leur dessin. Leur donner trois couleurs aurait porté la liste à huit,
où six suffisent déjà à peine sur soixante lignes.

**Une clef ne devait plus dire deux choses.** La racine des donjons portait une
clef, et la colonne de droite en porte une pour les soixante-treize donjons qui
en exigent une. Une recherche montrait donc la même clef deux fois sur une
seule ligne, une fois pour dire « donjon » et une fois pour dire « il vous en
faut une ». Mesuré sur « bworker ». Le donjon prend une tour crénelée, la clef
ne veut plus dire qu'une chose.

**Le crâne a été choisi sur mesure, pas sur intention.** Deux épées croisées
avaient été dessinées d'abord pour les raids, puis montées dans l'application et
regardées à la taille réelle, vingt-deux pixels : la garde et le pommeau n'y
portent plus, et il ne reste qu'une croix, à quelques centimètres de celle qui
vide le champ de recherche. Le crâne tient parce qu'il n'est fait que de masses,
une calotte, deux orbites, une mâchoire. La leçon vaut au-delà de ce cas : un
dessin de quinze unités se juge monté, jamais sur son tracé.

**La tanière prend une empreinte** parce qu'elle est l'antre d'une bête, et que
c'est précisément ce qui la sépare du donjon, bâti de main d'homme.

## D39 - Le plan d'une page qui n'a pas de titres

Une page se parcourt par ses titres de second rang. Quatre-vingt-trois donjons
sur quatre-vingt-trois les écrivent là, et huit chemins sur vingt et un ; les
autres chemins n'ont aucun titre et retombent sur les consignes, comme une
quête.

**Deux familles échappaient à cette règle.** Les deux raids n'ont, dans toute
leur page, qu'une seule balise de titre : « Sommaire ». Sept tanières sur huit
descendent les leurs au quatrième rang. Toutes se lisaient donc comme des
guides de quête, et la tanière du Piou n'annonçait qu'une étape.

**À défaut de titres, le sommaire que la page se donne.** C'est une liste de
liens vers ses propres ancres, donc un plan et des points d'arrêt en une seule
fois. Le risque était d'attraper des pages de quête : aucun des sept cent
quatre-vingt-deux guides n'en porte, la règle ne peut pas les atteindre. Elle ne
s'applique d'ailleurs qu'à défaut, si bien que la tanière Arakne, seule des huit
à écrire ses titres au second rang, se lit comme un donjon.

**Le site se trompe d'ancre trois fois sur quarante** : « #salles » pour
« salle », « #succès » pour « stratégies ». Le texte du lien la retrouve, réduit
à ce qui l'identifie, sans accents ni article, et comparé aux identifiants de la
page. Trente-sept liens sur quarante trouvent ainsi leur cible ; les trois
autres n'en ont aucune sur la page et leur entrée est passée.

## D40 - Ce qu'on montre pendant qu'une page charge

**Le rond d'attente se pose en haut.** Il était centré dans la vue, qui fait
mille trois cents pixels de haut : vingt-deux pixels de rond tombaient à cinq
cents pixels sous le bandeau, loin de l'œil, au milieu d'une étendue vide qui se
lit comme une panne. Il se pose là où le texte va paraître.

**La ligne d'étape dit ce qu'elle attend.** Elle reste affichée pendant le
chargement pour que le bandeau ne saute pas d'une hauteur, mais elle n'y
montrait que deux flèches éteintes, sans numéro ni texte, ce qui se lisait comme
une page cassée.

**Le titre n'est plus répété sous le rond.** Il y avait été mis pour dire que le
clic avait été entendu ; le bandeau le porte désormais dès le début du
chargement, deux lignes plus haut.

## D41 - Un nombre entre parenthèses doit dire ce qu'il compte

Un donjon s'écrivait « Bworker (180) » et une zone « Astrub (37) » : le même
signe pour un niveau et pour un compte de quêtes. Le niveau se dit maintenant
« niv. 180 ». La forme abrégée, et non « niveau », parce que la liste en compte
quatre-vingt-treize lignes.

## D42 - Une zone se range par ses prérequis

**Le rejet en fin de liste était faux deux fois.** Les quêtes qu'aucun succès ne
réclame, deux cent quatre-vingt-quatre sur sept cent quatre-vingt-deux,
partaient toutes sous un intertitre « Hors succès », par ordre alphabétique.
Faux de place : beaucoup ouvrent un succès ou le prolongent, et les voir en bas,
coupées de ce qu'elles servent, ne dit rien de la progression. Faux d'ordre :
les quatre-vingts quêtes d'alignement bontarien forment une suite numérotée que
l'alphabet lisait « 1, 10, 11, 12, 2 ».

**Les prérequis suffisent à ranger la zone.** Cinq cent quatorze prérequis sur
sept cent vingt-neuf désignent une quête du catalogue, et cent
quatre-vingt-douze des deux cent quatre-vingt-quatre quêtes seules sont prises
dans une chaîne. Un tri topologique sur ces liens rend la progression du site.

**Un succès reste un bloc insécable**, et c'est ce qui crée les seules boucles :
deux succès qui se réclament l'un l'autre par des quêtes différentes ne peuvent
pas être départagés. Au Château d'Amakna, le succès « Étre plus royaliste que le
roi » ouvre deux suites de quêtes seules qui reviennent toutes deux en prérequis
de ses propres quêtes. On tranche alors par l'ordre d'avant, et l'ordre reste
total. Mesuré sur toutes les zones : **huit rangs forcés**, dont six sur la seule
île de Frigost.

**Une quête que rien ne lie ne se range pas, elle attend en fin de liste.**
Laissée dans le tri, elle en sortait au hasard : au Château d'Amakna, « On
recherche Ali Grothor » se glissait entre deux succès parce qu'elle était la
seule chose que le tri pouvait sortir pendant qu'une boucle bloquait le second.
Le site ne dit rien de sa place ; elle va donc où allaient toutes les quêtes
seules avant ce rangement, à la fin. Cent deux quêtes seules sur trois cent une.
Un succès sans lien, lui, garde son rang : celui-là, le site le donne.

**À défaut de prérequis, rien ne bouge.** Le départage est exactement l'ordre
d'avant, rang du succès sur le site puis nom, une quête seule passant après les
succès de même rang. Les vingt quêtes seules d'Astrub, dont aucune ne nomme une
autre quête, restent donc où elles étaient.

**Le calcul est dans le noyau** (`QuestZonePlan`), et non dans la vue : c'est la
seule couche que les tests atteignent, le projet de tests visant `net10.0` quand
l'application vise `net10.0-windows`. Douze tests y couvrent les cas mesurés.

## D43 - Le retrait dit l'appartenance

**L'intertitre et ses quêtes étaient au même retrait.** La liste se lisait donc
comme une suite plate d'où émergeaient des étoiles, et rien ne montrait qu'un
succès contenait les lignes suivantes. Un anneau posé sur les quêtes seules
avait d'abord été essayé : il ne dit rien de lui-même, s'apprend, et un cercle
vide dans un suivi de quêtes se lit surtout comme une case à cocher.

**Les quêtes d'un succès se décalent et se relient par un filet vertical.** Une
quête au ras de la marge n'appartient alors à aucun succès, et cela se voit sans
légende. Le filet montre du même coup où un succès commence et où il finit, ce
que six lignes de suite ne disaient pas.

**Le filet se hachait d'un rang à l'autre.** Un tracé qui déborde de la marge
d'une ligne n'était pas dessiné : mesuré, quarante-cinq pixels de filet pour six
de vide. La cause est le remplissage que le conteneur de ligne se donne ; il est
mis à zéro, et le débordement passe alors. La liste y gagne trois pixels de
hauteur par ligne, et toutes les lignes la même hauteur, ce qui n'était pas le
cas.

## D44 - Le panneau des prérequis se ferme par où il s'ouvre

**À gauche du cadenas et non dessous.** Posé dessous, il recouvrait les lignes
suivantes, et le décalage de deux cent soixante pixels qui le ramenait dans la
fenêtre était une mesure prise une fois, que la largeur du panneau dément dès
qu'un prérequis est long. À gauche, il se cale seul sur le cadenas, quelle que
soit sa taille.

**La fenêtre le referme, il ne se ferme plus tout seul.** Laissé à lui-même, il
se fermait au clic sur le cadenas qui l'avait ouvert, puis ce même clic le
rouvrait aussitôt : on ne pouvait pas le refermer par où on l'avait ouvert.
Sa fermeture ne prévenait d'ailleurs personne, l'événement ne se déclenchant
pas, mesuré à la trace, ce qui ôtait tout moyen de la rattraper. La fenêtre
ferme donc au premier clic hors du cadenas propriétaire, et le cadenas bascule.

## D45 - Les guides comptent comme le panneau

L'application s'arrête quand il ne reste plus rien à l'écran : ni fenêtre de
jeu, ni panneau de réglages. La règle existe parce qu'une application invisible
serait injoignable, les raccourcis ne répondant que lorsqu'une de nos fenêtres a
le premier plan.

Les guides n'entraient pas dans ce compte, alors qu'ils remplissent les deux
conditions : ils sont à l'écran, et ils reçoivent les raccourcis, ce qui était
déjà admis ailleurs. Fermer la dernière fenêtre de jeu, ou masquer les réglages,
emportait donc le guide qu'on était en train de lire, alors que c'est
précisément fenêtres de jeu fermées qu'on prépare une session.

Ils tiennent maintenant l'application en vie, et les masquer alors qu'il ne
reste rien d'autre l'arrête, exactement comme masquer le panneau. Vérifié à
l'écran : guides seuls affichés, réglages masqués, l'application survit ;
guides masqués à leur tour, elle s'arrête.

## D46 - La mise à jour depuis le dépôt

**Un dépôt public, sans jeton.** L'application demande la dernière livraison à
l'API du dépôt, soixante fois par heure et par adresse, ce qui dépasse de loin
une vérification par démarrage. Un dépôt privé aurait demandé un jeton, et un
jeton posé dans l'exécutable est lisible par qui l'ouvre : ce n'est pas un
secret, c'est un secret publié.

**L'empreinte avant l'exécution.** Un exécutable de soixante mégaoctets qui
remplace le nôtre ne s'exécute pas sur la foi d'un téléchargement. La livraison
porte un second fichier, `DtHub.exe.sha256`, et une livraison à laquelle il
manque est ignorée. Un écart, et le fichier est effacé sans avoir servi.

**L'échange à l'arrêt, jamais en session.** Un exécutable qui tourne ne peut pas
être écrasé, mais il peut être renommé : l'ancien s'écarte en
`DtHub.exe.ancien`, le nouveau prend sa place, et le démarrage suivant balaie ce
qui reste. Si la seconde moitié échoue, la première est défaite : mieux vaut
l'ancienne version que pas d'application. Rien ne demande de droits
particuliers, la mise à jour se posant là où l'application est déjà installée.

**La note de version attend le démarrage suivant.** C'est celui qui exécute la
nouvelle version, et c'est donc là qu'annoncer ce qui change a un sens. Elle est
écrite à côté de l'exécutable en attente, lue une fois, puis effacée. Avant
cela, un bandeau du panneau dit qu'une version est prête et donne à lire sa
note.

**Pas de mise à jour depuis un arbre de sources.** Si le fichier de solution se
trouve au-dessus de l'exécutable, la mise à jour est refusée : le lanceur de
développement republie à chaque démarrage et l'écraserait dans la seconde, en
faisant croire à une régression.

**Rien de tout cela n'est une panne.** Pas de réseau, dépôt encore absent, quota
atteint, empreinte fausse, fichier verrouillé : l'application continue avec la
version qu'elle a. C'est un service de confort, pas une dépendance.

**Le service est dans l'infrastructure et non dans la vue.** Il ne touche que
des fichiers, et c'est la seule couche que les tests atteignent. Ce qu'il fait
étant de remplacer un exécutable, il valait mieux l'éprouver : sept tests
couvrent la pose, le refus sur empreinte fausse, le refus en arbre de sources,
la note lue une seule fois et le ménage.

**Aucune action tierce dans la chaîne de livraison**, seulement celles de GitHub
et son outil en ligne de commande, déjà présent sur la machine de compilation.
Une chaîne qui pose l'exécutable que des gens vont exécuter n'emprunte pas de
code à des inconnus.
\n

## D47 - Une fin de session Windows vaut un « Quitter »

L'état de la session, la place des fenêtres et celles qui étaient ouvertes,
n'était retenu qu'au « Quitter » et quand il ne restait plus rien à l'écran.
Un arrêt ou un redémarrage du poste passe par un troisième chemin, que rien
n'écoutait : les fenêtres revenaient alors à leur place de l'avant-dernière
fois, celle du dernier arrêt volontaire. Mesuré sur une fenêtre déplacée en
1700,250 : le fichier gardait 420,120.

**Ce qui se règle, lui, ne craint rien.** Raccourcis, qualité, distance, taille
des fenêtres, appareils, mise à jour automatique : tout cela s'écrit à l'instant
où on le change. Vérifié en coupant le processus d'autorité, la case décochée
avait survécu.

**L'écriture est attendue, non lancée en fond.** Windows n'accorde que quelques
secondes avant de fermer d'autorité, et une écriture lancée sans être attendue
n'a aucune chance d'arriver. Elle est attendue en laissant tourner la boucle de
messages, faute de quoi les suites qui reviennent sur le fil d'affichage
attendraient un fil qu'on aurait soi-même bloqué. Une minuterie borne l'attente
à trois secondes : mieux vaut un état à moitié écrit qu'une session que l'on
retient.

**Une coupure brutale reste une coupure brutale.** Panne de courant, arrêt forcé
du processus : la place des fenêtres est perdue, et l'application rouvre sur la
dernière connue. Il faudrait écrire à chaque déplacement pour y remédier, ce qui
coûterait une écriture par pixel parcouru.
\n

## D48 - Demander au site plutôt que compter les jours

Le catalogue se relisait au bout de sept jours, que le site ait bougé ou non.
Une quête parue le matin pouvait donc attendre une semaine, et une semaine sans
publication coûtait quand même une relecture de dix-huit mégaoctets.

**Une demande de quatre-vingt-dix-sept octets dit tout.** L'API du site rend la
date du dernier article modifié, et le compte total dans un en-tête. Les deux
retenus, on sait si quelque chose a paru, disparu ou été corrigé. Le rapport est
de un à deux cent mille.

**Le délai reste en filet.** Si le site cesse de répondre à cette demande-là, le
catalogue vieillit quand même et finit par être relu. Et un site qui ne répond
pas ne provoque jamais de relecture : garder ce qu'on a vaut mieux que jeter un
catalogue faute de réseau.

**Une heure de patience.** Ouvrir et refermer la fenêtre dix fois dans l'heure ne
doit pas produire dix demandes, si petites soient-elles.

## D49 - Une sonde qui dit ce qui ne se lit plus

L'application fait des suppositions sur la forme des pages du site, et quand
elles cessent d'être vraies rien ne le signale : elle affiche simplement moins
bien. Les tanières n'annonçaient qu'une étape et les raids aucune ; ces deux
défauts ont vécu des semaines et ont été trouvés à l'œil, par hasard.

**Elle vérifie des suppositions, pas une implémentation.** Que chaque donjon
porte un titre de second rang, que chaque raid et chaque tanière porte un
sommaire, qu'aucun guide de quête n'en porte, que les consignes soient mises en
évidence. Ce sont les faits dont le code dépend, énoncés séparément de lui : les
vérifier avec le code qu'ils justifient ne prouverait rien.

**Ce qui se compte se compare.** Une quinzaine de nombres sont relevés et
confrontés à `build/sonde-papycha/reference.json`. Une baisse est un signal, le
site supprimant rarement quand l'application cesse de lire souvent ; une hausse
est la vie normale du site. Le relevé se rebénit à la main quand l'écart est
légitime.

**Hors des tests, dans la solution.** La règle du dépôt interdit au projet de
tests d'avoir besoin du réseau. La sonde vivait déjà dans `build/`, hors de la
solution et donc jamais compilée : elle y est entrée, ce qui la tient au moins
compilable. Son premier passage a d'ailleurs mesuré deux faits qu'on ignorait,
un donjon sans bloc d'en-tête sur quatre-vingt-trois, et six liens de sommaire
sur quarante qui pointent une ancre absente.
\n

## D50 - Un fichier qu'on donne, et qui ne laisse rien

**Ni installateur, ni auto-installation.** Un installateur devrait être signé
sous peine d'un avertissement à chaque version, et poserait l'application là où
elle ne peut plus se remplacer sans droits administrateur, ce qui tuerait la mise
à jour. Quant à s'installer elle-même : se copier laisse un exécutable orphelin
qui ne se mettra jamais à jour, et qu'on relancera un jour par habitude sans
savoir qu'il est vieux ; se déplacer revient à bouger le fichier de quelqu'un
sans le lui demander, et casse sur une clef USB. Ce qui manquait au fichier seul
n'était pas d'être installé, c'était d'être retrouvable.

**Un raccourci, récrit à chaque démarrage.** Il vise l'exécutable là où il est.
Déplacer le fichier suffit à le corriger, sans rien demander. Rien n'est fait
depuis un arbre de sources, le raccourci viserait une sortie de publication que
le lanceur de développement récrit à chaque fois : c'est la règle déjà écrite
pour la mise à jour, réutilisée telle quelle.

Il se pose par l'interface COM du shell, première du dépôt : le script
PowerShell qui fait la même chose ne peut pas servir, PowerShell étant proscrit à
l'exécution.

**Le cache du moteur de rendu déménage.** Sans adresse, il se posait à côté de
l'exécutable : vingt-quatre mégaoctets après une session sur un dossier vierge,
trois cent quatre-vingt-dix-neuf après quelques semaines, dont trois cent
trente-huit de seul cache web. C'est le comportement normal de Chromium, qui
dimensionne son cache sur la place libre du disque, et c'est démesuré pour une
application qui montre des guides. Il écrit désormais dans le dossier de
l'utilisateur, avec le reste, et son cache est borné à cent mégaoctets.

La borne passe par un commutateur de ligne de commande, dont la documentation
prévient que certains sont ignorés. Un balayage au démarrage, au-delà de deux
cents mégaoctets, est le filet : mesuré à trente et un mégaoctets après cinq
guides, la borne n'a pas encore été mise à l'épreuve.

**Le composant WebView2 se vérifie au seul endroit qui les couvre tous les
deux.** Les deux fenêtres qui en portent un passent par le même environnement :
c'est là que son absence se constate, et le message remonte par l'exception que
la fenêtre affiche déjà à la place de la page.
\n

## D51 - Nous entrons dans des mises en page que le site n'éprouve pas

La carte d'un donjon recouvrait l'en-tête, et avec lui le niveau et la pierre
d'âme, dès que la fenêtre s'élargissait. Le réflexe serait d'accuser notre
feuille de style ; la mesure dit autre chose.

**Le site fait cela chez lui aussi, mais ne s'y expose jamais.** Sa carte porte
une marge haute négative pour se glisser à côté de l'en-tête : moins dix-huit
pixels en une colonne, moins quatre-vingt-quatorze en deux. Il passe à deux
colonnes au-delà de huit cent quatre-vingts pixels de contenu. Or sa colonne de
guide en fait six cent cinquante, un volet latéral prenant le reste : la branche
à deux colonnes ne s'active jamais chez lui. Nous écartons ce volet, la colonne
prend toute la place, et nous y tombons les premiers. Vérifié sur deux donjons,
de neuf cent vingt-deux à mille neuf cents pixels : recouvrement partout.

**C'est notre fenêtre, donc c'est notre correctif.** Une règle annule la marge :
la carte descend à sa place, à droite des faits, et plus rien ne se recouvre.

**Les autres pages sont saines.** Quête, raid, tanière, chemin, page de rubrique
ont été passées à la même sonde à la largeur de la fenêtre : aucune marge
négative, aucun débordement, aucun chevauchement. Seuls les donjons portent ce
bloc.

**La sonde reste**, dans `build/sonde-papycha/mise-en-page.js`. Le jour où le
site changera de mise en page, c'est elle qui le dira, plutôt qu'une capture
d'écran envoyée après coup.
\n

## D52 - La sentinelle regarde ce qu'elle lit, et rien d'autre

Une empreinte pour tout le site déclenchait une relecture dès qu'un seul de ses
mille douze articles bougeait. Or on n'en lit que neuf cents, rangés dans cinq
catégories : une correction d'orthographe sur une page qu'on ignore coûtait
cinquante secondes à chaque utilisateur.

Les empreintes sont donc prises catégorie par catégorie. Cinq demandes de
quarante octets, deux cents en tout, contre quatre-vingt-dix-sept pour l'ancienne
demande unique : le prix triple et le déclenchement devient juste.

Le relevé du jour dit pourquoi cela vaut la peine : les quêtes ont bougé le
1er septembre, les chemins le 29 août, les donjons le 30, les raids le 28, les
tanières le 18. Cinq rythmes distincts, qu'une seule date écrasait.

**Une catégorie muette annule tout le relevé.** Retenir la moitié des empreintes
ferait croire au repos sur les autres, et l'on cesserait de relire une catégorie
qui a changé. Mieux vaut ne rien retenir et s'en remettre au délai de sept jours,
qui reste en filet.

**Ce qui reste à faire** : la relecture est encore complète quand une seule
catégorie bouge. Les donjons pèsent quatre mégaoctets et quatre cinquièmes du
temps ; les relire quand seule une quête a changé reste du gâchis. Le filtre
`modified_after` de l'API est vérifié et permettra de ne reprendre que les pages
touchées.
\n

## D53 - Un bouton qui double un automatisme n'a pas lieu d'être

Le pied de la liste portait la date de dernière lecture et un lien « Relire ».
Les deux sont retirés.

**Le bouton ne servait qu'à devancer un quart d'heure.** La sentinelle demande au
site, pour deux cents octets, s'il a bougé, et relit alors d'elle-même. Le
bouton ne gagnait que le délai de politesse qui empêche d'interroger le site à
chaque ouverture de fenêtre. Ce délai est passé d'une heure à un quart d'heure,
ce qui coûte deux cents octets de plus par heure d'usage et remplace le bouton.

**La date ne servait à personne.** Savoir que les guides ont été lus il y a six
minutes n'appelle aucune décision, puisqu'il n'y a plus rien à décider.

**Ce qui reste est le seul fait utile** : quand une relecture rapporte quelque
chose, elle le dit. Et seulement alors : le site remanie souvent ses pages sans
que le catalogue en gagne ou en perde, et l'annoncer à chaque fois serait du
bruit.

**La cadence du site, mesurée, contredit l'intuition.** Articles modifiés en sept
jours : quarante quêtes sur sept cent quatre-vingt-deux, trente-quatre donjons
sur quatre-vingt-trois, dix chemins sur vingt et un, un raid, aucune tanière.
Sur trente jours, sept cent soixante-dix-huit quêtes sur sept cent
quatre-vingt-deux, ce qui trahit une réécriture d'ensemble plutôt qu'un travail
éditorial. Le site n'est donc pas calme, mais ses remaniements ne changent
presque jamais ce que le catalogue retient.

**Ce qui a été écarté pour cette raison** : la relecture par différence, qui ne
reprendrait que les pages touchées. Elle demanderait de fusionner un catalogue
partiel dans l'ancien, donc un moteur de fusion et ses tests, pour épargner une
lecture de cinquante secondes qui se fait en fond, fenêtre utilisable. Le
rapport n'y est pas.
\n

## D54 - Le pont n'est pas une conversation avec nous-mêmes

Le script du pont est posé par `AddScriptToExecuteOnDocumentCreatedAsync`, donc
sur *tout* document que la fenêtre charge, et `postMessage` est ouvert à toute
page. Ce qui en revient est une entrée, pas une réponse.

**Mesuré**, en rejouant l'ancienne lecture sur ce qu'une page peut poster :

| Message posté | Ce que faisait l'ancienne lecture |
|---|---|
| `{}` | `KeyNotFoundException` |
| `[]`, `null`, `42`, `"loaded"` | `InvalidOperationException` |
| `{"genre":"loaded"}` | `KeyNotFoundException` |
| `{"kind":"step"}` | `KeyNotFoundException` |
| `{"kind":"step","index":"4"}` | `InvalidOperationException` |
| `{"kind":"loaded","steps":[1,2]}` | `InvalidOperationException` |

Neuf formes sur neuf. Seule `JsonException` était rattrapée, et aucune de ces
neuf n'en est une. Une exception dans un gestionnaire d'événement WPF n'est
rattrapée par personne : l'application tombe. À quoi s'ajoute
`TryGetWebMessageAsString`, qui lève `ArgumentException` quand le message n'est
pas du texte, avant même qu'on ait lu quoi que ce soit ; c'est la documentation
du composant qui le dit, pas une supposition.

La lecture descend donc dans le noyau, en fonction pure, avec ses vingt-cinq
cas. Elle rend un message ou rien, jamais une exception. Le sonde est conservée
dans `build/sonde-pont` : c'est elle qui a produit le tableau.

## D55 - Nos fenêtres ne chargent que le site

Deux fenêtres affichent le web sans barre d'adresse, sous notre titre et notre
icône. Ce qu'elles chargent doit donc être ce que nous avons promis d'afficher.

Ce n'était pas le cas. La fenêtre des pages liées naviguait vers n'importe
quelle adresse qu'un lien lui tendait, sans filtre de schéma ni d'hôte, et
n'écoutait ni la navigation ni les ouvertures en fenêtre neuve : un
`target="_blank"` y ouvrait une fenêtre du moteur, hors de tout contrôle.

La règle est une fonction du noyau, `PapychaSite.Owns` : schéma sûr, et l'hôte
du site ou l'un de ses sous-domaines. **La comparaison porte sur l'hôte que rend
l'analyseur d'adresses, non sur le début du texte** : `https://papycha.fr@ailleurs.example/`
commence par le nom du site sans lui appartenir. Les sous-domaines sont admis
parce que `www` redirige vers le nom nu, et qu'une redirection est annoncée
comme une navigation avant d'être suivie.

Le clair est refusé : les neuf cent dix-huit adresses du catalogue sont en
`https`. Ce qui sort du site part au navigateur par `OpenUrl`, qui n'ouvre lui
aussi que du `https` - donc ni `file://`, ni `javascript:`, ni un URI que le
shell interpréterait.

Le parseur de rubriques, qui posait déjà la même question par un préfixe de
texte, lit maintenant la même règle.
\n

## D56 - Suivre les adresses, pas les noms

Le site nomme un succès à deux endroits : l'intertitre d'une page de rubrique et
le bloc d'intro de chaque quête. Il ne l'écrit pas pareil.

| L'intertitre écrit | La quête écrit |
|---|---|
| Brûler le pissenlit **à** la racine | Brûler le pissenlit **par** la racine |
| Fri **C**arré | Fri **c**arré |
| **E**tre plus royaliste que le roi | **É**tre plus royaliste que le roi |
| L'heure c'est l'heure | L'heure**,** c'est l'heure |
| Glo**b**litération | Goblitération |
| Plus dure sera la t**ê**te | Plus dure sera la t**â**te |

C'est le nom porté par la quête qui fait foi partout ailleurs : c'est lui qui
groupe les quêtes en succès. Le rang, lui, se prenait sur l'intitulé.

**Mesuré sur le vrai site, par le code livré** : des quatre-vingt-seize entrées
de la liste des rangs, trente ne désignaient aucun succès du catalogue, et
quarante-neuf succès sur cent quinze se retrouvaient sans rang, donc rejetés en
fin de zone.

La correction ne compare plus les noms : elle suit les adresses. Un intertitre
coiffe des quêtes, ces quêtes portent un nom de succès, et c'est ce nom-là qui
prend le rang. Ni normalisation ni rapprochement approximatif, donc rien à
régler et aucun faux rapprochement possible. **Quatre-vingt-dix-sept rangs,
aucun nom en trop, dix-huit succès sans rang.** Les rangés par ordre
alphabétique passent de trente-huit à douze.

Tous les intertitres en gras comptent désormais, et non les seuls marqués
« [Succès] » : trois succès n'ont pas d'autre intertitre que leur nom nu. Cela
n'inverse aucun rang que le site marque, vérifié.

**Ce qui a été écarté, mesuré aussi** :

- *L'ordre du document*, qui range un succès à la première de ses quêtes citée
  quelque part. Il classerait huit succès de plus, mais **cinquante-trois
  inversions** de l'ordre que les intertitres marquent : un succès de Frigost
  est cité en passant sur la page d'Amakna, et s'y retrouverait rangé. Il
  placerait « Une impression blizzard » après « Agriculture et Alchimie ».
- *Le niveau conseillé*, pour départager les douze qui restent : sept des
  trente-neuf blocs concernés en portent un, et jamais tous ceux d'une même
  zone. Mêler un niveau connu à des inconnus donne un ordre qui a l'air décidé
  sans l'être.
- *La page « Succès » du site*, qui les liste tous : par ordre alphabétique. Elle
  ne porte aucun ordre de jeu, seulement l'orthographe officielle et le nombre
  de quêtes.

La sonde qui a produit ces chiffres est dans `build/sonde-rang`. Elle passe par
le service, donc par le code livré, et non par une réimplémentation qui
pourrait se tromper d'accord avec elle-même.
\n

## D57 - Ce qui se vérifie descend dans le noyau

Le projet de tests ne référence pas `DtHub.App`, par construction : une vue-modèle
WPF traîne un fil d'interface et des dépendances graphiques dont un test n'a que
faire. La conséquence est que toute règle écrite dans une vue-modèle n'est
couverte par rien.

Trois règles en sont sorties, toutes pures, toutes lues par l'utilisateur :

- **La lecture du pont**, `QuestBridgeMessage` : la seule des trois qui portait
  un défaut, et qui tenait l'application (voir [D54](#d54---le-pont-nest-pas-une-conversation-avec-nous-mêmes)).
- **La plage de niveaux d'une zone**, `QuestLevelRange` : elle décide de se
  taire quand trop peu de quêtes portent un niveau, et de dire sur combien
  quand la plage est partielle. Deux seuils, aucun n'était éprouvé.
- **Ce qu'une relecture a rapporté**, `QuestTally` : ses accords, son silence
  quand rien n'a bougé, son silence à la première lecture.

Ce qui reste dans la vue-modèle et pourrait descendre encore : la construction
des lignes de la liste, qui tient à des types d'affichage, et le rapprochement
d'adresses de `TryFollowUrl`, qui emploie une normalisation légèrement
différente de celle du catalogue - deux notions de « même adresse » dans le même
dépôt, ce qui mériterait d'être unifié avant d'être testé.
\n

## D58 - Un téléphone attaché deux fois

ADB 37 rejoint un téléphone tout seul par mDNS alors qu'il est déjà connecté par
son adresse. Le même appareil occupe alors deux transports :

```
192.168.1.14:40187                          device  transport_id:5
adb-XXXXXXXX-XXXXXX._adb-tls-connect._tcp   device  transport_id:6
```

Le commentaire de `MdnsDeviceName` posait l'hypothèse inverse : l'appareil
paraît sous son adresse quand il est joignable, et sous ce nom quand il ne l'est
pas. **Il paraît sous les deux**, et le nom est un mauvais destinataire :
vingt refus en quatre jours dans les journaux, « device 'adb-...' not found »
sur `getprop`, sur `pm list users`, sur la résolution d'activité. Toute commande
sans destinataire échoue par ailleurs en « more than one device ».

Le départage était laissé au hasard. `Deduplicate` groupait par identité, triait
sur « connecté » puis « USB », et prenait le premier : entre deux transports
sans fil également connectés, c'est l'ordre d'ADB qui décidait, donc le numéro
de transport, donc la reconnexion la plus récente.

Deux corrections. `AdbTransportChoice.WithoutDoubles` écarte le nom mDNS **avant
toute interrogation**, quand une adresse joignable désigne le même téléphone
dans le même relevé ; et le départage final préfère explicitement une adresse à
un nom. Le nom garde son emploi quand il est seul : il identifie l'appareil et
sert à s'y connecter. Un appareil que le registre ne connaît pas garde ses deux
lignes, faute de pouvoir affirmer que c'est le même.

**Vérifié sur le vrai téléphone**, les deux transports attachés : une seule
ligne d'appareil dans le panneau, deux instances, aucun refus d'ADB au
démarrage. Huit tests.

## D59 - L'arrêt fait bien son travail, mesuré

`OnExit` est appelé par WPF depuis son propre arrêt, et le répartiteur meurt dès
que la méthode rend la main. Un `await` la lui rendrait au premier travail qui
ne se termine pas sur place. D'où la boucle de messages pompée sous
`DispatcherFrame`, bornée à huit secondes.

Le commentaire redoutait que la borne ne tombe : la sonde d'alors n'avait mesuré
que le cas sans fenêtre de jeu, où la fermeture rend la main d'un trait, et
concluait qu'avec des fenêtres ouvertes « ce qui suit ne se ferait plus. Ce qui
suit, c'est la pose de la mise à jour ».

**Mesuré, deux comptes ouverts sur un vrai téléphone :**

| Étape | Durée |
|:--|--:|
| Fermeture des deux fenêtres de jeu | 626 ms |
| Arrêt entier, pose de la mise à jour comprise | 634 ms |
| Disparition du processus, vue du dehors | 1,2 s |

Sept secondes et demie de marge sur huit. La crainte n'était pas fondée, et les
deux processus scrcpy sont bien partis avec.

Les deux durées sont désormais journalisées à chaque arrêt. C'est le genre de
question qui revient, et elle ne se reposera plus à l'aveugle.
\n

## D60 - Ne pas annoncer une réussite qu'on n'a pas obtenue

`WirelessPairingResult.Paired` se définit comme « tout sauf `PairingFailed` ».
C'est juste : le téléphone a bien accepté le code. Ce n'est pas pour autant de
quoi jouer.

La fenêtre d'association en faisait pourtant son critère. Sur
`ConnectPortNotFound` comme sur `ConnectFailed`, elle affichait **« Téléphone
associé. Il se connectera tout seul, maintenant et à chaque lancement »**, elle
jetait le message qui disait ce qui n'allait pas, et elle se fermait au bout
d'une seconde. Le téléphone n'était pas connecté.

Pire : le message jeté demandait *« Saisissez le port affiché sous Débogage sans
fil »*, et **aucun champ ne permettait de le saisir**. La méthode qui l'aurait
consommé, `DevicePairingService.ConnectAsync(host, port)`, n'avait aucun
appelant. Un utilisateur dont le réseau bloque le mDNS était donc dans une
impasse : on lui disait que c'était réussi, puis on lui demandait une chose
impossible.

Trois corrections, une par maillon :

- La fenêtre ne se ferme et n'annonce la réussite que sur `Connected`. Sinon
  elle montre le message tel quel.
- `NeedsPort` dit ce qui manque, et le champ n'apparaît que dans ce cas : rien à
  refaire, rien qu'un nombre à lire sur le téléphone.
- L'hôte n'est pas redemandé. C'est celui du téléphone qu'on vient d'appairer,
  et le redemander serait faire chercher à l'utilisateur une adresse que nous
  avons déjà.

**Non vérifié sur matériel** : provoquer le cas demanderait de rompre
l'association et de la refaire, donc de lire un code sur l'écran du téléphone.
Le correctif est éprouvé au niveau du noyau, et la fenêtre a été ouverte pour
vérifier qu'elle s'affiche sans erreur de liaison, champ masqué comme il se
doit. Le reste attend le téléphone en main.

## D61 - Les douze raccourcis, éprouvés au clavier

`Ctrl+Tab` et `Ctrl+P` « en conditions réelles » étaient marqués à faire depuis
le début, et `Ctrl+0` avait un jour refusé de répondre sans qu'on sache si
c'était le raccourci ou la simulation qui fautait.

Réponse : la simulation. **Les douze fonctionnent**, éprouvés par de vraies
frappes au niveau du système, deux comptes ouverts sur un vrai téléphone.

| Raccourci | Effet observé |
|:--|:--|
| `Ctrl+P` | Le panneau se masque, puis se réaffiche |
| `Ctrl+Q` | Les guides se masquent |
| `Ctrl+Tab` | XSpace vers Principal |
| `Ctrl+Shift+Tab` | Principal vers XSpace |
| `Ctrl+R` | Les deux fenêtres au même rectangle, au pixel |
| `Ctrl+T` | 0,482 et 1920,482, deux moitiés de l'écran |
| `Ctrl+1` à `Ctrl+4` | 1407x835, 2110x1230, 2813x1626, 3516x2021 |
| `Ctrl+5` | 0,0 en 3840x2160, l'écran entier |
| `Ctrl+0` | Quitte, deux fenêtres fermées en 763 ms |

**Et la portée tient.** Depuis la fenêtre des guides, `Ctrl+T` range bien les
fenêtres de jeu : c'est exactement la situation qui levait deux cent
soixante-quatre fois avant le 1er septembre. Depuis le Bloc-notes, le même
`Ctrl+T` ne bouge rien.

**Une observation non reproduite** : une fois, `Ctrl+3` a rendu une fenêtre de
3840x2186 posée en 0,-58, donc plus haute que l'écran et barre de titre
au-dessus du bord. La géométrie de départ venait d'un rectangle mémorisé
antérieur aux tailles préréglées. Sept tentatives depuis, sur des états connus,
rendent 2813x1626 en 0,234, stable. Consigné sans être qualifié de défaut, faute
de savoir le reproduire.

**Deux outils de développement en sont nés**, et l'antivirus a dicté leur
forme. Un premier script réunissait l'envoi de frappes et l'énumération des
fenêtres : Defender l'a refusé, à raison, c'est la signature d'un journaliseur
de frappes. Rien n'a été désactivé, aucune exclusion n'a été créée. Les deux
tâches sont simplement séparées : `build/frappe.ps1` n'envoie que des frappes,
et `build/premier-plan.ps1` demande le premier plan à l'automatisation
d'interface plutôt qu'à `GetForegroundWindow`.

### Reprise : une taille était un facteur, pas une taille

« Le max n'ouvre pas la fenêtre à fond et le min pas au minimum. » Le relevé
ci-dessus, 1407x835 à 3516x2021, avait été pris depuis un état rangé ; il ne
disait donc pas ce que le raccourci fait depuis un état quelconque.

`ApplySizeAsync` retenait la part en cours, puis multipliait le rectangle
courant par le rapport de la nouvelle part sur l'ancienne. Deux conséquences,
toutes deux vérifiables :

- redemander la part déjà en cours donnait un facteur de un, et **le raccourci
  ne faisait rien du tout**. Un réglage à `sizeIndex: 3` rendait donc Ctrl+4
  inerte, quelle que soit la taille réelle de la fenêtre ;
- venir de la part haute vers la basse réduisait ce qui était là, et non vers le
  minimum : une fenêtre déjà petite devenait minuscule, une grande restait
  grande.

Le calcul absolu existait pourtant, et servait au replacement : la part
demandée de la zone utile, ajustée au rapport une fois le châssis retiré. Les
paliers l'emploient désormais, et le README redevient vrai, qui promettait
« Resize every window to one of four steps ».

**Ce qu'on perd est écrit noir sur blanc dans le code qui disparaît** : le
facteur gardait les écarts de taille voulus entre fenêtres, une fenêtre
volontairement plus petite restant plus petite. Ce n'est plus le cas. Les
places, elles, sont gardées : la part d'espace libre à gauche et au-dessus reste
la même, si bien qu'un côte à côte reste gauche et droite, seulement
redimensionné. À cent pour cent, les deux se recouvrent, ce qui est le
comportement normal d'une taille maximale.


## D62 - Deux migrations qui ne tiraient jamais, dont une qui mentait

Les paliers huit et neuf du fichier de réglages devaient fondre la qualité
« Haute » dans la maximale et le zoom « très proche » dans « proche ». Toutes
deux gardées par `Enum.IsDefined`.

**Elles ne tiraient jamais.** `TolerantEnumConverterFactory` est installé dans
`JsonDocumentStore`, et remplace toute valeur inconnue par le repli déclaré sur
l'énumération, au moment de la lecture. Quand `Migrate` s'exécute, la valeur est
donc déjà définie, et `Enum.IsDefined` toujours vrai.

Sans conséquence pour la qualité, dont le repli et la cible coïncident. Avec
conséquence pour le zoom : le repli disait « normal » quand la migration visait
« proche ». Un fichier portant `Closest` retombait au réglage d'origine.

Prouvé avant d'être corrigé, par un test sur le fichier qui a réellement coûté
la configuration le 30 août : `Expected: Close, Actual: Normal`.

Le repli porte désormais la décision, puisque c'est lui qui décide, et les deux
migrations mortes sont retirées plutôt que laissées à faire croire qu'elles
agissent. Un commentaire dit à leur place pourquoi il n'y a rien à faire là.

**Vérifié sur le vrai fichier**, par `build/sonde-reglages` :

| | Avant | Après |
|:--|:--|:--|
| Schéma | 8 | 9 |
| Zoom | `Closest` | `Close` |
| Qualité | `Maximum` | `Maximum` |
| Instances | 2 | 2 |
| Raccourcis | 10 | 10 |
| Quarantaine | | aucune |

La sonde existe parce que ce fichier ne peut pas entrer au dépôt : il porte des
identifiants d'appareil, et rien de tout cela n'a à figurer dans un test. Elle
travaille sur une copie, l'original n'étant jamais touché.

## D63 - L'échelle de qualité allait à l'envers

Le débit vidéo était fixé par palier, la définition et la cadence variaient. La
mesure qui compte est le bit par pixel et par image, parce que c'est ce qu'un
encodeur reçoit vraiment :

| Palier | Définition | Cadence | Débit | bpp |
|:--|:--|--:|--:|--:|
| Basse | 1280x720 | 30 | 2500 kb/s | 0,090 |
| Moyenne | 1920x1080 | 60 | 6000 kb/s | 0,048 |
| Maximale | 3840x2160 | 120 | 16000 kb/s | **0,016** |

Du bas en haut, la définition et la cadence étaient multipliées par quinze, le
débit par six. **Le palier « maximale » recevait cinq fois et demie moins de
bits par pixel que le palier « basse »**, et rendait donc, en mouvement, une
image plus grossière que le palier léger. C'est l'inverse de ce qu'il promet.

La référence pour du H.264 de bonne facture tourne autour de 0,10 bpp à toute
définition : YouTube demande 12 Mb/s en 1080p60, 24 en 1440p60, 53 en 2160p60,
soit 0,096, 0,108 et 0,106.

**Le débit se calcule donc, au lieu d'être fixé** : tant de bits par pixel et
par image, appliqués à la définition et à la cadence réellement retenues. Cela
corrige du même coup une seconde incohérence, à l'intérieur d'un palier : la
définition suit la taille de la fenêtre, si bien qu'un débit fixe servait
grassement une petite fenêtre et affamait une grande.

**Trois mesures ont décidé des nombres**, et aucune n'était devinable :

- **Le jeu rend trente-huit images par seconde** (`dumpsys gfxinfo`, deux
  comptes, deux surfaces). La cadence maximale descend donc de 120 à 60 : les
  cent vingt ne servaient qu'à diviser par deux les bits accordés à chaque image
  qui existe vraiment.

  > **Corrigé par D194.** Mesure fausse : ce compteur surcompte, et un compte
  > en marche rend une centaine d'images.

- **Le téléphone a un encodeur matériel H.264 et un H.265**, AV1 en logiciel
  seulement. Le H.265 vaudrait environ 40 % de débit en moins à qualité égale :
  c'est le prochain levier, et la plomberie existe déjà, `ScrcpyOptions.VideoCodec`
  n'attendant qu'un appelant. Il n'est pas activé ici, faute d'avoir mesuré ce
  que coûte son décodage sur un poste modeste, ce qui est précisément la
  clientèle du palier bas.
- **La liaison est le vrai plafond.** Le téléphone est en Wi-Fi 2,4 GHz, norme
  11n, lien annoncé à 144 Mb/s, dont on tire la moitié en pratique. Deux comptes
  ouverts, ce sont deux flux : demander cinquante mégabits par session ne
  donnerait pas une image magnifique mais des pertes et des saccades. D'où un
  plafond par palier, 4, 12 et 25 Mb/s, soit 50 Mb/s au plus pour deux comptes.

**Vérifié sur le téléphone**, à définition et fenêtre identiques :

| | Avant | Après |
|:--|:--|:--|
| Moyenne, 1920x1080 | 6000 kb/s, 0,048 bpp | **11197 kb/s, 0,090 bpp** |
| Maximale, 2880x1620 | 16000 kb/s à 120 ips, 0,029 bpp | **25000 kb/s à 60 ips, 0,089 bpp** |

Trois fois plus de bits par image au palier maximal, et la cadence rendue par le
jeu ne bouge pas : trente-huit à quarante-deux images par seconde avant comme
après.

**Le palier léger allège les pixels, pas leur finesse.** Un quart des pixels et
la moitié de la cadence, mais des bits par pixel du même ordre : brider ceux-là
donnerait du flou sans soulager ni le téléphone ni le poste, dont la charge tient
à la définition et à la cadence. C'est la règle qu'un test énonce désormais.
\n

## D64 - Les pages de succès ne sont pas vides, et l'échec de chargement se dit déjà

Signalé : cliquer un succès depuis les quêtes mènerait à une page vide.

**Ce que c'est.** Sept articles du site, rangés parmi les quêtes, portent un
titre commençant par `[Succès]` : « Des trucs sans intérêt », « Donjons
avancés », « Intérimaire frigostien », et quatre autres. Ce sont de vraies
pages, et ce sont les seules choses nommées « succès » sur lesquelles un clic
navigue quelque part.

**Mesuré sur les sept**, après application du cadrage tel que la fenêtre
l'applique :

| Page | Texte conservé | Images | Paragraphes |
|:--|--:|--:|--:|
| Des trucs sans intérêt | 368 | 18 | 11 |
| Donjons avancés | 2999 | 25 | 22 |
| Donjons trois point cinq | 2079 | 17 | 16 |
| Intérimaire frigostien | 1158 | 0 | 28 |
| Première édition de donjons | 2497 | 22 | 20 |
| La tornade des donjons | 2582 | 22 | 19 |
| Le siège des donjons | 1984 | 18 | 16 |

Aucune n'est vide, et deux ont été ouvertes dans l'application pour le voir. La
plus maigre en texte, « Des trucs sans intérêt », tient sept mille deux cent
trente-cinq pixels de haut : c'est une page d'images.

**Ce qui reste sans effet, en revanche** : la ligne bleue à étoile qui coiffe
les quêtes d'un succès, « Bétapir (1) ». Elle est délibérément inerte, le
conteneur portant `IsEnabled` à faux, donc sans survol, sans curseur de main et
sans sélection. Vérifié au clic réel : rien ne bouge, rien ne se charge.

**Et l'échec de chargement était déjà traité.** On a cru devoir annoncer les
pannes, une fenêtre vide et muette se lisant comme un défaut de l'application.
Éprouvé en mettant au catalogue une adresse injoignable et en l'ouvrant : le
moteur pose sa propre page d'erreur, en français, avec un bouton pour réessayer.
Le message qu'on aurait ajouté n'aurait de toute façon jamais paru, la vue web
étant une fenêtre native qui se dessine au-dessus de tout élément WPF du même
châssis. La règle écrite pour l'occasion a donc été retirée plutôt que laissée
en place sans effet.

**Ce qui est gardé de l'enquête** : le journal disait « succès : false » sans
dire pourquoi. Il dit maintenant l'état rendu par le moteur, `ConnectionAborted`
dans l'essai. Si la page blanche revient, elle sera diagnosticable.

## D65 - Ajouter un compte plutôt qu'expliquer comment cloner

L'application expliquait, marque par marque, où trouver la fonction de clonage
du téléphone. Elle peut le faire elle-même.

> **Corrigé par D70.** La première commande était la mauvaise. Elle créait un
> utilisateur complet, incapable de porter une fenêtre pendant qu'un autre
> compte est ouvert. L'épreuve décrite ici s'était arrêtée à la création du
> profil, sans jamais y ouvrir le jeu.

**Trois commandes suffisent**, et elles ont été éprouvées sur le téléphone avant
d'écrire une ligne :

```
pm create-user <nom>                          -> Success: created user id 10
pm install-existing --user 10 <paquet>        -> Package installed for user: 10
am start-user 10                              -> Success: user started
```

Quinze secondes. Pas de racine, pas de téléchargement, pas de repaquetage :
`install-existing` rend au nouveau profil l'application **déjà présente**,
signée par son éditeur. C'est le mécanisme des comptes multiples d'Android,
celui-là même que l'espace secondaire de la surcouche emploie. Le profil naît en
revanche avec son propre espace de données, vide : le jeu y redemandera ses
ressources et la connexion, ce que la confirmation annonce.

**Ce que le reste de l'application savait déjà faire.** Le profil créé a été
découvert, listé et lancé sans qu'on touche à quoi que ce soit d'autre : toute
la chaîne, de `pm list users` à `am start --user`, ne supposait rien du nombre
de profils. Seule la création manquait.

**Deux défauts trouvés en le construisant, tous deux invisibles au code :**

- **Le registre n'est pas l'état vivant.** Le bouton refusait de travailler en
  annonçant « le téléphone n'est pas connecté » alors que la liste le montrait
  connecté, point vert compris : `IDeviceRegistry` garde le dernier état écrit,
  pas l'état courant. Il lit maintenant la découverte, comme le lancement.
- **ADB recolle les arguments, le téléphone les redécoupe.** `pm create-user
  Compte 3` a créé un profil nommé « Compte ». Les arguments ne sont pas
  transmis un par un : ADB les joint par des espaces et le shell de l'appareil
  les resépare. Le nom est donc cité, et `AndroidShell.Quote` porte la règle,
  apostrophe comprise.

**Limites, mesurées sur le téléphone de référence** : quatre profils en tout,
trois qui tournent à la fois. La place est vérifiée avant de créer, plutôt que
de laisser ADB rendre un refus que personne ne comprend. Et si la surcouche
interdit la création, le message dit où aller à la main : c'est le seul emploi
qui reste aux fiches de marque, dont la fenêtre d'aide est retirée.

**Reste ouvert** : un profil supprimé sur le téléphone garde sa ligne dans la
liste, l'entrée mémorisée survivant à la disparition du profil. Vu pendant les
essais, non corrigé.
\n

## D66 - Oublier un compte dont le profil n'existe plus

Une instance mémorisée survivait à tout, y compris à la suppression de son
profil Android. La liste gardait alors un compte qui n'existe nulle part, et
aucun bouton ne pouvait l'en retirer : seule la rupture d'association, qui
efface tout le téléphone, en venait à bout.

**Deux causes, et la seconde se cachait derrière la première.**

La fusion des instances n'enlève jamais rien, et c'est voulu : un téléphone
débranché doit garder ses lignes. Mais elle ne distinguait pas « ce profil a
disparu » de « on n'a pas pu regarder ».

Une fois cette distinction faite, la ligne restait pourtant. **Le balayage lisait
les profils depuis son cache**, rempli au premier appel et invalidé seulement par
nos propres créations. Un profil supprimé sur le téléphone restait donc connu
indéfiniment. La liste est relue à chaque balayage : la commande est légère au
regard du reste, qui interroge déjà les paquets de chaque profil.

**Ce sur quoi on se fie, et ce qu'on écarte.** Pas l'absence du jeu : les
journaux montrent que `pm list packages` échoue par moments, et une instance
serait oubliée sur un incident passager. La disparition du profil, elle, ne se
constate que sur une liste lue pour de bon, `IsFallback` servant de garde. Un
téléphone qui n'a pas répondu ne figure pas au relevé, et l'on ne conclut donc
rien de son absence.

**Vérifié sur le téléphone** : compte créé par le bouton, profil supprimé depuis
le téléphone, ligne partie au balayage suivant, avec sa trace au journal.
\n

## D67 - Les icônes réelles, la condition de D6 étant remplie

D6 refusait les icônes réelles d'applications et se terminait ainsi :

> À rouvrir si scrcpy publie les icônes, ou si **une extraction ciblée d'entrée
> d'APK devient possible sans transférer le fichier entier**.

C'est le cas, et le motif de D6 était faux pour ce jeu :

| Ce que D6 supposait | Ce que la mesure donne |
|:--|:--|
| Une archive « de plusieurs centaines de mégaoctets » | 14,6 Mo, et elle ne bouge pas |
| Un décodage de `resources.arsc` | Aucun : les icônes sont des PNG en clair, six densités |
| Un transfert du fichier | 51 018 octets, la seule entrée voulue |

Trois commandes, et l'archive reste sur le téléphone : `pm path` dit où elle
est, `unzip -l` dit ce qu'elle contient, `exec-out unzip -p` en tire l'entrée.
441 millisecondes, mesuré, une fois par appareil et par paquet.

**Le choix de l'entrée ne lit aucune ressource.** La convention d'Android nomme
cette image `ic_launcher`, et l'on prend la plus dense des matricielles. Les
morceaux d'une icône adaptative, `_foreground` et `_background`, sont écartés :
montrer l'un seul donnerait une image tronquée. Une application qui ne livre
qu'une icône adaptative en XML ne rend rien, et la liste reste celle d'avant.

**Un piège d'ADB, trouvé en le faisant.** `adb shell` fait passer la commande
par un shell, qui retire les citations. **`adb exec-out` remet les arguments
tels quels**, si bien qu'une apostrophe ajoutée devient une partie du nom de
fichier : citée, l'archive rendait « couldn't open ... : I/O error » ; nue, elle
rend ses cinquante et un kilooctets. La citation est donc appliquée au listage
et retirée de l'extraction, ce qui est aussi plus sûr, rien n'étant réinterprété.

**Ce que la règle du dépôt devient.** `AGENTS.md` interdisait « utiliser une
marque, un logo ou une ressource d'Ankama ». Elle interdit désormais de les
embarquer ou de les redistribuer, ce qui est le fond, et permet d'afficher
l'icône de l'application déjà installée sur l'appareil de l'utilisateur, lue à
l'exécution et gardée dans son cache. Rien n'entre dans le dépôt ni dans
l'exécutable.

**Ce qui reste vrai de D6** : scrcpy ne publie toujours pas les icônes, et aucun
assistant n'est installé sur le téléphone.
\n

## D68 - Le premier lancement va droit aux appareils

Une fenêtre à part accueillait le premier lancement. Elle refaisait ce que le
panneau fait déjà, en moins bien, et la refermer arrêtait l'application.

**Ce qu'elle avait de plus, et ce que ça valait** : une case « ouvrir au
démarrage » par instance, et l'état du téléphone en toutes lettres. La seconde
est reprise dans le panneau, où elle manquait au premier lancement, quand une
pastille de couleur ne dit pas ce qu'elle reproche. La première ne manque pas :
l'ensemble de démarrage est tenu par l'usage, ouvrir une instance l'y met et le
bouton fermer l'en retire, ce que dit [D22](#d22---lensemble-de-démarrage-est-tenu-par-lusage).
Elle en était la troisième écriture, et elle n'existe plus.

**Ce qui la remplace** : le panneau s'ouvre sur l'onglet des appareils, et la
fenêtre d'association vient par-dessus quand aucun téléphone n'est connu. Rien
d'autre n'a de sens à ce moment-là.

L'ouverture de l'association est différée à l'inactivité du répartiteur : lancée
dans la foulée du démarrage, sa boucle modale retiendrait tout ce qui suit, dont
la reprise du suivi de quêtes et la recherche de mise à jour.

**Le premier lancement se reconnaît maintenant à un registre d'appareils vide**,
et non à une marque dans les réglages. C'est le fait qui compte, il se lit déjà,
et le drapeau `SetupCompleted` n'avait plus ni lecteur ni écrivain : il est
retiré. Le schéma ne bouge pas, un champ inconnu d'un ancien fichier étant
ignoré à la lecture.

## D69 - Le chemin de menu se montre, il ne se lit plus

**Premier dessin le 2026-09-02, refait le même jour : voir la fin de l'entrée.**

Les deux aides donnaient le chemin à suivre en une ligne : « Paramètres ›
Applications › Gérer les applications › DOFUS Touch › Économiseur de batterie ».
Juste, mais il faut le lire pour le comprendre, et on le relit à chaque étape.

Il est désormais dessiné : un petit écran par segment, cinq lignes de liste dont
une surlignée, le libellé dessous, un chevron entre deux. On y voit d'un coup
combien d'écrans traverser et où l'on va.

**Rien n'a été rédigé pour cela.** Les fiches de marque écrivent déjà leurs
chemins sous cette forme, et le découpage les lit. Une marque dont le chemin
change de libellé change de dessin sans qu'on y touche, et une marque nouvelle
est illustrée du seul fait d'exister.

**Dessiné dans l'application, et non produit en images.** Les libellés changent
d'une marque à l'autre, « Économiseur de batterie » chez Xiaomi contre
« Batterie » sur Android nu : une image figée ne peut pas les porter, il en
faudrait une par marque et par étape, à refaire à chaque retouche de texte. Le
dessin vectoriel suit le thème, reste net à toute résolution, et rien ne
s'ajoute au dépôt.

**La hauteur de la ligne surlignée est tirée du libellé**, et non au hasard :
l'illustration doit se redessiner à l'identique, sans quoi elle bougerait sous
les yeux de qui rouvre la fenêtre. Deux écrans voisins surlignés à la même
hauteur sont décalés, une suite de lignes alignées ayant l'air d'un dessin figé.
Le dernier écran ne porte pas de chevron : il n'y a rien après, et en tracer un
laisserait croire à une étape manquante.
\n

### Reprise : des écrans qui portent les vrais mots

Le premier dessin montrait des écrans de barres grises, une seule surlignée, et
le libellé **sous** l'écran. On y voyait qu'il y avait des étapes, pas ce qu'il
fallait chercher. Refait le jour même.

**Le découpage change de forme.** Un chemin de N segments donne N-1 écrans, et
non N : on est *dans* « Paramètres » et l'on y touche « Applications ». Le
dernier segment est la ligne du dernier écran, non un écran de plus qu'il
faudrait dessiner vide.

**Chaque écran porte les vrais mots** : une barre de titre avec le chevron de
retour et le nom de l'écran, puis quatre lignes dont celle qu'on touche, avec
son libellé exact sur fond d'accent. Les autres restent muettes : inventer le
reste du menu montrerait ce que la fiche de marque ne dit pas.

**Les libellés reviennent à la ligne au lieu d'être coupés.** Le premier essai
les tronquait, « À propos du téléphone,… », « Options pour les dévelo… », ce qui
ruinait l'objet même du dessin. La hauteur des lignes suit désormais le texte.

## D70 - Un compte doit être rattaché, pas complet

Le bouton « Ajouter un compte » livré en D65 créait un compte qui ne pouvait pas
servir. La commande retenue alors, `pm create-user <nom>`, fait un **utilisateur
Android complet**. Or un utilisateur complet ne peut pas afficher de fenêtre
pendant qu'un autre est au premier plan.

Rien dans D65 ne le disait, parce que la vérification s'était arrêtée à la
création du profil. Elle n'était jamais allée jusqu'à ouvrir une fenêtre dedans.

### Ce qu'Android répond quand on le lui demande

Android publie l'oracle en ligne de commande, et il tranche sans rien lancer :

```
cmd user is-visible-background-users-supported   -> false
cmd user is-user-visible --display 717 14        -> false   (utilisateur complet)
cmd user is-user-visible --display 718 15        -> true    (profil rattaché)
```

Mesuré sur un Xiaomi 23078PND5G sous Android 16, afficheur virtuel créé par
scrcpy.

### Pourquoi le code de sortie ne pouvait pas le voir

C'est le piège, et il vaut d'être écrit noir sur blanc :

| Profil | `am start -W` | `LaunchState` | Attente | Fenêtre |
|:--|:--|:--|--:|:--|
| Utilisateur complet 14 | `Status: ok` | `UNKNOWN (0)` | 69 917 ms | aucune |
| Profil rattaché 15 | `Status: ok` | `COLD` | 3 929 ms | le jeu |

**`am start` annonce un succès là où rien ne s'affichera jamais.** Il pend
jusqu'à ce que l'afficheur disparaisse, puis rend `ok`. Se fier à lui revient à
promettre une fenêtre qui ne viendra pas ; c'est exactement ce que faisait
l'application.

### Ce qui est retenu

`pm create-user --profileOf <principal> --managed <nom>`. Le profil est
**rattaché** au compte principal, donc visible dès que celui-ci l'est, sur
n'importe quel afficheur. Vérifié jusqu'à l'écran de connexion du jeu, capture à
l'appui.

L'identifiant du parent n'est pas câblé : il est pris sur le profil que le
téléphone déclare principal.

### Les plafonds, qui n'étaient pas ceux que l'application lisait

```
pm get-max-users                  -> Maximum supported users: 4
pm get-max-running-users          -> Maximum supported running users: 3
pm create-user --profileOf 0 --managed  (le second)
   -> Cannot add more profiles of type android.os.usertype.profile.MANAGED
      for user 0 (code 6)
```

Un profil géré par compte principal, un clone par compte principal. Soit **trois
fenêtres au maximum** sur ce téléphone : le principal, un clone, un profil géré.
L'application lisait `get-max-users` et croyait à quatre places. Elle annonce
désormais le vrai refus avant de le provoquer.

### Ce que devient Second Space

Il ne convient pas, et l'affirmation contraire d'AGENTS.md est corrigée. Second
Space est un utilisateur complet : il remplace l'écran au lieu de s'ouvrir à
côté. Les voies qui marchent sont les profils rattachés, ce que produisent les
applications dupliquées, le profil professionnel, Shelter et Island.

### Le mode pause, jamais lu jusqu'ici

`FLAG_QUIET_MODE` (0x80) n'apparaissait nulle part dans le dépôt. C'est
pourtant l'interrupteur du profil professionnel et **la fonction principale** de
Shelter et d'Island. Un profil en pause se liste comme les autres et ne lance
rien : le lancement échouait sans que rien n'explique pourquoi.

Le drapeau est lu, le profil écarté avant le lancement, et le message dit de le
rallumer sur le téléphone. L'application ne propose pas de le faire à sa place :
`cmd user set-quiet-mode` n'existe pas, vérifié.

### Ce qui reste déduit plutôt que mesuré

Le Dossier sécurisé de Samsung est un profil Knox, donc un profil rattaché : il
devrait relever de la voie qui marche. Faute d'appareil Samsung, ce n'est pas
vérifié, et un refus de permission y reste possible. C'est pourquoi ce refus est
désormais nommé pour ce qu'il est plutôt que traduit en « application absente ».

## D71 - Les réglages fins se replient, et le débit se juge

L'utilisateur voulait descendre plus bas que les trois paliers, et trois choses
absentes du panneau : le son du téléphone sur le PC, l'extinction de son écran,
la coupure de ses animations. Consigne : simple et complet.

### Un quatrième palier qui n'est pas un barreau

`Personnalisé` s'ajoute aux trois paliers mais ne prolonge pas leur échelle :
c'est une sortie de route. La règle des trois, qui existe parce que deux voisins
indiscernables ne font qu'hésiter, reste vraie pour le chemin ordinaire. Le test
qui la gardait a été récrit pour compter les paliers automatiques, non les
valeurs de l'énumération.

Le panneau reste replié tant qu'on ne choisit pas ce palier. C'est ce qui tient
la promesse de simplicité : quatre lignes de plus, visibles en permanence,
auraient chargé le panneau de ce que la plupart des gens n'ont pas à savoir.

**Le DPI n'y figure pas.** Il se règle déjà, plus bas, sous le nom de « distance
dans le jeu », qui dit ce qu'il fait au joueur plutôt que ce qu'il est. La
capture de référence l'appelait « DPI 320 (fin) » ; la formule actuelle est
meilleure, et l'afficher deux fois aurait fait deux réglages pour une chose.

**L'intervalle d'image-clé est écarté**, seul des cinq de la référence dont
l'effet ne se voit pas en usage ordinaire. Le codec, lui, s'ajoute : il fait
bien davantage pour l'image et s'explique en trois mots.

### La couture, qui évitait de toucher au lanceur

`GameLauncher` ne tient pas le palier mais un `QualityProfile`, et tout passe par
cet objet : le débit y est recalculé à chaque taille de fenêtre retenue. Il a
donc suffi de faire porter au profil les valeurs choisies. Une seule ligne du
lanceur change.

### Le débit ne se règle pas en mégabits, et c'est le point

Le premier jet copiait l'application de référence : une ligne « Débit » en
mégabits, rendue telle quelle par un `FixedKbps` qui court-circuitait le calcul.
C'était défaire une leçon que ce code avait déjà apprise, et qui est écrite deux
lignes au-dessus de l'endroit où le raccord a été fait :

> Le débit s'en déduit aussi, et pour la même raison : un débit fixe servait
> grassement une petite fenêtre et affamait une grande.

La définition de l'afficheur suit ici la taille de la fenêtre. Un débit absolu
n'y a pas de sens. La ligne est donc devenue **Finesse d'image**, en bits par
pixel, qui est déjà l'unité des trois paliers et garde son sens à toute taille.

Le plafond reste, et c'est celui du palier le plus haut. Il ne protège pas de
l'utilisateur mais de la liaison.

### Ce que la liaison encaisse, et qui n'existe pas chez un miroir simple

L'application de référence pilote un seul miroir. DT Hub ouvre plusieurs
fenêtres sur **un seul téléphone et une seule liaison**. Juger un flux isolé
dirait « confortable » pendant que le téléphone s'étrangle : trois comptes à
vingt-cinq mégabits en demandent soixante-quinze, là où l'appareil de référence
en rend une soixantaine en Wi-Fi 4 sur 2,4 GHz.

D'où la seconde ligne, sous le verdict :

> au plus 11,2 Mb/s par fenêtre, 22,4 Mb/s à 2 comptes

Le compte est celui du téléphone le plus chargé, non le total tous appareils
confondus : c'est sa liaison qui cède la première. Il se rafraîchit à chaque
ouverture et fermeture de fenêtre, faute de quoi la ligne annonçait le coût
d'une seule alors que deux tournaient, et justement au moment où elle sert.

### « Définition » devient « Définition max. »

Le libellé mentait. La définition retenue suit la taille de la fenêtre ; la
liste ne fixe qu'un plafond. Mesuré : plafond à 2160, fenêtre à 80 % d'un écran
4K, afficheur réellement créé en **2880 x 1620**. Chez le miroir de référence la
résolution est la résolution ; ici non, et le mot doit le dire.

### Le verdict en bits par pixel

Quatre nombres nus ne se jugent pas. Seize mégabits sont généreux en 720p et
misérables en 2160p, et c'est exactement l'erreur dans laquelle ce projet est
tombé : les paliers avaient le débit à l'envers, « maximale » recevant cinq fois
et demie moins de bits par pixel que « basse ». Chaque nombre pris isolément
semblait pourtant raisonnable.

D'où cette ligne, sous les quatre réglages :

> 0,096 bit par pixel et par image, confortable

Les seuils viennent des références publiées par YouTube pour du H.264 de bonne
facture, toutes autour de 0,10. Le codec entre dans le calcul : H.265 demande
environ un tiers de bits en moins à qualité égale, et sans en tenir compte le
verdict aurait puni celui qui vient d'améliorer son réglage.

### Deux codecs, parce que le téléphone n'en encode que deux

```
scrcpy --list-encoders
--video-codec=h264  c2.mtk.avc.encoder      (hw) [vendor]
--video-codec=h265  c2.mtk.hevc.encoder     (hw) [vendor]
--video-codec=av1   c2.android.av1.encoder  (sw)
--video-codec=vp8   c2.android.vp8.encoder  (sw)
```

AV1 n'a qu'un encodeur logiciel. Le proposer serait un piège : l'encoder ainsi à
soixante images par seconde coûte bien plus qu'il ne rend. Beaucoup d'interfaces
scrcpy l'offrent quand même. Vérifié après coup, `--video-codec=h265` prend bien
`c2.mtk.hevc.encoder`.

### Le son est celui du téléphone, pas du compte

Android ne sait pas isoler le son d'une application. Avec trois fenêtres sur un
téléphone, l'activer partout donnerait trois fois le même flux, c'est-à-dire un
écho. Une seule session par appareil le porte donc, la première ouverte, et la
règle se déduit de l'état déjà connu : une session est-elle déjà ouverte sur ce
téléphone ?

Relevé sur les lignes de commande, deux comptes ouverts :

```
session 1 : --turn-screen-off --video-codec=h264
session 2 : --no-audio --turn-screen-off --video-codec=h264
```

### Les animations, seul réglage qui laisse une trace

Ce ne sont pas des options de session mais trois valeurs globales d'Android,
écrites par ADB, qui survivent à la fermeture de DT Hub. D'où la règle : **on
relit avant d'écrire**, on garde ce qu'on a trouvé, et on le rend. Supposer que
tout valait 1 remettrait à 1 le téléphone de qui les avait réglées autrement.

La restauration est dans le `finally` de la fermeture et sans jeton
d'annulation : rendre au téléphone ce qu'on lui a pris ne doit dépendre ni de la
réussite de la fermeture, ni de la patience de qui a demandé l'arrêt.

Aucune bascule ADB n'existe pour le mode pause d'un profil, mais l'écriture des
échelles d'animation, elle, passe : vérifié, et la relecture rend bien 0.0 puis
1.0 après fermeture.

**Ce qui n'est pas garanti est dit.** Une fin brutale de l'application laisse les
animations coupées. L'infobulle l'annonce, et dit où les rétablir, plutôt que de
promettre ce qui ne peut pas l'être. Le gain est par ailleurs modeste sur un
afficheur qui ne porte que le jeu : ces animations sont celles du système.

### Un travers d'interface, corrigé

Les listes déroulantes affichaient `IntChoice { Label = 1920 x 1080, ... }` :
`DisplayMemberPath` ne prend pas avec le gabarit de sélection du thème. Un
`ItemTemplate` explicite règle l'affichage de la liste et celui de la valeur
choisie.

### Reprise : les réglages fins sortent de la carte

Dépliés sous les paliers, les quatre réglages faisaient gagner deux cents pixels
à la carte et repoussaient tout ce qui suit. Choisir un palier changeait la
géométrie du panneau, ce qui est exactement ce qu'un choix de palier ne doit pas
faire.

Ils vivent maintenant dans une bulle, ouverte par un rouage qui ne paraît qu'au
palier personnalisé. Une bulle ne prend aucune place dans la mise en page :
mesuré, l'intertitre « Distance dans le jeu » tombe au même pixel que le palier
choisi soit « Moyenne » ou « Personnalisé ».

Le rouage est dessiné, non emprunté : sa géométrie est calculée, huit dents,
rayon extérieur 8,4 et intérieur 6, trou de 2,9, dans une boîte de vingt. La
fiche du projet interdit d'embarquer une ressource tierce, et une icône de jeu
d'icônes en serait une.

**« Maximale » devient « Haute ».** Le nom avait été retiré en version 8 quand ce
palier-là avait disparu ; il désigne maintenant le plus haut des trois, qui reste
le même. L'énumération, elle, garde `Maximum` : renommer une valeur enregistrée
n'apporterait rien et casserait les fichiers existants.

**Les libellés du téléphone perdent leur répétition.** « Son du téléphone sur le
PC », « Éteindre l'écran du téléphone », « Couper les animations du téléphone »
disaient trois fois ce que l'intertitre disait déjà. Ils deviennent « Son renvoyé
sur le PC », « Écran éteint », « Animations coupées ».

**Un garde-fou manquant.** `OnUpdatesAutomaticChanged` était le seul gestionnaire
de réglage sans le test de chargement : lire les préférences réécrivait aussitôt
le fichier avec ce qu'on venait d'y trouver. Sans conséquence visible, mais c'est
une écriture pour rien à chaque ouverture du panneau.

### Le nom du jeu, là où il lève une ambiguïté

L'application est faite pour un jeu et ne le disait qu'à son titre de fenêtre.
Elle le dit maintenant à trois endroits : sur la ligne du produit dans l'en-tête,
où il ne coûte aucune hauteur et se voit sur les trois onglets ; sur les fenêtres
« de jeu », qui se distinguent ainsi du panneau lui-même ; et au-dessus de la
liste des comptes, qui sont bien des installations du jeu.

Nommer n'est pas embarquer : la fiche interdit d'inclure une marque, un logo ou
une ressource d'Ankama, ce qui vise les fichiers, non le mot. Le titre de
l'assemblage le nomme déjà, et la mention « projet indépendant, sans lien avec
Ankama » reste sous les yeux.

**Il n'est pas mis dans la section « Sur le téléphone », et c'est délibéré.**
Les trois interrupteurs y auraient été faux :

| Interrupteur | Ce qu'il touche vraiment |
|:--|:--|
| Son renvoyé sur le PC | le son de l'appareil entier, Android ne sachant pas l'isoler |
| Écran éteint | la dalle du téléphone |
| Animations coupées | les trois échelles globales d'Android |

Écrire « son de DOFUS Touch » aurait promis une isolation qui n'existe pas, et
masqué justement ce que l'infobulle explique : toutes les applications du
téléphone s'entendent ensemble.

### Le rouage remonte sur la ligne du titre

Placé après les paliers, il retombait seul à la ligne suivante et faisait gagner
une rangée à la carte. Sur la ligne de l'intertitre, aligné à droite, il tient
dans la hauteur que celui-ci occupe déjà : mesuré, l'intertitre « Distance dans
le jeu » ne bouge pas d'un pixel selon le palier coché.

### « Écran éteint » disait trop peu

Raccourci de « Éteindre l'écran du téléphone » à « Écran éteint » pour ôter une
répétition, le libellé a été compris comme parlant des fenêtres de jeu. Il
redevient « Écran du téléphone éteint » : la répétition coûtait moins cher que
l'ambiguïté.

Deux vérifications que la question a provoquées, et qui manquaient :

**L'image survit.** Ce qui était écrit dans l'infobulle sans avoir été prouvé
l'est maintenant : afficheur virtuel, `--turn-screen-off`, jeu lancé, la fenêtre
montre l'écran de connexion complet pendant que `mWakefulness` vaut `Dozing`.

**Le gain est modeste, et l'infobulle le dit.** Sans l'option, la dalle passe
quand même en veille pendant la session : `--keep-active` ne la retient pas.
L'aide de scrcpy le décrit comme « garder l'écran allumé en simulant une
activité », et avec un afficheur virtuel cette activité porte sur cet afficheur,
non sur la dalle. L'option ne fait donc qu'éteindre **tout de suite** au lieu
d'attendre le délai de veille, ce qui compte sur un téléphone réglé pour rester
allumé longtemps, ou branché.

Le commentaire du constructeur d'arguments affirmait que les deux options ne se
contredisaient pas parce que « l'un empêche l'appareil de se mettre en veille,
l'autre éteint sa dalle ». C'était faux sur le premier point, et corrigé.

### Deux options retirées faute de rendre quelque chose

**Éteindre l'écran du téléphone.** Mesuré : sans l'option, la dalle passe quand
même en veille pendant la session. `--keep-active` ne la retient pas, son
activité simulée portant sur l'afficheur virtuel. L'option n'avançait donc que
l'extinction de quelques minutes.

**Couper les animations.** Quatre lancements alternés, temps rendu par
`am start -W` sur afficheur virtuel :

| Échelles | Temps de lancement |
|:--|--:|
| 1,0 | 690 ms, 588 ms |
| 0,0 | 633 ms, 604 ms |

L'écart entre deux essais au même réglage dépasse l'écart entre les deux
réglages : la coupure ne rend rien de mesurable. Elle coûtait en revanche une
mutation globale du téléphone, qui survit à un plantage de l'application, plus un
service de cent soixante lignes et ses tests.

La section « Sur le téléphone » n'ayant plus qu'une case, elle disparaît aussi :
la case rejoint les lignes isolées du bas. Le panneau y gagne une carte entière
de hauteur.

### Le son ne peut pas s'appeler « son du jeu »

La demande était « son du jeu renvoyé sur le PC ». Ce serait faux, et pas d'un
cheveu : Android ne sait pas isoler le son d'une application, et scrcpy capte la
sortie de l'appareil entier. Avec trois comptes ouverts, on entend les trois
mélangés, plus les notifications.

Le libellé promettrait donc une singularité qui n'existe pas, et masquerait ce
que l'infobulle explique. Il devient « Son du téléphone renvoyé sur le PC », qui
nomme la seule chose vraie.

### La définition, ce qu'elle rend et ce qu'elle ne rend pas

Signalé depuis l'usage : définition poussée au maximum, ça rame, et rien ne
change à l'écran. Deux mesures, même scène, débit calculé comme l'application le
ferait.

**Dans une fenêtre de 1428 de haut :**

| | 1920 × 1080 | 2560 × 1440 |
|:--|--:|--:|
| Débit demandé | 11 197 kb/s | 19 907 kb/s |
| Images par seconde | 19 à 28 | 13 à 33 |
| Écart moyen entre les deux images | | **0,63 sur 255** |
| Énergie de contours | 1,37 | 1,42 |

Soixante-dix-huit pour cent de débit pour un quart de pour cent d'image.

**Dans une fenêtre de 1800 de haut**, le même essai donne un écart de 3,14 sur
255 et une énergie de contours de 4,43 contre 5,03, soit treize pour cent de
plus. Le texte y est visiblement plus net.

**La première conclusion était donc trop générale**, et brider le palier « Haute »
à 1080, ce qui avait été envisagé, aurait ramolli les grandes fenêtres. La règle
juste est que la définition doit suivre la taille des fenêtres, ce que
`DisplayLadder` fait déjà.

### Le piège était ailleurs, et il est invisible

`DisplayLadder.Choose` retient **le premier palier au-dessus de la fenêtre**,
puis le plafond de qualité ne fait que le rabaisser. Un plafond au-delà de la
taille des fenêtres ne demande donc rien de plus : 2160 et 1440 donnent le même
afficheur dans une fenêtre de 1428.

Rien ne le disait. On croyait monter en finesse, on ne montait rien, et l'on
pouvait payer le double de débit en s'arrêtant à un palier intermédiaire. D'où la
troisième ligne du panneau, qui lit la définition sur la ligne de commande de la
session en cours, seul témoin qui ne puisse pas mentir, et annonce quand le
plafond est sans effet.

### Ce que valent les quatre réglages fins

| Réglage | Verdict |
|:--|:--|
| Finesse d'image | agit directement sur l'image et le débit |
| Codec vidéo | H.265 rend mieux à débit égal, encodeur matériel |
| Définition max. | agit, mais seulement jusqu'à la taille des fenêtres |
| Cadence | le jeu rend 19 à 33 images ici : 45 et 60 se valent |

## D72 - Des sessions nommées, posées au-dessus de l'ensemble de démarrage

Ouvrir tantôt deux comptes, tantôt un seul, demandait de refaire le geste à
chaque fois. Il fallait pouvoir retenir des ensembles nommés, et en désigner un
pour le démarrage.

### Ce qui a décidé de la forme

Le lancement ne filtre que sur un drapeau, `LaunchEnabledAsync` faisant
`instances.Where(i => i.IsEnabled)`. Une session peut donc se poser **au-dessus**
sans toucher au lancement : l'appliquer, c'est écrire `IsEnabled`. Rien du chemin
d'ouverture n'a changé.

**Il n'y a plus de cases à cocher**, et c'est une décision antérieure du projet,
D-e96e931 : « les cases à cocher quittent le configurateur ». Une session ne peut
donc pas être « les comptes cochés ». C'est ce qui lui donne sa forme : elle
retient **les comptes ouverts**, ce que le mot session dit déjà.

Et comme l'ensemble de démarrage dérive tout seul, un lancement réussi y ajoutant
les comptes ouverts et le bouton « fermer » les en retirant, une session doit
être une liste à part. Déduite à la volée, elle se serait réécrite d'elle-même et
n'aurait rien retenu.

### Choisir ouvre pour de bon

Faute de cases, écrire seulement l'ensemble de démarrage ne montrerait rien à
l'écran : on cliquerait sans savoir s'il s'est passé quelque chose. Choisir une
session ferme donc ce qui n'en fait pas partie et ouvre ce qui manque, après une
confirmation quand des fenêtres sont ouvertes. Un clic dans une liste n'est pas
un consentement à fermer une partie en cours.

### Éprouvé sur le matériel

Les deux comptes ouverts et cochés, session « Solo XSpace » enregistrée puis
désignée pour le démarrage. Au redémarrage, le journal dit :

```
Session « Solo XSpace » retenue : 1 compte(s).
Lancement terminé : 1 fenêtre(s) ouverte(s), 0 problème(s).
```

Une seule fenêtre là où deux rouvraient : la session restreint bien le démarrage.

### Un effet de bord ramassé

La fenêtre de premier lancement supprimée en D68, `ShowSelection` n'avait plus
aucun consommateur : la propriété, sa colonne et sa case étaient du code mort que
personne n'avait vu partir. Retiré.

### Une saisie de texte, qui manquait

`IDialogService` ne savait qu'informer, avertir et faire confirmer. Nommer une
session demande une ligne de texte, d'où `PromptText` et une petite fenêtre
modale, sur le modèle de celle de l'appairage.

### Reprise : la ligne des sessions tient sur une seule

L'intertitre au-dessus et les commandes en dessous faisaient quatre-vingts
pixels de haut, pris sur la liste des comptes qui, elle, en a besoin. Tout
revient sur une ligne, et le bloc tombe à quarante-sept.

**L'intertitre disparaît, remplacé par une invite dans le champ vide.** Elle dit
ce que l'intertitre disait, et davantage : « Choisir une session » quand il y en
a, « Aucune session enregistrée » sinon. Un champ vide ne distinguait pas les
deux, et c'est justement la question qu'on se pose en le voyant. Elle se pose
par-dessus la liste et ne prend aucune place à elle.

Deux pièges rencontrés en chemin, tous deux visibles seulement à l'écran : le
style « Muted » autorise le retour à la ligne, si bien que l'invite gonflait la
liste d'une ligne entière ; et l'intertitre gardé en ligne volait à la liste la
largeur qui lui manquait ensuite pour afficher un nom de session.


### Reprise : un profil emporte l'état, pas seulement les comptes

La première forme ne retenait qu'une liste de comptes. Ce n'était pas la demande :
ouvrir un profil doit lancer certains comptes **à certaines positions et avec
certains réglages**. Le profil porte donc la géométrie de chaque fenêtre, la
qualité et sa personnalisation, la distance dans le jeu, l'ancrage et la taille.

**L'instantané se prend dans le document**, non en paramètres : la géométrie y
est déjà, relevée juste avant par `CaptureGeometriesAsync`, et les réglages y
vivent en permanence. Les passer de l'extérieur aurait ouvert la porte à un
profil qui retient autre chose que ce que l'écran montre.

**Un ordre qu'il ne faut pas inverser.** `CloseAllAsync` commence par relever la
géométrie des fenêtres ouvertes. Appliquer le profil avant de fermer aurait donc
fait écraser ses positions par celles qu'on ferme. L'ordre est : fermer,
appliquer, lancer. La première version faisait l'inverse.

**Un profil ne se met à jour que sur commande.** Déplacer une fenêtre ne le
modifie pas : il faut réenregistrer. C'est ce qui le distingue de l'ensemble de
démarrage, qui lui suit les gestes.

**La ligne quitte le flux.** Dépliée dans la page, elle prenait quarante-sept
pixels à la liste des comptes ; dans une fenêtre de 580 de haut, le second compte
s'en trouvait coupé. Elle passe derrière un bouton « Profils », sur la ligne du
bouton d'association qui avait de la place à droite. Vérifié à la capture : les
deux comptes tiennent désormais à l'écran.

Deux défauts trouvés en éprouvant, tous deux invisibles à la compilation :

- `QuietButton` cible `Button`. L'appliquer à un `ToggleButton` lève au
  chargement de la fenêtre, et l'application ne démarrait plus. Le bouton a
  maintenant son gabarit.
- Une liste déroulante nomme ses entrées d'après le type de l'objet : relevé à
  l'automatisation, elles s'appelaient toutes
  « DtHub.App.ViewModels.LaunchProfileRowViewModel ». Le gabarit d'affichage ne
  corrige pas ce nom-là, et c'est celui qu'un lecteur d'écran prononce. Corrigé
  par un `ToString`.

### Reprise : la liste est montrée, et choisir n'ouvre plus

Le champ replié cachait ce qu'on avait, et surtout **le choisir ouvrait le
profil pour de bon** : `OnSelectedProfileChanged` appelait l'ouverture, qui
ferme les fenêtres de jeu. Un clic d'exploration coûtait donc une partie en
cours, et la confirmation ne rattrapait qu'à moitié, arrivant après le geste.

La bulle montre désormais une ligne par profil, avec à droite de quoi l'ouvrir,
le désigner pour le démarrage et le supprimer. **Ouvrir est un geste à part**,
et la sélection n'existe plus : la liste peut se reconstruire à chaque balayage
sans rien déclencher, ce qui supprime du même coup le garde-fou qu'il fallait
tenir pour l'en empêcher. Le `ToString` du paragraphe précédent perd sa raison
d'être avec la liste déroulante ; il reste, sans coût, pour l'automatisation.

**« Créer » dit ce qu'il retient.** « Enregistrer » ne laissait rien deviner :
on croyait ne retenir que des comptes, et l'ouverture replaçait les fenêtres et
changeait la qualité. La fenêtre de saisie porte donc une phrase construite sur
l'état du moment, non une liste figée, pour qu'on y reconnaisse son propre
réglage. `PromptText` a gagné un texte explicatif et un libellé de bouton.

**Une mesure de largeur.** La bulle à 380 unités débordait de vingt-cinq pixels
sur la gauche de la fenêtre : à cent cinquante pour cent, le panneau ne fait que
360 unités de large. Ramenée à 340, elle s'aligne sur son bord droit.

## D73 - Un mode onglets, et ce que la sonde a permis d'affirmer

Loger plusieurs comptes dans un seul cadre, comme un navigateur, supposait de
ré-parenter des fenêtres SDL. Rien de tel n'avait jamais été fait ici, et la
faisabilité ne se lisait pas dans le code.

### La sonde d'abord, l'interface ensuite

Relevé sur une vraie session, avant d'écrire une ligne d'interface :

```
avant  : style 0x16CF0000  parent 0
apres  : parent 20252514  attendu 20252514  arrime: True
pointeur en 560,460 -> fenetre 9766672  cible: True
rendue : parent 0  style 0x16CF0000
```

La fenêtre devient fille, continue de rendre l'image, reçoit le pointeur selon
Windows lui-même, et ressort intacte. C'est ce qui a autorisé la suite.

La mesure du focus clavier a dû être abandonnée : `AttachThreadInput` et
`GetFocus`, joints à `SetParent`, forment la signature d'une injection de
frappes, et l'antivirus a bloqué le script entier. Ni exclusion ni désactivation.

### L'état d'origine est retenu, jamais recalculé

`Dock` mémorise style, parent et géométrie ; `Undock` les rend. Une fenêtre
rendue avec un style deviné ne se comporterait plus comme les autres.

### Trois pièges, tous invisibles à la compilation

**Le fil d'interface.** Créer le cadre depuis la chaîne asynchrone du lanceur
lève « le thread appelant doit être en mode STA ». Tout geste d'interface passe
désormais par le répartiteur.

**La surveillance périodique.** `Watch` appliquait `EnforceAspect` à toutes les
sessions, y compris logées : toutes les demi-secondes, elle défaisait la pose du
cadre et le jeu revenait se coller de travers. Deux implémentations de la pose
ont été essayées avant de comprendre que ce n'était pas la pose qui échouait,
mais quelqu'un qui l'annulait derrière.

**La densité.** Convertir soi-même les unités de WPF en pixels donnait faux sur
un écran à cent cinquante pour cent. La zone client est demandée à Windows.

### Ce que le cadre ne peut pas faire

Rien ne se dessine par-dessus le jeu : une fenêtre native se peint au-dessus de
tout élément WPF du même châssis, comme D33 le notait déjà. La barre d'onglets
est donc au-dessus de la zone de jeu, jamais dessus.

### Reprise : le cadre prend la forme du jeu, il ne la subit pas

scrcpy verrouille le rapport de ce qu'il rend. Une zone d'accueil d'une autre
forme lui laisse donc forcément une bande noire, et la première pose ne faisait
que la **répartir** de part et d'autre au lieu de la supprimer.

Le cadre adopte maintenant le rapport de l'afficheur à chaque
redimensionnement : sa hauteur vaut la largeur de la zone divisée par ce
rapport, plus l'encombrement du châssis. C'est le calcul que
`WindowManagerService.EnforceAspect` fait déjà pour les fenêtres libres, à la
barre d'onglets près. S'il n'y a plus de place en hauteur sur l'écran, c'est la
largeur qui cède : rogner encore la hauteur donnerait un cadre écrasé, et il
avait déjà été trouvé trop court une fois.

**Recréer l'afficheur à la taille exacte de la zone est écarté.** Ce serait le
seul moyen d'avoir des pixels justes plutôt qu'une image mise à l'échelle, mais
`--new-display` crée l'afficheur *et* y lance l'application : chaque
redimensionnement du cadre redémarrerait le jeu.

La conversion de coordonnées passe désormais par `PointToScreen` sur la zone
d'accueil et sur la fenêtre, dont la différence donne l'origine en pixels dans
la zone client. Le calcul précédent additionnait une hauteur d'onglets en
unités de WPF et une marge déjà mise à l'échelle ; il tombait juste par
coïncidence à cent cinquante pour cent.

### Reprise : un onglet ne survit pas à sa session

Rien ne retirait l'onglet quand la session fermait. Le cadre croyait donc le
compte encore logé, `Attach` refusait de le reloger, et rouvrir un profil
faisait reparaître la fenêtre **libre, par-dessus le cadre**, barre de titre
comprise. Le défaut ne se voyait qu'au deuxième lancement.

Les fermetures voulues détachent maintenant l'onglet elles-mêmes, sans attendre
l'entretien périodique : l'ouverture d'un profil enchaîne fermeture et
relancement dans la même chaîne, et un rendez-vous toutes les demi-secondes
arriverait trop tard. `Watch` garde un filet, `KeepOnly`, pour les sessions qui
meurent sans passer par nous : fenêtre fermée à la main, téléphone débranché.

Le cadre se referme quand son dernier onglet le quitte. Un cadre vide n'a rien
à montrer et ne dit pas ce qu'il attend ; sa position n'étant pas retenue, le
rouvrir ne coûte rien.

### Le glissement des onglets, éprouvé

Le glissement était écrit mais jamais éprouvé. Il l'a été, et il marche du
premier coup : glisser « Principal » sur la moitié droite de « XSpace » range
les onglets dans l'ordre XSpace, Principal, et la liste des comptes suit, le
champ `order` du document passant à 0 et 1.

Le premier essai avait pourtant conclu à une panne. La sonde était en cause :
son `Add-Type` avait échoué sur un fichier temporaire refusé, le type appelé
ensuite n'était pas celui qu'elle croyait, et aucun mouvement de souris
n'atteignait la fenêtre. **Un outil de mesure muet vaut un faux négatif** : la
sonde dit maintenant ce qu'elle fait, et l'appelant relance quand elle échoue.

### Reprise : le geste se voit, et le cadre s'attrape par tous les bords

Le glissement marchait mais ne montrait rien. On lâchait à l'aveugle : rien ne
disait de quel côté le dépôt tomberait, et viser à côté d'un onglet ne faisait
rien sans dire pourquoi. Trois corrections, toutes visibles à l'écran :

- **Un trait d'accent** paraît à gauche ou à droite de l'onglet survolé. Les
  deux gouttières qui le portent sont là en permanence, même vides : les faire
  apparaître au survol décalait toute la barre de trois pixels au moment précis
  où l'on vise.
- **La barre entière reçoit le dépôt**, et pas seulement les onglets : lâcher
  après le dernier range en fin de liste.
- **L'onglet part à l'instant où on lâche.** Il attendait le retour de
  l'enregistrement, et le geste paraissait n'avoir rien fait pendant ce trajet.
- Le seuil de glissement ne regarde plus que l'écart horizontal : la barre est
  horizontale, et le tremblement vertical d'un simple clic partait en glissement.

**Le redimensionnement passe par WM_SIZING.** Le cadre gardait sa forme en se
corrigeant après coup, ce qui rendait le bord du bas inerte : la hauteur était
aussitôt recalculée depuis la largeur, et la fenêtre paraissait résister à la
souris. Windows demande sa taille à la fenêtre pendant l'étirement, bord par
bord ; y répondre laisse attraper le cadre par n'importe quel bord, comme une
fenêtre de jeu libre. Tirer un côté commande la hauteur, tirer le haut ou le bas
commande la largeur, et le bord opposé à celui qu'on tire ne bouge pas, sans quoi
la fenêtre glisserait sous la souris au lieu de s'étirer.

La règle est sortie de la fenêtre, dans `AspectSizing` : c'est un calcul, et un
calcul se vérifie sans ouvrir d'interface. Sept épreuves le tiennent, dont une
qui balaie les huit bords et vérifie que la zone de jeu garde son rapport.

### Reprise : ce qu'un profil doit retenir de plus

Trois manques, cherchés en relisant le document de réglages ligne à ligne :

- **Le son du jeu renvoyé sur le PC** et **le presse-papiers partagé**. On ne
  joue pas de la même façon avec et sans le son.
- **La place du cadre à onglets.** Les positions retenues pour chaque compte ne
  disent rien du cadre : une fenêtre logée n'a plus de place à elle. Un profil en
  onglets rouvrait donc son cadre là où Windows voulait bien le mettre. Elle
  n'est retenue que si le profil loge quelque chose, faute de quoi ouvrir un
  profil sans onglets déplacerait le cadre d'un autre.

Le reste du document a été écarté à dessein : les paliers de taille, le paquet du
jeu et les raccourcis sont des préférences générales, pas l'état d'une séance ;
la définition et la densité de l'afficheur virtuel se déduisent à l'ouverture de
la taille de la fenêtre et de la distance.

**Un défaut trouvé au passage.** Le relevé des géométries prenait aussi les
fenêtres logées, dont le rectangle est celui qu'elles occupent dans le cadre. Les
sortir des onglets les faisait reparaître au milieu de l'écran. Elles en sont
maintenant écartées.

### La souris de l'utilisateur n'est pas la nôtre

Le glissement n'a pas pu être remesuré tout de suite : l'utilisateur était revenu
à sa machine, Firefox au premier plan, et les clics injectés se perdaient. Le
diagnostic a coûté plusieurs essais avant que la fenêtre de premier plan ne le
dise. **Vérifier qui tient la souris avant de conclure à une panne**, et ne pas
la lui disputer.

### Reprise : le clavier n'était jamais arrivé

Dans le cadre, on ne pouvait ni écrire ni coller. C'est le même défaut vu deux
fois : dans scrcpy, le collage **est** une frappe.

Le relevé plus haut disait pourtant vrai, et disait aussi ce qui manquait :
« la fenêtre devient fille, continue de rendre l'image, reçoit le pointeur selon
Windows lui-même ». L'image et la souris, jamais le clavier. Le contrat
d'`IWindowController` ne promettait que le pointeur, et la mesure qui aurait
montré le trou avait dû être abandonnée.

**Elle a été refaite, et le refus d'alors était bien réel.** Le même relevé, en
lecture seule, sans rien attacher ni déplacer, se fait encore bloquer : « Ce
script dont le contenu est malveillant a été bloqué par votre logiciel
antivirus. » Ce n'est donc pas la combinaison de fonctions qui déplaît, c'est le
**script** PowerShell, qu'AMSI analyse avant de le laisser courir. Compilée, la
même lecture passe sans un mot. D'où `build/sonde-focus`, en lecture seule et
qui doit le rester : `GetGUIThreadInfo` et de quoi nommer les fenêtres, rien
d'autre.

**Ce qu'elle a montré renverse le diagnostic.** L'hypothèse était qu'il fallait
joindre les files d'entrée par `AttachThreadInput`, la documentation exigeant
que la fenêtre soit « attached to the calling thread's message queue » pour que
`SetFocus` la prenne. La mesure dit que le travail est déjà fait :

| Mode | Fil de scrcpy | Focus qu'il déclare |
| :-- | :-- | :-- |
| Fenêtres libres | 26368, 19296 | aucun, chacun chez soi |
| Onglets | 20536, 23364 | la fenêtre WPF de DT Hub, la même pour les deux |

Les fils d'explorer, pris comme témoins dans le même relevé, déclarent leur
propre focus : la lecture est bien par fil, et ce n'est pas un artefact. Or rien
dans notre code n'avait attaché le fil 20536. **C'est `SetParent` qui joint les
files**, du seul fait qu'on loge une fenêtre chez un autre processus. Le clavier
était donc atteignable depuis le début ; il partait à la fenêtre WPF, faute
qu'on ait jamais désigné l'autre.

Le correctif tient en un appel, `SetFocus` sur la fenêtre logée, au changement
d'onglet et au retour d'activation. `AttachThreadInput` avait été écrit, puis
retiré : inutile ici, il remet l'état des touches à zéro à chaque appel, ce qui
perdrait le Ctrl d'un Ctrl+V en cours, et le défaire aurait coupé ce dont
l'arrimage dépend. Une hypothèse chassée par une mesure, et du code en moins.

Deux détails tiennent avec lui. Le retour d'activation redemande le focus une
seconde fois par le répartiteur : WPF rend le focus à son propre arbre en
traitant `WM_SETFOCUS`, qui arrive après l'événement d'activation. Et les
onglets sont devenus non focalisables, un clic dessus n'ayant aucune raison de
prendre le clavier au jeu.

### Reprise : deux écarts de plus entre les deux modes

**`Ctrl+Tab` ne faisait rien dans le cadre.** Le parcours au clavier passe par
`ManagedSessions`, qui écarte les comptes logés parce que les placements
automatiques n'ont rien à leur dire. Le clavier, lui, avait besoin d'eux : le
raccourci changeait de compte en fenêtres libres et restait muet en onglets.
Quand le cadre a le premier plan, il change d'onglet. La fenêtre au premier plan
reste le cadre même lorsque c'est le jeu qui tient le clavier, une fenêtre fille
ne pouvant jamais l'être.

**Rien n'interdisait de confisquer `Ctrl+C`.** `RegisterHotKey` vaut pour tout
le bureau : lier `Ctrl+V` à une action de DT Hub retirait le collage à
l'éditeur de texte, au navigateur et au jeu lui-même, dans les deux modes,
aussi longtemps que l'application tourne, et rien n'aurait relié le symptôme à
sa cause. `Ctrl+A`, `Ctrl+C`, `Ctrl+V` et `Ctrl+X` sont refusés, avec leur
propre motif : ce n'est pas Windows qui les réserve, c'est nous qui refusons de
les prendre. Les mêmes lettres restent libres sous un autre modificateur.

### Ce que le rendu en onglets coûte : rien de mesurable

Quatre relevés de trente secondes, deux comptes, même téléphone :

| Relevé | Fenêtre visible | Fenêtre cachée |
| :-- | --: | --: |
| Fenêtres libres | 8,8 % | 9,4 % |
| Onglets, 1 | 6,7 % | 6,5 % |
| Onglets, 2 | 7,9 % | 9,7 % |
| Onglets, 3 | 6,6 % | 6,9 % |

En pourcentage d'un cœur. **L'écart entre relevés d'un même mode vaut l'écart
entre les modes**, le coût de décodage suivant surtout ce qui bouge à l'écran :
il n'y a pas de différence de rendu à annoncer, et il n'y avait donc pas
d'optimisation à inventer.

Un chiffre tient debout, en revanche, les deux fenêtres étant mesurées en même
temps : **l'onglet caché coûte autant que le visible**, 1641x952 contre
2560x1334, moitié moins de pixels pour le même temps de processeur. Cacher une
fenêtre n'arrête pas son flux, et c'est voulu : revenir sur un onglet doit être
immédiat, et le jeu continue de tourner qu'on le regarde ou non.

### Reprise : le cadre est une fenêtre de jeu pour les commandes de géométrie

Les tailles, le plein écran, le replacement et le côte à côte passaient tous par
la liste des sessions rangeables, qui écarte les comptes logés. En onglets,
aucune de ces commandes ne faisait donc quoi que ce soit. Le cadre n'exposait
d'ailleurs rien : sa forme, son châssis et sa pose étaient tous privés.

Le cadre reçoit maintenant les cinq commandes. **Rien n'est jamais appliqué à la
fenêtre logée** : elle est fille du cadre, ses coordonnées sont celles de la zone
client et non de l'écran, l'énumération des fenêtres de premier niveau ne la voit
pas, et lui rendre une bordure lui donnerait une barre de titre à l'intérieur du
cadre. C'est le cadre qu'on dimensionne, et la fenêtre logée suit.

**Le partage de l'écran sort du service.** Le côte à côte doit répartir l'écran
entre les fenêtres libres et le cadre, qui n'est pas une session et ne peut donc
pas figurer dans la liste. Le calcul devient une fonction pure du noyau, employée
par les deux, et le service accepte de laisser la moitié droite libre quand c'est
le cadre qui l'occupe.

**Le plein écran du cadre partage le travail avec WPF.** Le style est retiré par
WPF, le rectangle posé par nous. Retirer les styles de bordure par Win32 mettrait
la fenêtre en désaccord avec son propre gestionnaire de zone non cliente, qui les
réécrit à la moindre occasion, et rendre un style supposé plutôt que celui d'avant
est la faute que `Undock` prend soin d'éviter. À l'inverse, laisser WPF poser la
géométrie par un état agrandi ne couvrirait pas la barre des tâches, là où le
plein écran des fenêtres libres prend les bornes entières de l'écran. L'état reste
donc `Normal`, et c'est pourquoi l'ajustement de forme doit renoncer sur le
drapeau de plein écran et non sur l'état de la fenêtre.

**Deux défauts trouvés en chemin.** La restauration de la place du cadre repose
la taille enregistrée une seconde fois par le répartiteur, pour encaisser un
changement de densité : elle passait donc **après** l'ajustement de forme du
premier onglet et l'écrasait. Le cadre gardait une forme qui ne correspondait à
aucun onglet, et la fenêtre logée était simplement recentrée avec ses bandes
noires. La reprise de forme est désormais mise en file derrière elle. Et la place
du cadre n'est plus enregistrée pendant le plein écran, faute de quoi il aurait
rouvert couvrant tout, sans plus rien qui dise d'où il venait.

**Les commandes sont sérialisées.** Elles arrivent du fil des raccourcis, sautent
sur celui de l'interface et écrivent les réglages en repassant. Deux Ctrl+5
rapprochés entrelaçaient deux entrées en plein écran, et le cadre perdait le
rectangle d'où il venait.


## D74 - Signaler une erreur au site, sans jamais parler à sa place

Les guides viennent de papycha.fr, et leurs pages portent en pied un formulaire
« Remonter une erreur ». On le lisait dans notre fenêtre sans pouvoir s'en
servir : le cadrage masque `footer.papycha-article-footer`, et le formulaire est
dedans.

### Ce que l'application remplit, et ce qu'elle ne remplit pas

**La zone et la quête, et rien d'autre.** Le formulaire demande où se trouve
l'erreur ; l'application y porte « Astrub › La découverte d'un destin », dans les
termes du site et dans la forme du fil d'Ariane de la fenêtre.

Elle y écrivait d'abord le rang de l'étape et le début du paragraphe :
« Étape 3 / 12 : « … » ». **Ce rang est une numérotation qui n'existe que chez
nous** : le site ne numérote pas ses paragraphes, et le repère ne désignait donc
rien pour qui reçoit le signalement.

**La description reste vide.** C'est ce que le lecteur a vu, et l'écrire pour lui
reviendrait à signaler quelque chose qu'il n'a pas dit. **Rien n'est envoyé** :
la fenêtre montre le formulaire du site, c'est le lecteur qui appuie. Le champ
anti-robot du site n'est pas touché, et le repère n'écrase pas une saisie en
cours.

Le champ du site accepte 250 caractères ; un nom de zone et un titre de quête
tiennent très en deçà, mais le repère est borné quand même, pour qu'une saisie ne
parte jamais tronquée par le navigateur.

### Le pont ne sert pas ici, il gêne

Le script de cadrage masque le pied d'article. Le signalement a donc le sien, qui
fait l'inverse : il déplie le `details`, remonte du bloc jusqu'au corps en
masquant à chaque étage tout ce qui n'est pas sur le chemin, et ne laisse que le
formulaire. **Masquer plutôt que retirer** : le nœud reste où le site l'a mis,
avec son jeton de sécurité et son champ de provenance, et rien de ce que le site
attend autour n'est cassé.

Trois défauts vus à l'écran, tous de mise en page : le fond photographique du
site passait derrière les champs, les champs débordaient par la droite parce
qu'ils sont taillés pour une colonne d'article, et deux barres de défilement
paraissaient côte à côte. Le style injecté règle les trois.

Le script rend « pret » ou « absent », et l'état est journalisé : une page sans
formulaire, ou un pied d'article que le site aurait changé, s'ouvre alors telle
quelle, et la fenêtre reprend un titre qui ne promet plus ce qu'elle ne montre
pas.

### Le bouton se voit, l'accès au navigateur passe en icône

Le pied de la fenêtre des guides porte le crédit du site, qu'on doit pouvoir
lire : c'est le nom de ceux dont on affiche le travail. Trois libellés écrits le
réduisaient à « Guide… » dans une fenêtre de 570 pixels.

Le signalement a d'abord été mis en drapeau seul, et il s'y confondait avec le
reste. Il porte maintenant son libellé et les couleurs de l'accent **au repos**,
non au seul survol : c'est le geste qu'on cherche dans cette barre. L'accès au
navigateur, lui, passe en icône : il est secondaire, et son infobulle le dit.

### Reprise : où le formulaire existe, et ce qu'on fait quand il n'existe pas

Relevé page par page plutôt que supposé :

| Page | Formulaire |
|:--|:--|
| Guide de quête, de donjon, de chemin, page de zone | oui |
| Accueil, « /quetes/ », « /donjons/ », « /raids/ », « /tanieres/ » | non |
| « /contact/ », « /mentions-legales/ » | non |

Le site n'a **pas de formulaire général** : sa page de contact renvoie vers le
serveur Discord de l'équipe. C'est donc elle le repli, et la fenêtre y descend
sur le texte, sa bannière occupant sinon la moitié d'une fenêtre étroite.

Le repli se décide à deux endroits. La vue-modèle sait déjà si la fenêtre montre
une rubrique ou un article : depuis une rubrique, on va droit au contact sans
ouvrir une page pour y constater l'absence. Et le script rend « absent » quand le
pied d'article n'a rien, ce qui rattrape un article sans formulaire ou un site
qui aurait changé.

### Le bouton d'envoi du site est invisible, et c'est chez eux

Sa feuille de style dit :

```css
.papycha-report__submit { background: currentColor; color: Canvas; }
```

`currentColor` vaut la couleur du texte de l'élément lui-même, c'est-à-dire
`Canvas` : le fond et le texte prennent donc la même couleur, et le bouton
disparaît. On lui rend les deux couleurs qu'il visait, dans le même vocabulaire
de couleurs système pour qu'il suive le thème clair ou sombre.

C'est une correction portée sur la page d'autrui, ce qu'on ne fait pas à la
légère. Elle se justifie ici : sans elle, la fenêtre montre un formulaire qu'on
ne peut pas envoyer.

### La zone de texte ne s'étire plus

La poignée de redimensionnement est retirée et la hauteur exprimée en unités de
fenêtre, entre deux bornes : le formulaire défile, il ne se redimensionne pas, et
il tient aussi bien sur un portable que sur un grand écran. Haute comme le site
la donne, la zone poussait le bouton d'envoi sous le bord inférieur.

## D75 - Choisir une étape, et non seulement avancer d'une

Le rang de l'étape n'était qu'un texte. Les deux flèches avançaient d'une étape
à la fois : sur un guide de treize étapes, revenir à la troisième demandait neuf
clics, et rien ne disait ce qu'on trouverait en chemin.

Le rang déplie donc la liste des étapes, chacune avec son numéro et son résumé,
celle où l'on est marquée. Le choix passe par `GoToStep`, déjà écrit pour les
flèches : la page se replace, et le bandeau suit.

**Un seul endroit pose les étapes.** Quatre chemins remettaient la liste à zéro
en écrivant chacun les deux mêmes lignes ; une cinquième ligne à tenir les aurait
fait diverger. `ResetSteps` les réunit, et le résumé d'une étape est écrit une
fois pour le bandeau et pour la liste, y compris la réserve du départ, dont la
première étape emprunte les métadonnées de la quête.


## D76 - Ce qui est compté comme étape doit en être

Le découpage en étapes avait été réglé sur des échantillons de seize à
cinquante-cinq guides. Le site en compte 782, et rien ne disait ce que la règle
attrapait ailleurs.

### L'audit passe par l'interface du site, pas par ses pages

`posts?categories=7&per_page=100&_fields=link,content` rend le contenu rendu de
cent articles par requête : **les 782 guides en huit requêtes**, là où les pages
complètes en auraient coûté 782 sur le site d'un bénévole. Et `content.rendered`
est exactement ce que la règle parcourt, l'intérieur de `.entry-content`,
bandeau d'intro compris. Vérifié avant de s'y fier.

Relevé de départ : 777 guides en mode paragraphe, 5 en mode sections, **3 293
étapes-paragraphes**, 3 guides sans aucune étape.

### L'encart n'était pas compté, il était affiché

C'est un `dl.pqa-quest-intro__taxonomies`, petit-enfant du contenu ; la règle
n'examine que les enfants directs de balise `p`. Il n'a donc jamais été une
étape.

Mais l'étape de départ est ancrée en haut du contenu, et ce bloc était **le seul
morceau du bandeau d'intro que la fenêtre des quêtes ne masquait pas** :
`__facts` et `__start` l'étaient pour les deux fenêtres, `__requirements` pour
celle des quêtes, et la taxonomie avait été oubliée. C'est donc elle qu'on voyait
en étape 1.

Le bandeau y passe maintenant en entier, `section.pqa-quest-intro`, et non enfant
par enfant : relevé sur cent guides, la section n'a que quatre enfants directs
possibles et trois étaient déjà masqués. Une liste d'enfants laisserait passer le
prochain que le site ajoutera ; la mesure en a d'ailleurs trouvé un cinquième,
`__rewards`, sur un guide.

Masquer ne retire rien du document : le pont continue de lire le bloc de départ
et de poster le bandeau à la fenêtre.

### Trois familles retirées, trois écartées

Chaque règle candidate a été mesurée sur les 782 guides, et **chaque étape
qu'elle retirait a été relue une à une**.

| Règle | Retire | Verdict |
|:--|--:|:--|
| Le garde des sujets vaut aussi pour les irréguliers | 7 | retenue, sept récits |
| L'annonce du départ sans consigne propre | 30 | retenue, trente redites du bandeau |
| L'encart « Important : » | 4 | retenue, même famille que « Attention : » |
| Les pronoms objets gardent aussi | +31 | **écartée** |
| Refuser une puce ou une minuscule en tête | 2 | **écartée** |
| Retirer la branche « couleur » | 3 | **écartée** |

Les trois retenues retirent 41 étapes sur 3 293, en ajoutent zéro, et laissent
le nombre de guides sans étape inchangé.

**Les trois écartées le sont pour une seule raison : elles perdaient de vraies
consignes.** Les pronoms objets tuaient « Badufron emmène le Sadida avec lui,
parlez avec Raymond Santho », où « parlez » suit « lui ». La minuscule en tête
tuait « on continue par le drapeau de Korhog cette fois-ci en [-54,34] », qui est
bien une étape. La branche « couleur » ne rapportait que trois étapes, dont une
vraie consigne.

**L'échantillon avait donné deux de ces trois pour bonnes.** Sur soixante-trois
guides, la puce et la couleur paraissaient nettes ; sur 782, elles se retournent.
C'est ce qui justifie l'audit complet plutôt qu'un sondage.

### Ce que la sonde retient

Deux ajouts à `build/sonde-papycha` :

- **Le bandeau d'intro existe encore.** Le jour où le site le renomme, le
  masquage devient muet et l'encart reparaît en tête de guide, à l'endroit exact
  où la première étape est ancrée. Mesuré à 94 guides sur 100 ; les six autres
  n'ont pas de bandeau du tout.
- **L'annonce du départ se tourne encore ainsi.** Quatre-vingt-sept paragraphes
  sur cent guides emploient la formule que le pont écarte. Si le site la tourne
  autrement, le nombre s'effondre et l'exclusion ne mord plus.

### Le vrai défaut de volume est ailleurs, et il n'est pas corrigé ici

`isObjective` exige du gras ou une couleur. **Cent cinquante-trois guides sur 777
ne rendent aucune étape-paragraphe**, non qu'ils n'aient pas de consignes, mais
parce que leurs auteurs n'emploient jamais le gras. L'ordre de grandeur mesuré
sur un échantillon est d'une centaine de consignes perdues, contre quarante et
une fausses retirées ici.

Le gras n'est pas une convention du site, c'est une habitude d'auteur. Corriger
cela demande une autre règle et un autre audit ; ce n'était pas la demande, et
c'est signalé plutôt que fait à la sauvette.


### Reprise : le gras n'était pas la marque, il n'en avait que l'air

Le défaut de volume signalé plus haut est corrigé. Une quête riche en consignes,
« La découverte d'un destin », n'affichait qu'une étape ; elle en affiche huit.

**`isObjective` tombe entièrement.** Elle filtrait sur la mise en forme avant
même de lire le texte, et le gras n'est pas une convention du site : c'est une
habitude d'auteur. Ce qui trie vraiment, et qui reste, est ce que D35 avait
établi : le bruit écarté, puis l'ordre donné au lecteur, impératif de la
deuxième personne du pluriel ou coordonnées.

| Règle | Consignes | Guides sans aucune étape |
| :-- | --: | --: |
| Gras exigé | 3 275 | 159 |
| Gras non exigé | 4 506 | 30 |

Les deux lignes viennent du même instrument et du même relevé, ce qui manquait
la première fois. Par guide, la médiane passe de 2 à 4 et le maximum de 40 à
45 : la liste déroulante des étapes n'a pas à changer de forme pour autant.

**Une exception par guide avait été mesurée puis écartée.** Ne lever le gras que
là où l'auteur n'en emploie nulle part réparait cent deux guides sur cent
cinquante-neuf, mais laissait cinq cent quarante-six consignes non grasses
perdues dans des guides qui fonctionnent déjà. Relues, vingt et une sur
vingt-deux étaient de vraies consignes : les garder dehors n'aurait tenu à
aucune raison.

**Le seul faux positif de masse porte un nom.** Sur cinquante-sept ajouts tirés
au sort et relus un à un, trois du même moule : « Lorsque vous l'aurez vaincu,
il se met automatiquement à vous suivre. » `aurez` est le futur d'avoir, jamais
un impératif, et le garde des sujets le manque parce que le pronom élidé
s'intercale entre « vous » et lui. `aurez` et `serez` rejoignent donc les faux
amis, leurs impératifs `ayez` et `soyez` étant déjà parmi les irréguliers. Le
relevé des déclencheurs confirme qu'il n'y en a pas d'autre de cette taille :
`parlez` 87, `retournez` 68, `rendez` 55, `ramenez` 22, `adressez` 18, et
`aurez` 18 comme seule anomalie.

**Les trente guides qui restent muets** ont de trois à neuf paragraphes, quêtes
répétables ou de collecte, et n'écrivent aucune consigne à l'impératif. Rien à
en tirer sans inventer une règle pour eux.

### La sonde ne peut plus dire ce qu'elle disait

« Chaque guide de quête met ses consignes en évidence », `<strong>` à 90 %, ne
gardait qu'une supposition dont plus rien ne dépend : elle aurait rougi un jour
pour une raison fausse. Elle est retirée.

À sa place, la mesure dont ce même chapitre notait l'absence : le nombre de
consignes repérées, et le nombre de guides qui en rendent au moins une. C'est le
chiffre qui s'effondrera le jour où le site tournera ses consignes autrement, et
personne ne le surveillait.

**L'audit, lui, se rejoue.** `build/sonde-papycha/audit-etapes.mjs` découpe dans
`quest-bridge.js` le bloc qui porte la règle et l'exécute tel quel sur les 782
guides : ses nombres sont ceux que la fenêtre affichera, et non ceux d'une
redite. C'est ce qui manquait la première fois, où les 3 293 étapes relevées
n'ont jamais pu être retrouvées. La sonde en C#, elle, garde une redite
approximative de la règle, comme pour l'annonce de départ : elle sert de guet,
pas de mesure, et le dit.

**Un piège qui a failli faire livrer de faux chiffres.** Le premier audit de
cette reprise passait par un analyseur écrit pour l'occasion, qui suivait la
profondeur par un compteur. Le site laisse traîner des balises fermantes
orphelines : un `</em>` de trop suffit à ramener le compteur à zéro au milieu du
document, après quoi tout le reste passe pour du premier niveau. Le défaut est
silencieux, et il donnait sept guides muets de plus. Une pile explicite le
corrige, et l'instrument versé au dépôt en porte une.

## D77 - Sept reprises, dont deux causes qu'il fallait aller chercher

### Le soulignement venait du thème du site

`stargazer/style.css` porte `label:focus { text-decoration: underline }`. Les
champs du formulaire de signalement sont écrits
`<label><span>intitulé</span><input></label>` : cliquer dans un champ met le
libellé au focus, et **la décoration se propage à tout ce que la boîte
contient**. D'où l'intitulé et la valeur soulignés.

On la coupe **sur le libellé lui-même**, et non sur ses descendants : une
décoration héritée par propagation ne s'annule pas depuis l'enfant, il faut
l'empêcher à sa source. Le `<summary>` garde la sienne, qui dit qu'on peut le
toucher.

### Masquer un « summary », c'est supprimer le seul moyen d'ouvrir

Le formulaire du site vit dans un `<details>` dont le `<summary>` dit « Remonter
une erreur ». Je l'avais masqué en le prenant pour un doublon du titre de la
fenêtre. Il n'en était pas un : c'était la poignée du bloc.

**Un élément qui a l'air décoratif peut être un geste.** Il est de retour,
ramené à gauche, le site l'alignant à droite pour terminer une ligne de
métadonnées.

### Une bulle liée dans un seul sens ne se rouvre qu'au deuxième clic

`IsOpen="{Binding IsChecked, ElementName=Bascule}"` sans `Mode=TwoWay` : quand la
bulle se referme d'elle-même, au clic ailleurs, la bascule reste cochée. Le clic
suivant ne fait que la décocher, et il en faut deux pour rouvrir.

Les trois bulles du projet avaient le défaut, écrites sur le même modèle : les
étapes, les profils, les réglages fins. **Un défaut de gabarit se recopie avec
le gabarit** ; c'est là qu'il faut chercher les autres.

### La rubrique qu'on parcourt l'emporte sur celle du catalogue

`QuestSummary` garde toutes les rubriques d'une quête dans `SectionIds`, mais
n'en expose qu'une dans `SectionId`, choisie comme **la moins peuplée**
(`QuestCatalogService`). `OpenList` s'en servait pour rouvrir la liste : parti de
Frigost sur une quête aussi principale, on rouvrait sur « Quêtes principales ».

Mesuré sur le cache du catalogue, 782 quêtes indexées :

| | |
|:--|--:|
| quêtes à plus d'une rubrique | 215 |
| dont une rubrique transverse emporte la zone | 93 |
| dont la zone emporte la transverse | 80 |
| « Quêtes répétables » : quêtes partagées | 113 / 128 |

`_section` retenait déjà la rubrique ouverte et survivait à la lecture d'un
guide ; il n'était écrasé que là. La règle tient en une ligne, `SectionSeen` :
**la rubrique qu'on parcourt si la quête y figure, sinon celle du catalogue.**
L'étiquette de série des liens précédente et suivante la suit, pour la même
raison : deux quêtes de la même zone s'y annonçaient d'une série différente parce
que l'une était aussi répétable.

**Ce qui reste**, relevé et laissé : deux quêtes portent le titre
« L'Ascension », et l'index des chaînes retient la première. Une collision sur
782, sur un chemin qui ne dévie pas la navigation.

### Le reste

Le bouton de signalement ne paraît que sur un guide : le site ne met de
formulaire qu'en pied d'article et n'en a pas de général, donc le repli vers la
page de contact disparaît avec `PapychaSite.ContactUrl`.

La fenêtre de signalement épouse le formulaire. Le script rend la hauteur du
bloc, la fenêtre s'y pose, bornée à l'écran ; sa largeur est figée par
`MinWidth` et `MaxWidth`, et le style `WS_MAXIMIZEBOX` est retiré à la main, WPF
ne sachant pas ôter le seul agrandissement sans figer aussi la hauteur.

L'icône des quêtes prend la teinte neutre des trois autres lignes de l'accueil :
elle y était la seule en couleur, alors que les quatre natures s'y valent.
`GlyphQuestBrush` n'ayant plus d'emploi, la palette passe de cinq teintes à
quatre.


## D78 - Un lien s'ouvre sur place, donc il s'empile et garde le fil

### La règle, telle qu'elle se dit

**Un lien s'ouvre à part quand le catalogue ne le connaît pas, et sur place
quand il le connaît. Dès qu'il s'ouvre sur place, la flèche de retour paraît, et
rouvrir le panneau montre la fiche d'où l'on vient.**

Une seule règle, sans exception de nature. Le chemin n'est que le cas par lequel
le défaut s'est vu.

### Ce qui n'allait pas

Relevé sur « Les chasses de Crocodaille Dandi », dont l'étape 1 renvoie vers
`chemin-du-zaap-du-village-de-la-canopee-otomai`, une page du catalogue :

- `TryFollowUrl` n'empilait l'historique **que dans la branche des quêtes**. Les
  branches donjon et chemin sortaient avant, et la flèche ne paraissait jamais.
- `_visited` était un `Stack<QuestSummary>` : il **ne pouvait pas** retenir un
  chemin. Il n'était jamais vidé non plus, si bien que la flèche survivait à un
  choix dans la liste en pointant une page sans rapport.
- `SetCurrent(PathSummary)` met `_current` à `null`, et `OpenList` ne savait
  déduire une rubrique que de la page courante : le panneau rouvrait sur la
  branche des chemins, et plus rien ne disait d'où l'on venait.

### Ce qui a changé

**L'empilement remonte avant l'aiguillage.** Une seule condition, en tête de
`TryFollowUrl`, et les quatre natures en héritent par construction plutôt que
par une liste de cas à tenir à jour. L'historique retient des **adresses**, et
le retour repasse par la même porte que l'aller : `TryFollowUrl` décide de la
nature dans les deux sens.

Seule une adresse que le catalogue sait rouvrir est empilée. Sans cette réserve,
la flèche aurait pu pointer une page de repli qu'elle n'aurait pas su rouvrir.

**Le repère du panneau se distingue de la page courante.** Deux champs,
`_anchorSection` et `_anchorUrl`, que les trois surcharges de `SetCurrent`
posent, **sauf quand on suit un lien**. La distinction n'a pas eu à être
inventée : `remember` vaut vrai exactement pour un lien suivi dans la page, et
`SetCurrent` reçoit `anchor: !remember`.

C'est ce qui permet d'aller voir un chemin et de revenir : on regarde ailleurs,
le repère ne bouge pas.

**Choisir dans la liste efface la piste.** On a désigné où aller ; ce qu'on
lisait avant ne veut plus rien dire.

### Deux voisins trouvés en tirant le fil

Le repli de `Follow`, quand la page n'est pas au catalogue, affichait sans
toucher aux trois champs d'état : `_current` mentait, et tout ce qui s'en sert
avec lui. Ils sont vidés.

`UrlKey` ne retirait pas le fragment là où le routage de la fenêtre le retire :
une adresse du catalogue ornée d'une ancre partait en fenêtre annexe. Le
fragment part, **la chaîne de requête reste** : au moins une adresse du
catalogue en fait son identité.

### Ce qui reste

Les pages de rubrique partent toujours en fenêtre annexe : leurs adresses de
lien, `/category/zones/…`, n'ont pas la forme de celles que le catalogue retient,
`/quetes/…`. Les rapprocher demanderait un autre travail.

Rien de tout cela n'a d'épreuve automatique : la vue-modèle des guides n'en a
aucune aujourd'hui, et lui en donner demanderait un faux catalogue. Tout a été
vérifié à l'écran, sur le cas signalé et sur son retour.


## D79 - L'ordre des comptes est un réglage général, pas un instantané

Le rangement des onglets à la souris se persistait déjà : le glissement appelle
`MoveInstanceAsync`, et le champ `Order` du document en garde la trace. Il ne
survivait pourtant pas au démarrage suivant.

**La cause était une décision que je venais de prendre.** En rendant le profil
plus complet, j'avais fait qu'ouvrir un profil rejoue l'ordre qu'il avait
retenu. Or un profil de démarrage s'ouvre tout seul : chaque lancement défaisait
donc le rangement de la veille. Mesuré sur le fichier de réglages, l'ordre
revenait à celui du profil « Duo haute » à chaque démarrage.

**L'ordre est un réglage général**, celui de la liste des comptes comme celui des
onglets, et les deux sont le même. Le profil le retient dans `InstanceKeys`, pour
que le fichier se lise, mais ne l'impose pas. C'est la seule façon que la demande
tienne dans ses trois branches à la fois : garder l'ordre pour la session, pour
les profils, et d'un lancement à l'autre.

Le contraste avec les positions de fenêtres est assumé : une position est
attachée à une disposition d'écran, qu'on veut retrouver telle quelle en ouvrant
un profil. Un ordre de lecture, non : c'est une habitude, et elle ne change pas
selon le profil qu'on ouvre.

**Les onglets sont reposés dans cet ordre à chaque arrivée**, et non laissés dans
celui des arrivées. Les afficheurs ne se préparent pas à la même vitesse, et rien
ne garantissait que l'ordre d'ouverture soit celui du rangement. La garantie est
maintenant explicite plutôt que constatée.

---

## D80 - L'anglais devient la langue neutre, et les textes vivent dans le domaine

**2026-09-03 - Acceptée**

L'application est écrite en français de bout en bout et se destine désormais à
une communauté plus large. Trois questions se posaient : quelle langue par
défaut, où loger les textes, et jusqu'où la traduction peut aller.

**La langue suit `CurrentUICulture`, non `CurrentCulture`.** La première est la
langue d'affichage de Windows, la seconde le format des nombres et des dates.
Ce sont deux réglages distincts, et un francophone sous Windows anglais a
couramment l'un sans l'autre. La comparaison porte sur les deux premières
lettres, ce qui sert `fr-BE` et `es-419` sans énumérer les variantes. Faute de
correspondance, l'anglais.

**Un réglage manuel l'emporte sur la détection.** Trois lignes de code, et cela
évite toutes les demandes de gens dont le Windows n'est pas dans la langue
qu'ils veulent lire. La détection est un bon défaut, pas une loi. Le changement
prend effet au démarrage suivant : les fenêtres lisent leurs textes à leur
construction, et les retraduire à chaud demanderait de toutes les rebâtir pour
un réglage qu'on touche une fois.

**L'anglais est la langue neutre**, celle qui reste quand rien ne correspond et
qui est embarquée dans l'assembly principal. Conséquence assumée : la
description de l'exécutable, que Windows montre dans les propriétés du fichier
et que SmartScreen cite dans sa mise en garde, ne peut avoir qu'une langue.
Elle passe en anglais.

**Les ressources vivent dans `DtHub.Core`, non dans le projet d'interface.**
Un relevé sur tout le dépôt donne les deux tiers du texte visible écrits dans le
domaine : messages d'erreur ADB, refus de scrcpy, phrases des profils de
lancement. Un jeu de ressources logé côté fenêtres leur serait hors d'atteinte,
Core ne pouvant référencer l'interface. Le loger dans Core sert les deux, et
laisse les épreuves y accéder sans basculer la suite de tests sur Windows.

**Un piège relevé avant de tomber dedans** : `DtHub.App.csproj` portait
`<SatelliteResourceLanguages>en</SatelliteResourceLanguages>`, mis là pour que
les paquets tiers ne sèment pas leurs traductions à côté de l'exécutable. Tel
quel, il aurait supprimé les nôtres sans le moindre message. Il énumère
maintenant nos langues, et une épreuve lit un texte français et un texte
espagnol depuis les assemblys satellites : le filtre ne peut plus se refermer
en silence.

### Ce qui restera français quoi qu'on fasse

C'est le fait le plus déterminant, et il doit être dit plutôt que découvert :

- **Les guides.** Ils viennent de papycha.fr, site français, et l'application ne
  fait que masquer le décor autour. En volume lu, ils dominent tout le reste.
- **Le découpage en étapes est grammaticalement français.** Le relevé en a
  trouvé vingt et une règles, non pas une : impératifs en « -ez » et leurs six
  irréguliers, articles retirés devant un nom propre, verbes de dialogue,
  amorces de phrases à élaguer, mots vides. Ces règles ne lisent pas notre
  interface, elles lisent le site : elles resteront justes, et monolingues.
- **Les noms de rubriques, de quêtes et de succès** viennent du catalogue du
  site, et servent de clés d'appariement : les traduire casserait le tri.
- **Le formulaire de signalement** est celui du site.
- **Les chemins de menus Android** de `PhoneBrand.cs` sont ceux du système du
  téléphone. Les traduire demanderait un relevé sur de vrais appareils dans
  chaque langue, soit un travail de terrain et non de traduction. Deux fenêtres
  le disent déjà en toutes lettres.
- **Les notes de version** sont tirées de `CHANGELOG.md`. C'est le seul de ces
  points qui dépende de nous : il faudra les écrire en anglais le jour de la
  publication.

La règle est donc : traduire la coquille, pas le contenu, et annoncer les
guides pour ce qu'ils sont.

---

## D81 - Le site sait où mène une quête, il suffit de l'écouter

**2026-09-03 - Acceptée**

Le bouton « quête suivante » disparaissait à la fin d'un succès, là où le site
propose explicitement la première quête du succès d'après. Deux causes, l'une
dans les données et l'autre dans le code, et toutes deux invisibles.

### Un prérequis ne nomme pas toujours une quête

Le site écrit ses prérequis de trois formes, relevées sur les 584 du catalogue :
511 titres de quête nus, 35 jalons (« L'essentiel est dans le Lac gelé
atteint ») et 38 succès entiers (« Succès Un nouveau départ réalisé »).
`QuestChainIndex` les rapprochait tous des titres de quête et jetait en silence
ceux qui ne correspondaient à rien.

**Un prérequis sur huit ne reliait donc rien**, et c'était précisément la forme
qui franchit la borne d'un succès : exiger un succès entier, c'est ce qu'écrit
la première quête d'une nouvelle série. Le cas signalé n'avait pas d'autre
cause.

Le script d'extraction, lui, savait décoder ces formes depuis toujours,
`build/extract-successes.py`, fonction `sans_marque` - mais il ne recopiait pas
son résultat dans le fichier. La règle vivait du seul côté Python, et
l'application ne pouvait pas la connaître. Elle a désormais son pendant C#,
`PrerequisiteLabel`, employé par la chaîne comme par le rangement des zones, qui
souffrait du même angle mort.

**Exiger un succès, c'est exiger la quête qui le clôt.** C'est ce que
`Resolve` en fait, et le lien vaut alors dans les deux sens.

### La chaîne publiée par le site était lue puis jetée

`QuestPageParser.ParseChain` lisait correctement le bloc `nav.pqt-progress`, et
une épreuve le prouvait sur du vrai HTML. Mais dans la vue, la variable qui en
recevait le résultat n'était **jamais relue**. Une affectation morte.

Le choix était assumé par un commentaire : la chaîne du site « saute d'un succès
à l'autre et se ramifie », donc on lui préférait la liste du succès. Le
raisonnement tenait quand le site publiait ses prérequis en vrac. Il ne tient
plus : le bloc est structuré en deux colonnes nommées, et il échouait
exactement là où la liste n'a plus rien à dire.

**Le site fait foi.** Il connaît sa progression mieux que l'ordre que nous
recalculons, et les deux se contredisent parfois à l'intérieur même d'un succès.
Notre ordre garde son emploi : il répond pendant que la page charge, et la page
le corrige en arrivant.

**Sauf quand la colonne nomme plusieurs quêtes** : en désigner une mentirait.
C'est la règle qui valait déjà pour le graphe des prérequis, et le site ne donne
aucun moyen de départager. Relevé : 79 colonnes « suivants » et 39 colonnes
« précédents » en nomment plus d'une.

### Ce que cela change, mesuré

Sonde `build/sonde-voisines`, sur les 782 guides, en passant par le code livré.

| | avant | après |
| :-- | --: | --: |
| succès s'achevant sur un cul-de-sac | 89 / 115 | **81 / 115** |
| quêtes sans suivante, catalogue seul | 219 | 201 |
| quêtes sans suivante, site compris | 205 | 197 |

Et sur ce que le site corrige à l'arrivée de la page : 4 suivantes et
2 précédentes apparaissent, 48 suivantes et 99 précédentes changent pour suivre
l'ordre du site.

**Des 81 succès qui restent sans suite, 77 sont muets sur le site lui-même** et
4 s'y ramifient. Il n'y a donc plus rien à gagner sans inventer.

### Ce qui a été écarté

**Enchaîner les succès par `SuccessOrder`.** Cet ordre est calculé et stocké, et
il aurait donné une suivante à tous les culs-de-sac. Mais c'est notre
construction, tirée de l'ordre d'apparition sur les pages de rubrique, et non
une affirmation du site : faire suivre le succès N par le N+1 aurait rempli les
81 trous de réponses dont la plupart seraient fausses. Un bouton muet vaut mieux
qu'un bouton qui ment.

### Deux effets de bord

**Le calcul des voisines descend dans le noyau**, `QuestNeighbourhood`. Il vivait
dans la vue, que le projet d'épreuves n'atteint pas, et **rien ne le couvrait** :
ni l'ordre des deux sources, ni le rang dans le succès, ni le silence en bout de
liste. La sonde y accède maintenant aussi, ce qui permet de mesurer contre le
code livré plutôt que contre une réimplémentation.

**Le bloc de progression n'est plus masqué partout.** Il l'était dans toutes nos
fenêtres, y compris celle des pages liées, qui n'a pas de pied à nous pour le
remplacer : on y perdait la seule indication de suite sans rien donner en
échange. Il ne disparaît plus que dans la fenêtre des guides, dont le pied la
reprend - ce que le commentaire du pont promettait déjà sans que ce soit vrai.

Enfin, la sonde du site exige désormais ce bloc et compte les guides qui nomment
vraiment une suivante : le jour où le site le renomme, les deux boutons se
tairaient sans que rien ne le dise.

---

## D82 - La liste doit se lire comme on joue, prérequis compris

**2026-09-03 - Acceptée**

Deux quêtes signalées, deux défauts de rangement distincts, et une seule règle
pour les deux : **la liste dit la progression, donc rien n'y paraît avant ce
qu'il exige.**

### Une carte des rangs qui se contredit

La place d'une quête dans son succès vient d'un tri topologique fait en Python à
l'extraction, et rangé dans la carte sous la clé `o`. `QuestPlayOrder` s'y fiait
sans la vérifier.

Or elle se contredit. Dans « Un Piou, c'est tout ! », « L'île Céleste » porte le
rang 2 et réclame « Le voyage vers Incarnam », qui porte le rang 3. **Treize
quêtes du catalogue sont dans ce cas**, relevées par une sonde qui contrôle, sur
les vingt-cinq listes, que chaque prérequis paraît avant la quête qui le
réclame.

Le tri se refait donc ici, sur les prérequis que l'application lit de toute
façon. La carte ne sert plus qu'à départager les quêtes qu'aucun prérequis ne
sépare, et à trancher une boucle - ce qu'elle faisait déjà pour les blocs d'une
zone. Les deux couches lisent maintenant la même règle.

**Une quête qui réclame son propre succès le réclame en entier**, et passe donc
après tout le reste de son bloc. « En route pour Plantala » est seule dans ce cas
sur les 782.

### Une quête seule rangée après tous les succès, pas derrière le sien

Le départage donnait à toute quête seule le rang maximal. Elle passait donc
après **tous** les succès, et non derrière celui dont elle découle. « La
découverte d'un vaste monde », dont le seul prérequis est le succès « Devenir une
légende », se retrouvait au rang 38 sur 57 à Astrub quand ce succès finit au
rang 5 : le tri respectait la contrainte, mais si loin que la progression ne se
lisait plus.

**Une quête seule prend le rang du succès dont elle découle**, propagé de proche
en proche pour qu'une suite de quêtes seules le suive tout entière. Ce qu'aucun
succès n'atteint garde le rang maximal et part en fin de liste, comme avant : le
site ne dit rien de sa place, et c'est D42 qui le veut.

### Ce qui reste, et pourquoi

| | avant | après |
| :-- | --: | --: |
| prérequis placés après la quête qui les réclame | 13 | **11** |
| dont une boucle rend indépartageables | - | 10 |

**Dix des onze sont des boucles vraies** : deux blocs se réclament l'un l'autre
par des quêtes différentes, et un succès étant insécable, aucun ordre ne les
satisfait tous les deux. C'est la limite que D42 avait déjà nommée. Le onzième
est un dégât collatéral : son bloc sort trop tôt pendant qu'une boucle voisine
bloque tout.

**Un repli plus fin a été essayé et rejeté.** Casser la boucle sur le bloc qui
attend le moins de prérequis, plutôt que sur le plus petit au sens du départage,
laisse le compte à onze et fait passer les dégâts collatéraux de un à trois. La
règle simple est meilleure, et elle est mesurée.

Les faire tomber à zéro demanderait de rendre un succès sécable, c'est-à-dire de
laisser ses quêtes se séparer autour d'une quête seule. C'est un autre sujet, et
un changement visible : il se décidera en le regardant.

### Un effet de bord assumé

L'ordre des quêtes d'un succès ayant changé, sa **dernière** quête change parfois
avec lui, et avec elle la suite qu'on lui propose. Un succès de plus s'achève
sans suivante, 82 au lieu de 81. L'ancien compte reposait sur un ordre faux : on
préfère un ordre juste et un bouton muet à un ordre faux et un bouton bavard.

---

## D83 - Une quête seule peut couper une série, deux séries ne s'entrelacent pas

**2026-09-03 - Acceptée**

D82 laissait onze prérequis placés après la quête qui les réclame, tous dus à la
même règle : un succès est un bloc insécable, donc rien ne peut se glisser entre
deux de ses quêtes. Ce n'étaient pas des boucles du jeu mais **des boucles que
la règle fabrique** : au niveau de la quête, le graphe est acyclique.

Trois voies ont été mesurées sur les vingt-cinq listes, avant de choisir.

| | prérequis mal placés | succès coupés |
| :-- | --: | --: |
| Bloc insécable, l'état de D82 | 11 | 0 |
| **Une quête seule peut couper** | **7** | **4 / 161** |
| Tout peut couper | 0 | 11 / 161 |

**La troisième a été écartée bien qu'elle rende un ordre exact.** Sur l'île de
Frigost, où huit succès se réclament mutuellement, la liste devenait un va-et-
vient de quinze intertitres entre les mêmes séries :

```
[Problèmes et solutions] (suite)
[Jouer au docteur] (suite)
[Problèmes et solutions] (suite)
[Les carrières de glace]
[Jouer au docteur] (suite)
```

Une liste illisible n'est pas un progrès sur une liste imparfaite. Le lecteur y
perdrait plus qu'il n'y gagne, et ce que la liste doit dire avant tout, c'est
où l'on en est.

**La deuxième a été retenue.** Elle se dit en une phrase, et c'est ainsi qu'on
joue : une quête seule s'intercale dans une série, deux séries ne se mélangent
pas. Au Château d'Amakna, « Étre plus royaliste que le roi » réclame neuf quêtes
seules au milieu de sa propre suite, et la liste le montre enfin :

```
[Étre plus royaliste que le roi]
    Le guide du Roublard
    Crypte Honnie
    Traître ou pas traître, telle est la question…
(neuf quêtes seules)
[Étre plus royaliste que le roi] (suite)
    A un poil près
```

Le premier intertitre porte le compte du succès entier ; ceux d'après portent
« suite », pour qu'on sache qu'on ne recommence pas une série.

**Le calcul se fait en deux passes**, et la première n'est pas touchée : elle
range les succès entre eux, la seconde n'y déplace que les quêtes seules. À
contrainte égale, rien ne bouge, et une boucle retombe sur l'ordre de la
première. C'est ce qui rend le changement sûr : tout ce qui se rangeait bien
continue de se ranger pareil.

**Il reste sept fautes**, dont six sont des boucles entre succès et une un dégât
collatéral. Elles ne tomberont pas sans laisser deux séries s'entrelacer, ce que
la mesure ci-dessus déconseille. La sonde les compte à chaque passage.

---

## D84 - Un rapport qu'on donne, jamais qu'on envoie

**2026-09-03 - Acceptée**

Deux manques, liés. La gestion des erreurs d'abord : rien ne garantissait que
les bonnes remontent. Le signalement ensuite : qui voulait prévenir n'avait rien
à envoyer.

### Pourquoi pas de remontée automatique

La question s'est posée franchement, Sentry compris. Trois raisons de s'en
tenir au geste volontaire.

**Le précédent est écrit.** D74 tranche déjà pour le signalement vers
papycha.fr : « Rien n'est envoyé : la fenêtre montre le formulaire du site,
c'est le lecteur qui appuie. » Une remontée automatique dirait le contraire dans
la même application.

**`docs/CONFIANCE.md` en fait un coût.** Le binaire n'est pas signé et n'a
aucune réputation SmartScreen. Le document dit que chacun des traits de
l'application « est, pris isolément, ce que fait aussi un logiciel malveillant »,
et qu'« un analyste vérifiera `build/dependencies.json` ». Un flux sortant vers
un tiers, absent de ce fichier, se paye là.

**Le contenu l'interdirait de toute façon.** Relevé sur sept fichiers de journal
réels, 7 870 lignes :

| | Lignes | Part |
| :-- | --: | --: |
| Rythme d'usage, bascules de fenêtre | 1 015 | 12,9 % |
| Nom de compte ou de profil choisi | ~750 | 9,5 % |
| Configuration d'écrans | 717 | 9,1 % |
| Historique de lecture sur papycha.fr | 531 | 6,7 % |
| Adresses, ports, numéros de série | ~310 | 3,9 % |
| Chemins portant le nom Windows | 112 | 1,4 % |
| **Erreurs et avertissements** | **581** | **7,4 %** |

Le numéro de série matériel y arrive par un chemin que personne n'a voulu : la
recopie mot pour mot de la sortie de scrcpy, 94 lignes.

### Ce qui a été fait à la place

**Le rapport se compose, se lit, se copie.** Il porte la version, le système,
les écrans, l'erreur avec sa pile, le dernier refus technique et les lignes
utiles du journal. Tout passe par une biffure par motif avant d'être rendu.

**La biffure est par motif, non par égalité.** `ProcessRequest.SensitiveValues`
masquait déjà les codes d'appairage, et sa promesse tient : zéro occurrence dans
les sept fichiers. Mais elle compare des chaînes entières, et ne mordrait pas
sur `--serial=192.168.1.16`. L'ordre compte aussi : biffer un numéro de série
connu avant de reconnaître le nom mDNS qui le contient casserait la forme de ce
nom, et le reste survivrait. Les motifs passent donc en premier.

**Les lignes de journal sont choisies, pas prises en vrac** : les
avertissements et les erreurs de la session, puis les vingt dernières. Sur mille
sept cents lignes, cela en rend une trentaine. Cela a demandé un identifiant de
lancement sur chaque ligne : quatre cent huit démarrages en six jours se
mêlaient dans sept fichiers.

### Que les bonnes erreurs remontent

Un premier relevé comptait trente et un blocs `catch` muets et sans un mot. **Il
se trompait de treize.** Le détecteur ne cherchait qu'un journal ou un `throw`,
et ignorait `Status =`, `FailedSession`, `AppLaunchResult.Failure`,
`session.Record`, `TrySetException` : autant de façons de remonter une erreur
qui remontait très bien.

Dix-huit l'étaient pour de bon, et aucun n'avait besoin d'un journal : chacun
rend une valeur que l'appelant sait lire. Ils portent maintenant la phrase qui
le dit. `CatchDisciplineTests` tient le compte à zéro et exige un filtre `when`
sur tout `catch (Exception)` - un seul en est dispensé, nommé dans l'épreuve :
le passeur de raccourcis, qui ne traite pas la faute mais la fait voyager d'un
fil à l'autre.

**Deux gestionnaires étaient muets à l'écran**, celui du domaine et celui des
tâches non observées, alors que c'est par là que passent ADB, scrcpy et le
réseau. Ils ne montrent toujours pas de boîte, et c'est voulu : une faute de ce
genre se répète, deux cent soixante-quatre fois dans les journaux relevés, et la
boîte deviendrait le vrai problème. Elle est retenue, comptée, et le panneau la
signale d'une ligne qu'on peut ignorer.

**Un message renvoyait vers une page qui n'existe pas** : « Consultez le
diagnostic dans les paramètres ». Il renvoie au signalement, qui existe et qui
porte le refus technique.

### Ce qui reste à faire

Le dépôt GitHub n'existe pas encore : `api.github.com/repos/Falcomfr/DtHub`
répond 404. Le bouton « Signaler » vise `ProductInfo.RepositoryUrl`, dont la
mise à jour dépend déjà, et le modèle d'incident est en place dans
`.github/ISSUE_TEMPLATE/bug.yml`. Les deux marcheront le jour de la publication.

Deux défauts relevés au passage et laissés : `UpdateService.CheckAsync`
interroge GitHub à chaque démarrage même quand « Mise à jour automatique » est
décoché, alors que son infobulle laisse croire le contraire ; et les fichiers
renommés à la main, `settings.json.corrompu-…` et `dthub-…-avant.log`, sont hors
du motif de rotation et ne seront jamais purgés.

### Reprise : le repère nommait « Rubrique » au lieu de la branche

Un signalement sur le Minotoror portait « Rubrique › Minotoror ». Il ne disait
donc pas où regarder, alors que c'est tout ce qu'on lui demande.

Quatre branches de la liste ne viennent pas des catégories du site et portent
des identifiants négatifs : les donjons, les raids, les tanières et les chemins.
`NameOf` les cherchait quand même parmi les rubriques du site, ne les y trouvait
pas, et retombait sur le mot générique. Elles ont désormais leur nom, celui-là
même que la racine affiche, et les chemins gardent leurs deux rangs comme le fil
d'Ariane les montre.

**Le second défaut était une duplication qui avait divergé.** Le calcul de la
rubrique existait en deux exemplaires : celui qui pose le repère de la liste, et
celui qui compose le signalement. Le premier connaissait les trois natures de
page, le second en avait oublié une : sur un chemin, le signalement ne nommait
aucune rubrique du tout. Les deux passent maintenant par le même endroit, et le
seul écart qui subsiste est celui qui a une raison d'être, le repère de la liste
tenant compte de l'ancre posée par l'utilisateur.

Le chevron, lui, était écrit en trois endroits avec un commentaire renvoyant à
chacun des deux autres. Il est déclaré une fois : le repère doit se lire comme
la liste où l'on a trouvé la page, c'est le sens même de ce champ.

## D85 - Un poste vierge, et ce qu'on ne peut pas y mettre

**2026-09-03 - Acceptée**

Vérifié avant publication, sur un poste qui n'a jamais rien vu du projet. Tout
est mesuré, rien n'est déduit.

**Ce qui tient.** Le fichier unique porte le runtime .NET, WPF avec ses sept
thèmes, les données de globalisation, les six bibliothèques natives et les
satellites `fr` et `es` : deux cent quatre-vingt-treize entrées, cent
vingt-six mégaoctets décompressés. Les deux archives tierces sont elles-mêmes
autonomes, leurs empreintes SHA-256 recalculées concordent au byte avec
`build/dependencies.json`. Aucune bibliothèque Visual C++ à installer, aucun
droit administrateur, aucun accès au registre, aucun chemin absolu, et les
polices déclarent chacune un repli présent depuis Vista.

**Le premier lancement était aveugle.** Dix-neuf mégaoctets se téléchargeaient
avant qu'un pixel ne paraisse, avec un délai réseau réglé à dix minutes : sur
une ligne lente, l'exécutable semblait mort. Les deux téléchargements arrivaient
par accident, au détour d'appels qui avaient besoin d'autre chose, et le premier
ne servait à rien : le ramassage des fenêtres restées demandait le chemin de
scrcpy, alors qu'un scrcpy jamais installé n'a jamais pu laisser de fenêtre.

Une fenêtre de préparation nomme désormais ce qui manque, d'où ça vient et où en
est le téléchargement. Elle ne paraît que s'il manque quelque chose, donc au
premier lancement seulement. Mesuré : elle s'affiche à sept cent cinquante
millisecondes, le panneau suit à trois secondes et demie.

**Elle informe, elle ne demande pas.** `THIRD-PARTY-NOTICES.md` promettait un
consentement explicite qu'aucun code ne demandait. Une question dont la seule
réponse utile est « oui » n'est pas un consentement : c'est la notice qui
s'aligne sur le code. La ligne de D74, « rien n'est envoyé sans un geste », vaut
pour ce qui sort, pas pour ce que l'application est venue chercher.

**La publication ne peut plus sortir amputée.** Les cinq options qui font tout
vivaient recopiées dans trois fichiers sans que rien ne vérifie qu'ils
concordaient. Elles tiennent maintenant dans un profil unique. Le contrôle
d'identité de la chaîne ne lisait que quatre chaînes de métadonnées Windows,
qu'un binaire dépendant du framework porte à l'identique : la chaîne mesure
désormais qu'il n'y a qu'un fichier et qu'il pèse au moins quarante mégaoctets.

**Les traductions ne se vérifient pas sur le binaire.** Chercher
`fr/DtHub.Core.resources.dll` dans les octets du fichier publié semblait tenir,
et ne tenait pas : le `deps.json` embarqué cite les satellites même quand
`SatelliteResourceLanguages` les a écartés. Éprouvé, un fichier publié sans eux
pèse un demi-mégaoctet de moins et passe pourtant la recherche. Le contrôle
porte donc sur la propriété elle-même, à la compilation, avec ceux des
ressources embarquées, qui ne se voyaient nulle part non plus.

**Ce que Windows laisse derrière.** L'hôte du fichier unique pose les six
bibliothèques natives sous `%TEMP%\.net\DtHub\{identifiant}`, recalculé à chaque
publication : cent soixante et un dossiers, un giga-octet et trois cents
mégaoctets sur le poste de développement. Le README affirmait que supprimer le
fichier ne laissait rien. Le démarrage efface maintenant les dossiers des
versions précédentes, et la phrase dit ce qui est.

Le balayage est attendu et non détaché : quand rien ne s'ouvre, l'application
s'arrête trois secondes après son démarrage et la tâche détachée était coupée
sans avoir rien effacé. Il ne vise aucune bibliothèque en particulier pour
reconnaître son propre dossier : elles se chargent à la demande, et viser
`wpfgfx_cor3.dll` ne trouvait rien tant que la première fenêtre n'était pas
dessinée.

**Le dernier message a cessé d'être muet.** Un dossier de données impossible à
créer fait échouer la construction du conteneur : il n'y a alors ni service, ni
journal, ni fenêtre de signalement, et la boîte du système affichait « Le
démarrage a échoué » sans dire de quoi. Elle porte maintenant le message de
l'exception, qui nomme le chemin et la cause.

**Ce qui reste dehors, et ne peut pas entrer.** Une connexion au premier
lancement, la licence du SDK Android interdisant de redistribuer ADB. Le moteur
WebView2 sur un Windows 10 non tenu à jour, dont l'absence ne coûte que les deux
fenêtres de guides et se dit déjà clairement. Et l'avertissement SmartScreen,
le binaire n'étant pas signé.

**La seule porte de sortie n'existait pas.** `AdbLocator` annonçait accepter un
chemin ADB imposé dans les réglages, ce qui aurait épargné le téléchargement à
qui a déjà Android Studio. Rien ne posait ce réglage, aucune fenêtre ne le
demandait, et la branche n'avait jamais tourné. Elle est retirée plutôt que
branchée : elle promettait ce que D4 écarte, dépendre d'une installation tierce,
et le code lit la sortie d'`adb` pour trouver profils, afficheurs et paquets.
Une version qu'on ne maîtrise pas ne casse pas bruyamment, elle rend une sortie
un peu différente que l'analyse interprète de travers. Huit mégaoctets épargnés
une fois ne valent pas ce risque pour un public qui joue à DOFUS Touch.

**Ce qui n'a pas été touché.** Le profil WebView2 pèse cent cinquante et un
mégaoctets, dont quatre-vingt-dix-neuf pour le cache web : la borne de cent
mégaoctets de D50 est donc tenue au mégaoctet près. Le reste est le
fonctionnement normal de Chromium, et D50 ne promettait que le cache.

## D86 - Nommer l'échelle typographique, et ne pas nommer les marges

**2026-09-03 - Acceptée**

Le relevé d'avant publication a montré une discipline à deux vitesses. Les
couleurs passaient toutes par la palette : **zéro couleur écrite en dur** dans
les vingt fichiers XAML. Les tailles de police, elles, étaient huit nombres
anonymes semés dans les fenêtres, si bien qu'une fenêtre neuve en choisissait
un à l'œil.

**Six crans nommés, aux valeurs déjà employées.** `FontTiny` 10, `FontSmall`
11, `FontBody` 12, `FontMedium` 13, `FontLarge` 15, `FontTitle` 19. Nommer une
échelle ne doit rien déplacer à l'écran, et rien n'a bougé : vérifié par
capture du configurateur. Cinquante-trois emplois y sont passés.

**Trois exceptions, nommées pour qu'elles restent des exceptions.** Le nom du
produit dans l'en-tête est une marque et non du texte courant. La croix de
fermeture et le chevron sont des signes, dont la taille suit le dessin. Et
`MenuPathControl` dessine un écran d'Android : ses proportions sont celles de
ce téléphone-là, pas celles de notre interface, et les plier à notre échelle
abîmerait le dessin sans rien gagner.

Le seul écart réel corrigé au passage : le champ de `PromptWindow` était à 14
quand celui de l'association est à 15. Deux champs de saisie qui ne se
ressemblent pas.

**Les marges ne sont pas tokenisées, et ce n'est pas un oubli.** Cent
quatre-vingt-quinze déclarations pour soixante-quatorze valeurs distinctes,
le chiffre est mauvais. Mais une marge WPF est un `Thickness` à quatre nombres,
et il n'existe aucune façon de la composer depuis un jeton d'espacement :
tokeniser reviendrait à déclarer soixante-quatorze ressources `Thickness`
nommées d'après leur contenu, ce qui est pire que le problème. Le remède
existe et n'est pas celui-là : c'est de faire porter l'espacement par les
conteneurs, avec des styles de section, plutôt que par chaque élément. Ce
travail-là se fait fenêtre par fenêtre, avec une capture avant et après, et
il n'a pas sa place dans une revue de publication.

### Reprise : ce qui se replie doit rendre son air

La ligne de succès du guide de quêtes n'était pas déclarée comme un espacement,
mais elle en faisait office : quinze pixels de gris clair au-dessus du titre.
Plus de la moitié des quêtes n'ont pas de succès, la ligne se repliait alors en
`Collapsed`, et rien ne reprenait sa place. La perte est asymétrique, tout étant
situé au-dessus du titre : le haut perdait toute son avance quand le bas n'a
jamais eu que les six pixels du bandeau. Le corps de la page, lui, s'offre douze
pixels de marge, et ce contraste achevait de faire paraître le titre collé.

Le bloc rend donc quatre pixels quand la ligne se replie, et trois dans la barre
des quêtes voisines, où la même mécanique jouait sur la série. Il ne s'agit pas
de simuler un texte absent, seulement de ne plus toucher le filet.

**Le déclencheur lit la visibilité de la ligne, pas la chaîne.** `Series` est
nullable, et un déclencheur sur la chaîne vide aurait manqué les valeurs nulles
là où le convertisseur, lui, teste aussi le blanc. En lisant ce que le
convertisseur a décidé, les deux ne peuvent pas diverger.

Aucune ressource nommée n'a été créée pour autant : c'est bien un conteneur qui
porte l'espacement, comme ce chapitre le préconisait.

## D87 - Regarder un étage en dessous d'ADB

Un téléphone branché, le débogage activé, et rien. Le diagnostic a demandé une
demi-heure dans le Gestionnaire de périphériques pour aboutir à ceci : un
appareil arrivé à 13:55:37, `USB\VID_0000&PID_0002`, code 43, descripteur
illisible. Un utilisateur seul devant sa machine n'aurait eu aucune piste.

**Le vocabulaire d'ADB était déjà complet, et c'est ce qui rend le trou net.**
`AdbConnectionKind` distingue le câble du sans-fil, `AdbDeviceState` couvre
treize états, `AdbErrorKind` range douze familles d'échec, et les douze messages
correspondants sont écrits dans les trois langues avec le geste à faire. Rien de
tout cela ne pouvait servir : quand le descripteur ne se lit pas, ADB ne voit
simplement aucun appareil. Toute cette richesse s'arrête au seuil où la panne
commence.

### Trois faces au même trou

**Rien ne voyait en dessous d'ADB.** Windows savait tout et personne ne le lui
demandait. `WindowsUsbInspector` le fait maintenant, par `SetupDiGetClassDevs`
et `CM_Get_DevNode_Status`, en P/Invoke comme les quarante autres appels du
dépôt : pas de paquet supplémentaire, pas de coût de démarrage, et la lecture
reste dans la couche qui a le droit de parler à Windows. **Aucune élévation**,
vérifié plutôt que supposé : la sonde rend le code 43 depuis un compte
ordinaire. Deux codes sont expliqués, 43 pour un descripteur illisible et 28
pour un pilote absent ; les autres sont nommés sans être interprétés.

**Rien ne se voyait au repos.** Les douze messages ne paraissaient qu'en réponse
à une action qui échoue. L'onglet Appareils porte désormais un bloc qui dit
l'état de la liaison avant qu'on ait rien lancé, et s'efface quand le téléphone
répond. La règle qui choisit le verdict est pure et vit dans le noyau, comme
`AdbErrorInterpreter` dont elle prolonge le travail. L'avis de Windows n'est
demandé que lorsqu'ADB ne voit rien : c'est le seul cas où il apporte quelque
chose.

**Rien ne réagissait au branchement, et pour une bonne raison.** Le sondage suit
la visibilité du panneau, et le commentaire qui l'explique est chiffré : un tic
déclenche jusqu'à sept lancements d'adb.exe, soit des milliers par soirée pour
une fenêtre que personne ne regarde. Panneau masqué, plus rien ne regardait non
plus, et un câble branché n'était vu qu'au retour du panneau. Le journal du jour
le montre sans appel : **aucune ligne au moment du branchement.**

Le remède ne reprend pas ce que la mesure avait fait retirer. `WM_DEVICECHANGE`
est diffusé par Windows aux fenêtres de premier niveau sans inscription
préalable, et une fenêtre masquée le reçoit comme les autres : il ne coûte rien
tant qu'il ne se passe rien. Une seconde de temps mort absorbe la rafale et
laisse Windows finir d'énumérer avant qu'ADB ait quelque chose à voir.

### Une contradiction corrigée au passage

Un téléphone non autorisé s'affichait nommé, en orange, avec « à autoriser sur
le téléphone », et juste en dessous la carte « AUCUN APPAREIL DÉTECTÉ ». Les
deux venaient du même fait : un appareil non autorisé n'est pas connecté. La
carte ne paraît plus quand un appareil est nommé au-dessus d'elle ; la ligne qui
le nomme dit déjà ce qui manque.

### Où l'application s'arrête

Elle nomme la panne et dit le geste. Elle ne désinstalle rien, ne réinitialise
aucun port, ne redémarre pas la machine et n'installe aucun pilote : cela
demande les droits d'administrateur, et ce n'est pas à une application de
mirroring de le faire dans le dos de qui que ce soit. La fiche de dépannage
retient d'ailleurs un conseil contre-intuitif que la mesure a imposé :
**redémarrer, et non éteindre**, le démarrage rapide de Windows ne
réinitialisant pas les contrôleurs USB.

## D88 - Ce qu'un salon d'entraide concurrent nous a appris

Quatre-vingt-sept captures du salon Discord de TabDesk, une application qui fait
la même chose que celle-ci : plusieurs comptes DOFUS Touch sur un PC, depuis un
appareil Android, par ADB et scrcpy. Mêmes téléphones, mêmes contraintes, mêmes
pannes. Une source d'observation qu'aucun essai en chambre ne remplace.

**La règle qui a guidé le tri : leurs symptômes sont les nôtres, leurs messages
d'erreur ne le sont pas forcément.**

`ScrcpyLaunchFailed: timeout waiting for scrcpy-server to report new display`
est leur habillage autour de leur propre attente, pas une phrase de scrcpy.
L'inscrire dans notre analyseur de sortie aurait été guetter une chaîne que
scrcpy n'écrit jamais. Ce qui nous concerne est ailleurs : nous avons la même
attente, le même délai, et le même message qui dit le symptôme sans donner de
cause. Ce sont eux qui ont trouvé la cause, après des jours, et l'un d'eux
l'écrit en une ligne : « si je désactive le son ça marche ». Notre message la
nomme désormais, et seulement quand le son est demandé.

À l'inverse, `java.lang.SecurityException: Shell does not have permission to
access user 150` est une vraie erreur d'Android, rendue par la commande que
nous lançons nous aussi, `pm install-existing` après `pm create-user`. Elle
entre donc telle quelle.

### Le symptôme le plus fréquent était le seul sans un mot chez nous

« La souris ne fonctionne pas. » Une dizaine de personnes le posent sur
plusieurs semaines. L'image passe, la fenêtre s'ouvre, rien ne répond, et il
n'y a **aucune erreur** : ADB accepte d'afficher, pas d'injecter. La cause tient
à un réglage dont le sous-titre dit tout, « Accorder les autorisations et
simulation d'entrée via le débogage USB ».

Le mot « souris » n'existait nulle part dans nos textes, et le réglage n'était
mentionné qu'une fois, au milieu de l'avertissement Xiaomi, rattaché à une autre
cause. Une fiche le nomme maintenant à partir du symptôme, avec les deux autres
remèdes confirmés sur le terrain : le câble resté en recharge au lieu du
transfert de fichiers, et le mode développeur qu'on retire puis remet.

### Une famille d'erreur de plus, parce que les remèdes n'ont rien à voir

Toute `SecurityException` était rangée en refus de permission, et répondait que
les dossiers sécurisés et les profils d'entreprise n'autorisent pas le lancement
depuis un PC. C'est une des deux causes. L'autre, que le salon donne et que
personne n'avait écrite, est qu'un dossier sécurisé **doit être déverrouillé
avant** : verrouillé, le profil existe et le shell ne l'atteint pas. Le message
nomme les deux, et l'ordre des motifs place le nouveau avant l'ancien.

### La fausse piste la plus coûteuse

Windows voit le téléphone, propose d'importer les photos, et l'utilisateur en
conclut que le PC va bien. Il change alors de câble, plusieurs fois, pour rien.
Le bloc d'état de la connexion le dit désormais : voir l'appareil pour les
photos ne prouve que le transfert de fichiers, jamais le débogage.

### Quatre marques sur sept n'avaient aucun avertissement

Samsung, la plus citée du salon, n'en avait pas. Une utilisatrice y a perdu sa
journée avant de trouver seule le « Bloqueur automatique » puis le « Blocage des
connexions USB », qui empêchent toute détection et n'existent que là. Samsung,
OnePlus et Vivo ont maintenant le leur.

### Ce que nous faisons déjà mieux, et qu'il fallait constater

Là où ces utilisateurs se débattent avec des cloneurs tiers, cette application
crée de vrais profils Android. Le salon dit ce que cela évite : des publicités
de trente secondes en plein tour de jeu, un cloneur retiré du Play Store qu'il
faut installer par APK, et une défiance explicite sur les données. Notre qualité
par défaut est déjà `Medium`, ce que le salon recommande unanimement contre
`Ultra`. La limite de profils Android est déjà nommée par un message propre.

### Deux chantiers ouverts, pas refermés à la sauvette

**La reconnexion après une micro-coupure USB.** Deux utilisateurs décrivent une
tablette qui se déconnecte et se reconnecte en moins d'une seconde toutes les
dix à vingt minutes, et doivent tout relancer à la main. Rouvrir seul demande de
décider quand c'est un service et quand cela devient un harcèlement.

**Détecter que l'injection d'entrée ne marche pas.** C'est le symptôme n°1, et il
est silencieux par nature. Le détecter demanderait de sonder l'appareil. La
fiche le nomme ; l'application ne sait toujours pas le voir. *Refermé par D107 :
la fiche sait désormais poser la question à l'appareil, sur demande.*

## D89 - Montrer l'application avant de la remplir

Lancer DT Hub laissait l'écran vide plusieurs secondes. Le reproche est arrivé
tel quel : « ça charge », alors que rien ne chargeait au sens habituel.

Deux causes distinctes, qu'il fallait séparer avant de corriger quoi que ce
soit.

### La première n'était pas dans l'application

Il n'existait aucun raccourci, ni sur le bureau ni au menu Démarrer : le seul
chemin de lancement écrit dans le dépôt est `build\lancer.cmd`, le lanceur de
développement, qui republie avant de lancer. Mesuré sur ce poste : 1,1 s quand
rien n'a changé, 10,6 s après une modification. C'est un outil de travail, pas
le produit, et la réponse n'est pas de l'optimiser : c'est de ne pas le donner à
quelqu'un qui veut jouer.

L'absence de raccourci avait une cause précise, et déjà écrite : `PlaceShortcut`
refuse d'agir depuis un arbre de sources, par la même règle que la mise à jour,
`UpdatePaths.CanReplace`. Un binaire compilé sur place ne pouvait donc pas poser
son raccourci. Le binaire publié est désormais posé hors de l'arbre, où cette
règle le laisse faire.

### La seconde était un ordre d'opérations

`RunAsync` ouvrait les sessions de jeu, puis montrait le panneau. Or ouvrir deux
sessions demande cinq secondes et demie, pendant lesquelles le panneau existait
déjà, prêt, en mémoire. Il attendait pour une seule raison : sa présence dépend
du nombre de fenêtres ouvertes, qu'on ne connaît qu'à la fin.

Sauf que la règle qui en décide, `StartupPresence.ShowConfigurator`, est
`remembered || openedWindows <= 0`. Quand le panneau était affiché à la sortie,
le premier terme suffit : aucun résultat de lancement ne peut plus le faire
disparaître. Dans ce cas, et dans ce cas seulement, le montrer tout de suite
n'anticipe rien.

C'est ce qu'écrit `ShowBeforeLaunch`, et ce que prouve son épreuve : pour tout
nombre de fenêtres, ce qu'elle autorise, `ShowConfigurator` l'autorise aussi.
Un clignotement au démarrage est impossible par construction, pas par prudence.

Le premier lancement garde l'ancien ordre : la fenêtre d'association n'a rien à
faire par-dessus un lancement en cours.

### Mesure

| | Avant | Après |
| :-- | --: | --: |
| Fenêtre à l'écran, démarrage à froid | ~6,5 s | 2,7 s |
| Fenêtre à l'écran, démarrage à chaud | ~6,5 s | **1,2 s** |
| Sessions de jeu ouvertes | 5,6 s | 5,6 s |

Les sessions n'ont pas accéléré, et il n'y avait pas lieu : elles dépendent du
téléphone et du réseau. Ce qui a changé, c'est qu'on ne les attend plus pour
savoir que l'application est lancée.

### Le raccourci du bureau, et pourquoi il a fallu une règle

Poser un raccourci au démarrage est facile. Ne pas le reposer quand on vient de
l'effacer l'est moins : sans mémoire, l'application impose sa présence sur le
bureau de quelqu'un à chaque lancement.

Aucun nouveau réglage n'a été ajouté pour cela. Le raccourci du menu Démarrer,
qui est toujours récrit, porte déjà l'information : son absence signe une
première installation, où l'on pose les deux ; sa présence signe une
installation connue, où un bureau vide est un choix. Reste le cas de
l'exécutable déplacé, où un raccourci de bureau figé viserait l'ancien
emplacement pour toujours : un raccourci qui existe est donc récrit, comme celui
du menu Démarrer. `ShortcutPlacement.ShouldWriteDesktop` tient en une ligne et
ses trois cas sont éprouvés.

### Ce que la vérification a révélé au passage

L'application refusait de s'ouvrir : processus vivant, 147 Mo, aucune fenêtre,
aucune ligne de journal. Le premier soupçon, l'emplacement du binaire, était
faux : l'ancien chemin, qui marchait la veille, échouait pareillement. La cause
était un dossier d'extraction corrompu sous `%TEMP%\.net\DtHub`, laissé par le
fichier unique compressé. L'effacer a suffi.

L'application efface déjà les dossiers d'extraction des versions précédentes, et
l'a fait au lancement suivant. Elle ne sait pas repérer le sien quand il est
abîmé, parce qu'à ce stade elle n'existe pas encore pour s'en rendre compte :
c'est l'hôte .NET qui bloque, avant la première ligne de code. Noté ici faute de
pouvoir le corriger depuis l'intérieur.

## D90 - Un palier ne peut pas savoir seul ce qu'il coûte

Reproche de départ : ça rame en qualité maximale, sur un bon PC et un bon
téléphone. Les deux affirmations étaient exactes. Xiaomi 13T Pro, Dimensity
9200+, encodeur matériel largement dimensionné ; PC sans reproche. Le matériel
n'était pour rien dans l'affaire.

### Ce que la mesure a montré, et ce qu'elle a d'abord montré de faux

La première mesure, `adb push` d'un fichier de 25 Mo, donnait 24 à 31 Mb/s. J'en
ai conclu trop vite que la liaison plafonnait là. C'était faux : `adb push`
écrit dans la mémoire du téléphone, et mesurait donc le stockage autant que le
réseau. La bonne mesure ne touche pas au stockage :
`adb exec-out "dd if=/dev/zero"`, qui ne fait que traverser la liaison.

Le second chiffre trompeur venait du produit lui-même. Deux sessions au palier
maximal annoncent 24 330 kb/s chacune, soit 48,7 Mb/s. Mais ce nombre est un
plafond d'encodeur, pas un débit. Compteurs de `wlan0` relevés sur dix secondes,
sessions ouvertes sur un écran de jeu immobile : **196 kb/s émis**. Un encodeur
ne produit que ce que l'image contient ; le plafond n'est atteint qu'en
mouvement.

Restait à mesurer la liaison seule, sans session ouverte, par la bonne méthode.
Cinq transferts de huit mégaoctets :

| | 1 | 2 | 3 | 4 | 5 |
| :-- | --: | --: | --: | --: | --: |
| Mb/s | 7,7 | 11,8 | 21,0 | 23,6 | 20,5 |

Du simple au triple. Et la latence, sans rien qui tourne : 7 ms au mieux,
290 ms au pire, 101 ms de moyenne. La liaison n'est pas lente, elle est
instable. Cause lisible d'un coup d'oeil : `Wi-Fi standard: 11n`,
`Frequency: 2412MHz`, canal 1 de la bande de 2,4 GHz, partagé avec deux
Freebox voisines, `retriedTxPackets` à onze pour cent.

### Les deux défauts du produit

**Le plafond est écrit par session, la liaison est partagée.** Le commentaire du
fichier le disait déjà, mot pour mot, mais le code n'en tirait rien : chaque
session recevait le plafond entier.

**Le palier maximal n'avait aucune borne de définition.** La définition suivait
la taille de la fenêtre, donc l'écran du PC. Le même palier coûtait deux fois
plus sur un écran 4K que sur un 1080p, sans que rien ne le dise. Un palier doit
désigner une charge, pas hériter de celle de l'écran. Il est borné à 1440p.

### Lire la liaison plutôt que la mesurer

La mesure par transfert a été essayée puis écartée, et c'est la variabilité
relevée plus haut qui l'a écartée : un sondage unique au démarrage aurait figé
la qualité sur un coup de dé entre 7,7 et 23,6, et un sondage assez long pour
être fiable aurait coûté plusieurs secondes à chaque lancement, juste après
qu'on a travaillé à les supprimer.

`cmd wifi status` rend les mêmes faits en 0,46 s et 1 261 octets, sans consommer
la bande passante qu'on cherche à préserver. La part de l'annonce retenue comme
portante est de quinze pour cent, calibrée sur ce poste : 144 Mb/s annoncés
contre 20,5 mesurés en médiane, soit quatorze. Volontairement prudent, parce que
les deux erreurs ne coûtent pas la même chose : surestimer donne des saccades en
plein jeu, sous-estimer donne une image un peu plus petite.

Une constante ne distingue pas un canal libre d'un canal encombré. C'est sa
limite, elle est assumée, et c'est pourquoi le palier personnalisé échappe
entièrement au calcul : il existe pour qui sait déjà ce que sa liaison vaut.
Une liaison USB ne contraint rien non plus, et c'est voulu.

### Rogner la définition, pas le débit

Le point qui décide de la qualité perçue. À budget donné, affamer une grande
image donne une bouillie en mouvement, là où les mêmes bits rendent une image
plus petite parfaitement nette. La finesse en bits par pixel du palier est donc
tenue, et c'est le nombre de pixels qui cède. La cadence n'est pas touchée :
elle fait partie de ce que le palier promet, et l'abaisser en douce changerait
la sensation du jeu bien plus qu'un nombre de pixels.

### Résultat, relevé au lancement

```
Liaison : 11n à 2412 MHz, 144 Mb/s annoncés, -57 dBm, 11 % de réémissions.
          Budget retenu 21600 kb/s pour 2 session(s).
afficheur 1426x802 à 178 ppp, 60 ips, 7548 kb/s
```

Deux sessions à 15,1 Mb/s au total, là où le produit en réclamait 48,7 sur une
liaison qui en porte 8 à 33. Sur une bande de 5 GHz ordinaire, le même palier
rend ses 1440p sans rien rogner, et une épreuve le fixe.

### Ce qui reste ouvert

L'application ne dit pas encore à l'écran pourquoi l'image est plus petite. Le
journal le dit, l'interface non, et une qualité qui baisse sans explication est
un mauvais produit. Le conseil qui vaut le plus n'est pas non plus donné :
passer le téléphone sur la bande de 5 GHz du même réseau, quand elle est à
portée. La règle est écrite et éprouvée sous le nom
`LinkBudget.ShouldSuggestFiveGigahertz` ; rien ne l'appelle encore.

## D91 - Ce qui restait vivant sur le téléphone

Fermer une fenêtre de jeu n'arrêtait rien côté Android. L'afficheur virtuel
était bien rendu, mais l'application, elle, survivait indéfiniment.

Relevé sur le poste alors que DT Hub n'avait que **deux** sessions ouvertes :

```
u999_a475   8577  ELAPSED 05:07  RSS 338 Mo  com.ankama.dofustouch
u0_a475     8578  ELAPSED 05:07  RSS 337 Mo  com.ankama.dofustouch
u10_a475   23918  ELAPSED 18:23  RSS 220 Mo  com.ankama.dofustouch   <- orphelin
```

Le troisième jeu tournait depuis dix-huit minutes sans fenêtre en face, et avait
survécu à plusieurs fermetures complètes de DT Hub. Le coût est surtout de la
mémoire, 220 Mo par oublié, le processeur restant faible (6 s en 18 min, contre
24 s en 5 min pour une session active). Le personnage restait aussi connecté aux
serveurs du jeu.

### Ce qui existait déjà

Rien à écrire côté Android : `IAppLauncher.ForceStopAsync` était là depuis
longtemps, employé à l'ouverture d'une session et par le bouton « Relancer ». Il
manquait seulement d'être appelé quand on ferme. Le gestionnaire de sessions le
portait déjà, et une session connaît son numéro de série, son profil et son
paquet pendant toute sa vie.

### Deux points d'appel, pas cinq

Les cinq gestes de fermeture convergent vers deux endroits : `StopAsync` pour
les fermetures voulues, et la fin de la boucle de lecture pour la fenêtre fermée
à la main ou le téléphone débranché. Une seule méthode privée y sert.

Les deux sont nécessaires. La fin de lecture couvre à elle seule tous les cas,
mais elle tourne en tâche de fond : quitter l'application ne lui laisserait pas
le temps de finir. `StopAsync` attend donc l'arrêt, et une réclamation à usage
unique par session empêche le double aller-retour.

**L'ordre compte.** L'arrêt du jeu vient après le départ de scrcpy, jamais
avant : c'est scrcpy qui prévient son serveur, et le serveur qui rend
l'afficheur virtuel. Une épreuve le vérifie en observant l'état du processus au
moment précis de l'arrêt, plutôt qu'après coup.

### Deux réserves

**Ce qu'on n'a pas ouvert, on ne le ferme pas.** Une session qui échoue avant
d'avoir rien lancé ne doit pas arrêter un jeu qui tournait parce que quelqu'un y
jouait sur le téléphone. La session porte donc un marqueur, posé au moment où
nous lançons le jeu.

**Un délai court et explicite.** Le défaut d'une commande ADB est de vingt
secondes, alors que l'application entière s'arrête en huit : quitter avec un
téléphone injoignable aurait figé la fermeture. Deux secondes, ce qui est
généreux au vu du coût réel mesuré ensuite.

### Le réglage, et pourquoi il n'est pas dans les sessions nommées

Le comportement est destructif d'une session de jeu : sans interrupteur, une
fermeture par mégarde coûterait une reconnexion sans recours. La case est donc
là, cochée par défaut, à côté du son.

Elle n'est **pas** portée par `StoredLaunchProfile`, et c'est délibéré. Une
session nommée décrit un environnement de jeu, pas les habitudes de celui qui
s'en sert. Un profil qui réimposerait ce choix à chaque lancement serait
exactement le piège rencontré la veille avec la qualité, où « Duo haute »
remettait Maximum sans que rien ne le dise.

Le lanceur s'abonne aux changements de réglages plutôt que de lire la valeur au
démarrage : sans cela, décocher la case en cours de partie n'aurait rien changé
avant le lancement suivant.

### Mesures sur l'appareil

| | Avant | Après |
| :-- | :-- | :-- |
| Une fenêtre fermée | le jeu survit | le jeu de ce profil s'arrête, les autres non |
| Toutes les fenêtres fermées | trois jeux vivants | aucun jeu sur le téléphone |
| Coût d'un arrêt | | 0,11 / 0,12 / 0,16 s |

Le coût mesuré est trois fois moindre que ce que j'avais estimé : quatre comptes
ouverts restent sous la seconde à la fermeture, loin des huit disponibles.

### Ce qui n'est pas fait

Le ménage au démarrage des jeux oubliés par une version précédente. Un balayage
tuerait aussi un jeu lancé à la main sur le téléphone, juste au moment où DT Hub
s'ouvre. Le besoin disparaît de lui-même : les oubliés ne s'accumulent plus.

## D92 - Une image plus petite ne répare pas une liaison qui saute

La veille, j'avais réduit la définition pour tenir dans la bande passante
(D90). Le reproche est revenu tel quel : « même en basse résolution et une seule
fenêtre de jeu, je lag ». Il était fondé, et il désignait la moitié du problème
que j'avais laissée de côté.

### Ce que les mesures ont écarté

**Le flux.** Les 2 et 3 septembre, quand c'était fluide, le journal montre
exactement les mêmes réglages qu'au test qui a motivé cette reprise :
`1920x1080 à 240 ppp, 60 ips, 11197 kb/s`. Le budget de liaison n'avait rien
rogné dans ce cas : il autorisait 15,1 Mb/s pour une session qui en demandait
11,2.

**Le téléphone.** Sur secteur, cent pour cent, économie d'énergie éteinte,
`Thermal Status: 0`, fréquences normales.

**Le PC.** Mesuré pendant une partie à deux fenêtres : `DtHub` à 0 %, scrcpy à
4,0 et 3,2 % d'un cœur sur douze.

**La boucle de géométrie.** C'était mon principal soupçon, et il était faux. La
surveillance de forme tourne toutes les 500 ms sur le fil d'interface et peut
envoyer un `SetWindowPos` bloquant vers scrcpy ; le code porte même la trace
d'un incident passé de ce genre. Une sonde temporaire a compté les corrections
pendant une minute, fenêtres ouvertes : **zéro sur cent vingt tics**. Piste
abandonnée, sonde retirée.

### Ce que les mesures ont désigné

La liaison, mais par sa régularité et non par son débit. Pendant une partie,
deux fenêtres ouvertes, écran de jeu immobile, à peine quatre mégabits sur un
lien qui en porte huit à treize :

| | Valeur |
| :-- | --: |
| Latence minimale | 4 ms |
| Latence moyenne | 39 ms |
| Latence maximale | **223 ms** |

Rien n'était saturé. C'est la seule irrégularité qui se voyait. Et une image
plus petite n'y change rien : c'est précisément pourquoi la correction de la
veille n'avait pas suffi.

### Trois corrections

**Un tampon d'affichage.** scrcpy expose `--video-buffer=ms`, dont sa propre
documentation dit qu'il « augmente la latence pour compenser la gigue ». Son
défaut est zéro, et DT Hub ne le passait pas : chaque pointe se voyait
intégralement. Le tampon se déduit maintenant de ce que la liaison vaut, avec
un plafond assumé de quatre-vingt-dix millisecondes au-delà duquel le clic
paraîtrait mou. En USB il vaut zéro : il n'y a pas de gigue à compenser, et la
latence brute est un cadeau qu'on ne gâche pas.

**Un budget qui suit vraiment la liaison.** La fraction retenue était constante,
appliquée à la vitesse *annoncée*. Or celle-ci ne bouge pas : 144 Mb/s dans les
deux états du même lien, alors qu'il portait vingt mégabits à -57 dBm et huit à
-66. Le budget promettait donc 21,6 Mb/s à une liaison qui n'en portait plus
huit. Il suit désormais la puissance reçue, calibré sur ces deux états mesurés.

**Des définitions que l'encodeur rendra vraiment.** Les côtés étaient arrondis
au pair, ce qui ne suffisait pas : l'encodeur rabote au multiple de huit
inférieur, en silence. Relevé dans le journal, demandé contre rendu :

```
2560x1440  ->  2560x1440
1920x1080  ->  1920x1080
1576x886   ->  1576x880
1426x802   ->  1424x800
```

Les définitions rondes tombaient juste ; celles que mon plafond de la veille
produisait ne tombaient jamais juste. L'écart n'est pas qu'esthétique : le
rapport d'image d'une session est calculé sur la taille **demandée**, et sert
ensuite à corriger la forme de la fenêtre. Demander une taille qu'on ne recevra
pas revient à poursuivre un rapport qui n'existe nulle part. L'alignement passe
à huit, et la demande vaut désormais le rendu.

### Une course supprimée en chemin

L'arrêt du jeu à la fermeture (D91) était réclamé après la mort de scrcpy. La
boucle de lecture, réveillée par cette mort, pouvait prendre la réclamation la
première ; la fermeture volontaire rendait alors la main sans rien attendre, et
quitter l'application aurait pu couper l'arrêt en plein vol. La réclamation est
désormais prise avant de toucher à scrcpy. Une épreuve qui passait seule mais
échouait en série a mis le doigt dessus.

### Ce qui vaut plus que tout le reste, et qui n'est pas de mon ressort

Le téléphone est sur la bande de 2,4 GHz, canal 1, partagé avec deux Freebox à
-62 et -67 dBm. La bande de 5 GHz du même routeur est à portée, à -63 dBm,
aussi bien que la 2,4 GHz à -59. Tout ce qui précède sert à bien se comporter
sur une mauvaise liaison ; rien ne remplace une bonne.

## D93 - Retirer l'adaptation qui n'avait pas gagné sa place

Reproche, après deux tours de correction : « ça saccade encore un peu mais la
qualité est vraiment pas top alors qu'on est en moyen ». Suivi de la question
qui tranche tout : sans notre application, scrcpy seul était plus rapide, plus
fluide et plus joli.

### La comparaison qu'il fallait faire

| | Définition | Débit |
| :-- | :-- | --: |
| scrcpy seul, écran natif du téléphone | 2712x1220 | 8 000 kb/s |
| Palier Moyen, tel qu'annoncé | 1920x1080 | 11 197 kb/s |
| Ce que l'application rendait après D90 et D92 | **1464x824** | **6 514 kb/s** |

L'adaptation à la liaison faisait donc descendre l'utilisateur **sous les deux
références à la fois**, sans le lui dire, alors qu'il avait choisi « moyen ».

### Pourquoi elle ne gagnait rien en échange

La mesure qui aurait dû être faite avant de l'écrire : pendant une partie, deux
fenêtres ouvertes, le trafic vidéo réel était de **4,2 Mb/s** sur une liaison
qui en portait 8 à 13. Les à-coups, eux, se produisaient à ce trafic-là.

La bande passante n'a donc jamais été le facteur limitant, et rogner la
définition ne pouvait rien contre des pointes de latence. L'adaptation coûtait
de la netteté et ne rendait rien. `QualityProfile.SharedOver`, `LinkBudget` et
leurs dix-sept épreuves sont retirés ; le palier choisi est rendu tel quel.

### Ce qui reste, et pourquoi

**Le tampon d'affichage.** C'est la seule mesure qui vise la cause constatée. Il
est recalibré sur la gigue **moyenne**, 39 ms, et non sur la pire, 223 ms :
couvrir la pire aurait demandé un quart de seconde de retard sur chaque clic. Le
plafond passe de quatre-vingt-dix à soixante millisecondes, et la liaison du
poste reçoit trente-cinq millisecondes au lieu de soixante, la mollesse ayant
été reprochée avant même que le plafond ne soit atteint.

**L'alignement des côtés sur huit pixels.** Sans coût, et il évite de demander à
l'encodeur une taille qu'il rabotera en silence.

**La lecture de la liaison.** Elle ne sert plus qu'à dimensionner le tampon, ce
qui est peu, mais c'est un appel de moins d'une demi-seconde une fois par
lancement.

### La leçon, écrite pour ne pas la répéter

Une adaptation automatique doit se juger sur ce qu'elle **gagne**, mesuré, et
non sur la cohérence de son raisonnement. Celle-ci était cohérente : la liaison
est partagée, le palier l'ignorait, le calcul était juste. Elle était aussi
inutile, parce que la grandeur qu'elle économisait n'était pas celle qui
manquait. Le premier réflexe aurait dû être de mesurer le trafic réel, ce qui
prend dix secondes et se lit dans `/proc/net/dev`.

Et une adaptation qui dégrade en silence un réglage que l'utilisateur a choisi
lui-même est doublement fautive : elle se trompe, et elle empêche de s'en
apercevoir.

## D94 - Ne pas affirmer une absence qu'on n'a pas vérifiée

Ouvrir l'onglet Appareils affichait « Aucun téléphone détecté », puis effaçait
le message une seconde plus tard. Le téléphone était pourtant là.

La cause tient en une ligne : le panneau ne sonde qu'à l'ouverture, et son
minuteur ne rend son premier verdict que trois secondes après. Entre les deux,
le bloc affichait sa valeur de départ, `NoDevice`. Ce n'était pas un état de la
liaison, c'était l'absence de mesure présentée comme un constat.

Une liste vide avant le premier balayage ressemble en tout point à une liste
vide après : dans les deux cas rien n'est là. Seule la différence entre « je
n'ai pas regardé » et « j'ai regardé, il n'y a rien » autorise à l'écrire, et
elle ne se lisait nulle part.

Les deux blocs concernés portent donc maintenant la marque du premier examen, et
restent muets tant qu'il n'a pas eu lieu. Le panneau sonde en outre dès son
ouverture au lieu d'attendre son premier tic, ce qui réduit le silence à la
durée d'un aller-retour ADB.

C'est la deuxième fois que ce défaut paraît sous une autre forme. La règle vaut
d'être écrite : un écran ne dit « il n'y a rien » que lorsqu'il a regardé.

## D95 - Le garde qui ne voyait qu'un mot en arrière

Reproche : certaines étapes ne sont pas des actions à faire. Fondé, et la cause
est le retrait du gras décidé le matin même. Il fallait le retirer, 153 guides
sur 777 ne rendaient aucune étape sans lui, mais il rattrapait au passage les
faux positifs grammaticaux que plus rien n'arrête ensuite.

### D'abord, se donner de quoi regarder

`audit-etapes.mjs` avait déjà la bonne idée : il découpe la règle réelle dans
`quest-bridge.js` et l'exécute, donc il ne peut pas diverger d'elle. Il lui
manquait de garder ce qu'il voyait. Il écrit maintenant, pour chacun des 782
guides, chaque étape retenue avec son texte entier et ce qui l'a retenue, et il
garde le corpus sur disque pour que les essais suivants ne coûtent plus rien au
site. C'est ce que D76 regrettait de n'avoir pas fait.

### Le défaut principal

Le garde des sujets annule un impératif quand le mot d'avant est un sujet :
« vous validez » n'est pas un ordre. Mais il ne regardait qu'**un** mot en
arrière, et un pronom suffisait à le tromper :

> Ce dernier vous confie qu'il est dans le donjon, et **vous lui faites** part
> du mal être de Tira.

Du récit, compté comme étape. Le code connaissait ce défaut : son commentaire
sur `aurez` dit que « le pronom élidé s'intercale entre *vous* et *aurez* ». Il
l'avait contourné en mettant deux verbes sur liste noire. Le garde franchit
maintenant les pronoms compléments avant de chercher son sujet. Quatre-vingt-
quatorze paragraphes des 782 guides étaient dans ce cas, tous du récit, relus
un à un.

### Le défaut que la table de cas a trouvé, et qui datait

La règle n'avait aucune épreuve : elle est en JavaScript, et le dépôt n'a pas de
quoi en exécuter. La sonde porte donc désormais une table de cas tirés du
corpus, avec le verdict attendu, et rend un code de sortie non nul si la règle
s'en écarte.

Elle a servi dans la minute. `ne` et `n'` étaient rangés parmi les sujets, pour
« vous ne partez pas ». Conséquence : **tout impératif négatif était invisible**.
« N'oubliez pas de lui reparler une seconde fois ! », « Ne vendez pas votre Slip
Iholo », « Ne finissez pas le donjon » n'étaient pas des étapes. Ce n'est pas la
négation qui distingue le présent de l'ordre, c'est le sujet : la négation se
franchit donc comme un pronom, et le sujet se cherche derrière elle.

### Les faux amis complétés

`aurez` et `serez` étaient seuls de leur espèce. S'y ajoutent les imparfaits et
les conditionnels des mêmes verbes irréguliers, `saviez`, `aviez`, `étiez`,
`seriez`, `pourriez`. La justification tient en une ligne : pour ces verbes-là
l'ordre s'écrit autrement, « sachez », « ayez », « soyez », donc aucune de ces
formes ne peut en être un. La terminaison `-iez` ne dit rien à elle seule, et il
ne fallait surtout pas s'en servir : « remerciez », « oubliez » et
« privilégiez » sont de vrais ordres, et rien dans leur forme ne les sépare de
« affrontiez ».

### Comptes

| | Étapes | Guides muets |
| :-- | --: | --: |
| Avant, avec le gras exigé | 3 275 | 159 |
| Après le retrait du gras | 4 506 | 30 |
| Après ce resserrement | **4 440** | **30** |

Soixante-six étapes de moins, et pas un guide de plus rendu muet. Le détail est
sur disque, famille par famille.

### Ce qu'on n'a pas fait

Les lignes qui disent où ramasser un objet restent des étapes, sur décision de
l'utilisateur : « La Page de journal trempée de bave se trouve en [21,8] dans le
coffre à côté du bateau. » Ramasser les cinq pages est bien ce qu'il faut faire,
et chaque ligne porte une coordonnée qu'on perdrait à les fondre.

Les quatre lignes « X vous lancera *telle quête* » ont été mesurées avant d'être
écartées : quatre occurrences dans tout le site, un seul guide. Une règle pour
cela aurait coûté plus qu'elle ne rend, et l'intention était de les retirer.

### Une leçon de méthode, encore

La fonction du rapport qui nomme le verbe déclencheur avait gardé l'ancien
garde. Elle a donc désigné des verbes que la règle avait écartés, et j'ai cru
deux corrections en échec avant de m'apercevoir que c'était l'instrument qui se
trompait. Un instrument faux est pire que pas d'instrument, puisqu'on le croit.
Il emprunte maintenant les listes de la règle plutôt que d'en recopier le
contenu.

## D96 - Prévenir l'interface après avoir posé le cadre, pas avant

Avec une fenêtre libre et un compte logé en onglet, les deux touches de
rangement, empiler et mettre côte à côte, disparaissaient. Il y avait pourtant
bien deux fenêtres à ranger, et la règle le disait déjà : « le cadre à onglets
compte pour une fenêtre ».

La règle était juste, l'ordre des gestes ne l'était pas. Dans `SetTabbedAsync`,
l'événement qui fait recalculer les touches partait à la ligne 1642, et le cadre
n'était créé qu'à la ligne 1651. Au moment où l'interface comptait, le cadre
n'existait pas encore : `FrameMoves` le voyait absent, le compte tombait à un, et
les touches se retiraient. Rien ne repassait ensuite.

L'événement est donc levé une seconde fois, après l'arrimage ou le détachement.
C'est celle-là qui compte.

Les deux commandes elles-mêmes n'avaient rien à corriger : `TileAsync` laisse
déjà sa moitié d'écran au cadre selon qu'il est au premier plan ou non, et
`StackOnActiveAsync` prend le cadre pour référence quand on le regarde. Seule
leur visibilité était en cause, et le raccourci clavier, lui, avait toujours
fonctionné.

### Ce qui reste sans garde

Le compte des fenêtres à ranger vit dans le projet d'interface, que la suite
d'épreuves ne référence pas. Le défaut n'était d'ailleurs pas dans la formule
mais dans le moment où on la relit, ce qu'une épreuve sur la formule n'aurait
pas vu. Noté faute de mieux.

## D97 - Griser à l'instant du clic, pas à la prise du verrou

Reproche : en ouvrant un compte, les autres ne se bloquent pas tout de suite et
leur bouton reste cliquable un moment.

Le verrou d'ouverture est par appareil, et il annonce son occupation à
l'interface. Mais il ne se prend qu'au bout du préambule : relecture des
comptes, découverte des appareils, lecture de la liaison. Relevé dans le
journal, **deux secondes et trois dixièmes** entre le début d'une ouverture et
la ligne qui suit la prise du verrou. Pendant tout ce temps l'appareil n'était
officiellement pas occupé, et rien ne grisait les voisines.

La ligne cliquée, elle, se grisait bien tout de suite : son indicateur est posé
avant le premier `await`. Il manquait le même geste pour les autres lignes du
même téléphone.

L'engagement est donc pris à l'instant du clic, dans le même coup de peinture,
et rendu quand l'action se termine. Il ne décide de rien : le verrou reste seul
juge de qui passe. Il ne fait que dire à l'écran ce qui est déjà décidé.

### Et le préambule lui-même

Le même reproche portait sur sa durée. Deux gestes :

La lecture de la liaison, ajoutée le jour même, coûte 0,46 s mesuré et se
trouvait sur le chemin de chaque ouverture. Elle est gardée une minute : un
réseau change, et c'est quand il change qu'il faut le relire, mais ouvrir deux
comptes coup sur coup n'a pas à payer deux fois la même réponse.

Le reste, environ 1,85 s, n'était pas mesuré, et je n'allais pas l'optimiser au
jugé après m'être déjà trompé deux fois ainsi dans la journée. Le préambule
écrit maintenant son propre détail dans le journal, poste par poste. La
prochaine ouverture dira où le temps passe, et la correction suivra la mesure.

### Reprise : l'engagement tenait bien trop longtemps

Corriger la fenêtre de clic avait introduit pire que le mal. L'engagement était
rendu à la fin de l'action, alors que le verrou, lui, se rend dès que
l'afficheur existe. Les voisines restaient donc grisées pendant tout le
lancement du jeu et le placement de la fenêtre, une bonne seconde de plus
qu'avant ma correction.

L'engagement ne couvre plus que ce pour quoi il a été fait : l'attente **avant**
la prise du verrou. Dès que le verrou se prend, il cède la place et c'est lui
qui décide, comme avant.

Et fermer n'engage plus rien. Fermer ne passe pas par le verrou d'ouverture,
deux fermetures ne se gênent pas, et griser les voisines obligeait à fermer un
compte à la fois.

### Ce qu'il ne faut pas faire, et pourquoi

Rendre le verrou plus tôt encore a été mesuré avant d'être écarté. Le verrou est
gardé jusqu'à la création de l'afficheur virtuel ; le signal précédent, le
serveur prêt, arrive **191, 208 et 264 ms plus tôt** sur trois essais. Un quart
de seconde gagné sur une attente qui en dure une à deux, contre le risque de
faire pousser deux serveurs scrcpy à la fois, ce qui tue la première session sur
un « Server connection failed ». Le compte n'y est pas.

## D98 - Reprendre le profil vide plutôt que refuser

Reproche : impossible d'ajouter un compte, alors que c'était possible avant.

Le refus venait de nous, et il était fondé sur une vraie limite : Android
n'accepte **qu'un seul profil géré** par compte principal, ce qu'il dit
lui-même, « Cannot add more profiles of type android.os.usertype.profile.MANAGED
for user 0 ». Le profil existait, donc l'ajout était refusé. Rien d'anormal
jusque-là.

Sauf que ce profil ne portait plus le jeu. Relevé sur le téléphone :

```
profil 0    jeu présent      principal
profil 10   jeu ABSENT       android.os.usertype.profile.MANAGED
profil 999  jeu présent      Second Space
```

Le journal l'avait d'ailleurs annoncé une demi-heure plus tôt, « Le jeu n'est
plus installé sur ce profil Android », sans que rien ne relie les deux.

L'unique place qu'Android accorde était donc occupée par un profil qui ne
servait à rien, et refuser laissait sans recours : impossible d'ajouter un
compte, impossible de deviner qu'il fallait d'abord réparer celui-là, et le
message parlait d'activer les applications dupliquées, ce qui n'aurait rien
changé.

Le profil est maintenant repris : le jeu y est posé et le profil démarré, par le
même chemin que pour un profil neuf. Il garde son nom, qu'ADB ne sait pas
changer, et le message le dit plutôt que de laisser croire qu'un compte est né.

Le refus demeure quand le profil porte le jeu : là, il n'y a effectivement rien
à faire, et c'est la limite d'Android qui parle.

### Ce que l'épreuve a demandé au faux

Vérifier la reprise demande que le téléphone change d'avis : le paquet est
absent, on l'installe, il est présent. Le faux client ADB ne savait rendre
qu'une sortie fixe par commande, et l'épreuve échouait donc toujours après
l'installation. Il sait maintenant rendre une suite de sorties, la dernière
valant pour les appels suivants.

## D99 - L'association aboutit souvent après qu'on a cessé de regarder

Reproche : la fenêtre d'association reste ouverte alors que l'appairage a
marché. Le journal montre deux appairages réussis à trois minutes d'écart sur le
même téléphone : le second n'a servi qu'à réessayer ce qui avait déjà abouti.

La fenêtre se ferme bien, mais seulement sur une **vraie connexion**, et c'est
volontaire : elle se fermait autrefois dès que le code était accepté, en
annonçant que le téléphone se connecterait tout seul alors qu'il ne l'était pas,
et en jetant le message qui disait quoi faire.

Le défaut est ailleurs. Accepter le code et être joignable sont deux choses, et
la seconde arrive par le réseau, quand le téléphone s'annonce en mDNS. Cette
annonce vient souvent après que la tentative a rendu la main : le résultat dit
alors « appairé, port inconnu », la fenêtre attend un port, et personne ne
regarde plus. Le téléphone se connecte pourtant une poignée de secondes plus
tard, et rien ne le remarque.

La fenêtre balaie déjà le réseau toutes les deux secondes pour trouver les
téléphones qui affichent un code. Ce balayage demande maintenant aussi, quand un
code vient d'être accepté, si ce téléphone-là s'annonce enfin ; le cas échéant
il s'y connecte et la fenêtre se referme comme sur une réussite immédiate.

L'hôte est comparé, et non pas simplement « quelque chose s'est connecté » : un
autre téléphone déjà associé peut s'annoncer au même moment, et refermer la
fenêtre sur son dos donnerait à croire que l'association vient d'aboutir.

### Trouvé en chemin

Le message « Association en cours… » était écrit en dur dans le modèle, en
français, alors que l'application se donne trois langues. Il a sa clef comme
les autres.

## D100 - Une absence n'est pas une panne

Sur un poste sans téléphone branché, l'onglet Appareils affichait deux blocs qui
disaient la même chose. Le premier, « État de la connexion », en cinq lignes
avec un bouton « Que faire ? ». Le second, « Aucun appareil détecté », en deux
lignes juste en dessous. Pour le même néant.

Le bloc d'état a été écrit pour expliquer ce que personne ne peut deviner : un
appareil vu mais pas encore autorisé, un pilote qui refuse, un descripteur USB
illisible, les outils Android absents. Ces cas-là méritent cinq lignes.

Mais n'avoir aucun appareil n'en fait pas partie. C'est l'état de repos de
l'application, celui qu'on trouve en l'ouvrant sans avoir rien branché. Le
signaler dans un bloc d'alerte fait passer une absence pour un problème, et la
liste des comptes le dit déjà, plus brièvement et au bon endroit.

`ConnectionCheck.NeedsExplaining` écarte donc deux verdicts sur huit : le
téléphone qui répond, qui n'appelle aucun commentaire, et l'absence
d'appareil, qui n'appelle qu'une phrase et l'a déjà.

### Au passage, deux astuces qui parlaient dans le vide

« Une fenêtre se fige au bout d'un moment ? » et « La souris ne fait rien dans
la fenêtre ? » restaient affichées sans téléphone joignable. Elles parlent
toutes deux d'une fenêtre de jeu ; sans téléphone il n'y en a aucune. Elles
attendent maintenant qu'il y ait de quoi les lire.

Les deux conditions, l'onglet et le téléphone, tiennent dans deux panneaux
imbriqués : elles s'ajoutent, elles ne se remplacent pas. Une première tentative
avait remplacé l'une par l'autre, ce qui aurait fait paraître ces astuces sur
tous les onglets.

## D101 - Une colonne de prérequis n'est pas un ordre de lecture

Reproche : dans « Le théâtre des gobelins », « suivant » menait de « Titi
Gobelait le magobelin » à « Manque de moule », en sautant « Un avenir de krotte
de Trooll ».

Le catalogue donne l'ordre du succès :

```
 4  Titi Gobelait le magobelin       prérequis : aucun
 5  Un avenir de krotte de Trooll    prérequis : aucun
 6  Manque de moule                  prérequis : Titi Gobelait le magobelin
```

Et `QuestNeighbourhood` calculait bien Titi puis Krotte : son tri est
topologique, avec l'ordre de jeu pour départager, et il place Krotte avant
Moule.

C'est la vue qui défaisait ce calcul. La page du site publie en pied d'article
une colonne que `SetPage` prenait pour parole d'évangile, avec ce commentaire :
« C'est lui qui fait foi : il connaît sa propre progression mieux que l'ordre
que nous recalculons. »

La colonne relevée sur la page de Titi dit ceci :

> Quêtes et jalons **suivants** : Objectif : Réaliser le succès Le théâtre des
> gobelins - Manque de moule

Son titre dit tout : ce sont les quêtes et jalons qui **suivent** au sens des
prérequis, c'est-à-dire ce que celle-ci débloque. Ce n'est pas l'ordre dans
lequel on lit un succès. Les deux se ressemblent le plus souvent, et diffèrent
dès qu'une quête de la liste n'exige rien.

La liste garde donc la main à l'intérieur de ses bornes, et le site ne complète
plus que là où elle se tait : la première quête n'a pas de précédente, la
dernière pas de suivante, et une quête sans succès n'a ni l'une ni l'autre.
C'est exactement ce que `QuestNeighbourhood` disait déjà faire dans son propre
résumé, et que la vue contredisait ensuite.

`NextFromList` et `PreviousFromList` se déduisent du rang, déjà calculé, et
disent qui a le dernier mot.

### Combien de quêtes étaient concernées

Pas seulement celle-là. Sur les 498 quêtes rattachées à l'un des 115 succès,
**55** avaient plus loin dans leur liste une quête qui les exige, sans être
l'immédiate suivante. Toutes pouvaient donc faire sauter au moins une quête.

## D102 - Demander un profil cloné, et dire quand on ne l'a pas

Un utilisateur a vu apparaître dix-sept icônes à valise sur son écran
d'accueil, et le jeu marqué comme application professionnelle plutôt que comme
application clonée. Il n'avait rien demandé de tel.

La cause tenait en un mot de la ligne de commande. DT Hub envoyait :

```
pm create-user --profileOf 0 --managed "Compte 3"
```

Et l'aide d'Android, relevée sur l'appareil, dit ce que fait ce raccourci :

> `--managed` is shorthand for `--user-type android.os.usertype.profile.MANAGED`

C'est donc un **profil professionnel** qui était demandé. La valise est la
marque qu'Android colle sur toute application qui en dépend, et le garnissage
automatique est le propre de ce type : il est fait pour un téléphone
d'entreprise, où l'employé doit retrouver sa messagerie, son agenda et son
magasin. Personne ne l'avait choisi ; c'était le défaut hérité.

### Ce que la mesure a montré

Sur le téléphone de référence, trois profils coexistaient :

| profil | type | paquets |
| :-- | :-- | --: |
| principal | `full.SYSTEM` | 479 |
| créé par DT Hub | `profile.MANAGED` | **359** |
| Second Space de l'utilisateur | `profile.CLONE` | **22** |

Le profil cloné est celui que les surcouches emploient pour dupliquer une
application. Il porte le jeu tout aussi bien, et le téléphone n'y installe
presque rien.

Les deux types sont plafonnés de la même façon, `mMaxAllowedPerParent: 1` :
une place clonée, une place professionnelle.

### La règle retenue

Le cloné d'abord, toujours. Le professionnel seulement si la place clonée est
prise, et **jamais en silence** : le message de réussite dit alors que le
profil est professionnel, que ses icônes porteront une valise, et qu'Android y
installera ses propres applications. Ce qui se voit sur l'écran d'accueil ne
doit pas être une surprise.

Si les deux places sont prises, un profil qui n'a plus le jeu est repris, comme
avant. Mais jamais tant qu'une place reste libre : créer vaut mieux que
réquisitionner le Second Space de quelqu'un, qui existe souvent pour de tout
autres raisons que les nôtres. Une première version de ce changement le faisait,
et une épreuve l'a rattrapée.

De même, une création refusée alors qu'une place était libre se dit telle
quelle : c'est le téléphone qui a refusé, et bricoler une reprise masquerait
l'erreur.

### Ce qui n'a pas pu être éprouvé sur l'appareil

Le chemin normal, celui qui crée un profil cloné, ne l'a pas été : sur le
téléphone de référence la place clonée est occupée par le Second Space de son
propriétaire, et provoquer une création réussie pour voir aurait posé chez lui
un profil dont il ne veut pas. Les deux chemins sont couverts par des épreuves,
et la syntaxe employée est celle que l'aide du téléphone publie.

## D103 - Un profil par défaut doit se voir sans ouvrir la bulle

Le bouton « Profils » disait la même chose qu'un profil soit retenu pour le
démarrage ou non. Rien ne distinguait « aucune session nommée » de « Duo haute
s'appliquera au prochain lancement », et il fallait déplier la bulle pour le
savoir.

Ce n'est pas un détail d'affichage. Un profil par défaut décide des comptes qui
s'ouvrent, de la qualité, du zoom et de l'ancrage. Nous en avons fait
l'expérience le jour même : la qualité repassait en maximale à chaque
lancement, et il a fallu lire le fichier de réglages pour comprendre que « Duo
haute » la réimposait. Le bouton, lui, ne disait rien.

### Ce que porte le bouton

Le nom du profil retenu, à la place du mot générique, et son signet se remplit.

Le signal n'est pas inventé : la ligne du profil par défaut, dans la bulle,
remplit déjà son étoile en couleur d'accent. Le bouton reprend le même
vocabulaire sur son icône plutôt que d'ajouter un symbole de plus.

Le nom est coupé s'il déborde, un profil pouvant en compter quarante
caractères, et l'info-bulle le donne alors en entier.

### Actif veut dire par défaut

Un profil peut aussi être appliqué à la main depuis la bulle, sans être retenu.
Ce cas a été écarté, et pour une raison qui se vérifie dans le code : le nom du
profil réellement appliqué n'est conservé nulle part. Ni le document de
réglages ni aucun service ne le retient, seul le journal le trace. Le montrer
aurait demandé d'inventer cet état, et le bouton aurait alors dit deux choses
différentes pour une même configuration selon qu'on venait de redémarrer ou non.

Le profil par défaut, lui, est écrit dans les réglages : le bouton dit la même
chose à chaque ouverture du panneau.

### Où vit la règle

Le libellé, « le nom du profil retenu ou le mot générique », est descendu dans
`LaunchProfiles`, à côté de `Normalize` et `Find`, parce que le modèle de vue
n'est pas atteignable par la suite d'épreuves : elle vise `net10.0` quand
l'application vise `net10.0-windows`. La normalisation y est la même que
partout ailleurs, faute de quoi le bouton et la ligne mise en accent auraient pu
diverger sur un espace de bord.

Le nom affiché est d'ailleurs pris sur la ligne elle-même et non sur le réglage,
pour la même raison : ce que le bouton annonce est exactement ce que la liste
montre.

## D104 - Une absence qu'on peut prouver

Deux plaintes, deux causes, et un même endroit : le balayage des comptes.

### Le compte fantôme

Désinstaller le jeu dans un profil du téléphone, sans supprimer le profil,
laissait le compte affiché indéfiniment, au redémarrage comme en cours de route.

Le nettoyage existait pourtant, mais il ne couvrait qu'un cas : la disparition
du **profil** de `pm list users`. Son commentaire disait la règle et sa raison,
« On ne se fie pas à l'absence du jeu, on se fie à la disparition du profil ».

Cette prudence était fondée, et pour un motif qui se lisait quelques fichiers
plus loin. `ListInstalledAsync` attrapait l'erreur ADB et rendait une liste
vide :

```
catch (AdbException)
{
    // Un profil qui refuse la question est simplement considéré comme
    // dépourvu du jeu : rien ne justifie de faire échouer le balayage.
    return [];
}
```

Un profil qui n'avait pas su répondre était donc indiscernable d'un profil ayant
répondu « rien ». S'y fier pour effacer un compte l'aurait perdu au premier
hoquet. La donnée nécessaire existait ; elle était jetée.

Elle ne l'est plus. `TryListInstalledAsync` rend `null` quand la question n'a
pas abouti, et la découverte tient un second relevé à côté des profils lus :
ceux qui ont **répondu** sans le jeu. L'oubli s'appuie sur celui-là, avec la
même garde que son aîné : rien n'est conclu d'un silence.

Un compte oublié perd son nom choisi et ses réglages, comme lorsque son profil
entier disparaît. C'est la contrepartie, et elle était déjà celle du cas voisin.

### Le compte neuf qui se faisait attendre

`AddAccountAsync` rafraîchissait bien la liste en sortant, mais le balayage ne
redécouvre que si son cache est vide, si la signature des appareils a changé, ou
si l'intervalle de redécouverte est écoulé, quinze à soixante secondes selon le
palier. Après une création, rien de tout cela n'était vrai : le cache était
repris tel quel et le compte n'apparaissait qu'à la minute suivante. Le geste
qui manquait existait déjà dans `ActOnAsync`, jeter le cache avant de
rafraîchir.

### Éprouvé sur l'appareil

Le cas a été rejoué en entier sur le téléphone de référence, profil professionnel
« Compte 3 » :

```
comptes mémorisés : [0, 999]
pm install-existing --user 10        →  [0, 10, 999]   apparu en moins de 45 s
pm uninstall --user 10               →  [0, 999]       oublié au balayage suivant
profils toujours présents sur le téléphone : 3
```

Le mécanisme ne regarde ni le type de profil ni la façon dont il est né : cloné
ou professionnel, il se comporte pareil.

### Une trace qui mentait

Le journal annonçait « leur profil Android n'existe plus » pour tout oubli. Avec
deux motifs, il fallait le dire autrement : le profil a disparu, ou le jeu n'y
est plus installé.

## D105 - Rompre une association, c'est s'en souvenir

« Rompre l'association avec cet appareil » ne rompait rien. Le téléphone restait
affiché, revenait au balayage suivant, et se retrouvait là après un redémarrage
complet, y compris quand l'association avait été retirée depuis le téléphone.

Trois mécanismes le ramenaient, et le geste n'en coupait aucun.

### Ce qui gardait la trace

Le registre ne connaissait que des appareils **présents** : oublier, c'était
effacer, donc ne plus rien savoir. Or effacer ne suffit pas quand une autre
source réinscrit. Et il y en avait une, à chaque balayage :

```
await _registry.UpsertRangeAsync(merged, cancellationToken);
```

`ForgetDeviceAsync` retirait bien l'entrée. Le balayage la remettait une seconde
plus tard, le téléphone étant toujours joignable. Pire, ce balayage était celui
que le bouton lui-même déclenchait : la rupture se défaisait dans le geste qui
la demandait.

À cela s'ajoutait le cache de la liste, jamais jeté avant le rafraîchissement,
si bien que les lignes tenaient jusqu'à l'intervalle de redécouverte. C'est le
défaut corrigé en D104 pour l'ajout d'un compte, au même endroit.

Le registre gagne donc une liste d'identifiants **écartés**. Ce sont des numéros
de série matériels et non des adresses : une adresse change à chaque bail
réseau, et la rupture doit y survivre.

### Filtrer le registre ne suffisait pas

Premier correctif écrit, premier correctif faux : l'écart ne filtrait que
l'écriture au registre, et la découverte rendait toujours l'appareil à
l'affichage. Une épreuve consacrait même cette erreur, en vérifiant que la ligne
restait présente. Le registre était propre et l'écran mentait.

L'écart porte maintenant sur le balayage entier, découverte et souvenir, parce
que la coupure ADB ne tient pas éternellement : le serveur rejoint de lui-même
un téléphone qui s'annonce et dont il garde la clé. Mesuré, justement, en
rétablissant l'état après l'épreuve :

```
adb disconnect 192.168.1.16:44477    →  disconnected
adb devices  (30 s durant)           →  vide
puis, plus tard, sans rien demander  →  192.168.1.16:44477              device
                                        adb-SERIAL0123456789-1V3FXQ...  device
```

### Deux transports, pas un

Le téléphone de référence en occupait bien deux : celui de son adresse, et celui
de son nom mDNS, qu'ADB ouvre seul en découvrant l'annonce. Couper le premier
laissait le second ouvert. `DisconnectDeviceAsync` liste donc les transports et
coupe tous ceux qui mènent à l'appareil, en plus de son adresse mémorisée.

### Un analyseur qui ne lisait qu'une forme sur deux

La reconnexion automatique devait sauter les annonces écartées, en tirant le
numéro de série du nom mDNS. Elle ne sautait rien : `HardwareSerialFrom` exige
le suffixe de service, absent de la colonne « nom » de `adb mdns services`.

```
adb devices        adb-SERIAL0123456789-1V3FXQ._adb-tls-connect._tcp
adb mdns services  adb-SERIAL0123456789-1V3FXQ       _adb-tls-connect._tcp
```

Le suffixe reste exigé là où il tranche, dans `adb devices`, où il distingue une
annonce d'un numéro de série ordinaire. La colonne d'une annonce, elle, est déjà
triée par ADB : `HardwareSerialFromInstance` s'en remet à cela.

### Une lecture, pas deux

Le registre relit `devices.json` à chaque demande, par choix assumé : quelques
dizaines d'entrées, et aucune divergence possible si le fichier est modifié à la
main. Réclamer les mémorisés puis les écartés séparément le faisait donc lire
deux fois par balayage.

`GetSnapshotAsync` rend les deux d'une seule lecture, et une épreuve compte les
accès pour qu'un balayage n'en demande jamais plus d'un.

### Ce que la rupture ne fait pas

**Rien contre la clé d'ADB.** Elle est partagée par tous les téléphones associés
à ce PC : la retirer les romprait tous.

**Rien côté téléphone.** Sa liste d'appareils associés vit dans
`/data/misc/adb/`, illisible sans root. La confirmation le dit désormais au lieu
de le taire : « Le téléphone garde sa propre liste : retirez-y ce PC depuis
"Débogage sans fil" si vous voulez l'en effacer aussi. »

Une seule chose lève l'écart, une nouvelle association depuis la fenêtre prévue
pour cela. C'est le retour en arrière explicite qui a été choisi.

### Éprouvé sur l'appareil

L'écart a été posé à la main dans le registre, l'application lancée, et l'état
d'avant rétabli ensuite sans qu'aucun code n'ait été redemandé :

```
adb devices        →  192.168.1.16:44477  device
registre           →  devices: [], discarded: ["SERIAL0123456789"]
DT Hub             →  « Aucun appareil détecté »
registre après     →  inchangé, aucune réinscription
```

L'épreuve par le bouton lui-même reste à faire de la main de l'utilisateur :
elle laisse désassocié, et seul le code affiché sur le téléphone permet de
revenir.

## D106 - Une fenêtre de jeu se pose une fois

À l'ouverture d'un compte, la fenêtre paraissait à un endroit puis sautait à un
autre. La plainte portait sur un décalage de droite à gauche, à l'ouverture
comme à la relance par le bouton de redémarrage.

Il y avait bien un défaut de placement, décrit plus bas, et il est corrigé. Mais
**ce n'est pas lui qu'on voyait**, et le dire est le premier enseignement de
cette décision : deux causes se superposaient, l'une mesurable en position,
l'autre invisible à une sonde de position.

### Ce que la mesure a montré

Une sonde relevant la position de la fenêtre toutes les vingt millisecondes :

```
  5885 ms   DT Hub Principal   -11,268   2522x1462
  6086 ms   DT Hub Principal     0,313   2522x1462
```

Onze pixels à droite, quarante-cinq vers le bas. Ce sont exactement la bordure
gauche et la barre de titre.

### La cause

`--window-x` et `--window-y` visent la **zone client**, pas le cadre. Vérifié
sur scrcpy seul, sans DT Hub :

```
demandé   --window-x=186 --window-y=284
observé   cadre en (175, 239), soit client en (186, 284)
```

DT Hub y passait le coin extérieur voulu. La fenêtre naissait donc décalée d'un
cadre, et deux replacements la ramenaient ensuite, dont un qui se voyait.

### Deux replacements, et un seul se voyait

`ApplyLayoutAsync` repose chaque fenêtre qui vient d'ouvrir. Ce n'était pas lui
le coupable : son rectangle était déjà le bon, et son déplacement ne corrigeait
rien de visible.

Le saut venait de `PrepareWindow`, qui repose la fenêtre avant que le jeu ne
s'ouvre. Il visait les coordonnées transmises à scrcpy, c'est-à-dire celles de
la zone client, en les traitant comme celles du cadre.

Corriger le seul placement transmis à scrcpy ne suffisait donc pas, et l'a même
aggravé : la fenêtre naissait juste, `PrepareWindow` la décalait, le placement
final la ramenait. Trois positions au lieu de deux, mesurées comme les autres :

```
  6298 ms   0,313
  6449 ms   11,358
  6812 ms   0,313
```

### Ce qui a été fait

Le cadre devient un objet à lui, `WindowFrame`, qui porte le décalage du coin
en plus de l'encombrement. Il ne portait que la largeur et la hauteur, ce qui
suffisait à dimensionner l'afficheur mais laissait le coin sans réponse.

`ComputePlacement` en tire la zone client à demander à scrcpy. `PrepareWindow`
en retire le décalage pour viser le cadre. Et les deux replacements sautent un
déplacement sans objet, comme le faisait déjà le redimensionnement.

Après, sur le même appareil, une seule position pour toute la vie de la
fenêtre :

```
  6207 ms   DT Hub Principal    0,313   2522x1462
```

### Ce qu'on voyait vraiment

Le correctif posé, la fenêtre ne se déplaçait plus du tout, et le décalage
restait. La sonde regardait la mauvaise chose : elle relevait la position, et
la position ne bougeait pas.

Un film du bord gauche, quarante-cinq images par seconde, a montré l'autre
cause. La fenêtre naît à quatre-vingt-quinze pour cent de sa taille, translucide,
et grandit jusqu'à son rectangle en cent quatre-vingt-dix millisecondes. C'est
l'animation d'ouverture du compositeur de Windows, celle de toutes les fenêtres
de toutes les applications. Sur une fenêtre de deux mille cinq cents pixels de
large, ces cinq pour cent font glisser le bord gauche de cent vingt pixels : ce
que l'œil lit comme un décalage de droite à gauche.

DT Hub ne peut pas l'en empêcher, faute de créer la fenêtre lui-même. Trois
tentatives, trois échecs mesurés :

| Tentative | Résultat |
| :-- | :-- |
| `DWMWA_TRANSITIONS_FORCEDISABLED` dès que la fenêtre paraît | L'animation se joue quand même, entière |
| Garer la fenêtre hors champ puis la poser | scrcpy la ramène et la rétrécit : demandée en (11, 2400) de 2500x1406, elle naît en (0, 1570) de 1681x975 |
| La rendre transparente le temps de l'animation | Le style ne prend qu'une fois l'animation finie : elle se joue, puis la fenêtre clignote |

L'animation est composée par DWM à partir d'une capture, et ne s'interrompt pas
de l'extérieur.

Le seul levier est le réglage de Windows, qui appartient à l'utilisateur et non
à l'application. Vérifié en le posant à zéro le temps d'un film, puis rétabli :
la fenêtre paraît alors en deux images, vingt-quatre millisecondes, au lieu de
quinze images et cent quatre-vingt-dix millisecondes.

### Ce qui n'a pas été touché

**Le réglage d'animation de Windows.** Il vaut pour toutes les applications du
poste, et une application qui le change pour son propre confort décide à la
place de son utilisateur. Il est dit, pas posé.

**Le panneau de réglages.** Il a été soupçonné puis mis hors de cause par la
mesure : sa fenêtre est bien montrée avant d'être placée, mais son opacité est
nulle jusqu'au placement, et son premier rendu vient après.

```
SONDE avant Show        0.01 ms
SONDE apres Show      366.50 ms   Left=253
SONDE deplacement     372.42 ms   Left=2037
SONDE opacite rendue  373.18 ms
SONDE rendu           407.76 ms   Left=2037, Opacity=1
```

**Le pré-placement lui-même.** Son commentaire annonçait une fenêtre « garée
hors écran » parce que « scrcpy recentre la sienne à la première image ». La
mesure ne montre aucun recentrage sur scrcpy 4.1, mais le retirer sur cette
seule observation aurait été un pari : il est gardé, et vise désormais le bon
coin.

## D107 - Constater ce qu'aucun message n'annonce

D88 laissait deux chantiers ouverts. Celui-ci était le plus coûteux : « le
symptôme n°1, et il est silencieux par nature ». L'image passe, la fenêtre
s'ouvre, le clic ne fait rien, et il n'y a aucune erreur parce qu'il n'y a
aucune faute : ADB accepte d'afficher, pas d'injecter.

La fiche nommait la cause depuis D88. Elle ne savait pas la constater, et
l'utilisateur essayait donc les trois remèdes au hasard.

### La sonde, et pourquoi celle-là

`adb shell input keyevent 0`. La touche zéro est celle qu'Android appelle
« inconnue » : elle est acceptée partout et ne déclenche rien nulle part. Ce
n'est pas une commande de jeu, c'est une question posée au système, et le shell
de scrcpy a exactement les mêmes droits que celui-là. Elle n'est envoyée que sur
demande, depuis la fiche d'aide, jamais pendant une partie.

Mesurée sur le téléphone de référence, où la souris fonctionne :

```
adb shell input keyevent 0   →  code 0, aucune sortie, aucune erreur
```

### Un verdict prudent, et trois issues seulement

`InputInjectionCheck.Read` ne dit « ça marche » que sur un silence complet, et
« refusé » que sur un refus nommé. Tout le reste est « je n'ai pas su dire ».

Un refus générique ne suffit pas. Le shell rend la même famille d'erreur pour un
dossier sécurisé Samsung verrouillé, qui n'a rien à voir avec la souris : un
`SecurityException` ne compte que s'il parle aussi d'entrée. C'est la même
distinction que D88 avait imposée entre `ShellUserAccessDenied` et
`PermissionDenied`, au même endroit du raisonnement.

### Ce qui n'a pas pu être éprouvé, et pourquoi

**Le verdict de refus n'est pas reproductible ici.** Le provoquer demanderait
d'éteindre « Débogage USB (paramètres de sécurité) » sur le téléphone de
développement, ce qui casse l'installation qui sert à tout le reste et peut
exiger un compte Xiaomi pour revenir. La moitié mesurée est donc l'acceptation ;
la moitié refusée repose sur le message d'Android, stable et documenté, et sur
des épreuves qui en couvrent quatre formulations.

### La piste passive, écartée sur pièces

scrcpy pourrait dire lui-même qu'il n'arrive pas à injecter, et le lire dans sa
sortie n'aurait rien coûté. Le serveur de scrcpy 4.1 a été dépaqueté pour le
vérifier. Il porte bien deux chaînes qui parlent d'injection :

```
Could not inject input event if !supportsInputEvents()
INJECT_EVENTS permission
```

La première est le texte d'une assertion interne, pas un message d'exécution.
La seconde est un fragment assemblé au vol, dont rien ne dit qu'il sort dans ce
cas-là. Guetter une phrase qu'on n'a jamais vue produire, c'est exactement
l'erreur que D88 avait nommée à propos de leur message d'attente. La piste est
donc écartée, faute de pouvoir l'éprouver.

## D108 - Le clavier qui n'écrit rien, et le bouton qui débloque

Une seconde fournée du salon d'entraide concurrent, après celle de D88. Deux
apports, tous deux vérifiables dans notre code.

### Un mode clavier que personne ne pouvait atteindre

« Juste le clavier qui n'est pas activé pour écrire », dit l'un. Un autre en
donne la cause et le remède : « scrcpy a du mal avec les claviers custom, j'ai
résolu en basculant en clavier AOSP au lancement ».

C'est le mode `sdk`, qui injecte par l'API Android et passe donc par le clavier
virtuel de l'appareil. Plusieurs surcouches en fournissent un qui avale les
caractères : la fenêtre répond à la souris et rien ne s'écrit.

Le dépôt portait les deux modes depuis toujours, et le bon était inatteignable :

```
ScrcpyCommandBuilder.cs   keyboard = Uhid ? "uhid" : "sdk"
ScrcpyOptions.cs          KeyboardMode = Sdk      ← jamais changé, nulle part
```

Le mode `uhid` simule un clavier physique branché et court-circuite le clavier
de l'appareil. Éprouvé sur le téléphone de référence, Xiaomi 13T sous Android
16 : la session s'ouvre et l'afficheur se crée sans une ligne d'erreur.

### Pourquoi c'est un réglage et non un nouveau défaut

Un clavier physique est interprété selon la disposition réglée **dans Android**.
Si elle ne correspond pas à celle du PC, un AZERTY tape en QWERTY. Le remède
casserait donc la saisie de tous ceux qui n'ont pas la panne qu'il répare.

La case est décochée d'origine, et le piège est dit sous elle plutôt qu'en
infobulle : il décide du réglage, il ne le commente pas.

Absente des sessions nommées, pour la raison déjà retenue pour l'arrêt du jeu à
la fermeture : c'est une habitude de celui qui joue, pas une description de son
environnement de jeu. Et le mode étant un argument de démarrage de scrcpy, le
changer rouvre les fenêtres, comme la qualité et la distance.

### Le remède le plus donné, qui manquait

Deux personnes le donnent l'une après l'autre, et c'est lui qui débloque le cas
rapporté : le bouton **« Révoquer les autorisations de débogage USB »**, puis
rebrancher et accepter de nouveau.

La fiche disait déjà d'éteindre et rallumer le mode développeur, ce qui produit
le même effet par un chemin plus long. Le bouton, lui, n'était nommé nulle part.
Il passe donc devant, avec le chemin de menu de la marque détectée.

### Et l'autre chemin, que notre fiche affaiblissait

La personne au clic mort a fini par s'en sortir, et a dit exactement comment,
sur un Redmi Note 13 Pro :

> J'ai juste tout désactiver (j'ai débranché mon téléphone du pc avant) → le
> débogage USB, l'installation par USB et le débogage USB (paramètres de
> sécurité) puis j'ai redémarré mon téléphone et j'ai tout réactiver une fois
> mon téléphone redémarré puis je l'ai branché à mon pc en passant mon
> téléphone en transfert de fichiers

Notre fiche en donnait une version affaiblie sur trois points : elle ne disait
pas de débrancher d'abord, elle ne parlait que de la bascule des options de
développement au lieu des trois interrupteurs, et surtout **elle ne parlait pas
du redémarrage**. C'est pourtant lui qui fait la différence : les rallumer sans
lui laisse le réglage coché sans être appliqué, ce que la fiche décrivait déjà
comme symptôme sans donner le geste qui le lève.

Le texte porte maintenant la séquence dans son ordre. Le remède court, la
révocation, reste devant ; celui-ci vient après, comme une escalade.

**Ce qui n'entre pas :** le lancement en administrateur, que la même personne
cite dans la foulée. DT Hub ne demande jamais d'élévation, c'est une limite du
projet, et rien dans ADB ne l'exige pour une liaison USB ou sans fil.

### Ce que cette fournée confirme sans rien changer

Le verdict d'un utilisateur avancé sur le produit concurrent : « pour un
utilisateur avancé il n'y a pas vraiment de gain de performance, c'est surtout
du confort si tu pars de rien ». La valeur est dans la mise en route et le
dépannage, pas dans le moteur.

Et le cloneur que le salon se recommande se télécharge en APK sur un agrégateur.
Une personne n'y retrouve pas son jeu du dossier sécurisé. Créer de vrais
profils reste le bon choix.

## D109 - Voir la chaleur, qui est la vraie limite du multicompte

Le deuxième apport du salon d'entraide concurrent, après le clavier de D108.
Plusieurs personnes décrivent la même chose : « dès que le SoC dépasse 65 °, il
coupe le multitâche et demande d'attendre que ça refroidisse ». Leurs remèdes
sont exactement nos réglages, brider les images par seconde et baisser la
définition, compte par compte.

C'est une panne de la même famille que le refus d'injection de D107 : rien
n'échoue, tout ralentit, et rien ne le dit. Le journal n'en portait pas trace.

### Ce qu'on lit, et ce qu'on ne lit pas

`dumpsys thermalservice`. Le verdict est `Thermal Status`, l'échelle de zéro à
six que tout Android expose depuis la version 10, donc portable. À partir de
deux, le système bride assez pour que cela se voie ; à partir de trois, le
bridage est lourd.

Les températures nommées ne servent qu'au journal, et pour une raison mesurée :
sur le téléphone de référence, le processeur affichait **84,2 °** alors que
l'état valait zéro et que rien n'était bridé. Un tel nombre dans un message
d'interface alarmerait pour rien.

### Deux relevés, et le premier est faux

La sortie donne la température de surface **deux fois**, et prendre la première
aurait mis un chiffre faux dans le journal :

```
Cached temperatures:
        Temperature{mValue=48.517, mType=3, mName=SKIN}     ← périmé
Current temperatures from HAL:
        Temperature{mValue=34.351, mType=3, mName=SKIN}     ← l'instant
```

Quatorze degrés d'écart. La lecture cherche donc à partir de la section
courante, et retombe sur la lecture unique quand une version d'Android ne
sépare pas les deux.

### Ce qui borne le coût

La question coûte entre 0,28 et 0,53 seconde, mesuré trois fois. Le panneau
sonde jusqu'à deux fois par seconde. Deux garde-fous, donc : la lecture est
gardée une minute par appareil, et elle n'est posée que pour les appareils qui
**portent une fenêtre ouverte**. Un téléphone posé sur la table ne chauffe pas.

L'avertissement rejoint le bandeau qui porte déjà les incidents de découverte et
de balayage. Aucun endroit nouveau : c'est là qu'on regarde quand ça va mal.

### Éprouvé sur l'appareil, et ce que l'épreuve a révélé

Android offre un forçage réversible, `cmd thermalservice override-status`. La
chaîne complète a été jouée avec :

```
override-status 3   →  IsStatusOverride: true, Thermal Status: 3
journal             →  « L'appareil se bride : état thermique 3, surface 33.785 °C »
reset               →  IsStatusOverride: false, Thermal Status: 0
```

La température journalisée est bien celle de l'instant, ce qui vérifie du même
coup la lecture des deux sections.

L'épreuve a montré un défaut que la relecture n'avait pas vu : **vingt lignes
identiques en une minute**. L'état était relu à chaque balayage, et journalisé à
chaque fois. Le cache épargnait l'aller-retour ADB, pas le journal. La ligne ne
paraît désormais qu'au changement d'état.

La correction a été rejouée sur l'appareil, en faisant varier l'état forcé :

```
override-status 3   →  20:30:27  « état thermique 3, surface 34,279 °C »
                       (rien pendant les deux minutes suivantes)
override-status 4   →  20:32:28  « état thermique 4, surface 35,107 °C »
reset               →  plus rien
```

Deux lignes pour deux états, là où la version d'avant en écrivait vingt par
minute. Le décalage de deux minutes entre le forçage et la ligne est celui du
cache d'une minute, et il est voulu.

## D110 - La nature d'une étape traversait le pont, et on la jetait

Deux demandes d'un coup. La première a tenu, la seconde s'est révélée déjà
satisfaite, et le correctif écrit pour elle a été retiré.

### Le résumé qui n'apprenait rien

Chaque étape d'un guide était résumée par `QuestStepSummary.Of`, et ce résumé
paraissait aux deux endroits qui montrent une étape : le bandeau, à côté du
rang, et chaque ligne de la liste où l'on choisit son rang.

Sur un guide de quête, ce résumé est une ligne de prose tronquée posée sous le
rang, alors que la page porte le paragraphe entier juste au-dessus. Il ne dit
donc rien de plus, et le rang suffit à s'y rendre.

Reste ce qui n'est pas de la prose et qui situe vraiment : le départ d'une
quête, composé des **métadonnées** du site et non de son texte, et les titres de
section d'une fiche de donjon, de raid, de tanière ou de chemin.

### Un titre résumé gagnait un point qu'il n'avait pas demandé

Un titre de section ne porte ni verbe d'ordre, ni coordonnées, ni nom de
personnage. Il traversait donc les trois recours du résumé jusqu'au plus
grossier, `Shortened`, qui le capitalise **et lui ajoute un point final** :

```
« Les salles »  ->  « Les salles. »
```

Garder les titres supposait donc de cesser de les résumer, pas de mieux les
résumer.

### La nature était connue, en JavaScript, et jetée à la ligne suivante

`quest-bridge.js` sait de quel régime vient chaque étape : `sections()` pour les
titres de second rang et les entrées de sommaire, les paragraphes de premier
niveau pour les consignes. Ces deux branches sont à dix lignes l'une de
l'autre. Et le message postait :

```js
steps: steps().map(function (s) { return s.text; })
```

Des chaînes nues. La fenêtre devait donc redeviner ce que le pont venait
d'oublier de dire.

**Les indices côté C# existaient, et ils mentaient.** `_currentDungeon` et
`_currentPath` face à `_current` distinguent le type de page, mais un chemin a
des titres pour étapes alors que son drapeau de départ est faux ; et
`_startsAtDeparture` fusionne le bloc de départ d'une quête avec les pages de
lieu, à cause d'un `||` dans le pont. Deviner ici aurait reproduit exactement ce
que le dépôt refuse ailleurs.

Chaque étape porte donc sa nature, et `QuestStepLabel` en tire trois issues : le
départ, le titre tel quel, ou rien.

### La décision est dans le noyau, où elle s'éprouve

Les épreuves n'atteignent pas la couche d'interface, qui n'a aucune référence de
projet vers elle : c'est pourquoi aucun `ViewModel` n'est éprouvé. La décision
d'affichage vit donc dans `DtHub.Core`, comme `StartupPresence` et
`ShortcutPlacement` avant elle, et la fenêtre ne garde que le calcul du rang.

`QuestStepSummary.Of` perd son dernier appelant de production. Il est annoté et
conservé avec ses dix-neuf épreuves plutôt que démantelé dans la foulée : les
deux points d'entrée partagent leur machinerie, et `OfStart` sert toujours au
départ d'une quête.

### Le départ était compté comme une étape

Le bandeau annonçait « Étape 1 / 2 » sur un guide qui ne porte qu'une seule
consigne. Le compte n'était pas faux, il comptait juste une chose qui n'en est
pas une : la ligne de départ occupe la position zéro de la liste des étapes,
donc elle entrait dans le total.

Mesuré sur le corpus des sept cent quatre-vingt-deux guides : **cent
quatre-vingt-deux** n'ont qu'une consigne, et affichaient donc « / 2 » pour un
parcours d'un seul pas ; **trente** n'en ont aucune, et affichaient « Étape
1 / 1 » pour un guide qui ne demande que de se rendre quelque part.

Le départ n'est pas une étape du parcours, c'est son point de lancement. Il
reste affiché, l'utilisateur l'a tranché, mais il cesse d'être compté :
`QuestStepLabel.Numbering` décale l'origine quand un départ ouvre la liste, et
rend `null` sur le départ lui-même, qui porte alors le mot « Départ » à la place
d'un rang.

```
avant   Départ « Étape 1 / 2 »      consigne « Étape 2 / 2 »
après   Départ « Départ »           consigne « Étape 1 / 1 »
```

**Deux colonnes, deux libellés.** Le bandeau a la place d'écrire « Étape 2 / 5 »,
la colonne de gauche de la liste dépliable fait vingt-six pixels et n'a la place
que du nombre. `StepRank` sert le premier, `StepNumber` le second, et la ligne
de départ y reste vide plutôt que d'y porter un zéro.

### Le mode sombre : un correctif retiré parce qu'il ne corrigeait rien

Le site a son propre mode sombre, un greffon écrit pour lui,
`papycha-dark-mode` 1.3.3, configuré ainsi :

```json
{"defaultMode":"system","remember":"1","followSystem":"1","storageKey":"papycha_dark_mode"}
```

`defaultMode: "system"` veut dire qu'il suit `prefers-color-scheme` tout seul.
Comme `CoreWebView2.Profile` n'était atteint nulle part dans le dépôt,
`PreferredColorScheme` valait `Auto`, et les pages paraissaient claires alors
que Windows était en sombre. La déduction semblait faite : `Auto` n'était pas
honoré. Un lecteur du thème de Windows et une déclaration explicite ont donc été
écrits.

**Deux faits ne font pas un diagnostic.** Mesuré dans la page, sous `Auto` :

```
sombre: true, classe: "papycha-dark", stocke: null
```

`prefers-color-scheme` valait bien `dark`, la classe du greffon était bien posée,
et aucun choix n'était enregistré. Autrement dit : **la page était déjà sombre**,
`Auto` faisait déjà exactement ce qu'on lui demandait, et le correctif
reproduisait à la main ce que le moteur faisait tout seul, avec une lecture de
registre par navigation en plus.

Tout a été retiré, lecteur de thème compris. C'est la règle de D93, appliquée à
soi-même : une adaptation qui ne gagne pas sa place s'en va, même écrite.

Ce qui reste à savoir est ce que l'utilisateur a réellement vu de clair, et cela
demande de le lui demander plutôt que de le deviner une seconde fois.

### Ce qui n'est pas fait

**Aucune couleur imposée aux pages.** C'est le site qui se peint, avec son mode
sombre, et il le fait déjà bien. Le seul script qui impose des couleurs reste
celui du formulaire de signalement.

**`QuestStepSummary.Of` n'est pas démantelé.** Il perd son dernier appelant de
production et reste annoté, avec ses dix-neuf épreuves : les deux points
d'entrée partagent leur machinerie, `OfStart` sert toujours au départ d'une
quête, et le tri mérite d'être fait à part plutôt qu'à la veille d'une livraison.

### Éprouvé à l'écran

La fenêtre des guides s'ouvre sans clic par la visibilité mémorisée dans les
réglages, la page se joint par l'adresse mémorisée, et les réglages sont
rétablis ensuite.

```
guide de quête   « Étape 1 / 4 »                    et rien d'autre
raid             « Étape 1 / 3 »  « La salle »      sans point ajouté
une consigne     « Départ »                         et non plus « / 2 »
```

Le défaut des deux guides, lui, ne s'éprouve pas à l'écran mais par une épreuve
nommée sur `QuestStepLabel`, et c'est tout l'intérêt d'avoir sorti la décision de
la fenêtre.

Un point reste hors de portée, faute de pouvoir cliquer : la liste dépliable
réduite à ses numéros.

## D111 - Une sortie de secours vers la recherche du site

Notre catalogue ne connaît que des **titres** : ceux des quêtes, des zones, des
succès, des donjons et des chemins. C'est un choix mesuré, écrit dans
`QuestSummary` : indexer le corps des articles coûterait vingt-deux mégaoctets
et trente fois plus de transfert, pour une information qu'on obtient
gratuitement en ouvrant la page.

Le revers ne s'était jamais dit à l'écran. Chercher un objet, un monstre ou un
personnage ne donne rien chez nous, alors que le site le trouve : sa recherche
lit le corps de ses articles. Mesuré sur « dofus ocre », deux cent huit pages
plausibles chez lui, zéro chez nous.

Le lien paraît donc dès qu'on cherche quelque chose, et disparaît quand le champ
est vide.

**Il a d'abord paru sur un retour à la ligne, et c'était une erreur.** Le
raisonnement se tenait, un retour dit qu'on a fini de taper et qu'on attend
quelque chose ; mais l'écran qui avait le plus besoin de cette issue était
justement celui qui ne l'avait pas. Un utilisateur tape « ocre », lit « Aucun
résultat », et n'a rien devant lui : ni lien, ni indication que le site trouve
deux cent huit pages. Une impasse, dans le seul cas où ce lien existe.

Le déclencheur est donc la recherche elle-même. L'offre suit le texte tapé mot à
mot, ce qui la rend incapable de s'écarter de ce qu'on cherche.

### Pourquoi le vrai navigateur, et pas nos fenêtres

Une page de résultats n'est pas un guide. Elle n'a ni étapes, ni chaîne, ni bloc
d'intro, et notre cadrage, qui garde `.entry-content` et masque le reste, n'en
laisserait qu'une colonne de liens sans en-tête ni pagination. Le navigateur la
rend telle que le site l'a conçue.

### Pourquoi une ligne à part

La barre du bas porte déjà trois éléments, et son commentaire dit ce qu'il
advient d'un quatrième : « Trois libellés écrits ne tenaient pas ensemble dans
une fenêtre étroite, et le crédit tombait à "Guide…" ». Le lien a donc sa propre
ligne, au-dessus, où il ne concurrence personne. Elle ne paraît que lorsqu'il y
a quelque chose à chercher.

L'adresse est bâtie dans `PapychaSite`, avec le reste de ce qui appartient au
site, et elle franchit son propre contrôle d'appartenance : c'est éprouvé.

## D112 - L'Almanax de Touch n'est pas celui de DOFUS

Afficher l'Almanax du jour dans l'application. La fonction tient en une page
affichée ; tout le travail a été de trouver **laquelle**, parce qu'une offrande
fausse coûte une journée de quête à qui la suit, et que la page la plus évidente
est la mauvaise.

### Les deux jeux n'ont pas le même calendrier

Mesuré le 10 septembre 2026, sur la même page officielle selon son filtre :

```
DOFUS         1 Aile de dragodinde
DOFUS Touch   1 Dent de Dragodinde
```

Le 11, Touch demande « 2 Corne de Dragoeuf Guerrier ». Ce ne sont pas les mêmes
objets, et rien à l'écran ne dit lequel des deux calendriers on regarde.

### Aucune API ne sert Touch

Sondé, `api.dofusdu.de` ne répond que pour un jeu :

```
dofus3      200
dofus2      400
dofustouch  302   route inconnue, redirigée vers la documentation
touch       302
retro       302
```

Les bibliothèques du milieu grattent toutes le même portail, sans son filtre, et
rendent donc l'Almanax de DOFUS. La seule application dédiée à Touch, Almafus, a
quitté le Play Store en 2024.

### Lire le calendrier depuis le téléphone : essayé, et mort

Le client Touch n'est pas un jeu natif : c'est une enveloppe Cordova qui
télécharge ses actifs. L'hypothèse était qu'ils soient lisibles par l'ADB, comme
les icônes d'application le sont déjà. Sondé sur un appareil réel :

| Sonde | Réponse |
| :-- | :-- |
| `/sdcard/Android/data/com.ankama.dofustouch/files` | vide |
| `.../cache` | vide |
| `/sdcard/Android/obb/com.ankama.dofustouch/` | n'existe pas |
| Tout fichier `*ankama*` ou `*dofus*` sur `/sdcard` | aucun |
| Taille de l'APK | 14,8 Mo, donc les données n'y sont pas non plus |
| `/data/data/com.ankama.dofustouch/` | `Permission denied` |
| `run-as com.ankama.dofustouch` | `package not debuggable` |
| `su`, `ro.debuggable` | absent, `0` |

Le gigaoctet d'actifs vit dans le stockage interne, verrouillé. Ce n'est pas
propre à un appareil : c'est vrai de tout téléphone non rooté. La piste est
close, et elle l'est avant qu'une ligne de code en dépende.

### Le tort que j'ai eu, et ce qui l'a corrigé

J'ai d'abord conclu qu'Ankama ne publiait pas l'Almanax de Touch sur le web, et
que le portail ne couvrait que DOFUS et WAKFU. **C'était faux.** L'outil de
lecture que j'employais recevait un 403 du portail, j'ai lu la page par une
description de seconde main, et j'ai pris cette description pour la page.

Relue en entier, la page porte ceci :

```html
<li><a href="?game=dofustouch">Dofus Touch</a></li>
```

La leçon n'est pas nouvelle dans ce dépôt, mais elle s'est répétée : **une
absence constatée par un outil qui échoue n'est pas une absence.** Le 403 était
une information sur mon outil, pas sur le site.

### Le filtre va dans l'adresse, pas dans la session

Le portail retient le choix de jeu en session. S'en remettre à ce témoin ferait
afficher l'Almanax de DOFUS à la première ouverture, sur une machine neuve :
l'offrande d'un autre jeu, sans que rien ne le dise. L'adresse porte donc
toujours `?game=dofustouch`, et une épreuve le garde pour les trois langues.

Le chemin suit la langue de l'application. Le portail publie en huit langues,
l'application en parle trois, et une épreuve vérifie que chacune des trois a bien
son chemin plutôt que de retomber en silence sur l'anglais.

### On lit la page, on ne la montre pas
La page du portail est une page de bureau entière : décor, protecteur du mois,
signe du zodiaque, Rubrikabrax, et leurs textes d'ambiance. Une seule question
s'y pose vraiment, « qu'est-ce que j'apporte aujourd'hui », et il faut la
chercher au milieu du reste.
Le moteur charge donc la page, un script en tire quatre champs, et la fenêtre
les dessine elle-même : l'offrande en tête, le bonus ensuite, la quête et le
Méryde en repères. Le lecteur est un WebView2 de hauteur nulle, présent dans
l'arbre pour rester éveillé mais sans rien occuper.
**C'est de la lecture, pas du grattage.** La page est chargée par le moteur du
poste, à la demande de la personne qui l'ouvre, et rien n'en sort : les
journées lues tiennent en mémoire le temps de la session et disparaissent avec
elle. Aucune requête automatisée, aucun contournement de protection, aucune
copie conservée. Le bouton « ouvrir dans le navigateur » reste là pour qui veut
la page entière et son décor.
**Le script ne touche à rien.** Il lit et il poste. Aucune couleur imposée,
aucun élément masqué, aucun clic simulé.
### Le garde-fou : le bloc doit se nommer
Le portail sert les deux jeux sur la même page, et l'Almanax de DOFUS demande
d'autres objets. Le titre du bloc porte le nom du jeu dans les trois langues, à
des places différentes :
```
fr  Bonus et Quêtes DOFUS Touch
en  DOFUS Touch bonuses and quests
es  Bonus y misiones DOFUS Touch
```
On cherche donc le nom n'importe où dans le titre, et **on refuse tout le
reste** : sans nom de jeu reconnu, la fenêtre dit qu'elle n'a pas pu lire
plutôt que d'afficher une offrande. Mieux vaut ne rien montrer que faire courir
quelqu'un après le mauvais objet.
Le script choisit aussi le bloc par son nom, et non le premier venu : sans
filtre, la page porte un bloc par jeu et celui de DOFUS vient en tête.
### Lire sans énumérer les langues
Trois tournures relevées le même jour :
```
fr  Récupérer 1 Dent de Dragodinde et rapporter l'offrande à Théodoran Ax
en  Find 1 Dragoturkey Tooth and take the offering to Antyklime Ax
es  Recolectar 1 Diente de dragopavo y llevárselo a Ontoral Zo
```
Le verbe change, le personnage change, et jusqu'à son nom. Ce qui ne change pas
est la forme : un nombre, puis l'objet, puis une conjonction. C'est sur cette
forme qu'on lit. Les intitulés, eux, se coupent au deux-points, présent dans
les trois langues.
Quand la phrase ne se laisse pas lire, **rien ne casse** : la fenêtre affiche
la phrase entière, qui dit déjà quoi faire. On ne perd que la mise en avant.
### La bande des jours, en tête
Un Almanax se prépare : savoir ce qu'il faudra demain permet de l'avoir en
poche. Sept jours, l'horizon que le portail propose lui-même. La bande suit le
jour choisi plutôt que de rester sur aujourd'hui, faute de quoi avancer d'une
semaine laissait la bande derrière et le jour affiché n'y était plus marqué.
Aujourd'hui reste repérable même quand on regarde ailleurs, et le retour ne se
propose que lorsqu'on s'en est écarté.
Le calendrier est fixe : une journée lue ne changera plus. Elles sont donc
retenues en mémoire le temps de la session, ce qui rend la bande utilisable au
lieu d'imposer une seconde d'attente par jour.
### La touche est dans DT Hub, pas dans les guides
Elle était d'abord au bas de la fenêtre des guides. C'était une erreur de
rangement : cette fenêtre est celle d'un autre site, et l'Almanax n'est pas une
quête du catalogue. Elle est maintenant à côté de « Guides » dans le pied de la
fenêtre principale, où vivent les deux touches qui ouvrent quelque chose à
lire. Un calendrier dessiné et non un logo : la page vient d'Ankama, dont nous
n'affichons aucune marque.
### Deux inconnues levées par une sonde
Un WebView2 de hauteur nulle charge-t-il vraiment la page, et son script
s'exécute-t-il ? Les repères tiennent-ils sur la page réelle ? Ni l'un ni
l'autre ne se devine, et ni l'un ni l'autre ne s'éprouve depuis les tests, qui
n'atteignent pas la couche d'interface.
`build/sonde-almanax` monte donc le même montage, hauteur nulle comprise, et
imprime ce que le pont poste. Relevé sur deux jours :
```
10 septembre   1 Dent de Dragodinde        Élevage de Dragodindes
11 septembre   2 Corne de Dragoeuf Guerrier Butin
```
Les deux correspondent à ce qu'un calendrier communautaire dédié à Touch
annonce, et le second m'a confirmé que la bande change bien de jour.
### Ce qui n'est pas fait
**Aucune donnée copiée hors session.** Pas de table des 366 jours embarquée,
pas de relevé gardé sur le disque. C'est la page qui fait foi qui est lue, donc
rien ne peut se périmer en silence, et rien d'Ankama n'est redistribué.
**Aucune image.** L'offrande porte une icône d'objet sur le portail. Elle n'est
pas reprise : c'est une ressource d'Ankama, et la règle du dépôt lui vaut,
même chargée à la volée.
**Aucune requête automatisée.** Le portail répond 403 aux outils qui se
présentent comme tels, et les bibliothèques du milieu passent outre avec
`cloudscraper`. Une fenêtre qui charge une page à la demande d'une personne est
un lecteur, pas un contournement.

## D113 - Une liaison qui lâche ne doit pas fermer l'application

Le défaut se lisait en quatre lignes. Quand une session mourait sans qu'on
l'ait demandé, `GameLauncher.OnSessionChanged` journalisait, puis, si c'était
la dernière session vivante, levait `LastWindowClosed`, que l'application
traduisait par sa propre fermeture.

Autrement dit : **un hoquet Wi-Fi sur la dernière fenêtre fermait DT Hub**. Les
déconnexions sont la première plainte des joueurs de DOFUS Touch, et une
liaison qui tousse n'est pas une raison de perdre sa session de jeu et son
outil avec.

### Rien ne distinguait une fermeture voulue d'une panne

`StopAsync` et une fenêtre fermée à la croix aboutissaient au même état,
`Stopped`. Les seuls indices étaient `GameLauncher._closing` et
`ScrcpySession.ClaimAppStop()`, tous deux privés et détournés de leur rôle
véritable.

La session porte donc maintenant deux marques : `StopRequested`, posée par
`StopAsync` avant tout le reste, et `EverRan`, posée au passage à l'état
ouvert. Ensemble avec la nature du refus, elles forment `SessionEnd`, tout ce
qu'il faut pour décider.

### Le piège : la fenêtre fermée à la main

De notre point de vue, fermer la fenêtre à la croix et perdre la liaison se
ressemblent : aucun code à nous n'est appelé, seul le canal de sortie se tait.
Rouvrir une fenêtre que l'utilisateur vient de fermer serait exaspérant.

Ce qui les sépare est que **scrcpy sort proprement quand on ferme sa fenêtre,
et en erreur quand la liaison tombe**. On ne rouvre donc que sur un refus
déclaré, jamais sur une sortie propre. C'est la première règle de
`SessionRecovery`, et elle a son épreuve nommée.

### Ce qu'insister ne guérirait pas

Le reste des règles suit l'esprit de `ScrcpyOutputParser.CanRetrySmaller` : un
appareil non autorisé le restera, scrcpy absent du poste ne s'installera pas
tout seul, et le refus d'encodeur a déjà son propre repli à une définition plus
modeste. Ne se rouvrent donc que la déconnexion, l'appareil disparu, la liaison
refusée et le refus non reconnu.

Une session qui n'a jamais tourné est écartée aussi : son échec est déjà traité
pendant le lancement, et le reprendre ici doublerait les tentatives.

### Trois tentatives, espacées, puis on le dit

```
2 s, puis 5 s, puis 15 s, puis on renonce
```

Trois, parce qu'un hoquet passager tient rarement plus de vingt secondes et
qu'une panne durable ne se résout pas en insistant. Une application qui rouvre
sans fin une fenêtre qui retombe est pire qu'une application qui s'arrête :
elle occupe sans servir.

Le compte s'oublie au bout de dix minutes sans rechute, sans quoi une session
de six heures épuiserait son crédit sur des incidents sans rapport.

Renoncer se dit, à une condition : seulement si l'on avait promis quelque
chose. Après des tentatives annoncées, abandonner en silence laisserait le
lecteur attendre une fenêtre qui ne reviendra pas.

### La mesure a rattrapé le tout, et de justesse

Tout ce qui précède était écrit, éprouvé et vert quand la vérification sur
l'appareil a montré que **rien ne se serait déclenché**.

Liaison Wi-Fi coupée en pleine session par un « adb disconnect », scrcpy 4.1
écrit ceci, puis s'arrête :

```
WARN: Device disconnected
```

Or `ScrcpyOutputParser.IsError` ne reconnaissait que les lignes portant
« ERROR: ». La ligne n'atteignait donc jamais le classement, le refus restait
`None`, et la session passait pour une fermeture propre, c'est-à-dire, par la
première règle ci-dessus, pour une fenêtre fermée à la main. La reprise ne se
serait jamais produite, et aucune épreuve ne l'aurait dit : elles nourrissaient
toutes le classement avec des lignes en « ERROR: ».

`IsFatal` couvre donc les deux, et le relevé réel est devenu une épreuve. Le
contrôle reste étroit : scrcpy émet des avertissements anodins, et les prendre
tous pour des pannes ferait rouvrir des fenêtres que personne n'a perdues.

**La leçon, encore une fois** : une fonction verte de bout en bout n'est pas
une fonction qui marche. Ce qui l'a montrée est une coupure réelle sur un
appareil réel, faite exprès.

### La décision est dans le noyau, le reste ne l'est pas

`GameLauncher` n'a aucune épreuve et ne peut pas en avoir : les épreuves ne
référencent pas la couche d'interface. La décision vit donc dans
`SessionRecovery`, comme `AlmanaxRange` avant elle, et le launcher ne tient que
le compte des tentatives.

La réouverture elle-même repasse par le répartiteur de l'interface : la mort
d'une session est annoncée depuis la boucle de lecture de scrcpy, qui ne vit
pas sur ce fil.

### Ce qui n'est pas fait

**La position au moment de la perte n'est pas capturée.** Les géométries ne
sont relevées que sur les gestes volontaires. Une fenêtre rouverte reprend donc
la dernière position voulue, pas celle qu'elle avait à l'instant de la chute.
C'est acceptable, et c'est dit ici plutôt que subi.

**Aucune reprise sur une fermeture propre**, y compris quand scrcpy est tué de
l'extérieur : le code de sortie diffère, mais rien dans la sortie ne dit
pourquoi, et deviner mènerait à rouvrir des fenêtres qu'on vient de fermer.

## D114 - Ce que le téléphone a dans le ventre, et quand le dire

L'application lisait la chaleur et la liaison Wi-Fi. Elle ne lisait ni la
batterie, ni la place libre, alors que ce sont deux causes documentées de
séance ratée : le jeu consomme trente à cinquante pour cent de batterie par
heure, et en Wi-Fi le téléphone n'est pas branché.

### Deux lectures de plus, sur le patron des deux existantes

`BatteryReading` et `StorageReading` suivent `ThermalReading` à la lettre : un
`record` avec un `Parse` qui ne lève jamais et rend `null` quand on ne sait
pas, des constantes de seuil, un `Describe()` qui rend le texte ou `null`, un
cache d'une minute dans la découverte, et des épreuves nourries d'un relevé
réel.

Relevés au caractère près sur le Xiaomi 13T Pro sous Android 16 :

```
dumpsys battery   level: 100  scale: 100  status: 5  AC powered: true  temperature: 328
df /data          485636064 blocs, 313535476 libres, soit 299 Go
```

La place est gardée un quart d'heure et non une minute : elle ne bouge pas en
séance.

### La règle qui compte : un téléphone branché ne dit rien

Ce n'est pas le niveau qui inquiète, c'est le niveau qui baisse. Un bandeau qui
annonce quarante pour cent alors que la prise est mise parle pour ne rien dire,
et un bandeau qui parle pour ne rien dire cesse d'être lu. La charge se déduit
de deux sources concordantes : les lignes « … powered » et l'état numérique,
qui vaut 2 en charge et 5 quand la batterie est pleine.

### La place libre est une assurance, pas un besoin

À dire franchement : l'appareil de référence a 299 Go libres, et
l'avertissement n'y paraîtra jamais. Il coûte une analyse et une épreuve, et il
sert le jour où quelqu'un joue sur un téléphone plein, ce qui fait échouer
DOFUS Touch sans qu'il dise pourquoi.

La colonne se cherche par son intitulé et **se compte depuis la droite** : un
nom de volume peut contenir un espace, et compter depuis la gauche décalerait
tout. Une épreuve nommée garde ce cas.

### Un bilan, et non quatre avertissements

Chaleur, batterie, place et bande Wi-Fi parlaient chacune dans son coin. Trois
messages côte à côte dans le même bandeau se lisent comme un seul, plus long.

`DeviceHealth` les met en file, du plus grave au plus anodin, et le premier
parle pour tous. Les textes viennent des lectures elles-mêmes : les réécrire
donnerait deux formulations d'un même fait, qui finiraient par diverger.

La bande 2,4 GHz ferme toujours la marche. Elle ne casse rien et se compense
déjà par le tampon vidéo ; elle est dite pour que « ça saccade » ait une
réponse, pas pour alarmer.

### Avant le lancement, pas seulement pendant

C'est le vrai apport. Jusqu'ici, seuls les appareils portant une fenêtre
étaient interrogés : on découvrait le problème une fois les cinq comptes
ouverts, c'est-à-dire trop tard pour l'éviter. Tant qu'aucune fenêtre n'est
ouverte, ce sont maintenant les appareils connectés qu'on interroge.

Le coût reste borné par les caches : une minute pour la chaleur et la batterie,
un quart d'heure pour la place, quel que soit le rythme du panneau.

### L'événement du mois, presque gratuit

La page de l'Almanax qu'on lit déjà porte un bloc `idbar_almanax_month_events`
avec la date et le nom, d'un seul tenant : « 12 Septange : L'Aurore Pourpre ».
Un champ de plus dans le pont, une ligne de plus dans la fenêtre. Il vaut pour
tout le mois, et c'est ce qu'on vient préparer en regardant les jours à venir.

### Ce qui n'est pas fait

**Pas d'écran de bilan à part.** Les constats rejoignent le bandeau existant,
qui est déjà l'endroit où l'on regarde quand ça va mal. Un panneau dédié dirait
aussi « tout est prêt » quand tout va bien, ce que le bandeau ne sait pas
faire ; ça reste à décider.

**Aucune action déduite du bilan.** Il ne refuse pas un lancement et ne baisse
pas la qualité tout seul. Il dit, et c'est tout.

## D115 - Éteindre l'écran du téléphone : mesuré, inutile, abandonné

L'idée venait d'une lecture de la documentation de scrcpy et paraissait
excellente. L'application passe `--keep-active`, dont l'aide dit « garder
l'écran allumé en simulant une activité ». Un écran de téléphone allumé trois
heures pour rien, c'est le premier poste de consommation d'un appareil déjà
donné pour trente à cinquante pour cent par heure. Il suffisait donc de
l'éteindre avec `--turn-screen-off`, et de gagner beaucoup.

**C'était faux, et deux mesures l'ont montré.**

### Première mesure : l'écran ne s'allume jamais

Téléphone en veille, session ouverte avec `--new-display` et `--keep-active`,
afficheur virtuel bien créé :

```
avant     mWakefulness=Dozing
pendant   mWakefulness=Dozing
après     mWakefulness=Dozing
```

L'écran physique n'a pas bougé. scrcpy ne l'a pas réveillé au démarrage, et
`--keep-active` ne l'a pas rallumé.

### Seconde mesure : un écran allumé s'éteint quand même

On pouvait objecter que l'utilisateur déverrouille parfois son téléphone en
cours de route. Écran réveillé à la main, veille réglée à soixante secondes,
puis quatre-vingts secondes de session :

```
au réveil          mWakefulness=Awake
après 80 secondes  mWakefulness=Dozing
```

Le téléphone s'est endormi seul, `--keep-active` en cours. L'option maintient
l'afficheur **virtuel**, pas l'écran de l'appareil, ce que son aide ne dit pas
et que seule la mesure tranche.

### Conclusion

Il n'y a rien à gagner : l'écran est déjà éteint. `--turn-screen-off` ne
changerait rien, et n'ajouterait que du risque sur un chemin qui marche.
L'option n'est pas ajoutée, le réglage non plus, et `--keep-active` reste tel
quel.

**Ce que la mesure corrige, c'est moi.** J'avais annoncé « l'application garde
l'écran du téléphone allumé toute la session » comme un fait, tiré de la seule
lecture de l'aide de scrcpy. C'était une déduction, pas une observation, et
elle était fausse. C'est la même faute que sur le mode sombre en D110 et que
sur l'Almanax officiel en D112 : lire une documentation n'est pas mesurer.

Une conséquence utile, tout de même : la batterie que le jeu consomme part
entièrement dans le jeu et le mirroring, pas dans l'écran. L'avertissement de
batterie de D114 n'en est que plus justifié.

## D116 - Un palier de qualité par compte

On joue un compte et on en regarde quatre. Jusqu'ici tous recevaient le même
traitement : soixante images par seconde et un gros débit pour la mule qui
suit comme pour le personnage qu'on dirige. Ce qu'on épargne aux mules est
pourtant autant de processeur, de bande passante, de chaleur et de batterie en
moins, c'est-à-dire les trois limites qui font échouer une longue séance.

### Le point dur n'était pas le réglage, c'était le chemin

La qualité n'était pas seulement commune dans le fichier : elle était résolue
une fois pour toutes en un champ unique de `GameLauncher`, puis lue par
`WithDisplayFor` pour calculer la définition et le débit de chaque fenêtre.

Rendre la qualité propre à un compte voulait donc dire **faire descendre un
profil par compte jusqu'à ce calcul**, au lieu de lire un champ d'objet. C'est
le vrai travail, et il touche aussi le repli à une définition plus modeste, qui
recalculait le débit avec le même champ.

### Deux niveaux, pas trois

La règle tient en une phrase : **le compte l'emporte sur le réglage commun**.
Il n'y a pas de troisième niveau, malgré les apparences : un profil de
lancement recopie ses valeurs dans le réglage commun avant le lancement, si
bien qu'au moment où la question se pose il ne reste que deux sources.

### Pas de réglage fin par compte

Un compte choisit un palier parmi ceux qui existent, ou suit le commun. Les
valeurs du palier personnalisé restent communes.

C'est délibéré : un réglage fin par compte aurait été un champ persisté que
rien n'exposerait, et le dépôt écarte ce genre de poids mort. Le champ avait
d'ailleurs été écrit, puis retiré avant l'interface, quand il est devenu clair
que rien ne l'afficherait.

### Les cadences ne suivent pas

Un palier porte aussi le rythme des sondages d'appareils et de fenêtres. Ceux
là sont propres à l'application : interroger les téléphones à cinq rythmes
différents parce que cinq comptes sont ouverts n'aurait aucun sens. Seuls la
définition et le débit se règlent par compte.

### Le bouton devait rester visible

Premier jet : un compte qui suit le commun n'a rien à dire, donc son bouton se
réduisait à un point. Vérifié à l'écran, c'était illisible, et **un bouton
qu'on ne voit pas est un bouton que personne ne trouve**.

Le dessin reste donc toujours là, trois barres montantes, et seule son opacité
baisse. Le palier ne s'écrit à côté que lorsque le compte en a choisi un : cinq
lignes affichant « Moyenne » pour cinq comptes réglés pareil n'apprendraient
rien.

### Ce qui n'est pas fait

**Le palier ne vaut qu'à la prochaine ouverture.** La définition et le débit
sont fixés au lancement de scrcpy, et une session en cours ne se renégocie pas.
Changer le palier d'un compte ouvert ne fait donc rien tant qu'on ne le rouvre
pas, et c'est dit ici plutôt que subi.

**Aucune lacune laissée en chemin.** `QualityProfile.For` au palier
personnalisé n'était couvert par aucune épreuve, alors que c'est le seul chemin
qui accepte des nombres venus de l'utilisateur. Il l'est maintenant.

## D117 - La fluidité, mesurée avant d'être corrigée

Deux idées tenaient ensemble : savoir combien d'images une fenêtre reçoit
vraiment, et éviter qu'un encodeur logiciel ne s'en charge. Les deux ont été
mesurées sur l'appareil avant d'écrire quoi que ce soit, et la mesure a changé
la forme des deux.

### scrcpy étiquette lui-même ses encodeurs

`scrcpy --list-encoders`, relevé au caractère près sur le Xiaomi 13T Pro sous
Android 16 :

```
--video-codec=h264 --video-encoder=c2.mtk.avc.encoder     (hw) [vendor]
--video-codec=h264 --video-encoder=c2.android.avc.encoder (sw)
--video-codec=av1  --video-encoder=c2.android.av1.encoder (sw)
```

Il n'y a donc **rien à deviner et aucune API à interroger** : scrcpy dit lui
même ce qui est matériel, ce qui est logiciel, et ce qui n'est qu'un autre nom
d'une entrée déjà listée.

Sur cet appareil, h264 et h265 ont chacun un encodeur matériel, en tête de
liste. Av1 et vp8 n'ont que du logiciel.

### On n'impose un encodeur que lorsque c'est utile

Trois cas, et un seul appelle une action :

- le premier encodeur du codec est matériel : **rien à faire**, forcer un nom
  n'apporterait aucune image et ajouterait une façon d'échouer ;
- il n'y a que du logiciel : **rien à faire non plus**, il n'y a pas
  d'alternative ;
- du logiciel vient devant du matériel : **on impose le matériel**.

L'appareil de référence est dans le premier cas, donc rien ne change pour lui.
Le troisième existe pourtant : l'ordre vient de l'appareil, et rien ne le
garantit ailleurs. Les alias sont écartés, ce sont d'autres noms d'une entrée
déjà listée.

**La liste est demandée en arrière-plan**, une fois par appareil, et sert au
lancement suivant. L'attendre retarderait l'ouverture de plusieurs secondes
pour un renseignement dont la plupart des appareils n'ont aucun usage.

### Zéro image par seconde n'est pas un défaut

`--print-fps` écrit une ligne par seconde. Mesuré sur un afficheur virtuel où
rien ne bouge :

```
INFO: FPS counter started
INFO: 36 fps
INFO: 0 fps
INFO: 0 fps
```

scrcpy n'encode que ce qui change : un écran immobile ne produit rien, et zéro
est la bonne réponse. **Une jauge permanente aurait donc alarmé pour rien**,
et c'est pour cela que la cadence part au journal et non à l'écran.

Le réglage est éteint par défaut et se présente comme un diagnostic, pas comme
un confort : c'est la réponse à « ça saccade », et son texte d'aide dit
lui-même que zéro n'est pas un défaut.

### Ce qui n'est pas fait

**Aucune jauge de fluidité.** Voir ci-dessus : le nombre est juste, mais il ne
veut pas dire ce qu'un lecteur y lirait.

**Aucun changement d'encodeur en cours de session.** L'encodeur est choisi au
lancement de scrcpy ; le modifier demanderait de rouvrir la fenêtre.

## D118 - Le confort : emporter, noter, compter

Quatre ajouts de confort, dont un qui n'en est pas un et qui s'est révélé être
une vérification.

### Emporter ses réglages

Sert au déménagement vers un autre poste, ce qui venait d'être fait à la main,
et de filet quand le fichier s'abîme.

**Le fichier lui-même, pas un extrait recomposé.** Ce qui se relit est
exactement ce qui a été écrit, et un format d'export à part aurait été un
second format à maintenir, qui finit toujours par diverger du premier. La
sérialisation reste chez le magasin de documents, à qui le format appartient :
un second jeu d'options ailleurs aurait divergé de la même façon.

**Le piège était à l'import, et il était précis.** Le chargement ordinaire est
volontairement tolérant : un fichier venu d'une version plus récente est ramené
à la version courante, et ce qu'il portait en plus est perdu. C'est acceptable
pour un fichier local qu'on retrouve, où l'alternative serait de ne plus
démarrer. **Ce ne l'est pas pour un import**, où quelqu'un croit restaurer et
se retrouverait avec des réglages amputés en silence.

`SettingsBackup.Inspect` lit donc la version **avant** que le chemin ordinaire
ne s'en mêle, et rend quatre verdicts : utilisable, illisible, étranger, trop
récent. Seul le premier applique quoi que ce soit. Le geste remplace tout, il
se confirme donc.

### Noter ce que fait un compte : écrit, puis retiré

Un texte libre par compte avait été ajouté, avec son crayon sur chaque ligne et
son panneau de saisie. L'utilisateur n'en voulait pas, et il a été retiré en
entier : le champ persisté, l'écriture, la vue-modèle, le bouton et ses
libellés.

Le temps de jeu, lui, y logeait. Il a déménagé dans l'infobulle de l'icône du
compte, où il ne prend aucune place : c'est un renseignement qu'on va chercher,
pas un état qu'on surveille. La valeur est **nulle** et non vide quand il n'y a
rien à dire, faute de quoi WPF montrerait une bulle grise et sans contenu.

### Compter le temps, sans le juger

Sept jours glissants, une entrée par jour, la clef en date ISO. Information
seulement : aucune limite, aucun rappel, aucun jugement.

Sept jours et pas un cumul depuis toujours : celui-ci ne dirait rien d'utile et
grossirait sans fin dans le fichier de réglages. Une clef illisible est écartée
au passage, le fichier se modifiant à la main et un relevé n'ayant pas à
survivre à sa propre corruption.

Une session de quelques secondes ne compte pas : ouvrir puis refermer aussitôt
n'est pas du temps de jeu, et l'écrire ferait une écriture de fichier pour
rien. Le temps n'est compté qu'une fois par session, une session pouvant passer
par deux états finaux.

### Le second téléphone : vérifié par la lecture, puis par l'usage

C'était le seul des douze points qui demandait de vérifier plutôt que
d'écrire. La lecture disait que tout était déjà par appareil : la découverte
rend une liste, la clef d'un compte porte l'identifiant de l'appareil, la
porte d'ouverture se prend par appareil, la déduplication du son aussi, le
bilan de santé boucle, les encodeurs sont retenus par appareil, et la
reconnexion traite tous les appareils connus.

**Un second téléphone est arrivé, et l'essai a eu lieu.** Un Mi 9T Pro sous
Android 11, API 30, c'est-à-dire exactement le plancher que l'application
déclare. Ce qui a marché du premier coup :

```
2 appareil(s) vu(s), 0 défaut(s) USB
3 comptes listés, chacun sous son appareil
12 encodeurs déclarés par le Mi 9T Pro, matériel pour h264, h265, vp8
10 encodeurs déclarés par le 13T Pro,  matériel pour h264, h265
Lancement terminé : 2 fenêtre(s) ouverte(s), 0 problème(s)
```

Le bilan de santé s'est signalé de lui-même, avant tout lancement : le Mi 9T
Pro est sur la bande 2,4 GHz, et le bandeau l'a dit. Sa batterie était à vingt
pour cent, le seuil exact, et il n'a rien dit parce qu'il était branché. Les
deux règles se sont donc éprouvées sur du matériel, pas seulement sur des
échantillons.

### Le défaut que seul un second téléphone pouvait montrer

Le tampon d'affichage était **commun à toutes les fenêtres**, calculé sur la
liaison du premier appareil résolu. Avec un seul téléphone, c'est juste par
construction. Avec deux, c'est faux dès qu'ils ne sont pas sur la même bande :

```
13T Pro     11ac à 5220 MHz, -58 dBm, 31,4 %  ->  25 ms
Mi 9T Pro      4 à 2462 MHz, -61 dBm, 18,4 %  ->  42 ms
```

Le Mi 9T Pro recevait 25 ms au lieu des 42 que sa liaison réclame, soit dix-sept
de moins sur celui des deux qui en avait le plus besoin. Le tampon est
maintenant retenu par appareil, comme la qualité l'est par compte, et les deux
valeurs ci-dessus sont celles que le journal a écrites après correction.

C'est exactement ce que ce point promettait : essayer d'abord, et ne coder que
ce que l'essai révèle manquant.

### Ce que le second appareil a appris aux analyseurs

Trois différences de sortie, toutes devenues des épreuves :

| Ce qui change | 13T Pro | Mi 9T Pro |
| :-- | :-- | :-- |
| Standard Wi-Fi | `11n` | `4`, un nombre |
| Lignes de batterie | avec `Dock powered` | sans |
| Encodeurs vp8 | logiciel seulement | matériel |

Aucune n'a fait échouer un analyseur, ce qui est le résultat qu'on espère sans
pouvoir le supposer.

### Un style de bouton posé sur une bascule, et l'application meurt

Le carnet de notes avait reçu le style d'icône, qui vise un `Button`, alors
que c'est une `ToggleButton`. WPF ne le dit qu'à l'exécution, et il ne
pardonne pas : la fenêtre a cessé de se construire, la liste des comptes s'est
vidée, et le processus s'est arrêté sur un débordement de pile.

Le message trompait doublement. À l'écran, « impossible de créer une nouvelle
page de garde pour la pile » ; dans le journal, quarante lignes de mesure de
mise en page qui donnaient toutes les apparences d'une boucle de disposition.
La cause véritable était plus haut, en une ligne :

```
Le TargetType 'Button' ne correspond pas au type de l'élément 'ToggleButton'.
```

Ni la compilation ni les épreuves ne pouvaient le voir, celles-ci n'atteignant
pas la couche d'interface. **Une épreuve de convention le voit maintenant** :
elle lit le texte des fichiers, comme le contrôle du tiret cadratin, et
rapproche chaque style nommé du type de l'élément qui le porte. Vérifiée en
remettant la faute : elle échoue, et elle nomme le fichier et l'élément.

L'audit de tout le dossier n'a trouvé aucune autre incohérence.

### Ce qui n'est pas fait

**Aucun réglage fin par compte dans la note.** C'est un texte, pas un
formulaire.

**Le temps de jeu n'est pas exporté vers quoi que ce soit.** Il se lit dans la
fenêtre, et c'est tout.

## D119 - Ce qu'un second téléphone a montré en une heure

Le second appareil est arrivé, un Mi 9T Pro sous Android 11. Trois défauts en
sont sortis, dont aucun ne pouvait se voir avec un seul téléphone ou par la
lecture du code.

### Une fenêtre qui montre l'écran de verrouillage, et « 0 problème »

Le jeu ne s'ouvrait pas : la fenêtre affichait une horloge et un cadenas, et
l'application annonçait un lancement sans incident.

Mesuré, même version de scrcpy, mêmes options, les drapeaux de l'afficheur
virtuel créé :

```
Mi 9T Pro, Android 11 : FLAG_ROTATES_WITH_CONTENT, FLAG_PRESENTATION,
                        FLAG_OWN_CONTENT_ONLY
13T Pro,   Android 16 : … FLAG_TRUSTED, FLAG_ALWAYS_UNLOCKED, FLAG_OWN_FOCUS …
```

Sans `FLAG_ALWAYS_UNLOCKED`, l'afficheur suit le verrouillage du téléphone :
Android y impose le verrou, et aucune application ne s'y lance. scrcpy, lui,
ne s'en plaint pas, puisque l'afficheur a bien été créé.

**On mesure, on ne suppose pas une version.** Le niveau d'API à partir duquel
le drapeau apparaît dépend d'Android et du constructeur, et deux appareils ne
suffisent pas à le fixer. Le drapeau, lui, se lit sur l'appareil qu'on a
devant soi : `VirtualDisplayTrust` le cherche après l'ouverture, et le
lancement le signale au lieu de se taire.

C'est pour cela que le plancher d'API n'a pas été relevé : le relever à
trente-trois refuserait des appareils qui marchent peut-être, alors que la
mesure répond juste, appareil par appareil.

### Un tampon d'affichage pour tous, calculé sur un seul

Le tampon venait de la liaison du **premier** appareil résolu et valait pour
toutes les fenêtres. Avec un téléphone, juste par construction ; avec deux sur
des bandes différentes, faux :

```
13T Pro     11ac à 5220 MHz, -58 dBm  ->  25 ms
Mi 9T Pro      4 à 2462 MHz, -61 dBm  ->  42 ms
```

Le second recevait celui du premier. Le tampon est maintenant retenu par
appareil, comme la qualité l'est par compte.

### Un palier par compte qui oubliait la cadence

Le palier descendait bien jusqu'à la définition et au débit, mais pas jusqu'à
la cadence. Un compte en palier bas tournait donc toujours à soixante images,
c'est-à-dire à l'essentiel du coût.

Vu dans le journal, pas dans le code, et pas non plus par les épreuves : la
résolution du palier était juste, c'est son emploi qui était incomplet. La
ligne de commande, relue sur un processus vivant, a tranché :

```
avant    --new-display=1280x720/160 --video-bit-rate=2212K --max-fps=60
après    --new-display=1280x720/160 --video-bit-rate=2212K --max-fps=30
```

### Ce que le second appareil a appris aux analyseurs

Trois différences de sortie, toutes devenues des épreuves, aucune n'ayant fait
échouer un analyseur :

| | 13T Pro | Mi 9T Pro |
| :-- | :-- | :-- |
| Standard Wi-Fi | `11n` | `4`, un nombre |
| Lignes de batterie | avec `Dock powered` | sans |
| Encodeurs vp8 | logiciel seulement | matériel |

### Deux fausses pistes, pour mémoire

**« Server connection failed », deux fois.** La première venait du port du
débogage sans fil, changé quand l'appareil a été réactivé, et mon numéro de
série codé en dur était périmé. La seconde venait du serveur ADB, laissé dans
un mauvais état par mes propres arrêts forcés de scrcpy ; un
`adb kill-server` a suffi. Aucune des deux n'était un défaut de
l'application, et il valait mieux le vérifier que le supposer.

## D120 - Un avertissement qu'il faut survoler est un avertissement qu'on ne lit pas

Le bandeau d'incidents prenait deux à trois lignes pleine largeur au milieu de
la liste des comptes. La proposition était de le réduire à un sigle, expliqué
au survol.

**Le sigle seul a été refusé.** Ces messages annoncent une batterie qui va
lâcher, un téléphone qui se bride, une fenêtre qui n'affichera qu'un cadenas.
Ce sont exactement ceux qu'il ne faut pas manquer, et les cacher derrière un
survol aurait fait retomber l'application dans le défaut qu'elle passe son
temps à corriger : échouer en silence.

Le compromis retenu garde les deux : **un triangle, une seule ligne coupée, et
le texte entier au survol.** Les premiers mots portent l'essentiel, « Le
téléphone est à 8 %… », « L'appareil chauffe et commence à se brider… ». La
place gagnée est celle de deux lignes sur trois.

Le triangle passe du jaune au rouge quand le constat coupera la séance au lieu
de la gêner. La gravité vient de `DeviceHealth`, qui la calculait déjà pour
ordonner ses constats, et remonte par une propriété de plus.

**Éprouvé à l'écran**, sur l'appareil réel, en forçant l'état thermique par
l'outil officiel d'Android puis en le remettant :

```
override-status 2  ->  triangle jaune, « L'appareil chauffe et commence à se brider. Fermez un compte, ou descen… »
override-status 4  ->  triangle rouge, « L'appareil est trop chaud et se bride lourdement. Fermez un compte ou de… »
```

## D121 - Le niveau de batterie, et pas seulement son alerte

L'application lisait la batterie de chaque téléphone toutes les minutes depuis
D114, et n'en sortait qu'une phrase, à vingt pour cent. Question posée : est-ce
qu'on ne peut pas simplement afficher le niveau ?

Si, et le coût est nul : la lecture est déjà faite, gardée une minute par la
découverte. Ne pas la montrer, c'était garder pour soi ce qu'on savait déjà.

**Une jauge dessinée, pas seulement un chiffre.** Vingt et un pixels à côté du
nom de l'appareil, un éclair quand il est branché, le pourcentage à droite. Une
jauge se lit sans se lire, et c'est ce qu'on demande à une information qu'on
veut voir du coin de l'oeil pendant qu'on fait autre chose. Elle reste grise
tant que rien ne presse : une jauge qui crie à quatre-vingts pour cent
n'apprend rien, et on cesse de la regarder.

**Tous les appareils joignables, pas seulement ceux qui jouent.** Le bilan de
`RefreshHealthAsync` n'interroge que les téléphones qui portent une fenêtre,
et c'était bon pour un avertissement. Pour une jauge, c'était l'inverse du
besoin : le niveau se regarde *avant* d'ouvrir cinq comptes. La lecture de la
batterie sort donc de cette boucle et passe par tous les appareils connectés.

**Les seuils ne sont plus écrits deux fois.** `BatteryReading.Concern` rend le
palier, et le bandeau comme la couleur de la jauge le lisent. Deux jeux de
seuils auraient fini par diverger, et une jauge rouge sans un mot pour
l'expliquer est pire qu'une jauge grise.

### Ce que la vérification a trouvé

Le seuil bas ne se laisse pas attendre : le forcer était le seul moyen de voir
la couleur. `dumpsys battery unplug` puis `set level 15` sur le Mi 9T Pro, et
l'écran a montré **un éclair sur un téléphone débranché**, aucune alerte, une
jauge grise à quinze pour cent.

Ce n'était pas l'artefact de l'outil. Le relevé dit ceci :

```
AC powered: false
USB powered: false
Wireless powered: false
status: 2
level: 15
```

`IsCharging` unissait les lignes de prise et l'état numérique par un « ou ».
Le commentaire disait pourtant déjà le contraire : les lignes « … powered »
disent la prise elle-même, l'état numérique traîne. Le code faisait le
raisonnement inverse de son propre commentaire, et **un téléphone débranché
dont l'état numérique traîne ne recevait aucune alerte de batterie basse.**

Les lignes de prise ont désormais le dernier mot ; l'état numérique ne sert
plus que de repli, pour un appareil qui n'écrirait aucune ligne de prise. Le
relevé ci-dessus est devenu une épreuve, avec sa provenance.

C'est la troisième fois que forcer un état sur un vrai téléphone trouve un
défaut qu'aucune relecture n'avait vu, après D115 et D120. Le point de méthode
tient en une phrase : **une branche qu'on ne peut pas atteindre en jouant
normalement doit être atteinte de force, sinon elle n'est pas vérifiée.**

### Éprouvé à l'écran

Sur les deux téléphones, l'un débranché à 99 %, l'autre en charge à 82 %, puis
le second forcé :

```
99 %, débranché  ->  jauge pleine, grise, pas d'éclair
82 %, en charge  ->  jauge aux quatre cinquièmes, éclair
15 %, débranché  ->  jauge et chiffre orange, bandeau « Le téléphone est à 15 %… »
7 %,  débranché  ->  jauge et chiffre rouges, bandeau « … Branchez-le maintenant »
```

L'appareil a été remis dans son état par `dumpsys battery reset`.

## D122 - Le tour des textes affichés

Question posée : les astuces, les aides et les messages d'erreur sont-ils
encore justes et compréhensibles, et manque-t-il des traductions ? Le tour a
été fait en entier, mécaniquement puis à la lecture des 578 textes.

### Le socle était sain

Trois langues, mêmes clés, aucun texte vide, aucun trou de format discordant,
aucune clé citée sans exister, et pas un seul texte en dur dans le XAML. Les
épreuves qui gardent ces règles ont tenu.

### Le réglage de langue n'agissait pas

C'est la trouvaille de la journée, et elle était invisible : le développeur
comme l'utilisateur sont français sur un Windows français, donc la langue
affichée était la bonne par accident.

`ApplyLanguageAsync` lisait le réglage, posait la culture et le journalisait.
Une sonde posée trente millisecondes plus tard, juste avant la première
fenêtre, réglage sur « en » :

```
Langue de l'interface : en (réglage en, Windows fr-FR).
SONDE culture avant fenetre : fr-FR / fr-FR -> COMPTES DOFUS TOUCH
```

**Une culture posée dans une méthode `async` voyage dans le contexte
d'exécution : elle revient à sa valeur d'avant dès que la méthode rend la
main à son appelant.** La lecture est donc séparée de la pose, et la pose
confiée à une méthode ordinaire, appelée par celle qui bâtira les fenêtres.
Un appel synchrone n'empile ni ne restaure de contexte. Même sonde après
correction :

```
SONDE culture avant fenetre : en / fr-FR -> DOFUS TOUCH ACCOUNTS
```

L'interface passe à l'anglais, et les nombres gardent le format français, ce
qui est exactement la règle que `Strings.Format` énonce depuis le début : la
langue et le pays sont deux réglages.

### Trois textes disaient faux

| Texte | Ce qu'il disait | Ce qui est vrai |
| :-- | :-- | :-- |
| `SleepExplanation` | « DT Hub maintient l'écran de l'appareil allumé » | D115 a mesuré le contraire : `--keep-active` maintient l'afficheur virtuel, pas l'écran |
| `QualityHighTip` | « à la définition de la fenêtre, sans aucune borne » | le palier est borné à 1440 depuis qu'un même palier coûtait deux fois plus sur un écran 4K |
| `QualityMaximumShort` | « Max » | le même palier s'appelle « Haute » dans les réglages ; deux noms pour une chose |

Les deux premiers sont des textes qui ont survécu à la décision qui les a
rendus faux. C'est le défaut propre aux textes d'aide : rien ne les compile.

### Dix textes affichés étaient écrits en dur

Dont le nom donné à un compte neuf, les trois cadences du réglage de qualité,
le nom du profil principal, et le titre de la boîte « Ajouter un compte » qui
avait pourtant déjà sa clé. Tous passent maintenant par les ressources, en
trois langues.

### L'épreuve a d'abord été inutile, et c'est le point de méthode

`DisplayedTextTests` garde la porte. Sa première version cherchait les
caractères accentués, et elle passait au vert avec la faute remise en place :
« Connexion en cours » n'a pas un seul accent, et cinq des dix fautes non
plus. **Une épreuve de convention doit être éprouvée sur la faute qu'elle
prétend attraper**, comme `StyleTargetTests` l'a été. La seconde version
compte les mots hors des trous de format : un identifiant, un chemin, une
adresse ou une chaîne d'interpolation n'en font pas deux. Vérifiée en
replaçant la faute.

### L'espagnol parlait deux fois

Trente et une clés vouvoyaient quand le reste du fichier tutoie, et
`AccountAdded` faisait les deux dans la même phrase. Les fautives sont pour
l'essentiel les plus récentes : une traduction s'écrit au fil de l'eau et le
registre se perd sans que rien ne le signale. Elles reviennent au tutoiement.

### Ce qui a été vu sans être corrigé

Quand toutes les fenêtres mémorisées échouent à s'ouvrir au démarrage et que
le panneau est masqué, l'application se ferme sans un mot : le compte de
fenêtres tombe à zéro et la règle « plus aucune fenêtre ni panneau » conclut à
l'arrêt. Observé deux fois de suite pendant ce tour, sur un serveur ADB
fatigué. C'est de la même famille que le défaut corrigé en D113, mais sur le
chemin du démarrage, et cela dépasse le périmètre d'un tour de textes.

## D123 - Le cadenas du Mi 9T Pro : ce que la mesure a montré

Plainte : sur le Mi 9T Pro, « les 2 app ne fonctionnent pas forcément bien et
la session est verrouillée ». L'application avait déjà son avertissement, mais
il fallait vérifier ce qu'il vaut plutôt que le répéter.

### Le jeu tourne, c'est Android qui dessine le verrou par-dessus

Afficheur virtuel ouvert à la main sur ce téléphone, jeu lancé sur les deux
profils, téléphone verrouillé :

```
displayId=21
  * ActivityRecord{... u0  com.ankama.dofustouch/.MainActivity t61}
  * ActivityRecord{... u10 com.ankama.dofustouch/.MainActivity t62}  mResumedActivity
```

Les deux activités sont vivantes et au premier plan. La fenêtre, elle, montre
l'heure et un cadenas. Le jeu ne refuse donc pas de se lancer : il est caché.

Les drapeaux de l'afficheur, les deux téléphones verrouillés au même instant :

| Mi 9T Pro, Android 11 | 13T Pro, Android 16 |
| :-- | :-- |
| `FLAG_PRESENTATION` | `FLAG_PRESENTATION` `FLAG_TRUSTED` `FLAG_OWN_DISPLAY_GROUP` `FLAG_ALWAYS_UNLOCKED` `FLAG_TOUCH_FEEDBACK_DISABLED` |

### Déverrouiller suffit, et ça tient

Téléphone déverrouillé à la main, fenêtres déjà ouvertes : elles montrent le
jeu, sans relance. Et le verrou ne revient pas, ce qui n'allait pas de soi.
Mesuré, veille réglée à soixante secondes, téléphone débranché, « Rester
activé » à zéro :

```
session ouverte, 4 minutes sans y toucher   Awake   deviceLocked=0
session fermée, 100 secondes plus tard      Dozing  deviceLocked=1
```

**Sur cet Android 11, une session ouverte tient le téléphone éveillé**, donc
déverrouillé. Un seul déverrouillage au début de la séance suffit, tant qu'une
fenêtre reste ouverte. Il n'y a pas besoin de retirer le verrouillage d'écran,
qui était l'autre issue envisagée et la mauvaise : elle laisse le téléphone
ouvert en permanence pour un gain nul.

À noter, cela nuance D115 : `--keep-active` n'y gardait pas l'écran allumé, sur
un Android 16 dont l'afficheur virtuel a son propre groupe d'affichage. Sur
Android 11, où il n'en a pas, l'écran physique reste allumé toute la session.
C'est le prix à payer, et il se voit sur la batterie.

### L'avertissement était faux deux fois

**Il criait quand tout allait bien.** La condition ne regardait que le drapeau
de l'afficheur, c'est-à-dire ce dont l'appareil est capable, jamais l'état du
verrou, c'est-à-dire où il en est. Téléphone déverrouillé, jeu à l'écran,
l'application annonçait quand même « Un Android plus récent est nécessaire ».
Un nouveau `DeviceLock` lit `dumpsys trust`, et les deux conditions doivent
tenir ensemble.

**Et il ne durait pas deux secondes.** Le constat était ajouté au rapport de
lancement, qui pose `Problem` une fois ; le balayage suivant, deux secondes
plus tard, recalcule `Problem` à partir des avertissements de découverte et du
bilan d'appareil, et l'efface. Personne ne l'a jamais lu ailleurs que dans le
journal. Le constat est donc passé dans `DeviceHealth`, qui est refait toutes
les deux secondes : il paraît tant qu'il est vrai, et disparaît de lui-même au
déverrouillage comme à la fermeture de la dernière fenêtre. Vérifié à l'écran
dans les deux sens.

Le message dit maintenant quoi faire, au lieu d'annoncer qu'il n'y a rien à
faire.

### Ce que le téléphone vaut, mesuré sous charge

Deux comptes ouverts, réglages réels de l'application (1080p, 60 ips,
11,2 Mb/s par fenêtre), huit minutes :

```
t+2min  thermique=0  batterie=81%  30,5 °C  libre=1801 Mo
t+4min  thermique=0  batterie=80%  31,2 °C  libre=1795 Mo
t+6min  thermique=0  batterie=80%  31,7 °C  libre=1678 Mo
t+8min  thermique=0  batterie=79%  32,2 °C  libre=1712 Mo
```

Aucun bridage, +2,7 °C, environ dix-huit pour cent de batterie par heure,
écran allumé compris. L'encodeur matériel arrive en tête pour h264 comme pour
h265, donc aucun forçage n'est nécessaire. La liaison est du Wi-Fi 5 à
5220 MHz, -57 dBm, 780 Mb/s annoncés, pour deux flux à 11,2 Mb/s : le réseau
n'est pas la contrainte.

**La contrainte est la mémoire.** Six gigaoctets, dont 1,7 libre à deux
comptes sur l'écran de connexion. C'est ce qui limitera le nombre de comptes
sur ce téléphone, pas le processeur ni le réseau.

## D124 - Ce que le Mi 9T Pro ne peut pas faire, et pourquoi

Plainte suivante sur le même téléphone : « des fois ça me dit dofus cannot be
reached, je peux rien faire dans la fenêtre ». Deux symptômes, deux causes
distinctes, et aucune n'était celle du cadenas de D123.

### Les clics : l'appareil refuse l'injection

La sonde d'entrée de l'application, posée sur les deux téléphones :

```
Mi 9T Pro  : java.lang.SecurityException: Injecting to another application
             requires INJECT_EVENTS permission
13T Pro    : (silence, code 0)
```

C'est le défaut que `InputInjectionCheck` décrit depuis toujours, et la cause
est celle que la fiche Xiaomi annonce : le réglage « Débogage USB (réglages de
sécurité) » n'est pas actif. Deux obstacles concrets sur cet appareil, tous
deux relevés : **le débogage USB est à zéro** (`adb_enabled = 0`, la liaison se
fait en sans-fil) et **il n'y a pas de carte SIM** (`gsm.sim.state =
ABSENT,ABSENT`), que MIUI exige pour activer ce réglage. Le compte Xiaomi, lui,
est bien connecté.

Tant que ce réglage n'est pas actif, ce téléphone est en lecture seule : on
voit le jeu, on n'y touche pas.

### Les déconnexions : une conclusion que la mesure a démentie

**Ce qui suit a été écrit puis réfuté le lendemain. Je le laisse, et j'écris
la correction dessous : une décision effacée n'apprend rien.**

C'est la trouvaille de fond, et elle explique le « cannot be reached ». Deux
comptes ouverts, `dumpsys activity processes` :

```
Mi 9T Pro, Android 11   vis+ 2 F/A/TOP  u10a260 (vis-activity)
                        cch    b/ /CRE  u0a260  (cch-rec)      <- en cache
13T Pro,   Android 16   fg     T/A/TOP  u999a475 (top-activity)
                        vis+ 2 F/A/TOP  u0a475   (vis-activity)
```

Sur Android 11, le second compte tombe **en cache** : plus de priorité, plus
de garanties, et le système peut le fermer quand il veut. Sur Android 16, les
deux restent au premier plan.

La raison se lit dans les drapeaux de l'afficheur, déjà relevés en D123 :
`FLAG_OWN_DISPLAY_GROUP` est présent sur le 13T et absent sur le 9T. Un
afficheur qui a son propre groupe a sa propre activité de tête ; sans lui,
tous les afficheurs partagent la même, et le système n'en garde qu'une.

**Ce n'est pas un réglage, c'est la version d'Android.** Le Mi 9T Pro peut
tenir un compte, pas plusieurs.

### La correction, mesurée le lendemain

Le même téléphone, deux comptes ouverts, relevé toutes les vingt secondes
pendant plusieurs minutes :

```
u0a260 = vis+ 2 (vis-activity)
u10a260 = vis+ 3 (vis-activity)
```

**Les deux sont vivants et le restent.** Ni cache, ni gel. La séquence a été
reprise à l'identique, A puis B, téléphone déverrouillé : rien ne retombe en
cache.

Ce que j'avais pris pour une limite structurelle était un état de passage. Le
relevé d'hier disait `cch-rec`, c'est-à-dire le **souvenir** d'un processus
déjà tombé, et non une instance vivante reléguée. Le jeu n'était alors pas
sorti des restrictions de batterie sur cet appareil, et la mémoire y était
plus serrée qu'aujourd'hui.

L'absence de `FLAG_OWN_DISPLAY_GROUP` reste un fait ; la conséquence que j'en
ai tirée, non. **L'avertissement bâti dessus est retiré**, avec sa clé de
traduction, sa lecture du drapeau et ses épreuves : un faux positif est
exactement ce que ce projet passe son temps à corriger ailleurs.

La vraie contrainte de ce téléphone reste celle qui était déjà mesurée : la
mémoire. Six gigaoctets, 1,5 libre à deux comptes.

Une circonstance aggravante, mesurée elle aussi : le jeu **n'est pas dans la
liste blanche d'économie d'énergie** de ce téléphone, alors qu'il l'est sur le
13T Pro (`user,com.ankama.dofustouch,10475`). La préparation décrite dans
l'aide n'a jamais été faite sur le second appareil, ce qui accélère la
fermeture du compte mis en cache.

### L'application le dit maintenant

Un constat de plus dans `DeviceHealth` : plusieurs fenêtres sur un appareil
dont les afficheurs partagent un groupe. Il se lève au deuxième compte, se
tait au premier, et passe après le cadenas parce qu'un cadenas cache tout
alors qu'un encombrement laisse au moins un compte jouable. L'ordre est tenu
par une épreuve, vérifiée en l'inversant.

Le drapeau se lit dans le relevé que la confiance de l'afficheur faisait déjà :
pas un « dumpsys display » de plus.

### Ce qui n'a pas été fait, et pourquoi

Détecter automatiquement le refus d'injection au lancement aurait évité à
l'utilisateur de chercher. La sonde envoie pourtant une touche à l'appareil, et
`InputInjectionCheck` dit en toutes lettres qu'elle n'est envoyée que sur
demande, jamais d'elle-même. Cette règle vaut mieux qu'un avertissement de
plus : la question est posée à l'utilisateur plutôt que tranchée ici.

## D125 - Informe-t-on vraiment l'utilisateur ?

Question posée après les deux tours précédents : d'accord, mais est-ce que
l'information arrive ? Le tour a porté sur ce que l'application sait et ne dit
pas, plutôt que sur ce qu'elle dit.

### Ce qu'elle savait sans le dire

L'inventaire des commandes qu'elle pose au téléphone tient en quatorze lignes.
Une manquait, et c'était la plus utile : `dumpsys deviceidle whitelist`.
L'application explique depuis longtemps qu'il faut retirer le jeu des
restrictions de batterie, c'est la première cause des fenêtres qui se figent,
et **elle ne vérifiait jamais que c'était fait**. Les deux téléphones du même
utilisateur, relevés le même jour :

```
13T Pro    user,com.ankama.dofustouch,10475   <- préparé
Mi 9T Pro  (rien)                             <- jamais fait
```

Le second est justement celui qui se déconnecte. L'aide était bonne, elle
n'avait pas été appliquée là, et rien ne le disait. Un `BatteryExemption` lit
la liste, et le bilan porte le constat.

Le contrôle porte sur l'appareil et non sur le compte, et c'est dit dans le
type : Android tient sa liste par identifiant d'application, une copie du jeu
dans un second profil est une application distincte, et conclure compte par
compte demanderait de deviner l'identifiant de chaque copie. « Ce téléphone
n'a jamais été préparé » est la chose vraie qu'on peut affirmer.

### Le bandeau cachait ce qu'il ne montrait pas

Le Mi 9T Pro portait **trois constats en même temps** : verrou, un seul compte
actif possible, batterie non préparée. Le journal les avait tous les trois. Le
bandeau en montrait un, et les deux autres n'étaient nulle part, **pas même au
survol** : `HealthSummary` ne portait que le pire.

C'est le défaut que D120 refusait déjà, à une échelle près. Cacher un message
derrière un survol et le cacher derrière un autre message plus grave reviennent
au même : il faut corriger le premier problème pour apprendre l'existence du
second, et on découvre les trois en trois soirées.

Le bandeau montre donc maintenant **un constat par ligne**, chacun tronqué à
une ligne, du plus grave au plus anodin, le texte entier au survol. Le nombre
de lignes suit le nombre de vrais problèmes, qui est zéro la plupart du temps.
`DeviceHealth.Worst` reste pour qui ne veut qu'un texte ; `Every` sert
l'affichage.

Ce que D120 refusait, c'était un message unique qui prenait trois lignes à lui
seul en s'enroulant. Trois constats sur trois lignes, ce n'est pas la même
chose : chaque ligne dit un fait entier.

### Vérifié à l'écran

Sur le Mi 9T Pro, verrouillé, deux comptes ouverts, batterie non préparée :

```
⚠ Le téléphone est verrouillé, et ses fenêtres de jeu montrent donc son écran…
  Ce téléphone ne garde qu'un seul compte actif à la fois. Android met les a…
  Le jeu n'est pas à l'abri de l'économie d'énergie sur ce téléphone. Android…
```

Trois lignes, triangle rouge, et chacune se lit sans souris.

### Ce qui reste su et tu

Le refus d'injection d'entrées. La sonde existe, elle est sûre, et elle donne
un verdict en une seconde ; mais elle envoie une touche à l'appareil, et
`InputInjectionCheck` dit en toutes lettres qu'elle n'est envoyée que sur
demande. La règle vaut mieux qu'un avertissement de plus, et la question est
posée à l'utilisateur plutôt que tranchée ici.

## D126 - Un style écrit sur l'élément jette celui du thème

Signalé avec une capture : dans la fiche « Rien ne répond dans la fenêtre »,
le verdict de la sonde d'entrée était illisible, noir sur la carte sombre.

La cause tient en un mot manquant. Le verdict portait son propre style, pour
passer en orange gras quand l'appareil refuse :

```xml
<TextBlock.Style>
  <Style TargetType="TextBlock">      <!-- sans BasedOn -->
    <Style.Triggers>
      <DataTrigger Binding="{Binding VerdictIsRefusal}" Value="True">
        <Setter Property="Foreground" Value="{DynamicResource WarningBrush}" />
```

**WPF remplace, il n'étend pas.** Un style écrit à même l'élément sans
`BasedOn` jette le style implicite du thème : la police, la taille, et
surtout la couleur du texte, qui retombe alors sur le noir par défaut de WPF.
Seul le verdict de refus se voyait, parce que lui seul posait une couleur,
dans son déclencheur. Les deux autres, dont celui qui annonce que tout va
bien, s'écrivaient en noir sur fond sombre.

Rien ne le signalait : ni la compilation, ni l'exécution, ni l'oeil, tant
qu'on ne tombait pas sur le bon verdict.

Le dépôt en portait deux cas, l'autre dans le bandeau d'incidents, qui s'en
tirait par hasard : il posait sa police sur l'élément et sa couleur dans le
style. Les deux dérivent maintenant du style implicite.

`StyleTargetTests` gagne un second contrôle : tout style écrit sur un élément
doit dériver du style implicite de son type, quand le thème en déclare un.
Vérifié en remettant la faute, comme le premier contrôle du même fichier.

**Éprouvé à l'écran**, la fenêtre ouverte par une sonde provisoire au
démarrage et le test lancé par la même sonde : le verdict s'affiche en blanc.

## D127 - La préparation batterie, toutes marques confondues

Question posée après l'ajout du contrôle : il faut bien que ça vaille pour
toutes les marques ?

**Le contrôle, oui.** Il pose `dumpsys deviceidle whitelist`, qui est la liste
d'Android et non celle d'un constructeur. Aucune marque n'apparaît dans
`BatteryExemption` ni dans `DeviceHealth` : la même commande répond de la même
façon sur les sept familles que l'aide décrit.

**Le chemin pour y arriver, non**, et c'est la limite à écrire plutôt qu'à
taire. Chaque fiche de marque donne le menu de sa surcouche, et rien ne
garantit que ce menu écrit dans la liste d'Android :

| Marque | Ce que l'aide donne | Écrit dans la liste d'Android ? |
| :-- | :-- | :-- |
| Standard | Applications › le jeu › Batterie › Sans restriction | oui, c'est le chemin d'Android |
| Amazon | Optimisation de la batterie, à désactiver | oui, même chemin sous un autre nom |
| Xiaomi | Économiseur de batterie › Aucune restriction | **mesuré oui** : le 13T Pro porte l'entrée |
| OnePlus | Activité en arrière-plan › Sans restriction | probable, c'est le réglage d'Android remonté |
| Samsung | Applications jamais mises en veille | liste maison, peut laisser celle d'Android vide |
| Honor | Lancement d'applications, mode manuel | mécanisme maison |
| vivo | Consommation en arrière-plan › Autoriser | mécanisme maison |

Une seule marque est mesurée, faute d'avoir les autres appareils, et les deux
téléphones du banc sont des Xiaomi. Sur Samsung, Honor et vivo, suivre la
fiche pourrait laisser l'avertissement en place : ce serait un faux positif,
exactement ce qu'on a reproché à l'avertissement du cadenas.

**Le message nomme donc le réglage universel** plutôt que de renvoyer
seulement à la fiche : « le réglage qui compte pour Android s'appelle Sans
restriction, dans la fiche batterie du jeu ; votre marque peut en demander
d'autres en plus ». C'est vrai partout, ça se vérifie sur l'appareil, et ça
n'invente aucun chemin de menu pour des téléphones qu'on n'a pas.

Ce qui n'est pas fait : ajouter le chemin d'Android à chacune des cinq fiches
de marque. Il faudrait écrire des menus qu'on ne peut pas ouvrir, et le dépôt
mesure au lieu de supposer.

## D128 - Deux téléphones, un message qui n'en nomme aucun

Signalé avec une capture : « c'est normal, j'ai tous ces messages ? », deux
avertissements affichés en même temps.

Le premier, « la liste des profils Android n'a pas pu être lue », était vrai
sur le moment et faux dix secondes plus tard : le 13T Pro avait changé de port
de débogage sans fil, de 45573 à 33439. L'application s'est reconnectée toute
seule et le balayage suivant a effacé le message. Rien à corriger, et c'est
plutôt une bonne nouvelle : le message est apparu quand il fallait et parti
quand il fallait.

Le second était juste, mais muet sur l'essentiel : **il ne disait pas de quel
téléphone il parlait.** Les deux appareils étaient connectés, un seul est
concerné, et le message se lisait « Android n'a pas ce jeu dans sa liste des
applications à l'abri de l'économie d'énergie » sans plus. La personne va
régler le mauvais téléphone, ou les deux.

Les avertissements de découverte, eux, nomment l'appareil depuis toujours :
« Xiaomi 13T Pro : la liste des profils… ». Le bilan d'appareil ne le faisait
pas, parce qu'il a été écrit du temps d'un seul téléphone.

Le nom passe donc devant chaque constat **dès qu'il y a plusieurs appareils
sous revue**, et pas avant : avec un seul, les messages disent déjà « le
téléphone » et le nommer serait du bruit. C'est la même règle que celle des
comptes d'un profil, singulier ou pluriel selon le nombre.

Éprouvé à l'écran avec les deux téléphones présents, juste avant que le second
ne parte :

```
⚠ Xiaomi Mi 9T Pro : Android n'a pas ce jeu dans sa liste des applications à l'…
```

## D129 - La place du message est la moitié du message

Demande, une capture à l'appui : « on peut mettre les erreurs au bon endroit ?
en dessous du device, qu'on sache de quoi on parle ».

La capture montrait le défaut mieux qu'un long texte. Un seul avertissement,
en bas de la liste, juste sous la ligne du Xiaomi 13T Pro passé hors ligne. Il
parlait du Mi 9T Pro. Tout invitait à lire le contraire.

D128 avait traité le symptôme en préfixant le nom de l'appareil dès qu'il y en
a plusieurs. C'était une rustine : le message restait au mauvais endroit, et le
préfixe ne servait qu'à contredire ce que la position affirmait.

**Chaque constat s'affiche maintenant sous l'en-tête de son appareil**, avant
ses comptes, avec le triangle coloré selon la gravité et le texte entier au
survol. Le nom n'a plus besoin d'être répété : il est juste au-dessus.

Le bandeau du bas ne disparaît pas pour autant. Il garde ce qui ne vise aucun
appareil, les incidents de découverte et la reprise d'une fenêtre perdue, et
**les constats d'un appareil qui n'a aucune ligne dans la liste** : celui-là
n'a pas d'en-tête où loger son message, et le perdre serait pire que de le
mettre au mauvais endroit. Ceux-là seuls gardent le préfixe de D128, puisque
rien autour d'eux ne les nomme.

La demande proposait aussi un sigle seul, expliqué au survol. Refusé pour la
troisième fois, et pour la raison de D120 : ces messages annoncent une batterie
qui lâche ou un jeu qu'Android va geler, et un avertissement qu'il faut
survoler pour découvrir est un avertissement que personne ne lit. Bien placé,
le texte n'a plus besoin d'être caché.

## D130 - Le démarrage attendait les téléphones éteints, un par un

Demande : « quand je lance l'app la première fois ça met du temps avant
d'afficher les devices, possible de mettre un loader ? »

Le témoin a été posé, mais la mesure a d'abord cherché d'où venaient les
secondes. Chronomètre sur les commandes que l'application enchaîne :

```
adb devices                         58 ms
pm list users                      105 ms
adb connect (appareil présent)     189 ms
adb connect (port fermé)         2 016 ms
adb connect (machine éteinte)   22 268 ms
```

Vingt-deux secondes, c'est le délai que le système accorde à une adresse qui
ne répond pas du tout. Le registre en contient une par téléphone mémorisé, et
`TryReconnectAllAsync` les essayait **en file**, au motif écrit dans sa propre
documentation : « ADB sérialise de toute façon les connexions ».

**La mesure dit le contraire.** Deux connexions vers des appareils absents,
lancées ensemble :

```
une seule            22,3 s
deux en parallèle    19,3 s
```

Elles ne se gênent pas. La file faisait donc payer la somme des attentes pour
rien : deux téléphones éteints, quarante-quatre secondes d'écran vide.

Trois changements, dans cet ordre d'importance :

1. **Les tentatives sont menées de front.** Le commentaire qui les justifiait
   est remplacé par la mesure qui le dément.
2. **La dernière adresse connue n'a plus que cinq secondes**, vingt-cinq fois
   ce qu'une connexion réussie demande. Au-delà, le balayage mDNS prend le
   relais, et c'est lui qui sait retrouver un appareil dont le port a changé.
   L'échéance est distinguée de l'arrêt demandé par l'utilisateur : les
   confondre ferait continuer un balayage qu'on vient d'annuler. Les deux cas
   sont éprouvés.
3. **Le témoin demandé**, un arc qui tourne et « Recherche des téléphones… »,
   tant que le premier balayage n'a rien rendu. Il ne tourne que tant qu'il est
   à l'écran : une animation sans fin sur un élément replié réclamerait une
   image à chaque rafraîchissement pour rien.

### Le témoin a été faux du premier coup

Signalé aussitôt : « le loader est buggé, il s'affiche mal ». L'arc portait
deux centres de rotation, `RenderTransformOrigin="0.5,0.5"` sur le calque et
`CenterX/CenterY` sur la transformation. **Ils s'additionnent** : la rotation
se faisait autour du coin bas-droit, et l'arc décrivait une orbite au lieu de
tourner sur lui-même. Un seul centre subsiste.

Vérifié en capturant six images successives à deux cent vingt millisecondes
d'intervalle : l'ouverture de l'arc fait le tour, le cercle ne bouge pas.

## D131 - Distinguer un téléphone absent d'un téléphone qui refuse

Signalement : « je viens d'activer le débogage sans fil mais il se met pas en
ligne », puis, à l'hypothèse d'une association perdue : « c'est bizarre car
j'ai pas enlevé l'association donc je capte pas ».

L'objection était juste, et elle a mené à un signal mesurable.

### Ce que les trois échecs disent, au caractère près

```
port fermé        cannot connect to 192.168.1.16:45573: … (10061)
machine absente   cannot connect to 192.168.1.99:40000: … (10060)
clé refusée       failed to connect to 192.168.1.16:37697
```

Les deux premiers portent un code d'erreur réseau : la connexion TCP n'a pas
abouti. Le troisième n'en porte aucun, parce qu'il n'y a pas eu de faute
réseau : **le téléphone a accepté la connexion, puis refusé la poignée de
main.** Vérifié à la main : le port 37697 acceptait bien une connexion TCP au
même moment.

C'est la seule cause qu'une nouvelle association répare, et la seule qu'on ne
devine pas, puisque rien n'a été désassocié.

`AdbConnectFailure.MeansRefusedKey` lit cette différence, et les trois messages
relevés sont devenus des épreuves, accents et apostrophes typographiques de
Windows compris. Le doute remonte par `ReconnectOutcome.RefusedByDevice` et par
les annonces mDNS qui refusent, réunis avant d'être comptés. Deux refus
d'affilée avant de conclure : une tentative peut tomber au mauvais moment.

### Deux fausses pistes, écartées par la mesure

**Deux serveurs ADB de versions différentes.** scrcpy embarque son propre
`adb.exe` en 37.0.0, l'application en utilise un en 37.0.1, et c'est celui de
scrcpy qui détenait le port 5037. Toutes les commandes parlaient donc à un
serveur d'une autre version. Le soupçon était bon, la conclusion non : serveur
redémarré proprement en 37.0.1, le refus est identique.

**Et la faute était la mienne**, ce qu'il faut écrire plutôt que laisser
planer. L'application pose déjà `ADB` dans l'environnement de scrcpy, qui
honore cette variable et emploie donc notre copie ; le commentaire du code le
dit depuis toujours. Le binaire de scrcpy tournait parce que mes propres
sondes lançaient `scrcpy.exe` à la main, sans la variable. Vérifié après coup :
un seul `adb.exe` vit sur le poste quand seule l'application travaille.

**Le pare-feu.** Les deux binaires ont une règle d'autorisation active. Écarté
par lecture, sans rien modifier.

### Ce que ce signal ne couvre pas

Dans le cas même qui l'a motivé, il ne s'allume pas, et il faut le dire. Le
téléphone écoutait sur un port neuf, l'application ne connaissait que l'ancien,
et **plus aucune annonce mDNS ne parvenait au poste** : elle n'a donc jamais
frappé à la bonne porte. Le refus n'a été constaté qu'à la main, sur le port
découvert avant que les annonces ne cessent.

Autrement dit, ce constat vaut quand l'appareil s'annonce ou que son port n'a
pas changé. Quand les deux manquent, il reste « hors ligne », ce qui est vrai
faute de mieux.

## D132 - Dire ce qu'on ne sait pas, et nommer ce qu'on fait

Suite de D131, et la demande est plus nette : « ce que je veux c'est que les
utilisateurs sachent pourquoi ça marche pas ; là c'est écrit hors ligne alors
qu'il est pas associé ».

### Quand on ne peut pas prouver, on peut ordonner

D131 sait reconnaître un refus de clé, mais seulement quand l'application
atteint le port où le téléphone écoute. Dans le cas qui l'a motivée, elle ne
l'atteignait pas : port mémorisé périmé, plus aucune annonce mDNS. Elle en
restait donc à « hors ligne », ce qui est vrai et n'apprend rien.

Un état qu'on ne peut pas trancher se dit quand même, à condition de dire dans
quel ordre chercher. Le survol d'un appareil hors ligne donne maintenant les
quatre causes, de la plus fréquente à la plus surprenante : éteint, autre
réseau, débogage sans fil coupé, association perdue. La dernière porte la
phrase qui manquait : **un téléphone oublie un PC tout seul plus souvent qu'on
ne croit, et rallumer le débogage sans fil ne la rétablit pas.**

C'est exactement le raisonnement que l'utilisateur a dû faire à la main, et
qu'il a fini par valider en regardant la liste des appareils associés du
téléphone.

### Un bouton doit dire ce qu'il fait

Remarque suivante, dans la foulée : « y a le bouton pour enlever l'association
alors qu'il est pas associé, c'est pas logique ».

Le bouton s'appelait « Rompre l'association ». Il n'annule rien côté téléphone :
il retire l'appareil de ce PC, ses comptes et ses réglages. Le dépôt le savait
et se contredisait sur toute la ligne : les clés s'appellent `ForgetDevice*`, et
la phrase de confirmation disait déjà « le téléphone garde sa propre liste,
retirez-y ce PC depuis Débogage sans fil si vous voulez l'en effacer aussi ».
Seul le nom du bouton prétendait le contraire.

Il s'appelle donc « Oublier l'appareil », dans les trois langues, et sa bulle
ajoute que le téléphone n'est pas touché. Le bouton reste affiché sur un
appareil non associé, et c'est voulu : c'est précisément là qu'on veut retirer
une entrée devenue morte.

### Et le dessin suivait l'ancien nom

Remarqué aussitôt après : « du coup l'icône est plus trop la même, non ? ».
Le bouton portait une chaîne rompue, qui disait exactement ce qu'il ne fait
pas. L'application avait déjà son dessin pour retirer une chose d'elle-même,
la corbeille de la suppression de profil, tracée à même la fenêtre des
profils.

Elle devient un style nommé, `BinGlyph`, et sert aux trois boutons qui
retirent quelque chose : les deux qui oublient un appareil et celui qui
supprime un profil. Un geste, un dessin, écrit une fois. La chaîne rompue
n'avait plus d'emploi et a été retirée, quarante-neuf lignes de gabarit en
moins.

### Dire par où réparer, sans prendre la place

Dernière demande, et elle porte trois contraintes : « faut pas que ça prenne
trop de place, et ça s'affiche seulement quand il faut réassocier, et au
niveau du téléphone concerné ».

La première tentative les manquait toutes les trois : une phrase sous la liste
entière, visible en permanence, rattachée à aucun appareil. Elle a été retirée.

Ce qui reste tient en une ligne courte, sous le seul appareil dont le refus a
été constaté : « Par « Associer un nouvel appareil », en haut. » Le statut dit
déjà ce qui manque, cette ligne dit par où, et rien ne paraît sur un appareil
simplement éteint. La liste des causes possibles reste au survol, où elle ne
coûte rien.

Éprouvé à l'écran, les deux téléphones côte à côte : le 13T Pro, dont
l'application a constaté le refus toute seule, porte la mention ; le Mi 9T
Pro, dont le port ne répond plus du tout, garde son « hors ligne » et rien
d'autre.

## D133 - Ce que l'application demande au téléphone pendant qu'on joue

Demande : refaire un tour côté fluidité des fenêtres de jeu. Les deux
téléphones attendant leur réassociation, la partie mesurable à l'écran est
remise ; ce qui suit s'audite sans appareil.

### Le compte

Pendant une séance, palier moyen, par appareil :

```
ce qui réveille le téléphone      19,6 commandes/min
ce qui reste sur le PC            44,0 commandes/min
```

La distinction compte, et je l'avais d'abord ratée : `adb devices` et
`adb mdns services` sont servis par le serveur ADB local, ils ne traversent
pas le réseau et ne réveillent rien. Ce qui coûte au téléphone, ce sont les
`shell` et les `dumpsys`, pendant qu'il encode déjà un ou deux flux vidéo.

### Deux gaspillages, supprimés

**Le verrou, quinze fois par minute.** Le contrôle ajouté en D123 relit
`dumpsys trust` toutes les quatre secondes, et seulement sur les appareils
dont l'afficheur suit le verrouillage, c'est-à-dire les plus anciens et les
plus faibles. Quatre secondes se justifient tant que le téléphone est
verrouillé, pour que l'avertissement s'éteigne dans la foulée du
déverrouillage ; une fois déverrouillé, il n'y a plus rien à éteindre. La
fraîcheur suit donc la réponse précédente : quatre secondes verrouillé,
trente déverrouillé.

**Le balayage des annonces, douze fois par minute.** Il ne sert qu'à
retrouver ce qui manque, et il interrogeait le réseau toutes les cinq
secondes même quand tous les appareils connus répondaient. Espacé à trente
secondes dans ce cas, et non supprimé : il rattrape aussi un téléphone associé
autrefois qui se remet à s'annoncer.

```
téléphone   19,6  ->   6,6  (-66 %)
PC          44,0  -> 34,0  (-23 %)
```

### Ce que le banc a donné

Le 13T Pro réassocié, trois configurations, même contenu, quarante relevés
chacune. Wi-Fi 5 GHz, -54 dBm, 866 Mb/s annoncés.

| Configuration | pic d'images | zéros | thermique |
| :-- | --: | --: | --: |
| 1080p h264 à 11,2 Mb/s, palier moyen | 40 | 0/40 | 0 |
| 1080p h265 à 11,2 Mb/s | 44 | 7/40 | 0 |
| 1440p h264 à 24,3 Mb/s, palier haut | 44 | 2/40 | 0 |

**Les moyennes ne se comparent pas et il faut le dire** : scrcpy n'encode que
ce qui change, si bien qu'une moyenne mesure l'animation du jeu autant que le
tuyau. Les sept zéros du second essai disent un écran immobile, pas un codec
plus lent. Ce qui se compare est le pic, qui dit si quelque chose sature.

Il est identique dans les trois cas, et bien en dessous du plafond de
soixante. **Le tuyau ne sature jamais** : ni l'encodeur, ni la liaison, ni la
chaleur. Ce qui plafonne est le jeu lui-même, autour de quarante images, ce
que D63 avait déjà mesuré à trente-huit.

> **Corrigé par D194.** Vrai pour l'écran de connexion seulement : un
> personnage en marche fait rendre une centaine d'images au jeu.

Batterie 62 à 61 pour cent sur l'ensemble des essais, température 29,8 à
30,3 °C, état thermique nominal du début à la fin, y compris en 1440p à
24 Mb/s.

### Ce qu'il faut en conclure

**Sur cet appareil, le palier haut ne coûte rien de mesurable et rend une
image juste.** Les fenêtres de jeu font 2522 pixels de large ; en 1080p le
poste étire l'image d'un facteur 1,3, en 1440p il l'affiche presque au pixel
près. C'est le seul réglage de cette liste qui change quelque chose à l'oeil.

Réserve honnête : mesuré sur l'écran de connexion, pas en combat. Le pic laisse
de la marge, mais je ne peux pas affirmer des chiffres en jeu sans jouer.

## D134 - Un avis de reprise est un événement, pas un état

Signalé avec une capture : sous une ligne disant le Xiaomi Mi 9T Pro hors ligne,
le bandeau annonçait « La liaison avec Principal a lâché. Sa fenêtre se
rouvre. » Deux phrases qui se contredisent dans la même colonne.

Le message n'était pas faux quand il est apparu : la liaison avait bien lâché,
et la reprise de D113 avait bien commencé. Il n'avait simplement **pas de
fin**. Il ne s'effaçait qu'au retour d'une fenêtre, c'est-à-dire dans le seul
cas où tout se passe bien ; le téléphone parti pour de bon, la promesse
restait affichée indéfiniment.

C'est le défaut inverse de ceux corrigés en D121 et D129, et la leçon est la
même vue d'un autre côté : **un état se dit tant qu'il dure, un événement doit
cesser de se dire.** Les constats du bilan d'appareil se recalculent toutes
les deux secondes et disparaissent d'eux-mêmes ; l'avis de reprise, lui, était
posé une fois et jamais repris.

Il porte désormais l'appareil qu'il concerne et l'instant où il a été posé. Il
s'efface quand cet appareil n'est plus joignable, la reprise n'ayant alors
plus d'objet, ou au bout de quarante-cinq secondes, les trois tentatives
s'étalant sur vingt-deux secondes plus le temps d'ouvrir une fenêtre.

## D135 - Le verrou de MIUI, et la règle de la sonde qui change

Le Mi 9T Pro réassocié, les clics ne passent toujours pas. Trois mesures ont
fait le tour de la question.

### La permission est accordée, et MIUI refuse quand même

```
android.permission.INJECT_EVENTS: granted=true      <- côté Android
java.lang.SecurityException: Injecting to another
application requires INJECT_EVENTS permission        <- ce que ça donne
```

Les deux ensemble ne peuvent vouloir dire qu'une chose : **le refus ne vient
pas d'Android mais de la surcouche**, qui ajoute son propre contrôle par
dessus la permission. C'est « Débogage USB (paramètres de sécurité) », et sur
Xiaomi il réclame une carte SIM insérée, ce que la fiche de marque disait
déjà.

Le réglage a tenu une heure ce matin, puis le téléphone a redémarré et il
n'est jamais revenu. Éteindre les trois interrupteurs, redémarrer, tout
rallumer, la séquence que l'aide recommande : sans effet. Sans SIM, cet
appareil reste en lecture seule.

### La voie UHID existe, et ne convient pas ici

scrcpy sait créer un clavier et une souris virtuels au niveau du noyau, qui
ne passent pas par l'injection et donc pas par le verrou. Vérifié sur
l'appareil, sans erreur :

```
Device 9: scrcpy       <- clavier virtuel
Device 10: scrcpy      <- souris virtuelle
```

Le clavier convient, et l'application l'offre déjà sous le nom « clavier
physique simulé ». La souris, non, et la documentation de scrcpy dit
pourquoi : « In uhid and aoa modes, the computer mouse is captured ». Une
souris HID est relative par nature, donc le poste perd la sienne, et il faut
une touche pour la récupérer. Pour jongler entre plusieurs fenêtres, c'est
inutilisable. Constaté par l'utilisateur dans la seconde.

### La sonde d'entrée devient automatique

`InputInjectionCheck` disait depuis toujours que sa touche n'est envoyée que
sur demande, depuis la fiche d'aide. **Cette règle change ici, et c'est le
terrain qui l'impose.** Deux fois dans la même journée, des fenêtres ont
montré le jeu sans répondre à rien ; personne n'a de raison d'aller ouvrir
une fiche d'aide devant une fenêtre qui a l'air normale, et le réglage fautif
se décoche tout seul au redémarrage.

La sonde est donc posée **une fois par appareil, au moment où sa première
fenêtre s'ouvre**. Jamais pendant une partie, jamais à répétition : le
verdict est gardé tant que l'appareil est là, et un verdict incertain n'est
pas retenu, l'appareil ayant pu être occupé.

Le constat rejoint le bilan, juste derrière le cadenas et pour la même
raison : tant que le cadenas est là, on ne voit même pas le jeu, il n'y a
rien où cliquer. L'ordre est tenu par une épreuve.

## D136 - Une souris simulée, et seulement là où il n'y a plus rien d'autre

Suite de D135. Puisque le verrou de MIUI ne cède pas sans carte SIM, reste la
voie UHID, avec sa contrepartie. La demande était précise : « fais ça mais
informe bien de la touche pour revenir, et propose ça seulement dans ce cas
là, tu dois être sûr que le reste ne marche pas ».

Les trois conditions sont tenues séparément.

**Le réglage existe**, à côté du clavier simulé, et pose `--mouse=uhid`. Éteint
par défaut, et une épreuve le vérifie : ce remède capture le curseur du poste,
il ne doit jamais se choisir tout seul.

**La touche est écrite sous la case**, pas en infobulle, et en orange :
« le PC perd son propre curseur tant qu'une fenêtre de jeu a le focus… appuyez
sur ALT GAUCHE pour récupérer le curseur, ou sur l'une des touches Windows ».
Une infobulle se survole quand on hésite ; celle-ci doit se lire avant de
cocher, sans quoi on croit son poste bloqué.

**Il ne paraît que sur un appareil dont le refus a été constaté**, par la sonde
de D135 et non par supposition. Ailleurs, la case n'existe pas : proposer à
tout le monde un remède qui prend la souris du poste serait vendre pire que le
mal.

### Un plantage de démarrage attrapé au vol

En vérifiant cela, l'application est morte au lancement. La pile dit tout :

```
ERROR: Server connection failed                       <- scrcpy, côté téléphone
Lancement terminé : 0 fenêtre(s) ouverte(s), 1 problème(s)
[FTL] Le démarrage a échoué.
System.InvalidOperationException: Impossible de définir Visibility ou
d'appeler Show […] après la fermeture d'une fenêtre
   at DtHub.App.App.RevealConfigurator
```

C'est le défaut que j'avais signalé sans le comprendre : « quand toutes les
fenêtres mémorisées échouent, l'application se ferme sans un mot ». Elle ne se
ferme pas, **elle plante**. La règle « plus aucune fenêtre ni panneau : arrêt »
se déclenchait pendant le démarrage, fermait le configurateur, et la suite du
démarrage appelait `Show` sur une fenêtre déjà close.

La règle ne s'applique plus avant la fin du démarrage, ce que le drapeau
`_started` marquait déjà pour une autre raison. `RevealConfigurator` refuse en
plus de remontrer une fenêtre close, ceinture et bretelles.

## D137 - Le jeu survivait à sa fenêtre parce qu'on visait une adresse morte

L'utilisateur : « fermer aussi le jeu sur le téléphone ne marche pas, le jeu
tourne encore quand je ferme la fenêtre depuis le close ou le menu appareil ».

Le réglage existait, le code l'appliquait, et une épreuve le tenait déjà. J'ai
mesuré deux fois sur un vrai téléphone : fermer la fenêtre arrête bien le jeu,
`pidof` est vide en deux à trois secondes. Le rapport restait pourtant vrai.

### Ce que le journal disait

Deux arrêts forcés du même jour, et ils disent la même chose :

```
11:33:57  am force-stop … pour 192.168.1.23:41207 : adb.exe: device offline
11:38:40  am force-stop … pour 192.168.1.23:42557 : device '…:42557' not found
```

Deux adresses différentes, pour un seul téléphone. Le débogage sans fil change
de port à chaque reprise, et une session retient l'adresse qu'elle avait à son
ouverture. À la fermeture, l'ordre partait vers une adresse que le serveur ADB
ne connaissait plus. Le même téléphone était là, joignable, sous une troisième
adresse : au moment d'écrire ces lignes, `192.168.1.23:40787`.

Mes essais ne pouvaient pas le voir : ils tenaient quelques minutes, sans
changement de port entre l'ouverture et la fermeture.

### Le mensonge qui rendait le défaut invisible

`AndroidAppLauncher.ForceStopAsync` avalait toute faute ADB, avec ce
commentaire : « L'application n'était peut-être pas lancée : rien à signaler. »

Mesuré sur les deux téléphones, platform-tools 37.0.1 :

| Ce qu'on demande | Code |
| :-- | :-- |
| `am force-stop` sur un paquet qui ne tourne pas | 0 |
| `am force-stop` sur un paquet qui n'existe pas | 0 |
| `am force-stop` sur une adresse périmée | 1, `device not found` |

Le commentaire était donc faux de bout en bout. Une faute à cet endroit ne
signifie jamais « le jeu n'était pas lancé » ; elle signifie que l'ordre n'est
pas arrivé. Et une épreuve figeait la croyance, en simulant `DeviceOffline`
sous le nom `Un_arret_force_sur_une_application_qui_ne_tourne_pas_ne_leve_pas`.

**C'est le vrai enseignement.** Le défaut n'était pas difficile à voir : il
était rendu impossible à voir, par un silence que rien ne remettait en cause.
Le retour de la méthode dit maintenant si l'ordre est parti.

### Viser l'adresse du moment

`ScrcpySessionManager` reçoit un crochet `CurrentSerial`, qui traduit l'identité
stable d'un appareil en l'adresse qu'il porte maintenant. Même patron que
`OrderKey`, `RequestClose` et `PrepareWindow` : le noyau pose la question,
l'application y répond, et l'épreuve y répond à sa place.

`GameLauncher` tient la carte, alimentée à chaque balayage, donc au plus vieille
de deux secondes. Une lecture du registre aurait été plus sûre sur le papier et
pire en pratique : la fermeture de l'application se paie sur un budget compté,
où une lecture de fichier n'a pas sa place.

Deux adresses sont essayées, jamais plus : celle du moment, puis celle du
lancement. La seconde couvre le cas inverse, un balayage qui manque de peu un
changement de port et rend une adresse plus vieille que celle de la session.

### Dire quand le jeu reste ouvert

Reste le cas où le téléphone est vraiment parti. Rien ne peut plus arrêter le
jeu, et c'est justement là qu'il faut parler : la fenêtre a disparu, donc plus
rien à l'écran ne montre que le personnage est toujours en ligne. L'utilisateur
le découvrait au lancement suivant.

Un avis rejoint le bandeau de la reprise, quarante-cinq secondes, avec le nom du
compte et la seule action qui reste : arrêter le jeu depuis le téléphone. Il ne
dépend pas de la présence de l'appareil, contrairement à celui de la reprise
(voir D134) : un téléphone reparti ne rend pas cet avis faux, il le rend plus
vrai.

### Les deux fautes, prouvées par réintroduction

Les épreuves ont été vérifiées en remettant chaque défaut :

```
Le_jeu_s_arrete_a_l_adresse_du_moment_…
  Attendu : 192.168.1.23:40787|10|com.ankama.dofustouch
  Obtenu  : 192.168.1.23:41207|10|com.ankama.dofustouch

Un_arret_qui_n_atteint_pas_l_appareil_se_declare_manque : Échoué
```

L'adresse obtenue est celle du journal de l'utilisateur, au caractère près.

## D138 - La vignette qui faisait croire que le jeu tournait encore

L'utilisateur, après le correctif de la D137 : « ça ferme pas l'app », « le jeu
est toujours actif sur le tel », « si l'app tourne en fond ». Trois fois, en
maintenant sa version contre la mienne. Il avait raison, et j'ai mis longtemps à
voir en quoi, parce que nous ne regardions pas la même chose.

### Ce que la mesure disait, et pourquoi elle ne suffisait pas

Un enregistreur posé sur le téléphone, une lecture toutes les demi-secondes, sur
trois cycles complets. Le dernier :

```
15:18:09  scrcpy=1  p:(vide)     DT Hub ouvre la fenêtre
15:18:10  scrcpy=1  p:14055      le jeu démarre
15:18:16  scrcpy=0  p:(vide)     fenêtre fermée, processus mort
15:18:28  scrcpy=0  p:(vide)     toujours mort
```

Et la preuve qui ne se discute pas :

```
dumpsys meminfo com.ankama.dofustouch
  No process found for: com.ankama.dofustouch
```

Le jeu était bien fermé. Mais dans la liste des applications du téléphone :

```
Recent #0: Task{#63 … A=10260:com.ankama.dofustouch … sz=0}
```

**Une carte vide, en tête de liste, rien ne la distinguant d'une application
vivante.** Et elle ne trompe pas seulement : elle piège. Appuyer dessus relance
le jeu, avec le drapeau `FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY` que la trace a
bien montré. L'utilisateur voyait donc « le jeu », le touchait, le jeu
apparaissait, et concluait très raisonnablement que la fermeture n'avait jamais
marché.

### La cause

Même téléphone, même jeu, deux essais :

| Le jeu tournait sur | Après `am force-stop` |
| :-- | :-- |
| l'écran du téléphone | 0 vignette |
| un afficheur virtuel de scrcpy | 1 vignette orpheline |

C'est l'afficheur virtuel. Quand il disparaît, la tâche devient orpheline et
Android garde sa vignette.

### Un correctif écrit, puis retiré

Premier remède tenté : retirer la pile d'activités à la fermeture. Il marchait
dans mes essais, et pas chez l'utilisateur. La différence était ma méthode : je
tuais scrcpy brutalement, ce qui laissait la pile en place. **DT Hub, lui, ferme
scrcpy proprement**, l'afficheur est rendu, la pile disparaît de
`am stack list`, et `am stack remove` répond `0` sans rien faire.

Le code correspondant, un type de noyau et ses neuf épreuves, a été retiré plutôt
que laissé en place. Du code qui ne marche pas sur le seul chemin qui compte est
pire qu'absent : il rassure.

### Ce qui marche

`am start --activity-exclude-from-recents`, sur l'afficheur virtuel seulement.
On n'efface plus la vignette, **on l'empêche de naître** :

```
avant             : 2 cartes
pendant la partie : pid=32413  cartes=2   <- aucune créée
après fermeture   : cartes=2
```

Réservé à l'afficheur virtuel, et c'est délibéré : une fenêtre qui recopierait
l'écran du téléphone doit laisser le jeu là où l'utilisateur s'attend à le
retrouver.

### Ce que le drapeau ne dégrade pas

La question posée, et elle était la bonne : une tâche cachée des récents
devient-elle plus facile à tuer sous pression mémoire ? Ce serait grave sur le
Mi 9T Pro, où la mémoire est déjà le facteur limitant. Mesuré sur le même
afficheur, à quelques secondes d'intervalle :

```
sans drapeau  Proc # 0: vis+ 2 F/A/TOP  oom: curRaw=102 cur=102 set=102
avec drapeau  Proc # 0: vis+ 2 F/A/TOP  oom: curRaw=102 cur=102 set=102
```

Identique au chiffre près. Le lancement ne coûte rien de plus non plus, 181 ms
contre 267 ms, et sur deux fenêtres comparables de vingt-cinq secondes les
saccades sont de 71,2 % avec contre 79,1 % sans. Aucune pile ne s'accumule :
une seule pile vivante après une dizaine de cycles.

La mémoire relevée au passage n'est pas retenue comme preuve : les deux
processus n'avaient pas le même âge, et le jeu grossit en chargeant.

### Ce qu'il faut en retenir

Deux fois dans cette enquête, j'ai conclu trop vite à partir d'une mesure juste
mais hors sujet. « Le processus est mort » était vrai et ne répondait pas à la
question posée. « `am stack remove` ne peut rien » était faux, et venait d'un
essai où j'avais utilisé un identifiant périmé.

**Quand l'utilisateur maintient son constat contre une mesure, la mesure
regarde autre chose que lui.** C'est elle qu'il faut déplacer, pas lui.

## D139 - Ce que la quête débloque, montré en fin de quête

Demande de l'utilisateur : « sur les guides papycha en bas de page y a la suite
de la quête, des liens vers les quêtes suivantes, je veux que tu l'affiches en
fin de quêtes ».

### L'information était lue, puis jetée

`QuestPageParser.ParseChain` lisait déjà la colonne « Quêtes et jalons
suivants ». La vue-modèle n'en gardait qu'une, et seulement quand le site n'en
nommait qu'une. Le commentaire disait pourquoi :

```
// Et jamais quand la colonne nomme plusieurs quêtes : en désigner une
// mentirait.
```

**La règle est juste, et elle ne valait que pour un bouton.** Un bouton qui
annonce « la suite » doit se taire s'il y en a trois. Une liste, elle, montre
les trois sans rien trancher. Le même relevé sur les 782 guides qui justifiait
la prudence chiffre ce qu'elle coûtait : 79 colonnes nomment plusieurs quêtes,
213 ne nomment que le succès validé. Presque quatre cents fins de quête ne
disaient rien.

### Une trouvaille dans le relevé

Le site ne publie pas une liste plate. Il range ses suites sous des objectifs :

```
<h3>Quêtes et jalons suivants</h3>
  [Succès] Devenir une légende                    (hors groupe)
  <section class="pqt-progress__objective-group">
    Objectif : Dofus Cawotte obtenu
      Un nouveau Dofus ?
  <section class="pqt-progress__objective-group">
    Objectif : Suite du parcours
      La découverte d'un vaste monde !
```

L'analyseur aplatissait tout. Trois titres à la suite, sans savoir lequel mène
où : c'est justement l'objectif qui rend la colonne lisible dès qu'elle en porte
plusieurs. `QuestLink` gagne donc son `Objective`, et l'analyse repère les
groupes puis situe chaque lien dans l'un d'eux. Lire la colonne dans l'ordre
aurait suffi aujourd'hui, mais un lien peut précéder tout groupe, comme le
succès validé, et rien ne garantit que le site n'en intercale pas d'autres.

### Les choix, et ce qui les justifie

**À la dernière étape seulement.** C'est la lecture littérale de la demande, et
c'est le moment où la question se pose. Le reste du temps, ces lignes mangeraient
la place d'une fenêtre qui sert à lire un guide. Un guide sans étapes les montre
aussi : il est tout entier sa propre fin, et attendre une dernière étape qui
n'existe pas n'y montrerait jamais rien.

**Les trois natures, chacune marquée.** Quête, succès validé, jalon. Le site les
distingue, `QuestLinkKind` les garde, et trier à sa place déciderait pour
l'utilisateur ce qui l'intéresse. La nature n'est écrite que lorsqu'elle
surprend : une quête est le cas ordinaire et n'a pas besoin qu'on la nomme.

**L'ordre du site, tel quel.** Regrouper par nom d'objectif réordonnerait la
colonne, et cet ordre est précisément ce qu'elle publie.

**La quête ouverte ne se propose pas elle-même**, et un lien répété ne compte
qu'une fois : le site range parfois la même quête sous deux objectifs, et la
lire deux fois ferait croire à deux suites distinctes. Les adresses sont
comparées réduites, le site servant la même page avec ou sans barre oblique
finale et avec des ancres.

### Où vit la décision

Dans `QuestFollowUps`, noyau, parce que c'est la seule couche que les épreuves
atteignent : le projet d'épreuves vise net10.0 quand l'application vise
net10.0-windows. Même raison que `QuestNeighbourhood`, et même leçon : ce qui
reste dans une vue-modèle ne s'éprouve pas.

Huit épreuves, bâties sur le relevé réel de la page « Le Dragon d'Astrub ». Deux
défauts prouvés par réintroduction : oublier l'objectif, et oublier le
dédoublonnage.

### Deux défauts trouvés à la livraison

**Le bloc clignotait pendant tout le défilement.** La cause est une boucle, et
elle tenait au choix de le lier à la dernière étape : le bloc rogne la hauteur
de la vue, ce qui déplace la page, ce qui change l'étape que le pont détecte, ce
qui referme le bloc, ce qui rend la hauteur. L'étape était le mauvais signal,
parce qu'elle dépend de ce que l'affichage fait à la page.

L'affichage suit désormais une position, le bas de page, annoncée à part par le
pont. Deux seuils, volontairement écartés :

```
apparition   24 px du bas
retrait     600 px du bas
```

L'écart n'est pas du confort, c'est la correction elle-même : le bloc mesure au
plus deux cent vingt pixels, et le déplacement qu'il provoque ne peut donc pas
retraverser l'écart. Un guide trop court pour défiler est annoncé « en bas » dès
son ouverture, faute de quoi aucun événement ne viendrait jamais.

**Le lien d'un succès sortait du guide.** Il pointe vers la page d'arbre du
site, que la fenêtre présente déjà à sa façon : le clic ressemblait à une suite
et emmenait ailleurs. La ligne reste, l'utilisateur l'a confirmé, parce qu'elle
dit ce que la quête valide ; elle ne se clique plus, et son chevron disparaît
pour que la différence se voie. Seule une quête reste un lien.

**Ce que les deux ont en commun** : le choix initial était raisonnable sur le
papier et faux à l'écran. Ni l'un ni l'autre n'était visible sans ouvrir la
fenêtre, que je n'ai aucun moyen de voir.

## D140 - L'arbre des succès n'est pas une page, c'est un outil

L'utilisateur : « Arbre du succès je veux que ça ouvre le site papycha quand il
y a des liens vers ça mais ça propose d'ouvrir le navigateur ».

### Ce que l'application faisait vraiment

Rien de ce que la phrase laissait entendre. Le journal, deux fois :

```
17:00:46  Page liée ouverte : https://papycha.fr/succes/?pqt_success=...
17:01:38  Page liée ouverte : https://papycha.fr/succes/?pqt_success=...
```

`PapychaSite.Owns` rend vrai, `TryFollowUrl` rend faux puisque ce n'est ni une
quête ni un donjon ni un chemin, donc `Route` ouvre la fenêtre des pages liées.
Et cette page s'y affichait correctement : vérifié sur le HTML servi, le détail
du succès, la liste et l'arbre sont **tous les trois** dans `.entry-content`, que
le cadrage garde.

Aucune boîte de confirmation n'existe d'ailleurs dans l'application :
`IDialogService.OpenUrl` lance le navigateur sans rien demander.

**La « validation » était cette fenêtre elle-même.** Son bouton de pied
« Ouvrir dans le navigateur » était le seul chemin vers ce que l'utilisateur
voulait. Une étape de plus, pas une question.

### La règle, et son exception

Tout le site s'ouvre chez nous : nos fenêtres cadrent la page, retirent le décor
et gardent le lecteur dans son guide. L'arbre des succès fait exception, et il
faut dire pourquoi : **ce n'est pas une page qu'on lit, c'est un outil qu'on
manipule.** On le déplie, on le parcourt, on suit ses branches. Cela demande des
onglets et un historique, c'est-à-dire un navigateur.

`PapychaSite.IsSuccessTree` compare le chemin seul. Le site sert la même page
sous cinq formes, avec ou sans barre oblique finale, en capitales, avec ou sans
chaîne de requête, avec ou sans ancre : en rater une ouvrirait l'arbre dans une
de nos fenêtres une fois sur cinq, sans qu'on sache pourquoi. Une épreuve tient
les cinq, et le défaut est prouvé par réintroduction.

### Un journal qui mentait

Le premier jet réutilisait `LogSentOutside`, dont le message dit « Adresse hors
du site confiée au navigateur ». Relevé :

```
Adresse hors du site confiée au navigateur : https://papycha.fr/succes/?...
```

Cette page **est** sur le site. Un journal qui ment sur ce qu'il a fait vaut
moins qu'un journal muet : l'arbre a donc sa propre ligne.

---

## D141 - L'indexation ne mentait pas sur sa durée, elle mentait sur son avancement

L'utilisateur : « l'indexation prend du temps sur le guide c'est normal ? »

### Trois choses qu'on ne savait pas

**Aucun chronomètre n'existait.** Les « cinquante secondes » que citent D52 et
D53 datent d'une époque où l'indexation faisait huit requêtes. Elle en fait une
cinquantaine depuis l'ajout des pages de rubrique, des donjons et des chemins,
et personne ne l'avait remesurée. Première mesure, faite ce soir, cache effacé :

```
Catalogue indexé en 14.7 s.
```

Trois fois moins que ce que le projet croyait. **Toute optimisation se jugeait
jusqu'ici à l'impression**, sur un chiffre de mémoire trois fois trop grand.

**Une seule étape sur cinq rapportait son avancement**, et c'est la plus courte.
`progress?.Report` n'était appelé qu'à un endroit, dans la pagination des
quêtes. Le compteur atteignait donc « Indexation 782 / 782 » en quelques
secondes, puis restait figé là pendant tout le reste : rubriques, donjons,
chemins, rangement. Les donjons pèsent à eux seuls quatre mégaoctets.

**L'arbre affichait zéro alors que le catalogue était en mémoire.**
`InitializeAsync` n'appelait `ShowRoot()` qu'après le `await`. Pendant toute une
relecture, la fenêtre montrait « Quêtes 0 » en attendant le réseau pour afficher
ce qu'elle avait déjà sur le disque.

### Ce qui a été fait, et dans quel ordre

Le chronomètre d'abord, parce que sans lui le reste ne se juge pas. Puis les
cinq phases nommées, `QuestIndexingPhase`, avec leur libellé décidé dans le
noyau pour être éprouvable, comme `QuestStepLabel`. Puis l'arbre en cache montré
avant l'attente. Puis, seulement, le réseau.

Le décompte n'apparaît que là où il existe. Les quêtes se comptent, le site
annonçant son total ; les autres étapes sont des lectures d'un seul tenant, et un
« 0 / 0 » y serait pire que rien.

### Le seul endroit où le parallélisme rapporte

Aucun n'existait : pas un `Task.WhenAll` dans tout le domaine. Les ~26 lectures
de pages de rubrique sont de la latence presque pure, une douzaine de kilooctets
chacune, enchaînées bout à bout. Elles passent à **quatre de front**.

Le plafond est un choix de courtoisie et non une limite technique : le site est
tenu par une personne, et rien ne justifie de lui envoyer vingt-cinq requêtes
simultanées pour gagner une seconde de plus. L'ordre est conservé,
`Task.WhenAll` rendant ses résultats dans l'ordre des tâches et non des
réponses, et cet ordre est celui dans lequel le site range ses rubriques.

### Ce qui reste

Le filtre `modified_after` de l'API sur les donjons, déjà repéré et vérifié dans
D53. Il attaque les quatre cinquièmes du temps, mais demande de savoir fusionner
un catalogue partiel : c'est un chantier à part, qu'on ne mêle pas à ceux-ci.

## D142 - Deux défauts qui n'en font qu'un : un rafraîchissement qui ne se fait pas

L'utilisateur : « quand je supprime un tel ça me dit une première fois l'app est
pas installé alors que c'est faux [...] et aussi je dois recliquer sur supprimer
une seconde fois pour enlever l'appareil ».

J'avais vu le premier symptôme une heure plus tôt en capturant une fenêtre, et
je l'avais rangé en « transitoire » après avoir constaté que l'application et
ADB finissaient par s'accorder. C'était une conclusion paresseuse : il était
reproductible, et l'utilisateur avait le geste.

### La cause, et elle est unique

`InstanceListViewModel.RefreshAsync` commence par ceci :

```csharp
if (IsBusy || IsReordering)
{
    return;
}
```

Un balayage part toutes les deux secondes. Quand l'utilisateur confirme la
rupture d'association, il y en a presque toujours un en vol : **le
rafraîchissement final ne s'exécute pas, et l'appelant croit pourtant l'avoir
fait.** L'appareil reste donc à l'écran, d'où le second clic.

Le balayage en vol, lui, se termine avec la liste d'appareils lue **avant** la
rupture, mais les instances déjà effacées par `ForgetDeviceAsync`.
`SyncInactiveDevices` voit alors un appareil sans aucun compte et pose
`HasNoGame`, que la fiche traduit par « Jeu non installé ».

**Une absence d'information montrée comme un constat**, pour la troisième fois
de la journée après D137 et D141. Le garde-fou existait pourtant,
`HasNoGame => _hasNoGame && IsConnected` : il protège de l'appareil parti, pas
de l'appareil qu'on vient soi-même d'effacer.

### Le remède

On sait ce qu'on vient de faire : l'appareil quitte les trois collections de la
vue sur-le-champ, sans rien attendre d'un balayage qui peut ne pas venir. Le
rafraîchissement suivant reste, il n'est simplement plus la seule chose sur
laquelle on compte.

### Ce que le journal ne disait pas

Rompre une association efface des comptes, des réglages et des géométries, sans
retour possible, et **ne laissait aucune trace**. C'est pourquoi ce diagnostic a
dû se faire par lecture de code : le journal de l'utilisateur n'avait rien à
dire de son propre geste. Une ligne le consigne maintenant.

---

## D143 - Trois secondes d'écran vide pour lire un booléen

L'utilisateur : « l'app est un peu longue a se lancer regarde si c'est normal si
on peut pas opti le lancement ».

### Où passait le temps

Quatre démarrages relevés dans le journal, tous semblables :

```
départ            0 ms
langue           95 ms
réouverture     830 ms
fenêtre visible 3 950 ms     <- trois secondes de trou
liaison prête   9 500 ms
```

Le trou est dans `LaunchEnabledAsync`, qui lançait **une redécouverte complète**
avant de regarder s'il y avait seulement quelque chose à ouvrir. La découverte
coûte deux commandes par profil de chaque téléphone. Trois secondes d'écran
vide, pour conclure « aucune instance n'est cochée ».

### Pourquoi les réglages suffisent, et suffisent toujours

Cette réponse était dans le fichier de réglages depuis le début. La seule
objection sérieuse serait qu'une découverte puisse cocher quelque chose, et elle
tombe : `StoredInstance.IsEnabled` vaut faux par défaut, **un compte qu'on vient
de découvrir n'est jamais coché**. La découverte ne peut donc pas changer la
réponse, et la lire d'abord n'est pas un pari.

Mesuré après correctif, même machine :

```
fenêtre visible  840 ms   (contre 3 950)
```

**Quatre fois et demie plus tôt.** Le « liaison prête » est passé de 9,5 s à
4,0 s dans le même relevé, mais il n'y avait plus qu'un téléphone au lieu de
deux : ce chiffre-là n'est pas comparable et n'est pas revendiqué. Le premier
l'est, le chemin ne dépendant plus d'aucun appareil.

### Ce qui reste, et qui n'est pas rien

Le démarrage garde une seconde optimisation déjà en place, `ShowBeforeLaunch`,
qui montre le panneau avant le lancement quand il était affiché à la sortie.
Elle ne servait pas ici, l'utilisateur quittant panneau masqué. Son raisonnement
s'étend pourtant au cas présent : si rien n'est coché, aucune fenêtre ne peut
s'ouvrir, donc le panneau paraîtra de toute façon. Le correctif ci-dessus rend
la question sans objet, mais la règle mériterait d'être élargie le jour où le
lancement redeviendra long pour une autre raison.

## D144 - La note de version n'a pas de version française

**Date** : 2026-09-12

La règle posée aujourd'hui dit que ce qui ne peut pas exister dans les deux
langues s'écrit en anglais. Le journal des modifications a été oublié dans
l'application de cette règle, et c'est le pire endroit où l'oublier.

**La note ne vit pas dans le dépôt seulement.** La chaîne de livraison extrait
la section de la version livrée et en fait le corps de la publication GitHub.
L'application, elle, lit cette publication pour sa fenêtre de mise à jour :
`ReleaseNotes.Readable` en tire le texte affiché, et `UpdatePaths` le met en
cache sous `notes-<version>.txt`. Une note en français est donc montrée telle
quelle à un utilisateur anglais ou espagnol, dans une interface par ailleurs
traduite. Les trois langues de l'interface existent ; la note, elle, n'a qu'une
version, et c'est exactement le cas que la règle vise.

**Ce qui a été fait.** La section 0.3.0 est traduite, ses quarante-deux entrées
comprises, et la publication v0.3.0 est corrigée à partir d'elle. L'en-tête du
fichier passe en anglais et annonce la règle, pour que la question ne se
repose pas à la 0.4.0.

**Ce qui reste en français, et pourquoi.** Les sections 0.2.0 et 0.1.0. Elles
sont antérieures à la règle, elles ne sont jamais devenues une publication
GitHub, aucune étiquette ne les désigne. Les réécrire serait retoucher un
historique pour l'apparence, ce que le projet a déjà refusé de faire pour ses
deux cent quatre-vingt-onze commits français.

**Le défaut de méthode, encore le même.** La règle a été appliquée aux commits,
puis au code, puis à la description du dépôt, et pas au seul texte de tous ceux
là qui s'affiche dans l'application des utilisateurs. Une règle vérifiée aux
endroits où on l'a écrite, et pas là où elle se voit.

## D145 - Deux avertissements, pas un, et c'est pourquoi il n'y a pas de capture

**Date** : 2026-09-13

La page de téléchargement annonçait un avertissement Windows sans que personne
ne l'ait jamais vu. La mesure a démenti la forme, pas le fond.

**Ce qui a été relevé.** Sur un premier téléchargement depuis le navigateur,
l'utilisateur voit « Windows a protégé votre ordinateur », la boîte SmartScreen,
qui se franchit par « Informations complémentaires » puis « Exécuter quand
même ». En rejouant l'essai sur la même machine, avec la marque du web posée à
la main et le même fichier, c'est une autre boîte qui paraît : « Fichier ouvert,
avertissement de sécurité », « L'éditeur n'a pas pu être vérifié », « Éditeur
inconnu », qui se franchit par « Exécuter ». SmartScreen retient sa décision par
empreinte : une fois passé, il ne redemande plus, et c'est le service des pièces
jointes qui prend le relais.

**Conséquence pour la page.** Une capture d'écran aurait été fausse pour une
partie des lecteurs, et une capture fausse est pire que pas de capture : le
lecteur qui voit autre chose que ce qu'on lui a montré se demande ce qu'il a
téléchargé. L'encart nomme donc les deux fenêtres par leur titre et donne les
clics de chacune.

**Ce qui est dit, et ce qui n'est pas dit.** Que ni l'une ni l'autre ne signale
un virus, ce qui est vrai et que le lecteur ne sait pas. Pas de lien vers le
rapport VirusTotal, malgré sa force de conviction : son adresse porte
l'empreinte d'une version, et la règle de la page interdit déjà toute empreinte
codée en dur, qui mentirait à la livraison suivante.

**Le défaut attrapé, une fois de plus le même.** Trois documents affirmaient un
comportement déduit. Il se trouve qu'ils avaient raison sur le fond, mais rien
ne le garantissait, et ils avaient tort sur le détail.

## D146 - Un nom affiché qui était une copie, et personne pour la tenir à jour

**Date** : 2026-09-13

Renommer un compte s'écrivait bien dans les réglages, se voyait dans la liste,
et nulle part ailleurs. La fenêtre déjà ouverte gardait l'ancien nom jusqu'à sa
réouverture.

**Ce qui a trompé le relevé.** Deux comptes renommés, un seul faux. On pouvait
croire à un cas particulier, à une course, à un compte abîmé. Ce n'était rien de
tout cela : celui qui paraissait juste avait été renommé **avant** l'ouverture
de sa fenêtre. Renommer avec la fenêtre ouverte ne remonte jamais, et renommer
fenêtre fermée marche toujours. Deux situations, pas un hasard.

**La cause.** `GameTabViewModel.Title` était posé dans le constructeur, à partir
de `session.DisplayName`, lui-même une photographie de `LaunchTarget.DisplayName`
qui est `init`. Aucun code ne réécrivait ce titre ensuite. L'évènement
`SettingsService.Changed` existait pourtant, et `GameLauncher` y était déjà
abonné : pour un seul champ, `StopAppOnClose`.

**Le défaut était plus large que le symptôme rapporté.** En fenêtre libre, le
titre vient de `--window-title` passé à scrcpy au lancement. Pire,
`RefreshWindowTitlesAsync`, qui réécrit ces titres après une modification de
raccourci, lisait lui aussi `Target.DisplayName` : il **reposait l'ancien nom**.
Un compte renommé puis un raccourci modifié, et le nom revenait en arrière. Ce
défaut-là n'a jamais été rapporté par personne.

**La règle de nom est passée en un seul endroit.** `DofusInstance.NameOf` la
porte, `DisplayName` l'appelle, et le recalcul d'une fenêtre ouverte aussi. Deux
copies de cette règle et un compte porterait un nom dans la liste et un autre
sur sa fenêtre, ce qui est exactement le défaut qu'on corrige.

**Pourquoi `InstanceRenames` compare avant de rendre.** L'évènement des réglages
se lève à chaque écriture, dont la géométrie d'une fenêtre qu'on déplace, c'est
à dire plusieurs fois par minute. Sans comparaison, un glissement de souris
ferait réécrire tous les titres de toutes les fenêtres ouvertes. Le cas ordinaire
de cette fonction est de ne rien rendre.

**Le piège éprouvé.** Effacer le nom ne doit pas laisser un onglet sans titre :
il rend le nom du profil Android. Trois épreuves le tiennent, sur `null`, sur la
chaîne vide et sur les espaces.

**La famille de défaut, encore elle.** Une photographie présentée comme un état
vivant. Le titre disait le nom du compte ; il disait le nom que le compte portait
au lancement. Personne ne l'avait remarqué parce que les deux coïncident presque
toujours.

## D147 - Une aide qui parlait d'un seul téléphone au nom de toute une marque

**Date** : 2026-09-13

La fiche Xiaomi affirmait trois choses. Une seule tenait.

**La carte SIM : vraie, mais pas partout.** Le relevé existe, il est dans D135,
et il est net : sur le Mi 9T Pro sous **Android 11**, `gsm.sim.state =
ABSENT,ABSENT`, le réglage de sécurité ne s'activait pas, et il ne survivait pas
à un redémarrage. Mais c'est le seul appareil où il a été pris. Sur le 13T Pro
en **HyperOS 3, Android 16**, rien de tel n'a jamais été constaté. La fiche
présentait une mesure faite sur un téléphone de 2019 comme le comportement de
la marque.

**Le compte Xiaomi : démenti par notre propre mesure.** D135 note que le compte
« est bien connecté » sur l'appareil qui refusait quand même. Il ne bloquait
donc rien, et l'aide le donnait pourtant comme une condition. La phrase est
retirée.

**L'écriture manuscrite au stylet : jamais mesurée nulle part.** Elle
n'apparaît dans aucune décision. Relevée aujourd'hui sur le 13T Pro,
`stylus_handwriting_enabled = 0` : déjà éteinte, sur le téléphone qui marche.
Elle n'a jamais empêché quoi que ce soit ici. Le réglage n'existant qu'à partir
d'Android 14, le conseil ne voulait rien dire sur l'appareil où le défaut avait
été observé, qui est en Android 11. Il est gardé, mais borné à Android 14 et
plus, et il est désormais présenté pour ce qu'il est : un dernier recours.

**Le reste des fiches a été relu, et tient.** « Android 11 au minimum » pour le
sans-fil et l'écran virtuel, « Version HyperOS, ou Version MIUI sur les modèles
plus anciens », « selon la version installée » chez OnePlus et vivo, « sur les
versions sans services Google » chez Honor, « selon la version de Funtouch ou
d'OriginOS » : toutes bornent déjà leur portée. Une seule ne le faisait pas, la
note de batterie qui nommait HyperOS seul là où MIUI se comporte pareil ; elle
nomme les deux.

**Le défaut de méthode.** Deux téléphones, dont un seul présente le symptôme, et
la mesure faite sur celui-là devient la règle de la marque entière. C'est
l'inverse du travers habituel du projet : ici ce n'est pas une absence
d'information présentée comme un constat, c'est un constat unique présenté
comme une généralité. Le remède est le même : dire où la mesure a été prise.

---

## D148 - L'adresse annoncée par ADB n'est pas une preuve

**Date** : 2026-09-13

Associer un téléphone neuf était devenu impossible, et le message d'échec
envoyait faire exactement ce qui l'aggravait.

**Le symptôme.** La fenêtre visait `192.168.1.16:43415` alors que le téléphone
à associer était en `192.168.1.23`. Le `.16` est l'adresse de l'autre
téléphone, déjà connecté. L'appairage échouait, l'application annonçait un code
peut-être expiré, l'utilisateur relançait l'écran du code sur le téléphone, ce
qui tire un port neuf, et la fenêtre gardait l'ancien. Chaque tentative rendait
la suivante plus fausse.

**Deux défauts empilés.** Le premier est à nous : `AddDeviceViewModel`
dédoublonnait les candidats sur le seul nom d'annonce mDNS et ne reprenait
jamais l'adresse ni le port, tous deux gelés sur la première annonce vue. Le
nom, lui, ne bouge jamais. Le second est dans ADB.

**La mesure, et c'est elle qui compte.** `adb mdns services` donne **une seule
adresse à toutes les instances qu'il liste**. Trois relevés successifs, sur un
Mi 9T Pro en `.23` et un 13T Pro en `.16` :

    1   les deux annonces sur .23    celle du 13T Pro est fausse
    2   les deux annonces sur .16    celle du 9T Pro est fausse
    3   le 9T Pro seul, sur .23      juste

Un seul téléphone annoncé, la liste est juste. Deux, l'un des deux porte
l'adresse de l'autre, et lequel change au fil du temps. Le même listing sait
aussi se rendre vide alors que deux transports mDNS vivants existent. Le défaut
est donc réservé au public de DT Hub, qui branche plusieurs téléphones.

**Le texte d'erreur ne sépare rien.** `adb pair` rend
`error: protocol fault (couldn't read status message)` aussi bien sur une
adresse injoignable que sur un code refusé, mesuré des deux côtés sur une
session vivante, ADB 37.0.0. On ne peut donc pas classer l'échec après coup :
seule une sonde le peut.

**Ce qui a été écarté.** Écrire une pile mDNS dans `Infrastructure` pour lire
l'adresse source du paquet de réponse. Inutile : les deux transports
`_adb-tls-connect._tcp` fonctionnent en même temps et atteignent chacun le bon
téléphone, chacun rapportant sa propre adresse, pendant que le listing se
trompe ou se vide. **La résolution mDNS d'ADB est juste, seul son listing
textuel ment.** Écartée aussi, l'idée de classer l'échec sur le texte rendu par
ADB, puisqu'il est identique dans les deux cas.

**Le choix retenu.** Sonder l'adresse avant de s'en servir, aux trois endroits
où elle était crue sur parole. À l'appairage, l'adresse annoncée est sondée,
puis les adresses vivantes de `adb devices` avec le même port, et à défaut
l'utilisateur saisit celle qu'affiche l'écran du code, le code n'ayant alors
pas été dépensé. À la découverte du port de connexion, le port annoncé est
repris sur l'adresse qui a répondu, au lieu de comparer des hôtes. À la
reconnexion automatique, une adresse muette n'est plus imputée au téléphone.

**Ce que ça coûte.** Une connexion TCP ouverte et refermée avant chaque
appairage, deux secondes d'échéance au pire, et une interface de plus dans
`Core` pour que la logique de choix reste pure et rejouable sans matériel.

**Le défaut de méthode.** Le code affirmait en toutes lettres qu'une annonce
fraîche ne peut pas porter une adresse périmée, puisque l'appareil dit lui-même
sur quel port il écoute. C'était un raisonnement, pas une mesure, et il servait
à conclure qu'un téléphone avait perdu sa clé et à renvoyer l'utilisateur
retaper un code. Le commentaire est corrigé en même temps que le comportement :
le laisser aurait suffi à faire refaire le même raisonnement au prochain
lecteur.

## D149 - La distance par compte, et l'asymétrie qu'elle rendait visible

**Date** : 2026-09-13

Le palier de qualité se règle par compte depuis la 0.3.0 ; la distance dans le
jeu ne se réglait que pour tout le monde. La demande était d'aligner les deux, et
le chemin existait en entier : il n'y avait qu'à le suivre.

**Le motif n'est pourtant pas le même, et c'est ce qui compte.** Le palier
économise : ce qu'on retire aux mules est du processeur, de la bande passante,
de la chaleur et de la batterie en moins. La distance ne fait économiser rien du
tout. Elle décide de ce qu'on voit : du terrain sur le compte qu'on joue, et peu
importe sur celles dont on ne regarde que la barre de vie.

**La question qui a été posée, et sa réponse.** Le réglage commun referme et
rouvre toutes les fenêtres dès qu'on le change, parce qu'un réglage qui ne
montre rien passe pour mort. Le palier par compte, lui, attend la prochaine
ouverture. Les deux frères ne se comportaient donc pas pareil, et la distance
par compte devait choisir son camp.

Elle attend, et le dit. Rouvrir passe par `RestartAsync`, qui arrête franchement
le jeu sur le téléphone : le personnage est déconnecté. C'est sans conséquence
sur une mule et brutal sur le compte qu'on joue, c'est à dire précisément celui
dont on règle la distance. Un point orange sur la ligne annonce que la fenêtre
ouverte tourne encore avec l'ancienne distance, ce qui répond à la plainte du
réglage mort sans faire payer personne.

**Le lanceur retient la distance de chaque fenêtre**, `_zoomsInUse`, parce
qu'elle est figée à l'ouverture : scrcpy la reçoit en argument de démarrage. Sans
ce relevé, comparer le choix à ce qui tourne était impossible, et la mention
n'aurait pas su quand paraître.

**Ce qui n'a pas été fait.** Le réglage commun n'a pas été touché. Il marche,
il a été voulu ainsi, et l'asymétrie qu'il crée est désormais assumée et visible
à l'écran, ce qui était le vrai défaut.

## D150 - Une liste vide n'est pas une réponse

**Date** : 2026-09-13

« La liste des appareils, les deux changent au lancement de l'app avec le
message jeu installé lorsque je lance une app, c'est pas normal. Pas seulement
dans ce cas là, ça le fait très souvent. »

**La cause, à la ligne près.** `InstanceListViewModel.RefreshAsync` appelait
`ShowList(discovery, _instances ?? [])`, et `SyncInactiveDevices` en déduisait
`HasNoGame = !withGame.Contains(id)`. Une liste vide estampillait donc tous les
téléphones « sans jeu ». Or dix gestes ordinaires posent `_instances = null` :
lancer, redémarrer, arrêter, cocher, réordonner, ajouter un compte, oublier un
appareil, changer la qualité, la distance, les onglets. Au tic suivant, les deux
téléphones viraient à l'orange pour les 2,9 secondes que dure la recherche des
comptes, puis revenaient. D'où « très souvent », qui était une description
exacte.

**Ce qui avait déjà été tenté deux fois.** D142 avait corrigé ce mensonge pour
un seul geste, l'oubli d'un appareil. Le commit `268ebd6` a ensuite généralisé
la maladie à tous les gestes en montrant les téléphones avant de chercher leurs
comptes, et `126af44` a essayé de la soigner en baissant le bouclier
`IsLookingForGames` pour tout appareil déjà balayé. Ce bouclier était la seule
garde sur une affirmation de fait, et il a été baissé pour une raison purement
cosmétique : arrêter un clignotement toutes les trente-cinq secondes. La
troisième tentative est la bonne parce qu'elle s'attaque enfin à la cause et non
au symptôme.

**Le correctif tient en une règle : un passage qui ne sait pas n'écrit aucun
verdict.** `GamePresence` a trois valeurs, `Unknown`, `Present`, `Absent`, et
`GamePresenceReading.After` reçoit une liste **nulle** quand la recherche n'a pas
répondu. Une liste vide reste une réponse ; `null` n'en est pas une.

**Pourquoi trois valeurs plutôt qu'un bouclier mieux réglé.** Deux booléens
écrits depuis deux endroits, dont l'affichage n'était que le `&&`, c'est
exactement l'arrangement qui a produit ce défaut : celui qui règle le second
peut désarmer le premier sans le voir. Avec trois valeurs, « je ne sais pas
encore » cesse d'être orthographiable en « il n'y a pas de jeu ».

**Trois conséquences que la règle apporte gratuitement.**

Le jeu `_searched` disparaît. Il existait pour empêcher un téléphone réellement
sans jeu de réannoncer une recherche à chaque balayage périodique ; un verdict
`Absent` tient tout seul d'un balayage à l'autre. Il n'était d'ailleurs jamais
élagué, ni au retrait d'un appareil ni à son oubli.

Le drapeau ne reste plus coincé. Il n'était effacé que sur le chemin nominal :
une exception laissait les téléphones sur « Recherche des comptes » jusqu'au
balayage suivant. Il n'y a plus de drapeau à effacer.

Un appareil hors ligne n'est plus jugé. La recherche ne questionne que les
appareils connectés, donc rien ne peut être lu de son silence. C'est le même
travers que le principal, dans un second déguisement.

**Ce qui n'a pas été fait, et pourquoi.** Les dix `_instances = null` ne sont
pas touchés. Les remplacer par un drapeau en gardant la liste périmée aurait
réécrit, pendant 2,9 secondes, la qualité, la distance ou le nom que
l'utilisateur venait de changer : `InstanceRowViewModel.Update` les repose
depuis l'instance. Le défaut meurt chez le consommateur, pas sur dix sites
d'appel, et c'est la plus grosse réduction de risque du correctif.

Les lignes ne sont d'ailleurs plus reconstruites du tout sur un passage non
autoritaire. Les laisser telles que le dernier passage autoritaire les a bâties
est à la fois correct et sans clignotement.

## D151 - Un refus de son gelait le verdict de toute la session

**Date** : 2026-09-13

« Quand je ferme l'app du 9T Pro, ça me met "la liaison avec Principal a lâché,
sa fenêtre se rouvre" et ça réouvre. Je ferme l'app, je veux pas qu'elle se
rouvre. »

**La cause, et la comparaison qui la prouve.** Le journal du 13/09 tient les
deux cas à huit secondes d'écart, dans le même lancement de l'application. À
18:53:05, le Mi 9T Pro : session terminée `Stopped`, aucun message, et pourtant
« Fenêtre perdue, réouverture de Principal dans 2 s ». À 18:53:07, le 13T Pro :
session terminée `Stopped`, aucun message, et rien. Une seule chose sépare les
deux relevés, et elle est à l'ouverture :

```
[server] ERROR: Failed to start audio capture
[server] ERROR: On Android 11, audio capture must be started in the foreground, ...
```

`IsFatal` tenait pour une fin toute ligne portant `ERROR:`. `Classify` ne
reconnaissait pas celle-ci et rendait `Unknown`, que `Describe` ne traduit pas :
`FailureMessage` restait nul, la session passait donc bien en `Stopped`, mais
`FailureKind` était figé sur `Unknown` dès la première seconde. Onze secondes ou
six heures plus tard, `session.End` le rendait tel quel, et
`SessionRecovery.Recoverable(Unknown)` vaut vrai. Une fermeture volontaire était
lue comme une liaison tombée, trois fois de suite avant l'abandon.

Le 13T Pro tourne sous Android 16 et n'écrit pas ces lignes : son verdict
restait `None` et sa fenêtre restait fermée. Le défaut ne visait donc pas un
téléphone, mais un Android.

**Le correctif.** Une ligne qui parle de son n'est plus une fin. scrcpy
n'abandonne sur le son que si on lui passe `--require-audio`, et
`ScrcpyCommandBuilder` ne le passe jamais : un test le garde, sans quoi le
raisonnement cesserait d'être vrai sans que rien ne le dise. Une coupure de
liaison, elle, s'annonce sur sa propre ligne, qui ne parle pas de son et termine
toujours la session.

**Pourquoi pas le code de sortie.** L'intention écrite dans `SessionRecovery`
est « ne rouvrir que sur un refus déclaré, jamais sur une sortie propre », ce
qui invite à faire du code de sortie l'arbitre. Il n'est pas journalisé, et les
deux relevés du 13/09 ne permettent pas de le départager : `Stopped` s'atteint
aussi bien par `exitCode == 0` que par un message non reconnu. Corriger là
aurait reposé sur une valeur supposée. Le correctif retenu se vérifie, lui, par
la comparaison entre les deux téléphones.

**Ce qui n'a pas été fait.** `FailureKind` retient toujours la première erreur
vue, et non la cause de la mort. Une autre erreur anodine à l'ouverture
empoisonnerait le verdict de la même façon. Le remède de fond serait d'oublier
ce qui a été vu avant que la session ne passe `Running`, puisqu'une session qui
tourne a prouvé que son ouverture avait abouti. Il n'est pas appliqué ici : il
change le sort de pannes qu'aucun relevé n'a produites, et le défaut décrit se
ferme sans lui.

## D152 - Le raccourci du bureau ouvrait une console, et avant cela mentait

**Date** : 2026-09-13

« Pourquoi l'icône du bureau lance un terminal ? Pas possible de juste lancer
l'app build ? »

**Deux défauts, et ils ne peuvent pas se corriger l'un par l'autre.** Le
raccourci a visé le binaire, puis `lancer.cmd`, et chacune des deux cibles avait
son vice.

Viser `build\publish\DtHub.exe` ne garantit rien : le fichier date de la
dernière publication, pas de la dernière modification. Relevé le 13/09, le
raccourci pointait en fait sur `C:\Dev\essai-liste\DtHub.exe`, une copie
construite à la main pour un essai de mise à jour, annoncée 0.3.1 alors que le
dépôt est en 0.3.0. L'utilisateur jouait depuis des heures sur un binaire qui
n'était plus le code, et rien à l'écran ne le disait. C'est ce que D-antérieures
appelaient déjà le piège de la version périmée ; il s'est reproduit tel quel.

Viser `lancer.cmd` referme ce piège et coûte une console. Windows doit en ouvrir
une pour interpréter un `.cmd` : le `WindowStyle = 7` du raccourci décide
seulement de la façon dont cette fenêtre s'affiche, réduite, pas de son
existence. Elle vit le temps de la republication, une seconde quand rien n'a
changé, dix après une modification, et elle prend le focus au passage.

**Le correctif.** `build/lanceur/`, un projet `WinExe` en net10.0-windows.
Sous-système PE 2, vérifié sur le fichier produit : Windows ne lui alloue pas de
console, jamais. Il republie sans fenêtre, journalise dans `build/publication.log`
puis ouvre l'application. La garantie de fraîcheur est conservée et le terminal
disparaît, ce que ni l'une ni l'autre des deux cibles précédentes ne savait
faire.

**Pourquoi pas un enrobage VBScript**, qui aurait tenu en quatre lignes :
VBScript est déprécié sur Windows 11 et sera retiré, et AGENTS.md note déjà
qu'un script PowerShell s'est fait bloquer ici par l'antivirus. Un lanceur `.vbs`
attire exactement le même soupçon.

**Ce qu'il ne fait pas, volontairement.** Aucune étape n'est bloquante, comme
dans `lancer.cmd` : SDK absent, publication en échec, binaire verrouillé par une
instance déjà ouverte, il ouvre quand même ce qui existe. Le seul cas sans issue,
aucun binaire du tout, délègue à `lancer.cmd`, qui porte le message et l'attente
dans la console que Windows lui donne. C'est le seul moment où une console
paraît, et c'est précisément celui où on veut la lire.

**Publication à la main, et pas dans `build/`.** MSBuild exclut le dossier de
sortie des sources ; publier dans `build/` exclut `build/lanceur/Program.cs` et
la compilation échoue sur CS5001, sans dire pourquoi. On publie à l'emplacement
par défaut et on copie le fichier unique. Le projet est dans la solution, pour la
raison de D49 : hors d'elle, il pourrirait sans témoin.

**Ce qui n'a pas été fait.** `lancer.cmd` reste, et reste fonctionnel : il sert
encore depuis un terminal, et il porte le message du cas sans binaire. Le
raccourci a gardé son nom, « DT Hub (essai) », qui ne décrit plus ce qu'il fait.
Renommer une icône du bureau appartient à son propriétaire.

## D153 - Le diagnostic de fluidité promettait ce qu'il ne faisait pas

**Date** : 2026-09-13

« On devait pas enlever ça ? » Non : rien dans ce fichier, le changelog,
`IMPLEMENTATION_STATUS.md` ou l'historique git ne l'avait décidé. Le seul commit
qui touchait ce réglage était `ed45cc6`, celui qui l'a créé, et D117 défendait le
choix. La vérification a pourtant donné raison à la question, pour une autre
raison que celle attendue.

**La moitié de ce qu'il annonçait était fausse.** Son texte d'aide finissait par
« Le journal note aussi les encodeurs que le téléphone propose ».
`GameLauncher.ProbeEncoders` ne regarde pas le réglage : il interroge chaque
appareil une fois par lancement et journalise le résultat quoi qu'il arrive.
Mesuré le 13/09 sur la machine de l'utilisateur, `"fluidityDiagnostics": false`
dans `settings.json` :

| Relevé | Nombre |
|---|---|
| Lignes « déclare N encodeurs vidéo » | 28 |
| Lignes de cadence scrcpy | 0 |

La case décochée, la partie cadence se taisait correctement et la partie
encodeurs écrivait quand même. Le réglage s'attribuait un effet qui se produit
sans lui.

**Trois issues étaient possibles** : corriger la phrase, soumettre la ligne de
journal des encodeurs à la case, ou retirer le réglage. La troisième a été
retenue.

**Ce que D117 défendait tient toujours, et ne suffisait plus.** Zéro image par
seconde n'est pas un défaut, une jauge permanente aurait alarmé pour rien, et
c'est pourquoi la cadence partait au journal. Le raisonnement est intact. Mais
il justifiait la *forme* du réglage, pas son existence : un diagnostic qui écrit
une ligne par seconde et par fenêtre, dont le nombre se lit à tort comme une
panne, et dont la seconde promesse était fausse, coûte plus qu'il ne rend. C'est
le même écartement de poids mort que D116 sur le réglage fin par compte.

**Ce qui a été retiré**, en une fois : les trois clés dans les trois `.resx`, la
case et son aide dans `ConfiguratorWindow.xaml`, la propriété et son gestionnaire
dans `ConfiguratorViewModel`, `SetFluidityDiagnosticsAsync` et le mappage dans
`SettingsService`, le champ persisté de `AppSettingsDocument`,
`ScrcpyOptions.PrintFps` et le `--print-fps` du constructeur de commande.

**Les réglages déjà enregistrés ne cassent pas.** `JsonDocumentStore` ne fixe pas
`UnmappedMemberHandling`, donc la valeur par défaut, `Skip`, s'applique : le
`"fluidityDiagnostics": false` resté dans les fichiers existants est ignoré à la
lecture et disparaît à la prochaine écriture. Vérifié avant le retrait, parce que
le commentaire de ce fichier garde la trace d'un cas où retirer un palier de
qualité avait effacé les instances, les raccourcis et la géométrie des fenêtres
de tous ceux qui l'avaient choisi.

**Un test garde la porte.** `La_cadence_n_est_plus_jamais_demandee` vérifie
qu'aucun `print-fps` ne repart dans la commande. Sans lui, le drapeau
reviendrait le jour où quelqu'un relirait D117 sans lire ceci.

**Ce qui n'a pas été fait.** `ProbeEncoders` reste inconditionnel et continue de
journaliser ses 28 lignes. Ce n'est pas un diagnostic de confort : la liste sert
à imposer un encodeur matériel au lancement suivant quand l'appareil met du
logiciel devant, ce que D117 établit. La soumettre à une case l'aurait cassée.

## D154 - Le son partait dans un périphérique dont le volume est à zéro

**Date** : 2026-09-13

« Son du tél envoyé sur le PC, j'ai l'impression que ça fonctionne pas. »

**Le PC a été mis hors de cause en premier**, parce que deux téléphones muets à
la fois le désignent. Sortie par défaut « Haut-parleurs », Realtek ALC897, seul
point de sortie actif, non muet, à 74 %. Volume média des deux téléphones non
nul, aucun mode Ne pas déranger. L'affectation de périphérique par application
trouvée dans la base de registre pour le scrcpy de DT Hub pointe sur ce même
Realtek : sans effet.

**Une première lecture avait pourtant conclu l'inverse**, « muet, 0 % ». Elle
était fausse : la déclaration de `IAudioEndpointVolume` portait un emplacement de
trop, ce qui décale toute la table virtuelle, et `GetMute` lisait une autre
méthode. L'exception levée au même moment le disait. Table remise dans l'ordre de
`endpointvolume.h`, la mesure s'est inversée. **Un relevé qui lève une exception
n'est pas un relevé.**

**La mesure qui tranche**, sur le 13T Pro sous Android 16, le jeu jouant sa
musique, en lisant la crête de la sortie Windows pendant que scrcpy tourne :

| `--audio-source` | Crête Windows |
|---|---|
| `output`, le défaut de scrcpy | **0,0000** |
| `playback` | **0,0945** |
| `mic`, témoin | **0,7633** |

Le témoin au micro porte tout le raisonnement : il prouve que le chemin de scrcpy
jusqu'aux haut-parleurs du PC fonctionne, donc que le silence vient du téléphone.
Sans lui, zéro ne voulait rien dire. Un second témoin, un fichier WAV joué sur le
PC pendant la mesure, avait d'abord établi que le crête-mètre lui-même détecte
quelque chose : 0,3562.

**La cause.** `output` transfère tout le son en passant par le périphérique
`remote_submix` d'Android. Sur ce téléphone, `dumpsys audio` donne pour le flux
musique :

```
Current: 2 (speaker): 10, ... 8000 (remote_submix): 0, ...
```

Zéro. Ce qui est transféré est donc du silence, et **scrcpy ne signale rien**,
puisque la capture a bel et bien démarré. DT Hub ne passait pas `--audio-source`
et héritait de ce défaut.

**Le correctif** : `--audio-source=playback` dès que le son est demandé. Le
téléphone garde son haut-parleur, ce que `output` lui retire sans que personne
l'ait demandé, et la capture rend ce que les applications autorisent. Le jeu
autorise, c'est ce qui compte ici. Une application qui s'y soustrait, un service
vidéo par exemple, restera muette sur le PC et rien n'y changera : YouTube a
donné 0,0000 dans les mêmes conditions.

**Le 9T Pro, sous Android 11, avait une autre cause**, établie séparément par un
test à une seule variable : verrouillé, la capture est refusée avec
`Failed to start audio capture` et le renvoi explicite d'Android 11 vers le
déverrouillage ; déverrouillé, elle démarre sans un mot. Le téléphone était
verrouillé aux dix lancements de la journée, ce que le journal de DT Hub dit déjà
par ailleurs pour l'affichage.

**Ce qui reste à faire, et qui n'est pas fait ici.** DT Hub ne dit toujours rien
quand le son est refusé. Le mécanisme d'avis existe, c'est celui de
`RecoveryNotice`, mais rien ne le déclenche pour l'audio. Sur le 9T Pro
l'application a pourtant les deux moitiés de la réponse : elle lit l'état de
verrouillage, et elle voit passer l'erreur de scrcpy. C'est un ajout distinct,
pas un morceau de ce correctif.

## D155 - La sonde d'encodeurs tuait le lancement qui l'avait déclenchée

**Date** : 2026-09-13

« Quand je lance une app du 9T Pro, ça me dit "Principal : la connexion avec le
téléphone a échoué", et l'app ne se lance pas, je dois recliquer. »

**Le défaut est antérieur au jour** : 24 occurrences de
`ERROR: Server connection failed` dans le journal du 10/09, 15 le 12/09, 34 le
13/09. Rien des changements du jour ne l'a causé, et il fallait le vérifier
avant tout.

**La première hypothèse était fausse**, et c'est ce qui a fait avancer. Sonde
d'encodeurs lancée en même temps qu'une session ordinaire : trois essais, aucun
échec. L'essai ne portait pas `--new-display`, que DT Hub passe toujours.

**La reproduction, sur le Mi 9T Pro.** Deux ouvertures d'afficheur virtuel
simultanées sur le même téléphone : une des deux échoue, **quatre fois sur
quatre**. Espacées de 1,5 s : aucune, quatre fois sur quatre. Puis la
combinaison réelle, `scrcpy --list-encoders` contre une session à afficheur
virtuel : la session échoue **deux fois sur quatre**, la sonde survit toujours.

Le journal dit la même chose à la milliseconde près : sonde terminée à
20:49:42.267 sur `192.168.1.23:39365`, session échouée à 20:49:42.642 sur le
même appareil.

**La cause.** `GameLauncher.ProbeEncoders` démarre un scrcpy sur le téléphone,
en `Task.Run` détaché, juste avant la boucle qui ouvre les fenêtres. La sonde
pousse et démarre un serveur scrcpy exactement comme une ouverture, mais elle
ne passait pas par `DeviceStartupGate`, qui sérialise précisément cela. Les
deux partaient donc ensemble, et celle qui crée un afficheur perdait.

**Pourquoi « je dois recliquer » était la description exacte.** La sonde est
demandée une fois par appareil et par exécution, `_encodersAsked`. Elle ne
pouvait donc coûter que le **premier** lancement sur chaque téléphone ; au
second clic il n'y avait plus de sonde, et ça marchait.

**Le correctif** : la sonde entre dans la même file que les ouvertures.
`ListEncodersAsync` prend l'identifiant d'appareil en plus du numéro de série et
acquiert le verrou. Elle attend son tour, ou fait attendre une ouverture d'une
seconde, ce qui vaut mieux qu'un lancement perdu.

**Ce qui n'a pas été fait.** L'avis reste affiché en bas de la liste et non sur
la ligne concernée, ce qui a fait lire à l'utilisateur que le défaut venait du
13T Pro alors que le journal désigne le 9T Pro. C'est un défaut de placement,
distinct de celui-ci.

## D156 - La source de son demandée n'existe pas avant Android 13

**Date** : 2026-09-13

Correction d'une régression introduite le jour même par D154. Le passage à
`--audio-source=playback` a été appliqué à tous les téléphones. Sur le Mi 9T Pro
sous Android 11, scrcpy répond :

```
[server] WARN: Audio disabled: audio playback capture source not supported before Android 13
```

**Il ne se rabat pas, il retire le son.** D154 avait corrigé le 13T Pro et cassé
le 9T Pro, sans que rien à l'écran le dise, ce qui est exactement le travers que
D154 dénonçait chez `output`.

`--audio-source=playback` n'est donc demandé qu'à partir du niveau d'API 33,
constante `AndroidRequirements.PlaybackAudioSdk`, à côté de celle qui garde déjà
l'afficheur virtuel. En dessous, le défaut de scrcpy est laissé tel quel : il
fonctionne là-bas, mesuré sur ce même 9T Pro une fois déverrouillé. Le niveau
vient de la découverte, qui l'a déjà lu, et `ScrcpyOptions.DeviceSdkVersion` le
porte jusqu'au constructeur de commande. Inconnu, on ne demande rien : c'est la
bonne réponse pour un appareil dont on ne sait rien.

## D157 - Une étiquette se dérive à sa naissance, elle ne se recopie pas

**Date** : 2026-09-13

Prolonge D146, qui se croyait complète. « En mode tab ça n'affiche pas le
nouveau nom. »

**D146 avait bouché une porte, il y en avait deux.** Elle a corrigé le chemin
du *renommage* : `InstanceRenames.Pending` compare, `ApplyRenames` réécrit
l'étiquette des onglets déjà posés. Elle n'a pas touché au chemin de
l'*ancrage*. `AttachToTabsAsync` semait l'étiquette avec `session.DisplayName`,
c'est-à-dire `LaunchTarget.DisplayName`, figé au démarrage de scrcpy.

**La reproduction, en trois gestes.** Ouvrir un compte sans cocher les onglets,
le renommer, puis cocher les onglets. Le titre de la fenêtre libre se corrige,
parce que c'est le chemin que D146 a réparé. L'onglet naît avec le nom d'avant,
et plus rien ne le réécrira de la session.

**Pourquoi plus rien.** `ApplyRenames` met à jour sa copie `_launched` pour
toutes les clés en attente, puis demande le renommage des onglets sans savoir
s'il aboutit : quand aucun onglet n'existe encore, `Rename` ne trouve rien et
ne dit rien. Au renommage suivant, `Pending` compare le nom voulu à `_launched`,
les trouve égaux, et rend un dictionnaire vide. Le détecteur s'est tu pour de
bon.

**La règle retenue : une surface qui montre un nom le dérive des réglages au
moment où elle naît, jamais d'une copie prise au lancement.** `AttachToTabsAsync`
lit le document qu'il chargeait déjà pour l'ordre des onglets, et
`CurrentName` fait de même pour les titres des fenêtres libres. Après quoi
aucune surface d'affichage ne dépend d'`ApplyRenames` : le reçu peut être faux,
il n'a plus de lecteur.

**Ce qu'est vraiment l'écriture dans `_launched`.** Un reçu de suppression, pas
un accusé de livraison. Il existe pour que `Pending` rende vide sur les écritures
de réglages qui partent à chaque déplacement de fenêtre, ce que D146 explique.
Il reste inconditionnel, et son commentaire le dit désormais, parce que c'est
précisément la lecture inverse qui a produit ce défaut.

**`LaunchTarget.DisplayName` reste figé, et ce n'est pas un oubli.** C'est
l'argument réellement passé à scrcpy : il décrit ce qui a été lancé, pas ce qui
s'appelle comment aujourd'hui. Il sert aussi de repli pour une session qui
n'est pas passée par le lanceur, rôle qui exige qu'il ne bouge pas.

**Une seule règle, une seule fonction.** `InstanceRenames.NameNow` porte le
calcul, `Pending` s'en sert, l'ancrage aussi. D146 disait avoir tué les deux
copies de la règle de nommage ; il en restait une troisième, à l'ancrage. Une
épreuve affirme maintenant que poser un onglet et le renommer donnent le même
nom.

**Ramassé au passage.** Le saut vers le fil d'interface était lancé et jeté :
une faute du répartiteur pendant la fermeture du cadre n'allait nulle part. Il
passe dans la même voie gardée que le rafraîchissement des titres, l'onglet
d'abord, les fenêtres libres ensuite.

## D158 - Un profil qui ne peut pas répondre ne répond pas « rien »

**Date** : 2026-09-13

Prolonge D150, qui posait la bonne règle et laissait une porte ouverte.

« À un moment y a une app qui est passée en dessous de l'autre dans la liste
alors que j'ai pas changé son ordre. »

**La cause, en deux temps.** `pm list packages --user N dofustouch` rend une
liste vide avec un code de sortie nul quand le profil est arrêté ou en mode
silencieux. `TryListInstalledAsync` ne réservait `null` qu'à l'exception ADB,
donc cette réponse-là était lue comme « ce profil a répondu, il n'a pas le
jeu ». `ForgetMissingProfilesAsync` supprimait alors l'entrée et resserrait les
rangs ; `MergeInstancesAsync` la recréait au balayage suivant, **après le
dernier compte de son appareil** et **sans son nom personnalisé**.

Deux symptômes pour une cause : le compte descend dans la liste, et il perd son
nom. Relevé sur le poste : un téléphone est resté verrouillé toute une session,
et les comptes de l'autre sont passés derrière lui.

**D150 avait raison et ne suffisait pas.** Sa règle, « une liste vide reste une
réponse, `null` n'en est pas une », tient toujours. Ce qui manquait, c'est que
la liste vide n'en était pas une : elle était fabriquée à partir d'un profil qui
n'avait pas répondu. On ne corrige pas la règle, on cesse de lui mentir en
entrée.

**Deux gardes, sur deux mécanismes différents.** Un profil n'est déclaré sans
jeu que s'il est démarré et hors mode silencieux, ce que le relevé des profils
sait déjà dire. Et une énumération **non filtrée** doit revenir non vide : aucun
profil Android ne possède zéro paquet, donc une énumération vide prouve que la
question n'a pas atteint l'état des paquets, quelle qu'en soit la raison. Les
drapeaux attrapent le profil arrêté avant d'envoyer quoi que ce soit, la sonde
attrape le reste.

**Ce que ça coûte.** Un appel de plus, et seulement sur un profil qui paraissait
déjà sans jeu : deux fois par téléphone et par balayage au pire.

**Ce qui n'a pas été fait.** Le format de `settings.json` n'est pas touché. Un
compte dont le jeu est réellement désinstallé perd toujours son nom et son rang
s'il revient, faute d'un endroit où les mettre de côté. C'est un choix assumé :
la cause signalée est traitée sans changer de version de schéma, et la mise de
côté reste possible plus tard.

**Un voisin laissé en l'état, à savoir.** `AddAccountAsync` réclame un
emplacement de profil via `IsInstalledAsync`, qui transforme `null` en liste
vide. Un profil muet y est donc lu comme « libre, sans jeu » et peut être
réquisitionné, potentiellement un Second Space appartenant à quelqu'un. Ce
chemin n'est pas couvert par les gardes ci-dessus.

**Le faux ADB des épreuves rendait une chaîne vide pour tout ce qu'il ne
connaissait pas**, donc l'énumération non filtrée y revenait vide et faisait
passer l'épreuve du cas légitime pour de mauvaises raisons. Il répond désormais
une liste de paquets plausible, ce qui le rend plus fidèle et non moins.

## D159 - Le compte des quêtes d'un succès, c'est le site qui le donne

**Date** : 2026-09-13

« En bas ça doit afficher par exemple 3/3 si y en a 3 dans les succès, mais le
prochain, si c'est une quête sans succès, ça doit être 1/1. Ça doit pas
s'inclure dans le succès. » Le pied de la fenêtre de guide annonçait un total
qu'il fabriquait lui-même.

**Ce qu'il comptait.** `SetNeighbours` groupait les quêtes du catalogue portant
le même `SuccessName` et prenait la taille du groupe comme total. Or le champ
« Succès associé » de la page dit *à quel* succès une quête se rattache ; il ne
dit pas *combien* de quêtes ce succès contient. Le catalogue, lui, ne contient
que ce qu'il a indexé.

**Mesuré contre le site, sur les cent quinze succès du catalogue** : six totaux
justes. Vingt-huit trop hauts, « Le théâtre des gobelins » comptant six quêtes
pour trois et « Intérimaire frigostien » dix-neuf pour trois. Soixante-quinze
trop bas, « Devenir une légende » comptant deux pour douze. « À la barbe du
roi » s'annonçait troisième sur cinq là où le site l'annonce neuvième sur onze.

**Le site publie la réponse dans le bloc d'introduction de chaque quête**, sous
« Progression : Étape 9/11 », et `QuestPageParser.ParseFacts` la lisait déjà :
`StepNumber`, `StepCount`, `StepText`, `HasChain`, couverts par les épreuves du
parseur depuis leur écriture, et lus par personne. Le seul champ de `QuestFacts`
que la fenêtre consultait était `Success`.

**La règle** vit dans `QuestProgress`, dans le noyau et non dans la fenêtre,
pour la même raison que `QuestStepLabel` et `QuestNeighbourhood` : le projet
d'épreuves vise net10.0 quand l'application vise net10.0-windows, donc une règle
laissée dans la fenêtre est une règle que rien ne prouve. La page l'emporte ; le
catalogue tient le compte pendant la seconde de chargement et pour les six
succès dont les pages ne publient aucune progression ; une quête qui n'appartient
à aucun succès est une sur une, ce que le pied de fenêtre taisait jusqu'ici.

**Un rang ne dépasse jamais son total.** Le site ne se contredit pas
aujourd'hui, mais afficher « 9 / 3 » est la seule chose que ce compteur ne doit
jamais faire, et la garde coûte une comparaison.

**Un voisin traité au passage.** `Follow`, sur une adresse que le catalogue ne
connaît pas, effaçait trois champs d'état en expliquant qu'ils désignaient
encore la page précédente. `_neighbours` était dans le même cas et passait au
travers : la séquence publiée par la page était pesée contre le rang d'une quête
déjà quittée. Les ouvertures de donjon et de chemin l'effacent aussi désormais.

## D160 - Un bandeau qui s'ouvre doit dire pourquoi il s'est ouvert

**Date** : 2026-09-14

Trois propriétés décidaient du bandeau d'erreurs de la liste des comptes, et
elles n'étaient pas d'accord. `Problem` décidait s'il **apparaissait**,
`AllProblems` donnait le **texte**, `ProblemIsSerious` la **couleur**. Chacune
avait ses écrivains.

**Le défaut.** `AllProblems` rendait `ProblemDetail` dès qu'il était non vide, et
`ApplyHealth` était le seul à écrire `ProblemDetail`. Tous les autres chemins
n'écrivaient que `Problem` : un échec de lancement faisait donc apparaître le
bandeau **en affichant le constat de santé du balayage précédent**. Le texte de
l'échec n'était atteignable par aucun chemin. Neuf écrivains étaient dans ce cas,
dont les quatre boutons d'action et les deux du configurateur.

**La couleur mentait aussi.** `ProblemIsSerious` valait `HealthIsSerious`,
c'est-à-dire le pire constat de **toute** l'application, y compris ceux qui
s'affichent sous le nom d'un téléphone et ne figurent pas dans le bandeau. Un
bandeau qui parlait d'autre chose passait au rouge.

**La règle vit dans `ErrorBanner`, dans le noyau.** Même raison que
`QuestProgress` en D159 et `QuestStepLabel` avant lui : le projet d'épreuves ne
référence pas `DtHub.App`, donc une règle laissée dans la vue est une règle que
rien ne prouve. Elle rend d'un coup le texte et la gravité ; la vue les pose
ensemble, la XAML lie visibilité, texte et infobulle à la **même** propriété.

Chaque ligne porte sa propre gravité, et la couleur est celle du pire de ce qui
est **montré**. Une ligne blanche est écartée : ce n'est pas une absence de
problème, c'est un message que personne n'a écrit, et le laisser passer ouvrait
un bandeau vide, ce qui se lit comme une panne de l'application.

**Une ligne par constat, et non le pire.** Repris tel quel de D120 : un téléphone
en a porté trois à la fois, verrou, encombrement et batterie non préparée, et
n'en montrer qu'un cachait les deux autres si bien qu'il fallait régler le
premier pour apprendre que le second existait.

**Le garde-fou a suivi.** `CatchDisciplineTests` énumère les façons de faire
remonter une erreur ; `Problem =` en était une, `ShowBanner(` en est une
maintenant. Sans cet ajout, six `catch` devenaient muets aux yeux de l'épreuve
alors qu'ils parlent mieux qu'avant.

**Ce qui reste ouvert.** L'effacement du bandeau à chaque balayage, la
péremption des avis suspendue quand le panneau est caché, les constats d'un
téléphone inactif jamais élagués, et les quatre routages différents d'un échec
de lancement. Ils sont traités à la suite, et deux d'entre eux demandent le
même avis d'échec daté qui n'existe pas encore.

## D161 - Un avis dit lui-même s'il est encore vrai

**Date** : 2026-09-14

Prolonge D160, qui a réuni les trois propriétés du bandeau et laissé ouverte la
question de leur durée de vie.

**Un échec de lancement ne tenait pas deux secondes.** Le bandeau était réécrit
en entier à chaque balayage, toutes les 2 à 6 secondes selon le palier, à partir
des seuls constats de santé. Le message d'un bouton apparaissait puis
disparaissait entre deux regards. À l'inverse, un arrêt réussi écrivait `null` et
effaçait un constat de santé encore vrai, qui ne revenait qu'au balayage suivant.

**Et la péremption des avis ne tournait que depuis le balayage**, c'est-à-dire
depuis la seule chose qui s'arrête quand on cache le panneau. Un avis levé juste
avant de le cacher était encore là, mot pour mot, des heures plus tard.

**`TimedNotice` porte son instant, pas un compte à rebours.** Il répond
« suis-je encore vrai ? » à chaque lecture, pour le prix d'une soustraction et
sans dépendre d'un minuteur vivant. Le relire ne le prolonge pas, et ne jamais le
lire ne le maintient pas en vie. Il sert les trois avis à 45 secondes : la
reprise d'une fenêtre perdue, le jeu resté ouvert sur le téléphone, et l'échec
d'une action.

Le bandeau se compose désormais des constats du dernier balayage plus l'avis de
la dernière action, celui-ci en dernier : c'est ce qu'on cherche quand on
regarde. Effacer l'avis d'action laisse les constats en place, ce qui règle
l'arrêt réussi qui faisait table rase.

**Une moitié reste au balayage, et c'est voulu.** L'avis de reprise promet une
fenêtre qui revient ; si le téléphone s'en va, la promesse ne tient plus, et le
départ d'un appareil ne se lit pas dans un horodatage. `ExpireRecoveryNotice` est
devenue `ForgetRecoveryIfDeviceLeft` et ne fait plus que ça.
`ExpireStopFailedNotice` a disparu : un téléphone parti ne rend pas cet avis-là
faux, il le rend plus vrai encore.

**Au passage**, `_inputs` disait « gardé jusqu'à ce que l'appareil disparaisse »
et rien ne le rendait vrai. Un téléphone ayant refusé la simulation d'entrée
gardait l'option de souris simulée offerte dans les réglages longtemps après
avoir été débranché. Il s'élague là où `_health` et `_batteries` s'élaguaient
déjà.

## D162 - Un téléphone qu'on cesse d'interroger ne cesse pas de parler

**Date** : 2026-09-14

Dernier des neuf défauts du bandeau, et le seul qui demandait un arbitrage.

`RefreshHealthAsync` choisissait qui interroger : les téléphones portant une
fenêtre dès qu'il y en avait un, tous les connectés sinon. Le raccourci était
posé pour économiser des sondages. Mais `_health` n'est élagué que pour les
appareils **disparus** : un téléphone resté branché et inactif gardait donc
indéfiniment à l'écran le constat de la dernière fois qu'on lui avait parlé.
Batterie faible réglée depuis une heure, constat toujours affiché.

**L'arbitrage s'est dissous à la mesure.** Les quatre lectures - chaleur,
batterie, stockage, liaison - sont mises en cache une minute par la découverte.
Interroger un téléphone inactif coûte donc quatre appels ADB par minute, quel que
soit le rythme du balayage, et non quatre par balayage comme le raccourci le
laissait craindre. Entre ça et un avertissement faux affiché sans limite de
temps, il n'y a pas de débat.

La question du verrou reste réservée aux téléphones qui portent des fenêtres :
elle porte sur ces fenêtres, et la poser ailleurs demanderait quelque chose au
téléphone pour rien.

## D163 - La fenêtre noire n'était mesurée par rien

**Date** : 2026-09-14

« Je viens de lancer le jeu mais j'ai un écran noir. » Puis, plus tard : « il
vient de s'afficher mais longtemps après ».

**Le journal ne savait rien en dire.** Il mesurait deux instants, tous deux
antérieurs à la moindre image : « afficheur prêt en 1401 ms » et « démarrage
complet en 1980 ms », ce dernier n'étant que le retour de la commande `am start`.
Puis « Lancement terminé : 1 fenêtre(s) ouverte(s), 0 problème(s) ». Une fenêtre
restée noire une demi-minute ne laissait donc aucune trace, et un jeu lent à
démarrer était indiscernable d'un flux qui n'arrive jamais.

**scrcpy l'annonce pourtant depuis toujours.** Il écrit `INFO: Texture: 1600x896`
au moment où il fabrique sa texture, c'est-à-dire à la première image décodée et
pas avant. La pompe de sortie lisait déjà chaque ligne pour y trouver
l'identifiant d'afficheur virtuel ; elle passait à côté de celle-là. La session
porte désormais `FirstImageMs`, et le balayage le journalise une fois par
session.

Lu depuis le balayage et non poussé depuis la pompe : la pompe tourne sur un fil
du pool, et le journal n'est pas ce qu'elle a à y faire.

**Et la cause probable était mesurée, journalisée, et tue.** La liaison de cette
session-là : 5220 MHz, -59 dBm, **38,7 % de réémissions**, contre 14,4 % les
jours précédents. `RetryShare` nourrissait le tampon vidéo, dont le pire palier
commence à 20 % et donne 10 ms. Il n'atteignait l'écran par aucun chemin : le
seul constat que la liaison savait produire était « vous êtes en 2,4 GHz ». Une
5 GHz perdant quatre trames sur dix ne disait rien, alors qu'une 2,4 GHz propre
parlait.

Le seuil du constat est celui du tampon vidéo, et pour la même raison :
en dessous le tampon absorbe la saccade, au-dessus il a déjà tout donné. La bande
passe avant l'encombrement, parce que changer de bande apporte plus que changer
de canal.

**Ce qui n'est pas corrigé, et ne peut pas l'être ici.** La fenêtre appartient à
scrcpy, qui la montre dès l'ouverture et la peint en noir jusqu'à la première
image. DT Hub n'y dessine pas. Le noir lui-même reste ; ce qui change, c'est
qu'il a maintenant une durée écrite et une cause probable affichée.

## D164 - Le compte d'un succès est celui de la liste, pas celui du site

**Date** : 2026-09-14

**Corrige D159, qui a pris le problème à l'envers.**

D159 constatait que le total affiché au pied d'un guide ne correspondait pas à
celui du site, et en concluait que le site avait raison. Il a fait gagner le
site. C'était l'inverse de ce qu'il fallait.

**Ce que l'écran montrait après D159.** La liste annonce « Devenir une légende
(2) » et porte ses deux quêtes, « Dans les pas du Chevalier de l'Automne » et
« Le dragon d'Astrub ». Le pied de la fenêtre, lui, annonçait **10 / 12** sur la
première, parce que le succès du site en compte douze dont dix n'entrent pas au
catalogue. Deux comptes pour la même chose à vingt centimètres l'un de l'autre,
et celui du bas répondait à une question que personne ne posait.

**La règle.** Le compte est celui des quêtes du succès telles que la fenêtre les
liste. Rien d'autre. Une quête qui n'appartient à aucun succès est une sur une,
ce qu'elle ne disait pas du tout auparavant : c'est le défaut d'origine, et le
seul qu'il fallait corriger. Le bouton « suivante » continue de mener hors du
succès quand le graphe des prérequis le dit ; le total ne le suit pas.

**Mesuré sur le catalogue réel** : « Devenir une légende » se lit 1 / 2 puis
2 / 2, la suivante restant « La découverte d'un vaste monde ! », qui se lit
1 / 1. « Quand on arrive en ville » se lit 1 / 2 puis 2 / 2.

`QuestFacts.StepNumber` et `StepCount` redeviennent ce qu'ils étaient : lus par
le parseur, éprouvés, et utilisés par personne. C'est assumé, ils décrivent le
succès du site et non celui de la fenêtre.

**La leçon, et elle est pour moi.** J'ai mesuré 115 succès contre le site,
trouvé 109 désaccords, et conclu que l'application avait tort 109 fois. La
mesure était juste et la conclusion fausse : les deux ne comptaient pas la même
chose. Une mesure ne dit jamais lequel des deux comptes on voulait.

## D165 - Le configurateur montre un état, pas seulement des réglages

**Date** : 2026-09-18

La moitié basse du panneau était vide, et une ligne de compte ne disait ni ce
qui tournait, ni depuis quand, ni dans quel état. C'était une liste de réglages
là où il fallait un poste de pilotage.

**Le vide ne venait pas d'où on le croyait.** Le premier diagnostic accusait les
trois StackPanel superposés, un par onglet, dans la même cellule. C'est faux : un
StackPanel en `VerticalAlignment=Stretch` s'arrange bien sur toute la cellule, ce
sont ses enfants qui restent en haut. La cause réelle est que la racine de
l'onglet Appareils est un StackPanel, qui ne distribue jamais l'espace restant, et
qu'elle vit dans un ScrollViewer, qui mesure à hauteur infinie. Le bandeau de
constantes est donc épinglé en rangée 2, hors du ScrollViewer, exactement là où
les deux lignes d'aide l'étaient déjà pour la raison écrite à côté d'elles.

**Les quatre lectures étaient prises puis jetées.** `RefreshHealthAsync` attend
déjà chaleur, batterie, espace et liaison pour chaque téléphone connecté, les
donne à `DeviceHealth.Review` qui en fait des phrases, et laisse tomber les
objets. Un téléphone qui n'avait rien d'anormal n'avait donc rien à montrer.
`DeviceVitals` les porte jusqu'à l'écran sans un seul appel ADB de plus. C'est un
record, et ça compte : l'égalité par valeur permet au view-model d'ignorer un
balayage identique, ce qui arrive presque à chaque fois puisque chaque lecture est
mise en cache une minute ou plus en amont.

**Jamais de degrés.** `ThermalReading` porte une température de surface, et son
propre commentaire note que le téléphone de référence lit 84 °C avec un statut
thermique à zéro et rien qui bride. Un chiffre pareil fabriquerait une fausse
alerte sur le seul appareil que le projet teste vraiment. Le bandeau dit un état
en un mot, dérivé du statut, qui est le verdict qu'Android rend lui-même.

**Le chrono est à la minute, et il ne tique pas depuis `Update`.** À la seconde,
il coûterait sous `AllowsTransparency`, donnerait une précision sur laquelle
personne n'agit, et transformerait la ligne en chronomètre par compte, ce qui se
lit mal dans un dépôt public qui s'interdit toute automatisation. Et `Update`
n'est atteint que quand la liste d'instances en cache est encore tenue : elle est
lâchée après chaque écriture de réglages, donc un chrono qui tiquerait de là
gèlerait près de trois secondes d'affilée sans que rien ne le dise. Il tique
depuis `RefreshRunningState`, qui est appelée au balayage, à la naissance et à la
mort d'une session, et à la fin de chaque action sur une ligne.

**Ce qui a payé la deuxième ligne.** Les deux `DropLine` de chaque ligne étaient
liées par `Opacity` et non par `Visibility` : trois pixels et deux marges chacune,
quatorze par ligne, mis en page en permanence pour un indice visible seulement
pendant un glisser. Six comptes payaient quatre-vingt-quatre pixels pour ça.
Pilotées par `IsReordering`, un drapeau au niveau de la liste qui bascule deux
fois par glisser, la hauteur est réservée pour toutes les lignes d'un coup au
début du glisser, et aucune ligne ne change de hauteur au passage du curseur. La
ligne passe de 40 à 39 pixels **avec** la ligne d'état en plus.

**Pas de valeur `Failed` sur la ligne.** Le bandeau porte déjà les échecs avec une
vie de quarante-cinq secondes, et un second rendu du même fait est exactement le
défaut contre lequel le bandeau a été reconstruit. La reconnexion, elle, est bien
par compte, parce que le bandeau la dit une fois pour tout le monde : avec quatre
comptes ouverts, on apprend qu'une fenêtre revient sans savoir laquelle regarder.

**Et elle est un avis, pas un drapeau.** Si la reprise elle-même lève, l'appelant
le journalise et continue, et rien ne nettoierait jamais un booléen : la ligne
dirait « reconnexion » aussi longtemps que l'application tourne. Un `TimedNotice`
dit de lui-même s'il est encore vrai.

## D166 - L'action d'une ligne domine par la matière, pas par la teinte

**Date** : 2026-09-18

Cinq contrôles au même poids sur chaque ligne, dont l'action principale : la
pastille de qualité, celle de zoom, et lancer, redémarrer, arrêter, tous en
`IconButton` muet.

**L'accent n'était pas disponible.** La palette le réserve à ce qu'on sélectionne
et à ce qu'on touche, et il travaille déjà dans cette ligne même : la bascule
d'onglet cochée, le cadenas fermé, la ligne de dépôt, l'étoile de profil par
défaut. Un pavé bleu répété sur chaque ligne dépenserait « la seule de son
espèce » et ferait dire au bleu à la fois « sélectionné » et « l'action ».

D'où `RowActionButton` : une face de touche et un biseau, le vocabulaire que la
barre du bas emploie déjà pour ce qui s'enfonce, et un glyphe à pleine valeur
parmi des gris. Le seul accent qu'il prend est l'enfoncement, qui est
littéralement ce à quoi la palette garde la couleur.

**Lancer et arrêter partagent une case.** Côte à côte, la chose qu'on vise se
déplaçait chaque fois qu'une fenêtre s'ouvrait ou se fermait. Redémarrer garde sa
place en `Hidden` plutôt qu'en `Collapsed` : la colonne du nom ne bouge plus au
moment où une fenêtre s'ouvre.

**Arrêter n'est pas rouge.** `DangerIconButton` existe pour le destructif, et le
commentaire de la ligne acte déjà l'éloignement délibéré de la connotation
« supprimer ». Fermer une fenêtre ne détruit rien.

**Fusionner les deux pastilles, et pourquoi pas seulement les atténuer.** Elles
tombaient déjà à `Opacity 0.5` dans le cas courant. Le problème n'était pas
l'opacité : une bordure est plus forte qu'un glyphe à n'importe quelle opacité. On
ne peut pas rendre un contrôle sur cinq dominant, on peut sur trois. Ce qu'on
perd : lequel des deux réglages s'écarte du partagé ne se voit plus sans ouvrir le
popup. Acceptable pour une paire choisie une fois puis laissée tranquille.

## D167 - Une couleur par compte, et six teintes qui ne sont pas celles du menu

**Date** : 2026-09-18

Rien ne distinguait deux comptes qu'un nom en douze pixels. Jouer à quatre, c'est
quatre fenêtres qui se ressemblent.

**Pourquoi pas `MenuTint*`.** Mesuré : `MenuTintF` #4A5566 est à **huit degrés**
de l'accent, et `MenuTintD` #8C4A50 à six du rouge de danger. Dans l'illustration
d'aide ce sont des pastilles qui ne côtoient jamais une sélection ; comme marque
sur une ligne qu'on survole et qu'on sélectionne, la première est exactement la
collision que le commentaire de l'accent interdit. Les quatre autres sont
calibrées pour une pastille de huit pixels et disparaissent en barre de deux.

Les six nouvelles sont choisies comme une famille et non comme six couleurs :
toutes entre 3,8:1 et 5,0:1 sur le fond, dans une bande de clarté de quinze
points, saturation plafonnée à 44 %. C'est ce qui évite le vitrail et ce qui les
empêche de vibrer sur le presque-noir. L'espacement est volontairement inégal :
quatre teintes sont réservées, à 0, 46, 147 et 208 degrés, et six teintes
régulières en percuteraient au moins deux quelle que soit la phase.

**Le septième compte n'a pas de couleur, et il n'y a pas de bouclage.** Deux
comptes partageant une couleur n'est pas une version réduite de la
fonctionnalité, c'est la fonctionnalité qui ment : quelqu'un qui fait confiance à
la marque et agit sur la mauvaise fenêtre est plus mal loti que quelqu'un qui
sait que le septième n'est pas marqué. Il peut toujours choisir un doublon à la
main ; la différence est que l'application ne le fait jamais dans son dos.

**`null` ne veut pas dire « suit le réglage partagé ».** Contrairement au palier
et à la distance, il n'y a pas de couleur partagée et il ne doit pas y en avoir :
un réglage dont tout l'intérêt est de différer par compte n'a pas de valeur
commune qui ait un sens. `null` veut dire « aucune marque », et c'est aussi la
porte de sortie de quelqu'un à qui la fonctionnalité déplaît.

**Une migration, et une seule, qui ne soit pas morte.** Lire le champ n'en demande
aucune : un fichier antérieur n'a simplement pas la propriété. En revanche,
laisser sans couleur les comptes déjà là montrerait la fonctionnalité comme si
elle était cassée, précisément sur les installations qui ont des comptes à
distinguer. Le schéma 10 les sert une fois, dans l'ordre des rangs.

**Le chemin nullable du convertisseur tolérant n'était testé par rien.** La
fabrique maison décline `Nullable<TEnum>` d'emblée, et ça ne marche que parce que
la fabrique nullable du framework résout le convertisseur interne à travers les
options et retombe dessus. Un test le prouve maintenant : un nom inconnu donne la
valeur de repli, pas un fichier perdu.

**La marque n'est pas le souligné de sélection de l'onglet.** Celui-là dit
« voici l'onglet que tu regardes ». Le teindre volerait l'unique rôle de l'accent
et laisserait sans marque les onglets non sélectionnés, qui sont justement ceux
qu'un joueur multi-compte a besoin de distinguer.

**La bordure de la fenêtre de jeu n'est pas décidée ici.** La fenêtre appartient à
scrcpy. `DwmSetWindowAttribute` devrait marcher en inter-processus, mais tous les
usages qu'on peut citer sont intra-processus. `build/sonde-bordure` tranche avant
qu'une ligne de fonctionnalité soit écrite pour cette surface. Ce qu'on ne fera
pas si elle dit non : une fenêtre de recouvrement par compte. Cinq HWND de plus,
un surveillant de position par fenêtre en guerre avec la veille existante, du
retard visible à chaque glisser, une bagarre d'ordre Z avec tout le bureau, et de
nouveaux modes de panne sur réduction, occlusion, changement d'écran et de DPI.

## D168 - Le niveau quitte le libellé d'un donjon

**Date** : 2026-09-18

La liste des donjons était un mur de texte. Le niveau était formaté dans le nom,
donc « Donjon des Champs (niv. 30) » était un seul flux de texte que rien ne
pouvait aligner ni pondérer à part ; la taille et les coordonnées étaient jointes
par un séparateur dans le code. La colonne de droite était en drapeau et
quatre-vingt-trois lignes se lisaient une par une.

**La hiérarchie était à l'envers.** L'en-tête de palier était en onze pixels
au-dessus des lignes de treize qu'il coiffait : ce qui organisait la liste en
était le plus petit texte. Il n'y a plus de consigne de taille du tout, la ligne
reprend le treize implicite, et le poids, la couleur, l'air et un filet portent le
titre. Quinze aurait crié.

**Les faits vivent sur le noeud, pas atteints depuis le XAML.** Le niveau demande
une unité traduite, et une fenêtre n'a pas le droit de porter un mot en dur, ce
qu'un test vérifie. Traverser mettrait aussi la règle qui retire « pierre d'âme »
dans un convertisseur, en double d'une règle qui vit dans `QuestTree` et qui est
testée là.

**Largeurs fixes, pas `IsSharedSizeScope`.** Sous virtualisation, les conteneurs
entrent et sortent de la portée au défilement : la largeur partagée se calculerait
sur le sous-ensemble réalisé et tressauterait pendant qu'on fait défiler. Les
largeurs fixes alignent aussi les branches Raids et Antres et les résultats de
recherche, qui n'ont pas de paliers pour ancrer l'oeil. Elles viennent du
catalogue et non d'une estimation : la plus longue position qu'il porte fait neuf
caractères, `[-63,-75]`, et non les onze qu'on avait supposés.

**Valeur absente : cellule vide.** Pas de zéro, pas de point d'interrogation, pas
de tiret. Les trois donjons sans niveau sont déjà sous un en-tête « Niveau
inconnu » qui dit l'absence ; le répéter dans la cellule la dirait deux fois.

**`VirtualizationMode=Recycling` reste éteint, et c'est un non-changement
délibéré.** Il n'y a aucun problème mesuré sur sept cent quatre-vingts lignes, ça
changerait la durée de vie du conteneur qu'on vient justement de réécrire, et ça
fermerait la porte à la taille partagée si les largeurs fixes se révélaient
mauvaises. Noté ici pour qu'on ne le reprenne pas au jugé.

## D169 - Du mouvement à trois endroits, et nulle part ailleurs

**Date** : 2026-09-18

Il n'y avait aucune transition dans le dépôt : deux Storyboard en tout, les deux
des rotateurs d'attente, et chaque changement d'état un `Setter` instantané.

**Le souligné d'onglet fait un fondu croisé, il ne glisse pas.** Une vraie barre
glissante demanderait une barre unique survivant aux trois onglets, donc dans la
fenêtre et non dans le gabarit, plus du code-behind qui remesure au chargement, au
changement de langue puisque les libellés sont traduits et changent de largeur, et
au changement de DPI. Et le style habille aussi les quatre boutons de qualité et
les quatre de zoom, qui garderaient leur marque par gabarit : deux comportements
de souligné différents pour des contrôles identiques.

**Le panneau glisse à l'intérieur de lui-même, jamais par `Window.Top`.** Le
placement est lu et écrit sur le disque : une disparition interrompue par un arrêt
persisterait un panneau décalé. Et chaque image serait un déplacement Win32 d'une
fenêtre superposée toujours au-dessus, posée sur le jeu. Contre une fenêtre
transparente, glisser le châssis est indiscernable, ne coûte aucun déplacement et
ne touche à aucun état persisté.

**Animer d'abord, masquer ensuite**, parce que la visibilité est ce qui démarre et
arrête le balayage des téléphones. Et `Toggle` décide sur l'intention et non sur
`IsVisible` : pendant les cent vingt millisecondes d'une disparition la fenêtre
est encore visible, donc un second Ctrl+P lancerait une seconde disparition au
lieu de rappeler le panneau. Arrêter un Storyboard lève aussi sa complétion, ce
qui est la raison pour laquelle le gestionnaire redemande si le panneau doit
toujours être parti.

**L'apparition d'une ligne se joue sur la racine du gabarit, pas sur la surface de
dépôt.** Celle-ci porte l'opacité du glisser par une liaison, et une animation bat
une liaison définitivement : l'animer là tuerait silencieusement le retour visuel
du glisser pour la vie de la ligne. `FillBehavior="Stop"` rend la propriété à la
fin ; la tenir laisserait la ligne sourde à toute écriture locale ultérieure.

**Deux affirmations du dépôt étaient fausses et sont corrigées.**
`Controls.xaml` prétendait porter la seule animation du projet : elle était déjà
fausse d'une, le rotateur de recherche étant l'autre. Et `AGENTS.md` énonçait que
« un Storyboard déclenché depuis un gabarit ne voit pas sa portée de noms », ce qui
est la moitié de la règle prise pour le tout : une entrée de
`ControlTemplate.Triggers` la voit, et c'est ce dont dépendent le rotateur et le
souligné d'onglet. C'est un `EventTrigger` écrit sur un élément **dans** un
gabarit qui ne la voit pas.

## D170 - L'ordre des dictionnaires fusionnés fait partie du code

**Date** : 2026-09-18

Le gabarit d'une pastille de couleur, dans `Controls.xaml`, comparait deux
valeurs avec le convertisseur `SameValue`, déclaré dans `Converters.xaml`. Or
`App.xaml` fusionnait les convertisseurs **après** les contrôles.

Tout compilait. `dotnet build` était muet, `dotnet format` aussi, et les 1890
tests passaient. L'application est morte à la première mise en page du panneau
des comptes : « Impossible de trouver la ressource nommée 'SameValue' ».

**Un `StaticResource` est résolu à la lecture du fichier**, pas à l'usage, et il
ne voit que ce qui a déjà été fusionné. `DynamicResource` ne rattrape rien ici :
`MultiBinding.Converter` n'est pas une propriété de dépendance et n'accepte donc
pas de référence différée.

Les convertisseurs passent devant les contrôles. La palette reste en tête,
puisque tout est dessiné avec elle. `Converters.xaml` ne référence rien, il ne
peut donc pas y perdre.

**Et un test le garde, parce que rien d'autre ne le pouvait.** `ResourceOrderTests`
lit l'ordre de fusion dans `App.xaml`, puis vérifie qu'aucun dictionnaire ne
réclame une clé fusionnée après lui. Il a été vérifié dans les deux sens : remis
dans l'ordre fautif, il tombe en nommant « SameValue ». C'était la seule façon de
transformer un plantage d'exécution en échec de build, dans un projet dont
l'assemblage de tests ne peut pas charger WPF.

**La leçon générale.** Le build, la forme et les tests unitaires ne disent rien
du rendu, et AGENTS.md le dit déjà. Ce cas ajoute que cela vaut aussi pour des
choses qui ressemblent à de la compilation : un dictionnaire de ressources est
lu, pas compilé.

## D171 - Deux absences de couleur, et pas une seule

**Date** : 2026-09-18

**Corrige D167, qui écrivait les deux de la même façon.**

D167 posait que `null` veut dire « aucune marque ». Sur une installation réelle,
deux comptes sur quatre sont restés sans couleur et rien ne pouvait les réparer.

**Le défaut.** `null` disait à la fois « personne n'a encore décidé » et
« quelqu'un a décidé que non ». La reprise de migration ne tourne qu'une fois,
volontairement, pour ne pas rendre une couleur que l'utilisateur vient de
retirer ; et la redécouverte ne colorait qu'une entrée entièrement neuve. Un
compte déjà mémorisé et sans couleur ne pouvait donc en recevoir par aucun
chemin. Les deux seules issues possibles étaient de reprendre une couleur à
quelqu'un qui n'en voulait pas, ou de laisser des comptes blancs pour toujours,
et le code avait choisi la seconde sans que personne l'ait décidé.

`AccountColour.None` sépare les deux. `null` veut dire que personne n'a tranché,
et l'application tranche au balayage suivant ; `None` veut dire que la question
a été posée et que la réponse est non, et rien ne la rediscute. Le bouton
« Aucune » écrit `None` et non `null`.

**La leçon, et elle est générale.** Quand une valeur absente peut vouloir dire
deux choses, elle finit par vouloir dire la mauvaise. Le palier et la distance
s'en tirent parce que leur `null` n'a qu'un sens, « suit le réglage partagé », et
que ce sens est une valeur utile. Une couleur n'a pas de valeur partagée : c'est
ce qui rendait son `null` ambigu, et c'est exactement ce que D167 avait écrit
sans en tirer la conséquence.

**Vérifié sur le fichier de terrain**, pas seulement en test : les deux comptes
restés blancs reçoivent Indigo et Moss, les deux déjà marqués gardent les leurs,
et les quatre restent distincts.

Au passage, le constructeur du view-model de ligne ne reportait pas la couleur
depuis l'instance : la ligne naissait blanche et se colorait seule jusqu'à six
secondes plus tard. Le palier et la distance ont le même trou et le gardent :
leur valeur courante n'affiche rien, donc le délai ne s'est jamais vu.

## D172 - Une constante ne s'affiche que si elle peut dire non

**Date** : 2026-09-19

Le bandeau de D165 montrait quatre constantes en permanence. Deux d'entre elles
ne tenaient pas.

**L'espace libre.** Le seuil d'avertissement est à deux gigaoctets, et les deux
téléphones de l'installation en portent trois cents et quatorze. Le nombre ne
serait jamais actionnable. Pire, il demandait de connaître le seuil pour être lu,
et le contrôle de santé dit déjà l'affaire en toutes lettres, sous le nom du
téléphone, quand elle se présente. C'était une information binaire habillée en
information continue, doublée d'une phrase qui la disait mieux.

Elle n'apparaît plus qu'en dessous du seuil. Sa seule présence est alors le
message, et le bandeau respire le reste du temps.

**La liaison, et c'était pire.** La cellule annonçait la bande, « 5 GHz », et
passait en ambre quand le canal était encombré. Sur l'écran, l'ambre désignait
donc « 5 GHz », c'est-à-dire la bonne bande, comme étant le défaut. La couleur
et le texte ne nommaient pas la même chose. La cellule dit maintenant ce qui
cloche : « 34 % perdus » quand le canal est encombré, « 2,4 GHz » quand c'est la
bande, et la bande en gris quand tout va bien. La bande garde sa place dans
l'infobulle. L'ordre des deux cas est celui du contrôle de santé lui-même, pour
que la cellule et la phrase à côté ne puissent jamais nommer deux défauts
différents.

**La règle générale, et elle vaut au-delà de ce bandeau.** Une mesure affichée en
permanence doit pouvoir dire non. Si elle est toujours confortable, elle
n'apprend rien et occupe une place ; si elle peut alarmer, elle doit nommer ce
qui alarme, pas ce qui se trouve à côté.

**La chaleur, le même jour et pour la même raison.** Elle disait « au frais » sur
chaque balayage de chaque téléphone que le projet a jamais vu. Elle ne s'affiche
plus qu'à partir du bridage, et sous forme de thermomètre plutôt que de mot : il
n'y a alors rien à lire la plupart du temps, et un glyphe dit « celui-là chauffe »
plus vite qu'un mot. Le mot reste au survol, la phrase complète reste sous le nom
du téléphone.

On pourrait objecter que l'icône double alors le constat de santé. C'est déjà ce
que fait la jauge de batterie, qui coexiste depuis toujours avec sa phrase : une
ligne par téléphone se lit d'un coup d'oeil, une phrase se lit. Les deux ne
servent pas au même moment.

**Ce qui reste en permanence.** La charge, parce qu'elle tombe de trente à
cinquante pour cent par heure et qu'on décide en la regardant. La bande, parce
qu'elle tient en trois caractères et qu'elle répond à « pourquoi ça saccade »
avant qu'on pose la question. Et rien d'autre : une ligne de téléphone sain porte
désormais deux valeurs, pas quatre.

## D173 - Le cadre d'une fenêtre de jeu porte la couleur du compte

**Date** : 2026-09-19

D167 laissait cette surface ouverte, et la raison était bonne : la fenêtre
appartient à scrcpy, `DwmSetWindowAttribute` devrait traverser les processus
mais tous les usages qu'on pouvait citer étaient intra-processus. La sonde
`build/sonde-bordure` existait pour trancher, et personne ne l'avait lancée.

**Elle a tranché deux fois.** Sur une fenêtre quelconque d'un autre processus,
le bord haut est passé de `R8E V94 B4D` à `R3F V8D B88`, soit exactement la
couleur appliquée. Puis sur une vraie fenêtre de jeu scrcpy, de `R54 V60 B3F` à
la même valeur. Les deux questions, « DWM traverse-t-il » et « une fenêtre SDL
a-t-elle un cadre », sont donc réglées par la mesure et non par le raisonnement.

**La sonde a été corrigée pour y arriver.** Elle se contentait d'afficher le
code de retour et de dire d'aller regarder, ce qui était honnête et inutilisable
à distance. Elle échantillonne maintenant quatre points du cadre avant et après,
par le contexte d'affichage de l'écran, et dit lesquels ont bougé. Elle se
déclare consciente du DPI par moniteur au démarrage, faute de quoi
`GetWindowRect` et `GetPixel` ne parlent pas des mêmes pixels sur un écran à
l'échelle : trois captures ont été perdues avant que la cause soit nommée.

**Ce que ça coûte à ceux qui n'ont pas Windows 11.** Les attributs 34 et 35
datent du build 22000, et la base déclarée du projet est Windows 10 1809. Sur
Windows 10 l'appel renvoie `E_INVALIDARG` et ne fait rien, ce qui est la bonne
dégradation, déjà celle sur laquelle `DarkTitleBar` repose. La ligne et l'onglet
portent la marque comme avant. C'est dit dans le README plutôt que laissé à
découvrir.

**Les deux attributs, pas un seul.** La bordure fait un pixel, ce qui n'est rien
à deux mètres d'un écran ; la barre de titre est ce qui distingue deux fenêtres
d'un coup d'oeil. Poser les deux coûte un appel de plus et rien d'autre.

**Une fenêtre logée dans le cadre à onglets n'a rien à teindre**, sa barre de
titre lui ayant été retirée, et une fenêtre en plein écran sans bordure non
plus. Les deux cas n'échouent pas, ils ne font rien : c'est l'onglet qui porte
la marque dans le premier cas, et le second n'a de toute façon plus de cadre.

## D174 - L'écran éteint est tenu par une session à lui, une par téléphone

Demandé par un utilisateur : éteindre l'écran du téléphone pendant le jeu, pour
qu'il chauffe moins et que la batterie tienne quand le port USB du PC charge
moins vite que le jeu ne consomme.

**`--turn-screen-off` sur chaque session ne tient pas.** Mesuré sur le 13T Pro,
`powerMode` lu dans `dumpsys SurfaceFlinger` : une session qui a éteint l'écran
le rallume en se fermant (`CleanUp.restoreDisplayPower` dans le serveur v4.1),
et l'écran est celui de tout le téléphone. Fermer un compte sur deux rallumait
l'écran sous l'autre en moins d'une seconde.

**Une session scrcpy sans fenêtre le tient à la place**
(`--no-video --no-audio --no-window --turn-screen-off`). Elle démarre après le
jeu du premier compte d'un téléphone, dans la même file que les ouvertures
puisqu'elle pousse un serveur, et elle est tuée quand le dernier compte de ce
téléphone se ferme. Mesuré de la même façon : l'écran reste éteint pendant que
des sessions de jeu s'ouvrent et se ferment à côté, et se rallume en une
seconde quand elle est tuée, même brutalement. Avec `--new-display`, scrcpy
éteint l'écran principal et laisse tourner les afficheurs virtuels.

**`--keep-active` reste sur les sessions de jeu.** Sans lui le téléphone se met
en veille et l'afficheur virtuel s'arrête. La session d'écran éteint n'en a pas
besoin : elle ne survit jamais aux sessions de jeu.

**Piège de mesure.** Un téléphone sans session passe en veille
(`mWakefulness=Dozing`) et affiche lui aussi `powerMode=Off`. Relever la veille
avec l'écran, sinon on conclut à tort que l'écran est tenu éteint.

## D175 - Afficher une application et cloner le jeu sont deux gestes distincts

Demandé par le même utilisateur : ses copies du jeu faites par une application
de clonage n'étaient pas vues, seul son profil pro l'était. Une copie renommée
sous un paquet sans rapport avec le nom du jeu échappe à toute détection par le
nom, et un clone qui tourne à l'intérieur de l'application de clonage n'a aucun
paquet à lancer : ce second cas ne sera jamais pris en charge.

**Le + d'un téléphone ouvre une fenêtre à deux parties séparées.** Afficher une
application déjà installée n'installe ni ne copie rien : la ligne ouvre cette
application dans sa fenêtre, comme le jeu. Cloner le jeu crée un profil
Android, avec la confirmation d'avant. Chaque partie a sa carte, sa phrase qui
dit ce qu'elle fait au téléphone et son bouton, pour qu'aucune ne se lise comme
l'autre.

**Les noms viennent de `scrcpy --list-apps`**, le seul chemin qui les donne :
les commandes du gestionnaire de paquets ne connaissent que les paquets. Ils
sont lus sur le profil principal ; un paquet que celui-ci ne connaît pas garde
son nom de paquet. Les applications lançables de chaque profil viennent de
`cmd package query-activities`.

**Un choix est une demande, pas un constat** : il est gardé à part des
instances (`ShownApps`), et une instance n'existe que lorsque le téléphone dit
avoir l'application. Une application choisie n'est jamais oubliée parce que son
profil n'a pas le jeu, et la corbeille de sa ligne la retire. Les lignes du jeu
n'ont pas de corbeille : elles reviendraient au balayage suivant.

## D176 - Les notes de version parlent la langue de l'application

**2026-09-28 - Acceptée**

D80 rangeait les notes de version parmi ce qui resterait anglais, en notant que
c'était le seul de ces points qui dépendait de nous. Il en dépendait, et le
besoin est venu : l'application doit les afficher dans la langue choisie, et
le salon Discord `#changelog` doit les recevoir en français. Cette entrée
annule la ligne de D80 sur les notes de version, et elle seule.

**Le corps de la livraison reste anglais**, et c'est la contrainte qui décide
de tout le reste. Chaque version déjà installée, jusqu'à la 0.5.2, lit ce corps
avec son propre code pour annoncer la version qu'elle s'apprête à poser. Un
corps qui porterait trois langues séparées par des balises arriverait tel quel
chez elles, balises comprises, une fois.

**Les traductions voyagent en pièces jointes.** `CHANGELOG.fr.md` et
`CHANGELOG.es.md` suivent la structure de l'anglais, et le pipeline joint la
section de la version sous les noms `notes.fr.md` et `notes.es.md`, à côté de
l'exécutable et de son empreinte. L'application lit celle de sa langue quand
elle trouve une livraison plus récente, avec le même appel que l'empreinte ;
le relais Discord envoie la française. Tous deux retombent sur l'anglais quand
la pièce manque ou ne répond pas : une traduction absente ne doit jamais
cacher la note qui existe.

**Écartées** : les trois langues dans le corps, pour la raison dite plus haut ;
et des notes embarquées dans l'exécutable, qui ne peut pas connaître les notes
de la version qui arrive après lui.

**Ce que ça coûte.** Chaque livraison s'écrit trois fois, et le pipeline
refuse de livrer si une langue ne décrit pas la version, ou si une traduction
n'en compte pas autant d'entrées que l'anglais : une section française réduite
à ses titres remplacerait sinon la vraie note à l'écran comme sur Discord. Un
oubli se voit avant la publication plutôt qu'après. Les versions passées ne
sont pas traduites, seules les notes de la version qui arrive étant jamais
affichées. Une limite est assumée : si la langue change entre le
téléchargement et le redémarrage, la fenêtre « vient d'être installée »
parle l'ancienne.

## D177 - La couleur du compte sur le liseré seulement, assourdi, et douze teintes vives

**Date** : 2026-10-03

Remplace le paragraphe « Les deux attributs, pas un seul » de D173.

**La barre de titre ne porte plus la couleur.** Pleine sur toute la barre,
elle « piquait les yeux » ; assombrie au tiers, elle restait trop visible ;
forcée en gris sombre neutre, elle différait encore d'un compte sans couleur,
dont Windows dessine la barre lui-même, et c'est celle-là que le joueur
préférait. DT Hub ne pose donc plus que l'attribut 34, la bordure, et laisse
la barre et son texte à Windows dans tous les cas.

**Le liseré est assourdi**, 45 % de la teinte mêlée au gris sombre de Windows
(`FrameTint.Border`), le même sur une fenêtre libre et sur le cadre à onglets,
qui prend celui de l'onglet actif. À pleine teinte il attirait l'œil ; à un
peu plus de la moitié, il restait « à peine trop vif ».

**La palette passe en teintes vives, avec une variante claire par teinte**,
douze couleurs au lieu de six. La première, sourde par construction, avait été
pensée pour remplir des barres de titre ; réduite à une ligne, un onglet et un
liseré assourdi, elle paraissait terne. Le choix s'est fait sur un aperçu côte
à côte. Rose, Miel et Laiton passent près des voyants rouge et jaune ; c'est
accepté et noté dans la palette.

**L'onglet perd son fond teinté et l'onglet actif est souligné à la couleur du
compte.** Le fond à 45 % faisait tomber le titre à un contraste de 4,2 sur les
teintes claires, et même plus léger il faisait trop de couleur. La barre de
couleur, le soulignement et le titre atténué à 85 % suffisent.

**Écartées** : la barre de titre à une fraction de la teinte, vers le gris ou
vers le noir, essayée en direct sur la fenêtre et refusée ; la bordure seule à
pleine teinte ; douze teintes réparties sur tout le cercle, proposées et non
retenues.

## D178 - Le serveur ADB annonce les appareils, et le lag se mesure toutes les trente secondes

**Date** : 2026-10-04

**Le panneau écoute le serveur ADB au lieu d'attendre son tick.** Le
2026-10-04 à 15:45:51, ADB a vu le téléphone coupé dans la seconde ; le
panneau ne l'a montré parti que 5,7 secondes plus tard. Il interroge ADB
toutes les trois secondes et saute un tick tant qu'un balayage tourne, compte
et santé compris. `AdbDeviceWatch` tient ouverte la requête
`host:track-devices` sur le port 5037 : le serveur écrit une liste à chaque
changement, et rien n'est demandé entre deux. Chaque liste relance le minuteur
d'une seconde qui servait déjà au signal USB de Windows. Le tick de trois
secondes reste tel quel.

**Le protocole, pas la commande `adb track-devices`.** Le lanceur de
processus lit la sortie ligne par ligne, et la liste vide, le dernier
téléphone parti, s'écrit « 0000 » sans saut de ligne : la déconnexion qui
compte le plus n'aurait jamais été lue. Le protocole encadre chaque liste par
sa longueur, et c'est ce cadre qui est lu.

**Un signal reçu pendant un balayage n'est plus perdu.** `RefreshAsync`
rendait la main sans rien faire, et le changement attendait le tick suivant ;
l'USB avait le même trou. Le minuteur continue tant qu'un balayage tourne et
redemande une seconde plus tard.

**Le lag se mesure toutes les trente secondes au lieu d'une minute**, chaleur
et mémoire relues au même rythme. Le constat attend deux mesures de suite :
il venait au mieux deux minutes après le début du lag, et un lag de
quatre-vingt-dix secondes était fini avant d'être dit. Les seuils ne bougent pas,
les parts qu'ils comparent ne dépendent pas de la longueur de la fenêtre. Le
même jour à 15:12, 79 % occupé pour un seuil à 80 % : pas de constat, et ce
n'est pas un défaut d'affichage.

**Écartés** : abaisser le tick, qui multiplie les lancements d'adb.exe sans
rien apprendre de plus tôt ; abaisser les seuils, qui ramènerait les lignes
qu'on apprend à ignorer.

## D179 - Un SDL corrigé pour le texte dans les onglets

**Date** : 2026-10-04

**Le défaut.** Dans le cadre à onglets, é, à, ? et toute touche qui n'est
pas une lettre n'écrivaient rien, les lettres passaient. Appuyer sur Ctrl,
Alt ou Maj ne débloquait rien ; en fenêtre séparée, tout marchait. scrcpy
envoie les lettres en touches et le reste en texte. SDL 3.4.12 n'envoie le
texte qu'à la fenêtre qu'il tient pour active, et `WIN_UpdateFocus` ne la
tient pour active que si elle est au premier plan. Une fenêtre logée est
enfant du cadre, jamais au premier plan : au premier changement d'onglet,
elle perd ce focus pour de bon.

**Le correctif.** Une ligne dans SDL : la fenêtre compte aussi comme active
quand elle a le focus clavier et que sa fenêtre racine est au premier plan.
Testé le 2026-10-04 par le joueur, en onglet : é, à et ? passent, après
changement d'onglet et après Alt+Tab. Le DLL testé est versionné dans
`third_party/sdl/`, embarqué dans l'exécutable, et `SdlFocusFix` le pose sur
celui de scrcpy 4.1, reconnu à son empreinte, avant la première session.
Puis il lance `scrcpy --version`, qui charge SDL, et remet l'original si
scrcpy ne démarre plus : pas d'accents dans les onglets vaut mieux que pas de
fenêtre du tout.

**Écartés** : `--keyboard=uhid`, qui reste en QWERTY sur HyperOS ; une
fenêtre sans bordure collée au cadre au lieu d'une fenêtre enfant, gros
chantier pour un cadre qui paraîtrait inactif ; sortir et remettre la
fenêtre à chaque onglet, bricolage qui clignote ; compiler SDL dans la CI,
qui livrerait un binaire autre que celui testé, la compilation n'étant pas
reproductible à l'octet.

**À suivre** : l'issue amont libsdl-org/SDL#13777 porte sur le même test. Une
mise à jour de scrcpy apporte un autre SDL, que `SdlFocusFix` laisse en place :
réappliquer le patch ou constater le correctif amont.

## D180 - Moins ressembler à un cheval de troie aux yeux de Kaspersky

**Date** : 2026-10-10

**Le constat.** Chez un joueur, Kaspersky Standard a arrêté DT Hub 0.7.10,
l'a mis en quarantaine et a annulé tout ce qu'il avait créé :
`PDM:Trojan.Win32.Generic`, module « Surveillance du système », raison
« Analyse comportementale ». Le fichier est propre en statique : 0 sur
VirusTotal, « Clean » sur le Threat Intelligence Portal à sa première
analyse. Quelques heures plus tard, le portail le classe pourtant :
`BSS:Trojan.Win32.Generic` (modèle de comportement) et
`NetTool.GitHubGetRepo.HTTP.C&C`. Son bac à sable n'avait pas de réseau :
ni scrcpy ni adb n'y ont été téléchargés. Ce qui déclenche se joue donc au
démarrage, avant tout téléchargement.

**Les deux changements.**
- La recherche de mise à jour n'appelle plus `api.github.com/repos/.../releases/latest`,
  motif exact de la seconde détection. Elle suit le lien
  `github.com/<dépôt>/releases/latest`, qui redirige vers la page de la
  dernière version publiée, et lit la version dans l'adresse d'arrivée. Les
  fichiers sont à des adresses fixes à côté de l'étiquette. Les notes
  anglaises, que seule l'API donnait, voyagent désormais aussi en
  `notes.en.md`. Les versions jusqu'à la 0.7.10 continuent de lire le corps
  de la livraison par l'API, qui ne change pas.
- Les raccourcis ne sont réécrits que s'ils mènent ailleurs. Un programme
  inconnu qui réécrit à chaque démarrage des raccourcis vers lui-même, c'est
  ce que la détection de comportement attend d'un cheval de troie qui
  s'installe.

**Ce qu'on ne sait pas.** Kaspersky ne publie pas ses modèles : rien ne dit
que ces deux gestes suffisent. Une version d'essai envoyée au portail, dont
le bac à sable a produit les deux détections, dira si elles reviennent.
Restent comme pistes l'archive scrcpy extraite en entier (`.bat`, `.vbs`) et
le `SDL3.dll` remplacé, qui ne jouent que chez le joueur. La signature reste
la vraie réponse : SignPath demande un projet déjà connu, pas encore le cas.

**Écarté** : demander une exclusion au joueur, pour la raison déjà écrite
dans `docs/CONFIANCE.md`.

## D181 - Les outils DOFUS Touch : installer depuis le PC, ouvrir dans une fenêtre du PC

**Date** : 2026-10-11

**La demande.** Proposer DTStuff et OcrApp, deux apps de MakeInTouch qui a
donné son accord pour leurs noms et leurs icônes, aider à les installer, et les
ouvrir une fois installées. Discrètement : le premier encart coloré a été jugé
« beaucoup trop visible » à la première vue. Il est devenu un petit bouton
« Outils DOFUS Touch », en bas de l'onglet Appareils, qui ouvre un panneau vers
le haut par-dessus la liste. Le nom ne cite pas MakeInTouch : d'autres outils
pourront y entrer. Les deux questions d'aide qui occupaient ce bas d'onglet sont
passées derrière un bouton « Aide », à droite.

**L'installation passe par le Play Store, dans une fenêtre sur le PC.** Google
ne laisse rien installer par adb depuis son Store, et appuyer sur « Installer »
à la place du joueur dépend de la langue, de la mise en page et d'un téléphone
déverrouillé. DT Hub ouvre donc `market://details?id=…` sur un écran virtuel,
et le joueur clique lui-même. Trois mesures ont fixé la forme de cette fenêtre :

- sur l'écran paysage du jeu, 1920x1080, la page du Store cassait sa propre mise
  en page, le texte revenant à la ligne lettre par lettre ; en portrait,
  1080x1920 à 320 ppp, c'est la page ordinaire ;
- une fenêtre laissée au dimensionnement de scrcpy ignorait les clics jusqu'à un
  redimensionnement à la main : DT Hub la place, comme une fenêtre de jeu ;
- un seul Play Store par téléphone, donc une seule fenêtre, réutilisée pour la
  page de l'autre app. Son identité est celle du Store : deux fenêtres auraient
  porté la même, et la seconde ne faisait que ramener la première.

Le Store n'est pas arrêté avant d'ouvrir la page, ce qui annulerait un
téléchargement déjà lancé. Il l'est avec sa fenêtre, dont le titre dit de la
fermer une fois l'app installée. Laissé ouvert, il restait sur le téléphone. Plus
largement, une fenêtre passagère (le Store, DTStuff, OcrApp) arrête toujours son
app à la fermeture, même si l'option « arrêter l'app à la fermeture » est
désactivée : elle ne laisse rien derrière elle sur le téléphone. Pendant que la fenêtre est ouverte, DT Hub
regarde toutes les trois secondes si l'app est arrivée ; elle passe alors à
« Ouvrir », la fenêtre du Store se ferme, et l'app s'ouvre aussitôt dans la
sienne. La fenêtre du Store ne dit donc plus de la fermer une fois l'app
installée. Le menu des outils relit ce qui est installé à chaque ouverture : le
balayage complet est espacé, et une app désinstallée proposait encore
« Ouvrir ». Ces fenêtres sont passagères : jamais
rouvertes au lancement suivant, ni rangées avec les fenêtres de jeu, ni comptées
dans les réglages.

**L'ouverture se fait aussi dans une fenêtre sur le PC, et il a fallu la tenir
éveillée.** DTStuff y devenait noir ou se figeait en moins de deux minutes, et
ne répondait plus. L'écran virtuel a son propre groupe d'affichage
(`FLAG_OWN_DISPLAY_GROUP`), qu'Android 16 gèle une fois le téléphone en veille.
DOFUS Touch y échappe, très probablement parce qu'il demande à garder l'écran
allumé. Ce qui n'a pas suffi : l'exemption de batterie, `--screen-off-timeout`
(la fenêtre tient un peu plus, puis se fige), `input -d <écran> keyevent WAKEUP`
(il réveille l'écran du téléphone, pas l'écran virtuel). Ce qui marche, mesuré le
2026-10-11 : une touche neutre envoyée **sur l'écran virtuel lui-même**,
`input -d <écran> keyevent 0`, toutes les vingt secondes. L'app figée avait
encore le focus aux yeux du gestionnaire de fenêtres, mais le répartiteur
d'entrées ne lui en donnait aucun sur cet écran : tous les clics étaient perdus.
La touche sur l'écran virtuel a rendu le focus sur-le-champ, téléphone toujours
en veille. Envoyée sur l'écran du téléphone, elle ne faisait que retarder la
perte. Le même tour renouvelle une exemption temporaire de veille profonde, une
minute, `cmd deviceidle tempwhitelist` : DTStuff charge ses données en ligne et
rampait sans réseau. Elle expire seule, rien ne reste sur le téléphone après la
fenêtre.

Un temps, l'ouverture s'est faite sur l'écran du téléphone, en attendant mieux ;
la demande était une fenêtre sur le PC, et c'est ce qui reste.

**Écarté** : ajouter les apps comme lignes sous chaque téléphone, alors qu'elles
s'ouvrent de temps en temps et pas à chaque lancement ; un menu système Windows
pour choisir l'appareil, illisible sur le thème sombre, remplacé par un bouton
par appareil.

**La lenteur venait de l'économiseur de batterie d'HyperOS, mesuré le
2026-10-11.** Même avec la touche neutre, DTStuff ramait et perdait des clics.
Le journal du téléphone l'a montré bloqué trente secondes d'affilée (« Skipped
1866 frames »), des clics traités avec quatorze secondes de retard, alors que le
jeu tournait normalement au même moment. Le jeu était sur « Aucune restriction »
dans son économiseur de batterie, DTStuff non. Passé au même réglage, DTStuff
est devenu fluide. L'exemption posée par adb, `deviceidle whitelist`, ne suffit
pas : HyperOS lit son propre réglage, pas seulement la liste d'Android.

**L'aide vient avec le problème.** Le bouton « Aide » du bas de l'onglet
Appareils disparaît. Chaque constat de la ligne d'alerte d'un téléphone porte
l'aide qui lui répond, et la ligne gagne un lien « Aide » qui l'ouvre : la fiche
batterie de l'app que la ligne nomme, le jeu, DTStuff ou OcrApp, ou le réglage
des clics du téléphone. Rien ne s'affiche quand tout est en ordre, et une alerte
ne s'affiche que **pendant que l'app qu'elle concerne a une fenêtre ouverte** sur
ce téléphone : le jeu pour sa batterie, DTStuff ou OcrApp pour la leur, une
fenêtre quelconque pour les clics. Prévenir dès l'installation a été essayé et
abandonné le même jour : une alerte sur une app que personne n'a ouverte est du
bruit. Le cache garde désormais la liste lue sur le téléphone, non la réponse :
gardée par appareil, elle donnait à DTStuff le verdict du jeu. Il dure quinze
secondes au lieu de deux minutes, et il est vidé à chaque lancement : l'alerte
disparaît vite une fois le réglage corrigé. Les fenêtres des outils ne rappellent plus les
raccourcis des comptes dans leur titre, et celle du Store dit qu'on peut la
fermer une fois l'app installée.

## D182 - Une touche seule comme raccourci, et toujours pas la souris

**Date** : 2026-10-11

**La demande.** Un joueur voulait Tab seul pour passer d'une fenêtre à l'autre,
sans Ctrl, et le bouton de sa souris qui envoie Tab. DT Hub exigeait un
modificateur, sauf pour les touches F1 à F24.

**Ce qui change.** Une touche seule est acceptée, à l'éditeur comme à la
relecture des réglages, qui écartait jusqu'ici tout raccourci sans modificateur
et l'aurait fait disparaître au démarrage suivant. Elle n'arrive alors plus au
jeu tant qu'une fenêtre de DT Hub est au premier plan. L'éditeur ne le dit que
pour une touche qui sert à écrire, lettre, chiffre, espace, Entrée, Effacement ou
ponctuation : au clavier, DOFUS Touch sert surtout à écrire dans son chat, et rien
ne montre que Tab, les touches F ou les flèches y fassent quoi que ce soit. Un
premier message, posé sur toute touche seule, affirmait le contraire pour Tab. Rien n'est pris aux autres logiciels : les raccourcis ne sont armés
que quand une fenêtre de DT Hub est au premier plan, règle inchangée (HotkeyScope).
Restent refusées une touche de modification seule, les combinaisons que Windows
se réserve et celles d'édition.

**Ce qui ne change pas : la souris.** Un clic ne peut pas être un raccourci
Windows. Il faudrait surveiller toute la souris du système, comportement que les
antivirus classent comme espion, et DT Hub sort à peine d'une détection Kaspersky
(D180, D181). L'éditeur dit comment faire : faire envoyer une touche au bouton par
le logiciel de la souris, ce que proposent la plupart des souris de jeu, puis
choisir cette touche. C'est exactement le cas du joueur, dont le bouton envoie
déjà Tab.

## D183 - Le clic droit fait Retour dans les fenêtres de jeu

Le clic droit ne faisait rien, par crainte qu'un Retour ferme le jeu et laisse
un écran noir. Mesuré le 11/10/2026 : dans DOFUS Touch, Retour ferme
l'interface ouverte, et sans interface ouverte affiche le menu principal, sans
quitter. Les joueurs attendent ce geste, celui de scrcpy : il revient
(`--mouse-bind=b---:bhsn`). Les fenêtres des outils (DTStuff, OcrApp, Play
Store) le gardent coupé, parce qu'un Retour depuis leur premier écran les
quitte. Maj + clic droit donne toujours les quatre actions partout.

## D184 - Le panneau qui s'efface au lancement : annulé

Essayé le 11/10/2026 à la demande d'un joueur, retiré le jour même : lancer
plusieurs comptes ou outils d'affilée demandait de rouvrir le panneau à chaque
fois, et sa croix le masquait déjà. Le numéro reste pris pour que la suite des
décisions ne saute pas.

## D185 - Honor, Huawei, Dossier sécurisé et Wi-Fi muet : dire quoi faire, à qui c'est arrivé

Remontées du 11/10/2026 : beaucoup de Honor n'apparaissent pas, et un jeu rangé
dans le Dossier sécurisé de Samsung n'apparaît pas « par défaut ». Consigne de
l'utilisateur : n'afficher chaque aide que sur l'appareil concerné, adaptée à
lui, et que la personne comprenne quoi faire.

### Honor et Huawei sur le câble

Quand adb ne voit rien et que Windows ne signale aucun défaut, DT Hub lit les
appareils USB présents. Le code constructeur 339B (Honor depuis sa séparation)
ou 12D1 (Huawei, et les Honor d'avant) donne un message à étapes, dans le bloc
de liaison et dans la carte « Aucun téléphone détecté ». Il nomme « Débogage
ADB en mode Charger uniquement », option confirmée par le support Huawei
français, et seulement « si votre version le propose » chez Honor : aucune
source ne la montre sous MagicOS. Il demande un mode de transfert « de
fichiers ou de photos » : un joueur rapporte que les Honor n'offrent pas
toujours « Transfert de fichiers ». Aucun pilote Honor n'est nommé, faute d'un
paquet officiel identifié. Les autres marques ne sont pas reconnues par leur
code : celui de Samsung, 04E8, est aussi celui de ses disques SSD.

### Dossier sécurisé

Verrouillé, il refuse le shell, et le jeu disparaissait sans un mot. DT Hub
demande désormais à `dumpsys package` du profil principal, qui connaît les
installations de tous les profils, si le jeu est dans le profil 150 à 159 d'un
Samsung. Seulement alors, un avertissement commence par l'action à faire
(déverrouiller), donne le chemin du réglage « Verrouillage auto. Dossier
sécurisé » selon la version (« Sécurité et confidentialité › Autres paramètres
de sécurité » depuis Android 13, « Biométrie et sécurité » avant), et, tant que
le dossier n'a jamais été lu, ajoute que Samsung peut en bloquer l'accès : des
développeurs le rapportent depuis One UI 5. Un dossier déjà lu puis refusé est
dit verrouillé, sans cette phrase. Rien n'est vérifié sur un Samsung.

### Association sans fil sans annonce

L'association exigeait que le téléphone s'annonce sur le réseau : une box qui
filtre le multicast rendait même l'adresse tapée inutile. Tant qu'aucun téléphone
n'est repéré, un petit lien « Saisir son adresse à la main » ouvre les champs
adresse et code de l'écran d'association, et la connexion vise l'hôte associé
quand aucune annonce ne le nomme. Seulement sur demande : ouverts d'office, ces
champs encombraient une fenêtre qui marche seule pour presque tout le monde.

## D186 - Calcofus, quatrième outil, et un menu d'outils en une ligne

Demande du 11/10/2026 : ajouter calcofus.fr, dont le propriétaire a donné à
DT Hub le droit d'utiliser son nom et son logo, et simplifier le menu pour qu'il
prenne le moins de place possible. Choix de l'utilisateur sur maquettes : une
grille d'icônes, et une fenêtre étroite qui se souvient du calculateur.

### Le site

Une application Streamlit : la page n'existe qu'une fois rendue, d'où l'analyse
dans un vrai navigateur. Dix calculateurs, chacun à sa propre adresse
(`/page_invo`, `/page_bombes`...), et une mise en page qui reste lisible à
460 pixels de large. Le mode `?embed=true` de Streamlit n'enlève que le menu en
haut à droite : il n'est pas employé, la barre latérale du site sert de
navigation.

### La fenêtre

La fenêtre de la carte devient `WebToolWindow`, une par outil web, chacune avec
sa place. Calcofus s'ouvre la première fois en 480 pixels de large contre le
bord droit de l'écran, sur 85 % de sa hauteur, puis là où on l'a laissée. Il se
rouvre sur la dernière page du site affichée (`LastCalcofusUrl`), jamais sur un
lien sorti du site. Un lien vers Discord, Twitch ou une bibliothèque de stuffs
part dans le navigateur.

### Le menu

Une ligne de tuiles, icône de 32 pixels au-dessus du nom. Un clic ouvre l'outil
ou l'installe ; sous le nom, une petite ligne seulement quand le clic n'ouvrira
pas (« Installer », « Aucun appareil »). La présentation de chaque outil passe
en info-bulle. Quand l'outil vise plusieurs téléphones, leurs noms s'affichent
sous la grille après le clic, au lieu d'un bouton par téléphone sur chaque
ligne. Le bouton du menu porte les quatre icônes. Vérifié sur l'écran de
l'utilisateur : « Dofus Touch Map » passe sur deux lignes plutôt que d'être
coupé.

### Le logo

Le Tofu du logo du site, sans sa bulle, sur un carré arrondi sombre au liseré
vert olive du nom, comme les trois autres outils. Déclaré dans
THIRD-PARTY-NOTICES.md, hors licence MIT.

## D187 - La carte sans sa régie Adsterra, un bas de fenêtre, DofusBook en lien

Le 11/10/2026, l'antivirus de l'utilisateur réagit à l'ouverture de la carte.
Rendue dans un navigateur, la page charge, en plus des siens, deux hôtes de la
régie Adsterra, `highperformanceformat.com` et `topcreativeformat.com`, connue
pour ses publicités piégées que les antivirus bloquent. Sur le choix de
l'utilisateur, la fenêtre Carte les refuse avant qu'ils partent du PC (filtre
WebView2, réponse 403, une ligne au journal par refus) : sans requête, l'antivirus
n'a rien à arrêter. Le site prévoit ce cas et affiche à la place sa bannière de
don. Le navigateur, lui, montre le site tel quel. Adsterra change de domaines :
un nouvel hôte nommé par un antivirus s'ajoute à la liste.

Les fenêtres web portent en bas « Ouvrir dans le navigateur » (la page affichée),
et la carte « Faire un don », qui ouvre `https://www.dofus-touch-map.com/donation`,
le lien de sa propre bannière.

DofusBook (`https://touch.dofusbook.net/`) entre en cinquième tuile, sans
fenêtre : un clic ouvre le site dans le navigateur. Le site refuse les
navigateurs automatisés (Cloudflare) : son logo vient de son favicon, en 48
pixels, sur un carré clair, son noir ne se lisant pas sur le fond sombre des
autres.

La ligne « profil 0 · Principal » sous un compte renommé disparaît : elle
rappelait le profil Android d'origine, ce qui ne sert à rien au joueur.

## D188 - Quand adb ne voit rien, demander à Windows qui tient le débogage

Un joueur Honor, le 11/10/2026 : les deux réglages essayés, téléphone branché,
« aucun appareil détecté ». Le verdict ne disait que ce qu'adb ne voyait pas.
Trois causes restaient indiscernables : le téléphone n'offre pas son
débogage, un pilote le tient sans le rendre à adb (souvent celui d'un logiciel
du constructeur), ou le téléphone attend une autorisation.

Windows sait trancher. Chaque appareil USB déclare ses codes de classe, et
l'interface de débogage Android porte `Class_FF&SubClass_42&Prot_01`, quelle
que soit la marque. adb n'ouvre, lui, que les interfaces qu'un pilote a
déclarées sous la classe Android `F72FE0D4-CBCB-407D-8814-9ED673D0DD6B`
(ANDROID_USB_CLASS_ID dans ses sources). Une interface de débogage sans
interface Android déclarée est donc hors de portée d'adb, sans qu'aucune erreur
ne s'affiche dans Windows : verdict `AdbDriverUnusable`, avec la marche à suivre
du pilote USB de Google (« Disque fourni », `android_winusb.inf`, « Android
ADB Interface »). Le pilote manquant (code 28) reçoit les mêmes étapes, au lieu
de « installer le pilote du constructeur ».

Ce que Windows tient est écrit au journal à chaque changement, pour les seuls
téléphones et interfaces de débogage, sans numéro de série : « USB vu par
Windows : VID_339B&PID_107E&MI_01 débogage (service) ; interfaces Android : 0 ».
Le rapport « Signaler un problème » le contient, sans capture à demander.
Vérifié sur la machine de l'utilisateur : Windows 11 écrit les codes de classe
`USB\COMPAT_VID_xxxx&Class_...`, reconnus aussi.

La carte « Aucun téléphone détecté » affiche désormais le verdict dès qu'il a
quelque chose à dire, et plus seulement pour Honor et Huawei : le texte général
cachait un pilote manquant que seul l'onglet de la liaison nommait.

## D189 - Une densité au choix dans la qualité personnalisée

Demande d'un joueur le 11/10/2026 : régler le DPI de l'écran virtuel à la valeur
voulue, avec ses combinaisons 2560x1440/335, 1920x1080/251 et 1280x720/167.
Les trois donnent la même mise en page, environ 688 points de haut : c'est une
distance, un peu plus proche que « Normal » (720), déclinée selon la définition.

Les réglages fins gagnent une ligne « Densité » : « Selon la distance » par
défaut, ou un DPI tapé ou choisi, valable pour la définition max. Il est gardé en
points (`CustomQuality.LayoutHeight`), et non en DPI : une fenêtre plus petite
tourne à une définition plus basse et reçoit son propre DPI, pour la même
interface, ce que la ligne sous le champ chiffre en 1080 p et en 720 p. Un DPI
fixe aurait refait le défaut que `ZoomProfile` corrige, une interface qui change
de taille avec la fenêtre. La liste propose les quatre distances et des paliers
intermédiaires, chiffrés pour la définition max.

Priorité : la distance propre à un compte, puis cette densité, puis la distance
globale, sous laquelle une ligne dit qu'elle est remplacée. Bornes : 200 à 2000
points, et le DPI final dans celles d'Android. En passant, la relance en
définition plus basse après un refus calculait sa densité avec la distance
globale, en oubliant celle du compte : corrigé.

## D190 - Les jours de l'Almanax qui demandent d'aller ailleurs

Question d'un joueur le 11/10/2026 : certains jours, l'Almanax demande autre
chose que de parler au PNJ, faut-il l'aider ? Relevé sur le bloc Touch du
portail, les 365 jours de 2027 : **la quête d'offrande ne change jamais**,
« Récupérer N objet et rapporter l'offrande à Théodoran Ax » tous les jours.
Ce qui change tient dans le bonus, neuf jours par an :

```
06/01  quête répétable, atelier des boulangers d'Amakna
17/03  bénédiction d'Ayiri Chkofi, taverne d'Amakna
08/05  quête répétable, château d'Amakna
03/08  quête répétable, sud des portes de Bonta
12/09  quête répétable, milices de Bonta ou de Brâkmar (titre « Bonta et Brâkmar »)
03/10  quête répétable, fontaine d'Amakna
11/11  bénédiction de Miss Triste, fontaine d'Amakna
15/11  quête répétable, église en ruine d'Astrub
12/12  quête répétable, portes de Brâkmar
```

Les chasses au trésor de Méryde et les quêtes des fêtes mobiles que listent les
guides du web sont celles de DOFUS, absentes du bloc Touch.

La fenêtre affichait déjà ce texte, mais avec l'allure d'un bonus d'expérience.
Trois ajouts :

- **Ces jours-là, le bonus devient « À faire aussi aujourd'hui »**, en encadré
  d'accent. La reconnaissance tient sur six tournures, deux par langue
  (`AlmanaxReading.CallsElsewhere`) : « quête répétable », « bénédiction », et
  leurs équivalents relevés en anglais et en espagnol. Le texte reste celui du
  portail.
- **Le bonus de chaque jour au survol de sa pastille.** Il vient de la page
  « semaine » du portail, une seule page pour les sept jours suivants, lue
  dans un second lecteur de hauteur nulle : le premier navigue à chaque clic
  dans la bande, et une page interrompue par l'autre aurait dû se distinguer
  d'un vrai échec. Les jours lus remplacent le titre de la semaine par le leur.
  Il était d'abord écrit sous le numéro, sur deux lignes : à sept pastilles de
  front, presque tous les titres étaient coupés, et l'utilisateur les a fait
  retirer.
- **Un bouton « Copier » à côté de l'offrande.** Le nom de l'objet part dans le
  presse-papiers, que scrcpy synchronise avec le téléphone : Ctrl+V le colle
  dans la recherche de l'hôtel de vente.

### Deux lectures en série, sur un bouton

Choix de l'utilisateur : **les offrandes de la semaine** (les sept jours de la
bande, une ligne par jour) et **les jours d'un métier ou d'un bonus** (texte
libre, sans casse ni accents). La page semaine ne porte pas
les offrandes, et le portail n'a pas de semaine suivante (`semaine/<date>`
répond 404) : les deux lisent donc les jours un par un, sur le second lecteur.

- **Une page par seconde au plus**, même quand elle arrive plus tôt, comme
  quelqu'un qui cliquerait les jours. Mesuré : sept jours en 6 s, le jour
  courant venant de la mémoire.
- **La recherche liste tous les jours trouvés sur 60 jours**, au fil de la
  lecture : une minute la première fois, rien ensuite. Elle s'arrêtait d'abord au
  premier jour d'un mot du titre ; l'utilisateur, mineur, voulait voir tous les
  jours qui le concernent, récolte et craft.
- **Un métier se lit dans le détail du bonus, jamais dans son titre**
  (« Minerai abondant », puis « récupérées par les Mineurs »). Relevé sur 2027
  dans les trois langues : un métier de récolte est nommé une douzaine de jours
  par an, un métier de craft deux à quatre. `AlmanaxProfessions` tient les noms
  des seize métiers en français, anglais et espagnol, et ajoute les jours qui
  valent pour tout leur genre sans les nommer : tous les métiers, les artisans
  d'une zone, et pour la récolte les récolteurs et les métiers de récolte.
  « mineur » ramène ainsi 30 jours sur l'année 2027. Les pièges relevés : les
  Artisans Sombres sont des monstres (« Dark Craftsmen », « artesanos
  oscuros »), le « Blacksmith Dungeon » et la « Mazmorra de los Herreros » ne
  sont pas des bonus de forgeur, et « craftsmen » en anglais désigne aussi le
  seul jour des consommables. Les tournures générales sont donc cherchées en
  entier, jamais sur le mot seul.
- **Tout jour lu est gardé pour la séance**, comme les autres : cliquer ensuite
  sur un jour de la liste ou sur le jour trouvé ne recharge rien. Un bouton
  Arrêter interrompt la lecture.
- **Un défaut trouvé à la mesure, pas par les tests.** `AlmanaxBatch` reprenait
  son cours hors du fil de l'interface (`ConfigureAwait(false)`), et le lecteur
  de la fenêtre, appelé depuis le pool dès le deuxième jour, faisait lever
  WebView2. Les lectures factices des tests rendaient la main tout de suite et
  ne changeaient pas de fil. Un test le reproduit désormais avec un contexte de
  synchronisation qui poste sur le pool.

### Ce que ça change à D112

D112 dit « une page chargée à la demande de la personne qui l'ouvre ». Ouvrir
la fenêtre en charge maintenant deux, le jour et la semaine, et les deux
boutons en chargent jusqu'à 7 et 60, à une page par seconde. Chaque lecture
reste déclenchée par un geste de la personne, et rien n'est gardé après la
séance : c'est l'assouplissement assumé, décidé par le mainteneur le
11/10/2026.

## D191 - Le Dossier sécurisé que Samsung ferme au PC

Remontée du 11/10/2026, Galaxy S21 Ultra : le jeu est dans le Dossier sécurisé,
déverrouillé, et DT Hub ne le trouve pas, même après avoir changé de code. Le
« créez le Dossier sécurisé à la main » qu'il a lu venait du bouton « + », qui
tente de créer un profil neuf et, refusé par Samsung, ajoute le conseil de la
marque : ce n'est pas un verdict sur son dossier.

La cause la plus probable est écrite par Android lui-même : « Shell does not have
permission to access user 150 ». `UserController.handleIncomingUser` la lève
quand le profil visé porte `DISALLOW_DEBUGGING_FEATURES`, que Knox pose sur le
Dossier sécurisé. Relevée par des développeurs sur un Galaxy Z Fold5 (Android 14)
et un S24, sans réglage pour la lever côté particulier : seule une console Knox
d'entreprise touche au débogage, et pour tout le téléphone. Ce n'est pas le
verrou, donc déverrouiller n'y fait rien. **Non vérifié sur l'appareil du joueur**
au moment d'écrire : une commande de test lui a été proposée.

Ce refus est déjà au journal, avec la sortie d'Android, par le client ADB (code de
sortie 255). Ce qui manquait est de le lire : `DofusInstanceService` retient les
profils qui l'ont renvoyé, et l'avertissement du Dossier sécurisé dit alors que
Samsung interdit l'accès au PC, sans demander de déverrouiller, et propose un
profil de travail créé avec Island, voie déjà ouverte par DT Hub (profil
rattaché). Island plutôt que Shelter : il s'installe depuis le Play Store.

Le joueur a confirmé le même jour que le Dossier sécurisé ne marche pas. Le
conseil Samsung du bouton « + », qui le recommandait, envoie désormais vers
Island et un profil de travail.

## D192 - La densité qui ne s'affichait pas, et la page Adsterra bloquée par Bitdefender

Retours du 11/10/2026, au soir de la 0.8.0.

### La densité

« Le DPI ne s'affiche pas quand on le sélectionne, et ça ne semble pas
s'appliquer. » Deux défauts, mesurés avec le vrai thème dans un programme
jetable avant d'y toucher :

- Le gabarit sombre des listes (`Themes/Controls.xaml`) n'avait pas de
  `PART_EditableTextBox`. En mode éditable, WPF écrit dans cette zone et laisse
  `SelectionBoxItem` vide : la liste Densité n'affichait rien, pas même « Selon
  la distance », et on ne pouvait pas y taper. Elle est la seule liste éditable
  de l'application, mais la zone est dans le gabarit commun.
- La liaison n'envoie la valeur qu'à la perte du focus, pour ne pas réécrire un
  nombre en cours de frappe. Après un choix, le focus restait sur la liste :
  fermer le panneau d'abord perdait la valeur. Elle part maintenant aussi à la
  fermeture de la liste et sur Entrée.

Au passage, un défaut voisin : un réglage qui rouvre les fenêtres (qualité,
distance, densité, son, écran éteint, souris et clavier simulés), changé pendant
une réouverture, était ignoré sans un mot. Il est désormais toujours enregistré,
et la réouverture refaite une fois à la fin (`CoalescedRun`, testé dans Core).

### La page Adsterra

Bitdefender (« Prévention menaces en ligne ») a bloqué
`https://www.highperformanceformat.com/` comme page d'hameçonnage chez le
mainteneur, sans qu'il sache ce qui l'avait déclenchée. Ce que le journal et une
mesure établissent :

- Dans la fenêtre de la carte, le blocage tient : à chaque ouverture du jour, les
  requêtes vers les deux domaines Adsterra sont refusées avant de partir.
- Pas de préconnexion : la carte ouverte vingt secondes, aucune connexion
  n'est partie vers les adresses du domaine (dix adresses relevées, plages
  172.240, 172.255 et 23.111.84).

Restent deux chemins, que rien n'a permis de départager : le bouton « Ouvrir
dans le navigateur », qui montre le site avec ses publicités dans le
navigateur, où DT Hub ne filtre rien ; ou une fenêtre publicitaire ouverte au
clic, que DT Hub confiait au navigateur sans filtre. Le second est fermé : une
nouvelle fenêtre vers un domaine bloqué est refusée et notée au journal. Et
chaque ouverture dans le navigateur note désormais son domaine, ce qui
tranchera la prochaine fois.

### La densité n'atteignait jamais le jeu

Les deux défauts ci-dessus réparés, la densité restait sans effet. Mesuré sur le
téléphone en pilotant le vrai panneau par l'accessibilité de Windows : 128 ppp
choisis, enregistrés (`layoutHeight` 900), fenêtre rouverte, et scrcpy recevait
toujours `--new-display=…/160`. Le lanceur laisse la densité céder devant la
distance propre d'un compte, et le demandait à `GetInstanceZoomsAsync`, qui donne
à **chaque** compte sa distance effective, la commune à défaut : la clé était
toujours là, la densité toujours écartée, pour tous les comptes, depuis la 0.8.0.
Il le demande désormais à `GetAccountsWithOwnZoomAsync`, les seuls comptes qui
en ont choisi une. Remesuré : 192 ppp choisis, `--new-display=1920x1080/192`.

### Ce que fait vraiment chaque réglage, mesuré

Même méthode, sur un Xiaomi 13T en Wi-Fi, en lisant la ligne de commande de
scrcpy après chaque réouverture :

- Qualité Basse : 1280x720/160, 30 im/s, 2212K. Moyenne : 1920x1080/240, 30 im/s.
  Haute : 2560x1440/320, 60 im/s, 24330K. Personnalisée : ses propres valeurs.
- Personnalisée : définition 720 (1280x720/160), cadence 60 (`--max-fps=60`),
  finesse économe (débit 4977K vers 3318K), codec H.265, densité (corrigée).
- Distance : Proche 376 ppp, Très éloignée 154, Normale 240.
- Son : `--no-audio` laisse place à `--audio-source=playback`.
- Clavier simulé : `--keyboard=uhid`. La souris simulée ne s'affiche que si un
  téléphone a refusé la saisie, ce que le 13T ne fait pas : non mesurée.
- Écran éteint : un scrcpy sans fenêtre `--turn-screen-off` tourne, le téléphone
  est en veille ; décochée, il s'arrête. Le téléphone n'est pas rallumé.
- Taille : le cadre passe de 3540x2088 (100) à 941x626 (30), sans réouverture.
- Fermer aussi le jeu : cochée, le jeu s'arrête sur le téléphone à la fermeture
  de la fenêtre ; décochée, il continue.
- Langue : enregistrée, « La langue change au prochain démarrage », message qui
  disparaît si l'on revient au choix d'origine.
- Mise à jour automatique : observée le même jour, la 0.7.11 installée a
  téléchargé, vérifié et démarré la 0.8.0 seule.

### L'accessibilité, relevée au passage

Le même pilotage a montré ce qu'entend un lecteur d'écran : 16 boutons sans nom
dans l'onglet Appareils, 16 dans Fenêtres, et les choix des listes lus
« IntChoice { Label = 1280 x 720, Value = 720 } ».

- Les choix : `IntChoice`, `TextChoice` et `DoubleChoice` rendent leur libellé
  par `ToString`, ce que lit l'automatisation.
- Les boutons : WPF ne nomme un bouton d'après son contenu que si c'est du
  texte. Un gestionnaire de classe, posé au démarrage, nomme tout autre bouton
  d'après le texte visible de son panneau, à défaut d'après son info-bulle, lié
  pour suivre l'état. Un seul point plutôt qu'un setter par style : les icônes
  passent par une dizaine de styles et de gabarits. Sur `SizeChanged` et non
  `Loaded`, mesuré : WPF diffuse `Loaded` sans les gestionnaires de classe.
- Remesuré : 0 bouton sans nom dans Appareils et Raccourcis, 4 dans Fenêtres,
  les boutons internes du curseur et de la barre de défilement, que les
  lecteurs d'écran contournent par le contrôle lui-même.

## D193 - Une image plus nette, au double de la fenêtre

Le 11/10/2026, un joueur sur POCO Pad M1 trouvait flou le « Niveau requis :
200 » rouge de la fenêtre des sorts, alors que le texte blanc juste au-dessus
était net. Mesuré sur sa capture : le rouge a une luminance moyenne de 69, le
fond gris de 66. La forme des lettres ne passe que par la couleur, et la vidéo
H.264 ou H.265 en 4:2:0 transmet la couleur à demi-résolution. Ni le débit ni
le codec n'y changent rien, et ni scrcpy ni les encodeurs matériels Android ne
proposent le 4:4:4.

Mesuré sur le 13T Pro le 12/10/2026, page de texte rouge sur gris dans Chrome,
fenêtre 1915x800, même débit : à 2144x896, le rouge bave comme chez le joueur ;
à 3440x1440, il est aussi net que le blanc, même en 9 px. Rendue deux fois plus
grande puis réduite par le PC, la couleur arrive à la résolution de la fenêtre.

- Une case globale, « Image plus nette », décochée par défaut : `DisplayLadder.For`
  double la hauteur de la fenêtre avant de choisir le palier. Pas par compte :
  une seule case couvre le besoin.
- Le plafond du palier de qualité reste le plafond, et l'écran aussi : un palier
  continue de désigner une charge connue. En Moyenne (1080), le gain n'est que
  partiel ; il est complet en Haute ou en personnalisé.
- La densité et le débit suivent déjà la définition : l'interface du jeu garde
  sa taille, et le débit monte avec les pixels, sous le plafond du palier.
- Pas automatique : sur la tablette du joueur, l'encodeur refusait déjà une
  troisième fenêtre en 2144x896. Le repli vers 1080 puis 720 s'applique si
  l'encodeur refuse, et le gain est alors perdu sans rien casser.

Vérifié sur la version publiée en local, qualité personnalisée plafonnée à 2160,
fenêtre de 1279 de haut : `--new-display=2560x1440/320` sans la case,
`3840x2160/480` avec, et la case décochée dans le panneau rouvre la fenêtre à
2560x1440.

## D194 - Le jeu ne plafonne pas à trente-huit images

Le 13/10/2026, un joueur avec un écran à 120 Hz voyait ses personnages bouger
« à 20 images par seconde ». En qualité Moyenne, celle d'origine, DT Hub
plafonne à 30, et nulle part au-dessus de 60, y compris en personnalisé, sur la
foi de D63 : « le jeu rend trente-huit images par seconde ».

**Cette mesure était fausse.** Elle venait de `dumpsys gfxinfo`, dont le total
d'images rendues a compté jusqu'à 182 par seconde sur un écran qui en affiche
144 au plus : il compte autre chose que les images présentées. D133, qui la
confirmait vers quarante, mesurait au `--print-fps` de scrcpy sur l'écran de
connexion, et le disait, alors que scrcpy n'envoie que ce qui change.

Remesuré sur le 13T Pro, un seul compte, personnage en marche, état thermique
0, par les horodatages de présentation de SurfaceFlinger
(`dumpsys SurfaceFlinger --latency`, relu toutes les 0,4 s) recoupés avec
`--print-fps` :

| Où tourne le jeu | rendu par le jeu | reçu par le PC |
| :-- | --: | --: |
| écran du téléphone, 120 Hz | 76 à 100 | |
| écran virtuel 1920x1080, `--max-fps=120` | environ 100 | 100 à 115 |

Le débit suit la cible et ne la dépasse pas : deux comptes ouverts par DT Hub
en personnalisé à 120, 22,4 Mb/s demandés chacun, un personnage en marche,
18 à 24 Mb/s sortent du téléphone pour les deux flux réunis.

L'écran virtuel s'annonce à 60 Hz dans `dumpsys display`, mais ne bride pas.

**Ce qui change** : le palier personnalisé propose 90 et 120. Les paliers ne
bougent pas. La Moyenne à 30 tient à la chauffe mesurée le 03/10, pas aux
trente-huit. La Haute reste à 60 : à 1440p et 120, le débit calculé atteindrait
le plafond de 25 Mb/s pour tous ceux qui l'ont choisie, téléphone rapide ou
non. Le choix par compte existe déjà : un compte principal à 120, les mules
plus bas.

**Ce qui ne change pas** : le calcul du débit part de la cadence demandée, pas
de celle rendue, et n'a donc jamais reposé sur les trente-huit. Les
conclusions de D133 sur le tuyau restent vraies au plafond de 60.

Pas encore mesuré : deux comptes en marche à 120 en même temps, un téléphone
plus modeste, et l'image plus nette de D193 (2160p) à 120.

## D195 - DofusRoom, la catégorie Dofus Touch de l'Insightroom seule

Demande du 13/10/2026 : ajouter https://www.dofusroom.com/insightroom, mais
seulement sa partie Dofus Touch, intégrée comme Calcofus plutôt que dans un
navigateur. Le propriétaire du projet a le droit d'utiliser le nom et le logo
du site et de changer son affichage. Les publicités restent, à sa demande :
AdSense n'est pas la régie Adsterra que l'antivirus arrêtait sur la carte
(D192).

### Le site

L'Insightroom est un éditeur de placements de combat (cawottes, portails),
adapté de Dofus-insight. Toutes les catégories (Kolizéum, donjons, Dofus
Touch, Dofus Retro...) sont dans la page servie : changer de catégorie masque
un bloc et en montre un autre, sans requête. Une carte s'ouvre dans une
fenêtre modale sur la même adresse. Le nom « Dofus Touch » est le même en
français, en anglais et en espagnol.

### Ce que fait DT Hub

Un cinquième outil web, dans `WebToolWindow`, avec sa place
(`dofusroom`). Un script injecté à la création du document
(`DofusRoom.TouchOnlyScript`), dans le cadre principal seulement :

- trouve la catégorie par son nom, pas par son identifiant (`cat-6`) ; s'il
  ne la trouve pas, il ne touche à rien, plutôt que de laisser le joueur sur
  le Kolizéum sans menu ;
- masque la barre du site, la colonne des catégories et le pied de page, et
  donne toute la largeur aux cartes ;
- clique sur la catégorie toutes les 200 ms, 50 fois au plus, jusqu'à ce que
  son bloc s'affiche : au `load`, le site n'a pas encore branché ses clics,
  et il ne réagit qu'au troisième essai, vers 600 ms ;
- coupe ce qui dépasse en largeur (`overflow-x: hidden`) : une publicité
  AdSense pleine largeur élargissait la page à 870 pixels pour une fenêtre
  de 600, et à 1020 pour 700. La publicité reste affichée.

Au premier essai, le script plantait sans rien dire : exécuté avant que
`document.documentElement` existe, son `appendChild` échouait. Tout se fait
donc au `DOMContentLoaded`.

Toute navigation hors de `/insightroom` (profil d'un auteur, autre salle du
site, Discord) part dans le navigateur, comme pour Calcofus.

### Revenir à la liste

Remarqué par l'utilisateur : une fois dans une carte, on ne revient plus à la
liste. L'éditeur occupe toute la fenêtre et son bouton « Fermer » a une
hauteur nulle, sur le site d'origine aussi, sans DT Hub. Restaient une petite
croix grise et Échap. La croix est agrandie et passe dans l'orange du site, et
le bouton « précédent » de la souris ferme l'éditeur. Sans cela, il faisait un
retour d'historique : sans effet dans DT Hub, qui n'a qu'une page, mais il
quittait la page dans Chromium.

### Retouches après la 0.8.7

Signalé par l'utilisateur le soir même. L'outil sert à connaître les
**lignes de vue** des cartes, pas à placer cawottes et portails : la ligne de
la tuile, le site et le README le disent désormais. L'éditeur gardait ses
coins arrondis, d'où un liseré sous la barre de titre, et son corps défilait
de 12 pixels dans le vide : coins droits, défilement coupé. En bas de la
liste, deux publicités que Google n'avait pas remplies (`data-ad-status`
« unfill-optimized ») laissaient environ 340 pixels de page vide : seules
celles-là sont masquées, une publicité affichée reste.

### La fenêtre

600 pixels de large la première fois, contre le bord droit, sur 85 % de la
hauteur, puis là où on l'a laissée. Mesuré le 13/10/2026 dans Chromium :
l'éditeur prend la largeur de la fenêtre, et à 480 pixels comme Calcofus, ses
cases deviennent trop petites pour viser.

Pas de mémoire de la dernière carte : elles s'ouvrent toutes sur la même
adresse.

### Le menu

Six tuiles de 74 pixels dépassaient le panneau d'une cinquantaine de pixels
à droite, sur le jeu. Elles passent à 68 pixels, avec 2 pixels de marge
intérieure au lieu de 4. Vérifié sur capture : « Dofus Touch Map » tient
toujours sur deux lignes et « DofusRoom » sur une.

### Premier lancement

DofusRoom demande le consentement aux cookies (Google), puis affiche son
journal des modifications. Le choix est retenu dans le profil WebView2 de
DT Hub ; le journal revient à chaque mise à jour du site, comme dans un
navigateur. DT Hub ne répond pas au consentement à la place du joueur.

## D196 - Une alerte batterie se masque, appareil par appareil

Demande du 13/10/2026 : sur une Galaxy Tab, la surcouche n'a pas le réglage
de batterie du jeu, la liste d'Android reste vide alors que le jeu tourne
sans souci, et l'alerte restait affichée pour rien.

L'alerte se masque **depuis sa page d'aide seulement**, sous les étapes :
on ne la masque pas sans avoir vu où le réglage se trouverait. Elle se
masque pour un appareil et une app (`MutedBatteryAlerts`, clés
`appareil|app`) : l'alerte du jeu sur un autre téléphone, ou celle d'un
outil sur la même tablette, restent. Les deux côtés passent par la même
clé, écrite par l'aide et lue par le relevé de santé, qui ne questionne
plus le téléphone pour une alerte masquée.

L'aide générale gagne une entrée vers l'aide batterie, d'où toutes les
alertes masquées se réaffichent : ce qu'elle signalait doit rester
trouvable. Masquer et réafficher s'écrivent au journal, sans quoi un
appareil masqué se lit comme un appareil préparé si ses fenêtres se figent
plus tard.

L'alerte disparaît au relevé suivant, et non au clic.

## D197 - Le jeu prend le format de l'écran de son téléphone

Signalé le 14/10/2026 : une Galaxy Tab S10 Ultra (16:10), sur un écran de PC
en 3440x1440, montrait le jeu décalé à droite, une bande noire à gauche, son
panneau coupé. L'afficheur suivait le format de l'écran du PC, donc du 21:9.

La 0.8.9 relançait un jeu qu'Android aurait mal placé. Son rapport a montré
le contraire : plein écran, cadre égal à l'afficheur (2144x896), couche sans
transformation. C'est le jeu qui se dessine mal à ce format. Mesures :

- Tab S10 Ultra : 21:9 cassé, 16:10 (l'écran du PC portable du joueur)
  correct ; le réglage de format de Samsung n'y change rien.
- 13T Pro (2712x1220, 20:9) : 16:10 coupe le panneau ; 20:9 et 21:9 sont
  corrects, 16:9 sert tous les jours.
- Écartés sur le 13T Pro : la densité (160 ppp correct), l'écran physique
  simulé par `wm size` et `wm density` (correct).

Le jeu se dessine juste au format de l'écran de son téléphone, pas toujours à
un autre. L'afficheur prend donc ce format, lu par `wm size` (la taille
imposée l'emporte, grand côté sur petit côté), et l'écran du PC ne fait plus
que borner sa taille. La fenêtre prend le même format ; plus haute que
l'écran, c'est sa largeur qui cède. Illisible ou au-delà de 3, le format de
l'écran du PC reste, comme avant.

Le 16:10 pour tous avait été décidé, puis réfuté par l'essai sur le 13T Pro
avant publication. La relance de la 0.8.9 est retirée ; la ligne « Jeu à
l'écran » du rapport reste, c'est elle qui a tranché.

**Révisé le 14/10/2026 (0.8.11).** Le format du téléphone pour tous a coûté
le plein écran à un joueur en 19,5:9 sur un écran 16:9 : des bandes en haut
et en bas, là où le format de l'écran du PC lui allait très bien. Le format
de l'écran du PC redevient la règle, comme avant la 0.8.10. Le format du
téléphone devient un choix par compte, « Corriger un jeu décalé » dans le
menu du compte, pour les appareils qui dessinent mal le jeu au format de
l'écran, comme la Galaxy Tab S10 Ultra en 21:9. `wm size` n'est lu que pour
ces comptes. Le reste de la 0.8.10 demeure : un palier garde son nombre de
pixels, le repli encodeur tient dans 1920 de large, une fenêtre trop haute
cède sur sa largeur.

## D198 - Rééteindre l'écran que le joueur a rallumé

Signalé le 15/10/2026 : sur un Galaxy S25 Ultra, Android 16, l'écran rallumé
pour répondre à un appel ne se rendort plus, délai de 15 s ou de 5 min, tant
que DT Hub tourne. « Laisser activé » y est décoché et verrouillé par une
règle d'administration. Le 13T Pro, lui, se rendort seul au bout de son
délai, jeu en cours, appel compris : la cause n'est pas reproduite. Piste
probable : One UI laisse l'activité simulée par `--keep-active` sur l'écran
virtuel tenir aussi l'écran du téléphone éveillé, ce qu'Android 13 et plus
évite ailleurs en mettant l'écran virtuel dans son propre groupe.

Le gardien n'éteint la dalle qu'une fois. On le remplace donc sur demande,
par un lien sous le téléphone ou par Ctrl + E : il n'a pas de fenêtre à qui
envoyer son propre raccourci. Le tuer rallume l'écran, déjà allumé ; sur un
écran éteint ce serait un éclair d'une seconde, d'où l'état lu avant.

L'état vient de `dumpsys SurfaceFlinger --displays`, seules les sections
« Display » comptant (l'écran virtuel de scrcpy y figure, toujours allumé).
L'état de veille d'Android ne dit rien : la dalle est éteinte dans son dos.
Mesuré en jeu sur le 13T Pro, lu deux fois par seconde : 21,0 % d'images en
retard contre 21,4 % sans.

La ligne n'apparaît que sur un écran lu allumé dont DT Hub tient l'extinction ;
une réponse incomprise, un Android plus ancien peut-être, ne l'affiche pas.
Ctrl + E, demandé, agit aussi sur une réponse incomprise. Un bouton encadré
dans l'en-tête, puis un symbole marche/arrêt, ont été essayés et écartés :
trop larges, pas compris.

## D199 - Le catalogue lit l'API publique de papycha et la fusionne sur ce qu'il a

Le 12/10/2026, papycha.fr a fermé `wp-json/wp/v2` (401
`papycha_rest_authentication_required`). Tout le catalogue passait par là :
quêtes, pages de rubriques faites main, corps des donjons, chemins. Depuis,
un joueur installé vivait sur un cache figé et un nouveau joueur avait un
onglet Guides vide. Le site a ouvert à la place `papycha-public/v1`, sans
authentification.

Cette API est plus pauvre que ce que DT Hub construisait : 762 quêtes contre
782 (les 15 « Dévotion à… », le Foulard de Kohrog et des pages [Guide] et
[Succès] manquent), 84 lieux contre 93 (deux raids, six tanières, Dark Vlad),
pas de rubriques faites main ni de leur ordre, succès et PNJ de départ
verrouillés. Reconstruire le catalogue sur elle seule aurait retiré tout cela
à tout le monde, et la politique du site interdit de le reconstituer en
lisant ses pages.

D'où la fusion par identifiant (`QuestCatalogMerge`) : la base est le cache,
ou à défaut le catalogue du 11/10 embarqué dans l'exécutable ; l'API
rafraîchit ce qu'elle remplit (titre, adresse, niveau, départ) et ajoute ce
qui est nouveau, sans jamais retirer ni effacer une valeur par un champ vide.
Les identifiants concordent : 757 quêtes sur 762, les 84 lieux et les 22
chemins, mesuré le 17/10. Une quête nouvelle va sous une seule rubrique,
celle que ses voisines occupent : les zones de l'API ont leurs propres
identifiants (2635 pour la Cité d'Astrub) et ses rubriques ignorent celles
faites main, donc chaque quête connue des deux côtés vote, par ses
identifiants dans l'API, pour ses rubriques. Les Bellaphones vont ainsi sous
Astrub. Sans vote, la rubrique qu'elle nomme, l'enfant avant le parent ; sinon
« Autres quêtes ». Les prérequis de
la base l'emportent : ceux de l'API ne servent qu'à combler un vide, la même
quête s'écrivant des deux côtés avec ou sans point final.

La copie locale est embarquée avec l'autorisation de papycha.fr, obtenue le
17/10/2026 par l'utilisateur auprès de Sebastopolde. La date annoncée par
`/status` remplace les empreintes par catégorie : une requête, et le cache
d'un joueur qui met à jour diffère forcément, d'où une seule fusion. Huit
requêtes pour les quêtes au lieu d'une cinquantaine.

Partent avec `wp/v2` : le rangement par pages de rubriques, la carte des
succès et son script d'extraction (le catalogue embarqué porte déjà tout ce
qu'elle donnait), les analyseurs de pages, `sonde-rang`, `sonde-voisines` et
`audit-etapes.mjs`. La sonde de livraison vérifie désormais l'API publique ;
les contrôles de forme des pages de guide, qui lisaient le corps des
articles, disparaissent avec elle.

**Complété le 17/10/2026 : le rythme des quêtes répétables.** L'API donne un
champ `recurrence` (73 quotidiennes, 7 hebdomadaires, 22 répétables, 4
saisonnières sur 762). Il s'affiche en étiquette à droite de la ligne, dans la
colonne de détail jusque-là vide pour les quêtes. Une quête de la rubrique
« Quêtes répétables » (682) sans rythme dans l'API est dite « Répétable » :
95 seulement des 128 le portent. Le catalogue embarqué reçoit les rythmes du
jour et le schéma passe à 17, sans quoi un cache déjà fusionné aurait dit
toutes les quêtes « faites une fois » jusqu'au prochain changement du site.

## D200 - scrcpy 5.0.1, pour le décodage vidéo par la carte graphique

**2026-10-17 - Acceptée, mesurée sur le 13T Pro**

scrcpy 5.0 décode la vidéo sur la carte graphique du PC (D3D11VA sous
Windows), avec repli automatique sur le processeur. Mesuré en jeu, même
compte, même carte peuplée, 1080p à 30 ips, 30 s immobile :

| | scrcpy 4.1 | scrcpy 5.0.1 |
|---|---|---|
| Processeur du PC, fenêtre du jeu | 9,0 % d'un cœur | 2,4 % |
| Décodeur vidéo de la carte graphique | 0 % | 1,1 % |

Ce que la montée de version a demandé :

- **La première image.** Décodée sur la carte graphique, scrcpy écrit
  « Texture (D3D11VA): 1920x1080 » au lieu de « Texture: 1920x1080 »
  (`interop_d3d11va.c`) : sans adapter la reconnaissance, toutes les fenêtres
  auraient passé pour noires.
- **SDL 3.4.18.** Le correctif des accents en onglets est reconstruit sur la
  version que porte scrcpy 5.0.1 ; `SDL_windowsevents.c` n'a pas changé depuis
  3.4.12. Les 103 fonctions SDL qu'importe `scrcpy.exe` sont toutes exportées.
  Vérifié en jeu : `éèà?` s'écrit en mode onglets.
- **Rien d'autre.** Les sorties de `--list-encoders` et `--list-apps` sont
  identiques à la 4.1, toutes les options passées existent encore.

**Le son.** En 4.1, la capture `playback` ne prenait que l'usage « média » ;
la 5.0 les demande tous (alarme, notification, sonnerie, appel, jeu...). Une
notification envoyée pendant la capture a pourtant sonné sur le téléphone, pas
sur le PC : Android ne laisse pas tout prendre. Le son du jeu lui-même n'a pas
été écouté ce jour-là, le joueur l'ayant coupé dans le jeu ; l'usage « média »
reste dans la liste.

Écartée en même temps : arrêter les serveurs scrcpy orphelins. Tuer le client
de force arrête son serveur en moins de 4 s (mesuré sur le Mi 9T Pro), et 16
jours de journaux n'en montrent aucun resté en vie.

## D201 - Traduire dans le navigateur, et la langue choisie lue au bon endroit

**2026-10-17 - Acceptée, vérifiée dans l'application**

Papycha, lomitall.fr et Calcofus n'existent qu'en français (Papycha n'a
aucune autre version). Un bouton « Traduire » s'affiche dans la barre des
guides, des pages ouvertes depuis un guide et des outils web, seulement quand
la langue du site diffère de celle de l'application. La carte et DofusRoom,
servies dans notre langue, ne l'ont jamais.

**La langue du site est connue, pas lue dans la page.** Premier essai avec
`document.documentElement.lang` : juste pour Papycha (`fr-FR`) et lomitall.fr
(`fr`), faux pour Calcofus, en français, qui déclare `lang="en"` (vérifié le
17/10/2026) : pas de bouton en anglais, un bouton inutile en français. Les
infobulles disaient déjà « in French » de ces trois sites.

**Dans le navigateur, pas dans la fenêtre.** Le bouton ouvre
`translate.google.com/translate?sl=auto&tl=<langue>&u=<page>` dans le
navigateur du joueur. Le relais de Google dans la fenêtre (`translate.goog`)
a été écarté : il change de domaine, donc perd le cookie du suivi Papycha, les
scripts de cadrage et le filtre anti-publicité qui évite les alertes
antivirus, et Papycha a donné son accord pour son site, pas pour sa copie.
La page ne part chez Google que sur le clic du joueur.

**Il prend la place de « Ouvrir dans le navigateur ».** Les deux mènent au
navigateur ; à la demande du joueur (17/10/2026), le bouton Traduire porte
l'icône d'ouverture externe et cache celui qui ouvrirait la page non traduite.

**La langue de l'application est `Strings.Spoken`, pas `CurrentUICulture`.**
Premier essai, appli en anglais sur un Windows français : « page fr-FR,
appli fr », pas de bouton. `CurrentUICulture` retombe sur la langue de Windows
hors du contexte de démarrage (voir `App.ApplyLanguage`). Le même défaut
servait l'Almanax en français et ses jours en « sam., dim. » dans une
application en anglais : `AlmanaxWindow` et `DisplayCulture` lisent désormais
`Strings.Spoken`, et l'Almanax s'affiche en anglais (vérifié le 17/10/2026).

## D202 - Une pause avant de relancer les jeux d'une réouverture, et le son bloqué dit

**2026-10-18 - Acceptée, vérifiée sur le 13T Pro, à confirmer sur Samsung**

Un joueur sur Galaxy S25+ (4 comptes, son du jeu sur le seul compte du profil
principal) a décoché « Image plus nette » puis choisi la qualité Haute : deux
réouvertures à 6 s d'écart. Son journal dit ensuite « Le jeu ne joue plus
aucun son… 4 jeu(x), capture du son pour le PC true » : la capture tourne,
aucun lecteur du jeu n'est actif. Plus de son ni sur le PC ni sur le
téléphone, et seul un redémarrage du téléphone l'a ramené (durée d'allumage
de 1,7 j à 0 j dans son journal). Sur le 13T Pro, la même manipulation à un
puis deux comptes, à 1,5 et 4 s d'écart, garde le son.

**Chaque ouverture relance le jeu**, voulu : `am start --display` ne déplace
pas une tâche (voir le lancement dans `ScrcpySessionManager`). Une
réouverture arrête donc les jeux et les relance dans la seconde. Elle les
arrête maintenant elle-même, même « Fermer aussi le jeu » décoché (la relance
les arrêtait de toute façon), puis attend 5 s. **La pause n'est pas prouvée
suffisante** : la cause côté Samsung n'est pas trouvée.

**Le son bloqué est dit, pas réparé.** Un téléphone dont le jeu jouait juste
avant la réouverture et ne joue rien sur trois relevés (environ une minute et
demie) affiche « redémarrez le téléphone », le seul geste qui ait marché, et
le journal reçoit l'état du son du téléphone (serveurs scrcpy présents,
lecteurs et captures, coupures Android « Hardening enforcement », focus
audio) pour trouver la vraie cause à la prochaine panne. Un jeu muet par ses
options n'est jamais armé ; un jeu relancé n'est pas muet sur son écran de
connexion (lecteurs actifs en 15 s sur le 13T Pro). L'alerte ne vit que
tant qu'une fenêtre de jeu est ouverte sur le téléphone.

Écartés : un serveur scrcpy orphelin (un client tué de force en Wi-Fi n'en
laisse pas sur le 13T Pro) ; la coupure « Hardening » d'Android 16 (niveau
`partial` pour DOFUS sur le 13T Pro, et le joueur n'avait aucun lecteur
actif, pas des lecteurs coupés) ; réparer seul en relançant le jeu, qui peut
couper une partie et dont rien ne dit qu'il ramène le son.

## D203 - Une image réduite par le mode jeu Android se corrige depuis la ligne

Un joueur sur Galaxy S25 Ultra (17/10/2026) avait une seule copie du jeu
floue, sous DT Hub comme sous TabDesk : la couche du jeu portait
`toDisplayTransform={ scale x=1.3333 }`, donc un jeu dessiné à 75 % puis
agrandi. `cmd game list-modes` a donné `current mode: performance` : le mode
jeu d'Android, choisi par Game Booster, porte une réduction de résolution sur
ce téléphone. Désinstaller Gaming Hub n'y changeait rien, Game Booster et GOS
sont des services système.

**Reproduit sur le 13T Pro le 18/10/2026.** `cmd game set --downscale 0.75`
donne exactement la même échelle 1.3333 ; `cmd game mode standard` puis une
relance du jeu la fait disparaître. La forme `cmd game mode --user N standard
<paquet>` répond « Set game mode to `STANDARD` » et sort en code 255 sur un
mode ou un paquet refusé.

**Sur la ligne, pas seulement dans le bandeau.** La réduction concerne une
copie du jeu, et le bandeau s'efface au bout de deux minutes. La ligne porte
une puce « 75 % » tant que la dernière mesure trouve une réduction ; son
panneau explique, propose « Remettre le mode standard » (mode puis relance
courte, le mode ne s'appliquant qu'au démarrage) et donne la marche à suivre
sur le téléphone si l'image reste floue. La relance courte remesure la
fenêtre, sinon la puce resterait après la correction.

**Déclenché par la mesure, pas par le nom du mode.** Un mode « performance »
ne réduit pas forcément l'image sur un autre téléphone : alerter sur le nom
retirerait au joueur un mode qu'il a choisi pour rien. Le bouton n'est pas
automatique pour la même raison, et parce que la relance déconnecte le
personnage.

**Le mode se choisit aussi dans les réglages du compte**, à la demande de
l'utilisateur : les modes que le téléphone propose (`cmd game list-modes`,
sans `custom`, qui ne tient que ce que pose `cmd game set`), « Standard
(recommandé) » en tête, appliqués au prochain lancement du jeu. `list-modes`
n'accepte pas `--user` et `dumpsys game` ne dit pas le mode d'un profil :
le mode en cours n'est coché que sur le profil principal, ou quand DT Hub
l'a posé lui-même.

**« Ne plus me prévenir pour ce compte »** masque la puce et le bandeau pour
un joueur qui garde un mode performance exprès ; une case des réglages du
compte le défait.

**Standard sans effet.** Si une mesure prise en mode standard trouve encore
une réduction, elle vient d'ailleurs sur le téléphone : le panneau retire
son bouton, qui tournerait en rond, et ne garde que la marche à suivre. Le
constat repose sur le mode au moment de la mesure, pas sur le mode affiché :
choisi pendant la partie, il ne compte qu'au lancement suivant. Non vérifié
sur un téléphone : le 13T Pro ne réduit jamais en standard.

## D204 - Le maximum d'utilisateurs ne retient pas un profil rattaché

**2026-10-18 - Acceptée, déduite du code d'Android, non vérifiée sur un téléphone sans multi-utilisateur**

Ajouter un compte refusait d'emblée quand `pm get-max-users` était atteint,
profils rattachés compris. Or Android n'applique ce maximum qu'aux
utilisateurs complets : la création ne le vérifie que pour un utilisateur qui
n'est ni invité, ni démo, ni profil. Un téléphone sans multi-utilisateur, qui
annonce 1, se voyait refuser un clone qu'il aurait pris. Le Mi 9T Pro annonce
4 et tient le principal plus un profil géré, ce qui ne tranche rien.

Les vraies places restent celles de D98 et D102 : un clone et un profil
professionnel par compte principal, vérifiés après. `pm get-max-users` n'est
plus lu, et son message disparaît avec lui.

## D205 - Un compte en lancement garde son indicateur jusqu'au bout

**2026-10-18 - Acceptée, mesurée sur le Mi 9T Pro**

Signalé par l'utilisateur : l'indicateur d'un lancement s'éteignait puis
repartait. La ligne ne suivait que le verrou d'ouverture du téléphone, qu'un
lancement prend et relâche jusqu'à trois fois (sondage des encodeurs,
ouverture, écran tenu éteint). Au démarrage, à une reprise, une réouverture,
un profil ou après une fenêtre perdue, aucun bouton ne tenait la ligne entre
les trois (journal du 18/10 à 12:19 : éteint 0,6 s, rallumé 1,7 s).

Le lanceur tient désormais chaque compte du début à la fin de son lancement,
et une réouverture dès avant la fermeture de ses fenêtres, pause de D202
comprise. Mesuré sur deux réouvertures : occupé sans trou 12 s puis 9,9 s.

Les autres comptes du même téléphone suivent toujours le verrou, comme D97
l'a choisi : les tenir plus longtemps est ce que D97 a mesuré et écarté.

## D206 - Les autres comptes du téléphone ne clignotent plus pendant un lancement

**2026-10-18 - Acceptée, mesurée sur le Mi 9T Pro**

D97 fait suivre aux autres comptes d'un téléphone son verrou d'ouverture, pour
qu'ils redeviennent cliquables dès qu'il se libère. Écrite quand un lancement ne
le prenait qu'une fois. Depuis, le sondage des encodeurs et l'écran tenu éteint
le prennent aussi : occupé, libre 0,6 s, occupé, libre. Les voisins clignotaient
avec lui, pour une pause où un clic n'aurait fait qu'attendre la prise suivante.

Un verrou rendu laisse le téléphone occupé une seconde de plus à l'écran ; repris
dans ce délai, l'indicateur ne s'éteint pas. Le verrou reste seul juge de qui
passe. Coût : les voisins reviennent une seconde après la fin du lancement,
choisi par l'utilisateur contre l'option de les tenir pendant tout le lancement,
ce que D97 avait écarté. Mesuré : les deux comptes du téléphone occupés dès le
clic, libres ensemble à 4,5 s, sans trou entre les deux.

## D207 - Fermer une fenêtre de jeu à la main la retire du démarrage

**2026-10-21 - Acceptée, remplace D22 sur ce point**

D22 voulait qu'une fenêtre fermée à la main se rouvre au démarrage suivant, seul
le bouton « Fermer » retirant le compte. L'utilisateur l'a vécu comme une relance
de ce qu'il venait de fermer : la croix de la fenêtre, et celle d'un onglet, font
désormais comme ce bouton.

Une fin propre que DT Hub n'a pas demandée est la croix de la fenêtre. Un
téléphone perdu échoue au lieu de finir proprement, et le compte reste dans le
démarrage, comme le veut toujours D22. Quitter DT Hub marque toutes les sessions
arrêtées avant de fermer le cadre à onglets, et ne retire donc rien.

## D208 - Les profils de lancement deviennent des teams, le démarrage une liste

**2026-10-21 - Acceptée**

« Profil » nommait deux choses : le profil Android du téléphone (principal,
cloné, professionnel, 🔒 dans la fenêtre « + ») et l'ensemble de comptes
retenu par DT Hub. Un joueur qui lisait « Créer un profil » pouvait croire en
créer un sur son téléphone. L'ensemble s'appelle désormais une team en
français et en anglais, le mot des joueurs multicomptes, et un « equipo » en
espagnol. Le code garde `LaunchProfile`, le fichier de réglages aussi : rien à
migrer.

L'étoile qui retenait une team pour le démarrage disparaît. Un second clic la
retirait et DT Hub rouvrait alors ce qui était ouvert, ce que seule son
infobulle disait. Une liste « Au démarrage » au-dessus des teams écrit chaque
choix : « Rouvrir ce qui était ouvert », puis « Ouvrir la team « X » » pour
chacune. Elle n'apparaît qu'avec au moins une team.

## D209 - Le format du jeu suit la zone intérieure de sa fenêtre au lancement

**2026-10-21 - Implémentée, vérification sur le POCO à faire**

Sur un écran de PC 1920x1080, zone utile 1920x1050, la fenêtre du joueur
occupait 1813x1050 : conserver le 16:9 de l'écran entier après déduction du
titre et des bordures laissait une bande de bureau à droite. Le format du
téléphone déplaçait cet espace sous la fenêtre. L'utilisateur demande que le
jeu remplisse sa vraie fenêtre, en mode fenêtré.

Sans format du téléphone imposé, la fenêtre prend la part demandée de la zone
utile et l'afficheur prend le rapport de sa zone client. Le cadre se mesure
sur l'écran de destination, pour sa mise à l'échelle ; un démarrage en plein
écran prend le format de l'écran sans déduire de cadre. Définition et débit
emploient le même rapport, bornés par l'écran et la charge du palier.

Une géométrie mémorisée reste. Seule une ancienne fenêtre qui correspond
exactement à l'ajustement à toute la hauteur, au format de l'écran, s'étend à
toute la zone utile. Sa position verticale, sa hauteur, sa largeur calculée
et son inclusion dans cette zone sont vérifiées à deux pixels près. Le
rectangle choisi pour ce lancement est aussi celui de la restauration ;
sinon elle remettrait les 1813 pixels juste après le lancement. Ce remplacement
ne concerne ni les outils portrait ni un format du téléphone explicite.

La résolution reste fixe pendant la partie, comme D16/D17 l'imposent. On ne
rétablit pas `flex-display`, on ne coupe ni ne déforme l'image et on ne relance
pas un compte en cachette. Passer une fenêtre déjà ouverte en plein écran peut
donc garder des bandes si son format diffère ; démarrer en plein écran prend
bien le format de l'écran. Le nouvel ajustement s'applique à la réouverture.

Vérifications : régression 1813x1050 puis restauration et surveillance du
rapport, géométries personnalisées conservées, cadre sur le second écran,
priorité au format du téléphone, charge des paliers. Compilation et suite de
tests réussies. Le rendu du jeu sur l'appareil distant n'est pas vérifié par
ces tests et doit encore être retesté par le joueur.

## D210 - Un jeu en onglets apparaît directement dans son cadre

**2026-10-21 - Vérifiée sur les fenêtres natives, partie du joueur à retester**

Après D209, le joueur voit une grande fenêtre puis le petit cadre à onglets.
Le lancement ouvre d'abord scrcpy et le jeu, restaure la fenêtre sur le bureau,
puis seulement l'attache au cadre mémorisé. Le journal du test montre bien
3840x2160 à l'ouverture, alors que le cadre mémorisé mesure 2056x1253.

Une session destinée aux onglets démarre désormais hors écran, à taille et
définition inchangées. Dans `PrepareWindow`, avant d'ouvrir le jeu, sa fenêtre
est cachée, déplacée à sa vraie position de fenêtre indépendante, puis attachée.
Ce déplacement avant l'attache compte : le détachement restaure le rectangle
que `Dock` a mémorisé, qui ne doit jamais être celui hors écran.

Le premier cadre est transparent et absent de la barre des tâches pendant sa
restauration ; l'enfant natif reste caché aussi, car l'opacité WPF ne le cache
pas. Après la vraie mise en page de l'onglet et la seconde restauration de la
densité, le cadre ajuste et place l'enfant, puis les révèle. Une arrivée dans
un cadre déjà visible garde l'onglet sélectionné. La restauration finale des
fenêtres indépendantes ignore les enfants réellement attachés.

Une attache refusée révèle la fenêtre indépendante à sa place prévue. Un cadre
vide refusé se ferme. Une annulation après création de scrcpy arrête la session
hors écran avant de remonter, sinon son processus invisible survivrait sans
jamais atteindre la restauration finale. Deux tests échouaient sur ce dernier
cas avant la correction, pendant l'attente de l'afficheur et la préparation.

Suite : 2505 tests réussis, compilation sans avertissement. La sonde Windows,
avec le vrai `TabbedGameWindow`, le contrôleur Win32 et SDL livré, crée un
afficheur Android vide : fenêtre initiale 662x416 en (-32011,-32045), cadre
final 1200x772, enfant 1178x663 visible et attaché, détachement en (100,100).
Aucune action de jeu n'est envoyée. Le démarrage de la partie du joueur reste
à retester ; la sonde valide le cycle des fenêtres, pas le rendu de son jeu.

Rejouée avec le manifeste PerMonitorV2 de l'application, vers le second écran
à densité différente : cadre 1200x740 en (3940,571), enfant 1184x666 en
(3948,637), visible et attaché ; détachement en (100,100). Capture dans
`build/app-startup-probe-secondary.png`, non versionnée. Sans ce manifeste, les
mesures d'une sonde WPF sont virtualisées et ne prouvent pas le placement en
pixels physiques.

## D211 - Le journal parle la langue de l’interface

**2026-10-21 - Implémentée**

Le joueur demande que ses journaux suivent la langue de DT Hub. Les messages
propres à l’application sont désormais rendus en anglais, français ou espagnol,
selon la langue en vigueur dans `Strings.Spoken`. Comme l’interface, le choix
modifié dans les réglages prend effet au redémarrage. Le choix est appliqué
avant le message de démarrage et celui qui explique la langue retenue.

Les modèles français constants restent les clés stables des trois catalogues
`LogMessages*.resx`, y compris les modèles `LoggerMessage` générés. Le formateur
Serilog du fichier remplace le modèle au rendu et garde les propriétés, leur
nom et leur format, la date, le niveau, la session, la source, les identifiants
de trace et l’exception. L’événement original reste intact pour les autres
sorties. Un modèle inconnu passe tel quel. Le cache est limité aux traductions
connues, par langue et modèle. Les sorties brutes d’ADB et de scrcpy, les noms
de comptes et d’appareils ainsi que les traces d’erreur ne sont pas réécrits.

Les fragments de texte possédés par l’application sont traduits à leur point
de production, sans interpréter arbitrairement les valeurs des propriétés.
Les résumés USB utilisés pour détecter un changement et les rectangles
canoniques restent stables ; seul leur rendu destiné au journal est traduit.
Les diagnostics Android gardent leurs nombres et leurs tokens `scale=...` :
la lecture de l’agrandissement ne dépend pas de la langue des libellés.

Serilog 4.3.0 était déjà une dépendance de l’application ; Infrastructure le
référence explicitement pour porter le formateur. Core ne dépend toujours
que de la bibliothèque standard. Les marqueurs de niveau et de session
restent compatibles avec `LogDigest` et les rapports qui reprennent le journal.

Les tests vérifient les trois langues, la couverture des modèles dans les
sources, y compris les chaînes concaténées, la parité des paramètres et des
formats, le changement de langue avec cache, les détails et valeurs brutes
ainsi que la conservation des traces et identifiants.

Vérification : 2521 tests réussis, publication Release sans avertissement.
L’exécutable publié a été lancé avec son réglage anglais existant sur Windows
français : le démarrage et les lignes suivantes sont en anglais, sans erreur
ni avertissement dans la session observée. Capture du configurateur vérifiée,
non versionnée. Les rendus français et espagnol ainsi que les 233 entrées de
chaque catalogue sont vérifiés par les tests.

## D212 - Les noms du jeu sont lus chez le joueur, rien n'est embarqué

**2026-10-21 - Acceptée**

La fenêtre des guides affiche les noms et les étapes officiels de DOFUS Touch.
AGENTS.md interdit d'embarquer un fichier de données extrait du jeu d'Ankama ;
sa seule exception est de citer des titres de quêtes et de succès pour le
catalogue de Papycha. Les noms du jeu dans trois langues, avec leurs étapes,
sortent de cette exception.

Le précédent est l'Almanax : lu à l'exécution sur krosmoz.com, rien d'embarqué.
Même choix ici, recommandé par Claude et accepté par l'utilisateur le
2026-10-21. Les noms des quêtes, donjons, boss, objets-clés et succès et le
niveau des quêtes sont lus dans toutes les langues ; les étapes officielles, en
anglais et en espagnol seulement, à la demande. Seul `assets/dofus-touch-ids.json`
est embarqué : l'appariement par DT Hub des identifiants de Papycha avec ceux du
jeu, sans aucun texte du jeu. `build/touch-ids/touch_ids.py` le régénère, depuis
une connexion domestique, avant une version.

Le serveur de données refuse qui lui demande trop : le 2026-10-21, environ 30 Mo
téléchargés en quelques minutes ont fait refuser l'IP du domicile (403 sur tous
les chemins, hôte de connexion du jeu compris), et les adresses de VPN ou de
centre de données sont refusées d'emblée. D'où le budget : les identifiants
seulement, une classe à la fois, une poignée de requêtes par langue, un cache de
7 jours, et jamais un ensemble d'identifiants vide. Coût : sans réponse du
serveur, la fenêtre garde les titres français de Papycha.

## D213 - Un jeu muet sur le téléphone est dit au joueur, avec l'état du son

**2026-10-22 - Acceptée, complète D202**

Un joueur sur Samsung n'avait plus de son sur ses deux comptes. Relancer DT Hub
ne changeait rien, seul un redémarrage du téléphone le ramenait. Son journal ne
disait qu'une chose : deux jeux ouverts, la capture pour le PC en marche, et pas
une piste active du jeu. Le même soir, sur le 13T Pro, un volume média coupé à 0
n'empêchait pas le son d'arriver au PC : la capture se fait avant le volume, la
piste n'est donc pas là.

D202 ne prenait l'état du son qu'après une réouverture, et n'en disait rien au
joueur ailleurs. Désormais, dès que le jeu reste muet trois relevés de suite,
le journal reçoit l'état du téléphone (serveurs scrcpy, pistes et leur état,
durcissement audio d'Android, focus, flux musique). Si le son de ce téléphone
part vers le PC, le panneau dit en plus au joueur de vérifier le son dans le jeu
puis de redémarrer le téléphone. Le message s'efface dès que le jeu rejoue un son.

Coût : un joueur qui a coupé le son dans les options du jeu voit le message
alors que rien n'est en panne ; le texte lui demande d'abord de vérifier cette
option. La cause du blocage côté Samsung reste à trouver, avec ces journaux.

## D214 - La team du démarrage suit les réglages du joueur

**2026-10-22 - Acceptée, complète D208**

Un joueur a signalé qu'à chaque réouverture de DT Hub la qualité revenait à
Moyenne. La team choisie « Au démarrage » rejoue à chaque lancement les
réglages qu'elle a enregistrés (qualité, qualité personnalisée, zoom, ancrage,
taille, son vers le PC, presse-papiers), et efface donc ce que le joueur a
changé depuis qu'il l'a créée.

Désormais, quand le joueur modifie l'un de ces réglages et qu'une team est
choisie au démarrage, la même écriture met aussi à jour la copie de cette
team : le prochain lancement restitue le dernier choix. Les autres teams
gardent leurs réglages, et ouvrir une team à la main applique toujours les
siens sans toucher à celle du démarrage.

Coût : la team du démarrage dérive de ce qu'elle contenait à l'enregistrement ;
le bouton Mettre à jour reste le moyen de la figer volontairement.

## D215 - Un choix « Ne rien ouvrir » au démarrage

**2026-10-22 - Acceptée, complète D208**

Un joueur a signalé que la petite case pour ne pas lancer les comptes au
démarrage de DT Hub manquait : il trouve l'ouverture automatique trop
invasive et préfère les lancer lui-même. La liste « Au démarrage » (D208) ne
proposait que « Rouvrir ce qui était ouvert » et une ligne par team, et
n'apparaissait qu'avec au moins une team.

Désormais la liste est toujours affichée et commence par « Ne rien ouvrir »,
suivi de « Rouvrir ce qui était ouvert », puis d'une ligne « Ouvrir la team X »
par team. Ce choix est un booléen des
réglages, `OpenNothingAtStartup`, faux par défaut : un fichier ancien se charge
sans changement et rouvre comme avant. Au démarrage, DT Hub ne lance aucun jeu,
journalise le choix, et affiche le panneau comme pour tout démarrage sans
fenêtre ; les comptes gardent leur case cochée et la place de leurs fenêtres,
et le joueur les lance d'un clic. Un second lancement de
DT Hub n'ouvre pas non plus les jeux, il ramène seulement le panneau. Rien
d'autre ne change (connexion du téléphone, panneau, outils).

Choisir « Ne rien ouvrir » oublie la team du démarrage ; choisir une team ou
« Rouvrir » remet le booléen à faux. Comme il n'y a alors aucune team de
démarrage, rien ne suit les réglages du joueur (D214). Supprimer la team du
démarrage retombe sur « Rouvrir », comme avant.

Coût : un joueur qui choisit « Ne rien ouvrir » doit lancer ses comptes à la
main à chaque démarrage, c'est voulu.

## D216 - Un réglage changé ne rouvre plus les fenêtres, il attend « Rouvrir maintenant »

**2026-10-22 - Acceptée, revient sur D108, D149 et D192**

Un joueur : « dès que je change un réglage, ça déconnecte et reconnecte tous
les comptes à chaque fois ». Les réglages lus au démarrage de scrcpy (qualité,
qualité personnalisée quand elle est en vigueur, distance, image plus nette,
son vers le PC, écran du téléphone éteint, clavier et souris simulés)
fermaient et rouvraient aussitôt toutes les fenêtres de jeu ouvertes (D108,
D149 : « un réglage qui ne montre rien passe pour mort »). Or une réouverture
relance le jeu sur le téléphone, arrêt forcé puis `am start`, puisque Android
ne déplace pas une tâche vers le nouvel écran virtuel (D202) : chaque compte
était déconnecté, et deux réglages de suite le déconnectaient deux fois.

Désormais rien ne se rouvre seul, et les réglages se rangent en deux familles.

**Ce qui vit hors des fenêtres de jeu s'applique tout de suite**, sans relancer
aucun jeu :

- son vers le PC activé : chaque téléphone dont les fenêtres de jeu se sont
  toutes ouvertes sans le son reçoit aussitôt le relais sans fenêtre, celui qui
  prend déjà le relais quand la fenêtre qui portait le son se ferme. Sans cela,
  une fenêtre ouverte ensuite restait muette (le son va à la première fenêtre
  d'un téléphone) et rien ne le portait jamais ;
- son vers le PC coupé : les relais sans fenêtre s'arrêtent aussitôt, et une
  fenêtre qui le portait ne le passe plus à personne en se fermant ;
- écran du téléphone éteint, coché ou décoché : la session qui tient l'écran
  éteint, une par téléphone à côté des fenêtres, démarre ou s'arrête (l'écran
  se rallume comme avec Ctrl+E).

**Ce qui vit dans les fenêtres de jeu attend** : qualité, qualité
personnalisée, distance, image plus nette, clavier et souris simulés, et le son
coupé pour la seule fenêtre qui le porte encore. Si une telle fenêtre est
ouverte, un bandeau en haut du panneau, visible depuis tous les onglets, dit
« Ce réglage s'appliquera à la prochaine ouverture des fenêtres. » avec un
bouton « Rouvrir maintenant ». Ce bouton lance exactement la réouverture
d'avant : même regroupement des demandes (`CoalescedRun`, D192), même pause de
5 s et même surveillance du son (D202). Une fenêtre ouverte après le changement
lit déjà le nouveau réglage, le lancement relisant les réglages à chaque fois.

Le bandeau disparaît au clic, ou dès qu'aucune des fenêtres concernées ne reste
ouverte : fermée, ou rouverte à la main, qui donne une nouvelle session. L'état
vit dans `PendingReopen` (Core) ; le relais et son arrêt dans
`ScrcpySessionManager` (`CarrySoundAsync`, `SetSoundToPcAsync`, `SoundToPc`),
éprouvés par les tests. Le choix de la famille de chaque réglage est fait dans
`ConfiguratorViewModel`, que les tests n'atteignent pas : il est vérifié à la
lecture. Un réglage changé pendant une réouverture déjà lancée la relance une
fois, comme avant, puisqu'elle a pu lire l'ancien réglage.

Depuis le 2026-10-24, « Rouvrir maintenant » rouvre aussi les fenêtres
d'outils (DTStuff, OcrApp, page du Play Store), après les jeux, même appli,
même téléphone : elles lisent elles aussi la qualité, le codec, le clavier et
la souris simulés. Avant, elles étaient fermées sans revenir, et leur appli
arrêtée sur le téléphone. Le bandeau ne les compte toujours pas. Une fenêtre
d'outil ne reçoit jamais le son des jeux fermés : le relais sans fenêtre ne
part que pour un jeu resté ouvert.

Pas fait : revenir à la valeur d'origine ne fait pas disparaître le bandeau.
Le lanceur ne retient que la distance de chaque fenêtre (D149), pas les autres
réglages ; le savoir aurait demandé de les relever tous à l'ouverture. Le
réordonnancement des comptes, qui rouvre aussi les fenêtres pour l'ordre des
vignettes de la barre des tâches, n'est pas un réglage et ne montre pas le
bandeau ; il passe par la même réouverture, donc depuis le 2026-10-24 ses
fenêtres d'outils reviennent elles aussi, après les jeux, et leurs vignettes
avec elles.

Coût : un joueur qui change la qualité ne voit plus l'effet sans cliquer ;
c'est le bandeau qui empêche le réglage de paraître mort.

## D217 - DTStuff peut s'ouvrir en paysage, OcrApp reste en portrait

Les outils MakeInTouch s'ouvraient toujours sur un afficheur 1080 x 1920 à
320 ppp, pensé pour le Play Store qui cassait sa page en paysage (mesure du
10/10/2026). Le joueur voulait basculer DTStuff et OcrApp en paysage.

Mesuré le 22/10/2026 sur le 13T Pro (Android 16), chaque app ouverte par
scrcpy 5.0.1 sur un afficheur 1920 x 1080 à 320 ppp : DTStuff a une vraie mise
en page paysage (menu à gauche, outils en rangée) ; OcrApp ramène l'afficheur
en portrait dans la seconde, l'enregistrement passe de 1920 x 1080 à
1080 x 1920. Le paquet ne déclare pourtant aucun blocage d'orientation.

Décision : une icône sur la tuile DTStuff du menu des outils, à côté de la
tuile et non dedans, pour qu'un clic ne l'ouvre pas. Elle inverse un réglage
unique pour tous les téléphones (`DtStuffLandscape`, portrait par défaut) et
rouvre les fenêtres DTStuff ouvertes dans l'autre sens. La taille vient de
`PartnerApps.ToolDisplay`, qui ne passe en paysage que pour une app marquée
`CanTurn` : OcrApp et le Play Store gardent le portrait.

On rouvre plutôt que de rendre l'afficheur souple (`--flex-display`, retiré
pour le jeu en D17) : c'est le chemin d'ouverture existant, et la fenêtre
reste à une taille fixe. Coût : la fermeture d'une fenêtre d'outil arrête
toujours son app, donc DTStuff redémarre à chaque bascule, écran de
chargement compris.

Non vérifié : la bande grise d'environ 95 pixels que DTStuff laisse en bas de
son afficheur, vue en paysage, n'a pas été comparée au portrait.

## D218 - Les récompenses d'une quête sont calculées pour le niveau du personnage

**2026-10-23 - Acceptée**

Le joueur veut savoir ce que paie une quête avant de la faire, « exactement
comme le jeu » pour son personnage. Le jeu ne l'affiche que pour la quête
sélectionnée dans son journal. Même source et même règle que D212 : le serveur
de données du jeu, sans compte, rien d'embarqué, tout lu à l'exécution et gardé
7 jours dans le cache local.

Lus avec les étapes d'une quête : `optimalLevel`, `duration`, `xpRatio`,
`kamasRatio`, `kamasScaleWithPlayerLevel` et leurs lignes `QuestStepRewards`
(tranches de niveau, objets avec quantités, et les identifiants d'émotes, de
sorts, de titres, d'ornements, de compagnons et de métiers), puis les noms des
objets (`Items`). Au plus deux requêtes de plus par guide ouvert. Le nom des
autres récompenses n'est pas lu : la ligne en donne le nombre.

Formule, par étape, avec `L` le niveau, `opt` le niveau optimal, `d` la durée,
`bonus` le bonus d'XP en pourcentage / 100 :

- `fixe(x) = floor(floor(x * (100 + 2x)^2 / 20) * xpRatio) * d` : arrondi après
  le ratio d'XP, puis multiplié par la durée
- `L <= opt` : XP = `floor(fixe(L) * (1 + bonus))`
- `L > opt` : XP = `floor(floor((1 - 0,7) * fixe(opt) + 0,7 * fixe(min(L, floor(1,5 * opt)))) * (1 + bonus))`
- kamas = `floor((K^2 + 20K - 20) * kamasRatio * d)`, avec `K = L` si
  `kamasScaleWithPlayerLevel`, sinon `K = opt`

`d`, les ratios et 0,7 sont des float32 élargis en double, donc `1 - 0,7`
n'est pas exactement 0,3. Le plafond est un niveau entier (85 * 1,5 compte pour
127). La récompense d'une quête est la somme de ses étapes. Une page Papycha
appariée à plusieurs quêtes du jeu prend les étapes de la première seule (revue
du 24/10/2026) : « L'Ascension » est appariée à « L'Ascension. » et
« L'Ascension », et la somme des deux doublait son gain et son temps.

Vérifiée sur le journal du jeu le 2026-10-23, Bonus Pack (+150 %) : Cra niveau
191 sur Gare au Kailleu (11 512 kamas, 1 976 445 XP), Ça rend aimable. (4 780
kamas, 581 037 XP), La chasse de Lily (388 122), Redolphe est un vilain
grincheux (893 715), Mission Solution (12 746 430), Les rescapés du Village
Enseveli (13 258 350), Le ver de trop (2 046 765) ; Eni niveau 184 sur
Distribution de Marrons (5 541 305). Exact à l'unité sur ces huit cas, dont
trois plafonnés. Seul écart connu : Larmes fatales, 1 949 997 calculés pour 1 950 000
affichés, un arrondi interne non reproduit. Les kamas sont exacts partout.

L'Enu niveau 190 voyait 1 162 075 XP sur Ça rend aimable., le double de ce que
le Cra 191 voit sur la même quête au même plafond : un bonus propre à ce
personnage que DT Hub ne voit pas, pas une autre règle.

Le niveau vient du personnage Papycha choisi quand le suivi est lié, d'un
réglage local sinon. Une case de niveau dans la fenêtre des guides le change et,
lié, l'enregistre sur Papycha (action `papycha_tracker_character`,
`mode=save`) en renvoyant les autres champs du personnage tels que lus : un
refus laisse l'ancienne valeur. Si la page n'a pas donné le nom, le genre, la
classe ou la couleur, rien n'est envoyé et un message le dit : ces champs ne sont
jamais devinés (revue du 24/10/2026 : un champ absent devenait « male », « cra »
et vert, et l'enregistrement du niveau l'aurait écrit sur le site). Le bonus d'XP est une case « Bonus Pack » (+150 %),
décochée par défaut : DT Hub ne voit pas le Bonus Pack. Si une étape manque, que le serveur
ne répond pas ou que la quête n'est pas appariée au jeu, la ligne est masquée,
jamais devinée.


## D219 - Les quêtes rentables : gain pour l'effort, calculé chez le joueur

**2026-10-23 - Acceptée, complète D218 et D212**

Le joueur veut voir ce que paie chaque quête dans toutes les listes, repérer les
meilleures d'un coup d'oeil et obtenir un classement de ce qu'il peut faire
maintenant, séries comprises. Même règle que D212 et D218 : tout est lu chez le
joueur, rien n'est embarqué, le gain est celui de D218 pour le personnage choisi.
Si une donnée manque, le gain et la marque sont masqués, jamais devinés.

**Quête faisable.** Le personnage ne l'a ni terminée, ni bloquée, ni ignorée ;
elle n'est pas répétable (journalière, hebdomadaire, saisonnière : leur
disponibilité dépend d'un délai ou d'un événement que DT Hub ne voit pas) ; le
niveau optimal de sa première étape ne dépasse pas le niveau du personnage ; et
elle est démarrable. Démarrable veut dire en cours, ou bien, selon
`available_quests` de Papycha, qui n'est rempli que pour le personnage actif du
site :
- le site la donne : au moins une de ses quêtes précédentes est terminée, ou
  aucun prérequis ne désigne une autre quête. Le site répond du reste ; on ne
  refuse une quête qu'il donne que si rien de ce qu'elle nomme n'est fait.
  « La fatalité » demande « Cliquetis fou. (brâkmarien 1) » et « Entraînement
  avec Tarche (bontarien 1) », une quête par alignement : exiger les deux la
  rendait impossible (revue du 23/10/2026). « Tour de l'île », dont la seule
  précédente (« Accès à l'île de Pandala atteint ») n'est pas faite, reste
  refusée même si le site la donne ;
- le site ne donne rien (les autres personnages) : toutes ses quêtes
  précédentes terminées. Sans cette voie « Recommandées » et « Accessibles »
  (aujourd'hui « Faisables ») restaient vides pour eux ;
- le site en donne d'autres mais pas elle : pas démarrable, même si ses
  précédentes sont faites (revue finale du 23/10/2026).

Les quêtes précédentes sont résolues par `QuestChainIndex`
(titre, « ... atteint », succès = dernière quête du succès), la quête elle-même exclue (« L'Ascension »
se nomme elle-même) ; un prérequis qui ne désigne aucune quête (alignement, texte
libre) n'est pas vérifié. La règle est une seule fonction (`QuestProfit.Startable`),
lue aussi par le cadenas (voir plus bas), par « Faisables » (une quête que le
site donne n'y reste que si elle est démarrable) et par les « Suivantes », celles
du site comprises. Pour les « Suivantes » calculées, en plus : répétables, bloquées et
quêtes au-dessus du niveau du personnage exclues (une quête dont les objectifs ne
sont pas encore lus reste) ; la liste du site garde son ordre.

**Série.** Remplacé le 24/10/2026 (voir « Séries à voies » plus bas) : une entrée
est une quête faisable seule, et une série en donne une par chaîne et par voie,
la prochaine quête démarrable de chacune. La première version ne donnait qu'une
entrée par série, depuis sa prochaine quête faisable (revue du 23/10/2026 : une
série coupée apparaissait deux fois) ; une série linéaire coupée par une quête
bloquée ne donne toujours qu'une entrée, sa suite n'étant pas démarrable.
« Recommandées » ne montrait déjà d'une entrée que sa première quête : la suite
que l'entrée construisait est retirée, elle ne servait qu'à ce tri.

**Effort.** Remplacé par le temps estimé, en minutes : voir D221. Le plafond des
objets à 7 de la première version, puis à 40, n'existe plus.

**Score : XP et kamas ensemble.** Pas de choix entre XP et kamas : le joueur veut
savoir ce qui vaut la peine en priorité, pour l'un ou pour l'autre. Pour chaque
quête faisable au gain connu, l'XP par minute et les kamas par minute (Bonus
Pack compris) sont chacun rapportés au meilleur rapport parmi les quêtes faisables
(un côté où personne ne gagne rien vaut 0) ; le score est le plus grand des deux,
et l'infobulle dit lequel l'emporte (« surtout pour l'XP » ou « surtout pour les
kamas », l'XP en cas d'égalité). Une quête qui ne donne ni XP ni kamas n'est pas
classée. Une série fait de même avec la somme des gains de ses quêtes restantes
divisée par la somme de leurs minutes, rapportée aux mêmes maxima des quêtes. Ce
score combiné ne sert plus qu'aux marques de priorité des autres listes : le
classement de « Recommandées » est celui des deux listes courtes ci-dessous. Les
raisons affichées sont les trois plus longues, par genre (boss, combats, objets,
âmes, fabrication, trajet, dialogues, tâche vague). Ces valeurs sont des choix de
Claude, réglables.

**Paliers.** Parmi les quêtes faisables classées par score : les 10 % de tête
(au moins une) au palier 3, les 15 % suivants au 2, les 25 % suivants au 1, le
reste sans marque, sur le score combiné : la meilleure quête en XP et la meilleure
en kamas valent toutes deux 1. Une quête que les listes courtes écartent (plus de
120 minutes, trousseau, plus de 5 âmes) ne porte pas de marque et ne compte pas
dans les parts : « L'éternelle moisson », 579 âmes, portait une flamme (revue
du 23/10/2026). Une quête incertaine (en cours, plus bas) non plus : elle prenait
une place de palier sans montrer de marque (revue du 24/10/2026). Ces marques
sont celles des autres listes ; les
lignes de « Recommandées » n'en portent pas (voir plus bas).

**Deux listes courtes.** « Recommandées » n'est plus une liste unique sur le
score combiné mais deux, une par onglet (voir « Barre de Recommandées » plus bas),
« XP » et « Kamas », 20 lignes au plus
chacune (8 dans la première version : les listes restaient presque vides, revue
du 23/10/2026), chaque côté classé sur son propre rapport par minute (une ligne peut
être dans les deux). Cette valeur ne dépend que de la ligne : classer sur le score
combiné faisait changer l'ordre à chaque affichage, parce que le meilleur rapport
de chaque côté, qui sert de diviseur, bougeait avec l'ensemble des quêtes
faisables (une quête finie en entre-temps réordonnait des lignes inchangées).
Égalités : ordre du catalogue, puis identifiant de la quête. Une ligne de plus de
120 minutes n'y entre que pour compléter à 10 une liste qui en aurait moins,
après ses propres lignes, les meilleures d'abord (son temps affiché le dit).
Exclus des listes courtes : un côté sans gain, une quête
« trousseau » (objectif texte contenant trousseau, keyring ou llavero), une quête
de plus de 5 âmes. Les listes courtes ne montrent que des quêtes seules : d'une
série, la prochaine quête faisable de chaque chaîne et de chaque voie (décision
du 24/10/2026), chacune sur sa propre ligne. Revue du 23/10/2026 : une suite de 4 quêtes de la série
« Agriculture et Alchimie » y figurait comme une seule ligne de moins d'une heure,
alors que chacune demande de récolter des dizaines d'objets ; la coupe des séries
à 4 quêtes est retirée avec les lignes de série. Les
lignes de « Recommandées » ne portent pas de marque : l'ordre et le titre de la
liste la disent déjà, et les paliers du score combiné contredisaient l'ordre.
Un donjon n'y entre que s'il termine au moins deux quêtes faisables où il est
tout ce qu'il y a à faire (D220).
Avec au moins deux personnages reliés, un bouton « Moi » / « Équipe » (D220)
bascule sur les mêmes listes pour l'équipe.

**Lecture en masse et pauses.** Les étapes, objectifs et récompenses d'étapes de
toutes les quêtes appariées sont lus en trois requêtes (`QuestSteps`,
`QuestObjectives`, `QuestStepRewards`), plus une quatrième pour les textes des
objectifs libres (D220), espacées d'au moins 60 s, en arrière-plan,
une seule lecture à la fois, et gardés 7 jours avec les noms, par langue. La
première attend aussi 60 s après une lecture des noms : les deux expirent
ensemble, et `QuestSteps` partait dans la même seconde que leurs cinq requêtes
(revue du 24/10/2026). Après un
refus du serveur, aucune nouvelle lecture en masse pendant 6 h dans la session (le
délai est gardé en mémoire), et aucune lecture des noms, que chaque affichage de la
fenêtre redemandait, pendant 10 min : un réseau coupé au lancement ne doit pas
priver toute la session des noms. On garde les données de
la semaine précédente plutôt que rien. Ce qui n'est pas lu : la progression dans
une quête (étape en cours, objectifs faits), que seul le jeu montre, et les
monstres (environ 30 Ko chacun, trop lourd pour toutes les quêtes).

**Affichage.** Deux colonnes de gain à droite de chaque ligne de quête, l'XP en
bleu puis les kamas en or (chacune vide quand la quête n'en donne pas : 61
quêtes du jeu, primes « On recherche… » ou étoiles de Nowel, ont un ratio d'XP
nul, aucun « 0 » n'est affiché ; leur survol reste), une icône cadeau quand la quête donne
des objets ou d'autres récompenses à ce niveau (survol : une ligne par
récompense), le nom de la zone en suffixe gris après le titre dans
« Recommandées », suivi pour une quête de série du nom de la série et de sa place
dans l'ordre de jeu, comptée le long de sa voie dans une série à voies
(« · Agriculture ou alchimie 2/11 », voir « Séries à voies ») (le regroupement « Par
zone » prévu n'existe pas : il aurait cassé l'ordre des deux listes), une marque à
trois paliers (flamme pleine, flamme creuse, point), une vue « Quêtes
recommandées » (deux listes courtes en onglets, voir plus haut) ouverte par un bouton « Recommandées » de la barre du haut, à côté
de « Faisables » (seule entrée : la branche des zones est
retirée ; pressé de nouveau, il rend la section ou le guide quitté, Retour
rend la section quittée, liste ouverte ; non relié, une ligne dit de relier le suivi Papycha), et les cases de niveau et de Bonus Pack dans toutes
les vues de la fenêtre des guides, juste après le personnage, sur sa ligne quand
la place le permet et dessous sinon : son niveau se change là où on le lit, et relié, il est enregistré sur
Papycha puis affiché dans la liste des personnages.

**Icônes serrées.** Sur une ligne de quête, les icônes de droite (rythme, statut,
priorité, cadenas, cadeau) ne gardent plus de place vide : absentes, elles sont repliées et
les présentes se serrent à droite, 3 px d'écart (4 avant le 24/10/2026, plus bas). L'utilisateur préfère une ligne
sans trous à des colonnes d'icônes droites. Ordre du 24/10/2026 (« c'est pas mieux
de mettre à droite celles qui sont toujours ou le plus présentes dans les listes ? ») :
la plus fréquente contre le temps, la plus rare à gauche. Le cadeau d'abord
(386 quêtes sur 787 dans le cache du joueur, dans toutes les listes), puis le
cadenas (623 quêtes ont des prérequis, mais relié il ne se montre que s'ils
manquent, et jamais dans « Recommandées »), la marque de priorité, le statut et le
rythme. Le temps, l'XP et les kamas gardent des colonnes, des nombres doivent
s'aligner ; depuis le même jour (« plus fit en largeur »), chacune n'est large que
de la plus longue valeur de la liste affichée (mesurée dans la police de la liste,
chiffres comptés comme des zéros, partagée par toutes les lignes), 6 px entre
elles, et une colonne que personne ne remplit ne prend pas de place. Même règle
sur les donjons, raids et antres jusqu'au 24/10/2026 (voir « Ligne de donjon
réduite » dans D220) : la pierre d'âme seule dit
la taille (le mot passe dans l'infobulle), et les colonnes fixes, gardées à cause
de la virtualisation, sont réduites à leur contenu (18, 60 et 19 px au lieu de
90, 66 et 26). La taille garde la majuscule de l'API (« Gigantesque ») : c'est le
mot de l'infobulle, et les pierres attendent les quatre mots tels que l'API les
écrit (« Petite », « Moyenne », « Grande », « Gigantesque ») ; une autre casse
n'affichait aucune pierre.

**Droite des lignes revue.** Demande du 24/10/2026, sur une capture de la liste des
guides : « on peut réduire les espaces que ce soit plus clean ici ? revois un peu
ces lignes ». Chaque signe (cadeau, priorité, rythme, statut, cadenas) occupe un
carré de 15 px, la taille de dessin du rythme et du cadenas (les autres, dessinés
sur 12, y sont centrés), à 3 px les uns des autres, du temps et de la colonne
d'XP ; le cadenas, bouton d'icône de 24 px de haut, grandissait la ligne. Les
gains gardent leurs colonnes alignées à droite, en chiffres tabulaires, 4 px entre
elles. Largeurs, en Segoe UI à 11 px (chiffre environ 6 px, M 9,4, k 5,4, espace
2,9, virgule 2,5, glyphe 10 + 2) : XP 54 pour « 999,9 M » (51), kamas 46 pour « 12,5 M » d'une suite de série
(45), passé à 48 le même jour pour « ≤ 999 k » d'une quête en cours (48, plus
bas) ; « ≤ 99,9 M » tient dans les 54 de l'XP (54). Une ligne sans gain garde les colonnes vides (cachées, pas repliées), donc
ses temps et signes finissent au même endroit que les autres. À 440 px de
fenêtre, la partie fixe de droite fait au plus environ 250 px (temps 40, cinq
signes 90, gains 107), le titre garde le reste.

**Cadenas.** Revue du 23/10/2026 : « Terre à terre », recommandée, portait le
cadenas avec « Tour de l'île » au survol, et l'utilisateur l'a crue non faisable ;
elle était en cours. Le cadenas disait seulement « a des prérequis ». Avec le suivi
relié, il dit maintenant leur état pour le personnage choisi : rempli quand la
quête est démarrable (la règle ci-dessus, même fonction), en cours ou terminée ; il
n'est alors plus affiché du tout (demande du 24/10/2026 : « on s'en fout des
prérequis déjà remplis, masque le cadenas si c'est déjà rempli »). Sinon il reste fermé, en jaune d'avertissement, et son survol coche ceux
qui sont faits et met une croix devant ceux qui manquent. Un prérequis qui ne
désigne pas d'autre quête (objet, alignement, texte libre, la quête elle-même)
garde sa puce, sans marque ; une quête dont aucun prérequis ne désigne une autre
quête, ni commencée ni terminée, garde le cadenas neutre (revue du 23/10/2026 : il
s'ouvrait en gris sans rien vérifier). Non relié, le cadenas reste le cadenas
neutre d'avant. Le clic ouvre toujours la liste dont les quêtes se suivent. Une
ligne de « Recommandées », vue d'équipe comprise, n'a jamais un cadenas fermé : un
test le vérifie. Elle n'en a plus aucun depuis le 24/10/2026 (captures de
l'utilisateur : « ça rajoute des espaces entre les lignes pour rien ») : chaque
ligne y est démarrable pour ses personnages, elle est donc marquée prérequis
remplis, ce qui masque le cadenas. Avant, dans la vue d'équipe, une ligne que le
personnage choisi ne partageait pas gardait le cadenas neutre, et décocher un
personnage en ajoutait. Le cadenas grandissait aussi la ligne : bouton d'icône de
24 px de haut contre 15 pour les autres signes ; il fait maintenant 15 px, dans
toutes les listes, et une ligne avec ou sans lui a la même hauteur.

**Barre de « Recommandées ».** Demande du 24/10/2026, sur la première version
(deux listes l'une sous l'autre et quatre filtres, « En cours », « À commencer »,
« Avec donjon », « Sans donjon ») : « je capte pas ce que tu as fait, je voudrais
1 onglet xp 1 onglet kamas. Je veux un bouton donjon inclus pas 2. Je veux pas de
en cours ou à commencer. Je veux juste un bouton pour afficher les quêtes qui ont
un prérequis ou pas, donc par défaut c'est pas affiché. » Sous le fil d'Ariane,
suivi relié, une ligne grise dit comment la liste est classée (« Classées par gain
par minute estimé, à votre niveau. », ou « additionné sur l'équipe » dans la vue
d'équipe ; demande du même jour : « mets une petite explication de comment sont
recommandées les quêtes »), avec un rond « i » dont le survol donne le détail
(placé juste après le titre « Quêtes recommandées », sur la ligne du fil d'Ariane,
demande du 24/10/2026 : « la bulle info, mets-la à droite de « Quêtes
recommandées », sur la même ligne » ; au bout de la ligne grise, il tombait sous
« Moi » / « Équipe » et la croix de fermeture) :
quêtes démarrables (niveau, précédentes faites, ou en cours), rapport par minute
selon l'onglet et temps estimé par DT Hub, une quête par série, ni trousseau ni
plus de 5 âmes, une quête de plus de 2 h seulement pour compléter une liste de
moins de 10, donjon dès 2 quêtes (pas de donjon en équipe), gains au niveau, Bonus
Pack compris. Dessous, une seule rangée : deux onglets « XP » et « Kamas » avec
les icônes des colonnes de gain (l'étoile bleue, la pièce dorée), du style de
« Moi » / « Équipe », un seul actif, XP par défaut ; seule la liste de l'onglet
s'affiche, avec les mêmes règles, et ses titres « Pour l'XP » / « Pour les kamas »
sont retirés, l'onglet le dit. Puis deux boutons :
- « Donjons inclus », actif par défaut. Éteint, ni ligne de donjon ni quête « avec
  donjon » : un objectif est une course de donjon selon la règle de la carte de
  sortie de D221, ou un objectif nomme un donjon du jeu comme pour les lignes de
  donjon (D220), la même source que ces lignes (revue du 23/10/2026) ;
- « Avec prérequis », éteint par défaut, retiré le 24/10/2026 (plus bas). Une
  quête a un prérequis quand l'un de
  ses prérequis ne désigne pas, par `QuestChainIndex`, une quête terminée par le
  personnage choisi (dans la vue d'équipe, par chacun des personnages de la
  ligne) : créneau horaire, alignement, objet, succès, texte libre, ou quête
  précédente pas encore faite. Une précédente terminée n'en est pas un, sinon
  toute suite de série disparaîtrait ; la quête qui se nomme elle-même est
  ignorée (`QuestProfit.HasPrerequisite`, testée). Éteint, ces quêtes sont
  masquées, et une ligne de donjon dont toutes les quêtes qu'elle fait avancer le
  sont aussi. « Blessure de chasse » (« Être dans les créneaux horaires ») est
  masquée par défaut, « Qu'est ce qu'on a fait des tuyaux ? 5/6 », dont la
  précédente est faite, reste.
« Moi » / « Équipe » reste à droite du fil d'Ariane. La rangée passe à la ligne
quand la fenêtre est trop étroite (440 px au plus juste), rien n'est coupé. Les
boutons agissent avant les listes courtes : la liste garde ses 20 lignes.
L'onglet et les deux boutons sont retenus dans les réglages ; les clés des quatre
anciens filtres sont simplement ignorées à la lecture d'un ancien fichier.

**Plus de bouton « Avec prérequis ».** Demande du 24/10/2026 : « vire carrément
'Avec prérequis' et n'affiche pas de quêtes non faisables directement ». Le bouton
est retiré, et « Recommandées » fait toujours ce qu'il faisait éteint : une quête
avec un prérequis (`QuestProfit.HasPrerequisite`, gardée et testée) n'y apparaît
jamais, en mode « Quêtes » comme en vue d'équipe ; en mode « Succès », la suite
la saute (règle C de « Séries à voies » ; elle s'arrêtait avant elle, et une
série dont la première quête en avait un n'avait pas de ligne) ; une ligne de donjon ne compte plus ces quêtes, ni pour son gain ni pour
les deux quêtes qu'il lui faut, et la valeur des donjons des listes du guide non
plus (la même valeur). Seul « Donjons inclus » reste à côté des onglets. La clé
`profitWithPrerequisites` d'un ancien fichier de réglages est ignorée à la
lecture, comme les quatre anciens filtres.

**Mode « Succès ».** Demande du 24/10/2026 : « tu n'affiches plus quand il y a
plusieurs quêtes ? genre un succès, rajoute un autre mode qui serait succès, genre
suite de quêtes rentable xp ou kamas ». En tête de la rangée de la barre, deux
boutons « Quêtes » / « Succès », du style de « Moi » / « Équipe », retenus dans les
réglages, « Quêtes » par défaut : c'est la liste décrite plus haut, une quête par
chaîne et par voie d'une série (une par série avant le 24/10/2026). « Succès » liste les séries (les quêtes d'un même succès, dans l'ordre de
jeu de `QuestPlayOrder`), une ligne par série. Sa suite part de la prochaine
quête faisable de la série pour le personnage (la même règle que la quête seule :
démarrable ou en cours), puis prend les quêtes suivantes ni terminées ni ignorées,
dans l'ordre de jeu, et saute (règle C plus bas ; elle s'arrêtait avant) chaque
quête qui est répétable, écartée (règle A), bloquée,
sans données ou sans gain calculable, au-dessus du niveau du personnage (niveau
optimal de sa première étape), écartée des listes courtes (trousseau, plus de 5
âmes), avec un donjon quand « Donjons inclus » est éteint (même règle que le
filtre : course de donjon ou donjon nommé), ou avec un prérequis
(`QuestProfit.HasPrerequisite`), une quête
précédente de la suite comptant comme faite. Une série dont aucune quête ne passe
n'a pas de ligne ; une série à voies en a une par voie tant que le joueur n'en a
pris aucune (règle D). Seules
les suites d'au moins 2 quêtes restent (une suite d'une quête est déjà dans
« Quêtes »). Gain : la somme des quêtes de la suite au niveau du personnage, Bonus
Pack compris ; temps : la somme de leurs temps estimés (D221). Classement sur le
côté de l'onglet par minute, égalités comme ailleurs (ordre du catalogue, puis
identifiant), 20 lignes au plus, sans la limite de 2 h ni de complément : une
suite prend la soirée qu'elle prend, son temps le dit. Pas de ligne de donjon dans
ce mode. La ligne porte le nom du succès, en suffixe gris « · voie En semant, se ment »
tant que la voie n'est pas prise, puis « · Zone · 3 quêtes (2-4/11) » (places le
long de la voie, puis sa taille), le temps, le cadeau si une des
quêtes donne d'autres récompenses, et les deux colonnes de gain ; le survol du gain
donne chaque quête avec son XP, ses kamas et son temps. Le clic ouvre le guide de
la première quête de la suite. En vue « Équipe » : la suite de chaque personnage
coché, à son niveau ; une série, et sa voie dans une série à voies (deux
personnages sur deux voies d'« Agriculture ou alchimie » ne font pas la même
suite), reste si au moins 2 personnages en ont une suite d'au moins 2 quêtes ; gains additionnés, temps de la plus longue suite (dont la
ligne montre les quêtes), « n persos » comme les autres lignes d'équipe ; le
survol donne les quêtes avec leur seul temps, leurs gains différant d'un
personnage à l'autre (`QuestProfit.Runs`, `QuestPlanning.TeamRuns`, testées). La
ligne d'explication dit désormais le côté de l'onglet (« Classées par XP gagnée
par minute estimée » ou « par kamas gagnés par minute estimée »), et son
infobulle ajoute « Succès : la suite d'une série à partir de la prochaine quête
faisable, gains et temps additionnés. »

**Bulle d'info raccourcie.** Demande du 24/10/2026 : « simplifie la bulle
d'info ». Le détail ci-dessus (démarrables, trousseau, âmes, 2 h, Bonus Pack...)
est remplacé par quatre lignes : « Quêtes faisables maintenant, classées par gain
par minute. / Temps estimé par DT Hub, gains à votre niveau. / Quêtes : la
prochaine de chaque série. Succès : la suite de la série. / Donjon : proposé s'il
termine au moins 2 quêtes. » En vue d'équipe, la deuxième ligne dit « gains
additionnés sur les persos cochés », la ligne du donjon devient « Pas de donjon
en équipe. » (il n'y en a pas, D220 : la phrase demandée aurait été fausse) et une
dernière ligne s'ajoute : « Équipe : quêtes faisables par au moins 2 persos
cochés. » Chaque phrase reste vraie après la règle des donjons du même jour (ils
ne comptent que les quêtes qu'ils terminent) et le retrait d'« Avec prérequis ».
Depuis les séries à voies (plus bas), la troisième ligne dit « Quêtes : la
prochaine de chaque chaîne d'une série. Succès : la suite de la série, une par
voie. », et les infobulles des boutons « Quêtes » et « Succès » le disent aussi.

**Rythme au survol.** Demande du 24/10/2026, acceptée : sur chaque ligne de
« Recommandées » (modes « Quêtes » et « Succès », vue d'équipe et lignes de
donjon comprises), l'infobulle du gain finit par le rythme sur lequel la liste
classe, une ligne pour les deux côtés : « ✦ 1,2 M XP/min · ◎ 2,8 k kamas/min »,
gain de la ligne divisé par son temps estimé, écrit comme les colonnes mais avec une
décimale en milliers (2 800 donne « 2,8 k », pour lire 2,8 et 2,4 à part). Sans temps connu, la ligne n'est pas ajoutée. Rien de plus
sur la ligne elle-même (`QuestGainText.Rate`, testée).

**Quêtes en cours : des maximums.** Demande du 24/10/2026 : « possiblement j'en
ai déjà fait dedans mais tu le sais pas... affiche quelque chose de juste ».
Papycha ne donne qu'un statut par quête, jamais l'étape : pour une quête en
cours, DT Hub compte toutes ses étapes et tous ses objectifs, déjà faits ou non.
Une quête est incertaine pour un personnage quand elle est en cours chez lui et a
plus d'une étape ou plus d'un objectif en tout (`QuestProfit.IsUncertain`,
testée) ; en cours avec un seul objectif, ce qui reste est connu. Dans toutes les
listes, ses colonnes d'XP et de kamas et son temps commencent par « ≤ »
(« ≤ 13,3 M », « ≤ 34 min », le « ≈ » du temps remplacé), l'infobulle du gain
commence par « Quête en cours : DT Hub ne sait pas quelles étapes sont déjà
faites, gains et temps sont des maximums. », et elle n'a pas de marque de
priorité. « Recommandées » l'écarte : en mode « Quêtes » ; en vue d'équipe pour
le personnage chez qui elle est incertaine, qui sort de la ligne et de sa somme
(la ligne reste si deux autres personnages la partagent ; décision du même jour,
la première version la retirait dès qu'un personnage du compte l'avait en
cours) ; en mode « Succès », elle n'entre
dans aucune suite, en tête ou plus loin (elle est sautée, ses suivantes avec elle,
depuis le 24/10/2026 ; avant, une série dont elle était la première quête n'avait
pas de ligne, et plus loin elle comptait en plein) ; et elle ne compte
jamais pour un donjon. La bulle d'info n'en dit rien : « faisables maintenant »
reste vrai, ces quêtes sont seulement retirées.

**Filtre « Faisables ».** Demande du 24/10/2026 : « possible tu mets un seul
bouton qui regroupe tout qui met juste les quêtes faisables ». Les deux filtres de
la barre de la liste, « À faire » (sans les terminées ni les ignorées) et
« Accessibles » (démarrables maintenant), deviennent un seul bouton, « Faisables »,
qui fait les deux à la fois : ni terminée ni ignorée, et démarrable (la liste du
site pour son personnage actif, `QuestProfit.Startable` ; sans elle, toutes les
règles de quête faisable sauf le gain, `QuestProfit.IsDoable`), ou en cours. Une
quête bloquée reste affichée (précision du même jour : le joueur veut encore la
voir) : pour ces règles elle compte comme non commencée (`QuestTracking.Doable`,
testée). Audit visuel du même jour : « Manuscrit de Terra Cogita », « L'éternelle
moisson » ou « L'heure c'est l'heure » (« Être dans les créneaux horaires »)
restaient listées ; l'utilisateur ne veut que ce qui se fait tout de suite. Une
quête liée à un créneau horaire ou à une date (`QuestProfit.HasPrerequisite`,
comme dans « Recommandées ») sort donc aussi de « Faisables », sauf en cours ; la
bulle du bouton le dit. Non relié, rien n'est filtré, comme avant.

**Seuls l'horaire et la date cachent une quête.** Revue du 24/10/2026 : le premier
filtre écartait toute quête dont un prérequis ne désigne aucune quête, soit 158
quêtes sur 787 du cache du joueur, les 15 « Dévotion à … » (« Accès à Astrub
atteint ») comprises, alors que le site les donne faisables. Décision de
l'utilisateur, le même jour : « Faisables » et « Recommandées » ne cachent qu'une
quête dont une condition est un créneau horaire ou une date. L'accès à une zone
(Astrub, Pandala, Frigost 3…), un métier, un niveau, un alignement, un objet, une
quête ou un succès absent du catalogue ne cachent rien : la quête reste, et le
cadenas le signale comme avant. La règle (`QuestProfit.IsTimeBound`, testée) lit
le texte français normalisé : « horaire(s) », « période », une heure (« 19h ») ou
« être le » suivi d'un jour. Elle prend exactement les onze textes du catalogue et
du cache du 24/10/2026, sur 13 quêtes : les créneaux (« Être dans les créneaux
horaires » et ses variantes, « Être dans le créneau horaire », « Entre 19h et
20h59 », « Contraintes horaires : être un mercredi de 21h à 22h… »), les dates
(« Être le 3 Août », « Être le 8 Mai ») et les périodes (« Être dans la période de
la Saint Ballotin. », « période de Pwak », la « période estivale » de
l'anniversaire). « Avoir visité l'ile de Nowel au moins une fois cette année. »
n'en est pas : c'est une visite. Une quête précédente pas encore faite reste un
prérequis de « Recommandées » (sa suite de série en dépend) ; sous « Faisables »,
`Startable` en décide déjà. La même fonction sert aux deux listes, aux modes
« Quêtes » et « Succès », à la vue d'équipe, aux lignes de donjon, aux comptes des
zones et aux « Suivantes ». Chaque zone compte alors ses
quêtes faisables au lieu de faites sur le total. Demande du 24/10/2026 : « quand
Faisables est activé, enlève carrément le nombre ici, ça fait doublon ». Une
première lecture avait retiré le sablier et le nombre de quêtes en cours ; le
doublon était le nombre de droite, qui répétait celui du libellé (« Albuera (4) »
puis « 4 »). Décision du même jour : avec le suivi relié, le compte d'une zone
n'est dit qu'une fois.
- « Faisables » allumé : le nombre entre parenthèses après le nom reste (les
  quêtes faisables), celui de droite disparaît, sa colonne avec lui, sans laisser
  de vide. Le sablier et le nombre de quêtes en cours restent affichés.
- « Faisables » éteint : le nombre entre parenthèses disparaît, la colonne de
  droite « faites/total » le dit. Les deux ne comptaient pas la même chose et
  troublaient (« Quêtes principales (96) » contre « 39/95 », « Île de Frigost
  (177) » contre « 51/128 ») : les quêtes répétables sont dans l'un et pas dans
  l'autre. Une zone de répétables seules, qui n'a rien à droite, garde le sien
  (« Quêtes répétables (128) »).
- Dans une zone, sous « Faisables » allumé, l'en-tête d'un succès compte de même
  les quêtes affichées dessous (audit visuel du 24/10/2026 : « Médiation
  expéditive (6) » sur deux lignes devient « (2) »), une suite de série gardant
  son libellé (`QuestTree.Keep`). Une série coupée par une quête isolée compte
  tous ses morceaux sur son premier en-tête affiché, comme sans filtre (revue du
  24/10/2026 : « Série (1) » puis « Série (suite) » sur 3 lignes disait 1 pour
  4) ; si le premier morceau est vide, la suite devient ce premier en-tête.
- Liste des zones, 24/10/2026 : « je veux pas d'espace pas utile comme ça ». La
  colonne du sablier (quêtes en cours) n'est large que de son plus long contenu
  dans la liste, et disparaît pour toutes les lignes quand aucune zone n'a de
  quête en cours ; la colonne du compte aussi n'est large que du plus long
  compte ; 8 px avant chacune.

Sans suivi relié, rien ne change : le nombre entre parenthèses, pas de colonne à
droite. Un seul réglage est retenu ; un ancien fichier qui avait « Accessibles »
actif rallume « Faisables » (la clé est encore lue, jamais réécrite), « À faire »
seul ne le rallume pas : il gardait des quêtes pas encore démarrables.

**Séries à voies (24/10/2026).** Demande de l'utilisateur : « vérifie les pages où
ce sont des listes de quêtes comme Agriculture ou alchimie ... on sait lesquelles
sont faites pour chaque quête de la liste, il faut le prendre en compte, mais aussi
là ça propose 2 parcours différents, une suite de quêtes ou l'autre mais pas les 2
en même temps ... analyse bien tout le site, toutes les quêtes, vérifie partout ».
L'analyse des 115 séries du catalogue (43 linéaires, 19 d'une quête, 38 de chaînes
indépendantes, 15 à embranchement ou fusion) a trouvé onze réponses fausses. Le
cas signalé : un personnage de niveau 193 qui avait fait « Développement durable. »
et sept quêtes de la voie agriculture voyait une suite de 13 quêtes (130,3 M d'XP),
les 3 qui lui restaient plus les 10 de l'alchimie, en commençant par l'alchimie ;
la bonne réponse est 3 quêtes (33,4 M), mesurée depuis sur le cache du joueur.

*Donnée.* Seuls les objectifs des succès du jeu disent « l'une ou l'autre » :
`Qf=556|Qf=566`. Le nom (« ou »), le titre et la forme du graphe trompent
(« Dans la boue ou debout » n'est pas un choix, 13 séries ont un embranchement et
une seule est un choix). `build/touch-ids/touch_ids.py` écrit dans
`dofus-touch-ids.json` une clé `alternatives` : pour chaque objectif d'un succès de
la table qui prend une quête parmi plusieurs pages Papycha, ces identifiants, rien
d'autre (AGENTS.md). 18 groupes : 10 paires d'« Agriculture ou alchimie », 6 du
succès d'Allister (traître ou loyal), les 3 prologues d'alignement de « L'âme de
glace » et les 15 dévotions d'« Un nouveau départ ». La table a été complétée par la
fonction du script sur les objectifs déjà lus pour l'analyse, sans nouvelle
requête au serveur du jeu. La vue localisée donne à chaque quête les autres quêtes
de son groupe (`QuestSummary.Alternatives`) ; sans noms du jeu en cache, elle n'en
a pas, comme les liens de succès.

*Règle A.* Une quête est écartée quand une quête de son groupe est terminée ou en
cours : ni démarrable, ni faisable, ni dans une suite, ni suivante, ni dans
« Faisables », ni pour un donjon (`QuestProfit.IsRuledOut`). Les suivantes de la
voie écartée tombent d'elles-mêmes. Son cadenas reste fermé et son survol commence
par « Autre voie choisie : <titre> » (« Other path taken », « Otra vía elegida »),
croix en tête, même quand ses propres prérequis sont tous cochés ou qu'elle n'en a
aucun (revue du même jour : un cadenas fermé sans rien qui manque ne disait pas
pourquoi).

*Règle B.* Une précédente compte comme faite quand une quête de son groupe l'est :
« Malédiction » ne nomme que « La destinée », elle devient démarrable après « La
fatalité » ou « La rivalité ». Seulement pour une quête qui n'est sur aucune voie :
appliquée telle quelle, la règle rendait la deuxième quête de l'alchimie
démarrable pour un agriculteur (sa précédente, la première de l'alchimie, a pour
alternative la première de l'agriculture, faite), et toute la voie écartée
s'ouvrait pas à pas. Une quête qui a elle-même des alternatives demande la
précédente de sa propre voie.

*Règle C.* Une suite du mode « Succès » suit le graphe : dans l'ordre de jeu, une
quête qui échoue une règle est sautée, pas une fin ; ses suivantes tombent avec
elle (leur précédente n'est ni faite ni dans la suite), les autres chaînes
continuent. « Groméo et Ginette » (« Entre 19h et 20h59 ») ne retire plus les
huit autres quêtes de « Problèmes et solutions ». Pour une chaîne linéaire, rien
ne change.

*Règle D.* Une quête démarrable laissée hors d'une suite parce qu'une de ses
alternatives y est ouvre sa propre suite, l'autre voie écartée : avant tout choix,
« Agriculture ou alchimie » a deux lignes de 10 quêtes, une par voie, et le mode
« Quêtes » en a deux aussi. La voie se nomme par sa première quête, en suffixe
« · voie En semant, se ment » (« path », « vía »), sur les lignes du mode
« Succès » seulement et tant qu'elle n'est pas prise : en mode « Quêtes », la ligne
est cette première quête. La vue d'équipe regroupe par série et voie. Les places
(« 2/11 », « (9-11/11) ») se comptent le long de la voie, la racine comprise ; une
quête avant l'embranchement garde la série entière (« Développement durable. »
1/21). Dans une série à voies, la précédente et la suivante du guide suivent le
graphe des prérequis (aucune suivante sur « Développement durable. », qui ouvre
les deux voies) ; ailleurs, la liste du succès, comme avant. Revue du même jour :
une série dont les alternatives n'ont pas de précédente dans la série (les
dévotions d'« Un nouveau départ », les quêtes d'Allister dont les prérequis sont
du texte) n'a pas de graphe pour dire la voie ; ses places et ses voisines restent
celles de la liste (« La découverte d'un destin » 1/18 et une dévotion 4/4 se
contredisaient), et une suite qui part de la racine ne compte pas l'autre voie
(« (1-11/11) », non « (1-21/21) »). Audit visuel du même jour : la suite de
Falcom, qui a fait l'alchimie jusqu'au « Nom de la Mycose » sans « Développement
durable. », est « Développement durable. », « Crocs n'en bourrent » et « Ville
Fleurie. », toutes trois sur la voie de l'alchimie, mais elle affichait
« (1-19/19) » : en partant de la racine, le parcours n'écartait que les
alternatives des quêtes de la suite et entrait dans l'agriculture. La voie se lit
désormais d'abord en arrière, puis en avant sans entrer dans une alternative
d'une quête déjà sur elle : « (1-11/11) ».

*Règle E.* « Succès X réalisé » demande toutes les fins de la série (les quêtes
qu'aucune autre de la série ne suit), une fin de la voie écartée comptant comme
faite par la règle B, et non plus la dernière dans l'ordre de jeu
(`QuestChainIndex.Required`). « Le Héraut de la forêt » et « Premier pas dans les
ténèbres » n'attendaient que « Meilleurs ennemis » sur les quatre branches d'« Un
Chemin semé de bûches ». `QuestChainIndex.Resolve` reste le même pour l'affichage. Pour une quête que le
site donne à son personnage actif, une seule fin suffit (revue du même jour,
décision du contrôleur) : c'est la règle souple de cette liste, une précédente
faite suffit ; la règle E vaut pour les autres personnages. Revue suivante : la
même règle souple vaut pour « Recommandées » et les suites (`HasPrerequisite`,
un seul personnage dont le site donne la liste), sinon une quête de « Faisables »
sans cadenas n'y entrait jamais.

*Décisions de l'utilisateur.* Mode « Quêtes » : une entrée par chaîne démarrable
(chaînes indépendantes et branches parallèles d'une série) et une par voie,
toujours 20 lignes au plus par liste ; « Kaïra » ne montrait qu'une quête sur
cinq démarrables. Mode « Succès » : les quêtes facultatives d'une série (que le
succès du jeu ne demande pas, comme les cinq annexes de « L'envers du décor »)
restent dans la suite.

*Allister.* Les dix quêtes du milieu d'« Être plus royaliste que le roi », que
Papycha range hors série, y entrent déjà par les liens de la table (succès 558,
D212), dès que les noms du jeu sont en cache ; avec leurs groupes, la série a ses
deux voies. Leurs prérequis en texte libre (« Avoir choisis de trahir le Roi
Allister ») les gardent hors de « Recommandées ».

*« Développement durable. »* Papycha en fait la racine des deux voies (prérequis
de deux quêtes de niveau 110) ; la donnée est gardée telle quelle, mais elle est
peut-être fausse : le jeu la range au niveau 190 dans « La maire dénie » (une quête
de donjon), et un personnage de niveau 110 à 189 qui ne l'a pas faite ne voit
alors pas la série.

## D220 - Les outils des guides : valeur des donjons, équipe, où trouver

**2026-10-23 - Acceptée, complète D219**

Demandés par l'utilisateur, qui joue quatre personnages : valoriser aussi les
donjons, voir ce qui vaut la peine en équipe, savoir où trouver les objets
qu'une quête demande, et où vivent les archimonstres. Même règle que D212, D218
et D219 : tout est lu chez le joueur, rien d'embarqué, une donnée manquante
masque la ligne au lieu d'être devinée.

**Valeur d'un donjon.** L'XP et les butins d'un combat de donjon ne sont pas
calculables (le jeu ne publie pas la composition des salles). Un donjon vaut les
quêtes faisables qu'il fait avancer. Pour les trouver, la lecture en masse de
D219 a une quatrième requête : `data/text` des objectifs de texte libre (types 0,
4 et 10), espacée de 60 s comme les autres, sautée quand aucun objectif n'en a ;
un cache d'avant est relu une fois. Les textes (« Découvrir la carte Sortie du
Donjon Fungus ») sont rapprochés des noms des donjons du jeu : minuscules, sans
accents ni ponctuation, sans article au début (le, la, les, l, du, des, de, the,
el, los, las, del), mots entiers, le nom le plus long d'abord et son texte
retiré une fois trouvé, donc « Donjon des Bouftous Royaux » ne compte pas aussi
« Donjon des Bouftous ». Seuls les objectifs de texte sont lus : une quête qui ne
nomme son donjon que par un monstre n'est pas reliée. La valeur additionne, pour
chaque quête faisable maintenant, la récompense des seules étapes dont un
objectif nomme le donjon (au niveau et au Bonus Pack du personnage), jamais la
quête entière : le Bworker affichait 5,7 M d'XP parce que « La voie du
guerrier », sept étapes, ne le traverse qu'à la sixième (revue du 23/10/2026).
Une quête dont l'étape n'est pas connue (cache d'avant) n'y entrait pas. Depuis
le 24/10/2026, une quête ne compte que si le donjon est tout ce qu'elle demande, et
elle vaut alors sa récompense entière (plus bas). La suite
d'une série pas encore démarrable n'y entre pas non plus, ni une quête de la voie
écartée d'une série à voies (règle A de D219) ; la prochaine quête de chaque chaîne
et de chaque voie y entre (24/10/2026, elle n'y entrait que pour la première
chaîne d'une série). Son temps est celui du donjon lui-même (D221), pas la
somme des temps de ces quêtes : la première version les additionnait et donnait
des durées énormes (revue du 23/10/2026). Son score se compare à celui des quêtes
seules. Chaque ligne de donjon que la table du jeu connaît montrait ce temps, même
sans quête faisable ; ses gains et sa marque, seulement avec des quêtes
faisables, dans ses listes (jusqu'au 24/10/2026, voir « Ligne de donjon réduite »), et
l'infobulle dit « Termine n quêtes : quête, ... » (avant le 24/10/2026,
« Récompense des étapes de quête qui passent par ce donjon : ... »), jamais rien qui ressemble à l'XP des combats du donjon,
que le jeu ne publie pas. Sur une ligne de quête de plusieurs étapes,
l'infobulle du gain précise « Récompense totale, n étapes » : DT Hub ne sait
pas à quelle étape en est le personnage. Dans les deux listes courtes
de D219, un donjon n'entre que s'il fait avancer au moins deux quêtes faisables :
avec une seule, il doublait la ligne de cette quête.

**Ligne de donjon réduite (24/10/2026).** Demande de l'utilisateur : « les
donjons, si c'est que des quêtes, n'affiche pas les récompenses XP et kamas,
juste tu indiques que c'est bénéfique pour une quête, que ça prenne moins de
place en largeur ; tanière : enlève pierre d'âme et minutes », puis « pas de
décalage comme ça ». Une ligne de donjon, de raid ou de tanière n'affiche plus
ni la pierre d'âme, ni le temps d'un passage, ni les gains, ni la marque de
priorité : sa position (police à chasse fixe, alignée à gauche), sa clé (place
gardée sans clé) et « ✓ 2 », le nombre de quêtes qu'il termine, leurs titres
au survol (« Termine n quêtes : ... »), chacun dans une colonne fixe ; rien
après eux ne change de largeur d'une ligne à l'autre, donc les colonnes ne
bougent plus. Dans « Recommandées », le donjon garde son rang, calculé comme
avant sur la récompense de ces quêtes et le temps du donjon (D221), et ses
colonnes de temps et de gains restent réservées, vides, pour s'aligner sur les
lignes de quête ; la bulle du « i » le dit en une ligne.

**Seulement les quêtes où il n'y a que le donjon.** Demande du 24/10/2026 : « donjon
avec quêtes, ça doit être que les quêtes où il y a juste le donjon à faire ». La
ligne « Antre du Korriandre » additionnait toute quête recommandée dont un objectif
nommait le donjon, même quand la quête demandait aussi des objets, d'autres
combats, des âmes ou une fabrication : son gain ne disait pas ce que rapporte le
donjon seul. Une quête ne compte plus pour un donjon que si chaque objectif de
chacune de ses étapes est un dialogue (types 1, 9, 2), une carte à rejoindre
(type 4), un texte libre (types 0, 10) qui nomme ce donjon (même rapprochement
que plus haut), ou un combat contre un seul monstre (type 6) dans une étape qui
a une course de donjon (règle de la carte de sortie de D221) ou un objectif qui
nomme ce donjon (son boss), ou « Vaincre #1 dans son donjon » (types 45 et 46).
Tout autre objectif l'écarte : objets (3),
fabrication (20), autres combats (6, 14), âmes (12), autre texte libre, type
inconnu. Le reste ne change pas : au moins deux de ces quêtes parmi les
recommandées, temps du donjon, rien en équipe. Chacune vaut sa récompense
entière au niveau du personnage, toutes étapes comprises, comme sa propre ligne
dans les listes (décision du même jour) : le donjon la termine, et les autres
étapes ne demandent que dialogues et trajets. Les seules étapes qui nomment le
donjon, comptées avant, laissaient de côté la récompense de ces étapes de
dialogue. Les titres de l'infobulle n'ont plus de numéro d'étape, et l'étape
inconnue d'un cache d'avant ne retire plus la quête : la récompense entière n'en a
pas besoin. La même valeur sert aux listes de donjons du guide.
L'infobulle dit « Termine n quêtes : ... » (« Termine 1 quête » dans une liste de
donjons), ces quêtes finissant avec lui. Le filtre « Donjons inclus », qui
retire les quêtes avec un donjon, ne change pas (`QuestProfit.DungeonValues`,
testée).

**Équipe.** Avec au moins deux personnages reliés, « Moi » / « Équipe » dans la
barre de « Recommandées ». Mêmes lignes que la vue d'un personnage, des quêtes
seules (D219), rapprochées par leur identifiant : une quête de série n'est
partagée que si elle est la prochaine quête faisable d'une de ses chaînes ou
voies pour chacun ; ses gains, au
niveau de chaque personnage, sont additionnés. Seules les quêtes partagées par
au moins deux personnages restent ; la ligne dit « 3 persos » et
l'infobulle nomme les personnages. Une ligne d'équipe ne porte ni le statut, ni
le « ≤ » du temps, ni l'icône cadeau du personnage choisi (revue du 24/10/2026 :
une quête que le principal avait terminée s'affichait cochée, ou à demi effacée
s'il l'avait ignorée) ; les autres récompenses dépendent du niveau de chacun,
leur union n'est pas décidée. Le Bonus Pack est un réglage unique pour le
compte. Pas de donjons dans la vue d'équipe. Sous « Moi » / « Équipe », une case
par personnage du suivi (non archivé) choisit qui compte (demande du
23/10/2026) : tous cochés par défaut, le réglage garde ceux qu'on décoche, donc
un personnage ajouté plus tard est coché et un personnage disparu du suivi est
oublié. Avec moins de deux cochés, les listes de l'équipe disent d'en cocher
au moins deux.

**Où trouver.** Pour les objectifs qui demandent des objets (rapporter, montrer),
l'infobulle du gain et le guide ouvert disent où les obtenir. Les classes
`Items`, `Monsters`, `SubAreas`, `Skills`, `Recipes` et `Jobs` sont lues par
identifiants, à la demande, jamais en entier : 4 à 6 requêtes pour un objet, une
fois par mois pour l'index des récoltes (`Skills`, `Jobs`). Deux requêtes au
serveur du jeu sont espacées d'au moins 2 s, et un guide ne lit que les 5
premiers objets demandés : un guide de 27 objets envoyait une centaine de
requêtes d'un coup. Gardé 30 jours par objet. Après un échec, aucune requête pendant 10 minutes (la valeur périmée du
cache, sinon rien, est rendue) ; un identifiant inconnu est retenu pour la
session et jamais écrit sur disque ; une lecture qui s'arrête dépasse 30 s et
compte comme un échec. Une lecture commencée va au bout et est gardée, même si
l'infobulle qui l'a demandée se ferme : sinon les requêtes déjà envoyées, dont
les 88 Ko de `Skills`, étaient perdues et redemandées au survol suivant. Un
cache que le disque n'a pas laissé lire est relu au plus toutes les 10 s, comme
les réglages ; tant qu'il reste illisible, ce que la session a lu est gardé en
mémoire au lieu d'être remplacé par un cache vide. La lecture ne part qu'après 400 ms de survol (D221).
Résultat : « Lâché par M (niv. L) · zones » (5 monstres au plus, dans l'ordre du
jeu, sans tri sur le niveau, qui coûterait la lecture de tous), « pendant la
quête » pour un butin conditionnel (`conditionnalDropMonsterIds`, jamais vu non
vide dans les sondes : son contenu n'est pas vérifié), « Récolte : métier niv. »
(`Skills`), « Fabrication : métier niv. » (`Recipes`, indexé par l'objet
produit), ou « Source inconnue » quand rien ne s'applique (le texte « Événement
ou boutique » prévu a été retiré : DT Hub ne sait pas que c'en est un).
Revue visuelle du 24/10/2026 : les monstres d'un objet trouvés dans les mêmes
zones partagent une ligne, les zones dites une fois (« Lâché par Crapeur (niv.
161), Atomystique (niv. 160) · zones » ; un objet de l'Hypogée répétait huit fois
« Les larmes d'Ouronigride, Hypogée de l'Obsidiantre »), les archimonstres après
eux. Sous le titre du guide, la ligne ne garde que 3 sources en tout, suivies de
« … » s'il en reste, pour que l'en-tête reste court ; son infobulle les donne
toutes (`ItemSourceText.Line`, testée). Dans la ligne des récompenses et
l'infobulle du gain, les milliers sont séparés par une espace insécable : celle du français, l'espace fine (U+202F), fait 1,5 px à cette
taille et « 4941112 XP » se lisait d'un bloc.

**Archimonstres.** Un monstre qui lâche l'objet est un archimonstre quand
`isMiniBoss` est vrai. Le jeu ne pointe que du monstre normal vers
l'archimonstre (`correspondingMiniBossId`, 0 dans l'autre sens) : la version
normale est cherchée dans les monstres de la première sous-zone de l'archimonstre
(`SubAreas.monsters`, au plus 30 voisins, une lecture de plus gardée un mois) et
reste vide si elle n'y est pas. Fuji Givrefoux n'en est pas un : `isMiniBoss`
faux, `isQuestMonster` vrai, c'est un monstre de quête, et son âme est affichée
comme un butin ordinaire.

**Niveau entier : câblé, vide.** Une ligne « Ces N quêtes valent un niveau entier
(191 → 192) » devait s'appuyer sur la table d'XP du jeu. Le serveur de données ne
la publie pas : la classe `Experiences` répond 400 et la liste des 115 classes du
client n'en contient aucune (le client reçoit l'XP du niveau par les messages du
jeu). La ligne est donc câblée (`QuestPlanning.WholeLevel`) mais reçoit une table
vide et ne s'affiche jamais. L'utilisateur n'a pas décidé d'embarquer une table :
rien n'est embarqué, et la ligne reste vide tant qu'il n'en décide pas autrement.
`QuestPlanning.ByArea` (regroupement par zone), écrit puis jamais utilisé, a
été supprimé : le suffixe de zone de D219 le remplace.

## D221 - Le temps estimé d'une quête remplace l'effort : gain par minute

**2026-10-23 - Acceptée, remplace l'effort de D219**

L'utilisateur veut que la durée des quêtes compte, et a choisi que DT Hub estime
lui-même un temps à partir des données du jeu. Papycha affiche une durée, mais
pas dans son API publique, et ses conditions interdisent d'extraire ce que l'API
ne publie pas : ses durées ne sont utilisées d'aucune façon.

**Estimation.** La lecture en masse de D219 garde désormais, pour chaque
objectif, la carte où il se fait (`coords` de `QuestObjectives`) et le rang de
son étape ; un cache d'avant est relu une fois. Le temps d'une quête, en
secondes : 180 pour rejoindre le personnage de départ et rendre la quête ; par
objectif, parler, montrer ou aller voir 30, découvrir une carte 30, rapporter
des objets 10 + 20 par objet au plus 1200, fabriquer 60, combattre 60 par
monstre (au plus 10), rapporter des âmes 300 par âme demandée, texte libre ou type inconnu 60,
sauf un texte qui commence par « Braver » ou « Capturer » (un donjon, un boss :
900) ou par « Aider » ou « Terminer » (un groupe de quêtes : 1800) ; un combat
unique dans une étape qui a aussi une carte dont le texte commence par
« Sortie », « Exit » ou « Salida » est un donjon (étape connue : un cache
d'avant, sans rang d'étape, n'en voit aucun) : 900 pour le combat, 0 pour la
sortie. Les objectifs « Vaincre #1 dans son donjon » (types 45 et 46, ce
dernier « #2 fois ») sont aussi une course de donjon : 900 par fois, sortie à 0,
« Donjons inclus » éteint les retire, et le combat compte pour la valeur du
donjon (revue du 24/10/2026 : « Un moment de coupure » passait pour 7 minutes
de tâches vagues). S'y ajoute le trajet : la distance en cartes (|dx| + |dy|) entre les
objectifs qui ont une carte, depuis la position de départ de la quête quand
Papycha la donne, 4 s par carte et au plus 180 s par saut (un zaap). Le total
est arrondi à la minute supérieure.
Une série additionne les temps de ses quêtes. Un donjon prend 3 minutes par
salle et 2 de plus, les salles étant le nombre de `mapIds` de la classe
`Dungeons` du jeu, lue avec les noms sans requête de plus (le plus grand des
donjons du jeu d'un même donjon Papycha) ; un cache de noms d'avant, sans ce
nombre, compte 15 minutes jusqu'à sa relecture. Ce sont des réglages de Claude,
à ajuster selon l'avis de l'utilisateur. Revue du 23/10/2026 : les premiers
(base 90, dialogue 15, carte 45, objets 10 + 5 au plus 300, monstre 90, texte
libre 300, trajet 8 s par carte au plus 300 par saut, donjon dès qu'une carte
quelconque côtoie un combat unique) donnaient des temps trop hauts
(« Les indésirables d'Albuera » à 48 min : sa carte « Chantier du Barrage »
passait pour la sortie d'un donjon, et chaque texte libre comptait 5 minutes) ;
recalés sur 37 quêtes tirées au hasard, comparées aux durées des pages publiques
de Papycha (contrôle seulement, rien de recopié) : rapport médian 0,97, 23 sur 37
dans la fourchette du site, Albuera à 15 min. Les mots des textes libres ne sont
qu'en français : le cache ne contenait aucun texte d'objectif anglais ou
espagnol à vérifier.

**Gain par minute.** L'effort abstrait de D219 disparaît : les deux listes
courtes de « Recommandées » classent chacune sur l'XP par minute ou les kamas
par minute, et le score combiné des marques de priorité aussi. Les règles
d'égalité restent (ordre du catalogue, puis identifiant de la quête). Une ligne
qui prend plus de 120 minutes (60 dans la première version) ne fait que
compléter à 10 une liste courte trop maigre (au lieu d'un effort au-dessus de
25, D219) ; l'exclusion du trousseau et des âmes reste, et une série n'y
figure que par sa prochaine quête faisable (D219). Les raisons de l'infobulle sont classées sur leur temps,
le trajet compris.

**Affichage.** « ≈ 25 min », ou « ≈ 1 h 05 » à partir d'une heure, en petit
et en gris, avant les icônes de droite de chaque ligne de quête et de chaque
ligne de « Recommandées » (absent tant que les objectifs ne sont pas lus) ;
l'infobulle du gain dit « Demande ≈ 25 min : » puis les raisons.

**Survol.** Où trouver les objets d'une quête n'est lu qu'après 400 ms de
survol : un balayage de la liste, dont les infobulles s'ouvrent l'une après
l'autre, ne demande rien au serveur du jeu.
Chaque infobulle annule à sa fermeture sa propre lecture, et seulement
elle, tant qu'aucune requête n'est partie ; une fois partie, la lecture d'un
objet va au bout et est gardée. L'infobulle du gain reste ouverte 30 s au lieu
des 5 s de WPF, le temps que la lecture arrive. La lecture du guide ouvert
s'arrête, entre deux objets, dès qu'une autre quête est montrée ou que la
fenêtre se cache.

**Listes courtes, revue du 23/10/2026.** Les lignes de « Recommandées » ne
portent pas de marque de priorité : l'ordre et le titre de la liste la disent
déjà, et les paliers du score combiné contredisaient l'ordre ; les marques
restent dans les autres listes. Un donjon n'entre dans les listes courtes que
s'il fait avancer au moins deux quêtes recommandées (avec une seule, il
doublait la ligne de cette quête). Sa valeur ne compte que les quêtes faisables
maintenant : la suite d'une série, pas encore démarrable, n'y entre plus.

## D222 - Marquer des quêtes terminées par lots

**2026-10-23 - Acceptée, complète D219**

Demandé par l'utilisateur pour les joueurs qui ont beaucoup de quêtes à valider
d'un coup. Leçon de l'import du 23/10/2026 : papycha.fr répond « succès » mais
perd environ une écriture sur sept quand elles se suivent vite, et refuse les
quêtes « Dévotion à … » avec « Statut invalide ».

**Écriture.** `QuestBatch` écrit une quête à la fois, avec une pause de 1,8 à
3 s, relit le suivi après chaque passe et réécrit ce qui n'a pas tenu, au plus
trois passes de plus ; un refus avec un message est définitif, trois refus muets
de suite arrêtent le lot. Pendant tout le lot, le suivi est occupé : les boutons
de statut d'une quête et l'écriture d'une ligne seule sont coupés, et aucune
lecture n'est affichée. Le suivi n'a pas de verrou, et une écriture seule
glissée entre celles du lot ramenait les pertes. À la fin, le suivi est relu
sans attendre, et la liste montre ce que le site a vraiment gardé.

**Interface.** Un bouton « Sélection » (une case cochée, le mot au survol) dans
la barre de la liste, une fois relié : chaque ligne de quête porte une case,
Maj+clic coche toute la plage depuis la dernière case touchée, sauf les quêtes
ignorées, bloquées et répétables (que « Tout marquer terminé » laisserait de
côté : un clic sur leur propre case les coche), et les cases restent cochées
d'une liste à l'autre jusqu'à la sortie du mode. Changer de personnage fait
sortir du mode : des cases cochées pour un personnage ne s'écrivent pas pour un
autre, et le choix du personnage est coupé pendant un lot. « Marquer
terminées (n) » écrit les quêtes cochées sauf celles déjà terminées : cochée à
la main, une quête ignorée ou répétable est voulue. En mode sélection, les
titres de succès et les zones proposent « Tout marquer terminé » : les quêtes
listées sous le succès, ou celles de la zone que le filtre « Faisables »
laisse (le nombre que sa ligne affiche), sans les terminées,
ignorées, bloquées et répétables (`QuestBatch.ToMarkDone`). Dans les deux cas
le joueur marque ce que la liste lui montre. Au-delà de 20 quêtes, DT Hub
demande confirmation. Pendant le lot, une ligne « 42 / 140 » (puis « · passe
2 ») et « Annuler » ; le compte peut redescendre quand une relecture trouve des
pertes. À la fin, un résumé : terminées, non enregistrées, et chaque refus avec
les mots du site. Après une annulation ou un arrêt du site, le résumé parle
d'écritures acceptées par le site, que le lot n'a pas pu vérifier, et dit que
le suivi est relu. « Annuler » agit dans la pause entre deux appels : l'écriture
en cours va au bout, sinon une écriture appliquée par le site serait comptée
comme non faite. Délier le suivi ou fermer DT Hub annule aussi le lot.

## D223 - Un jeu ouvert en fenêtré propose de se rouvrir pour un plein écran sans bandes

**2026-10-24 - Acceptée, complète D209**

Une joueuse, sur PC portable avec un second écran : en passant en plein écran,
le jeu gardait des bandes noires en haut, en bas et sur les côtés ; quitter puis
relancer DT Hub l'a réparé. C'est la limite écrite dans D209 : ouvert en
fenêtré, l'afficheur prend le format de la zone client (1904x1008 sur un écran
1920x1080 par exemple), et sa hauteur reste fixe pendant la partie (D16, D17).
Relancé en plein écran, il prend le format de l'écran.

Deux remèdes écartés. Revenir au format de l'écran pour tous ferait revenir la
bande de bureau que D209 a corrigée en fenêtré. Rouvrir le compte de lui-même
au passage en plein écran relancerait le jeu sur le téléphone (D202, D216), donc
déconnecterait le compte, même en combat.

Décision : le plein écran se fait aussitôt, et tant qu'un jeu en plein écran a
un format qui s'écarte de plus de 1 % de celui de son écran, le bandeau de D216
dit « Le plein écran garde des bandes noires jusqu'à la réouverture des
fenêtres. » avec le même bouton « Rouvrir maintenant ». Le joueur choisit le
moment. Les jeux en onglets comptent, le cadre en plein écran montre les mêmes
bandes. Un réglage en attente garde sa phrase, la même réouverture règle les
deux. Le bandeau disparaît de lui-même en sortant du plein écran ou une fois
les jeux rouverts, puisqu'il est recalculé à chaque changement de taille, de
session ou de réglages.

La mesure est `WindowManagerService.FullscreenMisfits`, éprouvée par les tests ;
l'affichage (`ConfiguratorViewModel.ShowsFullscreenBands`) est vérifié à la
lecture. Le seuil de 1 % laisse passer l'arrondi pair de la définition, alors que
le cas signalé s'écarte de 6 %.

Vérifié en réel le 24/10/2026 sur le 13T Pro, écran 3840x2160 : jeu né en
1976x1040, bandes et bandeau en plein écran, bandeau parti à la sortie, puis
après « Rouvrir maintenant » afficheur en 1920x1080 et écran rempli, en fenêtre
libre comme en onglets. L'essai a révélé un défaut plus ancien : un cadre à
onglets créé pendant le plein écran (démarrage ou réouverture) s'ouvrait en
fenêtré alors que DT Hub restait en plein écran. La seconde passe de
`WindowPlacements.Restore`, différée à la priorité Loaded, défaisait le plein
écran ; le cadre y entre maintenant à ContextIdle, après elle.

Pistes écartées le même jour, sur demande d'une correction directe. Mesuré avec
scrcpy 5.0.1 officiel en `--flex-display` sur le 13T Pro, jeu lancé à froid en
1976x1040 : passer l'afficheur à 1848x1040 en cours de partie refait bien
l'écran de connexion, mais **l'interface en jeu reste calée sur la taille du
lancement de l'appli, largeur comprise** (panneau de droite coupé à 1848 alors
qu'il est créé à la connexion, déjà en 1848 ; entier de nouveau à 1976). D16
disait la largeur libre : c'est vrai de l'écran de connexion, pas du jeu. Aucun
redimensionnement ne peut donc remplacer la relance ; scrcpy ne sait d'ailleurs
pas garder la hauteur fixe en mode souple (`Size.constrain` borne chaque côté).
Étirer l'image (`--render-fit=stretched`, environ 7 %) a été refusé, rogner
couperait la carte et le panneau. La relance automatique au Ctrl+5 a été
refusée (15 s, retour à l'écran de connexion, même en combat) : le joueur garde
le bouton. Le cas ne se produit qu'une fois, DT Hub retenant le plein écran
pour les ouvertures suivantes.

## D224 - Un téléphone Android 14 ou moins est tenu éveillé pendant le jeu

Signalé le 28/10/2026 par un joueur sur Xiaomi Pad 6 (HyperOS 2.0.16.0,
Android 14), mise en veille réglée sur 2 minutes : au bout d'une ou deux
minutes, **même en jouant**, plus aucun clic n'atteignait le jeu. Les clics
sur l'afficheur virtuel ne comptent pas comme une activité pour l'écran de la
tablette, qui s'endort à son délai ; sur Android 14, une tablette endormie
perd les clics (voir `PhoneSleep`). Son journal montre le réveil au clic de la
0.8.22 qui part bien (« endormi au clic : réveillé »), mais la tablette se
réveille sur l'écran de verrouillage, qui se rendort en 9 s environ : il a
fallu trois ou quatre clics, ou rallumer, déverrouiller et rééteindre.

Le remède empêche donc la veille au lieu de la réparer : une session scrcpy
sans fenêtre par téléphone, `--screen-off-timeout=86400`, lancée avec le
premier compte et arrêtée avec le dernier, seulement là où `PhoneSleep` dit
que la veille coûte les clics. Android 15 et plus gardent leur réglage.

Mesuré sur le 13T Pro le même jour : scrcpy pose 86 400 000 ms et remet
60 000 ms moins d'une seconde après un arrêt brutal, par son nettoyage côté
téléphone. Un DT Hub qui meurt ne laisse donc pas le téléphone sans veille.

Pistes écartées, essayées sur le 13T Pro verrouillé, mais pendant que des
sessions DT Hub y tournaient, donc à reprendre avant de s'y fier : une touche
de réveil toutes les 5 s tient le téléphone éveillé mais rallume l'écran à chaque fois ;
une touche neutre (code 0) ou un toucher de la barre d'état ne l'empêchent pas
de s'endormir. Écartés aussi sans mesure : `--keep-active` sur une session
existante, puisque son activité porte sur l'afficheur virtuel (D115), et `--screen-off-timeout` sur la session qui tient l'écran éteint.
Celle-ci est remplacée à chaque réextinction, et la nouvelle lirait le délai
d'un jour posé par l'ancienne avant que son nettoyage ne le rende : elle le
reposerait ensuite pour de bon. Pour la même raison, la session veille n'est
jamais remplacée tant qu'elle vit.

Non couvert : une tablette verrouillée au lancement. L'écran de verrouillage
a son propre délai, que ce réglage ne touche pas.

Vérifié dans DT Hub le même jour sur le 13T Pro, limite relevée à 36 le temps
de l'essai : délai posé à l'ouverture du premier compte, rendu (60 000 ms)
deux secondes après un arrêt forcé de DT Hub, deux comptes ouverts sans
problème. Le premier essai avait fait échouer le second compte (« Server
connection failed ») : la session veille rendait son tour sur la ligne
« Device: » du serveur, écrite avant sa connexion. Elle attend maintenant
« Server connected », en `--verbosity=debug`. **Non vérifié** : qu'un
téléphone déverrouillé ne s'endorme plus, le 13T Pro étant resté verrouillé
pendant l'essai. C'est le comportement ordinaire d'Android, à confirmer chez
le joueur de la Pad 6.

## D225 - Un état thermique resté d'une chauffe passée ne déclenche plus d'alerte

Vu le 01/11/2026 sur le 13T Pro : « Téléphone trop chaud, fortement bridé »
sur un téléphone froid, débranché, sur lequel rien ne tournait. Le relevé du
moment disait `Thermal Status: 3`, mais toute la section « Current temperatures
from HAL » était au niveau 0 : processeur à 32 °, surface à 30 °, batterie à
29 °. Seul le cache gardait le processeur à 89,7 ° et la surface à 50,3 °
au niveau 3, de la dernière partie. Le statut global n'est pas une mesure :
c'est la dernière alerte envoyée par le HAL, qui a signalé la chauffe sans
jamais signaler la fin.

Le statut global est donc mis de côté quand chaque capteur de la section
courante qui a un seuil reste à plus de 5 ° sous son premier seuil de bridage
(`mHotThrottlingThresholds`, publié par le HAL lui-même). On lit des degrés,
pas le `mStatus` par capteur, qu'un fabricant pourrait laisser à zéro alors
que le statut global est juste. Les 5 ° couvrent l'hystérésis : le bridage ne
lâche que quelques degrés sous le point où il a commencé.

Le statut global reste cru quand rien ne permet de trancher : pas de section
courante, pas de seuils, ou forçage par `cmd thermalservice override-status`
(`IsStatusOverride: true`), qui sert à éprouver l'avertissement (D109).

**Non vérifié** : la sortie d'un téléphone Samsung. S'il ne publie pas de
seuils, rien ne change pour lui.

## D226 - Une version Mac en Avalonia, sur le cœur partagé, sans iPhone

**2026-11-04 - Acceptée, première version non essayée sur Mac**

Demandé le 04/11/2026 : une version Mac, sans rien risquer pour la version PC.
Le jeu reste sur le téléphone Android, comme Ankama l'exige ; le Mac l'affiche
et le pilote comme le PC.

L'iPhone n'est pas couvert par cette version : iOS n'offre ni adb, ni écran
virtuel créé de l'extérieur, ni appli dupliquée, donc un seul compte par iPhone
au mieux. Corrigé le même jour : depuis iOS 27, le Device Hub de Xcode 27 permet
à un ordinateur d'afficher l'écran d'un iPhone et d'y envoyer des appuis, en
Mode développeur, et pymobiledevice3 le fait depuis Windows. Piste à part, non
essayée : l'iPhone XR de test (iOS 18.7.9) ne peut pas passer en iOS 27, et
pymobiledevice3 n'envoie l'image qu'à partir d'iOS 27.

Décision : un projet `src/DtHub.Mac` en Avalonia, qui reprend `DtHub.Core` et
`DtHub.Infrastructure` tels quels. `DtHub.App` n'est pas touché. adb et scrcpy
viennent de Homebrew (`InstalledTool`) plutôt que des archives Windows du
manifeste. Le code partagé ne change qu'à deux endroits, neutres sous
Windows : le job object n'est posé que sous Windows, et des clés de traduction
s'ajoutent. Le projet Mac entre dans `DtHub.slnx` pour que la CI le compile
(D49), mais la livraison ne publie que `src/DtHub.App`.

Écartés : une appli Swift native, qui réécrirait tout le cœur ; .NET MAUI, qui
ne passe que par Mac Catalyst.

**Non vérifié** : rien n'a encore tourné sur macOS. La liste des contrôles et
le placement des fenêtres à étalonner sont dans
`docs/superpowers/specs/2026-11-04-macos-design.md`.

## D227 - L'iPhone passe par pymobiledevice3, téléchargé par uv à la demande

Demandé le 04/11/2026 : que DT Hub sur PC sache afficher et piloter un iPhone,
prêt au plus loin possible sans iPhone en iOS 27 pour l'essayer. Le jeu reste
sur l'iPhone (règle d'Ankama), un compte par iPhone : iOS ne permet pas de
dupliquer une appli, ni de créer un écran virtuel.

Depuis iOS 27, Apple donne l'écran et les appuis à un ordinateur en Mode
développeur (Device Hub de Xcode 27). pymobiledevice3 11.49.5 le fait depuis
Windows : `developer core-device display serve-web` sert l'écran dans une page
web qui renvoie clics et touches en appuis, à travers un tunnel sans droits
administrateur. Le service USB vient de l'appli Appareils Apple du Microsoft
Store.

DT Hub ne réécrit rien de cela : il lance l'outil et affiche sa page dans son
moteur web, en masquant les boutons de pymobiledevice3.

- **Exception à AGENTS.md**, décidée par l'utilisateur le 04/11/2026 : les
  règles interdisent Python à l'exécution. La fenêtre iPhone en fait une
  exception écrite et bornée, faute d'autre moyen d'afficher un iPhone.
- **uv** (0.13.7) entre dans `build/dependencies.json`, téléchargé et vérifié
  comme scrcpy, mais seulement à la première ouverture de la fenêtre iPhone.
  Il crée un environnement avec un Python exact (3.13.18, à lui :
  `UV_PYTHON_PREFERENCE=only-managed`), puis y installe
  `build/iphone-requirements.txt` en `--require-hashes` : pymobiledevice3 et
  ses 89 paquets, chacun vérifié par empreinte. Le tout dans `tools/iphone`,
  environ 300 Mo. Mesuré depuis un dossier vide : 24 secondes, compilation
  de l'essai comprise ; 4 secondes ensuite, l'installation n'étant pas
  refaite. Que uv vérifie aussi l'empreinte du Python qu'il télécharge est
  probable (son binaire porte le message « Hash mismatch for ») mais pas
  prouvé.
- **Arrêt** : couper uv laisse tourner son Python (mesuré). `ProcessRequest`
  gagne `KillEntireTree`, désactivé par défaut. Il est activé pour l'iPhone
  seulement : scrcpy garde le comportement d'avant, qui épargne le serveur adb
  partagé. Mesuré : sortie close en 38 ms avec l'arborescence, processus
  enfant encore vivant 15 s après sans elle.
- **Entrée** : un lien « J'ai un iPhone ou un iPad » dans la fenêtre d'ajout
  de téléphone, seule retouche d'une fenêtre existante. Le reste est dans des
  fichiers neufs.

Vérifié le 04/11/2026 sur le PC avec l'iPhone XR en iOS 18.7.9, par le vrai
code de DT Hub dans un dossier d'essai :
- téléchargement vérifié de uv, puis installation de Python et de
  pymobiledevice3 ;
- le XR est listé, son bouton Ouvrir désactivé ;
- l'image disque développeur est montée ;
- `serve-web` démarre puis s'arrête sur « Cet iPhone n'a pas iOS 27 ».

Le moteur web de ce PC (Edge 156, carte NVIDIA) décode le HEVC en matériel.

Revue du 04/11/2026, corrigée sur la même branche :
- un délai dépassé coupe aussi l'arborescence ;
- un seul appel à l'outil à la fois, toutes fenêtres confondues ;
- seuls les appareils USB sont listés (`--usb`) ;
- seule la dernière ligne d'erreur décide du message ;
- un message d'échec n'est plus recouvert par l'écran noir ;
- fermer la liste annule ce qui est en cours ;
- toute erreur de lancement est expliquée au joueur.

**Non vérifié** : l'image et les appuis sur un vrai iPhone en iOS 27, et la
justesse des clics une fois les boutons masqués. L'utilisateur a décidé de
livrer sans essai préalable : la fonction part en production, et le premier
joueur équipé fera l'essai (liste dans la spec).

## D228 - Linux partage l'appli du Mac

Demandé le 04/11/2026 : une version Linux. L'utilisateur a choisi de ne pas
créer de troisième projet. `src/DtHub.Mac` devient l'appli de bureau pour
macOS et Linux (cibles `osx-arm64`, `linux-x64`, `linux-arm64`), sans
changer de nom : la session Mac y travaille en même temps. Le PC Windows
n'est pas touché.

- **Outils** : sur Linux, le scrcpy des distributions est souvent trop
  ancien pour les écrans virtuels (Ubuntu 24.04 : 1.25). La consigne est
  donc l'archive Linux officielle de scrcpy, qui contient scrcpy,
  scrcpy-server et adb assortis, à copier dans `~/.local/bin`.
  `InstalledTool` cherche ce dossier en premier, puis ceux de Homebrew,
  puis le PATH. La consigne d'installation est maintenant une phrase
  complète, propre au système (`InstallWithBrew`, `InstallLinuxTools`).
- **Corrigé en passant, Mac compris** : un adb absent s'affichait
  « aucun téléphone trouvé ». La recherche ne lève pas d'erreur, elle le
  signale dans son résultat (`AdbFailed`), que la fenêtre ne lisait pas.

Vérifié le 04/11/2026 dans WSL (Ubuntu 24.04, affichage WSLg), avec un SDK
.NET 10 pour Linux :
- compilation `-warnaserror` sans avertissement ;
- 3011 tests réussis, 3 sautés (propres à Windows) ;
- sans outils, la fenêtre affiche la consigne ;
- avec les trois fichiers de l'archive scrcpy 5.0.1 dans `~/.local/bin`,
  adb démarre et la fenêtre attend un téléphone.

**Non vérifié** : un vrai téléphone, WSL ne voyant pas l'USB du PC. Il faut
aussi étalonner le placement des fenêtres : la hauteur de barre de titre est
celle du Mac, et sous Wayland scrcpy ne peut pas placer sa fenêtre du tout.

Mise à jour du 05/11/2026, après la revue de la branche :
- **Outils téléchargés aussi sous Linux.** Le téléchargeur lit maintenant
  les .tar.gz (ajout de la session Mac). Linux x86_64 télécharge donc
  lui-même les archives officielles de Google et de scrcpy
  (`platform-tools-linux`, `scrcpy-linux`), comme le Mac, empreintes
  recoupées avec celles que Google et GitHub publient. La copie du joueur
  ne sert plus qu'en secours, et sur Linux ARM, faute d'archive.
- **Défaut commun corrigé.** Sans `~/.local/share`, .NET rendait un chemin
  vide, et DT Hub écrivait outils, journaux et réglages dans un dossier
  « DtHub » sous son dossier de lancement. `AppPaths` demande maintenant à
  .NET de créer le dossier ; rien ne change sous Windows, où il existe
  toujours.
- **Liens et dossiers** : ils s'ouvrent par `xdg-open`, au lieu du `open`
  du Mac.
- **Éditeur de raccourcis** : la touche tapée est lue par Avalonia, au lieu
  de libDtHubMac, absente sous Linux.

Revérifié dans WSL depuis un dossier personnel vide :
- les deux archives sont téléchargées et vérifiées en deux secondes ;
- les données vont dans `~/.local/share/DtHub` ;
- le journal ne contient aucune erreur.

Essai avec un vrai téléphone, le 05/11/2026 : le Xiaomi 13T Pro de
l'utilisateur, prêté à WSL par `usbipd`. La version Linux trouve le
téléphone (connecté par USB, batterie, Wi-Fi) et ses trois comptes, et ouvre
DOFUS Touch sur son écran virtuel. Le jeu s'affiche, et répond aux clics et
au clavier (vu par l'utilisateur). Quitter ferme scrcpy et retire l'écran
virtuel.

**Non expliqué** : à la toute première ouverture, le serveur scrcpy s'est
arrêté aussitôt sur le téléphone (« Aborted », puis « Server connection
failed »), sans rien dans le journal Android. Lancée à la main avec les
mêmes arguments, puis rouverte depuis DT Hub, l'ouverture a marché, et ce
cas ne s'est pas reproduit. À surveiller chez un joueur Linux.

## D229 - L'ordre d'une série suit les objectifs du succès dans le jeu

Le 08/11/2026, l'utilisateur voit « Le Fil d'Adrian » en tête de « À l'ombre,
depuis trop longtemps », alors qu'on la joue après « Premier pas dans les
ténèbres » puis « Dédale au pluriel ». Cause : Papycha ne lui donne aucun
prérequis, donc le tri par prérequis (`QuestPlayOrder`) la croit libre, et le
départage (`PlayOrder`, calculé une fois à l'indexation) la met première.

Le jeu publie l'ordre : chaque objectif de succès (`AchievementObjectives`)
porte un champ `order`. Comparé sur les 96 séries appariées : 36 étaient dans
un autre ordre que le jeu, et l'ordre du jeu respecte 204 des 208 prérequis
Papycha internes aux séries. Les quatre restants (« Mais où qu'ils sont les
Frigostiens ? », « Une impression blizzard », « Médiation expéditive ») sont
des chaînes entières et cohérentes chez Papycha ; les données du jeu n'ont pas
de prérequis de quête pour trancher, et pour « Le Kanojedo » après
« Prochain arrêt : Astrub ! » c'est Papycha qui a raison.

Décision :
- `build/touch-ids/touch_ids.py` écrit `ranks` dans
  `assets/dofus-touch-ids.json` : la place de chaque quête dans son succès,
  dans l'ordre des objectifs du jeu (des nombres seulement, comme le reste de
  la table). Une quête qu'aucun objectif ne nomme reste derrière celle que
  Papycha mettait avant elle. `--series-only` refait ce champ et `needs` depuis les
  fichiers `AchievementObjectives` et `Quests`, sans requête pour les donjons.
- `TouchLocalization` prend ce rang comme `PlayOrder`. Les prérequis passent
  toujours avant : ils restent la seule règle que le joueur vérifie lui-même.
- Comme les alternatives, le rang ne s'applique qu'avec les noms du jeu en
  cache, soit dès le premier lancement en ligne.

Résultat sur le cache de l'utilisateur : 3 séries sur 96 diffèrent encore du
jeu, ce sont les quatre prérequis ci-dessus. Données lues le 06/11/2026, sans
nouvelle requête.

Prérequis manquants, même jour, à la demande de l'utilisateur. Les quêtes du
jeu Touch n'ont aucune condition de départ, mais un drapeau `isMain` (quête
principale). Sur 114 quêtes qu'un succès ne place pas en tête et que Papycha
laisse sans prérequis dans leur série, une seule suit une autre quête
principale : « Le Fil d'Adrian », après « Dédale au pluriel ». Les 113 autres
sont des quêtes annexes que le succès range par niveau (« On recherche … »,
« Objets trouvés ») : en faire une chaîne bloquerait des quêtes libres.
`touch_ids.py` écrit donc `needs` (quête Papycha → quêtes requises) par cette
seule règle, et `TouchLocalization` les ajoute aux prérequis. Effet au-delà de
l'ordre : la quête n'est plus proposée comme faisable avant la précédente.

## D230 - Le mode Succès compte la récompense du succès qu'une suite termine

Demandé le 08/11/2026 (« si c'est pertinent fait tout ça », puis « go » sans
autre précision : les choix ci-dessous sont les miens). Le jeu donne pour
chaque succès des lignes de récompense (`AchievementRewards`) : XP, kamas,
objets, titres, au même modèle de coefficients que les étapes de quête.

- Seuls comptent les 85 succès sur 115 dont chaque objectif est une quête
  appariée de leur série (`whole` dans `assets/dofus-touch-ids.json`) : les
  autres demandent des donjons, des niveaux ou des quêtes que Papycha n'a
  pas, et finir la suite ne les termine pas.
- La lecture hebdomadaire des faits ajoute deux requêtes espacées :
  `Achievements` (ces 85 ids, pour leur niveau et leurs `rewardIds`), puis
  `AchievementRewards`. Un cache d'avant est relu une fois.
- Une suite termine le succès quand toute sa voie (`QuestPlayOrder.Way`) est
  dans la suite ou déjà terminée. Son XP s'ajoute alors au gain, donc au
  classement.
- Le jeu marque toutes les lignes de kamas et d'objets « liées au compte »,
  jamais celles d'XP. Les kamas du compte restent hors du classement (sinon
  l'équipe les compterait une fois par personnage) et s'affichent à part
  dans la bulle (« +35 184 kamas pour le compte »). Les objets et titres
  rejoignent le cadeau de la ligne.
- Formule supposée, non vérifiée : celle des étapes de quête (D218) au
  niveau du succès, durée 1, bonus d'XP compris. Pour « À l'ombre, depuis
  trop longtemps » au niveau 200 sans bonus : 5 000 000 XP et 35 184 kamas.
  À confirmer sur 2 ou 3 succès lus en jeu.

## D231 - Audit des données Papycha contre celles du jeu

Le 08/11/2026, à la demande (« check aussi si y a rien d'autres à
corriger »), le catalogue a été comparé aux données du jeu du 06/11/2026
(Quests, Achievements, AchievementObjectives), sans requête.

Corrigé :
- **« L'Ascension »** : les deux pages étaient appariées aux deux quêtes du
  jeu. La page 4272 est « L'Ascension. » (681, niveau 50, objectif de
  « Destinations Aventure ») ; la 23741, qui l'exige, est « L'Ascension »
  (1501, répétable 100-200). Les gains étaient sommés et la 23741 comptait
  à tort dans le succès.
- **Huit pages non appariées** alors que le jeu a la quête : les trois de
  « Sorcière malgré vous », « L'île des naufragés » et « Les Bellaphones »
  (ajoutées par l'API Papycha, absentes du catalogue embarqué),
  « Cueillette Estivale », « Eklate Vulkaine » et « Gare aux Krokilles »
  (une quête du jeu par tranche de niveau, comme Kapla). Appariées dans
  `build/touch-ids/manuel.json` ; une entrée à la main couvre aussi une page
  absente du catalogue embarqué. « Tampon saisonnier » devient un succès
  fait de quêtes (`whole`).
- **« Chaklaplop »** : Papycha écrit ainsi le prérequis d'« Ixchelonia, la
  tortue-lune ». Ajouté à la main dans `besoins` du même fichier, versé
  dans `needs`.
- **Prérequis qui est une alternative** : « La destinée » exige « La
  rivalité », que le jeu prend à sa place (un seul objectif
  `Qf=710|Qf=711|Qf=1316`). Elle n'était jamais faisable. `QuestNeeds` et
  `Previous` ignorent désormais une alternative de la quête ; c'est le seul
  cas du catalogue.

`touch_ids.py --series-only` recalcule maintenant tout sauf l'appariement
des noms, des donjons et des séries (liens, alternatives, rangs, besoins,
succès faits de quêtes) : 773 quêtes, 51 liens, 86 succès faits de quêtes.

Laissé, faute de preuve dans les données du jeu ou par choix :
- cycle « L'Etoile des Grincheux » et ses quatre répétables (Un drôle de
  Nowel) : le jeu dit que l'Étoile demande leurs sacs, pas lequel des deux
  sens Papycha a tort d'écrire ;
- « La fatalité » exige les deux quêtes d'alignement 1 (bontarien et
  brâkmarien) : sans doute un « ou » ;
- « Développement durable. » est rangé par Papycha dans « Agriculture et
  Alchimie », alors que le jeu en fait un objectif de « La maire dénie » ;
  le déplacer toucherait les voies au choix de la série ;
- 68 écarts de répétabilité, dont 29 quêtes d'événement que le jeu marque
  uniques alors qu'elles reviennent chaque année ;
- « Tampon saisonnier » rejoint les séries où un prérequis Papycha contredit
  l'ordre du jeu (« Eklate Vulkaine » après « Cratère d'admission ») ;
- les pages ajoutées par l'API n'ont pas de série chez Papycha, et le
  générateur ne les lie pas à leur succès.

Relecture du 08/11/2026 (relecteur neuf), corrigé :
- **Fin du succès** : la condition passait par `QuestPlayOrder.Way`, qui
  rend toute la série quand ses quêtes au choix n'ont pas de quête
  précédente (« Un nouveau départ » et ses quinze dévotions, « L'âme de
  glace ») ; il fallait alors les faire toutes, et le succès n'était jamais
  crédité. Même effet avec une page de la série qu'aucun objectif ne nomme
  (les Étoiles d'« Un drôle de Nowel »). `whole` donne maintenant, par
  succès, ses objectifs en listes de pages Papycha dont une suffit : la
  règle même du jeu (`Qf=A|Qf=B`).
- Un succès sans XP ni kamas à ce niveau n'est plus annoncé (« +0 XP »).
- La bulle écrit « ≈ » devant la récompense tant que la formule n'est pas
  vérifiée en jeu.
- Un prérequis ajouté par `needs` que Papycha donnait déjà n'est plus
  doublé, et le verrou ne marque plus « manquante » une alternative de la
  quête (« La rivalité » sous « La destinée »).
- `--series-only` sans `--dumps` s'arrête avec un message.

Laissé : la bulle du mode Équipe ne détaille pas la récompense (le gain est
la somme des personnages, chacun à son niveau) ; une page appariée à
plusieurs quêtes du jeu par tranche de niveau (« Joyeux Nowel », « Sauter le
pas du trépas », et maintenant « Eklate Vulkaine ») prend toujours les faits
de la première tranche, défaut antérieur à cette branche.

## D232 - Niveau minimum du jeu, répétables sous « Faisables », succès d'une quête

Le 08/11/2026, l'utilisateur trouve peu de lignes dans les Recommandées et voit
« Faisables » cacher les quêtes hebdomadaires. Diagnostic sur Falcom (193),
avec le vrai code et son suivi Papycha :

- **Niveau.** Une quête était cachée quand le niveau optimal de sa première
  étape dépassait celui du personnage. Ce n'est pas un minimum : « Distribution
  de marrons » a 200 et se fait dès 20 dans le jeu. 68 quêtes étaient cachées
  à tort au niveau 193. `QuestSummary.MinLevel` prend le niveau minimum de la
  première quête du jeu appariée (`TouchLocalization`), et
  `QuestProfit.AboveLevel` décide sur lui, le niveau optimal en repli sans les
  noms du jeu. Sert aux deux listes, aux suites de succès et aux « Suivantes ».
- **Répétables.** Pour un personnage que Papycha ne rend pas actif (aucune
  liste « disponibles »), « Faisables » passait par `IsDoable`, qui écarte les
  répétables : un effet de bord, contraire à D219 (« seuls l'horaire et la date
  cachent une quête »). Choix de l'utilisateur : visibles sous « Faisables »,
  toujours hors des Recommandées (`IsDoable(..., repeatables: true)` depuis
  `QuestTracking.Doable` seulement).
- **Succès d'une quête.** Une suite devait compter deux quêtes ; une quinzaine
  de séries n'en avaient plus qu'une, qui termine pourtant le succès et sa
  récompense. Choix de l'utilisateur : une quête seule fait une ligne quand
  elle termine le succès, et n'est pas une alternative (sinon les quinze
  dévotions d'« Un nouveau départ », que Papycha refuse d'enregistrer,
  feraient chacune une ligne pour toujours).

Effet pour Falcom : mode Succès 13 → 22 suites, « Faisables » 179 quêtes dont
81 répétables. Le reste du peu de lignes est voulu : 310 quêtes terminées, 8
lignes par onglet (D221).

**Formule vérifiée le 08/11/2026** (relevé de l'utilisateur, D230) : « Halte au
péage » pour Falcom 193 avec le Pack affiche 11 260 715 XP, 39 880 kamas et six
objets. Kamas et objets tombaient juste ; l'XP avait 2 de trop. Pour un succès,
le coefficient d'XP s'applique après le mélange des deux niveaux, pas avant
comme pour une étape de quête (`QuestRewards.AchievementExperience`, test sur
ce relevé). Le « ≈ » de la bulle est retiré. Un seul relevé au-dessus du niveau
du succès : un deuxième, à un autre niveau, confirmerait l'arrondi.

## D233 - Un iPhone ou un iPad est un compte, comme un téléphone Android

Demandé le 11/11/2026 : la ligne iPhone n'avait qu'« Ouvrir/Fermer », alors
qu'un compte Android a les onglets, F1-F8, Ctrl+Tab, le rangement, le plein
écran, le nom, la couleur, le verrou, les teams et le démarrage. L'utilisateur
veut tout ce que fait un compte Android, autant qu'iOS le permet, en une seule
version. Suite de D227. Spec et plan :
`docs/superpowers/specs/2026-11-11-iphone-as-account-design.md`,
`docs/superpowers/plans/2026-11-11-iphone-as-account.md`.

**Choix : un compte iOS et une seule liste de fenêtres de jeu.** Écartés :
faire passer la fenêtre iPhone pour une session scrcpy (chaque chemin adb
aurait visé l'UDID) et recopier chaque fonction pour l'iPhone (deux versions
qui divergent).

- **Compte.** `StoredInstance` et `DofusInstance` gagnent `Platform`
  (`Android` par défaut, `Ios`). Clé `UDID|0|ios`, `PackageName` fixé à
  `ios`, l'identifiant de DOFUS Touch à part (`IosBundleId`). Un appareil
  listé devient un compte la première fois qu'il est vu ; le balayage des
  profils Android ne l'oublie jamais, seul « Oublier » le fait.
- **Fenêtres.** `IGameWindow` (clé, poignée, format) couvre les sessions
  scrcpy et les fenêtres iPhone (`IosGameWindow`). Tout ce qui ne touche que
  la fenêtre la lit : Ctrl+Tab, F1-F8, Empiler, Côte à côte, En grille,
  tailles, plein écran, titre, couleur, place, ordre de la liste. Les chemins
  qui parlent au téléphone (écran, son, santé, surveillance du jeu,
  réouverture, relance) lisent les sessions scrcpy seules : aucune commande
  adb ni scrcpy ne reçoit un UDID. Le cas à part de l'iPhone dans la grille
  disparaît.
- **Vie de la fenêtre** (`IosWindowLife`) : ouverture, débranchement (la
  fenêtre attend à sa place, le temps de jeu s'arrête), retour, échec. Un flux
  arrêté par une erreur se rouvre comme une session Android (3 réouvertures,
  mêmes délais) ; un flux qui n'a jamais affiché d'image n'est pas réessayé.
  Fermé par sa croix, le compte quitte le démarrage suivant (D207) ; fermé par
  DT Hub, il suit les règles d'Android. « Fermer aussi le jeu sur le
  téléphone » s'applique.
- **Le jeu sur l'appareil.** Lister les applis, savoir si le jeu tourne, le
  lancer et l'arrêter passent par le processus `serve-web` lui-même : des
  adresses locales ajoutées par `MirrorBootstrap` sur un port de commande
  réutilisent son tunnel (deux tunnels sur un appareil : inconnu, pas
  essayable ici). DOFUS Touch est cherché par son nom dans la liste des
  applis puis gardé dans le compte ; absent, la fenêtre s'ouvre quand même et
  la ligne dit « DOFUS Touch non installé ». Lancement avec
  `kill_existing=False`, pour ne pas relancer un jeu déjà ouvert.
- **Onglets.** La fenêtre iPhone existante est accrochée au cadre comme une
  fenêtre scrcpy (`SetParent`, `WS_CHILD`), validé sur un faux serveur avant
  d'écrire le reste. Accrochée, elle ne se redimensionne plus : son format
  passe au cadre, qui suit la rotation. Le relâchement des appuis tenus part
  au changement d'onglet et quand le cadre perd le premier plan. Débranché,
  l'onglet attend avec un texte iPhone (pas celui du Wi-Fi d'Android).
- **Ligne.** Même modèle de ligne qu'Android, sous l'en-tête de l'appareil
  (« iPadOS 27.2.1 », USB). Masqués pour iOS : qualité, distance, format du
  téléphone, mode de jeu, rendu réduit, « + » et le lien d'écran éteint
  (l'iPhone se tamise par sa fenêtre ou Ctrl+E). Un appareil sous iOS 27 ne
  s'ouvre jamais, par aucun chemin.
- **iPad sans son** (branche `fix/ipad-sans-son`, 8fb51e9, incluse) : un iPad
  Pro M4 en iPadOS 27.2.1 montrait son écran sans prendre un clic ; le son,
  ajouté en 0.14.5, était la seule différence avec l'iPhone qui prenait les
  clics. L'iPad s'ouvre sans son ; le son revient quand un appareil confirme.

**Ce qu'iOS ne permet pas** : plusieurs comptes sur un appareil (ni profils,
ni écrans virtuels), éteindre l'écran (on le tamise), la batterie, la chaleur
et le Wi-Fi dans le titre, le maintien éveillé, les iPhone en Wi-Fi (USB
seulement). macOS et Linux restent sans iPhone.

**Vérifié** le 11/11/2026 :
- tests unitaires (comptes, liste de fenêtres, vie de la fenêtre, temps de
  jeu, partage d'un lancement, ligne, onglets en attente, lecture de la liste
  des applis) ; build sans avertissement, format propre ;
- les adresses du jeu, servies par le vrai script de démarrage avec un faux
  service d'applis : liste, en cours, lancement, arrêt, refus d'une autre
  origine ;
- sur faux serveur (`C:\Dev\dthub-uia\ipadclic7`), deux vraies fenêtres
  iPhone : accrochées au cadre, appui posté depuis l'onglet, rotation suivie
  par le cadre, onglet en attente au débranchement, réouverture échangée dans
  son onglet, décrochage au bon format, fermeture par la croix de l'onglet ;
- le rendu de la liste avec de vraies lignes iPhone, iPad et Android ;
- la version de dev sur le PC avec le Xiaomi 13T Pro : Cra et Iop ouverts en
  onglets, Iop sorti puis réduit puis remis en onglet, Côte à côte et Empiler,
  Iop fermé par sa ligne puis rouvert, Quitter. Aucun avertissement ni erreur
  que la 0.14.6 ne produit pas.

**Non vérifié, faute d'iPhone ou d'iPad en iOS 27** : les appuis réels (un
iPad sans son prend-il enfin les clics ?), le nom exact « DOFUS Touch » dans
la liste des applis, les noms des champs de la liste des processus (si le jeu
paraît toujours arrêté, relire `list-apps` et `list-processes`), le
comportement de `kill_existing=False` sur un jeu ouvert, un second service
ouvert à côté du flux, le débranchement dans un onglet, Ctrl+E et les
raccourcis clavier sur un onglet iOS, le plein écran avec un onglet iOS. Le
premier joueur équipé fera l'essai, comme pour D227.

**Limites connues** : « Oublier » un iPhone encore branché ne tient qu'en
mémoire (il revient après un redémarrage de DT Hub s'il est toujours
branché) ; l'icône de la ligne est celle d'un compte Android, aucune sans
compte Android ; la ligne dit « ouvert » sans le chrono des sessions Android ;
une fenêtre rouverte peut apparaître un instant libre avant de rejoindre son
onglet.

**Retour du 12/11/2026 (0.15.1), premier joueur iPad et iPhone en 0.15.0 :**
- Le jeu ne se lançait ni ne s'arrêtait : DT Hub envoyait le corps des
  commandes en morceaux, sans `Content-Length`, et le serveur de l'outil, qui
  lit le corps par cette longueur, recevait un corps vide (`KeyError('bundle')`).
  Le corps part maintenant avec sa longueur.
- Sur l'iPad en paysage, seul le centre de l'écran répondait. L'iPad envoie
  une image en paysage et la page de l'outil mesure le clic sur cette image,
  alors que l'écran tactile compte dans son propre portrait : un clic tourné
  d'un quart de tour autour du centre. La page marque le clic mesuré sur une
  image en paysage, et l'outil le retourne avec l'orientation de l'interface
  lue auprès de SpringBoard (3 : paysage côté accueil à droite, 4 : l'autre),
  relue au plus toutes les 2 s. Sans orientation lisible, le clic part comme
  avant. Le sens des deux paysages reste à confirmer sur l'appareil.
- Le son n'était pas en cause : l'outil démarre le son de l'appareil quel que
  soit `--no-audio`, qui ne règle que la lecture dans la page. L'iPad a de
  nouveau son son sur le PC.

## D234 - Image HD de l'iPhone et de l'iPad : une exception bornée à l'élévation

Demandé le 12/11/2026 : l'image d'un iPhone ou d'un iPad dans DT Hub est
« moche et étirée ». Mesuré le jour même sur un banc : l'affichage de DT Hub
n'ajoute presque rien à la perte, elle vient de l'appareil. Par DisplayService
(le chemin de D227), iOS plafonne son encodeur HEVC vers 6 Mbit/s et baisse la
résolution quand l'écran bouge ; aucun réglage ne le relève. La capture USB de
QuickTime passe par un autre encodeur et envoie du H.264 à la résolution
native. Spec : `docs/superpowers/specs/2026-11-12-iphone-hd-picture-design.md`.
Suite de D227 et de D233.

**Choix : une capture QuickTime dans le processus Python déjà lancé, à la
demande du joueur.** Sous Windows, elle exige le filtre libusb-win32 sur
l'appareil, donc une élévation, ce que `AGENTS.md` interdit et que
`docs/CONFIANCE.md` promettait de ne jamais demander. Le propriétaire a tranché
pour une exception bornée :
- sur demande seulement : la case « Image HD (iPhone et iPad) », décochée par
  défaut ; DT Hub explique ce qu'il installe avant que Windows demande ;
- une élévation par appareil Apple pour installer le filtre, sur ces appareils
  seulement (`USB\VID_05AC&PID_xxxx`, parent composite, id exact en
  majuscules), et une par appareil pour le retirer si le joueur décoche et
  accepte ; un appareil branché plus tard demande « Activer » ;
- les binaires viennent de `build/dependencies.json` (libusb-win32, hash
  vérifié) ; le filtre se pose par-dessus le pilote d'Apple et ne le remplace
  pas : les clics, les touches et les commandes du jeu passent comme avant ;
- un appareil branché plus tard n'est jamais filtré seul : la ligne « n
  appareil(s) à activer » et le bouton « Activer » le font, à la demande ;
- le chemin d'avant reste le défaut et le repli : toute panne avant la première
  image rend la fenêtre à DisplayService.

Écartés : une version en C# (LibUsbDotNet, page et décodeur à soi), deux fois le
travail pour la même image ; lancer le binaire d'un autre projet (iPhoneMirror,
ZenLink en GPLv3, source non officielle) ; remplacer le pilote d'Apple à la
Zadig, qui coupe les clics.

**Mise en place (ViewModel).** Cocher demande confirmation, cherche les
appareils Apple branchés (aucun : « Branche ton iPhone... », case décochée),
puis installe sur ceux qui n'ont pas encore le filtre, un par un ; ceux qui
l'ont déjà sont enregistrés sans être réinstallés. Refus de Windows ou échec
(téléchargement, fichier absent, annulation) : message, case décochée ; les ids
déjà installés restent enregistrés, pour pouvoir être retirés. Décocher
enregistre `false` et propose de retirer le filtre ; les ids ne s'effacent
que si le retrait a réussi. La case n'existe que sous Windows, le ViewModel
partagé avec le Mac prend le pilote en option. La ligne « à activer » ne
s'affiche que case cochée.

**Livrée sans essai préalable, montrée aux seuls joueurs iOS (12/11/2026).**
Le propriétaire a choisi de la livrer dans la version suivante plutôt que par
une version d'essai à part : la case n'apparaît qu'à un joueur qui a un compte
iPhone ou iPad, ou qui a encore l'option cochée ou un pilote à retirer
(`IosHdVisibility`). Les joueurs Android ne la voient jamais.

**Garde-fous, valables pour toute évolution :**
- aucune élévation que le joueur n'a pas demandée, aucun pilote sur un
  appareil qui n'est pas d'Apple ;
- un joueur qui laisse Image HD décochée ne voit aucun changement et n'est
  jamais invité à élever ;
- `dthub_quicktime.py` et pyusb (haché) sont les seuls ajouts Python.

**Non vérifié, faute d'iPhone ou d'iPad sous la main** : tout ce qui touche
l'appareil. La signature du pilote sous Windows 11 avec le démarrage sécurisé,
l'enchaînement de la configuration cachée, le H.264 réel (orientation,
images clés), la coexistence de la capture et du flux DisplayService, la
chaleur d'un second encodeur. Le premier joueur équipé fera l'essai, comme
pour D227. Le risque principal : la décision a été prise sans comparer les deux
chemins sur un appareil.

## D235 - Une coupure garde le jeu, et le premier plan est aussi relu

**Date** : 2026-11-14. Revient sur D202 (« chaque ouverture relance le jeu ») pour la reprise.

Un joueur, trois comptes sur une tablette : un lien USB qui lâche une seconde
déconnectait les trois en plein combat. Mesuré sur le 13T Pro (Android 16) :
sans `--no-vd-destroy-content`, Android **détruit** le jeu quand l'écran virtuel
part avec la liaison (`wm_destroy_activity … removeTaskDisplayArea`), puis la
réouverture l'arrêtait et le relançait.

**Choix.** L'écran virtuel rend son jeu à l'écran du téléphone ; une fin sur
liaison perdue n'arrête plus le jeu ; la réouverture (et l'ouverture avec
« Fermer aussi le jeu » décoché) le renvoie par `am display move-stack`, puis
change la taille de l'écran d'un pixel et la rétablit, une seconde après :
revenu de l'écran à 480 ppp, le jeu dessinait dans un coin (203/480), et
HyperOS lui laissait une barre d'état figée. Un changement de **densité**
recréait l'activité, donc déconnectait : écarté. Sans jeu gardé, ou si le
déplacement échoue, l'ancien chemin (arrêt puis lancement) reste. Vérifié :
deux comptes connectés ont traversé 1 min 37 de coupure dans DT Hub.

**Ctrl+Tab mort.** Ouvrir ou rouvrir des onglets sans être au premier plan
rend le cadre actif dans son programme sans le premier plan ; un clic le met
alors au premier plan **sans** EVENT_SYSTEM_FOREGROUND (relevé indépendant :
premier plan changé, aucun événement). Le fil des raccourcis relit donc aussi
le premier plan toutes les 200 ms. Non revu en vrai après le correctif :
l'état ne s'est plus reformé à la demande.

## D236 - Sans garde du jeu sur les Samsung qui plantent

**Date** : 2026-11-14. Complète D235.

Dès la 0.15.3, une Galaxy Tab A8 (SM-X200, Android 14) refusait chaque
ouverture, en Wi-Fi comme en USB : `stack corruption detected
(-fstack-protector)` puis `Aborted` côté serveur. Bug Samsung connu de scrcpy
(#2841, #6781, #6900) : l'encodeur recopie la ligne de commande d'`app_process`
dans un tampon fixe, et `vd_destroy_content=false` l'allonge de 25 caractères.
La 0.15.2 ouvrait la même tablette le même soir.

**Choix.** Sur ce message, l'ouverture est refaite aussitôt sans
`--no-vd-destroy-content`, et l'appareil s'en passe jusqu'au redémarrage de
DT Hub. Les autres gardent le jeu à la coupure. Non reproduit faute de
Samsung sous Android 14 : déduit du journal du joueur.

## D237 - Couper l'optimisation des jeux Samsung depuis DT Hub

**Date** : 2026-11-24. Complète D203.

Un joueur sur Galaxy S21 FE (SM-G990B2, Android 16) voyait l'original du jeu
flou sur le PC, et la copie du profil pro nette. DT Hub envoyait la même image
aux deux (1912x976, 12316 kb/s), et le mode de jeu Android était `standard`
sur les deux profils : D203 n'y pouvait rien. Une copie renommée
(`com.ankama.dofustouch.clone1`) sur le même profil principal était nette.
`pm disable-user --user 0 com.samsung.android.game.gos`, puis un redémarrage,
ont rendu l'original net. Le service d'optimisation des jeux de Samsung (GOS)
réduit donc la résolution du jeu reconnu par son nom, sur le profil principal
seulement, hors des modes de jeu. La couche du jeu se lit `couche ?` sur ces
Samsung : l'alerte 75 % ne le voit pas.

**Choix.** L'état de GOS (actif, coupé, absent) est lu une fois par connexion
d'un Samsung, et inscrit au journal. Le menu du compte propose « Désactiver »
seulement pour l'original sur le profil 0 d'un Samsung où GOS est actif, après
confirmation, et « Réactiver » tant qu'il est coupé. DT Hub relit l'état après
la commande plutôt que de croire sa réponse, et demande de redémarrer le
téléphone.

**Écarté.** Couper GOS d'office, le remettre après une mise à jour Samsung,
mesurer la résolution réelle du jeu, les autres marques.

**Non vérifié** sur un téléphone : que toutes les versions de One UI acceptent
`disable-user`, et que le redémarrage soit nécessaire (c'est ce qui a marché).

**Profil 0.** Le profil principal est pris comme `--user 0`, comme le fait
déjà `cmd game list-modes` (D203). Un Samsung n'a pas d'utilisateur système
sans écran, et GOS vit sur ce profil. Si DT Hub gagne un jour une tablette où
le principal n'est pas 0, la section ne s'affichera pas : rien ne casse.

**Limite connue.** « Réactiver » vit sur la ligne de l'original. Si le joueur
le désinstalle après avoir coupé GOS, il ne peut le remettre qu'à la main
(`adb shell pm enable com.samsung.android.game.gos`).

## D238 - Les guides de Papycha et une recherche au-delà des titres

**Date** : 2026-11-29. Complète D199.

Un joueur disait qu'il manquait « la quête de Kanniboul ». Rien ne manquait au
catalogue : c'est « T'as les boules », que la recherche ne trouvait pas parce
qu'elle ne lit que les titres. Il pensait au guide « Comment obtenir un Masque
Kanniboul », une page que l'API publique de Papycha ne sert pas, comme une
centaine d'autres (guides, tutoriels, métiers, armes légendaires) et cinq
quêtes.

**Choix.** Avec l'accord de Papycha, confirmé par l'utilisateur le 29/11/2026,
la liste de ces pages est relevée une fois (titre et adresse, jamais le
contenu), rangée à la main en dix rubriques, et embarquée
(`assets/papycha-guides.json`). Elle se pose sur le catalogue à chaque
construction de la vue, sans jamais entrer dans le cache : une version qui la
change change ce que voit chaque joueur. Un guide que l'API sert comme chemin
n'apparaît qu'une fois, sous Guides ; une quête que l'API sert l'emporte sur
celle de la liste. Les cinq quêtes portent l'identifiant de leur article, pour
le suivi.

La recherche lit aussi le PNJ de départ et les objectifs du jeu d'une quête
(dans la langue de l'interface, sans nouvelle requête au serveur du jeu), le
boss, le PNJ et la clef d'un donjon, la rubrique d'un guide. Les titres qui
correspondent restent devant ; les autres disent pourquoi ils sont trouvés.
La zone d'une quête ne la fait toujours pas trouver (voir le commentaire de
`QuestSearch.Matches`).

**Écarté.** Lire le plan du site à chaque lancement : rangement fragile par
règles sur les adresses, et plus de lecture du site que l'accord n'en
demande.

