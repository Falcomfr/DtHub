# Journal des modifications

Traduction française de [CHANGELOG.md](CHANGELOG.md), version par version, à
partir de la 0.3.0. Chaque section est jointe à la livraison
sous le nom `notes.fr.md` : c'est elle que l'application affiche en français,
et elle qu'annonce le salon Discord.

Les rubriques suivent celles de l'anglais : `### Ajouté`, `### Modifié`,
`### Supprimé`, `### Corrigé`.

Une entrée tient en une ligne courte qui dit ce que le joueur y gagne ; le
pourquoi reste dans les commits et dans `docs/DECISIONS.md`.

## [Unreleased]

### Modifié

- L'outil adb d'Android passe en platform-tools 37.0.4, téléchargé chez Google au premier lancement.
- L'outil qui installe la fenêtre iPhone passe en uv 0.14.0.

## [0.15.10] - 2026-12-13

### Corrigé

- Une copie de DOFUS Touch désinstallée du téléphone, ou une appli ajoutée par « + » puis désinstallée, ne reste plus dans la liste, où la lancer ouvrait une page noire.

## [0.15.9] - 2026-12-11

### Corrigé

- La fenêtre « En attente du téléphone » ne recouvre plus le jeu pour un accroc Wi-Fi de quelques secondes ; elle s'affiche maintenant après environ six secondes sans réponse, et le journal note quand.

## [0.15.8] - 2026-12-08

### Modifié

- Quand le téléphone n'ouvre pas son écran virtuel à temps, le message conseille maintenant de le redémarrer complètement.
- L'outil adb d'Android passe en platform-tools 37.0.3, téléchargé chez Google au premier lancement.
- Si Google retire la version d'adb attendue, DT Hub reprend celle qu'il avait déjà installée au lieu d'empêcher de lancer le jeu.

### Corrigé

- La fenêtre « En attente du téléphone » ne surgit plus un instant devant le jeu quand DT Hub est occupé (en ouvrant d'autres comptes par exemple) alors que la liaison Wi-Fi tient.

## [0.15.7] - 2026-11-29

### Ajouté

- La fenêtre des guides a une branche Guides : les guides, tutoriels, pages de métiers et d'armes légendaires de Papycha, rangés par sujet, et cinq quêtes qui manquaient à la liste (Troubles à Bonta, Troubles à Brâkmar, La fête aux tire-fesses, La source des sentiments, Vols à la charrette).

### Modifié

- La recherche des guides trouve aussi une quête par son PNJ de départ ou ses objectifs (« kanniboul » trouve « T'as les boules »), un donjon par son boss, son PNJ ou sa clef, et un guide par son sujet. Les titres qui correspondent passent toujours en premier ; les autres disent pourquoi ils sont trouvés.

## [0.15.6] - 2026-11-27

### Ajouté

- Sur un Samsung où le jeu est flou sur le PC, les réglages du compte peuvent couper l'optimisation des jeux Samsung, qui le dessinait en résolution réduite, et la remettre.

### Modifié

- Sur un Samsung qui ferme son Dossier sécurisé au PC, le conseil propose désormais DTCloner, l'appli gratuite de Lomitall qui crée une copie du jeu par compte, à la place de Parallel Space.

### Corrigé

- Un appareil qui n'arrive pas à envoyer l'image d'une fenêtre de plus (son encodeur vidéo lâche, vu sur une Galaxy Tab A9+) ne rouvre plus cette fenêtre sans fin, le jeu clignotant sur l'écran de l'appareil : la fenêtre est rouverte une fois en plus petit, puis DT Hub dit pourquoi elle s'est fermée et quoi faire, au lieu d'une connexion perdue.

## [0.15.5] - 2026-11-20

### Corrigé

- Sur un PC sans sortie son (ni haut-parleurs ni casque), chaque fenêtre de jeu se refermait dès son ouverture, avec « Une erreur est survenue lors de la communication avec le téléphone » : le jeu s'ouvre désormais sans le son, et DT Hub dit pourquoi.
- Guides > Recommandées ne reste plus bloqué une fois par semaine sur « Lecture des données du jeu » : les données de la semaine passée classent les quêtes tout de suite, pendant la nouvelle lecture.

## [0.15.4] - 2026-11-14

### Corrigé

- Certaines tablettes Samsung (vu sur une Galaxy Tab A8 sous Android 14) n'ouvraient plus du tout le jeu depuis la 0.15.3, avec « Le téléphone s'est déconnecté pendant la session » : DT Hub relance aussitôt l'ouverture sans l'option qui faisait planter la tablette.

## [0.15.3] - 2026-11-14

### Modifié

- Avec « Fermer aussi le jeu sur le téléphone » décoché, rouvrir la fenêtre d'un compte retrouve le jeu resté ouvert, personnage toujours connecté, au lieu de le relancer.

### Corrigé

- Une courte coupure de la liaison avec le téléphone (USB ou Wi-Fi) ne déconnecte plus les comptes : leurs fenêtres se rouvrent sur le jeu resté ouvert sur le téléphone, même en plein combat.
- Ctrl+Tab et les autres raccourcis ne restent plus inactifs quand les fenêtres de jeu s'ouvrent ou se rouvrent alors que DT Hub n'est pas au premier plan ; plus besoin de cliquer ailleurs puis de revenir.
- Un téléphone que Windows lit sans son numéro de série, signe d'un câble ou d'un port USB défaillant, reçoit maintenant le conseil de changer de câble ou de port.
- iPhone et iPad : une installation interrompue des outils iPhone ne les laisse plus en panne pour de bon ; l'essai suivant les réinstalle.

## [0.15.2] - 2026-11-12

### Ajouté

- iPhone et iPad : un réglage « Image HD » affiche l'écran en pleine définition par le câble USB, bien plus net ; il installe une fois un petit pilote USB sur l'appareil, avec l'autorisation de Windows. Seuls les joueurs qui ont un iPhone ou un iPad le voient.
- « Afficher les nouveautés après une mise à jour » peut se décocher, et « Voir les nouveautés » les montre sur GitHub, dans votre langue.

### Modifié

- Un iPhone et un iPad ouverts ensemble prennent maintenant la même hauteur avec une taille (Ctrl+1 à Ctrl+4, le curseur) et quand on les replace depuis « Replacer les fenêtres de jeu », chacun gardant sa forme.

### Corrigé

- L'image d'un iPhone ou d'un iPad n'a plus de fine bande le long d'un bord, et un clic près de ce bord tombe là où l'on clique.

## [0.15.1] - 2026-11-12

### Corrigé

- DT Hub ouvre et ferme DOFUS Touch sur l'iPhone et l'iPad : chaque commande échouait.
- Sur un iPad en paysage, un clic tombe là où l'on clique, et plus seulement au milieu de l'écran.
- Le son de l'iPad sort de nouveau sur le PC.

## [0.15.0] - 2026-11-11

### Ajouté

- Un iPhone ou un iPad est un compte de la liste des appareils, comme un téléphone Android : ouvrir, fermer, renommer, couleur, verrou, touche F, temps de jeu de la semaine et ligne d'état.
- Les comptes iPhone et iPad s'ouvrent au démarrage et avec les teams ; fermé par sa croix, un compte quitte le démarrage suivant, comme sur Android.
- Les fenêtres iPhone et iPad suivent Ctrl+Tab, F1-F8, Empiler, Côte à côte, En grille, les tailles et le plein écran avec les autres fenêtres de jeu.
- Un iPhone ou un iPad peut entrer dans le cadre à onglets, à côté des comptes Android.
- DT Hub lance DOFUS Touch sur l'iPhone ou l'iPad à l'ouverture de sa fenêtre, et le bouton de relance de la ligne y relance le jeu.
- « Fermer aussi le jeu sur le téléphone » ferme aussi DOFUS Touch sur l'iPhone ou l'iPad.
- Une fenêtre iPhone ou iPad arrêtée par une erreur se rouvre seule, comme une fenêtre Android ; si elle n'y arrive pas, le panneau dit pourquoi.

### Corrigé

- Sur iPad, l'écran s'ouvre sans le son pour que les clics passent de nouveau.

## [0.14.6] - 2026-11-11

### Corrigé

- Les comptes du cadre à onglets ont tous la même taille d'image : un onglet était plus étroit de quelques pixels et le cadre sautait à chaque changement.
- Ctrl+E et les autres raccourcis marchent quand la fenêtre iPhone est au premier plan.
- Masquer le panneau pendant « Rouvrir maintenant » ne ferme plus DT Hub.
- Une fenêtre de jeu fermée par sa croix pendant qu'une team s'ouvre encore ne revient plus au démarrage suivant.
- Une fenêtre de jeu réduite rejoint bien le cadre à onglets quand on clique sur son bouton onglets.
- Fermer une fenêtre sur un téléphone n'attend plus une ouverture lente sur un autre téléphone.
- Lancer DT Hub pendant qu'il se ferme encore l'ouvre au lieu de ne rien faire.
- La place des fenêtres et les réglages sont enregistrés même quand un antivirus tient le fichier de réglages un instant.
- Les raccourcis ne restent plus éteints, panneau au premier plan, après l'ouverture d'une team.
- Changer le mode de jeu et vérifier l'image du jeu marchent sur un téléphone connecté en Wi-Fi sous son nom réseau.
- DT Hub n'accumule plus les connexions fermées pendant une longue soirée de coupures Wi-Fi, et ses raccourcis tiennent sur les très longues sessions.

## [0.14.5] - 2026-11-10

### Ajouté

- Le son de l'iPhone sort sur le PC.
- « Éteindre l'écran du téléphone », Ctrl+E sur la fenêtre iPhone et un bouton ☾ baissent la luminosité de l'iPhone au minimum : iOS ne permet pas de l'éteindre pendant qu'il est affiché.
- Un iPhone ou un iPad trop ancien dit sa version, qu'il lui faut iOS ou iPadOS 27 et comment le mettre à jour.
- Sous Linux, une nouvelle version est annoncée, avec la ligne qui l'installe.

### Corrigé

- Un iPhone débranché ne laisse plus une image figée : la fenêtre dit de le rebrancher et se rouvre seule à sa place.
- Ctrl+L, Ctrl+S et Ctrl+H sur la fenêtre iPhone ne verrouillent plus l'iPhone et ne lancent plus Siri ni l'accueil.
- Les caractères tapés avec AltGr (@, #, {, }) arrivent sur l'iPhone.
- Les messages iPhone sur un micro ou une caméra occupés, un montage sans Internet ou un délai dépassé sont traduits.
- La liste des appareils ne reste plus bloquée pendant la préparation d'un iPhone.
- Sous Linux, relancer DT Hub réveille celui qui est déjà ouvert au lieu de rouvrir chaque compte une seconde fois.
- Sous Linux, les fenêtres de jeu se placent aussi sous Wayland, le bouton onglets qui ouvrait un cadre vide est caché, et l'entrée de menu garde son icône dans le dock.

## [0.14.4] - 2026-11-10

### Ajouté

- Les iPhone et iPad apparaissent dans la liste des appareils, avec un bouton Ouvrir/Fermer, et la grille range leurs fenêtres après celles des téléphones.

### Corrigé

- La fenêtre iPhone prend la forme de l'écran, sans bandes noires, et un bouton sur l'écran remet DOFUS Touch droit, en paysage.
- Un clic droit sur l'écran de l'iPhone ne le renvoie plus à l'accueil, et taper « ? » ne bloque plus le clavier.

## [0.14.2] - 2026-11-09

### Corrigé

- En mode onglets, le jeu ne se fige plus par moments quand le panneau est ouvert : les clics passent aussi vite qu'en fenêtres flottantes.
- La fenêtre iPhone montre tout l'écran, et plus seulement son haut.
- Quand l'installation des outils iPhone échoue, l'essai suivant les retélécharge au lieu d'échouer de la même façon.
- La fenêtre iPhone dit quand le composant WebView2 de Microsoft est absent ou abîmé, et comment le réparer.

## [0.14.1] - 2026-11-09

### Corrigé

- L'application télécharge de nouveau l'outil adb d'Android : Google a retiré platform-tools 37.0.2, DT Hub revient en 37.0.1 et le téléchargement n'échoue plus.

## [0.14.0] - 2026-11-08

### Ajouté

- Dans le mode Succès des quêtes recommandées, une suite qui termine son succès compte aussi l'XP que le succès rapporte ; les kamas que le jeu verse au compte s'affichent à part, au survol.
- Le mode Succès montre aussi une quête seule quand elle termine son succès, avec la récompense.

### Modifié

- L'outil adb d'Android passe en platform-tools 37.0.2, téléchargé chez Google au premier lancement.

### Corrigé

- Les quêtes d'un succès suivent l'ordre du jeu : certaines arrivaient trop tôt quand Papycha ne leur donnait pas de prérequis, comme « Le Fil d'Adrian » avant « Dédale au pluriel » (36 succès sur 96).
- Les deux pages « L'Ascension » ont chacune leur quête, leurs gains ne s'additionnent plus, et huit quêtes que les données du jeu n'atteignaient pas, dont cinq ajoutées depuis par Papycha, prennent leurs noms, niveaux et récompenses dans le jeu. « Ixchelonia, la tortue-lune » n'est plus proposée avant « Chaklaplok », et « La destinée » peut de nouveau être proposée.
- Une quête n'est plus cachée sous le niveau optimal de sa première étape mais sous le niveau minimum du jeu : 68 quêtes réapparaissent au niveau 193, comme « Distribution de marrons », faisable dès le niveau 20.
- « Faisables » garde les quêtes répétables (quotidiennes, hebdomadaires, saisonnières) : elles se font. Elles restent hors des quêtes recommandées.

## [0.13.2] - 2026-11-05

### Corrigé

- Glisser un compte dans la liste le dépose là où s'affiche le trait bleu, où que l'on lâche dans la liste : lâché sur un nom, un bouton ou entre deux lignes, le déplacement se perdait et il fallait le refaire.

## [0.13.1] - 2026-11-05

### Modifié

- Quand les comptes d'un téléphone sont coupés par ceux d'un autre dans la liste, la deuxième partie s'affiche « ↳ téléphone · suite » au lieu de ressembler à un second téléphone ; son infobulle dit ce que règle l'ordre de la liste.

## [0.13.0] - 2026-11-05

### Ajouté

- DT Hub sur Mac (puce Apple, macOS 14 ou plus récent) : une ligne dans le Terminal l'installe, puis il se met à jour tout seul. Marche à suivre sur dthub.app.
- DT Hub sur Linux (64 bits) : une ligne dans un terminal l'installe ; relancez-la pour mettre à jour. Pas encore de raccourcis globaux ni d'onglets.

### Modifié

- Le site propose le téléchargement qui convient à votre ordinateur : Windows, Mac ou Linux.

### Corrigé

- Les 32 quêtes « On recherche… » n'apparaissent plus parmi les donjons.

## [0.12.2] - 2026-11-01

### Corrigé

- Un téléphone froid n'affiche plus « Téléphone trop chaud, fortement bridé » : Android peut garder cet état longtemps après la dernière partie.
- « Ce téléphone refuse les clics » disparaît en 30 s une fois le réglage activé, sans débrancher le téléphone.

## [0.12.1] - 2026-10-28

### Corrigé

- Sous Android 14 et avant, le téléphone ou la tablette ne se met plus en veille pendant que vous jouez : endormi, il ne transmettait plus vos clics au jeu.

## [0.12.0] - 2026-10-27

### Ajouté

- Quand la liaison Wi-Fi d'un téléphone se coupe, son onglet ou sa fenêtre affiche « En attente du téléphone » à la place du jeu, et le jeu y revient.
- Un jeu qui plante ou qu'Android ferme sur le téléphone est relancé dans sa fenêtre ; s'il replante dans les 10 minutes, le panneau le signale.

### Modifié

- Une coupure Wi-Fi ne fait plus surgir le panneau : le téléphone est reconnecté en arrière-plan.

### Corrigé

- Après une coupure Wi-Fi, le téléphone revient tout seul, sans devoir couper puis réactiver le débogage sans fil (cassé depuis la 0.10.0).
- Une liaison Wi-Fi qui ne répond plus est rouverte au bout de 15 s au lieu de laisser une fenêtre grise.
- Une fenêtre de jeu fermée par un plantage de la recopie d'écran est rouverte, et le compte reste dans le prochain démarrage.
- Au démarrage, un compte dont le téléphone n'est pas encore reconnecté a droit à une tentative de reconnexion de plus.
- Avec plusieurs écrans, les fenêtres en plein écran rouvrent sur l'écran où elles étaient.
- Les messages sur une coupure Wi-Fi ne demandent plus d'arrêter le jeu.
- L'aide ouverte depuis un téléphone déconnecté commence à la première étape.

## [0.11.1] - 2026-10-24

### Corrigé

- La liste « Au démarrage » affiche de nouveau votre choix, et ne se referme plus toute seule quand elle est ouverte.

## [0.11.0] - 2026-10-24

### Ajouté

- Les guides de quête affichent les récompenses (XP, kamas, objets) calculées pour le niveau de votre personnage, avec une case de niveau et de Bonus Pack.
- Chaque liste de quêtes donne l'XP, les kamas et un temps estimé pour chaque quête ; une icône cadeau liste les autres récompenses.
- Survolez une quête pour savoir où trouver les objets qu'elle demande : monstres, récolte, fabrication, archimonstres et leurs zones.
- Nouvelle vue « Recommandées » : les quêtes les plus rentables à faire maintenant, en onglets XP et Kamas, classées par gain à la minute.
- « Recommandées » a un mode « Succès », la suite d'une série avec gains et temps additionnés, une ligne par voie quand le jeu laisse le choix, et une vue « Équipe » pour plusieurs personnages.
- Les donjons qui terminent plusieurs quêtes recommandées apparaissent dans la liste, avec le nombre de quêtes qu'ils terminent.
- Un seul bouton « Faisables » remplace « À faire » et « Accessibles » : seulement les quêtes que votre personnage peut faire maintenant.
- Marquer beaucoup de quêtes terminées d'un coup, par sélection ou pour un succès entier.
- Un jeu ouvert en fenêtré qui garde des bandes noires en plein écran propose de se rouvrir.

### Modifié

- Le cadenas des prérequis n'apparaît plus que s'il en manque un, et les lignes des listes sont plus serrées et alignées.
- « Rouvrir maintenant » rouvre aussi les outils (DTStuff, OcrApp…) avec les nouveaux réglages.

### Corrigé

- Masquer puis rouvrir le guide au raccourci revient sur la quête que vous lisiez, au lieu de la liste.
- Dans une série à voies au choix, comme « Agriculture ou alchimie », les quêtes précédente et suivante et les places suivent votre voie.
- Fermer le jeu qui porte le son avec DTStuff ouvert ne fait plus sortir le son deux fois, et fermer un compte ou quitter n'attend plus le relais son.
- Une mise à jour interrompue reprend son téléchargement, et un remplacement raté ne laisse plus DT Hub sans programme.
- Plus de fausse alerte « jeu muet » à la réouverture d'un téléphone.
- Le choix « Au démarrage » et la rotation de DTStuff disent maintenant quand ils échouent.
- Un cadre à onglets créé pendant le plein écran s'ouvre en plein écran.
- Plus d'espace sous « Associer un nouvel appareil ».

## [0.10.5] - 2026-10-22

### Ajouté

- DTStuff peut s'ouvrir en paysage : le nouveau bouton sur sa tuile, dans le menu des outils, le bascule et le rouvre s'il est ouvert.

## [0.10.4] - 2026-10-22

### Ajouté

- Une définition 1366 x 768 dans la qualité personnalisée.

### Modifié

- Changer un réglage ne rouvre plus les fenêtres de jeu en déconnectant les comptes : un bouton « Rouvrir maintenant » l'applique quand vous le choisissez.

## [0.10.3] - 2026-10-22

### Corrigé

- Les listes de guides ne gardent plus un espace vide avant le nom des quêtes quand aucune n'a de niveau ni de marque de suivi.

## [0.10.2] - 2026-10-22

### Corrigé

- La liste des guides ne laisse plus un grand espace entre le niveau d'une quête et son nom.
- Les guides s'ouvrent aussitôt sur la liste gardée de la fois précédente, au lieu d'attendre la réponse de papycha.fr.

## [0.10.1] - 2026-10-22

### Ajouté

- Un nouveau choix « Ne rien ouvrir » au démarrage permet à DT Hub de se lancer sans ouvrir aucun jeu, pour ceux qui préfèrent lancer leurs comptes eux-mêmes.

### Corrigé

- La team de démarrage garde désormais la qualité et les réglages d'affichage choisis en dernier, au lieu de rétablir ceux avec lesquels elle a été enregistrée.

## [0.10.0] - 2026-10-22

### Ajouté

- En anglais et en espagnol, la liste des guides affiche quêtes, donjons et succès sous les noms du jeu, le niveau des quêtes apparaît dans la liste dans toutes les langues, et les zones et les intertitres de succès affichent leur fourchette de niveaux.
- Un bouton « Étapes officielles » affiche les étapes d'une quête telles que le jeu les écrit, en anglais et en espagnol.
- Un carré d'arrêt dans l'en-tête d'un téléphone ferme d'un coup tous ses comptes ouverts, sans toucher aux autres téléphones.
- Chaque team a un bouton Mettre à jour qui remplace son contenu par ce qui est ouvert, en gardant son nom et sa place ; créer une team dit maintenant ce que son ouverture fera.
- Un lien « Allumer l'écran » ou « Éteindre l'écran » dans l'en-tête du téléphone, affiché dès qu'un de ses comptes est ouvert et faisant ce que fait Ctrl+E, avec un indicateur pendant le changement d'écran.
- Les comptes perdus avec leur téléphone se rouvrent tout seuls dès qu'il est de retour, et le panneau dit qu'ils attendent.
- Un lancement qui échoue affiche maintenant un lien vers le dossier des journaux sous son bandeau.
- La qualité personnalisée propose une définition 1600 x 900, entre 720 et 1080.
- Quand le jeu ne joue plus aucun son sur le téléphone, DT Hub le dit désormais et propose de redémarrer le téléphone.

### Modifié

- Les messages du journal suivent désormais la langue de l'application : français, anglais ou espagnol.
- Fermer une fenêtre de jeu ou un onglet par sa croix retire le compte du prochain démarrage, comme le bouton Fermer.
- Les profils de lancement s'appellent désormais des teams, et une liste « Au démarrage » dit exactement ce qui s'ouvre au lancement de DT Hub.
- Dans la fenêtre plus, les applications Dofus passent en premier, celles déjà affichées ne sont plus proposées, et un profil autre que celui du téléphone est nommé avec un cadenas.
- Les infobulles et les textes d'aide sont plus courts, avec les étapes une par ligne, et les notes de batterie par marque s'affichent dans l'aide sur la mise en veille.
- Le conseil hors ligne suit le lien qu'avait le téléphone et suggère de le rapprocher du routeur s'il décroche sans cesse.
- Le titre « Comptes Dofus Touch » disparaît et l'espace sous la ligne d'association est resserré.

### Corrigé

- À l'ouverture, l'affichage du jeu s'adapte à la zone intérieure de la fenêtre, évitant les bandes noires dues au cadre.
- Les jeux en onglets apparaissent directement dans leur cadre restauré, sans afficher brièvement une grande fenêtre indépendante.
- Allumer l'écran et Ctrl+E fonctionnent désormais de façon fiable : les appuis rapides sont gardés dans l'ordre, et le téléphone est réveillé puis gardé allumé sur son écran de verrouillage.
- Un écran Samsung allumé est bien lu comme allumé, donc sa ligne et Ctrl+E fonctionnent.
- Un téléphone en Wi-Fi que vous jouez ne laisse plus sa radio s'assoupir, ce qui causait des pics de lag en jeu.
- Un téléphone en USB et en Wi-Fi à la fois n'est plus reconnecté toutes les 30 secondes.
- Les liens sans fil morts laissés sous le nom mDNS d'un téléphone sont désormais supprimés.
- L'avertissement sur le Dossier sécurisé ne reste plus affiché pour qui joue déjà en dehors.
- Éteindre un écran, la fenêtre plus et les redémarrages ne grisent plus les boutons de jeu de tout le téléphone.
- Un téléphone qui récupère un peu de mémoire sans lag n'est plus qualifié de saturé.
- Un compte fermé pendant sa reconnexion, ou laissé en ouvrant une autre team, ne revient plus quelques secondes après.
- Installer une mise à jour ne peut plus laisser un DtHub.exe abîmé quand DT Hub est rangé sur un autre disque et que le PC s'éteint.
- Décocher la mise à jour automatique empêche aussi d'installer en quittant une version déjà téléchargée.
- Les rapports d'incident masquent aussi le numéro de série des téléphones sans jeu ouvert.

## [0.9.6] - 2026-10-21

### Ajouté

- Une nouvelle qualité Haute, en 1080 à 60 images par seconde au lieu de 30,
  entre Moyenne et l'ancienne Haute : pour le compte joué, pendant que les
  autres restent en Moyenne.

### Modifié

- L'ancienne qualité Haute s'appelle désormais Très haute. Ses réglages ne
  changent pas, et les comptes qui l'utilisaient la gardent.

## [0.9.5] - 2026-10-20

### Corrigé

- Une fenêtre de jeu rouverte en plein écran tourne désormais à la définition
  de l'écran, et non plus à celle de sa taille d'avant le plein écran.

## [0.9.4] - 2026-10-19

### Corrigé

- Sous les réglages fins de la qualité, la note dit comment obtenir une
  définition plus haute : agrandir la fenêtre de jeu, puis la rouvrir, ou
  passer à un écran plus grand si elle le remplit déjà. Elle ne
  dit plus le plafond inutile quand c'est lui qui limite un compte au format du
  téléphone.

- Le débit affiché dans les réglages fins se calcule sur la définition de la
  fenêtre ouverte, et non plus sur un plafond qu'elle n'atteint pas.

## [0.9.3] - 2026-10-18

### Ajouté

- Un bouton Traduire sur les guides, le Portail DT et Calcofus quand ils ne
  sont pas dans la langue de l'application : la page s'ouvre dans votre
  navigateur, traduite dans cette langue.

- Quand le téléphone fait tourner un jeu en résolution réduite, donc flou (le
  mode « performance » de Game Booster, par exemple), un triangle sur la ligne
  du compte remet le mode standard en un clic. Le mode jeu du téléphone se
  choisit aussi dans les réglages du compte.

- « Associer un nouvel appareil » et l'Aide ont chacun un onglet Câble et un
  onglet Wi-Fi, en quelques étapes courtes. Par câble, la fenêtre attend le
  téléphone et se ferme dès qu'il est là. « Rien n'apparaît ? » mène droit aux
  solutions, pour votre marque.

### Corrigé

- Changer la qualité ou l'image plus nette ne relance plus les jeux aussitôt :
  ils ont quelques secondes d'abord. Si le son ne revient toujours pas, le
  panneau le dit et vous conseille de redémarrer le téléphone.

- En anglais ou en espagnol sur un Windows français, l'Almanax affiche son
  offrande, son bonus et ses jours dans la langue de l'application.

- L'indicateur de chargement d'un compte, et celui des autres comptes du même
  téléphone, ne s'éteint plus pour repartir pendant son ouverture.

- Les raccourcis à deux touches de modification, comme Ctrl+Maj+Tab, les
  gardent après un redémarrage, et Ctrl+Maj+Tab remarche après la fermeture de
  fenêtres.

- Des réglages bloqués un instant au démarrage, par un antivirus par exemple,
  ne sont plus remplacés par les réglages par défaut.

- Un jeu ouvert après DTStuff ou le Play Store a bien son son sur le PC, et
  deux comptes du même téléphone rouverts ensemble ne font plus d'écho.

- Importer des réglages les applique tout de suite, raccourcis compris, sans
  redémarrer.

- Un téléphone dont le Dossier sécurisé est verrouillé n'est plus affiché «
  jeu non installé ».

- Ajouter un compte n'est plus refusé d'emblée sur les téléphones sans
  multi-utilisateur.

- Avec deux téléphones, l'association ne se trompe plus de téléphone, et un
  téléphone qui reprend l'adresse d'un autre ne prend plus son nom.

- Le codec vidéo suit la qualité choisie pour chaque compte.

- L'Almanax suit le jour du jeu, à l'heure de Paris, où que vous soyez, et
  deux appuis rapides ne l'ouvrent plus deux fois.

- Fermer le cadre à onglets ne montre plus le jeu un instant, et les onglets
  gardent l'ordre de la liste.

- Un téléchargement d'outil qui se fige échoue au bout d'une minute au lieu de
  tourner sans fin, et une mise à jour bloquée par un antivirus ne laisse plus
  DT Hub sans son programme.

## [0.9.2] - 2026-10-17

### Corrigé

- Les comptes rouverts en onglets au démarrage affichent de nouveau le bouton
  plein écran du panneau.

## [0.9.1] - 2026-10-17

### Ajouté

- Quand un téléphone dessine le jeu en résolution réduite, un bandeau nomme
  le compte et dit que le flou vient d'un réglage du téléphone, pas de DT Hub.
- Le journal note les pics de latence Wi-Fi vers chaque téléphone, pour
  distinguer un lag du réseau d'un lag du téléphone.

### Modifié

- L'image des fenêtres de jeu est décodée par la carte graphique du PC
  (scrcpy 5.0.1) : environ quatre fois moins de processeur par fenêtre.
- Une petite fenêtre de jeu est dessinée en 1080 au minimum, et reste nette.
- Le bouton plein écran se place à côté de Quitter ; empiler, côte à côte et
  la grille s'ouvrent par la petite flèche à côté, dès deux fenêtres.
- Brancher ou débrancher le chargeur s'affiche en quelques secondes, dans le
  panneau comme dans le titre des fenêtres.
- Le survol de la souris sur un jeu n'est plus envoyé au téléphone, et le
  clavier d'Android ne s'ouvre plus sur le jeu (Android 12 et suivants).
- Quand un téléphone n'apparaît pas pour l'association, la fenêtre renvoie à
  l'étape 5 de l'Aide avant la saisie de son adresse à la main, sans laquelle
  il ne se reconnecterait pas tout seul.

### Corrigé

- Fermer la fenêtre qui portait le son d'un téléphone ne coupe plus le son
  des autres comptes de ce téléphone sur le PC.
- Côte à côte, la grille et empiler sortent proprement du plein écran :
  Échap, le Ctrl+5 suivant et la place des fenêtres remarchent.
- Un téléphone sous Android 11 n'ajoute plus un avertissement de mémoire au
  journal toutes les trente secondes.

## [0.9.0] - 2026-10-17

### Ajouté

- Les quêtes répétables affichent leur rythme dans les listes des guides :
  quotidienne, hebdomadaire, répétable ou saisonnière.
- En plein écran, Échap en sort, et le panneau gagne un bouton plein écran.
- Chaque raccourci a une croix pour le laisser sans touche.

### Modifié

- Le plein écran passe en tête des raccourcis des fenêtres.
- Les intertitres de succès des guides n'affichent plus de fourchette de
  niveaux : le site en donne pour trop peu de quêtes.
- Les chemins de quêtes ouvrent la zone où ils mènent, et le chemin d'un
  donjon se range juste avant lui.
- DT Hub consomme beaucoup moins de processeur quand le panneau est affiché,
  et presque rien quand il est réduit.
- Chaque fenêtre de jeu prend environ 160 Mo de mémoire de moins sur le
  téléphone.
- Un téléphone laissé de côté depuis des jours ne ralentit plus le panneau.

### Corrigé

- La ligne d'un compte garde sa hauteur quand sa fenêtre s'ouvre : les
  lignes du dessous ne sautent plus.
- Un compte déplacé prend sa nouvelle place dans la liste dès qu'on le
  lâche, même plusieurs fois de suite.
- Le son du jeu ne se coupe plus sur un Wi-Fi chargé : il garde sa propre
  réserve, comme l'image.

## [0.8.22] - 2026-10-16

### Modifié

- L'aide sur le Dossier sécurisé Samsung couvre aussi une connexion bloquée
  dans Island, et Parallel Space pour un compte de plus.

### Corrigé

- Sous Android 14 et moins, un clic dans un jeu dont le téléphone s'est
  endormi réveille le téléphone, et les clics suivants passent de nouveau.

## [0.8.21] - 2026-10-16

### Modifié

- Les raccourcis sont rangés en trois parties, et les comptes 1 à 8 comme les
  tailles 1 à 4 tiennent chacun sur une ligne qui se déplie.

## [0.8.20] - 2026-10-16

### Ajouté

- F1 à F8 mettent au premier plan le compte de cette ligne de la liste, dans
  son onglet s'il est dans le cadre. Sa touche s'affiche dans le titre de la
  fenêtre et à côté du compte. Modifiables dans Raccourcis.

### Corrigé

- Une erreur inattendue n'ouvre plus une nouvelle fenêtre toutes les demi-
  secondes : un seul signalement, et DT Hub reste utilisable derrière.
- Le temps de jeu compte maintenant les fenêtres fermées depuis DT Hub : croix
  d'un onglet, raccourci, Quitter.
- Une fenêtre fermée pendant son ouverture ne reste plus indiquée comme
  ouverte, et son jeu ne continue plus de tourner sur le téléphone.
- Un même compte ne peut plus s'ouvrir deux fois quand on le lance pendant le
  démarrage.
- Un téléphone lent à répondre ne ferme plus toutes les fenêtres de jeu.
- Fermer le cadre à onglets ne fait plus apparaître les onglets cachés, et un
  léger glissé sur la croix d'un onglet ferme le compte au lieu de déplacer
  l'onglet.
- Ranger les fenêtres ne donne plus le clavier à chaque fenêtre réduite.
- Une icône de compte abîmée ne provoque plus d'erreurs à répétition.
- Quitter ferme toujours DT Hub, et le relancer pendant sa fermeture ne le
  fait plus planter.
- Un réglage qui n'a pas pu être enregistré le dit maintenant dans le bandeau.
- Après un téléchargement trop long, la fenêtre des outils propose de nouveau
  « Réessayer » et « Continuer sans ».

## [0.8.19] - 2026-10-16

### Ajouté

- Chaque onglet porte une croix qui ferme son compte seul.

### Modifié

- Ctrl + E éteint l'écran du téléphone même quand « Éteindre l'écran du
  téléphone pendant le jeu » est décoché : celui du jeu au premier plan, ou
  tous les téléphones depuis une autre fenêtre DT Hub.
- « En grille » apparaît dès trois fenêtres de jeu.

### Corrigé

- Après « Éteindre », la ligne qui dit que l'écran du téléphone est allumé ne
  revient plus quelques secondes.

## [0.8.18] - 2026-10-15

### Ajouté

- Quand vous rallumez l'écran du téléphone pendant le jeu, pour un appel ou un
  message, une ligne sous le téléphone permet de le rééteindre, comme Ctrl + E
  depuis une fenêtre de jeu.
- « En grille » range quatre fenêtres de jeu sur les quatre quarts de
  l'écran, aussi avec Ctrl + G.
- Une option affiche la batterie, la chauffe, le lag et le temps de jeu dans
  le titre de chaque fenêtre de jeu.

## [0.8.17] - 2026-10-15

### Modifié

- Les fenêtres de jeu et les onglets affichent le nom du compte seul, sans
  « DT Hub » devant.

### Corrigé

- Dans un onglet, l'icône d'un compte sans couleur revient contre le bord
  gauche.

## [0.8.16] - 2026-10-15

### Ajouté

- « Toutes les versions », dans Nouveautés, ouvre les notes de chaque version
  sur GitHub, dans la langue de l'application.

### Modifié

- La case de compte « Corriger un jeu décalé » devient « Format du téléphone
  (si jeu décalé) », et son info-bulle dit de la laisser décochée dans la
  plupart des cas.

## [0.8.15] - 2026-10-15

### Corrigé

- Bitdefender ne signale plus les publicités de la carte affichée dans le
  Portail DT : leurs domaines sont désormais injoignables depuis toutes les
  fenêtres de DT Hub.
- Les champs de l'association montrent un exemple de ce qu'il faut saisir.

## [0.8.14] - 2026-10-15

### Ajouté

- Avec votre suivi Papycha relié, chaque zone de quêtes montre combien de
  quêtes sont faites sur son total, et combien sont en cours.
- Au survol, « À faire » et « Accessibles » disent ce que chaque filtre garde.

### Modifié

- Avec un filtre actif, le nombre à côté d'une zone est celui des quêtes qui
  restent affichées.
- Les zones de quêtes n'affichent plus de plages de niveaux.

## [0.8.13] - 2026-10-15

### Corrigé

- La fenêtre du Portail DT ne déclenche plus d'alerte Bitdefender : ses
  publicités sont refusées, comme sur la carte.
- Le niveau du personnage est aligné sur son nom dans les guides.

### Modifié

- « Où trouver ma phrase ? » mène directement à votre page de suivi Papycha
  et dit exactement quoi copier.

## [0.8.12] - 2026-10-15

### Corrigé

- Le plein écran (Ctrl+5) en mode onglets couvre tout l'écran, sans barre
  d'onglets ni bandes noires.
- La carte et DofusRoom s'ouvrent dans la langue de DT Hub et non plus dans
  celle de Windows ; les outils qui n'existent qu'en français le signalent.

### Ajouté

- Suivi des quêtes Papycha dans les guides : reliez votre suivi, une quête
  passe « en cours » quand vous suivez ses étapes, se marque terminée en un
  clic, et la liste montre l'état de chaque quête avec des filtres.
- « Mes quêtes » ouvre votre tableau de bord Papycha.
- Un bouton « Portail DT » ouvre lomitall.fr dans une fenêtre DT Hub.
- Un bouton à côté de la croix réduit le panneau ; Ctrl+P le fait revenir.
- La distance « Un peu éloignée », entre Éloignée et Normale.
- Au survol, une qualité ou une distance affiche ce qu'elle règle :
  définition, images par seconde, débit, densité.

### Modifié

- Le bouton Discord passe sur la ligne des outils DOFUS Touch.

## [0.8.11] - 2026-10-14

### Corrigé

- Le jeu remplit de nouveau l'écran du PC, comme avant la 0.8.10, qui lui
  donnait le format du téléphone avec des bandes autour.

### Ajouté

- « Corriger un jeu décalé », dans le menu d'un compte : pour un appareil qui
  dessine le jeu décalé ou coupé sur votre écran, comme une Galaxy Tab S10
  Ultra sur un écran ultra-large, le jeu garde le format de l'écran du
  téléphone ou de la tablette.
- Le panneau de DT Hub s'étire en hauteur par son bord bas.

## [0.8.10] - 2026-10-14

### Corrigé

- Le jeu s'affiche au format de l'écran du téléphone, quel que soit l'écran
  du PC : sur un écran ultra-large, il ne se dessine plus décalé avec son
  panneau coupé, comme sur une Galaxy Tab S10 Ultra. La fenêtre du jeu prend
  ce format elle aussi.

### Supprimé

- La relance automatique ajoutée en 0.8.9 : le défaut qu'elle visait n'était
  pas celui-là. Le rapport de diagnostic dit toujours comment le téléphone
  place chaque jeu.

## [0.8.9] - 2026-10-14

### Corrigé

- Un jeu que le téléphone laisse à la mauvaise taille dans sa fenêtre,
  décalé avec une bande noire et son panneau coupé, est relancé une fois en
  pleine taille.

### Modifié

- Le rapport de diagnostic dit comment le téléphone place chaque jeu ouvert,
  pour trouver ce qui cloche sur un appareil qu'on ne peut pas tester.

## [0.8.8] - 2026-10-13

### Corrigé

- DofusRoom : l'éditeur de carte colle sous la barre de titre, et la liste ne
  défile plus dans le vide quand une publicité reste vide.

### Modifié

- Le menu des outils dit à quoi sert DofusRoom : les lignes de vue des
  cartes de combat.

## [0.8.7] - 2026-10-13

### Ajouté

- DofusRoom rejoint les outils DOFUS Touch : les lignes de vue des cartes de
  combat Touch, dans une fenêtre à côté du jeu.
- Une alerte batterie se masque depuis sa page d'aide, sur un appareil qui
  n'a pas ce réglage, et se réaffiche depuis l'aide.
- Un téléphone sans le jeu peut quand même afficher ses autres applications,
  avec le « + ».

### Modifié

- L'aide pour un appareil qui reste hors ligne après l'association nomme les
  causes habituelles : bande Wi-Fi, réseau public, pare-feu, VPN.

## [0.8.6] - 2026-10-13

### Ajouté

- La qualité personnalisée propose 90 et 120 images par seconde, pour les
  téléphones à écran rapide.

## [0.8.5] - 2026-10-12

### Corrigé

- Changer d'onglet dans le cadre à onglets ne fait plus clignoter une partie
  de la fenêtre en blanc.

## [0.8.4] - 2026-10-12

### Modifié

- L'option « Image plus nette » n'augmente plus le débit Wi-Fi, ce qui
  faisait ramer le jeu avec plusieurs comptes ouverts.

### Corrigé

- Ctrl+5, pressé une deuxième fois, sort du plein écran et rend aux fenêtres
  leur taille et leur place.
- Le panneau des réglages ne peut plus être agrandi en le glissant en haut de
  l'écran, et un panneau resté agrandi rouvre à sa taille normale.
- Le cadre à onglets sort du plein écran à la taille qu'il avait.

## [0.8.3] - 2026-10-12

### Ajouté

- Une case « Image plus nette » sous les paliers de qualité rend le jeu au
  double de la taille de la fenêtre : le texte coloré, comme le rouge sur gris,
  devient aussi net que le blanc.

## [0.8.2] - 2026-10-11

### Corrigé

- Sur tablette, le jeu s'ouvre en plein écran dans sa fenêtre au lieu d'une
  fenêtre flottante à l'intérieur, et le tchat redevient visible.

## [0.8.1] - 2026-10-11

### Corrigé

- La densité de la qualité personnalisée arrive enfin au jeu : elle était
  ignorée pour tous les comptes. Sa liste affiche aussi sa valeur, se tape, et
  s'applique dès qu'on la choisit.
- Un réglage changé pendant la réouverture des fenêtres n'est plus perdu.
- La fenêtre Dofus Touch Map n'envoie plus ses fenêtres publicitaires au
  navigateur.
- Les lecteurs d'écran nomment les boutons à icône du panneau et lisent les
  choix de ses listes tels qu'ils s'affichent.

## [0.8.0] - 2026-10-11

### Ajouté

- Un menu d'outils DOFUS Touch dans l'onglet Appareils : Dofus Touch Map et
  Calcofus s'ouvrent dans une fenêtre de DT Hub, DTStuff et OcrApp
  s'installent et s'ouvrent depuis le PC, DofusBook s'ouvre dans le
  navigateur.
- Chaque ligne d'alerte a un lien Aide, adapté à l'application concernée et à
  la marque du téléphone.
- Un téléphone Honor ou Huawei branché mais pas vu reçoit les étapes de ses
  propres menus.
- Un pilote qui tient le débogage du téléphone sans le rendre à DT Hub est
  nommé, avec les étapes pour le remplacer.
- Un jeu rangé dans un Dossier sécurisé Samsung verrouillé est signalé, avec
  comment le déverrouiller et le garder ouvert.
- L'association sans fil accepte l'adresse tapée à la main quand le téléphone
  n'apparaît pas.
- La qualité personnalisée permet de régler la densité de l'écran du jeu :
  l'interface garde sa taille quand la fenêtre est plus petite.
- L'Almanax liste les offrandes de la semaine, chacune prête à copier pour la
  recherche de l'hôtel de vente, et l'offrande du jour se copie d'un clic.
- Chercher un métier dans l'Almanax, comme Mineur, liste ses jours de bonus
  sur les deux prochains mois, récolte et craft.
- L'Almanax signale les jours qui ont aussi une quête répétable spéciale ou
  une bénédiction, avec où aller.

### Modifié

- Un raccourci peut être une seule touche, comme Tab ; seules les touches qui
  écrivent dans le chat du jeu reçoivent un avertissement.
- Le clic droit fait Retour dans les fenêtres de jeu, comme dans scrcpy.
- La carte « Aucun appareil détecté » et le message de pilote manquant
  donnent la vraie cause et quoi faire.
- La fenêtre Dofus Touch Map se charge sans les publicités qui déclenchaient
  les antivirus, et propose d'ouvrir le site dans le navigateur ou de faire un
  don.
- Un Dossier sécurisé que Samsung ferme au PC est dit tel quel, et le conseil
  Samsung envoie désormais vers un profil de travail créé avec Island.

### Supprimé

- La ligne du profil Android sous un compte renommé.

### Corrigé

- Le panneau reste affiché après avoir quitté avec des comptes en onglets.

## [0.7.11] - 2026-10-10

### Modifié

- L'aide Samsung dit quoi faire quand le débogage USB est grisé par le
  bloqueur automatique.

### Corrigé

- Kaspersky supprimait DT Hub comme cheval de Troie : il cherche désormais
  ses mises à jour sans l'API de GitHub, et ne réécrit plus ses raccourcis
  quand ils sont déjà bons.

## [0.7.10] - 2026-10-10

### Modifié

- L'aide du bouton d'association et la confirmation de suppression précisent
  que l'association ne sert qu'au sans-fil, et comment retrouver un appareil
  supprimé.

### Corrigé

- Un appareil supprimé revient dès que son câble USB est rebranché.
- La puce de réglages et les boutons de chaque compte restent alignés d'une
  ligne à l'autre, quelle que soit la distance ou la qualité affichée, et à
  côté d'une application ajoutée.
- Les boutons de droite ne se décalent plus quand la liste des appareils se
  met à défiler.

## [0.7.9] - 2026-10-04

### Ajouté

- La fenêtre de rapport de problème mène aussi au serveur Discord, rapport
  copié, pour y trouver de l'aide sans compte GitHub.

### Corrigé

- Dans un onglet, é, à, ? et les autres touches qui ne sont pas des lettres
  écrivent de nouveau dans le jeu.

## [0.7.8] - 2026-10-04

### Modifié

- Une alerte de lag s'affiche en une minute environ au lieu de deux, et les
  alertes de chaleur et de mémoire se rafraîchissent toutes les trente
  secondes.

### Corrigé

- Un téléphone qui décroche du Wi-Fi quitte le panneau en une seconde
  environ, et non plus en plusieurs.
- Un téléphone branché pendant un balayage n'attend plus le suivant pour
  apparaître.

## [0.7.7] - 2026-10-03

### Ajouté

- Le titre du cadre à onglets rappelle les raccourcis, comme les fenêtres
  libres.
- Six nouvelles couleurs de compte, une teinte claire pour chacune des six.

### Modifié

- Une fenêtre ne porte plus la couleur de son compte que sur son liseré,
  adouci, dans le cadre comme en fenêtre libre ; la barre de titre reste
  celle de Windows.
- Les onglets perdent leur fond teinté, et l'onglet actif est souligné à la
  couleur de son compte.
- Les couleurs de compte sont plus vives.

### Corrigé

- Un compte sorti du cadre retrouve la couleur de son liseré.

## [0.7.6] - 2026-10-03

### Corrigé

- Après un Alt+Tab, le clavier arrive toujours au jeu : une fenêtre de jeu
  pouvait croire Alt encore enfoncé et garder toutes les touches.

## [0.7.5] - 2026-10-03

### Modifié

- La qualité moyenne passe à 30 images par seconde : environ un demi-cœur
  de moins sur le téléphone, et un débit divisé par deux.

### Corrigé

- Un téléphone qui ralentit parce que sa coque est trop chaude est
  désormais signalé, sur les téléphones comme les Xiaomi qui ne le disent
  que par cette sonde.
- Ctrl+Tab tapé dans les guides, le panneau ou l'almanax ramène le cadre à
  onglets et change de compte.

## [0.7.4] - 2026-10-03

### Corrigé

- Dans le cadre à onglets, Ctrl+Tab change toujours de compte après un
  Alt+Tab pour y revenir.

## [0.7.3] - 2026-10-03

### Ajouté

- Le panneau dit quand le téléphone, son Wi-Fi ou le PC fait ramer le jeu,
  et quoi faire.

### Modifié

- Un téléphone n'affiche qu'une ligne de constats : le plus grave, avec le
  nombre des autres, tous visibles au survol.
- Les conseils Wi-Fi passent dans la case de liaison à côté du nom, qui ne
  jaunit plus que pour un souci en cours.

### Corrigé

- Un téléphone connecté à la fois par son nom et par son adresse n'affiche
  plus ses constats en double.

## [0.7.2] - 2026-10-02

### Modifié

- Une ligne de donjon commence par son niveau, finit par sa clé, et affiche
  de nouveau sa pierre d'âme, avec son icône.

### Corrigé

- Toutes les positions de donjon s'écrivent avec une virgule.

## [0.7.1] - 2026-10-02

### Modifié

- Les lignes des donjons sont allégées : l'en-tête de tranche dit la pierre
  d'âme commune, et une ligne n'affiche la taille que si elle diffère.
- Les boutons encadrés prennent un léger contour bleu au survol, le focus
  clavier se voit en anneau arrondi, et chaque bouton répond au clic.

### Corrigé

- Le niveau des donjons de niveau 200 n'est plus coupé.

## [0.7.0] - 2026-10-01

### Modifié

- Le signalement d'erreur donne l'adresse de la page après l'endroit de
  l'erreur, pour que Papycha l'ouvre directement.

### Corrigé

- La barre du haut de Papycha ne recouvre plus les guides ni le signalement
  d'erreur depuis la mise à jour d'octobre du site.

## [0.6.2] - 2026-09-30

### Corrigé

- Fermer la fenêtre à onglets n'oublie plus ses comptes ni sa place : tout
  revient au lancement suivant.

## [0.6.1] - 2026-09-28

### Corrigé

- Retirer une app ajoutée affiche un chargement au lieu de sembler ne rien
  faire.

## [0.6.0] - 2026-09-28

### Ajouté

- Option pour éteindre l'écran du téléphone pendant le jeu : il chauffe moins
  et la batterie tient plus.
- Le bouton + peut afficher n'importe quelle app déjà installée, comme un
  DOFUS Touch cloné, ou cloner le jeu sur un nouveau compte comme avant.
- Une app ajoutée ainsi se retire avec la corbeille de sa ligne.

### Modifié

- Les onglets prennent la couleur de leur compte.

## [0.5.2] - 2026-09-27

### Ajouté

- La ligne de chaque téléphone signale quand sa mémoire est pleine, le moment
  où les actions commencent à ramer.

## [0.5.1] - 2026-09-27

### Corrigé

- Après un Ctrl+Tab, un compte pouvait ne plus déplacer son personnage.

## [0.5.0] - 2026-09-27

### Ajouté

- Le panneau montre ce que fait chaque compte, et depuis combien de temps.
- Chaque téléphone affiche sa batterie et son Wi-Fi, et sa chauffe ou son
  espace libre quand ça compte.
- Chaque compte a une couleur, sur sa ligne, son onglet et sa fenêtre
  (Windows 11 pour la fenêtre).
- Un téléphone qui ne répond pas dit où regarder, avec les étapes pour sa
  marque.
- Un bouton en bas du panneau ouvre le Discord de DT Hub.

### Modifié

- Des lignes plus claires : lancer et arrêter au même endroit, les réglages du
  compte dans une seule pastille.

### Corrigé

- La langue choisie s'applique partout, et un téléphone n'apparaît plus deux
  fois.

## [0.4.0] - 2026-09-14

### Ajouté

- La distance en jeu se règle par compte, comme la qualité.

### Supprimé

- Le réglage « Journaliser les images par seconde ».

### Corrigé

- Les fenêtres de jeu ne restent plus noires, et le premier lancement ne
  demande plus un second clic.
- Un compte renommé garde son nom et sa place dans la liste.
- Un téléphone qui a changé d'adresse se reconnecte, et associer un nouveau
  téléphone refonctionne.
- Un lancement ou une action qui échoue est signalé et reste lisible.

### Modifié

- La liste des téléphones s'affiche plus vite.

## [0.3.0] - 2026-09-12

### Ajouté

- La fin d'une quête dit ce qu'elle débloque.

### Modifié

- Le panneau montre la batterie et le résumé de chaque téléphone, et le temps
  de jeu de la semaine par compte.
- Un palier de qualité par compte, avec ses propres images par seconde.
- Une souris simulée, en dernier recours pour les téléphones qui refusent les
  clics.
- Les réglages s'enregistrent et se restaurent.

### Corrigé

- L'application s'ouvre quatre fois et demie plus vite et ne plante plus au
  démarrage.
- Une connexion perdue ne ferme plus l'application.
- Fermer une fenêtre ferme aussi le jeu sur le téléphone.
- Le réglage de la langue fonctionne, et l'espagnol ne mélange plus tú et
  usted.
