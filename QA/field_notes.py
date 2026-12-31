"""Bilingual copy for the illustrated handbook. Page numbers double as PDF destinations."""

# Read the left side in English and the right side in French.
TITLES = """
Player’s field guide|Guide de terrain
Contents|Sommaire
Your first four orders|Vos quatre premiers ordres
Read the dungeon|Lire l’écran de jeu
Follow a rupee|Le trajet d’un rubis
Tunnels and bridges|Galeries et ponts
Beds, food and storage|Lits, repas et réserves
Training, craft and research|Entraînement, forge et recherche
Who comes out of the well?|Qui sort du puits ?
The work crew|Les ouvriers
Early defenders|Premiers combattants
Specialists and heavyweights|Spécialistes et renforts
Food, pay and recovery|Repas, salaire et repos
From order to armed trap|Du plan au piège armé
Walls, doors and repairs|Murs, portes et réparations
The three traps|Les trois pièges
When the first wave comes|Le premier assaut
How the gates are chosen|Le choix des entrées
Where to make a stand|Où tenir la ligne
Spend noise on powers|Le bruit au service des pouvoirs
Footmen, knights and archers|Fantassins, chevaliers et archers
Sappers and flail guards|Sapeurs et fléaux
Link and Zelda|Link et Zelda
The Phantom Knight|Le Chevalier fantôme
The two free-play mines|Les deux mines en partie libre
The Magic Mirror|Le miroir magique
Light World  ·  The first road|Monde de la Lumière  ·  Départ
Light World  ·  Beyond the lake|Monde de la Lumière  ·  Le lac
Light World  ·  The castle road|Monde de la Lumière  ·  Le château
Dark World  ·  The first seals|Ténèbres  ·  Premiers sceaux
Dark World  ·  Ice and stone|Ténèbres  ·  Glace et pierre
Dark World  ·  The last stand|Ténèbres  ·  Derniers bastions
Victory, defeat and saves|Victoire, défaite et sauvegardes
Controls at a glance|Commandes de jeu
When things go wrong|En cas de problème
Portrait index|Index des portraits
""".strip().splitlines()

SECTIONS = {
    3: "Getting started|Premiers pas",
    7: "Rooms and creatures|Salles et créatures",
    14: "Defenses|Défenses",
    17: "Siege tactics|Tactiques de siège",
    21: "The battle|La bataille",
    25: "World atlas|Atlas des mondes",
    33: "Reference|Référence",
}

# A picture, a lead, practical steps and a highlighted field note for each lesson.
LESSONS = {}


def lesson(page, picture, copy):
    lines = copy.strip().splitlines()
    assert len(lines) % 2 == 1 and all(s.count("|") == 1 for s in lines)
    LESSONS[page] = picture, lines[0], list(zip(lines[1::2], lines[2::2]))


lesson(3, "plans", """
Start in Lost Woods. Select Start siege, then Starter plans. The clock stops while you choose jobs. Queue all four and close the panel.|Choisissez Bois Perdus, puis Fonder la colonie et Plans de départ. Le temps s’arrête pendant la planification. Ajoutez les quatre ordres et fermez le panneau.
1   Mark the four veins|1   Marquez les quatre filons
The pick marks the ore northeast of the well. Two rich and two quiet veins yield 80 rupees once the imps carry every gem home.|La pioche marque le minerai au nord-est du puits. Deux filons riches et deux discrets rapportent 80 rubis après livraison.
2   Make room for six|2   Logez six habitants
Lay a 4 × 3 dormitory southwest of the well for 48 rupees. Put a 4 × 2 chicken coop opposite it for 40. The two nests will supply meals.|Posez un dortoir de 4 × 3 au sud-ouest du puits pour 48 rubis. En face, un poulailler de 4 × 2 coûte 40 rubis et donne deux nids.
3   Give them a target|3   Ajoutez une cible
Spend 28 on a 2 × 2 training yard above the beds. With one target a Spearman can join. Close the plan and let the imps work.|Placez un terrain de 2 × 2 au-dessus des lits pour 28 rubis. Une cible suffit pour attirer un Lancier. Fermez le plan et laissez travailler les lutins.
Your first spending decision|Votre premier choix
120 minus 116 leaves 4. After all deliveries, you can afford a workshop for 56 or a library for 64. Mine again to build both.|120 moins 116 laisse 4 rubis. Après les livraisons, choisissez un atelier à 56 ou une bibliothèque à 64. Creusez encore pour avoir les deux.
""")

lesson(4, "start", """
Space pauses the action while you give orders. Hover over anything and read the strip across the top. H opens help without advancing the siege.|Espace suspend l’action pendant vos ordres. Survolez un élément pour lire la bande du haut. H ouvre l’aide sans faire avancer le siège.
Top left    /    Well and purse|En haut à gauche    /    Puits et bourse
The heart shows current and maximum well health. At zero, you lose. The rupee counter shows what you can spend. Watch the smaller line for storage, wages or money still in transit.|Le cœur indique les PV actuels et maximums du puits. À zéro, la partie est perdue. Le compteur indique les rubis disponibles. La petite ligne rappelle la capacité, la paie ou le transport.
Top right    /    Game time|En haut à droite    /    Temps de jeu
Click pause or use T to cycle through half, normal and double speed. All timers use the siege clock. Slow down to place a banner or time a spell.|Cliquez sur pause ou utilisez T pour alterner entre demi-vitesse, vitesse normale et double vitesse. Tous les délais suivent le temps de jeu. Ralentissez pour lancer un sort.
Bottom left    /    Camera|En bas à gauche    /    Caméra
Click the round minimap to jump across the 64 × 64 mine. Drag with the right button to pan. Scroll to zoom. Home recenters on the well.|Cliquez sur la minicarte ronde pour traverser la mine de 64 × 64 cases. Glissez avec le bouton droit pour déplacer la vue. Zoomez à la molette. La touche Home recentre le puits.
Bottom rail    /    Commands and alerts|En bas    /    Ordres et alertes
Choose a tab, then a tool. Watch beds, food and the shield at the right. The round well button opens recruitment. Click a threat to find it.|Choisissez un onglet puis un outil. Surveillez lits, repas et bouclier à droite. Le puits rond ouvre le recrutement. Cliquez sur une menace pour la situer.
If an alert appears|En cas d’alerte
Pause. Press 0 to see the army and its route. Click the map to jump there. Press R and put your banner on a reachable tile.|Faites pause. La touche 0 montre l’armée et son trajet. Cliquez sur la carte pour y aller. Avec R, placez la bannière sur une case accessible.
""")

lesson(5, "dig", """
The bright outlines are jobs waiting for imps. A plan costs money as soon as you place it. A gem only pays for the next plan when it reaches storage.|Les contours lumineux indiquent des travaux en attente. Le chantier réserve son prix dès la commande. Seuls les rubis livrés financent le prochain plan.
Read the face before you dig|Examinez le filon
With Dig (1), point at ore. A quiet vein yields 10 in 12 seconds of work. A rich vein yields 30 in 22 seconds and adds noise to its gate. These times exclude walking and delivery.|Avec Creuser (1), survolez le minerai. Un filon discret donne 10 rubis en 12 secondes de travail. Un filon riche en donne 30 en 22 secondes et fait du bruit à son entrée. Ajoutez le temps de trajet.
Separate loose gems from cash|Suivez les rubis au sol
An imp can carry 25 rupees. A rich vein needs more than one load. Loose gems sit on the floor. Carried gems travel to the nearest reachable treasury. Only deposits raise your balance.|Un lutin porte 25 rubis. Il faut donc plusieurs chargements par filon riche. Les rubis au sol attendent le ramassage. Ceux en transit vont au dépôt accessible le plus proche. Le solde monte à la livraison.
Unblock a full treasury|Débloquez une trésorerie pleine
Each treasury tile holds 100. Four starting tiles hold 400. When trips get long, add a depot near the next seam. Check doors if the depot stays empty.|Chaque case contient 100 rubis. Les quatre premières en stockent 400. Si le trajet s’allonge, créez un dépôt près du prochain filon. Si le dépôt reste vide, vérifiez les portes.
Protect the payroll|Préservez la paie
The balance excludes reservations. Draw a smaller room if the preview shows a shortfall. Keep 2 per resident for the next payday and another 3 for each training session you want to fund.|Le solde exclut les fonds réservés. Réduisez la salle si le devis dépasse la bourse. Gardez 2 rubis par habitant pour la paie et 3 par séance d’entraînement souhaitée.
Turn a delay into a clue|Repérez la cause d’un retard
Pile on the floor? Check capacity. Gems in transit? Check distance. Plenty stored but little to spend? Cancel a job with B to release its reserve.|Rubis au sol ? Vérifiez la capacité. En transit ? Vérifiez la distance. Fonds bloqués ? Annulez un chantier avec B pour libérer sa réserve.
""")

lesson(6, "lava", """
Both armies can cross the basalt spans in Ember Rift. Follow the east passage in this view. A single bridge tile is enough to open a way through.|Dans la Faille ardente, les deux camps empruntent les ponts de basalte. Suivez la galerie est sur cette image. Une seule case peut ouvrir le passage.
1   Carve a connected route|1   Tracez une galerie continue
Drag the pick across soft earth. A normal tile takes 2 seconds of work. Imps then claim the new floor. You can mark several layers ahead if they can reach the first face. Bedrock cannot be cut.|Glissez la pioche sur la terre meuble. Une case demande 2 secondes de travail, puis les lutins la revendiquent. Marquez plusieurs rangées si la première est accessible. Le roc est indestructible.
2   Claim abandoned ground|2   Revendiquez les passages
Use the pick again on open, unclaimed ground. Build on empty claimed floor linked to the well. Leave the well rim clear. Locking a door can put a room out of service.|Passez la pioche sur le sol libre sans maître. Bâtissez sur une case revendiquée, vide et reliée au puits. Gardez le pourtour dégagé. Une porte verrouillée peut isoler une salle.
3   Bridge the gap with 8|3   Franchissez l’obstacle avec 8
Drag from the bank across water or lava. Each tile costs 8 rupees, or 4 in Great Swamp. Imps build outward. A finished span stays in place and accepts a door or trap. Put rooms on dry land.|Glissez depuis la rive sur l’eau ou la lave. Chaque case coûte 8 rubis, ou 4 au Grand Marais. Les lutins avancent depuis la rive. Un pont permanent accepte portes et pièges. Gardez les salles sur terre.
4   Change a plan|4   Modifiez un projet
U toggles priority on a job. B cancels unfinished work. L sells a finished room tile or device for half the price, rounded down. Keep at least one treasury tile and enough capacity for reservations.|U change la priorité. B annule un chantier. L revend une case de salle ou un dispositif à la moitié du prix, arrondie à l’entier inférieur. Gardez au moins un dépôt et assez de place pour les fonds réservés.
Check the other bank|Regardez l’autre rive
Before opening a shortcut, press 0. Compare the predicted path again after the crossing opens. The enemy may use your new road.|Avant d’ouvrir un raccourci, appuyez sur 0. Comparez le trajet prévu après les travaux. Votre nouvelle route peut aussi servir à l’ennemi.
""")

lesson(9, "well", """
Press W or click the crowned well. Read the next arrival at the top. The left column lists requirements. Select a resident on the right to inspect them.|Appuyez sur W ou cliquez sur le puits couronné. La prochaine arrivée figure en haut. À gauche, lisez les conditions. À droite, choisissez un habitant à inspecter.
Every 30 seconds|Toutes les 30 secondes
A recruit needs a free bed, the right facilities and an open exit beside the well. Leave a route out of the ring. A new arrival takes another 1.6 seconds to emerge.|Il faut un lit libre, les bons équipements et une sortie libre au bord du puits. Laissez un chemin dégagé. Une nouvelle recrue met encore 1,6 seconde à émerger.
Favor a specialist|Favorisez un spécialiste
Click the Smith on the left once you have a forge. A preference works when the role is eligible. Until then, another eligible recruit can take the next bed. Pause recruits if you need to keep that bed open.|Avec une forge, cliquez sur Artisan à gauche. Tant que les conditions manquent, une autre recrue peut prendre le lit. Utilisez Suspendre pour le réserver, puis Recruter pour relancer les arrivées.
Return to Auto|Revenez au mode Auto
The well picks the least represented eligible role. Ties go to Smith, Arcanist, Spearman, Sentinel, Crypt Guard, Giant, Warden, then Scout. Sending a resident back frees their bed.|Le puits choisit le métier admissible le moins représenté. À égalité, l’ordre est Artisan, Arcaniste, Lancier, Sentinelle, Garde des cryptes, Colosse, Gardien tenace, Éclaireur. Un renvoi libère le lit.
No recruit at the next check?|Personne à la prochaine arrivée ?
Check the bed count, then the reason beside the portrait. If recruitment is paused, select Resume recruits. A locked door may be cutting off a whole room.|Vérifiez les lits et le motif près du portrait. Si les arrivées sont suspendues, cliquez sur Recruter. Une porte verrouillée peut isoler une salle.
""")

lesson(13, "roster", """
The bar below each portrait shows health. Hover for the current job. Select a card to check morale, hunger, fatigue and pay. Locate moves the camera to that unit.|La barre sous le portrait montre la santé. Survolez la carte pour voir la tâche. Cliquez pour vérifier moral, faim, fatigue et paie. Localiser centre la vue sur cet habitant.
Every 90 seconds    /    A meal|Toutes les 90 secondes    /    Un repas
Each resident eats one hen per meal. A Giant eats two. A hen already claimed by another resident cannot feed this one. If you see food yet someone is hungry, check the path to the nest and add another nest.|Chaque habitant mange une poule par repas, le Colosse en mange deux. Une poule réservée à un autre ne peut pas le nourrir. S’il reste de la nourriture malgré la faim, vérifiez le chemin vers le nid et ajoutez un nid.
Every 120 seconds    /    Wages|Toutes les 120 secondes    /    La paie
Each resident earns 2 rupees per payday. Debts accumulate until you can cover them. Six residents need a reserve of 12. A Giant takes two beds but earns one wage. Workers have no payroll.|Chaque habitant gagne 2 rubis par paie. Les dettes s’accumulent jusqu’au règlement. Gardez 12 rubis pour six habitants. Un Colosse occupe deux lits mais reçoit un salaire. Les ouvriers ne sont pas salariés.
Every 3 seconds    /    Morale|Toutes les 3 secondes    /    Le moral
Hunger past 95 seconds, unpaid wages, a missing bed and exhaustion erode morale. The first warning comes below 60. Below 35 a normal hit loses 4 damage, down to a minimum of 1. Pay debts and restore access to food and beds.|Après 95 secondes, la faim pèse sur le moral, tout comme les impayés, un lit manquant ou l’épuisement. Alerte sous 60. Sous 35, une attaque normale perd 4 points de dégâts, avec un minimum de 1. Réglez les dettes et rendez les lits et repas accessibles.
Between attacks    /    Sleep or train|Entre les assauts    /    Dormir ou s’entraîner
Fed residents recover 1 HP per second outside alerts. A bed restores 10 HP per second and relieves fatigue. Training takes 28 seconds and 3 rupees per completed session. A kill or session adds 1 attack, up to a bonus of 6.|Hors alerte, un habitant rassasié récupère 1 PV par seconde. Au lit, il en gagne 10 et se repose. Une séance de 28 secondes coûte 3 rubis à la fin. Chaque séance ou ennemi abattu ajoute 1 à l’attaque, jusqu’à un bonus de 6.
Read the roster|Consultez la liste
Use the arrows to page through Creatures. The book opens the Bestiary. In Inspection, Send back to the well releases a resident permanently.|Les flèches parcourent les Créatures. Le livre ouvre le Bestiaire. Dans Inspection, Renvoyer au puits fait partir l’habitant définitivement.
""")

lesson(14, "crates", """
A wall needs only an imp. A door, a trap or a repair also needs a functioning workshop and a Smith. Follow a crate from the forge to its destination.|Un mur ne demande qu’un lutin. Une porte, un piège ou une réparation exige aussi un atelier fonctionnel et un Artisan. Suivez la commande jusqu’à son installation.
1    Order the right tool|1    Choisissez le bon outil
Choose Defenses or press F. Select a device and click a free claimed tile. For a turret, use O to point down a straight corridor. A seal also needs the second discovery in the library.|Choisissez Défense ou appuyez sur F. Sélectionnez un dispositif puis une case libre revendiquée. Avec O, dirigez la statue dans l’axe du couloir. Le sceau exige aussi la seconde découverte de la bibliothèque.
2    Let the Smith work|2    Laissez travailler l’Artisan
One crate takes 10 seconds at the forge, or 7 in Kakariko Village and Turtle Rock. That time starts at the workbench. A Smith who is eating, sleeping or fighting cannot make a crate.|Une caisse prend 10 secondes à la forge, ou 7 au Village Cocorico et au Rocher de la Tortue. Ce délai commence à l’établi. Un Artisan qui mange, dort ou se bat ne fabrique pas de caisse.
3    Keep the route clear|3    Dégagez le trajet
An imp picks up the crate, carries it to the order and installs it. Keep both ends accessible. Give the site priority with U. Check the finished structure with I before relying on it.|Un lutin prend la caisse, la livre et pose le dispositif. Gardez les deux extrémités accessibles. Donnez la priorité avec U. Inspectez le résultat avec I avant de compter dessus.
4    Leave time for maintenance|4    Prévoyez l’entretien
A free Smith visits an empty trap after its cooldown or braces a wall. The job takes 2.5 seconds on site. Keep a path to the trap or the tile beside the wall. A brace reduces damage by 25%.|Un Artisan libre recharge le piège vide après son délai ou étaie un mur. Comptez 2,5 secondes sur place. Gardez l’accès au piège ou au bord du mur. Un étai réduit les dégâts de structure de 25 %.
Read the charge bar|Lisez la jauge de charges
Mint means ready. Gold means cooling down. A red cross means empty. I shows the exact count. Repair restores health. A Smith refills charges automatically.|Vert, le piège est prêt. Doré, il attend. Une croix rouge signale un piège vide. I indique les charges. Réparer rend des PV. L’Artisan recharge automatiquement.
""")

lesson(17, "warning", """
In Lost Woods the first wave is scheduled for 03:30. The war table shows three Footmen. You control when the opening protection ends.|Aux Bois Perdus, le premier assaut est prévu à 03:30. Le conseil affiche trois Fantassins. Vous contrôlez la fin de la protection initiale.
0 / 3     The well is protected|0 / 3     Le puits est protégé
Only living combat residents who have emerged and can reach the well count. Workers and departing recruits do not. Food, training, mining and wages continue. You can pause recruitment at two while the imps finish a corridor.|Seuls comptent les combattants vivants sortis du puits et encore reliés à lui. Les ouvriers et les partants sont exclus. Repas, entraînement, extraction et paie continuent. Suspendez les arrivées à deux pour finir une galerie.
3 / 3     Allow at least 45 seconds|3 / 3     Au moins 45 secondes
If your third fighter arrives at 04:00, the first normal wave waits until at least 04:45. Drop below three before that attack and protection returns. Your next warning starts afresh.|Si le troisième arrive à 04:00, le premier assaut normal attend au moins 04:45. Repassez sous trois avant cet assaut et la protection revient. Le préavis repart à zéro.
After the first attack|Après le premier assaut
The next timer runs from the actual start of the previous attack. In the woods, the second wave follows 3 minutes later, even if you spent most of that time fighting. The shield is a one-time opening rule.|Le délai suivant part du début réel de l’assaut précédent. Dans les bois, le second suit 3 minutes plus tard, même si le combat a duré longtemps. Le bouclier ne revient plus après le premier assaut.
N brings the enemy early|N fait venir l’ennemi
While protected, N opens a confirmation. End protection locks the gates and starts a 10-second countdown. Use it only if you want to skip the safety window.|Sous protection, N demande confirmation. La levée de la protection fixe les entrées et lance un décompte de 10 secondes. Gardez le bouclier si vous avez encore besoin de temps.
""")

lesson(18, "war", """
Press 0 to pause and see all three gates, their noise, the expected army and its paths. Click an enemy portrait for its tactics. View gate takes you to that entrance.|Appuyez sur 0 pour voir les entrées, leur bruit, l’armée et ses trajets en pause. Cliquez sur un portrait pour sa fiche et sur Voir l’entrée pour rejoindre l’accès.
Before the warning    /    Influence the forecast|Avant l’alerte    /    Infléchissez la prévision
Open routes rank first. Among equals, the loudest gate wins. Ties favor A west, then B north, then C east. A two-front wave takes the first two. Rich veins add 2 noise, or 1 in Lost Woods and 4 on Death Mountain or at Lake of Ill Omen.|Les voies ouvertes passent en tête. À accès égal, la plus bruyante gagne. À égalité, A ouest précède B nord puis C est. Deux fronts prennent les deux premières. Un filon riche ajoute 2 de bruit, 1 aux Bois Perdus ou 4 à la Montagne de la Mort et au Lac des Mauvais Présages.
At 45 seconds    /    The gates lock in|À 45 secondes    /    Les entrées sont fixées
Mining, casting and building can change the forecast until the warning. The chosen entrances then stay fixed. A new door or shortcut can still change the path. Pressing N to call early locks the choice immediately.|Extraction, magie et travaux modifient la prévision jusqu’à l’alerte. Les entrées sont alors fixées. Une nouvelle porte ou un raccourci peut encore modifier le trajet. Un appel anticipé avec N fixe aussitôt les entrées.
At the attack    /    Expect reinforcements|À l’assaut    /    Attendez les renforts
Each selected gate keeps half its noise, rounded down. Troops take turns across fronts. Each clear entrance admits a unit every 0.7 seconds. A blocked entrance holds its queue.|Chaque accès choisi garde la moitié du bruit, arrondie vers le bas. Les troupes se répartissent à tour de rôle. Chaque file envoie une unité toutes les 0,7 seconde si le passage est libre. Sinon, la file attend.
Why B is under attack in the picture|Pourquoi B subit l’assaut sur l’image
B shows 2 noise and C shows 5. The wave already started. B lost half its noise. Check the forecast before the warning if you want to lure the army elsewhere.|B affiche 2 de bruit et C en affiche 5. L’assaut a commencé et B a perdu la moitié de son bruit. Consultez la prévision avant l’alerte pour attirer l’armée ailleurs.
""")

lesson(19, "tactics", """
Press F to choose a banner and wounded retreat. Place a post one bend behind a door. Your guard can reach the breach while archers outside lose sight of them.|Appuyez sur F pour choisir une bannière et le repli des blessés. Postez la garde après un coude derrière la porte pour la protéger des tirs extérieurs.
Automatic deployment|Placement automatique
Without a banner, residents spread toward the announced gates. With R, click a reachable tile to place the selected banner. Click it again to remove it. To remove both, select each one in F in turn.|Sans bannière, les habitants se répartissent vers les entrées annoncées. Avec R, cliquez sur une case accessible pour placer la bannière active. Recliquez pour la retirer. Choisissez chacune avec F pour enlever les deux.
Split your guard|Divisez la garde
With two banners, the one selected in F gets most fighters. Residents whose number is a multiple of three go to the other. Guards cover 8 tiles around their flag and 7 around the well. Remove distant flags when the fight moves home.|Avec deux bannières, celle choisie dans F reçoit le gros des forces. Les numéros multiples de trois vont à l’autre. La garde couvre 8 cases autour du drapeau et 7 autour du puits. Retirez les drapeaux éloignés si le front recule.
Save the wounded|Sauvez les blessés
Turning on retreat sends fighters below one third health to bed. After that, they leave at a quarter or less. During a wave they return at two thirds. Hold position disables automatic withdrawal.|En activant le repli, les combattants sous un tiers de vie vont au lit. Ensuite, le seuil passe à un quart ou moins. Pendant l’assaut, ils reviennent aux deux tiers. Tenir la position annule le repli automatique.
See the ambush coming|Repérez l’ennemi
Enemies appear within 4 tiles of an ally, 10 of a Scout or 7 of the well. Champions are always visible. Detection reveals the entire army.|L’ennemi apparaît à 4 cases d’un allié, 10 d’un Éclaireur ou 7 du puits. Les champions restent visibles. La détection révèle toute l’armée.
""")

lesson(20, "powers", """
Choose a power in the bottom rail or on the war table. The three gate spells each consume 1 noise at their own gate. Casting any of them starts a shared 12-second cooldown.|Choisissez un pouvoir en bas ou au conseil. Chacun des trois sorts coûte 1 de bruit à son entrée. Les trois partagent un délai de 12 secondes après chaque sort.
A    /    West    /    Cinder burst|A    /    Ouest    /    Braise
Target open ground connected to the well. Each spotted enemy in the circle takes 20 base damage. Survivors except Link are stunned for 1 second. Wait until the head of the column reaches a bend so you catch the second rank too.|Visez un passage relié au puits. Chaque ennemi repéré dans le cercle reçoit 20 dégâts de base. Les survivants, sauf Link, sont étourdis 1 seconde. Visez un coude quand la tête de colonne y arrive pour toucher aussi le deuxième rang.
B    /    North    /    Quick hands|B    /    Nord    /    Hâte
This spell reaches every worker. For 20 seconds, imps and couriers walk faster and do twice the work per tick. Start it when workers reach a vein or have several crates to install. Let the effect end before casting it again.|Le sort atteint tous les ouvriers. Pendant 20 secondes, lutins et porteurs avancent plus vite et travaillent deux fois plus vite. Lancez-le quand ils atteignent un filon ou posent plusieurs caisses. Attendez la fin de l’effet avant de le relancer.
C    /    East    /    Mend|C    /    Est    /    Soin
Choose an open, connected tile near wounded allies. Each injured ally in range recovers up to 35 HP. Put the center behind your front line to reach the next rank. A damaged well needs Repair for 4 rupees instead.|Choisissez une case libre et reliée près des blessés. Chacun récupère jusqu’à 35 PV. Visez derrière la première ligne pour atteindre aussi le rang suivant. Pour le puits, commandez une réparation à 4 rubis.
Aim during a pause|Visez pendant la pause
Cinder burst and Mend use a circle of radius 2 with line of sight. Walls block the effect. Only one power waits at a time. Click the same power again to cancel. On resuming, the game checks the target and cost again before charging you.|Braise et Soin ont un rayon de 2 cases et exigent une ligne de vue. Un mur arrête l’effet. Un seul pouvoir peut attendre. Recliquez sur le pouvoir pour annuler. À la reprise, le jeu revérifie la cible et le coût avant le paiement.
Save a charge for the breach|Gardez de quoi réagir
At the start of a wave, 1 noise falls to 0 on a chosen gate. Keep 2 there if you want one cast after the attack begins. The Phantom Knight has a separate cost.|Au début de l’assaut, 1 de bruit tombe à 0 sur un accès choisi. Gardez-en 2 pour lancer un sort après l’entrée de l’ennemi. Le Chevalier fantôme a son propre coût.
""")

lesson(26, "map", """
Press 9. Select a pin to read the local rule, wave count and scheduled start. Continue points toward the next unfinished region. The two free-play mines stay available below.|Appuyez sur 9. Chaque repère affiche sa règle, les vagues et leur horaire. Continuer indique la prochaine région à conquérir. Les deux mines libres restent accessibles en bas.
Win a region, open two paths|Une victoire, deux chemins
Begin in Lost Woods. Each Light World win unlocks the next stop and its own reflection. Press Y on the map to turn the Magic Mirror. You can also cross straight from a Light World victory.|Partez des Bois Perdus. Chaque victoire dans la Lumière ouvre la région suivante et son propre reflet. Sur la carte, Y active le miroir magique. Vous pouvez aussi passer directement après une victoire dans la Lumière.
What crosses the mirror|Ce qui traverse le miroir
The reflection inherits completed rooms, passages and bridges. Seams move to nearby faces. Open Starter plans to find the new survey. Recruit a fresh guard and rebuild traps. The old purse, pending jobs and timer stay behind.|Le reflet hérite des salles achevées, passages et ponts. Les filons se déplacent. Consultez Plans de départ pour les retrouver. Recrutez une garde et reposez les pièges. Bourse, chantiers et chronomètre restent de l’autre côté.
Pay for the inheritance|Le coût de l’héritage
Restored rooms other than treasuries consume up to 80 of your 120 starting rupees. At least 40 remain. Check what survived before placing new plans.|Les salles restaurées hors trésorerie absorbent jusqu’à 80 des 120 rubis de départ. Il reste au moins 40 rubis. Vérifiez ce qui a survécu avant de bâtir.
Collect nine seals|Réunissez les neuf sceaux
The first win in each reflection grants 5 more HP to future campaign wells. Nine seals raise the starting maximum from 300 to 345. Replaying cannot farm extra seals.|La première victoire de chaque reflet ajoute 5 PV aux prochains puits de campagne. Neuf sceaux portent le maximum initial de 300 à 345 PV. Un même reflet ne donne qu’un sceau.
""")

lesson(33, "help", """
Use H for help and K to save. You can also choose Save now in this panel. Close it to return to the mine. Keep your original profile if you are testing another version.|H ouvre l’aide et K sauvegarde. Vous pouvez aussi choisir Enregistrer maintenant. Fermez le panneau pour revenir à la mine. Gardez votre profil d’origine pour tester une autre version.
Win the siege|Remportez le siège
Keep the well above zero and defeat the last invader, including queued reinforcements. Victory earns one mark. Earn a second for taking no well damage and a third for losing no colony members. Repairs cannot erase damage already taken.|Gardez le puits en vie et éliminez tous les ennemis, renforts compris. Une marque récompense la victoire, une autre le puits indemne et la dernière une colonie sans pertes. Une réparation n’efface pas les dégâts subis.
Leave and resume|Quittez et reprenez
Press 9 to travel. Your Triforge slot keeps each of the 20 sites independently. Only the active colony advances. Return to its pin to resume with the same orders, camera and speed. Quit before switching profiles.|Avec 9, changez de région. Le fichier Triforge conserve séparément les 20 sites. Seule la colonie active évolue. Revenez au repère pour retrouver vos ordres, le cadrage et la vitesse. Quittez avant de changer de profil.
Start over locally|Recommencez sur place
At zero HP the well falls. Play again or use H and confirm Restart for a fresh run at this site only. The other colonies, unlocked regions, best scores and seals stay intact.|À zéro PV, le puits tombe. Rejouez ou confirmez Recommencer dans H pour reprendre ce site à zéro. Les autres colonies, régions ouvertes, records et sceaux restent intacts.
Recover mine    /    Older first-wave losses|Rétablir le puits    /    Anciennes défaites
If the first wave won before any combat resident arrived, with no losses on either side and no early call, Recover mine may appear. It clears the invaders, restores the well and resumes recruitment without erasing your work.|Si le premier assaut a gagné sans combattant résident, sans pertes des deux côtés et sans appel anticipé, Rétablir le puits peut apparaître. Ce choix chasse l’ennemi, répare le puits et relance le recrutement en conservant le travail.
""")

# Native menu label, facility, description. A single room is a connected group.
FACILITIES = {
    "Treasury": ("Treasury|Trésorerie", "100 storage|100 de capacité",
        "Every tile adds 100 storage. Expand to eight connected tiles with two workers to promote a Courier. Put the next depot beside a busy mine face.|Chaque case stocke 100 rubis. Avec deux ouvriers et huit cases reliées au puits, un Porteur apparaît. Placez le prochain dépôt près des filons."),
    "Dorm": ("Dormitory|Dortoir", "1 bed|1 lit",
        "A 4 × 3 room yields six beds. One free bed is enough to admit a Scout. A Giant needs two. Selling a tile can leave a resident without a bed.|Une salle de 4 × 3 donne six lits. Un lit libre suffit pour un Éclaireur, deux pour un Colosse. Vendre une case peut priver un habitant de lit."),
    "Coop": ("Chicken coop|Poulailler", "1 nest|1 nid",
        "A 4 × 2 coop makes two nests. Each hatches a hen every 20 seconds and holds up to two. One nest attracts a Sentinel. Two and a forge qualify a Giant.|Une salle de 4 × 2 donne deux nids. Chacun produit une poule en 20 secondes et en garde deux. Un nid attire une Sentinelle. Deux et une forge attirent un Colosse."),
    "Yard": ("Training yard|Entraînement", "1 target|1 cible",
        "A 2 × 2 yard attracts a Spearman. Expand to eight adjoining tiles for two targets and a Crypt Guard. Training costs 3 rupees per session.|Un terrain de 2 × 2 attire un Lancier. Huit cases contiguës donnent deux cibles et permettent de recruter un Garde des cryptes. Une séance coûte 3 rubis."),
    "Forge": ("Workshop|Atelier", "1 forge|1 forge",
        "Build a 2 × 2 workshop for 56 and favor a Smith at the well. This is the first step toward repairs, doors and traps. Leave a path for crate delivery.|Bâtissez un atelier de 2 × 2 pour 56 rubis et favorisez un Artisan au puits. Vous préparez réparations, portes et pièges. Laissez un passage pour les caisses."),
    "Archive": ("Library|Bibliothèque", "1 desk|1 pupitre",
        "Spend 64 for a 2 × 2 library. An Arcanist studies Detection first, then the slowing seal. Each takes 50 seconds of study, or 35 in Eastern Palace.|Une bibliothèque de 2 × 2 coûte 64 rubis. Un Arcaniste étudie la détection puis le sceau de lenteur. Comptez 50 secondes par étude, ou 35 au Palais de l’Est."),
    "Wall": ("Fortified wall|Mur renforcé", "120 HP|120 PV",
        "Imps build it directly in 3.2 seconds. Keep the well ring free. Block a side passage to steer invaders toward your traps. A Smith can brace the wall later.|Un lutin bâtit le mur en 3,2 secondes. Laissez le tour du puits libre. Fermez une voie latérale pour diriger l’ennemi vers les pièges. Un Artisan peut ensuite étayer le mur."),
    "Door": ("Door|Porte", "170 HP|170 PV",
        "Allies pass until you lock it with I. Enemies must detour or break through. You cannot lock an occupied door or one on the well ring. A shut door blocks shots.|Les alliés passent sauf si vous verrouillez avec I. L’ennemi contourne ou enfonce la porte. Verrouillage impossible sur le pourtour du puits ou si la case est occupée. Une porte arrête les tirs."),
    "Fix": ("Repair|Réparer", "+40 well HP|+40 PV au puits",
        "Order one well repair at a time. A device repair restores its full HP and clears cracks. Both require a workshop, a Smith and a delivery. Replace a destroyed device.|Une seule réparation du puits à la fois. Sur un dispositif, la réparation rend tous les PV et efface les fissures. Il faut atelier, Artisan et livraison. Remplacez le dispositif détruit."),
    "Spikes": ("Spikes|Pointes", "Contact",
        "A unit must step directly on the plate. Put it on the enemy side of a door or at a bend. A 47 HP Footman survives one hit. Have a guard ready to finish the job.|La cible doit marcher sur la plaque. Posez-la devant la porte côté ennemi ou dans un virage. Un Fantassin de 47 PV survit au premier coup. Gardez un défenseur à proximité."),
    "Turret": ("Turret|Statue", "Straight line|En ligne droite",
        "Press O to rotate. Cover a clear, straight lane up to six tiles long. Its arrow shows the firing direction. Keep a door out of the line of fire. Lake Hylia grants 12 shots.|Orientez avec O. Couvrez jusqu’à six cases en ligne droite. La flèche montre le sens du tir. Laissez le champ libre devant la statue. Le Lac Hylia offre 12 tirs."),
    "Seal": ("Seal|Sceau", "5 s slow|5 s de lenteur",
        "After the second discovery, place a seal at a corner. It slows a nearby target for 5 seconds. Pair it with a turret so the victim spends longer in its lane.|Après la deuxième découverte, placez un sceau au coin. Il ralentit une cible proche pendant 5 secondes. Associez-le à une statue pour prolonger l’exposition au tir."),
}

UNITS_TEXT = {
    0: ("Four at the start|Quatre au départ", "Dig, claim, build, carry, install. Pick, lamp and rupee mark different imps with the same job. An imp flees from danger and never counts toward the three defenders.|Creuse, revendique, bâtit, transporte et installe. Pioche, lampe et rubis illustrent le même métier. Le lutin fuit le danger et ne compte jamais parmi les trois défenseurs."),
    3: ("8 treasury tiles + 2 workers|8 cases de trésorerie + 2 ouvriers", "An existing imp becomes a Courier. It moves faster, favors hauling and still carries up to 25 rupees. Extend the treasury to speed up a distant mining operation.|Un lutin devient Porteur. Il se déplace plus vite et privilégie le transport, toujours par lots de 25 rubis. Agrandissez la trésorerie pour accélérer les livraisons."),
    19: ("1 nest per 4 coop tiles|1 nid pour 4 cases de poulailler", "Each hen is one meal. A resident can reserve one before reaching it. Inspect a hen or nest to check the food supply. A Giant takes two hens at a time.|Une poule fournit une ration. Un habitant peut la réserver avant d’arriver. Inspectez une poule ou un nid pour vérifier les réserves. Un Colosse prend deux poules par repas."),
    4: ("1 bed   /   Maximum 2|1 lit   /   Maximum 2", "Patrols near an entrance. A Scout spots troops within 10 tiles and warns of arrivals. Keep an escape route. Its low health makes a long duel risky.|Patrouille près d’un accès. Repère à 10 cases et annonce les arrivées. Laissez une retraite libre. Sa santé fragile rend les duels prolongés dangereux."),
    5: ("1 bed + 1 nest|1 lit + 1 nid", "Halves damage from the front. Send it to a narrow bend with a Spearman behind it. Watch for a second route that could expose its back.|Divise par deux les dégâts de face. Placez-la dans un coude avec un Lancier derrière. Surveillez les chemins qui permettraient de la prendre à revers."),
    6: ("1 bed + 1 target|1 lit + 1 cible", "A three-tile reach lets it attack over a front rank. Give it a clear lane behind a Sentinel. A door between the spear and its target stops the attack.|Sa portée de trois cases permet d’attaquer derrière la première ligne. Placez-le derrière une Sentinelle. Une porte entre la lance et la cible arrête le coup."),
    7: ("1 bed + 2 targets|1 lit + 2 cibles", "Rises once with 48 HP if another living resident is visible within two tiles. It is stunned for 1.2 seconds on rising. Keep a partner nearby.|Se relève une fois avec 48 PV si un autre habitant vivant est visible à deux cases ou moins. Reste étourdi 1,2 seconde au réveil. Gardez un allié près de lui."),
    8: ("1 bed + 1 forge|1 lit + 1 forge", "Makes crates, reloads traps and braces walls. A Smith can fight but loses work time during attacks. Leave a quiet interval before calling another wave.|Fabrique les caisses, recharge les pièges et renforce les murs. L’Artisan combat mais perd du temps de travail. Laissez-lui un répit entre les assauts."),
    9: ("1 bed + 1 desk|1 lit + 1 pupitre", "Studies between fights. Its five-tile magic works best across open lanes. While recharging at close quarters it tries to back away. Leave space behind it.|Étudie entre les combats. Sa magie porte à cinq cases. Au contact, il cherche à reculer pendant la recharge. Laissez de la place derrière lui."),
    10: ("2 beds + 2 nests + 1 forge|2 lits + 2 nids + 1 forge", "Every six seconds at most, a 1.3-second windup leads to a slam within two tiles. It adds 8 damage and stuns for 0.8 seconds. Budget two meals.|Au plus toutes les 6 secondes, il prépare 1,3 seconde un choc à deux cases qui ajoute 8 dégâts et étourdit 0,8 seconde. Prévoyez deux rations."),
    11: ("1 free bed among 6 + 1 desk|1 lit libre sur 6 + 1 pupitre", "Each hit slows the target for 1.7 seconds. An Archer deals 7 extra damage against it. Hold a corner and draw archers into a short fight.|Chaque coup ralentit la cible 1,7 seconde. Un Archer lui inflige 7 dégâts supplémentaires. Tenez un angle pour forcer les archers à se rapprocher."),
    12: ("The first test|Le premier test", "Marches toward the well. One plate takes 26 of its 47 HP. A second charged plate or a guard behind the first can finish it. Expect a column behind the first soldier.|Marche vers le puits. Une plaque retire 26 de ses 47 PV. Une seconde plaque ou un garde peut l’achever. Attendez une colonne derrière le premier soldat."),
    13: ("Armored advance|Avancée en armure", "Nearly twice as tough as a Footman. A fresh three-charge plate holds only 78 total damage. Combine traps with a rear rank that can strike while a Sentinel holds the lane.|Presque deux fois plus robuste qu’un Fantassin. Une plaque pleine ne totalise que 78 dégâts. Ajoutez un second rang de tireurs derrière une Sentinelle."),
    14: ("Reach and sightlines|Portée et ligne de vue", "Shoots from five tiles and hits Wardens for 7 extra damage. Put your banner around the bend to draw it closer. Keep your wounded out of its sight.|Tire à cinq cases et inflige 7 dégâts de plus aux Gardiens tenaces. Ralliez derrière un coude pour le faire approcher. Coupez la ligne de vue vers les blessés."),
    15: ("Breach specialist|Spécialiste des brèches", "Spots adjacent traps and hits structures for 28 per blow. Seven blows break a 170 HP door. Put a guard near the breach and keep a second trap beyond the first corner.|Repère les pièges voisins et inflige 28 dégâts aux structures. Sept coups brisent une porte de 170 PV. Gardez la brèche et prévoyez un deuxième piège après le virage."),
    16: ("Second-rank threat|Menace au deuxième rang", "Its chain reaches two tiles. A one-tile gap will not keep your fragile recruits safe. Slow it in an open lane and let Spearmen or an Arcanist attack from beyond its reach.|Sa chaîne porte à deux cases. Un seul intervalle ne protège pas les recrues fragiles. Ralentissez-le dans une allée et laissez les Lanciers ou un Arcaniste tirer hors de portée."),
    17: ("Spin    /    1.3 s warning|Tourbillon    /    préavis de 1,3 s", "While guarding, his shield cuts frontal projectiles to a quarter. Flank him. Every 6 seconds at most, he can spin for 26 base damage and stun for 0.8 seconds within two tiles. Pull back on the warning.|En garde, son bouclier réduit les tirs de face au quart. Contournez-le. Au plus toutes les 6 secondes, son tourbillon inflige 26 dégâts de base à deux cases et étourdit 0,8 seconde. Reculez dès l’alerte."),
    18: ("Light blade    /    1.6 s warning|Lame de lumière    /    préavis de 1,6 s", "Her blade can strike every 8 seconds in a straight line of up to three tiles for 18 base damage. Move sideways out of the marked tiles. A solid obstacle breaks the line.|Toutes les 8 secondes, sa lame peut frapper jusqu’à trois cases en ligne droite pour 18 dégâts de base. Sortez de la ligne marquée par le côté. Un obstacle solide coupe le rayon."),
    20: ("4 kills + 25 free rupees|4 ennemis vaincus + 25 rubis libres", "Hunts Link and Zelda first. He passes through allies in tight corridors and takes a quarter of frontal missile damage. Every third blow sweeps all visible foes within two tiles. He uses no beds, food or wages.|Chasse d’abord Link et Zelda. Il traverse les alliés et ne subit qu’un quart des dégâts des tirs de face. Tous les trois coups, il balaie les ennemis visibles à deux cases. Aucun lit, repas ou salaire."),
}

KEYS = [
    [("1","Dig or claim|Creuser ou revendiquer"),("2","Treasury|Trésorerie"),("3","Dormitory|Dortoir"),
     ("4","Chicken coop|Poulailler"),("5","Training yard|Entraînement"),("6","Workshop|Atelier"),
     ("7","Library|Bibliothèque"),("8","Bridge|Pont"),("F","Defenses and tactics|Défense et tactique"),
     ("O","Rotate turret|Orienter une statue"),("R","Rally|Rallier"),("End|Fin","Summon or locate|Invoquer ou localiser")],
    [("9","World map|Carte du monde"),("Y","Magic Mirror|Miroir magique"),
     ("0","War table|Conseil de guerre"),("W","Well and recruits|Puits et recrutement"),
     ("I","Inspect|Inspecter"),("U","Toggle job priority|Changer la priorité"),
     ("B  /  L","Cancel job / sell|Annuler / vendre"),("N","Call wave early|Avancer l’assaut"),
     ("Space  /  T|Espace  /  T","Pause / speed|Pause / vitesse"),
     ("H  /  K","Help / save|Aide / sauvegarde"),("Home","Center on well|Recentrer sur le puits"),
     ("PgUp / PgDn","Zoom in / out|Zoom avant / arrière")],
]

TROUBLE = [
    (3,"How do I start a colony?|Comment fonder une colonie ?",
     "In Triforge, add your own US copy of A Link to the Past and create a separate profile. Install the mod, open an empty slot and choose Lost Woods. The Mac app creates a dedicated 1.3 profile.|Ajoutez votre copie américaine de A Link to the Past dans Triforge et créez un profil séparé. Installez le mod, ouvrez un fichier vide et choisissez Bois Perdus. L’app Mac crée un profil 1.3 dédié."),
    (9,"Beds are empty but nobody joins.|Des lits vides et aucune arrivée.",
     "Check W for a paused queue, missing room or blocked exit. A new Scout needs a bed and there can only be two. Build a nest or target to unlock more recruits.|W indique une pause, un équipement absent ou une sortie bloquée. Un Éclaireur exige un lit et la limite est de deux. Un nid ou une cible ouvre un autre métier."),
    (5,"Mining stopped paying.|Les rubis ne rentrent plus.",
     "Look for loose gems and a full vault. Add storage beside the tunnel, unlock doors and check reserved costs. A gem carried by an imp still has to reach a depot.|Cherchez les rubis au sol et les dépôts pleins. Ajoutez un dépôt, déverrouillez les portes et vérifiez les fonds réservés. Les rubis en transit doivent encore arriver."),
    (14,"The order never becomes a trap.|La commande ne devient pas un piège.",
     "Check the forge, the Smith and the delivery route. A seal also needs two discoveries. A red cross on an existing trap means it needs a reload.|Vérifiez la forge, l’Artisan et le trajet de livraison. Le sceau exige deux découvertes. Une croix rouge sur un piège posé indique une recharge nécessaire."),
    (16,"The turret never fires.|La statue ne tire pas.",
     "Check its ammo with I and direction with O. It needs an active attack, a clear straight lane and an enemy within six tiles. A door can block a perfect shot.|Vérifiez les charges avec I et le sens avec O. Il faut un assaut en cours et une cible à six cases en ligne droite. Une porte peut bloquer le tir."),
    (18,"The attack came from a different side.|L’attaque vient d’ailleurs.",
     "Check whether the forecast had locked. Mining and powers change noise. Open routes outrank blocked routes. Enemies can still change paths after the warning.|Vérifiez si le choix était fixé. Extraction et sorts changent le bruit. Les voies ouvertes passent avant les voies bloquées. Le trajet peut encore changer après l’alerte."),
    (24,"Four flames, but no summon.|Quatre flammes, aucune invocation.",
     "Wait for an active assault. Reserve 25 free rupees. Move off a gate or busy tile. Check whether you already summoned in this siege or queued a different power.|Attendez un assaut. Gardez 25 rubis libres. Évitez les entrées et cases occupées. Vérifiez si vous avez déjà invoqué le chevalier ou préparé un autre pouvoir."),
    (33,"I need a slower pace or a different language.|Je veux ralentir ou changer de langue.",
     "Use Space while planning, then select 0.5×. Choose FR or EN in the rail or switch in H. Save with K before leaving. The language is stored with the mod profile.|Planifiez avec Espace puis choisissez 0,5×. Utilisez FR ou EN dans la barre ou changez de langue avec H. Sauvegardez avec K. Le profil conserve la langue."),
]
