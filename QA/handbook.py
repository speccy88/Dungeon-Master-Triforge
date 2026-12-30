"""Render the English and French player handbooks with ReportLab, pypdf and rsvg-convert."""

from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from pypdf import PdfReader
from reportlab.lib.colors import HexColor
from reportlab.lib.utils import simpleSplit
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas
from guide import draw

root = Path(__file__).resolve().parents[1]
fontpath = Path("/System/Library/Fonts/Supplemental")
for name, filename in [("Body", "Trebuchet MS"), ("Bold", "Trebuchet MS Bold"), ("Serif", "Georgia Bold")]:
    pdfmetrics.registerFont(TTFont(name, str(fontpath / (filename + ".ttf"))))
out = root / "output/pdf"
out.mkdir(exist_ok=True, parents=True)
temp = root / "tmp/pdfs"
temp.mkdir(exist_ok=True, parents=True)
paper, ink, muted, copper, teal, rule = map(
    HexColor, ("#FCF9F1", "#1D1C30", "#525067", "#944817", "#09605C", "#D7CABA")
)
W, H = 612, 792


def book(english):
    def t(fr, en):
        return en if english else fr

    draw(english)
    doc = out / ("Dungeon-Master-Guide-" + t("FR", "EN") + ".pdf")
    g = Canvas(str(doc), pagesize=(W, H), pageCompression=1, invariant=1, lang=t("fr-CA", "en-US"))
    g.setTitle("Dungeon Master | " + t("Guide du joueur", "Player guide"))
    g.setAuthor("Valbois")
    g.setSubject(t("Valbois et la Faille ardente", "Valbois and Ember Rift"))

    def line(x, y, width, color=rule, weight=.65):
        g.setStrokeColor(color)
        g.setLineWidth(weight)
        g.line(x, H - y, x + width, H - y)

    def text(x, y, s, size=11, font="Body", color=ink, right=False, maxw=None):
        width = pdfmetrics.stringWidth(s, font, size)
        assert (not maxw or width <= maxw + .1) and (x + width <= W - 30 if not right else x - width >= 30), (s,width)
        g.setFillColor(color)
        g.setFont(font, size)
        (g.drawRightString if right else g.drawString)(x, H - y, s)

    def paragraph(x, y, width, s, limit, sz=11.6, lead=16):
        rows = simpleSplit(s, "Body", sz, width)
        assert len(rows) <= limit, rows
        for j, row in enumerate(rows):
            text(x, y + j * lead, row, sz, maxw=width)

    def art(source, x, y, w, h):
        g.drawImage(str(source), x, H - y - h, w, h)

    def base(page):
        g.setFillColor(paper)
        g.rect(0, 0, W, H, fill=1, stroke=0)
        line(36, 738, 540)
        text(36, 757, "DUNGEON MASTER     /     " + t("GUIDE DU JOUEUR", "PLAYER GUIDE"), 9, "Bold", copper)
        text(576, 757, f"Triforge    /    1.1.0          {page} / 3", 9.5, "Bold", muted, True)

    def header(label, title):
        art(root / "Package/icon.png", 507, 31, 69, 69)
        text(36, 47, label, 9.8, "Bold", copper)
        text(36, 81, title, 26, "Serif", maxw=455)

    base(1)
    art(root / "Package/banner.png", 36, 29, 540, 540 * 384 / 1344)
    first = t("Votre première minute", "Your first minute")
    text(36, 217, first, 23, "Serif")
    paragraph(36, 241, 538, t(
        "Appuyez sur H, puis sur Plans de départ. Cliquez sur un plan pour passer un ordre, ou utilisez les touches de la carte ci-dessous pour dessiner vos salles. Le bouton FR passe le jeu en français.",
        "Press H and choose Starter plans. Click a plan to queue it, or use the keys on the map to draw your own rooms. You start with four imps, 180 rupees and a well with 300 HP."), 3, 11.4, 15)
    with TemporaryDirectory(dir=temp) as work:
        sheet = Path(work) / "plan.png"
        subprocess.run(["rsvg-convert", "-w", "2700", root / "docs" / t("Ouverture.svg", "Opening.svg"), "-o", sheet], check=True)
        art(sheet, 36, 283, 540, 540 * 636 / 1200)
    for x, title, body in [
        (36, t("Suivez les rubis", "Follow the rupees"), t(
            "Un lutin transporte jusqu’à 25 rubis. Les trois salles en réservent 116. Il reste donc 64 rubis disponibles avant même que les premiers sacs arrivent au trésor.",
            "An imp carries up to 25 rupees per trip. All three rooms reserve 116 rupees, leaving 64 to spend before the first haul reaches your vault.")),
        (318, t("Préparez la relève", "Make room for recruits"), t(
            "Un lit prend deux cases voisines et un nid en prend quatre. Toutes les 25 secondes, le puits vérifie qui peut s’installer. Appuyez sur W pour favoriser un métier.",
            "Two connected tiles make a bed. Four make a nest. Every 25 seconds, the well checks who can move in. Press W to favor a type of recruit.")),
    ]:
        text(x, 604, title, 15.8, "Serif", teal, maxw=255)
        paragraph(x, 628, 255, body, 5, 11.2, 15.5)
    text(36, 718, t("K pour sauvegarder. La touche 9 change de mine sans perdre votre colonie.",
                     "Press K to save. Press 9 to switch mines without losing your colony."), 11.4, "Bold", copper)
    g.showPage()

    base(2)
    header(t("COMMANDES    /    TRIFORGE", "CONTROLS    /    TRIFORGE"), t("Tenir la mine", "Hold the well"))
    text(36, 108, t("Seule la mine active avance. Appuyez sur Espace pour arrêter le temps.",
                    "Only the active colony advances. Press Space to pause while giving orders."), 11.6)
    actions = [
        (t("Clic gauche", "Left mouse"), t("Tracer un rectangle, choisir une case ou suivre une alerte.", "Drag a rectangle, select a tile or follow an alert.")),
        (t("Clic droit", "Right mouse"), t("Annuler ou fermer. Maintenir et glisser pour déplacer la vue.", "Click to cancel or close. Hold and drag to pan.")),
        (t("Molette   /   Début", "Wheel   /   Home"), t("Zoomer ou recentrer la vue sur le puits.", "Zoom or center the camera on the well.")),
        ("1   /   2   /   3   /   4", t("Creuser ou revendiquer, trésorerie, dortoir, poulailler.", "Dig or claim, treasury, dormitory, chicken coop.")),
        ("5   /   6   /   7   /   8", t("Entraînement, atelier, bibliothèque, pont de basalte.", "Training yard, workshop, library, basalt bridge.")),
        ("9   /   0", t("Changer de mine, ouvrir le conseil de guerre.", "Switch mines, open the war table.")),
        ("U   /   B   /   L", t("Changer la priorité, annuler un chantier, vendre une case.", "Change priority, cancel a job, sell a built tile.")),
        ("I   /   W", t("Examiner une case ou un habitant, gérer les arrivées.", "Inspect a tile or resident, manage recruits at the well.")),
        ("F   /   R   /   O", t("Défenses, ralliement de la garde, orientation d’une statue.", "Build defenses, rally the guard, rotate a turret.")),
        (t("Espace   /   T   /   N", "Space   /   T   /   N"), t("Pause, vitesse ×1 ou ×2, appel du prochain assaut.", "Pause, toggle speed, call the next wave early.")),
        (t("H   /   K   /   Échap", "H   /   K   /   Esc"), t("Guide et langue, sauvegarde, menu de Triforge.", "Guide and language, save, Triforge menu.")),
    ]
    for i, (key, what) in enumerate(actions):
        y = 145 + i * 22
        line(36, y - 15, 540)
        text(38, y, key, 11.1, "Bold", teal, maxw=138)
        text(184, y, what, 11.3, maxw=390)
    line(36, 373, 540)
    text(36, 400, t("Manette Xbox", "Xbox controller"), 15.5, "Serif")
    paragraph(36, 421, 537, t(
        "Visez avec la croix. Maintenez B pour tracer et relâchez pour confirmer. A annule. LB et RB changent d’outil. X ouvre les raccourcis ou tourne une statue. Y ouvre le puits. Les commandes actuelles figurent dans le guide.",
        "Aim with the D-pad. Hold B to draw and release to commit. A cancels. LB and RB cycle tools. X opens shortcuts or rotates a turret. Y opens the well. The guide shows your current bindings."), 3, 11.25, 15.5)
    text(36, 488, t("Quatre assauts à Valbois", "Four waves at Valbois"), 19, "Serif")
    paragraph(36, 511, 537, t(
        "Un atelier de quatre cases attire un artisan. Commandez des pointes, une porte et une statue dans le menu F. Placez les pointes devant la porte et orientez la statue vers l’entrée. Laissez le temps de livrer les caisses.",
        "Build a four-tile workshop and attract a smith. Press F to order spikes, a door and a turret. Place the spikes in front of the door, then aim the turret at the entrance. Leave time for delivery."), 3, 11.3, 15.5)
    for j, foes in enumerate(t(["Fantassins", "Arcs et sapeur", "Deux fronts", "Champion"], ["Footmen", "Bows and sapper", "Two fronts", "Champion"])):
        x = 36 + 138 * j
        line(x, 567, 125, teal, 1.4)
        text(x, 593, f"{(j+1)*4:02}:00", 17, "Serif", teal)
        text(x, 611, foes, 11, "Bold", ink)
    paragraph(36, 643, 538, t(
        "À l’approche du champion, cliquez sur son alerte pour le suivre. Reculez la garde avant sa frappe circulaire. Profitez de sa vulnérabilité après le coup pour le toucher avec la Braise.",
        "Click the champion alert to follow him. Rally your guard away from his spinning attack. When he is exposed after the swing, strike with Cinder burst."), 3, 11.5, 15.5)
    text(36, 714, t("Pour gagner, éliminez le champion et son escorte avant que le puits ne cède.",
                     "Defeat the champion and every last invader before the well falls."), 11.5, "Bold", copper)
    g.showPage()

    base(3)
    header(t("STRATÉGIE    /    DEUXIÈME MINE", "STRATEGY    /    SECOND MINE"), t("La Faille ardente", "Ember Rift"))
    paragraph(36, 116, 535, t(
        "Ouvrez la carte avec 9. Les assauts arrivent à 03:00, 06:00, 09:00 et 12:00. Le dernier frappe les trois entrées à la fois. Chaque mine conserve sa colonie et son meilleur résultat.",
        "Press 9 to switch mines. Waves arrive at 03:00, 06:00, 09:00 and 12:00. The final wave hits all three entrances at once. Each mine keeps its colony and best result."), 3, 11.4, 15)
    grid = (root / "Content/rift.map").read_text().splitlines()
    colors = {"#":"#292638","~":"#49383F","^":"#D64026","_":"#918495",".":"#988065","$":"#FFC94E","O":"#5FE5C9"}
    left, top, pitch = 43, 161, 7.35
    def tile(i,j,w,h,col):
        g.setFillColor(HexColor(col))
        g.rect(left+i*pitch,H-top-(j+h)*pitch,w*pitch+.12,h*pitch+.12,fill=1,stroke=0)
    tile(-.9,-.9,33.8,33.8,"#161524")
    accents = ["#EF995F", "#77CCFF", "#D7AAFF"]
    for j, row in enumerate(grid):
        for i, ch in enumerate(row):
            tile(i,j,1,1,colors.get(ch,"#574330"))
            if ch in "123+":
                tile(i+.21,j+.21,.57,.57,"#FFC446" if ch!="+" else "#DE965F")
    # Labels are drawn last to keep neighboring cells from covering them.
    for k, ch in enumerate("ABC"):
        j = next(y for y, row in enumerate(grid) if ch in row)
        i = grid[j].index(ch)
        cx, cy = i + .5, j + .5
        tile(cx-1.12, cy-1.16, 2.24, 2.32, "#161524")
        tile(cx-1, cy-1.04, 2, 2.08, accents[k])
        width = pdfmetrics.stringWidth(ch, "Bold", 10.5)
        text(left+cx*pitch-width/2, top+cy*pitch+3.6, ch, 10.5, "Bold")
    # Highlight one possible crossing on the eastern bank.
    tile(22.9,14.85,2.2,1.30,"#FFF6DC")
    for i in (23,24):
        tile(i+.07,15.04,.86,.92,"#128CAF")
    for k,(label,col) in enumerate(t([("Lave","#D64026"),("Puits","#128B76"),("Pont proposé","#128CAF")],
                                       [("Lava","#D64026"),("Well","#128B76"),("Suggested bridge","#128CAF")])):
        x=(36,97,159)[k]
        g.setFillColor(HexColor(col))
        g.rect(x,H-422,8,8,stroke=0,fill=1)
        text(x+13,422,label,10.2,"Bold",muted)
    text(307, 174, t("Le passage à l’est", "The eastern crossing"), 16.2, "Serif", teal)
    paragraph(307,196,267,t(
        "Avec 8, tracez un pont sur les deux cases bleues. Pour 16 rubis, les lutins atteignent six filons de l’autre côté de la lave.",
        "Select 8 and drag across the two blue tiles. For 16 rupees, your imps can reach six veins on the far bank."),4,11.25,15)
    paragraph(307,260,267,t(
        "Le pont est permanent. Les ennemis l’empruntent aussi. Commandez des pointes sur le pont et une porte à son extrémité.",
        "Invaders can use this permanent bridge too. Put spikes on the far tile and a door on your side."),4,11.25,15)
    text(307, 332, t("Où vont-ils frapper ?", "Where will they strike?"), 15.4, "Serif", teal)
    paragraph(307,354,267,t(
        "Le conseil de guerre (0) montre les routes probables. Les accès ouverts passent en premier, puis les plus bruyants. En cas d’égalité, A précède B, puis C.",
        "The war table (0) shows likely routes. Open gates come first, then the loudest. Ties favor A, then B, then C."),5,11.2,15)
    line(36, 443, 540)
    text(36, 473, t("Dépenser le bruit", "Spend the noise"), 18.5, "Serif")
    paragraph(36, 495, 539, t(
        "Un filon ordinaire rapporte 25 rubis en silence. Un filon riche en vaut 60 et ajoute 2 bruits à son entrée. Chaque pouvoir en dépense 1. La recharge de 12 secondes est commune aux trois pouvoirs.",
        "A common vein yields 25 rupees in silence. A rich vein yields 60 and adds 2 noise to its gate. Each power spends 1 noise from its gate. All three share a 12-second cooldown."), 3, 11.3, 15)
    for k,(name,action) in enumerate(t([
        ("A    Braise","20 dégâts en zone. Les soldats sont étourdis une seconde."),
        ("B    Hâte","Les ouvriers avancent plus vite et travaillent deux fois plus vite pendant 20 s."),
        ("C    Soin","Rend jusqu’à 35 PV à chaque allié blessé dans la zone.")],[
        ("A    Cinder burst","Deal 20 damage in an area and stun ordinary troops for one second."),
        ("B    Quick hands","Workers move faster and do twice the work for 20 seconds."),
        ("C    Mend","Heal each wounded ally in the area for up to 35 HP.")])):
        y = 557 + k * 36
        line(36,y-16,540)
        text(36,y,name,11.4,"Bold",teal)
        paragraph(181,y,395,action,2,10.7,12)
    line(36,646,540)
    paragraph(36,667,539,t(
        "Les entrées ciblées se fixent 45 secondes avant l’assaut, ou dès que vous l’appelez. À l’arrivée, le bruit de ces entrées est divisé par deux, arrondi à l’entier inférieur.",
        "Gates lock 45 seconds before a wave, or as soon as you call it. When the attackers arrive, noise at the gates they use is halved and rounded down."), 3, 11.3, 15)
    text(36,715,t("Visez trois marques avec une victoire, un puits intact et aucune perte.",
                  "Earn three marks by winning without well damage or colony losses."),11.4,"Bold",copper)
    g.showPage()
    g.save()
    pages=PdfReader(doc).pages
    body="\n".join(p.extract_text() for p in pages)
    assert len(pages)==3 and first in body and "champion" in body and "1.1.0" in body and t("Faille ardente","Ember Rift") in body
    assert t("rubis","rupees") in body and t("rupees","rubis") not in body and "rubies" not in body
    print(doc.name, doc.stat().st_size)


if __name__ == "__main__":
    book(True)
    book(False)
