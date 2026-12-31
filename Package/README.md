# Illustrations de Dungeon Master

Le blason du puits couronné dans `icon.png` est le fichier maître avec fond transparent. Consultez les [notes d’illustration](../docs/Landscape-art.md) pour les références et la consigne de création. L’écran titre associe ce blason à la typographie et aux torches de [Insignia.cs](../src/Game/Insignia.cs).

Depuis la racine du projet, `dotnet run --project QA -c Release -- --covers` reconstruit la bannière, le médaillon de 72 pixels dans `Content/medal.png` et un aperçu du titre dans `.triforge/covers`. Cette étape demande le SDK .NET 9 et ImageMagick. Elle conserve le fichier maître. Le script `scripts/mac_app.sh` décline le blason en icônes Mac de 16 à 1 024 pixels avec transparence.

Pour exporter les logos sur fond transparent, lancez `dotnet run --project QA -c Release -- --brand` avec `rsvg-convert` installé. Le fichier `dist/Dungeon-Master-Logo.zip` contient le blason, la bannière, le titre seul et deux compositions en PNG et en SVG. Les lettres sont vectorielles. Les deux compositions intègrent le blason PNG à sa résolution d’origine.

Les fichiers placés dans ce dossier peuvent être intégrés au mod. Conservez les captures de jeu et le contenu du profil séparément.

Les portraits du bestiaire sont dans `Content/creatures.png`, `Content/surface.png` et `Content/phantom.png`. La commande `python3 QA/atlas.py` extrait les 21 portraits en PNG sans les cadres, les noms ni les jauges. L’archive `dist/Dungeon-Master-Portraits.zip` fournit un index bilingue et la somme SHA-256 de chaque portrait.
