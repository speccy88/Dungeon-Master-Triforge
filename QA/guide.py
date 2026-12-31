"""Draw both opening plans with vectors and the original text map."""

from pathlib import Path
from html import escape

root = Path(__file__).resolve().parents[1]
grid = [row[16:48] for row in (root / "Content/woods.map").read_text().splitlines()[16:48]]


def draw(english):
    def t(fr, en):
        return en if english else fr

    svg = [
        f"""<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="636" viewBox="0 0 1200 636" role="img" aria-labelledby="titre description">
    <title id="titre">Dungeon Master - {t("Les premiers travaux", "First orders")}</title>
    <desc id="description">{t("Filons au nord-est, dortoir au sud-ouest, poulailler au sud-est et entraînement au nord-ouest du puits. Les salles coûtent ensemble 116 rubis.", "Mine the northeast veins. Place the dormitory southwest, the chicken coop southeast and the training yard northwest of the well. Total building cost is 116 rupees.")}</desc>
    <rect width="1200" height="636" fill="#171620"/>
    <g font-family="Helvetica Neue, Helvetica, Arial, sans-serif" fill="#faf2dc">"""
    ]
    cream, gold, neutral = "#faf2dc", "#ffc768", "#c4bdd2"


    def rect(x, y, w, h, color, other=""):
        svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{color}" {other}/>')


    def text(x, y, txt, pt, color=cream, weight=400, align="start"):
        svg.append(
            f'<text x="{x}" y="{y}" font-size="{pt}px" font-weight="{weight}" fill="{color}" text-anchor="{align}">{escape(str(txt))}</text>'
        )


    def diamond(x, y, color):
        svg.append(f'<path d="M{x} {y-10}l8 10-8 10-8-10Z" fill="{color}"/>')
        rect(x - 3, y - 3, 3, 4, cream)


    text(44, 42, "D U N G E O N   M A S T E R", 16, gold, 700)
    text(42, 86, t("Les premiers travaux", "First orders"), 38, cream, 700)
    text(717, 81, t("Bois Perdus", "Lost Woods"), 20, neutral, 400, "end")
    text(786, 50, t("En pause", "Pause to plan"), 27, gold, 700)
    text(786, 84, t("Appuyez sur Espace, puis tracez ces zones.", "Press Space and drag these rectangles."), 18, neutral)
    rect(752, 34, 1, 558, "#5d5265")
    palette = {"#": "#302d3d", "~": "#513c3a", ".": "#393643", "_": "#555160", "$": "#785735", "O": "#144a52"}
    zones = [
        (1, 20, 13, 2, 2, "#81561c", "#ffd475", t("Filons", "Ore veins"), t("2 × 2 · 80 rubis à extraire", "2 × 2 · 80 rupees to mine")),
        (3, 10, 17, 4, 3, "#78344c", "#ff99a6", t("Dortoir", "Dormitory"), t("4 × 3 · 6 lits · 48 rubis", "4 × 3 · 6 beds · 48 rupees")),
        (4, 19, 17, 4, 2, "#215755", "#70dfc1", t("Poulailler", "Chicken coop"), t("4 × 2 · 2 nids · 40 rubis", "4 × 2 · 2 nests · 40 rupees")),
        (5, 12, 13, 2, 2, "#3c4985", "#a5bdff", t("Entraînement", "Training yard"), t("2 × 2 · 1 poste · 28 rubis", "2 × 2 · 1 target · 28 rupees")),
    ]


    def sx(x):
        return 76 + 40 * (x - 8)


    def sy(y):
        return 144 + 40 * (y - 11)


    for x in range(8, 24):
        text(sx(x) + 20, 129, x + 16, 16, neutral, 500, "middle")
    for y in range(11, 21):
        text(59, sy(y) + 25, y + 16, 16, neutral, 500, "end")
        for x in range(8, 24):
            ch = grid[y][x]
            color = palette.get(ch, "#67422b")
            for num, a, b, w, h, tint, *_ in zones:
                if a <= x < a + w and b <= y < b + h:
                    assert ch in ("123+" if num == 1 else "_"), (x, y, ch)
                    color = tint
            rect(sx(x), sy(y), 39, 39, color)
            if ch in "123+":
                diamond(sx(x) + 20, sy(y) + 20, "#f2ae48" if ch != "+" else "#cd9071")
            if ch == "#":
                svg.append(f'<path d="M{sx(x)+8} {sy(y)+30}l22 -22" stroke="#595263" stroke-width="2"/>')
    rect(sx(9) + 3, sy(14) + 20, 73, 39, "#322336")
    text(sx(10), sy(15) + 5, t("Trésor", "Vault"), 18, gold, 700, "middle")
    for r, c in [(48, "#7ee8d2"), (44, "#267078"), (36, "#0d2539")]:
        svg.append(f'<circle cx="{sx(16)+20}" cy="{sy(16)+20}" r="{r}" fill="{c}"/>')
    text(sx(16) + 20, sy(16) + 27, t("Puits", "Well"), 20, cream, 700, "middle")
    for index, (num, x, y, w, h, bg, fg, label, desc) in enumerate(zones):
        rect(sx(x) + 1, sy(y) + 1, w * 40 - 3, h * 40 - 3, "none", f'stroke="{fg}" stroke-width="3"')
        cx = sx(x) + 20 * w
        cy = sy(y) + 20 * h
        rect(cx - 17, cy - 17, 34, 34, fg, 'rx="5"')
        text(cx, cy + 8, num, 23, "#181421", 700, "middle")
        ly = 129 + index * 87
        rect(786, ly, 46, 46, fg, 'rx="6"')
        text(809, ly + 31, num, 25, "#181421", 700, "middle")
        text(851, ly + 16, label, 23, fg, 700)
        text(851, ly + 46, desc, 19)
    rect(786, 474, 376, 1, "#5d5265")
    text(786, 512, t("120 au départ   -   116 réservés", "120 at the start   -   116 reserved"), 20, neutral)
    text(786, 550, t("4 rubis disponibles", "4 rupees left"), 27, gold, 700)
    text(44, 596, t("Chaque numéro correspond à une touche du clavier. Une case vaut une tuile.", "The numbers are keyboard shortcuts. Each square is one tile."), 18, neutral)
    text(786, 596, t("Espace pour reprendre", "Press Space to resume"), 18, cream, 600)
    svg.append("</g></svg>")
    dest = root / "docs" / t("Ouverture.svg", "Opening.svg")
    dest.parent.mkdir(exist_ok=True)
    dest.write_text("\n".join(svg) + "\n")


if __name__ == "__main__":
    draw(False)
    draw(True)
