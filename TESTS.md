# Dungeon Master | Rapport de validation 1.0.0

Essais locaux du 29 décembre 2026 au Québec, 30 décembre en UTC. MacBook Air Apple M2, 16 Go, arm64, macOS 27.2.1. Triforge 1.10.1, API 14.33, .NET SDK 9.0.321. Le [résumé chiffré](docs/Essais.json) ne contient ni profil, ni image, ni sauvegarde.

## Ce qui a été exécuté

| Niveau | Résultat |
| --- | --- |
| Compilation du mod | `dotnet build` réussi, aucune erreur, aucun avertissement. |
| Lancement du projet | `dotnet run --no-launch-profile` a ouvert le jeu de développement et un profil neuf. Clic sur (20,14), charges de 25, 25 et 10, solde de 180 à 240. |
| Publication | `dotnet publish -p:PublishProfile=Triforge` a produit un paquet optimisé pour l'API 14.33. Aucun service de publication externe utilisé. |
| Simulation seule | 25 contrôles réussis, puis 12 variantes de départ et 10 scénarios d'effort. Le mode de simulation fonctionne sans installation de Triforge. |
| Jeu complet dans Triforge | Victoire en **16 min 51,2 s** de jeu, quatre assauts, 31 pertes humaines, 5 pertes dans la colonie, puits à **286 / 300**. Défaite atteinte en **4 min 19,2 s** sans ordres, suivie d'un redémarrage réussi. |
| Fermeture et relance | État de colonie final strictement égal après une interruption au pas 9 602. Le champion est déjà présent et huit autres humains attendent leur entrée à cet instant. |
| Installation sur Mac | Profil dédié créé et vérifié. Deux lancements du moteur de l'application installée avec une copie temporaire du mod ont conservé le dépôt des 60 rubis. La vraie partie du joueur reste vierge. |

Le scénario de simulation envoie directement des ordres à des pas précis. Le scénario graphique utilise les commandes du jeu, la pause, les menus et le temps de démarrage de Triforge. Les deux ouvertures ne tombent pas au même pas. La vérification d'identité compare deux exécutions du **même** scénario graphique.

## Simulation C# indépendante

Les essais de [QA/Checks.cs](QA/Checks.cs) contrôlent les identifiants, les positions, les réservations uniques, les lits, les ressources et les index reconstruits. Les cas isolés aménagent parfois une situation précise en mémoire. Les campagnes dans Triforge utilisent un profil neuf et la carte normale.

| Essais | Vérification effectuée |
| --- | --- |
| `premier`, `simple`, `siège`, `défaite` | Trois salles pour 116 rubis, arrivée, repas et première vague appelée à la demande. Sans développement supplémentaire, la colonie tombe à 12 min 20 s. Avec préparation, victoire à 16 min 53 s, 264 points au puits, 1 030 rubis extraits et déposés, 87 repas et 31 pertes humaines. Sans ordres, défaite à 4 min 19 s. |
| `rectangle`, `vente` | Marquage profond, annulation partielle, urgence, double commande refusée. Les montants sont débités à l'achèvement. Le prix prévisionnel d'une vente multiple tient compte des fonds engagés. Conservation du dernier dépôt. |
| `trésor`, `croisement` | Avec 380 sur 400 au départ, un filon riche laisse 25 en trajet et 35 au sol. Rechargement, mort du porteur, retour des 60 au sol. Puis 20 déposés et 40 en attente. Agrandissement sans frais pour isoler la conservation, total de 440. Le test vérifie à chaque pas les 60 rubis répartis entre dépôt, charge et sol. Dans un cul-de-sac, les porteurs ramènent 145 sans blocage. |
| `salles`, `accès`, `nids` | Scission et fusion, réaffectation des lits, interruption puis reprise d'un chantier par un autre passage. Quatre poules conservées après la perte d'un nid, sans nouvelle éclosion excédentaire. |
| `sortie`, `réservation`, `secours` | Sorties occupées, maintien de la demande et réservation unique de 30 rubis pour un lutin. Reprise de la formation après libération. Secours unique après la perte de tous les ouvriers sans fonds. |
| `sentinelle`, `repas` | Sortie de la sentinelle à 25 s, marche vers son lit, faim, repas, sommeil et renvoi sans perte. Deux résidents pour une seule poule, une seule consommation. |
| `métiers`, `caisses` | Dix rôles alliés présents, dont porteur et colosse. Deux recherches, entraînement, sept dispositifs achevés. Aucun piège actif avant livraison. Mort d'un porteur de caisse, reprise, réarmement, verrouillage, consolidation et réparation. Le glissement sur le puits entier prévoit une seule facture. |
| `bruit`, `brèche` | Inversion du bruit de B vers A, verrouillage à 195 s malgré le bruit ultérieur, division par deux. Les trois voies murées, le sapeur reste devant le premier mur jusqu'à sa destruction. Appel anticipé sans avance gratuite. |
| `tir`, `tactique`, `champion` | Tirs bloqués par les obstacles, protection frontale, retour unique d'un garde, trajet direct devant des pointes cachées et détour si elles sont repérées. Attaque circulaire annoncée 1,3 s, vulnérabilité 1,6 s, protection contre les tirs. Aucune victoire si des renforts attendent encore. |
| `reprise`, `caméra` | Comparaison après rechargements répétés du siège et contrôle de l'état final. Projection de cinq points, bords inclus, à plusieurs zooms et cinq tailles de surface de 1 024 × 768 à 2 560 × 1 440. |

Les variantes décalent les premiers ordres de 0 à 3,8 s. **12 victoires sur 12** pour ce plan préparé, avec 114 à 293 points restants. Ce résultat décrit cette ouverture déterministe. Il ne mesure pas la difficulté moyenne pour un nouveau joueur.

Le test `stress` a parcouru 31 971 pas, 4 570 tentatives de commande et 47 restaurations. Les graines vont de 23 001 à 23 010. La somme de la réserve initiale, de l'extraction et des remboursements reste égale aux dépenses, au trésor, aux charges et au sol réunis.

## Vérifications du jeu rendu

Le paquet est installé par Triforge dans des profils d'essai distincts. Les pilotes de test du moteur injectent les entrées souris, clavier et manette. Aucune modification manuelle de la carte ni des statistiques du fichier de partie pendant ces parcours.

- **Chargement.** Le journal recense 20 entrées d'acteurs et objets, 23 motifs et zéro substitution. Le chef humain dispose de 12 séries de poses. Contrôle visuel de la mine jouable, des bords, fissures, reflets, torches, porteurs, lits, poules, ateliers, défenses, alertes, mouvements et résultat. La margelle est rendue en deux passes. Le jeu d'origine reste masqué sous la vue de gestion.
- **Ciblage.** Les inspections de (0,0), (31,0), (31,31), (0,31) et (16,16) aux zooms ×3 et ×2 ont toutes renvoyé les bonnes coordonnées. Aucun ordre lors d'un clic extérieur, d'un relâchement sur la barre, d'une annulation secondaire ou de l'ouverture du menu par Échap. La vue reste visible derrière ce menu et le retour fonctionne.
- **Commandes.** Rectangle du dortoir, annulation partielle et priorité dans la fenêtre. À la manette virtuelle, pause, tracé de quatre cases, changement d'outil, panneau des habitants, annulation, défilement, zoom ×4 puis ×3, choix d'une salle et vitesse ×2. Ouverture et fermeture du diagnostic, de la galerie et du guide.
- **Transport.** Arrêt du processus avec 180 au trésor, 25 en transit et 35 au sol. Nouvelle exécution avec les fichiers sauvegardés, arrivée à 240, aucun reliquat. Essai distinct de l'état rapide avec Maj gauche + F1 puis F1, événement de reprise à 00:19 et dépôt final unique.
- **Campagne.** Alertes à 03:15, 07:15, 11:15 et 15:15. Fronts A, B, C avec A, puis B. Un seul champion. Le fichier final indique 1 030 extraits et déposés, 525 en trésorerie, 88 repas, 53 séances d'entraînement, 7 fabrications et 14 dégâts au puits. Après sortie au début du dernier assaut, le nouvel exécutable reprend la file de huit arrivées. Le test compare tout l'objet JSON `colonie`, y compris les acteurs, la grille et les compteurs. L'égalité a été vérifiée au pas 10 112. La caméra peut différer pendant le suivi des assaillants.
- **Perte et nouvelle partie.** Les 300 points sont épuisés. Après relance, le bouton de revanche redonne une colonie à quatre ouvriers, 180 rubis, 300 points et aucune vague consommée.
- **Dessins de secours.** En mode forcé, 41 substitutions signalées. Les mineurs de secours ont extrait puis déposé les 60 rubis. Le moteur disposait toujours de données locales valides pour son propre démarrage.

## Mesures sur le M2

Fenêtre 1 280 × 720, limite de 60 images/s, synchronisation verticale désactivée. Les deux mesures courtes font tourner Triforge à la vitesse de jeu ×1 avec dessin continu. Le chronomètre du mod ignore les 90 premiers appels de dessin. Chaque intervalle va du début d'un dessin du HUD au début du suivant. Il mesure la cadence de présentation côté application. Le coût de dessin porte sur la préparation de la vue et du HUD côté processeur. Il ne mesure pas directement la durée d'exécution du GPU.

| Indicateur | Départ au repos | Assaut final |
| --- | ---: | ---: |
| Images chronométrées | 889 | 1 013 |
| Moyenne | 59,99 i/s | 59,93 i/s |
| Intervalle moyen | 16,668 ms | 16,685 ms |
| Intervalle au 95e centile | 16,852 ms | 16,978 ms |
| Intervalle maximal | 23,676 ms | 41,960 ms |
| Dessin du mod, moyenne / 95e centile | 4,879 / 6,848 ms | 6,442 / 9,083 ms |
| Pas de simulation, moyenne / 95e centile | 0,020 / 0,041 ms | 0,227 / 0,310 ms |
| Personnages, dont humains au maximum | 4, dont 0 | 17 à 22, dont 9 |
| Poules au maximum, comptées séparément | 0 | 5 |
| Pic RSS du processus complet | 1 476,2 Mio | 1 351,5 Mio |
| Échantillons RSS | 39 | 38 |

Le RSS est relevé par `ps` environ toutes les 0,55 s, lancement inclus. Il couvre le moteur, l'environnement .NET et le mod. Le maximum observé ne permet pas d'attribuer cette mémoire au mod seul. La moyenne approche l'objectif de 60 i/s. Les pointes indiquent que chaque image ne tient pas nécessairement dans les 16,67 ms. Les parcours avec `--TF_FAST=1` servent à vérifier les règles et les entrées, jamais à mesurer les performances.

### Campagne continue avec le moteur installé

Une troisième exécution a conservé le dessin de chaque image, sans avance rapide du pilote. Le moteur de Triforge dans Applications a ouvert une copie du mod installé, avec le réglage de jeu ×2, les mêmes commandes, les pauses de construction et une seule capture finale. Le processus a duré **536,71 s** (8 min 57 s), lancement et affichage du résultat compris. Les 31 766 images chronométrées donnent **59,98 i/s**. L'intervalle moyen est de 16,672 ms, le 95e centile de 17,032 ms et le maximum de 72,921 ms.

Le dessin du mod a pris 6,079 ms en moyenne et 9,051 ms au 95e centile. Un pas de simulation a pris 0,107 ms en moyenne et 0,192 ms au 95e centile. Jusqu'à 23 personnages, 10 humains et 6 poules ont été relevés, avec des maxima indépendants. Sur 962 relevés du processus, le RSS a culminé à 1 078,9 Mio et le dernier relevé valait 197,1 Mio. Les valeurs par minute sont conservées dans le résumé chiffré.

Le journal OpenAL confirme le périphérique virtuel « No Output » avec les effets activés. Aucun signal n'a été diffusé sur les haut-parleurs par cette exécution. L'état final des 1 024 cases et de la colonie entière est identique à celui de la victoire accélérée et à celui de la partie interrompue. Le bilan à l'écran correspond à la sauvegarde.

## Périmètre du paquet et du profil

- Le fichier `Dungeon-Master-1.0.0.tfmod` contient exactement huit entrées. Un manifeste, une DLL, ses symboles, deux JSON de conception, la carte et deux illustrations originales. Les sept empreintes SHA-256 du manifeste concordent. L'empreinte du paquet testé est `549b06e58866037d02a4954729bac2cf23e769fb1c28658fa09b37966a0b3e63`.
- Les captures des tests du jeu et les fichiers de parties restent dans `.triforge/runs`, ignoré par Git. Aucune ROM, donnée décodée, tuile du jeu, bande-son, capture ou sauvegarde n'est incluse dans les distributions. Les images du guide proviennent du blason généré par le projet et du schéma de la carte.
- Le programme d'installation refuse les dossiers étrangers, les liens symboliques à la place du profil, les fichiers modifiés, les autres mods, les paquets enrichis de fichiers inattendus et les données de jeu absentes ou modifiées. Sept tests de ces contrôles et de la répétition d'installation ont réussi dans des dossiers temporaires.
- Le profil créé s'appelle `dungeon-master-test`. La vérification des empreintes des fichiers installés a réussi depuis le lanceur en ligne de commande et l'application macOS décompressée. La signature ad hoc de l'application a été contrôlée avec `codesign --verify --strict`. La sélection du lanceur principal conserve son empreinte d'origine. Les 113 fichiers des autres profils ont conservé taille et date de modification.

### Reconstruction depuis les archives

L'archive des sources a été décompressée dans un répertoire neuf, avec un cache NuGet et un dossier de travail .NET séparés. Le projet a été compilé, les 25 contrôles C# et les 7 contrôles du lanceur ont réussi, puis le mod a été republié. **Les sept composants du paquet ont exactement les empreintes de ceux de la version installée**, DLL et symboles compris. L'horodatage de publication du conteneur peut changer. Dans une nouvelle exécution de Triforge, ce mod reconstruit a chargé toutes les recettes et déposé 60 rubis pour atteindre 240.

L'application macOS extraite de l'archive destinée au joueur a aussi exécuté son mode `--smoke` dans une copie jetable. Après les deux démarrages, le solde était toujours de 240 et la signature de l'application était toujours valide. Aucun fichier de partie n'a été créé dans le profil réservé au joueur.

## Limites et anomalies observées

- Les boutons de manette ont été testés par `--TF_PAD`. Aucune manette physique branchée n'a été vérifiée. Les gâchettes analogiques ne sont pas couvertes par cette injection. Les deux zooms du panneau rapide ont été exercés.
- L'interface du mod est en français. Le menu natif ouvert par Échap reste en anglais sur l'installation testée. Le moteur affiche parfois un avertissement OpenGL de texture 2D au démarrage. Aucun motif manquant ni défaut associé constaté dans la mine. Pour examiner les captures du moteur, le pilote d'essai lit les canaux RVB sans l'alpha inutilisé du tampon OpenGL.
- Les tests courts utilisent `--TF_NOAUDIO=1`. Les bruitages locaux ne sont pas évalués à l'oreille. Aucune musique ajoutée. Le mode de substitution permet de tester le rendu de secours dans un moteur qui démarre déjà. La simulation indépendante fonctionne en l'absence des ressources de jeu.
- Le modèle signale l'absence de captures promotionnelles, de site et de licence de distribution. Il s'agit de trois avertissements non bloquants de publication locale. Aucune licence ni adresse publique n'a été attribuée. Les captures du joueur restent privées.
- Un scénario solo, une carte et quatre assauts sont inclus. Tests natifs effectués sur ce Mac uniquement. Le lanceur arm64 est signé ad hoc, sans notarisation Apple. Pas de validation d'une autre version du moteur ni d'un autre système d'exploitation.

## Reproduire les essais

Depuis la racine de `ValboisDungeon`, utilisez le SDK .NET 9 décrit dans le [guide](README.md). Pour la simulation, les deux premières commandes suffisent. Le troisième exemple détaille le suivi d'un résident.

```sh
dotnet run -c Release --project QA
dotnet run -c Release --project QA -- variantes stress
dotnet run -c Release --project QA -- sentinelle --log
```

Le parcours natif nécessite le moteur, les ressources du joueur, Python 3 et ImageMagick pour la lecture des captures. Une fois le paquet produit et copié dans `dist`, choisissez un préfixe inédit à chaque passage. Le pilote refuse de réutiliser un dossier d'essai existant.

```sh
python3 QA/installation.py
./Play-Dungeon-Master.command --install
./Play-Dungeon-Master.command --check
./Play-Dungeon-Master.command --smoke
python3 QA/verify_game.py essai01 --pack dist/Dungeon-Master-1.0.0.tfmod
python3 QA/long_play.py essai01_long --compare essai01_win
python3 QA/native.py secours01 --title --extra=--DM_DIRECT=1 \
  --extra=--DM_SUBSTITUTES=1 --pack dist/Dungeon-Master-1.0.0.tfmod \
  --shots '219;300;410;512;622;914;1200;2011' --mouse '255:832,264;456-460:832,264:L'
```

Le scénario `verify_game.py` installe le paquet dans chaque profil d'essai et consigne le bilan dans `.triforge/runs/essai01_results.json`. Il utilise le moteur de développement issu de l'installation locale. Le test `long_play.py` prend le binaire de Triforge dans Applications, le mod du profil installé et un nouveau dossier de partie temporaire. Il dure environ neuf minutes avec le réglage de jeu ×2 et ne touche pas aux parties du joueur. Les pilotes de test contrôlent la fenêtre, laissez-les terminer avant de jouer.

Pour refaire les documents et les archives, lancez les commandes suivantes après la construction du mod et du lanceur. Le PDF nécessite ReportLab, pypdf et `rsvg-convert`. Le plan seul utilise la bibliothèque standard de Python. Les données de mesures conservées dans les sources sont celles du paquet contrôlé.

```sh
python3 QA/guide.py
python3 QA/handbook.py
python3 QA/distribute.py
(cd dist && shasum -a 256 -c SHA256SUMS.txt)
```
