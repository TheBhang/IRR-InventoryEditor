// Builds the Nexus Mods gallery: a 16:9 cover (primary image) and captioned 1920x1080 screenshots.
// Input: the off-screen screenshots from "dump.exe shots" + assets/logo.png.
// Build & run:  csc /out:MakeNexusImages.exe /r:System.Drawing.dll tools\MakeNexusImages.cs
//               MakeNexusImages.exe <shotsDir> <logo.png> <outDir>
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

static class MakeNexusImages
{
    const int W = 1920, H = 1080;
    static readonly Color Bg1 = Color.FromArgb(30, 33, 38), Bg2 = Color.FromArgb(14, 15, 18);
    static readonly Color Gold = Color.FromArgb(214, 168, 72), Text = Color.FromArgb(230, 232, 236), Dim = Color.FromArgb(150, 156, 166);
    const int StatusBar = 34;   // the screenshots' status bar shows a local path – always cropped away

    static Bitmap Canvas(out Graphics g)
    {
        var b = new Bitmap(W, H, PixelFormat.Format24bppRgb);
        g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var br = new LinearGradientBrush(new Rectangle(0, 0, W, H), Bg1, Bg2, 60f)) g.FillRectangle(br, 0, 0, W, H);
        // subtle inventory-grid pattern
        using (var p = new Pen(Color.FromArgb(10, 255, 255, 255)))
            for (int x = 0; x < W; x += 48) for (int y = 0; y < H; y += 48) g.DrawRectangle(p, x, y, 48, 48);
        return b;
    }

    static Bitmap LoadShot(string path, bool hasStatusBar)
    {
        using (var src = new Bitmap(path))
        {
            int h = src.Height - (hasStatusBar ? StatusBar : 0);
            return src.Clone(new Rectangle(0, 0, src.Width, h), src.PixelFormat);
        }
    }

    // draw an image scaled into a box, with a soft shadow and a thin gold frame
    static Rectangle Place(Graphics g, Image img, Rectangle box)
    {
        float s = Math.Min((float)box.Width / img.Width, (float)box.Height / img.Height);
        int w = (int)(img.Width * s), h = (int)(img.Height * s);
        var r = new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        for (int i = 18; i > 0; i -= 3)
            using (var sh = new SolidBrush(Color.FromArgb(10, 0, 0, 0))) g.FillRectangle(sh, Rectangle.Inflate(new Rectangle(r.X + 6, r.Y + 10, r.Width, r.Height), i, i));
        g.DrawImage(img, r);
        using (var p = new Pen(Color.FromArgb(120, Gold), 2)) g.DrawRectangle(p, r);
        return r;
    }

    static void Caption(Graphics g, string title, string sub)
    {
        using (var f1 = new Font("Segoe UI Semibold", 34f, GraphicsUnit.Pixel == GraphicsUnit.Pixel ? FontStyle.Regular : FontStyle.Regular, GraphicsUnit.Pixel))
        using (var f2 = new Font("Segoe UI", 22f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var gold = new SolidBrush(Gold)) using (var dim = new SolidBrush(Dim))
        {
            g.FillRectangle(gold, 60, 42, 6, 64);
            g.DrawString(title, f1, gold, 80, 34);
            g.DrawString(sub, f2, dim, 82, 80);
        }
    }

    static void Footer(Graphics g)
    {
        using (var f = new Font("Segoe UI", 18f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var dim = new SolidBrush(Color.FromArgb(110, 116, 126)))
        {
            var t = "IRR Inventory Editor  ·  unofficial fan tool";
            var sz = g.MeasureString(t, f);
            g.DrawString(t, f, dim, W - sz.Width - 40, H - sz.Height - 22);
        }
    }

    static void Gallery(string shot, bool statusBar, string title, string sub, string outPath)
    {
        Graphics g; var b = Canvas(out g);
        using (g) using (var img = LoadShot(shot, statusBar))
        {
            Caption(g, title, sub);
            Place(g, img, new Rectangle(60, 140, W - 120, H - 200));
            Footer(g);
        }
        b.Save(outPath, ImageFormat.Png); b.Dispose();
        Console.WriteLine("wrote " + Path.GetFileName(outPath));
    }

    static void Cover(string shotsDir, string logoPath, string outPath)
    {
        Graphics g; var b = Canvas(out g);
        using (g)
        using (var logo = new Bitmap(logoPath))
        using (var main = LoadShot(Path.Combine(shotsDir, "en-3-weapon-details.png"), true))
        using (var add = LoadShot(Path.Combine(shotsDir, "en-6-add-item.png"), false))
        using (var fT = new Font("Segoe UI Semibold", 86f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var fS = new Font("Segoe UI", 34f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var fB = new Font("Segoe UI", 30f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var gold = new SolidBrush(Gold)) using (var txt = new SolidBrush(Text)) using (var dim = new SolidBrush(Dim))
        {
            // right: big screenshot, slightly overlapped by the add-item dialog
            var r = Place(g, main, new Rectangle(820, 120, 1060, 700));
            Place(g, add, new Rectangle(1180, 560, 640, 460));
            // left: logo, title, bullets
            g.DrawImage(logo, 70, 90, 170, 170);
            g.DrawString("IRR", fT, gold, 64, 280);
            g.DrawString("Inventory Editor", fT, txt, 64, 370);
            g.DrawString("Save editor for Incursion Red River", fS, dim, 70, 480);
            string[] bullets =
            {
                "Stash, loadout, backpack & rig grids",
                "Drag & drop between containers",
                "Add any of ~800 items, weapons assembled",
                "Weapon parts, Gunsmith presets",
                "Hideout levels, resources, reputation",
                "Undo / redo · auto backups · EN / CZ",
            };
            int y = 560;
            foreach (var t in bullets)
            {
                g.FillEllipse(gold, 74, y + 13, 12, 12);
                g.DrawString(t, fB, txt, 100, y);
                y += 54;
            }
        }
        b.Save(outPath, ImageFormat.Png); b.Dispose();
        Console.WriteLine("wrote " + Path.GetFileName(outPath));
    }

    static void Main(string[] args)
    {
        string shots = args[0], logo = args[1], outDir = args[2];
        Directory.CreateDirectory(outDir);
        Cover(shots, logo, Path.Combine(outDir, "01-cover.png"));
        Gallery(Path.Combine(shots, "en-1-stash-all.png"), true, "Your whole stash at a glance", "Main stash and every stash page side by side – drag items between them, Ctrl+wheel to zoom", Path.Combine(outDir, "02-stash.png"));
        Gallery(Path.Combine(shots, "en-3-weapon-details.png"), true, "Character loadout", "Every equipment slot plus rig, pouch and backpack contents – edit counts and every stat", Path.Combine(outDir, "03-loadout.png"));
        Gallery(Path.Combine(shots, "en-6-add-item.png"), false, "Add any item", "~800 items from the game's own vendor stock – stack size by typing or slider, weapons come fully assembled", Path.Combine(outDir, "04-add-item.png"));
        Gallery(Path.Combine(shots, "en-7-weapon-parts.png"), false, "Weapon parts", "Attach, swap or remove parts – only parts the game itself mounts on that weapon are offered", Path.Combine(outDir, "05-weapon-parts.png"));
        Gallery(Path.Combine(shots, "en-11-base.png"), false, "Base & reputation", "Hideout facility levels, resources, player level / XP and loyalty with every faction", Path.Combine(outDir, "06-base.png"));
        Gallery(Path.Combine(shots, "en-4-search.png"), true, "Search", "Ctrl+F highlights matching items in the grid and the tree – Enter jumps to the next one", Path.Combine(outDir, "07-search.png"));
        Gallery(Path.Combine(shots, "en-9-presets.png"), false, "Gunsmith presets", "Browse, rename, duplicate and delete your weapon presets", Path.Combine(outDir, "08-presets.png"));
        Gallery(Path.Combine(shots, "en-8-backups.png"), false, "Automatic backups", "The whole save folder is backed up before every save – restore any backup with one click", Path.Combine(outDir, "09-backups.png"));
    }
}
