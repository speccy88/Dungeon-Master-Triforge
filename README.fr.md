# Dungeon Master

![Dungeon Master](Package/banner.png)

[English](README.md) · [Mod Triforge 1.1.0](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-1.1.0.tfmod) · [Version Mac](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-macOS-1.1.0.zip) · [Guide de trois pages](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-Guide-FR.pdf) · [Fichiers et empreintes](https://github.com/speccy88/Dungeon-Master-Triforge/releases/tag/v1.1.0)

**Dungeon Master** est un jeu de gestion en temps réel pour Triforge. Vous commencez avec quatre lutins, 180 rubis et un puits de 300 points de vie. Les habitants choisissent leurs tâches, transportent les ressources et livrent bataille. Les humains cherchent à détruire le puits. Éliminez le champion **et** les autres combattants du quatrième assaut pour gagner.

## Jouer sur Mac

1. Installez Triforge dans `/Applications/Triforge.app` et ajoutez votre propre copie américaine non modifiée de *A Link to the Past* à son lanceur. La version testée est Triforge 1.10.1, API 14.33.
2. Décompressez la version Mac et ouvrez `Dungeon Master.app`. Le lanceur nécessite une puce Apple, macOS 13 ou une version ultérieure et Python 3. Sa signature est locale, sans notarisation Apple. Le mod et les deux guides sont dans l’archive.
3. Le lanceur crée le profil **Dungeon Master 1.1** et utilise le premier emplacement. La première partie commence à Valbois. Un profil antérieur reste intact.
4. Le jeu démarre en anglais. Cliquez sur **FR** dans la barre de jeu ou dans l’aide **H**. La langue est mémorisée. **Espace** suspend la partie, **K** l’enregistre.

## Deux mines indépendantes

**9** ouvre la sélection des mines. En partant, vous enregistrez la colonie et son horloge s’arrête. Chaque mine conserve ses chantiers, sa caméra, sa vitesse et son meilleur résultat. Vous gagnez une marque pour la victoire, une pour un puits intact et une si la colonie n’a subi aucune perte.

Dans la **Faille ardente**, les vagues arrivent à **3, 6, 9 et 12 minutes**. La dernière emprunte les trois entrées à la fois. Avec **8**, tracez un pont de basalte sur la lave depuis la rive. Chaque case coûte 8 rubis. Le pont est permanent et peut recevoir des défenses. Les salles exigent de la terre ferme. Les envahisseurs peuvent aussi traverser le pont.

## Première minute

Ouvrez **Plans de départ** dans le panneau des objectifs ou dans l’aide **H**. L’horloge s’arrête pendant la consultation. Chaque ligne permet de programmer les travaux correspondants. Les cases déjà terminées ou commandées restent en place.

![Plan de la mine et des quatre zones de départ](docs/Ouverture.svg)

Le plan montre la région du puits, dans l'orientation de départ. Les coordonnées vont de 0 à 31, d'ouest en est puis du nord au sud. Les numéros colorés sont les **touches des outils**. Pour chaque rectangle, maintenez le bouton gauche depuis un coin et relâchez-le sur le coin opposé. Les hachures rouges signalent les refus.

| Touche | Zone conseillée | Effet |
| --- | --- | --- |
| **1** | À droite de l'escalier, de (20,13) à (21,14) | Quatre filons pour 170 rubis, dont deux riches liés à B. Pour observer un seul transport, ne marquez que le filon en bas à gauche de ce carré, en (20,14). |
| **3** | En bas à gauche, de (10,17) à (13,19) | Dortoir de douze cases, six lits, 48 rubis. |
| **4** | En bas à droite, de (19,17) à (22,18) | Poulailler de huit cases, deux nids, 40 rubis. |
| **5** | Entre le trésor et l'escalier, de (12,13) à (13,14) | Quatre cases d'entraînement, un poste, 28 rubis. |

Les trois salles réservent **116 rubis**. Il reste 64 rubis disponibles avant même le premier dépôt. Appuyez de nouveau sur **Espace**. Un lutin creuse depuis une case adjacente. Les rubis au sol et en trajet sont comptés à part. Le premier lit se meuble à l'arrivée d'un résident. Suivez ses besoins avec **I** ou **W**.

Pour la suite, réservez quatre cases d'atelier près du bas du puits, puis quatre de bibliothèque. Agrandissez le dortoir et le poulailler à mesure que les postes se remplissent. Pour préparer le front nord, placez des pointes devant une porte et orientez une statue vers le haut. Gardez des rubis pour l'entretien, la solde et l'entraînement.

## Commandes

Les boutons de la barre inférieure ouvrent les salles, les défenses et le puits. Les raccourcis ci-dessous correspondent au profil livré. Le guide **H** lit les associations du moteur pour la manette et les commandes d'aventure réaffectées.

| Action | Souris, pavé tactile ou clavier |
| --- | --- |
| Tracer ou confirmer | Clic gauche ou glissement. Avec le clavier, flèches et **X** maintenu. |
| Annuler un tracé ou fermer une fiche | Clic secondaire ou **Z**. **Échap** annule aussi le tracé et ouvre le menu de Triforge. Pressez de nouveau Échap pour revenir. |
| Déplacer la vue | Glissement secondaire, flèches jusqu'au bord, clic sur la mini-carte ou sur une alerte. **Début** ou **Centre** revient au puits. |
| Zoom | Molette, geste de défilement, boutons **− / +** ou **Page préc. / Page suiv.** Le zoom suit le point visé. |
| Creuser ou revendiquer un passage | **1**. Tracez toute la galerie, y compris les cases encore inaccessibles. |
| Construire | **2** trésorerie, **3** dortoir, **4** poulailler, **5** entraînement, **6** atelier, **7** bibliothèque. **C / V** fait défiler les outils. |
| Changer de mine ou préparer un assaut | **8** pont de basalte dans la Faille, **9** sélection des mines, **0** conseil de guerre. |
| Défendre | **F** ouvre les ouvrages, les bannières, le repli et l'appel anticipé. **O** tourne la prochaine statue ou celle sous le curseur. |
| Rallier | **R** place la bannière active. Recliquez au même endroit pour l'enlever. Dans **F**, choisissez la bannière prioritaire et activez le repli des blessés. |
| Prioriser, annuler, vendre | **U** change l'urgence d'un chantier. **B** annule des travaux en attente. **L** vend une case achevée pour la moitié du prix, arrondie à l'entier inférieur. Le dernier dépôt est protégé. |
| Inspecter | **I**, puis une case ou une unité. La fiche permet notamment de verrouiller une porte libre, d'orienter une statue ou de renvoyer un résident. |
| Gérer les arrivées | **W**, **S** ou clic sur la margelle avec la pioche. Choisissez une famille, suspendez les arrivées ou formez un lutin pour 30 rubis. |
| Temps | **Espace** ou **Entrée** pour la pause tactique. **T** ou **Maj droite** alterne entre ×1 et ×2. **N** appelle la prochaine vague avec au plus 10 secondes de préavis. |
| Sauvegarder | **K**, ou **H** puis **Enregistrer maintenant**. **A** ouvre les actions rapides ou oriente une statue. |

**Manette, disposition Xbox du profil testé.** Utilisez la croix pour le curseur ou les menus. **B** valide et trace par maintien. **A** annule. **LB / RB** choisit l'outil, **Y** ouvre le puits et **X** affiche les actions rapides ou tourne une statue. **Start** met en pause et **Back** change la vitesse. Les actions rapides donnent accès aux deux zooms, au recentrage, à l'aide et à l'enregistrement. Les associations de zoom direct sont **RT / LT**. La validation automatisée a utilisé les boutons virtuels du moteur et les zooms du menu.

## Comprendre la colonie

- **Économie.** Les rubis verts valent 1, les bleus 5 et les rouges 20. Un ouvrier transporte au plus 25 par trajet. En cas de mort, sa charge tombe au sol. Une trésorerie de quatre cases contient 400 rubis au maximum. Ajoutez une case pour augmenter sa capacité de 100. À huit cases reliées, un lutin devient porteur rapide si au moins deux ouvriers sont présents. Si tous meurent et qu'il manque les 30 rubis, le puits offre un unique secours après 30 secondes, dès qu'une sortie se libère.
- **Travaux.** La pioche sert aussi à revendiquer les passages libres. Une salle se construit sur le sol revendiqué et relié au puits. La réservation d'une case devient une dépense à l'achèvement. Seules les cases partageant un côté se regroupent. Une vente peut diviser une salle. Le surplus du trésor reste récupérable au sol.
- **Besoins.** Le puits examine les candidatures toutes les 25 secondes. Chaque nid donne une poule toutes les 20 secondes, avec deux poules en réserve par nid. Un repas couvre environ 90 secondes. Chaque résident reçoit 2 rubis toutes les 120 secondes. L'entraînement consomme 3 rubis pour 20 secondes. Surveillez les causes d'une baisse de moral dans la fiche du résident.
- **Défenses.** Un mur coûte 6 rubis. L'atelier et un artisan sont nécessaires pour la porte (14), les pointes (16), la statue (24), le sceau (12) et les réparations (4). Attendez la fabrication puis la livraison de la caisse. La barre d'un piège indique ses charges, une croix rouge demande un réarmement. L'artisan s'en occupe. Une réparation du puits rend jusqu'à 40 points.
- **Recherche.** Un arcaniste à la bibliothèque débloque d'abord la détection, puis le sceau de ralentissement. Les métiers, besoins et délais sont réglables dans [les données d'équilibrage](Content/equilibre.json).

| Famille | Condition en plus d'un lit libre | Usage |
| --- | --- | --- |
| Éclaireur | Deux au maximum | Patrouille et alerte |
| Sentinelle | Un nid | Encaisse mieux les coups de face |
| Lancier | Un poste d'entraînement | Attaque à courte portée |
| Garde des cryptes | Deux postes d'entraînement | Se relève une fois si un allié défend le secteur |
| Artisan | Un atelier actif | Fabrique, réarme et consolide |
| Arcaniste | Un pupitre | Recherche et tir à distance |
| Colosse | Un atelier, deux nids et **deux** lits libres au total | Consomme deux rations, frappe plusieurs adversaires |
| Gardien tenace | Six lits aménagés et un pupitre | Ralentit au contact, vulnérable au feu |

## Attirer les assauts

Un filon ordinaire fournit 25 rubis sans bruit. Un filon riche fournit 60 rubis et ajoute deux points à sa galerie. Les marques permettent de reconnaître **A** à l'ouest, **B** au nord et **C** à l'est. Survolez un filon avant de le creuser. La mini-carte donne les trois totaux.

À Valbois, les assauts sont prévus à **4, 8, 12 et 16 minutes**. Les humains retiennent la galerie accessible la plus bruyante, avec départage dans l'ordre A, B, C. Leur décision est verrouillée 45 secondes avant l'attaque. La résonance des entrées utilisées est divisée par deux au départ de la vague. Une attaque anticipée décale aussi la suivante sans produire de ressources instantanées.

La troisième vague se partage entre deux accès. Les sapeurs attaquent les obstacles et repèrent les pièges. Lors du dernier assaut, le champion compare deux itinéraires, se protège des tirs et annonce sa frappe circulaire. Profitez du bref intervalle où il est vulnérable. Le compteur tient compte des renforts encore en route.

## Conseil de guerre

Appuyez sur **0** pour suspendre la partie et voir les troupes attendues ainsi que leurs itinéraires probables. Le choix des entrées peut encore changer avant le verrouillage. Chaque pouvoir consomme un point de bruit de son entrée. Les trois pouvoirs partagent un délai de recharge de 12 secondes.

| Entrée | Pouvoir | Effet |
| --- | --- | --- |
| A · Ouest | Braise | Inflige 20 points de dégâts aux ennemis visibles dans un rayon de deux cases et étourdit les soldats ordinaires pendant une seconde. |
| B · Nord | Hâte | Accélère les ouvriers et double leur cadence de travail pendant 20 secondes. |
| C · Est | Soin | Rend jusqu’à 35 points de vie à chaque allié blessé dans la zone. |

Pour Braise et Soin, visez un passage relié au puits. Les murs protègent les unités de l’autre côté. Pendant la pause, recliquez sur l’icône pour annuler un pouvoir en attente.

## Sauvegarder et revenir au jeu initial

Le profil dédié est `~/Library/Application Support/Triforge/Profiles/dungeon-master-1-1`. Les deux colonies sont enregistrées par Triforge dans `saves/mods/ValboisDungeon/file1.json` pour le premier emplacement. Les sauvegardes automatiques du mod ont lieu à la fondation, toutes les 10 secondes de jeu, en ouvrant le menu du moteur, au résultat et à la fermeture normale. Les états rapides de Triforge conservent aussi les données du mod.

- Pour repartir en cours de partie, ouvrez **H → Recommencer** et confirmez le remplacement de la colonie de la mine active. À l'écran de résultat, choisissez **Rejouer la même carte**.
- Pour conserver une copie, fermez Triforge puis dupliquez le dossier du profil entier dans un autre répertoire. Le fichier de la colonie seul ne contient pas tous les fichiers natifs de Triforge.
- Pour revenir à votre partie habituelle, fermez le jeu puis ouvrez le lanceur Triforge et choisissez votre profil initial si nécessaire. Le lanceur dédié ne bascule pas la sélection du lanceur principal. N'installez pas Dungeon Master dans un profil contenant une autre aventure.

## Installer ou contrôler depuis le Terminal

Depuis les sources, placez le mod `Dungeon-Master-1.1.0.tfmod` dans `dist`. Placez-vous dans le dossier contenant `Play-Dungeon-Master.command`. L'installation lit les métadonnées de votre copie USA non modifiée. Elle crée un profil neuf si le dossier est libre et vérifie un profil Dungeon Master existant sans le remplacer. Elle refuse un profil étranger.

```sh
./Play-Dungeon-Master.command --install
./Play-Dungeon-Master.command --check
./Play-Dungeon-Master.command --smoke
./Play-Dungeon-Master.command
```

La troisième commande lance deux fois une **copie jetable** du mod, puis vérifie l'extraction, le dépôt et la reprise. Elle laisse les captures dans `.triforge/runs/` sur cette machine. Aucune partie de la colonie personnelle n'est ouverte par ce test.

Pour une installation manuelle, créez dans le lanceur Triforge un profil vierge avec votre propre jeu, puis installez le fichier `.tfmod` uniquement dans ce profil. Démarrez par le lanceur Triforge, utilisez Entrée pour choisir une partie et créez un nouvel emplacement. Les lanceurs fournis sont réservés au profil automatique `dungeon-master-1-1`.

## Construire depuis les sources

Environnement vérifié sur Apple M2 arm64, 16 Go, macOS 27.2.1, Triforge **1.10.1**, API **14.33**, modèle **Triforge.Templates 1.10.1**, SDK **.NET 9.0.321**. Le projet C# cible `net9.0`. Le modèle est déjà instancié. Les commandes partent de la racine de `ValboisDungeon`.

```sh
dotnet --version
dotnet build
mkdir -p .triforge/dev-play
test -f .triforge/dev-play/settings.json || cp scripts/settings.json .triforge/dev-play/
dotnet run --no-launch-profile -- \
  --profile "$PWD/.triforge/dev-play" \
  --assets "$PWD/.triforge/Game/Assets/zelda3_assets.dat" --DM_DIRECT=1
```

Fermez la partie avant de publier. Le profil de développement charge uniquement les mods compilés dans ce dossier. Le modèle prépare une copie privée du moteur sous `.triforge/Game`. Les réglages d'essai coupent l'audio. Le lanceur destiné au joueur active les bruitages et laisse la musique coupée.

```sh
dotnet publish -p:PublishProfile=Triforge
mkdir -p dist
cp .triforge/Packages/ValboisDungeon-1.1.0.tfmod dist/Dungeon-Master-1.1.0.tfmod
./scripts/mac_app.sh
```

La dernière commande facultative nécessite les outils de développement Apple et ImageMagick. Elle crée une application locale dans `dist/1.1.0`. Déplacez un ancien exemplaire du lanceur avant d'en reconstruire un. Le profil déjà installé reste intact. Pour tester une version de développement, utilisez le profil de développement séparé.

## Architecture et ressources

- [src/Core](src/Core) contient la simulation C# sans dépendance au moteur. Elle avance à dix pas par seconde de jeu. Les décisions dépendent de la carte et de l'état sauvegardé. Les murs, réservations, lits, trajectoires, dégâts et files de vague utilisent une seule grille.
- [src/Game](src/Game) gère la présentation et les commandes. La caméra de gestion projette les 32 × 32 cases de 16 pixels dans une surface de 512 × 512 pixels logiques. Les entrées du jeu d'aventure sont interceptées pendant la partie. L'avatar natif ne pilote aucun soldat.
- [Valbois](Content/valbois.map), [la Faille ardente](Content/rift.map) et [les recettes](Content/recettes.json) contiennent uniquement des données de conception et des références symboliques. Dans le profil fourni, les poses des monstres, des poules et du chef ennemi Link ainsi que les motifs des salles sont lus en mémoire après le chargement du jeu. Le titre, le blason, la carte d'aide, les icônes et divers accessoires sont originaux. Aucun morceau de musique n'est fourni.
- Le moteur requiert les données du joueur pour démarrer. Sans jeu disponible, les [tests de simulation](TESTS.md) fonctionnent avec .NET seul. Avec un moteur utilisable, les recettes manquantes sont signalées dans `Mods/mods.log`. Ajoutez `--DM_SUBSTITUTES=1` à la commande de développement pour forcer les dessins de secours et le champion alternatif. Retirez cette option et relancez avec les données du joueur pour revenir à la présentation normale.
- **G** affiche le diagnostic de circulation, les réservations et le coût de calcul. **J** ouvre la galerie pendant ce diagnostic et suspend la simulation. Fermez avec **J**, puis **G**. Les journaux détaillés et mesures demandent respectivement `--DM_LOG=1` et `--DM_PERF=1`.

Les [essais reproductibles et leurs limites](TESTS.md) précisent les résultats mesurés. Pour modifier le projet, consulter les guides Triforge sur [la création de mods](https://lejiww.github.io/triforge/mod/getting-started.html), [les jeux complets](https://lejiww.github.io/triforge/mod/a-complete-game.html), [les graphismes](https://lejiww.github.io/triforge/mod/graphics.html), [les écrans](https://lejiww.github.io/triforge/mod/screens-and-menus.html) et [les événements](https://lejiww.github.io/triforge/mod/events.html).
