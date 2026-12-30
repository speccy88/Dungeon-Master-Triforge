"""Aide de jeu recto verso sur papier lettre. Requiert ReportLab, pypdf et rsvg-convert."""

from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
from reportlab.pdfgen.canvas import Canvas
from reportlab.lib.colors import HexColor
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.utils import simpleSplit
from pypdf import PdfReader

root = Path(__file__).resolve().parents[1]
fontpath = Path("/System/Library/Fonts/Supplemental")
for name, filename in [("Body", "Trebuchet MS"), ("Bold", "Trebuchet MS Bold"), ("Serif", "Georgia Bold")]:
    pdfmetrics.registerFont(TTFont(name, str(fontpath / (filename + ".ttf"))))
doc = root / "output/pdf/Dungeon-Master-Guide-FR.pdf"
doc.parent.mkdir(exist_ok=True, parents=True)
temp = root / "tmp/pdfs"
temp.mkdir(exist_ok=True, parents=True)
paper, ink, muted, copper, teal, rule = map(
    HexColor, ("#FCF9F1", "#1D1C30", "#525067", "#944817", "#09605C", "#D7CABA")
)
W, H = 612, 792
g = Canvas(str(doc), pagesize=(W, H), pageCompression=1, invariant=1, lang="fr-CA")
g.setTitle("Dungeon Master | Le puits de Valbois")
g.setAuthor("Valbois")
g.setSubject("Premiers travaux et commandes de la mine")


def line(x, y, w, color=rule):
    g.setStrokeColor(color)
    g.setLineWidth(0.65)
    g.line(x, H - y, x + w, H - y)


def text(x, y, s, size=11, font="Body", color=ink, right=False, maxw=None):
    width = pdfmetrics.stringWidth(s, font, size)
    assert (width <= maxw if maxw else True) and (x + width <= W - 30 if not right else x - width >= 30), s
    g.setFillColor(color)
    g.setFont(font, size)
    (g.drawRightString if right else g.drawString)(x, H - y, s)


def paragraph(x, y, width, s, limit, sz=11.6, lead=16):
    rows = simpleSplit(s, "Body", sz, width)
    assert len(rows) <= limit, rows
    for j, row in enumerate(rows):
        text(x, y + j * lead, row, sz, maxw=width + 0.1)


def base(page):
    g.setFillColor(paper)
    g.rect(0, 0, W, H, fill=1, stroke=0)
    line(36, 738, 540)
    text(36, 757, "DUNGEON MASTER     /     LE PUITS DE VALBOIS", 9, "Bold", copper)
    text(576, 757, f"Triforge     /     1.0.0          {page} sur 2", 9.5, "Bold", muted, True)


def art(source, x, y, w, h):
    g.drawImage(str(source), x, H - y - h, w, h)


base(1)
art(root / "Package/banner.png", 36, 29, 540, 540 * 384 / 1344)
text(36, 217, "Votre première minute", 23, "Serif")
paragraph(
    36,
    241,
    538,
    "Ajoutez votre copie USA non modifiée dans Triforge, puis ouvrez Dungeon Master sur votre Mac. Le lanceur crée ou reprend la première partie du profil dédié. Avec vos quatre lutins, protégez les 300 points du puits contre les quatre assauts humains.",
    3,
)
with TemporaryDirectory(dir=temp) as work:
    sheet = Path(work) / "plan.png"
    subprocess.run(["rsvg-convert", "-w", "2700", root / "docs/Ouverture.svg", "-o", sheet], check=True)
    art(sheet, 36, 283, 540, 540 * 636 / 1200)
for x, title, body in [
    (
        36,
        "Suivez les rubis",
        "Marquez les filons à droite de l’escalier. Les lutins rapportent jusqu’à 25 rubis par trajet. Seuls les dépôts financent la construction. Suivez le solde, les réservations et les charges en haut à gauche.",
    ),
    (
        318,
        "Préparez la relève",
        "Un lit prend deux cases et un nid en prend quatre. Toutes les 25 secondes, le puits évalue les arrivées possibles. Appuyez sur W pour choisir une famille ou voir ce qui lui manque.",
    ),
]:
    text(x, 605, title, 16, "Serif", teal)
    paragraph(x, 628, 254, body, 5, 11.2, 15.5)
text(
    36,
    718,
    "K pour sauvegarder. H ouvre le guide, la sauvegarde et le choix de recommencer.",
    11.5,
    "Bold",
    copper,
)
g.showPage()
base(2)
art(root / "Package/icon.png", 507, 31, 69, 69)
text(36, 47, "C O M M A N D E S    /    T R I F O R G E", 9.8, "Bold", copper)
text(36, 81, "Tenir la mine", 27, "Serif")
text(36, 108, "Mettez en pause avant d’ouvrir une fiche si vous voulez arrêter le temps.", 11.7)
actions = [
    ("Clic gauche", "Tracer un rectangle, sélectionner une case ou suivre une alerte."),
    ("Clic droit", "Annuler ou fermer. Maintenir et glisser pour déplacer la vue."),
    ("Molette ou − / +", "Zoomer. Cliquez sur la mini-carte ou sur Centre pour recadrer."),
    ("1   /   2   /   3   /   4", "Pioche et revendication, trésorerie, dortoir, poulailler."),
    ("5   /   6   /   7", "Entraînement, atelier, bibliothèque."),
    ("U   /   B   /   L", "Changer la priorité, annuler des travaux, vendre une case."),
    ("I   /   W", "Examiner une case ou un habitant, ouvrir le puits et les arrivées."),
    ("F   /   R   /   O", "Ouvrir les défenses, placer un ralliement, orienter une statue."),
    ("Espace   /   T   /   N", "Pause tactique, vitesse ×1 ou ×2, appel anticipé du prochain assaut."),
    ("H   /   K   /   Échap", "Guide et partie, sauvegarde, menu de Triforge."),
]
for i, (key, what) in enumerate(actions):
    y = 144 + i * 23
    line(36, y - 15, 540)
    text(38, y, key, 11.3, "Bold", teal, maxw=138)
    text(188, y, what, 11.5, maxw=386)
line(36, 360, 540)
text(36, 389, "Manette Xbox", 16, "Serif")
paragraph(
    36,
    409,
    537,
    "Croix pour viser. Maintenez B pour tracer et relâchez pour confirmer. A annule. LB et RB font défiler les outils. Y ouvre le puits. X ouvre les raccourcis ou tourne une statue. Start met en pause et Back change la vitesse. Les zooms sont aussi accessibles dans les raccourcis.",
    3,
    11.25,
    15.5,
)
text(36, 488, "Choisissez le terrain de bataille", 19, "Serif")
paragraph(
    36,
    511,
    537,
    "Un filon ordinaire vaut 25 rubis. Un filon riche en vaut 60 et ajoute deux points de résonance à une galerie. Survolez le filon pour identifier A à l’ouest, B au nord ou C à l’est. À égalité, A passe avant B et C. La reconnaissance fixe la cible 45 secondes avant chaque vague.",
    3,
    11.3,
    15.5,
)
for j, (time, foes) in enumerate(
    [("04:00", "Fantassins"), ("08:00", "Arcs et sapeur"), ("12:00", "Deux fronts"), ("16:00", "Champion")]
):
    x = 36 + 138 * j
    line(x, 567, 125, teal)
    text(x, 593, time, 17, "Serif", teal)
    text(x, 610, foes, 11, "Bold", ink)
paragraph(
    36,
    642,
    538,
    "Une fois les trois salles en service, aménagez un atelier. Dès qu’un artisan arrive, commandez des pointes, une porte et une statue pour la galerie la plus bruyante. Les sapeurs peuvent ouvrir une brèche. Au dernier assaut, repérez le signal de frappe du champion et profitez de sa vulnérabilité.",
    3,
    11.3,
    15.5,
)
text(
    36,
    714,
    "Pour gagner, éliminez le champion et toute son escorte avant que le puits ne cède.",
    11.5,
    "Bold",
    copper,
)
g.showPage()
g.save()
pages = PdfReader(doc).pages
assert (
    len(pages) == 2
    and "Votre première minute" in pages[0].extract_text()
    and "champion" in pages[1].extract_text()
)
print(doc.name, doc.stat().st_size)
