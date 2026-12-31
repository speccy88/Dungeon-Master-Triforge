# Campaign illustrations, emblem and portraits

The game uses the new crowned well on the title screen, map, well button and victory panel. The Mac launcher and printable guides use the same master. Run `dotnet run --project QA -c Release -- --brand` with `rsvg-convert` installed to export the transparent logo kit to `dist/Dungeon-Master-Logo.zip`. The standalone wordmark uses vector paths from the game's own pixel alphabet. The wide and two-line SVGs embed the original PNG medallion.

The two landscape sheets were created with the built-in imagegen tool. Each sheet is a 3 × 3 texture atlas. The board reads its cartography separately at runtime from the player's own game through Triforge.

## Content/light.png

```text
Create one single usable video game texture atlas of NINE fantasy landscape banners. Perfect rectangular 3 by 3 grid. Overall canvas WIDE LANDSCAPE 2:1 aspect, 1920x960 if possible. Three columns of identical width, three rows of identical height, every one of the nine panels is a wide panoramic 2:1 landscape. No padding, borders or gutters at all. Each panel is its own completely independent scene with a strong recognizable subject at its center. Hard straight cuts between the nine. Each painting must run edge to edge. No written letters, captions, UI, map symbols, typography, numbers, logos, signatures, people, or characters. Style is exquisite, luminous hand-placed 16-bit Japanese fantasy pixel art, intricate sharply defined pixel clusters, beautifully composed RPG travel destination backgrounds. Powerful cinematic lighting, expressive clouds and atmospheric perspective, strong recognizable silhouettes and high contrast at tiny size, rich jewel colors. Original locations, never copy game assets.
Sunlit world. Read from left to right. TOP ROW: [1] A mysterious lush jade old-growth forest with gnarly giant trunks framing an ancient mossy stump in the clearing, sun shafts and golden fireflies, turquoise mist. [2] Cozy sunlit medieval rural village with half-timbered red roof cottages, lit forge and a prominent windmill with distant blue mountains. [3] Windblown desert golden ochre dunes with an enormous ancient stone serpent gate carved into a red cliff. MIDDLE ROW: [4] A cypress marsh at golden sunset with cattails and rickety wooden boardwalk over green water, huge orange sun reflected. [5] Beautiful expansive sapphire-blue mountain lake in daylight with a small distinctive rocky island shrine, white sailing boat and billowing white clouds. [6] Massive terraced ancient eastern stone temple with teal carved arch, broad staircase flanked by two giant stone sentinels, warm honey light. BOTTOM ROW: [7] Powerful luminous turquoise waterfalls through a steep emerald gorge, rainbow and sparkling pool. [8] High angular volcanic mountain summits, orange lava, lightning against purple storm clouds, long spindly suspension bridge. [9] Iconic royal gray fantasy castle with many blue spires, brilliant red pennants, medieval towers, golden dusk sky and a stone bridge over the moat.
```

## Content/shadow.png

```text
Create one single usable video game texture atlas of NINE fantasy landscape banners. Perfect rectangular 3 by 3 grid. Overall canvas WIDE LANDSCAPE 2:1 aspect, 1920x960 if possible. Three columns of identical width, three rows of identical height, every one of the nine panels is a wide panoramic 2:1 landscape. No padding, borders or gutters at all. Each panel is its own completely independent scene with a strong recognizable subject at its center. Hard straight cuts between the nine. Each painting must run edge to edge. No written letters, captions, UI, map symbols, typography, numbers, logos, signatures, people, or characters. Style is exquisite, luminous hand-placed 16-bit Japanese fantasy pixel art, intricate sharply defined pixel clusters, beautifully composed RPG travel destination backgrounds. Powerful cinematic lighting, expressive clouds and atmospheric perspective, strong recognizable silhouettes and high contrast at tiny size, rich jewel colors. Original locations, never copy game assets.
The dark mirror world. Keep detail clear even in shadow. Read from left to right. TOP ROW: [1] Haunted sinister violet forest of claw-like dead trees framing an enormous skull-shaped cavern, poisonous green luminous mists. [2] Decrepit medieval outlaw village under copper-red moon, crooked dark roofs and chimneys, lanterns in the windows, plum sky. [3] A thunderstorm over poisonous swamp with half-submerged ancient serpent statues, a bolt of forked white lightning, eerie emerald light. MIDDLE ROW: [4] Ancient stone palace with enormous heavy sluice gates and roaring green floodwater, sharp blue moonlight. [5] Sparkling icy crystalline blue palace on a frozen lake with fractal ice spires and pale aurora. [6] Obsidian stepped dark temple under a blood-red sun with huge tusks flanking a purple glowing doorway, broad stairs, fire braziers. BOTTOM ROW: [7] A sinister deep turquoise lake surrounded by twisted mountains, concentric glowing ripples between a mysterious circle of standing stones rising from the water, violet storm sky. [8] An imposing turtle-shaped volcanic rock formation carved in the wall of a mountain, glowing orange lava pouring out of the mouth and white lightning in an inky purple sky. [9] An immense and majestic golden stepped pyramid alone in the center of a cursed landscape, long grand stair up the facade, glowing crack at its apex under a giant amber solar eclipse and swirling magenta-red clouds.
```

## Package/icon.png

Built-in imagegen. The two inputs were the supplied screenshot of the crowned well and the previous 288-pixel package icon. The new master is a transparent PNG. The small badge, banner and Mac icon sizes are derived locally, with the wordmark still drawn from the project’s own pixel alphabet.

```text
Redesign the user's attached Dungeon Master icon as a single polished fantasy strategy game emblem. This is the SAME distinctive symbol, substantially improved as a premium graphic with richer craft. Re-draw from scratch in crisp hand-illustrated vintage 16-bit fantasy box art with precise ink outlines and bold cel shading, clean enough to read at 48 pixels. Single icon, straight-on, perfect symmetry, feels like an enamel and gold heraldic badge.

The silhouette is a solid round antique-gold medallion, with a dark midnight indigo enamel face and ONE clean, chunky, chamfered bright gold rim, subtly beveled with tiny corner glints. The round rim is the boundary of the art. Inside it, feature the eponymous magical WELL, a weighty low oval ring of large, faceted slate masonry blocks seen in shallow three-quarter perspective, enclosing an intense luminous AQUA TURQUOISE elliptical inner edge and an inky bottomless void with a tiny sparkling spiral of cyan light descending inside. In the foreground center of the stone wall set one large brilliant-cut upright turquoise six-sided rupee in a beveled gold mount, with a sharp bright facet. Above the well in the top half, a powerful readable warm gold three-point royal crown, rising behind the stone rim and visually joined to it. One large upright ruby-red faceted hexagonal rupee set in the tall central crown point. Two smaller plain golden points. Keep large negative spaces around the crown. Details subordinate to the strength of the silhouette. Subtle golden edge light from above, reflected blue light on the undersides of stone. High contrast midnight, antique yellow gold, a single cherry-red stone and vivid cyan. Very few four-point specular glints. Compact and iconic, chunky yet elegant, meticulously finished. No busy jewelry, no character, no lettering or words, no watermark, no streaks outside the ring, no fuzzy pixelation, no ambient outer glow, no background scene. Maintain a perfectly circular fully intact gold outer ring. The medallion fills 94% of a square canvas centered with minimal even margins. Completely TRANSPARENT everywhere outside the circular medallion, fully opaque inside.
```

## Creature portraits

The two character sheets use the built-in imagegen tool in reference-image editing mode. The colony sheet uses the supplied toolbar and the game's sprite gallery. The second sheet takes its lighting, ink and palette from the first, plus the game and supplied character references. Both are original close-ups. The animated map sprites stay separate. The PNGs are textures, with no labels, bars or frames baked in. The renderer applies the translated names, the unit's actual health and the frame for its current state.

Read cells left to right, then top to bottom. The first three portraits depict the same type of imp. Their assignment uses the permanent unit ID. The pick, lamp and rupee have no effect on the imp's abilities.

| Sheet | Column 1 | Column 2 | Column 3 | Column 4 |
| --- | --- | --- | --- | --- |
| Colony 1 | Imp with pick | Imp with lamp | Imp with rupee | Courier |
| Colony 2 | Scout | Sentinel | Spearman | Crypt Guard |
| Colony 3 | Smith | Arcanist | Giant | Warden |
| Surface 1 | Footman | Knight | Archer | Sapper |
| Surface 2 | Flail Guard | Link | Zelda | Hen |

Use `python3 QA/atlas.py` to export the individual PNGs and a bilingual index to `dist/Dungeon-Master-Portraits.zip`. The two atlases use the same five-pixel seam inset as the game. The Phantom Knight uses the full standalone image. Only the player guides use smaller print copies.

### Content/creatures.png

```text
Repaint the tiny Dungeon Master creature roster pictured in the two references into a production texture atlas of TWELVE original monster portraits. Deliver only the art asset. The first reference is a tiny cropped toolbar and the second is a debug gallery of sprites; their first two rows show species and colors. Ignore interface, letters and layout in the references. Create brand new dramatic, characterful painted closeups.

EXACT OUTPUT GEOMETRY: landscape 4:3 canvas. EXACTLY FOUR equal COLUMNS across and THREE equal ROWS down. Twelve identical square cells, perfect regular 4-by-3 grid without gutters. Seamless flush edge-to-edge tiles, exact butt cuts at x=25%, 50%, 75% and y=33.33%, 66.67%. No strokes at boundaries. Each cell is an independent fully painted scene occupying every pixel of its square. Zero labels, absolutely no typography, frames, edges, bars, chip icons, rounded corners, decorative UI, or watermarks. Do not let subjects overlap across squares.

ART DIRECTION: premium hand-painted 2D dark fantasy RPG portraits for a classic dungeon management game, enchanting, wicked, tactile jewel-toned gouache with bold anime cel-shadow shapes, weighty graphic ink contours, sharply articulated sculptural planes and a few controlled brush marks. Same artist, same finish, same camera distance and shared dramatic diagonal lighting in all cells. Warm amber edge from upper left, clean cold cyan bounce from below, rich ink-violet shadows, luminous eyes against dark muted cavern backgrounds with sparing glints of magic. Bold simple silhouette and facial shapes read at tiny 80px. Not photorealism or 3D. No pixelation. Each creature is HUGE from the shoulders up, face nearly fills its entire own square, eyes centered at about 40% of cell height, forehead close to top, shoulders and horns cropped at edges, lower fifth dark shoulder shadows. No tiny full-body characters. Give every monster a distinct personality.

Top row, left to right:
1. IMP MINER. Small black shadow face with two bright white-yellow oval eyes and two tiny tusks beneath an enormous pale-mint crystalline spiral shell helmet like a faceted turquoise snail dome. Amber claws grip iron pickaxe at left edge. Curious, eager, facing right.
2. Second individual of exactly same imp species. Mint spiral crystal dome helmet, black shadow face with luminous ivory eyes, short tusks, dark leather brow strap and a small glowing amber miner's lamp set in the strap. Front-facing, determined.
3. Third imp miner of the same species. Seafoam gem shell with spiral ridges and a chipped edge. Dark void face, white eyes, two tusks, mischievous eyes glancing left at the large faceted red rupee held in his amber claw.
4. COURIER. A crafty small green hooded goblin thief with a golden hooked nose, large pointed ears, gold earring, cheeky wide toothy smile, magenta scarf, brown satchel over shoulder.

Middle row, left to right:
5. SCOUT. Blue violet bat with sharp enormous pointed tangerine-lined ears, lilac fur, icy white expressive eyes, two little fangs and leathery wings folded up on the sides of its face.
6. SENTINEL. Stocky quadruped orange reptile guard, wearing a glossy lime-green armored skull shaped helmet with an ivory spike, his alert amber eye and ochre snout with tusks peek out, in right facing three-quarter profile. The shell is bright leaf green.
7. SPEARMAN. Feral orange-red pig goblin warrior with enormous yellow lined pointed ears, a small ivory forehead horn, cyan eyes, pink pig snout and a confident grin. Blue and scarlet collar, polished steel spearhead to left edge.
8. CRYPT GUARD. Bare ivory skeletal face, slightly inhuman bony brow, two small blazing orange eyes in dark sockets. Red scarf, dark emerald shoulder armor. Absolutely bare skull, no helmet or hood.

Bottom row, left to right:
9. SMITH. A fierce, heavy, square-jawed ochre clay and rock golem with a massive broken-stone brow, molten honey glowing eyes, and forge sparks on an iron hammer beside his craggy head. Appears sculpted from golden earth.
10. ARCANIST. Oversized bright burnt-orange tall conical wizard hat with a floppy wide brim and a little yellow glint. Pure featureless black void for a face with ONLY two tall white vertical eyes under the brim, no mouth or nose. Vivid grassy green robes with ivory edging, a scarlet diamond bib. Mysterious emerald spell-light.
11. GIANT. Hulking red-orange ogre cyclops, only ONE enormous central eye with bright sky blue iris and yellow sclera, white side hair falling in two tufts, broad boar snout, thick lower tusks and round protruding ears. Roaring, extremely powerful.
12. WARDEN. An ancient undead mummy wrapped in thick cold white and sea-green linen strips with frayed folds, a narrow crooked black slit revealing two blazing red eyes. Worn dark bronze chains at the neck.

Repeat: it is one flat 4 columns × 3 rows atlas, just the twelve big illustrated portraits filling all twelve equal tiles edge to edge.
```

### Content/surface.png

```text
Please paint the companion character portrait atlas for the same game. The FIRST attached image is the finished creature atlas, use it as the EXACT art-direction reference: replicate only its punchy jewel colors, dramatic warm upper-left light and cyan bounce, ink violet cavern backgrounds, beveled planes of shadow, thick dark outlines with fine hand-inked detailing, distinctive highly expressive cel-painted painterly fantasy style. Same artist and finish. For THIS second sheet use a different layout of FOUR columns and TWO rows. The other reference pictures are the character models to interpret in the established portrait style. This asset will go directly into a fantasy dungeon strategy game.

GEOMETRY: 2:1 wide landscape texture atlas. EXACTLY eight individual portraits, equal square panels. Four columns, two rows. Perfect cuts at x=25%, 50%, 75% and y=50%. All eight tiles are square. Full bleed, edge to edge. No gutter, no margin, no gap or border. NO LETTERING ANYWHERE, no numbers, labels, frames, UI, badges or watermarks. A tight oversized illustrated portrait fills each square: dynamic head, neck and tops of shoulders ONLY, eyes centered at about 42% of cell height, tops of headdresses and shoulders cropped. Each independent face is huge, with a strong silhouette that reads when very small. Charismatic anime facial proportions and hand-painted gouache cel brushwork. No 3D or pixel graphics. No repeats from the reference atlas.

Top row, from left:
1. A brave infantryman, large green enamel open-face kettle helmet and green chain coif, burly sun-browned male soldier with a bristling brown moustache, determined eyes and green mantle, the edge of a silver sword reflecting teal on the left. Distinctly emerald green.
2. The silver knight from the LAST reference. Shining forged steel greathelm, deep narrow horizontal dark visor, punched cross breathing holes, indigo horsehair crest cropped at top. A slash of light across the visor, polished silver pauldrons and royal-blue fabric. In three quarter view facing left.
3. A resolute castle archer with violet-blue hood, pointed ear, dark brows, luminous hazel eyes aimed just past camera, a bowstring taut across the left side and a single gleaming arrowhead in the foreground, dark leather and deep purple shoulder guard.
4. Golden royal lancer from the reference with yellow helmet. Shining warm GOLD faceted closed helmet with narrow slit and a little top ridge, teal tunic and ivory neck wrap, slim steel lance point rising along left border. Convey cool, soldierly precision. Gold and cream palette.

Bottom row from left:
5. Huge heavy flail enforcer in coal-black plate, riveted black iron greathelm with three glowing vertical red slits, scarlet padded trim and thick heavy silver chain links across a shoulder, one spiked ball at left edge. Menacing.
6. The young adult elven swordsman Link as in the supplied reference, expressive determined blue eyes, honey-blond fringe in sharp locks, long pointed ears, forest green cap and tunic, brown leather sword strap, silver-blue highlights. A bright confident look, 3/4 angle facing right. Head fills frame. Keep his familiar hairstyle and green cap.
7. The adult elven warrior princess Zelda from the supplied character art. Tight noble head portrait with luminous blue eyes, two fine braids beside golden-blonde hair, long pointed ears, the angular gold crown of lozenges with the vertical RED jewel over her brow, the dark choker and warm bronze and gold armor at the shoulder. Fierce, regal expression looking left. Head only. Preserve the supplied design.
8. A plump white fantasy hen, vivid scarlet comb and wattle, golden beak, feathery ivory cheeks with pale lavender shadow, comically indignant round dark eyes, close-up big head turned three quarters left. Same dark-violet palette and dramatic storybook lighting, a few warm flecks of hay.

Exactly FOUR equally spaced portraits across the top and FOUR across the bottom on one 2:1 landscape sheet. They fill the canvas completely.
```

## Content/phantom.png

The standalone portrait uses the built-in ImageGen tool in reference-image editing mode. Its references were the player's three horned knights and `Content/creatures.png` for the lighting, color and brushwork. The game reads this entire square as the last portrait in the bestiary. The in-world knight is separately drawn in native pixels in [PhantomArt.cs](../src/Game/PhantomArt.cs). The renderer mirrors the left-facing set to complete the four directions.

The reference-edit prompt was

```text
Create exactly ONE finished SQUARE full-bleed painted portrait illustration of the PHANTOM KNIGHT for a dark fantasy strategy game. Use reference 1 for the identity: adapt the imposing middle and right purple armored figure with twin wicked angular upswept horns of midnight indigo metal, a fully closed great helm, two unmistakable ivory spiral inlays on the brow, two fierce luminous hot pink eyes floating in the deep black horizontal eye slit, faceted cheek guards, and violet pauldrons carved with more spirals. A hairline of burnished gold around the visor and a small fresh diagonal sword scar on one cheek guard distinguish this unique champion. Absolutely NO face, skin, hair, nose, mouth, or skull. Use reference 2 ONLY for exact painting style, scale, palette, and lighting: one more individual illustration in the same collection, not a contact sheet or grid. Use expressive crisp cel-painted planes, richly saturated violet and periwinkle armor, bold dark contours, decisive hard gouache highlights, warm amber torch rim light on the upper left, narrow cyan reflected light on right, against a dark textural indigo cavern with a few escaping violet sparks. Forceful low-angle 3/4 view looking slightly to the left of camera, helmet fills most of the frame, broad shoulders bleed past both bottom corners, eyes just above the center. Keep the horns visible as they curl upward almost to the top corners. The side-lit near pauldron bears one unbroken sculpted lilac spiral. Menacing, legendary, immediately readable in a tiny 90px thumbnail. Tight, dramatic close-up from chest up. Single character only, single square painting. No panel, framing, border, words, numbers, graphic overlay, logo, signature, gradients, photorealism or 3D render.
```
