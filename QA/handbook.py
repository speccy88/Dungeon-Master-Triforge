"""Build the two print handbooks from native captures, the game art and balance data.

Run with python3 QA/handbook.py on macOS. No engine, ROM, network or save required.
All coordinates in this file use the top left of a US Letter sheet as origin.
"""
from collections import Counter
import json
from pathlib import Path
import re
from subprocess import run
from tempfile import TemporaryDirectory

from pypdf import PdfReader
from reportlab import rl_config
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import ImageReader, simpleSplit
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas

from atlas import ROOT, ROLES, export
import field_notes as notes


rl_config.useA85 = False
ART = ROOT / "docs/guide"
OUT = ROOT / "output/pdf"
TEMP = ROOT / "tmp/pdfs"
CONTENT = ROOT / "Content"
R = json.loads((CONTENT / "equilibre.json").read_bytes())
UNITS = R["Unités"]
CAMPAIGN = json.loads((CONTENT / "campaign.json").read_bytes())
LOCATIONS = (ROOT / "src/Core/Hyrule.cs").read_text()
VERSION = "1.3.0"
W, H = 612, 792
PAPER, INK, DIM, RUST, SEA, RULE, GOLD, MINT, NIGHT, SAND = map(
    HexColor, ("#FCFAF3", "#191C30", "#494F60", "#91411E", "#00615E", "#D5CAB9",
               "#FFCA71", "#7AEBD2", "#111426", "#F0E9DC"))
for font, name in [("Text", "Trebuchet MS"), ("Bold", "Trebuchet MS Bold"), ("Title", "Georgia Bold")]:
    pdfmetrics.registerFont(TTFont(font, f"/System/Library/Fonts/Supplemental/{name}.ttf"))
WIDTH = pdfmetrics.stringWidth


def clock(sec):
    return f"{sec // 60:02d}:{sec % 60:02d}"


def rectangle(x, y, w, h):
    return x, H - y - h, x + w, H - y


class Guide:
    def __init__(self, lang, portraits):
        self.lang = lang
        self.fr = lang == "fr"
        self.portraits = portraits
        self.titles = [""] + [self.t(s) for s in notes.TITLES]
        self.file = OUT / ("Dungeon-Master-Guide-" + lang.upper() + ".pdf")
        self.c = Canvas(str(self.file), pagesize=(W, H), invariant=1, pageCompression=1,
                        lang="fr-CA" if self.fr else "en-US")
        self.c.setTitle("Dungeon Master " + VERSION + " | " + self.titles[1])
        self.c.setAuthor("Dungeon Master • Triforge")
        self.c.setSubject(self.t("Illustrated player guide for both worlds of Hyrule|Guide illustré des deux mondes d’Hyrule"))
        self.c.showOutline()
        self.shots = {p.stem: p for p in ART.iterdir() if p.suffix in (".jpg", ".png")}
        self.images = {}
        self.used = set()
        self.page = 0

    def t(self, s):
        return s.split("|")[self.fr] if "|" in s else s

    def unit(self, i):
        if i == 19:
            return self.t("Hen|Poule")
        return UNITS[ROLES[i]]["Nom" if self.fr else "EnglishName"]

    def rect(self, x, y, w, h, fill):
        self.c.setFillColor(fill)
        self.c.rect(x, H-y-h, w, h, stroke=0, fill=1)

    def line(self, x, y, w, color=RULE):
        self.rect(x, y, w, .75, color)

    def label(self, x, y, s, sz=11, face="Bold", color=INK, align="left", limit=None):
        s = self.t(s)
        width = WIDTH(s, face, sz)
        if limit and width > limit:
            shrink = sz * limit / width
            assert shrink >= min(sz, 9.4), (self.lang, self.page, s, shrink)
            sz, width = shrink, limit
        if align == "right":
            x -= width
        elif align == "center":
            x -= width / 2
        assert x >= 0 and x + width <= W + .05 and y <= H, (self.page, s, x, y)
        self.c.setFillColor(color)
        self.c.setFont(face, sz)
        self.c.drawString(x, H-y, s)

    def paragraph(self, x, y, w, h, s, sz=11.9, lead=15.5, color=INK, face="Text", minimum=10.7):
        s = self.t(s)
        while True:
            rows = simpleSplit(s, face, sz, w)
            if (len(rows)-1)*lead + sz*1.1 <= h:
                break
            sz, lead = sz-.15, lead-.22
            assert sz >= minimum-.01, (self.lang, self.page, w, h, len(rows), s)
        for i, row in enumerate(rows):
            assert WIDTH(row, face, sz) <= w + .05
            self.label(x, y+sz*.84+lead*i, row, sz, face, color)

    def link(self, page, x, y, w, h):
        self.c.linkRect("", f"p{page}", rectangle(x,y,w,h), relative=0, thickness=0)

    def image(self, key, x, y, w, h, crop=None, cover=False):
        """Place a native image at its original aspect ratio, cropping via the PDF viewport."""
        if isinstance(key, int):
            path = self.portraits[key]
        elif isinstance(key, Path):
            path = key
        else:
            name = key if key in self.shots else key + "-" + self.lang
            self.used.add(name)
            path = self.shots[name]
        # Give ReportLab the image data so its PDF resource keys stay stable
        # when the checkout and temporary directory have different names.
        if path not in self.images:
            self.images[path] = ImageReader(str(path))
        wi, hi = self.images[path].getSize()
        a,b,c,d = crop or (0,0,wi,hi)
        assert 0 <= a and a+c <= wi and 0 <= b and b+d <= hi, (path, crop, wi, hi)
        z = (max if cover else min)(w/c, h/d)
        left, top = x+(w-c*z)/2, y+(h-d*z)/2
        self.c.saveState()
        box = self.c.beginPath()
        xx, yy = max(x,left), max(y,top)
        box.rect(xx,H-yy-min(h,d*z),min(w,c*z),min(h,d*z))
        self.c.clipPath(box, stroke=0)
        self.c.drawImage(self.images[path], left-z*a, H-top-z*(hi-b), z*wi, z*hi, mask="auto")
        self.c.restoreState()

    def sprite(self, i, x, y, size=52):
        k = [0,0,0,1,2,3,4,5,6,7,8,9,11,12,14,13,15,16,17,18,10][i]
        row,col = divmod(k, 5)
        self.image("surface", x,y,size,size, (99+198*col-33, 40+93*row-33, 66,66))

    def start(self, p, intro=None):
        if self.page:
            self.c.showPage()
        self.page = p
        self.c.bookmarkPage(f"p{p}")
        self.c.addOutlineEntry(self.titles[p], f"p{p}", level=0)
        self.rect(0,0,W,H,PAPER if p > 1 else NIGHT)
        if p == 1:
            return
        self.rect(0,0,W,37,INK)
        self.rect(0,37,W,2,HexColor("#CB9148"))
        self.image(CONTENT/"medal.png",33,4,29,29)
        self.label(72,23,"DUNGEON MASTER     /     " + VERSION,10,"Bold",GOLD)
        topic = notes.SECTIONS[max(k for k in notes.SECTIONS if k <= p)] if p > 2 else self.titles[1]
        self.label(576,23,self.t(topic).upper(),10,"Bold",MINT,"right")
        self.label(36,80,self.titles[p],27.3,"Title",limit=540)
        if intro:
            self.paragraph(36,96,540,47,intro,12.2,15.6,DIM)
        self.line(36,742,540)
        self.label(36,764,"Contents|Sommaire",10.6,"Bold",SEA)
        self.link(2,30,746,84,27)
        if p > 2:
            self.label(133,764,"<  Previous|<  Précédent",10.3,"Bold",DIM)
            self.link(p-1,119,746,96,27)
        if p < len(notes.TITLES):
            self.label(306,764,"Next  >|Suivant  >",10.3,"Bold",DIM,"center")
            self.link(p+1,260,746,92,27)
        self.label(492,764,"Portraits",10.5,"Bold",SEA,"right")
        self.link(36,420,746,83,27)
        self.label(576,765,f"{p:02}   /   {len(notes.TITLES)}",11,"Title",RUST,"right")

    def box(self, title, body, y=650, height=77):
        self.rect(36,y,540,height,INK)
        self.rect(36,y,4,height,HexColor("#C8914C"))
        self.label(52,y+20,title,13.3,"Bold",GOLD,limit=508)
        self.paragraph(52,y+28,508,height-35,body,11.6,14.6,PAPER)

    def lesson(self, page):
        picture, lead, items = notes.LESSONS[page]
        self.start(page, lead)
        heads = items[:-1]
        # Allow more space for a dense paragraph without shrinking the type on the page.
        lengths = [max(2,len(simpleSplit(self.t(body),"Text",11.9,540))) for _,body in heads]
        size = [32 + n*15.5 for n in lengths]
        ih = min(314, 642-149-14-sum(size))
        if picture in ["roster","powers"]:
            ih = 71
        assert ih >= (65 if picture in ["roster","powers"] else 139), (page,ih)
        if page == 26:
            ih = 220
            for i,(key,title) in enumerate([("sunlight","Light World   /   p. 27|Monde de la Lumière   /   p. 27"),
                                           ("reflection","Dark World   /   p. 30|Monde des Ténèbres   /   p. 30")]):
                x = 36+i*278
                self.image(key,x,148,262,197)
                self.rect(x,345,262,23,INK)
                self.label(x+131,361,title,11.2,"Bold",GOLD,"center")
                self.link(27+i*3,x,148,262,220)
        elif page == 14:
            # The spent devices are post-battle close-ups, with the red X still visible.
            ih = min(ih, 170)
            for i,(key,caption) in enumerate([("crates","Workshop near the well|Atelier près du puits"),
                                               ("empty-mountain","Spent spikes|Pointes vides"),
                                               ("empty-castle","Empty turret|Statue vide")]):
                x = [36,304,443][i]
                w = [262,133,133][i]
                self.image(key,x,148,w,ih-23,cover=True)
                self.rect(x,148+ih-23,w,23,INK)
                self.label(x+w/2,148+ih-8,caption,10.6,"Bold",GOLD,"center",w-8)
        else:
            self.image(picture,36,148,540,ih,cover=picture in ("dig","lava"))
        y = 148+ih+14
        slack = (646-y-sum(size))/len(heads)
        for (title,body),ht in zip(heads,size):
            self.line(36,y,540)
            self.label(36,y+18,title,13.4,"Bold",SEA)
            self.paragraph(36,y+25,540,ht-30,body)
            y += ht+slack
        self.box(*items[-1])

    def cover(self):
        self.start(1)
        self.image(ROOT/"Package/banner.png",0,0,612,175)
        self.rect(0,174,612,2,GOLD)
        self.label(36,213,"TRIFORGE     /     1.3.0",12,"Bold",MINT)
        self.label(576,213,"ENGLISH EDITION|ÉDITION FRANÇAISE",11,"Bold",GOLD,"right")
        self.label(36,273,self.titles[1],39,"Title",PAPER,limit=540)
        self.paragraph(36,293,532,54,
            "Make a home for your monsters. Draw the royal army into your tunnels. Keep the well standing when Link and Zelda arrive.|Logez vos monstres. Attirez l’armée royale dans vos galeries. Quand Link et Zelda arrivent, protégez le puits.",16,21,PAPER)
        self.image("fight",36,359,540,216,cover=True)
        self.rect(36,575,540,2,GOLD)
        for i,(portrait,name,pg) in enumerate([(0,"First orders|Premiers ordres",3),(20,"Summon|Invocation",24),(17,"Champions",23)]):
            x = 36+185*i
            self.image(portrait,x,601,59,59)
            self.label(x+68,625,name,12.2,"Bold",PAPER,limit=107)
            self.label(x+68,647,"P.  "+str(pg).zfill(2),11.3,"Bold",MINT)
            self.link(pg,x,590,166,83)
        self.line(36,689,540,DIM)
        self.label(36,720,"18 campaign sieges   /   2 free-play mines|18 sièges en campagne   /   2 mines en partie libre",13,"Bold",PAPER)
        self.label(576,754,"Open contents  >|Ouvrir le sommaire  >",13.3,"Bold",GOLD,"right")
        self.link(2,329,726,258,53)

    def contents(self):
        self.start(2)
        self.paragraph(36,96,540,40,"Choose a page below. The page footer takes you back here or straight to the portrait index.|Sélectionnez une page. Le bas de chaque page vous ramène ici ou à l’index des portraits.",12.2,16,DIM)
        for x,first,last in [(36,3,20),(313,21,36)]:
            y = 144
            for p in range(first,last+1):
                if p in notes.SECTIONS:
                    self.rect(x,y,263,23,INK)
                    self.label(x+8,y+16,self.t(notes.SECTIONS[p]).upper(),10,"Bold",GOLD)
                    y += 25
                self.label(x+6,y+16,f"{p:02}",11,"Bold",RUST)
                self.label(x+30,y+16,self.titles[p],11.35,"Bold",SEA,limit=229)
                self.line(x,y+22,263)
                self.link(p,x,y,263,22)
                y += 23
            assert y < 665
        self.box("Four enemies at the well?|Quatre ennemis au puits ?",
                 "Pause with Space. Check the shield on page 17, track the attack on page 18 and move your guard on page 19. For a defeat in an older save, see page 33.|Faites pause avec Espace. Vérifiez le bouclier en page 17, le trajet en page 18 et le ralliement en page 19. Pour une défaite dans une ancienne partie, voyez la page 33.",665,66)
        self.link(17,36,665,540,66)

    def facilities(self, p):
        rooms = p < 14
        sheet = "rooms" if rooms else "defenses"
        types = {7:["Treasury","Dorm","Coop"],8:["Yard","Forge","Archive"],
                 15:["Wall","Door","Fix"],16:["Spikes","Turret","Seal"]}[p]
        captions = {
            7:"Drag a rectangle on claimed floor. Tiles of the same type must share an edge to count as one room. Each complete group adds a working station.|Tracez un rectangle au sol. Les cases de même type doivent se toucher par un côté pour former une salle. Chaque groupe complet ajoute un équipement.",
            8:"These rooms work in groups of four connected tiles. The first station opens a new recruitment option at the well. You still need a free bed.|Ces salles fonctionnent par groupes de quatre cases reliées. Le premier équipement ouvre un métier au puits. Il faut aussi un lit libre.",
            15:"Use the Defenses tab or F. Walls change routes. Doors delay a breach. Click a structure with Inspect (I) to check its condition and available actions.|Utilisez Défense ou F. Un mur dévie la route, une porte ralentit la percée. Inspectez la structure avec I pour voir son état et les actions possibles.",
            16:"During an attack each armed device hits one visible enemy at a time, choosing the nearest in range. An empty device waits for a Smith.|Pendant l’assaut, chaque piège armé frappe un ennemi visible à la fois, le plus proche à portée. Un piège vide attend un Artisan."}
        self.start(p,captions[p])
        self.image(sheet,36,146,540,70)
        shots = {
            "Treasury":("rooms-floor",(129,21,104,159)),
            "Dorm":("rooms-floor",(180,81,199,249)),
            "Coop":("rooms-floor",(604,169,210,168)),
            "Yard":("rooms-floor",(605,57,120,122)),
            "Forge":("rooms-floor",(365,215,105,119)),
            "Archive":("rooms-floor",(464,215,111,119)),
            "Wall":("corridor",(273,118,83,96)),
            "Door":("corridor",(86,125,73,93)),
            "Fix":("rooms-floor",(390,84,198,145)),
            "Spikes":("corridor",(37,132,64,84)),
            "Turret":("corridor",(138,145,65,111)),
            "Seal":("corridor",(135,91,66,65))}
        for i,key in enumerate(types):
            y = 233 + i*136
            label,measure,body = notes.FACILITIES[key]
            path,clip = shots[key]
            self.line(36,y,540)
            self.rect(36,y+13,118,109,INK)
            self.image(path,38,y+15,114,105,clip,cover=True)
            n = list(notes.FACILITIES).index(key)
            self.label(169,y+24, (str(n+2)+"    " if rooms else "") + self.t(label),16,"Title",SEA,limit=264)
            coins = R["Prix"][key]
            self.label(576,y+24,str(coins)+self.t(" rupees| rubis")+(self.t(" / tile| / case") if rooms else ""),11.7,"Bold",RUST,"right")
            stat = self.t(measure)
            if rooms:
                count = R["Surfaces"][key]
                unit = self.t("tile|case") if count==1 else self.t("tiles|cases")
                stat = f"{count} {unit}   /   {stat}      •      {coins * count} " + self.t("rupees per group|rubis par groupe")
            elif p==16:
                d = R["Dispositifs"][key]
                wait = f"{d['Délai']/10:g}".replace(".","," if self.fr else ".")
                stat = "    •    ".join([str(d["Vie"])+self.t(" HP| PV"), str(d["Dégâts"])+self.t(" damage| dégâts"),
                          f"{d['Charges']} charges",wait+" s",stat])
            self.label(169,y+46,stat,11.6,"Bold",RUST,limit=407)
            self.paragraph(169,y+57,407,70,body,11.9,15.6)
        tip = {
            7:("Count useful tiles|Comptez les cases utiles",
               "Two separate three-tile coops have no nests. Join them with another coop tile to make a single room of seven. One more tile earns the second nest.|Deux poulaillers de trois cases ne donnent aucun nid. Reliez-les par une case de poulailler. À sept cases, vous avez un nid. Ajoutez une case pour le deuxième."),
            8:("Choose a path|Choisissez votre priorité",
               "For an early door, build the workshop first. For Detection, build the library first. To lay a seal you will eventually need both specialists.|Pour une porte rapide, commencez par l’atelier. Pour la détection, commencez par la bibliothèque. La pose d’un sceau exige les deux spécialistes."),
            15:("Keep the way home open|Gardez le chemin du retour",
                "A route can disappear when you lock a door. Check the war table and the linked rooms. If work stops, inspect the door and choose Unlock.|Verrouiller une porte peut couper un trajet. Vérifiez le conseil et les salles reliées. Si le travail cesse, inspectez la porte et cliquez sur Déverrouiller."),
            16:("Two different timers|Deux délais différents",
                "The time above is the delay between shots. The seal affects a target within one tile. Its slowing effect lasts longer than its 3.5-second cooldown.|Le délai indiqué sépare deux tirs. Le sceau touche une cible à une case ou moins. Son effet dure plus longtemps que les 3,5 secondes entre deux tirs.")}
        self.box(*tip[p])

    def card(self, i, y, h):
        title, body = notes.UNITS_TEXT[i]
        stats = UNITS.get(ROLES[i],{})
        size = min(128,h-17)
        self.line(36,y,540)
        self.image(i,36,y+9,size,size)
        self.link(36,36,y+9,size,size)
        x = 51+size
        self.label(x,y+24,self.unit(i),16.3,"Title",RUST if i in range(12,19) else SEA,limit=230)
        self.sprite(i,524,y+7,51)
        self.label(x,y+43,title,11.8,"Bold",INK,limit=463-size)
        hp, attack = stats.get("Vie"), stats.get("Dégâts")
        if attack:
            sec = f'{stats["Délai"]/10:g}'.replace(".","," if self.fr else ".")
            span = stats.get("Portée",1)
            stat = self.t(f"{hp} HP     /     {attack} attack     /     {span} range     /     {sec} s per hit|{hp} PV     /     {attack} attaque     /     {span} portée     /     {sec} s par coup")
        elif hp:
            stat = self.t(f"{hp} HP     /     25 rupees per load|{hp} PV     /     25 rubis par trajet")
        else:
            stat = self.t("1 hen every 20 s     /     2 per nest|1 poule toutes les 20 s     /     2 par nid")
        self.label(x,y+61,stat,10.9,"Bold",RUST,limit=460-size)
        self.paragraph(x,y+70,576-x,h-76,body,11.8,15.1)


    def bestiary(self,p):
        intro = {
            10:"Imps and couriers run the mine. Hens feed the residents. None of these three fills a bed or counts as a first-wave defender.|Lutins et porteurs font tourner la mine. Les poules nourrissent les habitants. Aucun des trois ne prend de lit ni ne compte pour la défense initiale.",
            11:"The large portrait appears in the Bestiary. Match the smaller sprite on the right to the tunnel. Values are base stats before training or morale effects.|Le grand portrait vient du Bestiaire. La vignette à droite montre la créature en jeu. Les valeurs de base précèdent les effets du moral et de l’entraînement.",
            12:"These recruits require a workshop or a library. Favor one at the well before you fill the last bed. Each entry shows the free beds required.|Ces recrues exigent un atelier ou une bibliothèque. Choisissez le métier au puits avant de remplir le dernier lit. Chaque fiche précise les places nécessaires.",
            21:"Invaders head for the ring around the well. They attack a visible target in reach before hitting the well. Once they reach the rim, every unopposed hit costs well health.|Les envahisseurs visent le pourtour du puits. Ils frappent une cible visible à portée avant d’attaquer le puits. Sur le bord, chaque coup sans opposition coûte des PV au puits.",
            22:"Look for these two portraits before the attack. Protecting one door is rarely enough when the enemy can open it and attack your second rank.|Repérez ces portraits avant l’assaut. Une porte seule suffit rarement si l’ennemi peut la briser et frapper votre deuxième rang.",
            23:"Both champions join the final wave at Hyrule Castle, the Pyramid of Power and both free-play mines. Their warnings tell you when to move.|Les deux champions arrivent au dernier assaut du château, de la pyramide et des deux mines libres. Leurs avertissements signalent quand bouger."}
        self.start(p,intro[p])
        ids = {10:[0,3,19],11:[4,5,6,7],12:[8,9,10,11],21:[12,13,14],22:[15,16],23:[17,18]}[p]
        y = 148
        if len(ids)==2:
            self.image("corridor" if p==22 else "heroes",36,y,221,130,cover=True)
            self.label(273,y+21,"At a choke point|Au passage étroit" if p==22 else "Watch the formation|Observez la formation",14.2,"Title",RUST)
            example = ("Here the enemy enters from the left. The spikes trigger before the door. When the door falls, the north-facing turret below the corner can fire up the passage. The seal above it slows the advance.|Ici, l’ennemi arrive à gauche. Les pointes frappent avant la porte. Une fois celle-ci brisée, la statue en bas tire vers le nord. Le sceau au-dessus ralentit la progression." if p==22 else
                       "Zelda can attack through the front rank. Watch her marked line while the Phantom Knight engages the escort. Link can choose a less dangerous route than the preview suggests. Keep the well covered.|Zelda peut frapper à travers le premier rang. Surveillez la ligne pendant que le Chevalier fantôme engage l’escorte. Link peut éviter la voie prévue. Couvrez aussi le puits.")
            self.paragraph(273,y+35,301,96,example)
            y += 146
        step = 145 if len(ids)==4 else 165 if len(ids)==3 else 173
        for i in ids:
            self.card(i,y,step)
            y += step
        if p not in (11,12):
            tips = {
                10:("W   /   Hire an imp for 40 rupees|W   /   Un lutin coûte 40 rubis",
                    "Keep an exit free. Once per siege, if all workers are gone and you have fewer than 40 free rupees, the well can send a rescue imp after 30 seconds.|Gardez une sortie libre. Une fois par siège, sans ouvrier et avec moins de 40 rubis libres, le puits peut envoyer un lutin de secours après 30 secondes."),
                21:("Keep a second line|Gardez un second rang",
                    "Pause and inspect an invader. Move the banner closer to the well if the column slips by. Any fighter still chasing a distant archer risks arriving late.|Inspectez l’envahisseur en pause. Si la colonne passe, rapprochez la bannière du puits. Un garde occupé à poursuivre un archer éloigné risque d’arriver trop tard."),
                22:("Guard the route behind the breach|Défendez aussi l’arrière",
                    "A door buys time to gather. Once it breaks, put your banner around the next bend. Rebuild after the attack when the Smith can return to the forge.|Une porte donne du temps pour se regrouper. Si elle cède, ralliez au prochain virage. Rebâtissez après l’assaut quand l’Artisan peut rejoindre la forge."),
                23:("Counterattack for 1.6 seconds|Contre-attaquez pendant 1,6 seconde",
                    "After a special strike the attacking champion takes 50% extra damage for 1.6 seconds. Cast Cinder burst then. Keep fighting until both champions and every escort have fallen.|Après sa frappe spéciale, le champion subit 50 % de dégâts en plus pendant 1,6 seconde. Lancez Braise à cet instant. Éliminez les deux champions et toute l’escorte.")}
            self.box(*tips[p])

    def phantom(self):
        self.start(24,"Once per siege during a live attack, summon the knight for 30 seconds. You keep the charge across saves. His timer runs only while the mine is active.|Une fois par siège, en plein assaut, invoquez le chevalier pour 30 secondes. La charge se sauvegarde. Le délai avance uniquement dans la mine active.")
        self.card(20,145,163)
        for i,key in enumerate(("arrival","duel")):
            x=36+275*i
            self.image(key,x,316,265,133,cover=True)
            self.label(x,467,("1    Near the well|1    Près du puits","2    At the front|2    Sur le front")[i],11.3,"Bold",RUST)
        self.paragraph(36,486,259,141,
            "Defeat four invaders in this siege to light four flames. During an attack, open Powers, the knight below the war table map, or press End. Pause, then click unoccupied, claimed ground linked to the well. Avoid gates, workers, hens and orders. Resume to summon.|Battez quatre ennemis dans ce siège pour allumer les flammes. Pendant un assaut, utilisez Pouvoirs, le chevalier du conseil ou la touche Fin. En pause, cliquez sur une case libre, revendiquée et reliée au puits. Évitez entrées, ouvriers, poules et chantiers. Reprenez pour invoquer.")
        self.paragraph(311,486,265,141,
            "Press End again and choose Locate. Watch his health and remaining seconds. Walls and doors still matter. A distant summon may waste his time on the march. Natural expiry costs no loss mark. A knight killed in combat counts as a colony loss.|Appuyez encore sur Fin puis Localiser. Surveillez les PV et le temps restant. Murs et portes comptent dans le trajet. Une invocation éloignée perd du temps en marche. L’expiration préserve la marque sans pertes. Une mort au combat compte comme une perte.")
        self.box("Mac practice    /    Try Phantom Knight.command|Exercice Mac    /    Try Phantom Knight.command",
            "Open the practice file beside the app. Click two tiles left and one up from the well. Press Space, wait 8 seconds and use Locate. This temporary battle leaves your campaign alone.|Ouvrez ce fichier près de l’app. Cliquez deux cases à gauche et une en haut du puits. Espace, puis Localiser après 8 secondes. Cet exercice temporaire préserve votre campagne.",642,85)

    def special(self, p):
        if p in (7,8,15,16):
            self.facilities(p)
        elif p in (10,11,12,21,22,23):
            self.bestiary(p)
        elif p==24:
            self.phantom()
        elif p==25:
            self.freeplay()
        elif 27 <= p <= 32:
            self.atlas(p)
        elif p==34:
            self.controls()
        elif p==35:
            self.diagnosis()
        elif p==36:
            self.index()

    def waves(self, waves, x, y, w):
        # The 7 tiny header pictures follow the same order as the enemy cards.
        roles = (12,13,14,15,16,17,18)
        col = (w-102)/7
        self.rect(x,y,w,32,INK)
        self.label(x+8,y+20,"Time|Heure",10,"Bold",GOLD)
        self.label(x+58,y+20,"Fronts",10,"Bold",MINT)
        for j,i in enumerate(roles):
            a = x+102+j*col
            self.sprite(i,a+(col-29)/2,y+1.5,29)
            self.link(21 if i<15 else 22 if i<17 else 23,a,y,col,31)
        for k,wave in enumerate(waves):
            y0 = y+32+k*22
            self.rect(x,y0,w,22,SAND if k%2 == 0 else PAPER)
            self.label(x+8,y0+15,clock(wave["À"]),11.4)
            self.label(x+73,y0+15,str(wave["Groupes"]),11.7,"Bold",SEA,"center")
            count = Counter(wave["Rangs"])
            assert sum(count[ROLES[i]] for i in roles) == len(wave["Rangs"])
            for j,i in enumerate(roles):
                n = count[ROLES[i]]
                self.label(x+102+(j+.5)*col,y0+15,str(n) if n else "·",11.6,"Bold",RUST if n else DIM,"center")
        self.line(x,y+32+len(waves)*22,w)

    def atlas(self,p):
        # Use the same names, rules, ordering and landscape cells as the world board.
        self.start(p,
            "Earliest starts in game time. Each row counts fronts and troops. Click a sprite for its card. The last two columns are Link and Zelda. Select a landscape to visit its reflection.|Heures minimales en jeu. Chaque ligne compte les fronts et les soldats. Cliquez sur une figurine pour sa fiche. Link et Zelda sont à droite. Cliquez sur le paysage pour voir son reflet.")
        dark = p>=30
        sheet = self.portraits[0].parent / ("shadow.jpg" if dark else "light.jpg")
        w,h = ImageReader(str(sheet)).getSize()
        for k in range(3):
            i = (p-27)*3+k
            realm, roster = list(CAMPAIGN.items())[i]
            pair = list(CAMPAIGN)[(i+9)%18]
            def info(which):
                matches = re.findall(r'Realm\.'+which+r' => Tr\("([^"]+)", "([^"]+)"\)', LOCATIONS)
                return [v[0 if self.fr else 1] for v in matches]
            name, trait = info(realm)
            twin = info(pair)[0]
            target = p + (-3 if dark else 3)
            y = 148+k*195
            self.line(36,y,540)
            self.label(36,y+24,f"{i%9+1:02}",14,"Title",RUST)
            self.label(67,y+24,name,15.6,"Title",SEA,limit=289)
            self.label(576,y+23,twin+"   /   "+str(target),10.5,"Bold",RUST,"right",210)
            self.link(target,361,y+4,215,28)
            row,col = divmod(i%9,3)
            clip=(col*(w//3)+5,row*(h//3)+5,w//3-10,h//3-10)
            self.image(sheet,36,y+36,198,99,clip,cover=True)
            self.link(target,36,y+36,198,99)
            self.paragraph(36,y+141,200,47,trait,11.2,14.5)
            self.waves(roster,249,y+36,327)
            final = roster[-1]
            count = sum(len(v["Rangs"]) for v in roster)
            summary = self.t(f"{count} invaders in all     /     {len(final['Rangs'])} in the last wave|{count} ennemis au total     /     {len(final['Rangs'])} au dernier assaut")
            self.label(249,y+176,summary,10.6,"Bold",DIM)

    def freeplay(self):
        self.start(25,
            "Open the map with 9 and choose a mine below the campaign. These sites have separate saves. Neither requires a campaign win. Both start under the same protection.|Avec 9, choisissez une mine sous la campagne. Les deux sont accessibles dès le départ. Chacune garde sa sauvegarde et la protection des trois défenseurs.")
        for i,(name,shot,waves,advice) in enumerate([
                ("Valbois","stronghold","Vagues",
                 "The second wave brings a Sapper. Give the Smith time to finish a door. Split the guard for wave three. Regroup at one entrance for Link and Zelda in wave four.|Le deuxième assaut amène un Sapeur. Laissez le temps de poser une porte. Divisez la garde au troisième, puis regroupez-la au même accès contre Link et Zelda."),
                ("Ember Rift|Faille ardente","late","VaguesFaille",
                 "A bridge can change your route in seconds. A turret covers the east crossing here. Save your Phantom Knight for the last three fronts and guard the approaches closest to the well.|Un pont suffit à changer le trajet. Ici, une statue couvre la traversée est. Gardez le Chevalier fantôme pour les trois derniers fronts et surveillez les abords du puits.")]):
            y=148+243*i
            self.line(36,y,540)
            self.label(36,y+25,name,17,"Title",SEA)
            self.label(576,y+23,("4 min" if not i else "3 min")+self.t(" between waves| entre les assauts"),11.3,"Bold",RUST,"right")
            self.image(shot,36,y+41,195,120,cover=True)
            self.waves(R[waves],244,y+41,332)
            self.paragraph(36,y+173,540,61,advice,12.1,15.5)
        self.box("How to read the tables|Lecture des tableaux",
            "Starts are minimum times. Fronts shows the number of active entrances. The pictures count Footmen, Knights, Archers, Sappers, Flail Guards, Link and Zelda, in that order. A dot means zero. Click a sprite to open its page.|L’heure est un minimum. Les fronts comptent les accès. Lisez ensuite Fantassin, Chevalier, Archer, Sapeur, Fléau, Link et Zelda. Un point indique zéro. Cliquez sur une figurine pour sa fiche.",640,87)

    def controls(self):
        self.start(34,"These are the default bindings. Press H to read your current keys and controller buttons. The keyboard shortcuts work directly in the mine.|Voici les commandes par défaut. H affiche vos touches et boutons actuels. Les raccourcis fonctionnent directement dans la mine.")
        self.image("orders",36,147,540,71)
        for k,group in enumerate(notes.KEYS):
            x = 36 + k*276
            self.rect(x,234,264,26,INK)
            self.label(x+10,252,("Build and direct|Bâtir et diriger","Travel and manage|Voyager et gérer")[k],12,"Bold",GOLD)
            for i,row in enumerate(group):
                y = 260+i*25
                key, action = row
                if i%2==0:
                    self.rect(x,y,264,25,SAND)
                self.label(x+9,y+17,key,11.2,"Bold",RUST,limit=77)
                self.label(x+88,y+17,action,11.35,"Text",INK,limit=173)
        self.label(36,590,"Mouse and Xbox layout|Souris et manette Xbox",15,"Title",SEA)
        self.paragraph(36,604,540,119,
            "Left-drag to mark tiles. Right-click to cancel or drag to pan. Scroll to zoom. With the default Xbox layout, use the D-pad to move, hold B to select and release to confirm. A cancels. LB and RB cycle tools. Y opens the well. X opens actions or rotates a turret. Start pauses, Back changes speed and the triggers zoom. On the world map, B enters a region, X turns the mirror and Down selects free play. With the keyboard, X confirms and Z cancels.|Glissez avec le bouton gauche pour marquer. Clic droit pour annuler ou glisser la vue. Zoomez à la molette. Sur Xbox, déplacez le curseur à la croix, tenez B pour tracer et relâchez pour confirmer. A annule. LB et RB changent d’outil. Y ouvre le puits. X affiche les actions ou tourne une statue. Start fait pause, Back change la vitesse et les gâchettes le zoom. Sur la carte, B entre dans la région, X tourne le miroir et Bas choisit une mine libre. Au clavier, X confirme et Z annule.",11.8,15.7)

    def diagnosis(self):
        self.start(35,"Pause first. Use I on the tile, worker or enemy that stopped moving. Follow the page number to see the full procedure.|Faites pause. Utilisez I sur la case, l’ouvrier ou l’ennemi immobile. Cliquez sur le numéro pour retrouver la procédure.")
        for i,(page,title,body) in enumerate(notes.TROUBLE):
            y = 144+i*73
            self.line(36,y,540)
            self.label(36,y+20,title,13.5,"Bold",SEA,limit=465)
            self.label(576,y+20,f"p. {page:02}  >",11.2,"Bold",RUST,"right")
            self.paragraph(36,y+27,540,44,body,11.6,14.5)
            self.link(page,36,y,540,65)

    def index(self):
        self.start(36,
            "Click a portrait to open its field entry. In the game, choose Creatures and the book beside the roster, or open Bestiary from the well or the war table.|Cliquez sur un portrait pour ouvrir sa fiche. En jeu, choisissez Créatures puis le livre près de la liste, ou ouvrez le Bestiaire depuis le puits ou le conseil.")
        pages = [10,10,10,10,11,11,11,11,12,12,12,12,21,21,21,22,22,23,23,10,24]
        for i,page in enumerate(pages):
            row,col = divmod(i,5)
            x,y = 36+col*109,148+row*116
            self.image(i,x+7,y,88,88)
            name = self.unit(i)
            if i<3:
                name += " · " + self.t(["Pick|Pioche","Lamp|Lampe","Rupee|Rubis"][i])
            self.label(x+51,y+103,name,10.8,"Bold",SEA if page<21 else RUST,"center",104)
            self.link(page,x,y,104,111)
        self.image("book",157,612,150,102)
        self.label(324,634,"In the game|Dans le jeu",14,"Title",SEA)
        self.paragraph(324,648,250,73,"Browse with the pointer or D-pad. Select an enemy on the war table to see its waves here. Reading pauses the siege.|Parcourez les fiches à la souris ou à la croix. Au conseil, choisissez un ennemi pour voir ses assauts. La lecture suspend le siège.",11.4,14.2)

    def build(self):
        self.cover()
        self.contents()
        for n in range(3,len(self.titles)):
            if n in notes.LESSONS:
                self.lesson(n)
            else:
                self.special(n)
        self.c.showPage()
        self.c.save()
        reader = PdfReader(self.file)
        assert len(reader.pages)==len(reader.outline)==36
        numbers = {p.indirect_reference.idnum:i+1 for i,p in enumerate(reader.pages)}
        for i, page in enumerate(reader.pages,1):
            assert self.titles[i] in page.extract_text(), (i,self.titles[i])
            destinations = [numbers[item.get_object()["/Dest"][0].idnum] for item in page.get("/Annots",())]
            if i==2:
                assert set(range(3,37)).issubset(destinations)
            elif i!=1:
                assert 2 in destinations
        body = "\n".join(p.extract_text() for p in reader.pages)
        assert self.t("rubis|rupees") not in body and VERSION in body
        for i in range(21):
            assert self.unit(i) in body
        for title,_,_ in notes.FACILITIES.values():
            assert self.t(title) in body
        print(self.file.name, len(reader.pages), "pages,", self.file.stat().st_size, "bytes")
        return self.used


if __name__ == "__main__":
    OUT.mkdir(parents=True,exist_ok=True)
    TEMP.mkdir(parents=True,exist_ok=True)
    with TemporaryDirectory(dir=TEMP) as work:
        portraits = list(export(Path(work),320))
        for source in ("light","shadow"):
            run(["magick",CONTENT/(source+".png"),"-strip","-sampling-factor","4:4:4",
                 "-quality","92",Path(work)/(source+".jpg")],check=True)
        used = set()
        for language in ("en","fr"):
            guide = Guide(language,portraits)
            used |= guide.build()
        assert used == set(guide.shots), sorted(set(guide.shots)-used)
