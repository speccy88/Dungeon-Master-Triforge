using ValboisDungeon.Core;
using static ValboisDungeon.Art.Pixel;

namespace ValboisDungeon.Art;

// Pictogrammes originaux dessinés sur la même grille que les accessoires de la mine.
public static class Emblems
{
    public static readonly uint Ink = RGB(0x100e1c), Cream = RGB(0xffedc3), Gold = RGB(0xffc454), Brass = RGB(0xa76332),
        Leather = RGB(0x6e3826), Iron = RGB(0x6c7e99), Steel = RGB(0xcbd8e3), Mint = RGB(0x6bf1d0), Green = RGB(0x168c88),
        Red = RGB(0xe34e4f), Wine = RGB(0x752545), Violet = RGB(0xae7aff);
    public static readonly Dictionary<string, Pixel> All = new();
    public static Pixel Icon(string name)
    {
        if (All.TryGetValue(name, out var cached))
            return cached;
        Pixel g = new(20, 20);
        void Bar(int x, int y, int w, int h, uint c) => g.Rect(x, y, w, h, c);
        void Line(int a, int b, int x, int y, uint c) => g.Line(a, b, x, y, c);
        void Ring(int x, int y, int w, int h, uint c) => g.Oval(x, y, w, h, c);
        void Gem(int x, int y, uint c)
        {
            for (int j = -6; j < 7; j++)
            {
                int r = Math.Min(4, 6 - Math.Abs(j));
                Bar(x - r, y + j, 2 * r + 1, 1, c);
                if (j >= 2)
                    Bar(x - r, y + j, r + 1, 1, Tint(c, 166));
                if (j < 3)
                    g.Dot(x - r, y + j, Cream);
                g.Dot(x + r, y + j, Tint(c, 144));
            }
            Bar(x - 2, y - 3, 2, 4, Cream);
        }
        switch (name)
        {
            case "Mirror":
                Bar(8, 12, 5, 7, Ink);
                Bar(9, 13, 3, 5, Brass);
                Bar(9, 14, 1, 4, Gold);
                Ring(10, 8, 8, 8, Ink);
                Ring(10, 8, 7, 7, Brass);
                Ring(10, 8, 6, 6, Gold);
                Ring(10, 8, 5, 5, Wine);
                Ring(10, 8, 4, 5, RGB(0x568bcb));
                Ring(10, 7, 4, 3, Mint);
                Line(7, 8, 11, 4, Cream);
                Line(9, 9, 12, 6, Cream);
                Bar(9, 1, 3, 2, Violet);
                Bar(9, 14, 3, 2, Violet);
                break;
            case "Keeper":
                Ring(10,10,6,6,Iron);
                Bar(5,10,11,6,Steel);
                Bar(5,9,11,4,Ink);
                Bar(7,10,2,2,Mint);
                Bar(12,10,2,2,Mint);
                Bar(10,5,1,11,Gold);
                for (int i = 0; i < 5; i++)
                {
                    int y = 2 + (int)(Math.Sqrt(i) * 3);
                    Bar(1+i,y,2,i/2+1,Gold);
                    Bar(18-i,y,2,i/2+1,Gold);
                }
                Bar(7,15,7,3,Iron);
                Bar(9,14,1,4,Ink);
                Bar(12,14,1,4,Ink);
                break;
            case "Magic":
                for (int i = 0; i < 8; i++)
                {
                    Bar(10-i/2,2+i,6-i/3,1,Gold);
                    Bar(10-i/2,2+i,2,1,Cream);
                    Bar(10-i/2,10+i,5-i/2,1,Gold);
                    Bar(10-i/2,10+i,1,1,Cream);
                }
                Bar(6,9,9,2,Gold);
                Bar(6,9,6,1,Cream);
                Bar(2,5,5,1,Violet);
                Bar(4,3,1,5,Violet);
                Bar(14,14,5,1,Violet);
                Bar(16,12,1,5,Violet);
                break;
            case "Rune0":
                Ring(10, 12, 6, 5, Wine);
                Ring(10, 11, 5, 5, Red);
                Line(5, 11, 4, 6, Red);
                Line(14, 12, 16, 5, Red);
                Line(9, 9, 11, 2, Red);
                Ring(10, 12, 3, 4, Gold);
                Line(10, 11, 10, 6, Gold);
                Ring(10, 14, 2, 2, Cream);
                break;
            case "Rune1":
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        int x = 2 + i * 7 + j;
                        Line(x, 4, x + 6, 10, j == 0 ? Steel : Mint);
                        Line(x + 6, 10, x, 16, j == 0 ? Green : Mint);
                    }
                break;
            case "Rune2":
                Bar(6, 2, 8, 16, Wine);
                Bar(2, 6, 16, 8, Wine);
                Bar(8, 3, 4, 14, Violet);
                Bar(3, 8, 14, 4, Violet);
                Bar(9, 6, 2, 8, Cream);
                Bar(6, 9, 8, 2, Cream);
                break;
            case "Maps":
                for (int i = 0; i < 3; i++)
                {
                    int y = i == 1 ? 3 : 5;
                    Bar(2 + i * 5, y, 6, 12, Brass);
                    Bar(2 + i * 5, y, 5, 11, i == 1 ? Gold : Cream);
                }
                Line(4, 12, 8, 8, Wine);
                Line(8, 8, 12, 11, Wine);
                Line(12, 11, 16, 7, Wine);
                Bar(14, 6, 3, 3, Red);
                break;
            case "Bridge":
                Bar(2, 13, 16, 4, Red);
                Line(2, 15, 8, 13, Gold);
                Line(12, 16, 17, 14, Gold);
                for (int i=0; i<4; i++)
                {
                    int x=2+i*4, y=i==0 || i==3 ? 8 : 6;
                    Bar(x,y,4,5,Iron);
                    Bar(x,y,3,2,Steel);
                    if(y==8) Bar(x+1,12,2,4,Iron);
                }
                break;
            case "Dig":
                for (int i = -1; i <= 1; i++)
                    Line(3, 17 + i, 14, 6 + i, i == 0 ? Gold : Brass);
                Line(2, 17, 4, 18, Leather);
                Line(6, 3, 10, 2, Steel);
                Line(10, 2, 15, 4, Steel);
                Line(15, 4, 18, 11, Steel);
                Bar(7, 3, 7, 2, Iron);
                Line(13, 4, 17, 10, Iron);
                Line(4, 4, 11, 3, Cream);
                Bar(11, 3, 3, 4, Gold);
                Bar(11, 6, 3, 1, Brass);
                break;
            case "Treasury":
                Bar(2, 6, 16, 11, Leather);
                Bar(3, 4, 14, 3, Brass);
                Bar(4, 3, 12, 1, Gold);
                Bar(2, 9, 16, 2, Ink);
                Bar(3, 11, 14, 2, Brass);
                foreach (int x in new[] { 4, 14 })
                {
                    Bar(x, 4, 2, 12, Gold);
                    Bar(x, 5, 1, 3, Cream);
                }
                Bar(2, 16, 16, 1, Gold);
                Bar(8, 9, 4, 4, Gold);
                Bar(9, 10, 2, 2, Ink);
                break;
            case "Dorm":
                Bar(2, 4, 2, 13, Brass);
                Bar(2, 4, 2, 3, Gold);
                Bar(4, 8, 13, 7, Leather);
                Bar(4, 7, 6, 4, Cream);
                Bar(9, 7, 8, 6, Red);
                Bar(9, 7, 8, 2, RGB(0xff8e72));
                Bar(4, 11, 6, 2, Wine);
                Bar(16, 7, 2, 10, Brass);
                Bar(16, 7, 2, 2, Gold);
                Bar(3, 13, 13, 1, Gold);
                break;
            case "Coop":
                Bar(3, 7, 3, 6, Gold);
                Ring(9, 12, 5, 4, Cream);
                Ring(13, 8, 3, 4, Cream);
                Bar(11, 3, 4, 2, Red);
                Bar(13, 2, 2, 2, Red);
                Bar(14, 7, 1, 1, Ink);
                Bar(16, 8, 3, 2, Gold);
                Bar(13, 11, 2, 2, Red);
                Bar(6, 11, 5, 3, RGB(0xddaa6c));
                Bar(7, 16, 2, 2, Gold);
                Bar(11, 16, 2, 2, Gold);
                break;
            case "Yard":
            case "Rally":
                if (name == "Yard")
                {
                    Bar(9, 4, 3, 14, Brass);
                    Ring(10, 8, 7, 7, Brass);
                    Ring(10, 8, 6, 6, Red);
                    Ring(10, 8, 4, 4, Cream);
                    Ring(10, 8, 2, 2, Red);
                    Line(10, 8, 17, 2, Gold);
                    Line(14, 3, 18, 1, Mint);
                }
                else
                {
                    Bar(4, 4, 2, 14, Brass);
                    Bar(4, 4, 1, 13, Gold);
                    Ring(5, 3, 2, 2, Gold);
                    for (int j = 0; j < 9; j++)
                    {
                        Bar(6, 4 + j, 7 + Math.Abs(j - 4), 1, j == 0 ? Cream : j == 8 ? Wine : Red);
                    }
                    Line(8, 8, 10, 6, Cream);
                    Line(10, 6, 12, 8, Cream);
                    Line(8, 8, 10, 10, Gold);
                    Line(10, 10, 12, 8, Gold);
                }
                break;
            case "Forge":
                Bar(3, 7, 15, 4, Iron);
                Bar(2, 6, 16, 2, Steel);
                Line(2, 7, 5, 10, Steel);
                Bar(8, 10, 6, 5, Iron);
                Bar(6, 15, 10, 2, Steel);
                Line(15, 5, 17, 3, Gold);
                Line(8, 1, 9, 4, Red);
                Bar(12, 2, 1, 2, Cream);
                break;
            case "Archive":
                Bar(4, 3, 12, 14, Violet);
                Bar(3, 4, 2, 12, Gold);
                Bar(5, 15, 11, 2, Cream);
                Bar(6, 5, 8, 8, Wine);
                Line(7, 9, 10, 6, Cream);
                Line(10, 6, 13, 9, Cream);
                Line(13, 9, 10, 12, Gold);
                Line(10, 12, 7, 9, Gold);
                Bar(12, 15, 2, 4, Red);
                break;
            case "Wall":
            case "Build":
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int x = 2 + 8 * i + (j == 1 ? 1 : 0);
                        Bar(x, 5 + j * 4, 7, 3, Iron);
                        Bar(x, 5 + j * 4, 7, 1, Steel);
                    }
                Bar(2, 2, 3, 3, Steel);
                Bar(8, 2, 3, 3, Steel);
                Bar(14, 2, 3, 3, Steel);
                break;
            case "Door":
                Bar(3, 6, 14, 12, Iron);
                Ring(10, 6, 7, 4, Steel);
                Bar(5, 5, 10, 13, Leather);
                for (int i = 0; i < 3; i++)
                    Bar(6 + 3 * i, 6, 2, 12, Brass);
                Bar(4, 8, 12, 2, Gold);
                Bar(4, 14, 12, 2, Gold);
                Bar(9, 10, 3, 4, Steel);
                break;
            case "Spikes":
                Bar(2, 15, 16, 3, Iron);
                Bar(2, 14, 16, 1, Red);
                foreach (int i in new[] { 4, 10, 16 })
                {
                    Bar(i, 5, 1, 9, Cream);
                    Line(i, 6, i - 2, 13, Steel);
                    Line(i, 5, i + 2, 13, Iron);
                }
                break;
            case "Turret":
                Bar(6, 7, 8, 9, Iron);
                Bar(4, 4, 12, 7, Steel);
                Bar(6, 7, 10, 3, Iron);
                Bar(12, 7, 6, 3, Brass);
                Bar(13, 7, 6, 1, Gold);
                Bar(4, 15, 12, 3, Steel);
                Bar(8, 6, 3, 2, Red);
                break;
            case "Seal":
                Gem(10, 10, Violet);
                Line(3, 5, 3, 12, Mint);
                Line(17, 7, 17, 14, Mint);
                break;
            case "Money":
                Gem(10, 10, RGB(0xf84462));
                break;
            case "Fix":
                for (int j = 0; j < 3; j++)
                    Line(4, 15 + j, 14, 5 + j, Brass);
                for (int j = 0; j < 6; j++)
                    Line(6 + j, 5 - j / 2, 13 + j, 13 - j / 2, j < 2 ? Steel : Iron);
                break;
            case "Defence":
                for (int i = 0; i < 14; i++)
                {
                    int w = Math.Min(7, 14 - i);
                    Bar(10 - w, 3 + i, 2 * w + 1, 1, Gold);
                    if (w > 1 && i > 0)
                        Bar(12 - w, 3 + i, 2 * w - 3, 1, i < 10 ? Green : Iron);
                }
                Bar(9, 6, 3, 8, Mint);
                Bar(7, 8, 7, 2, Cream);
                break;
            case "Inspect":
                for (int j = 0; j < 3; j++)
                    Line(12, 12 + j, 16, 16 + j, Brass);
                Ring(8, 8, 6, 6, Gold);
                Ring(8, 8, 4, 4, Green);
                Ring(7, 7, 2, 2, Mint);
                Bar(6, 6, 2, 2, Cream);
                break;
            case "Priority":
                for (int j = 0; j < 2; j++)
                    for (int i = -5; i <= 5; i++)
                        Bar(10 + i, 3 + j * 6 + Math.Abs(i), 1, 3, j == 0 ? Cream : Gold);
                break;
            case "Cancel":
                for (int j = 0; j < 3; j++)
                {
                    Line(4, 3 + j, 16, 15 + j, j == 0 ? Cream : Red);
                    Line(4, 15 + j, 16, 3 + j, j == 0 ? Cream : Red);
                }
                break;
            case "Sell":
                for (int j = 0; j < 3; j++)
                {
                    Ring(8, 14 - 3 * j, 6, 2, Brass);
                    Ring(8, 13 - 3 * j, 6, 2, Gold);
                }
                Gem(14, 9, Mint);
                break;
            case "Well":
                Ring(10, 12, 8, 5, Iron);
                Ring(10, 10, 8, 5, Steel);
                Ring(10, 10, 6, 4, Mint);
                Ring(10, 10, 5, 3, Green);
                Ring(10, 11, 4, 2, Ink);
                Bar(9, 14, 3, 3, Gold);
                break;
            case "Wave":
                for (int i = 0; i < 3; i++)
                {
                    Line(4, 2 + i, 16, 14 + i, Steel);
                    Line(16, 2 + i, 4, 14 + i, Iron);
                }
                Line(2, 10, 8, 16, Gold);
                Line(18, 10, 12, 16, Gold);
                Bar(9, 4, 2, 6, Red);
                Bar(9, 12, 2, 2, Red);
                break;
        }
        Pixel frame = new(20, 20);
        for (int i = 0; i < 20; i++)
            for (int j = 0; j < 20; j++)
                if (g.Get(i, j) != 0)
                {
                    frame.Rect(i - 1, j - 1, 3, 3, Ink);
                    frame.Dot(i, j + 2, Ink);
                }
        frame.Paste(g, 0, 0);
        return All[name] = frame;
    }
}
