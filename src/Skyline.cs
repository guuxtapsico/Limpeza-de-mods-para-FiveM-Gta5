using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GXCleanerFiveM
{
    // A paisagem é desenhada uma vez. Cada pixel ocupa 3 unidades na barra superior.
    internal sealed class Skyline
    {
        const int Width = 208, Height = 38, Night = 0x0E0F12, Sun = 123;
        readonly int[] pixels = new int[Width * Height];
        readonly Random random = new Random(73);

        internal static BitmapSource Draw()
        {
            var scene = new Skyline();
            scene.Sunset();
            scene.City();
            scene.Shore();
            scene.Fade();
            var image = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgr32, null, scene.pixels, Width * 4);
            image.Freeze();
            return image;
        }

        static int Blend(int a, int b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            int color = 0;
            for (int i = 0; i <= 16; i += 8)
                color |= (int)(((a >> i) & 255) * (1 - t) + ((b >> i) & 255) * t) << i;
            return color;
        }

        void Box(int x, int y, int width, int height, int color)
        {
            for (int j = Math.Max(0,y); j < Math.Min(y + height,Height); j++)
                for (int i = Math.Max(0,x); i < Math.Min(x + width,Width); i++)
                    pixels[j * Width + i] = color;
        }

        void Sunset()
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int dx = x - Sun, dy = y - 19;
                double haze = Math.Max(0, 1 - Math.Sqrt(dx*dx / 5100.0 + (y-26)*(y-26) / 790.0));
                double dusk = Math.Max(0, 1 - Math.Sqrt((x-175)*(x-175) / 2500.0 + (y-22)*(y-22) / 526.0));
                int sky = Blend(Night, 0xFA641D, haze * haze * 1.35);
                sky = Blend(sky, 0xAD4219, dusk * .87);
                if (dx*dx + dy*dy <= 110 && y != 19 && y != 22 && y != 25 && y != 27)
                    sky = Blend(0xFFDD88, 0xFF6821, (y-9) / 16.0);
                pixels[y * Width + x] = sky;
            }
            foreach (int x in new[] { 23, 47, 66, 79, 92, 103, 138, 157, 180, 194 })
                Box(x,random.Next(4,12),1,1,0xDA813F);
            Box(95,14,16,1,0x8D3D1C);
            Box(88,16,17,1,0xAF471D);
            Box(135,15,21,1,0xA4441D);
            Box(141,14,8,1,0xA4441D);
            Box(149,9,18,1,0x612B19);
            Box(53,13,12,1,0x783117);
        }

        void City()
        {
            for (int x = 0; x < Width; x++)
            {
                int hill = (int)(21 + 2 * Math.Sin(x * .18) + Math.Sin(x * .41) + 6 * Math.Max(0, 1 - Math.Abs(x - Sun) / 32.0));
                Box(x, hill, 1, 29 - hill, 0x773217);
            }
            for (int x = 12; x < 205; x += random.Next(3,7))
            {
                if (x > 107 && x < 136) continue;
                int y = random.Next(19,26);
                Box(x,y,random.Next(3,7),29-y,0x431F17);
            }
            for (int x = 15; x < 109; x += random.Next(5,9))
                Tower(x,random.Next(16,24),random.Next(5,9));
            Tower(43,14,7);
            Tower(52,11,6);
            Tower(61,16,7);
            Tower(71,9,8);
            Box(72,7,6,2,0x181318);
            Box(74,4,1,4,0x512619);
            Box(74,4,1,1,0xFF7F27);
            Tower(82,13,6);
            Tower(90,18,8);
            Tower(100,21,5);
            Tower(142,22,7);
            Tower(149,22,6);
            Tower(162,18,5);
            Tower(169,22,7);
            Tower(199,19,8);
            Box(0,28,Width,1,Night);
        }

        void Tower(int x, int y, int w)
        {
            Box(x,y,w,29-y,0x171317);
            Box(x+1,y-1,w/2,1,0x21171A);
            Box(x < Sun ? x+w-1 : x,y,1,28-y,0x753619);
            for (int j = y+1; j < 28; j += 2)
            for (int i = x+1; i < x+w-1; i += 2)
                if (random.Next(3) == 0)
                    Box(i,j,1,1,random.Next(4) == 0 ? 0xFF943A : 0xA14B20);
        }

        static readonly string[] Leaves = {
            "   ###      ####  ",
            "  #####    ###  # ",
            "      ##  ##      ",
            "  ##### ### ####  ",
            " ##  #######   ## ",
            "#   ###  ####    #",
            "   ##   ##  ##    ",
            "  ##    #    ##   ",
            "  #           #   "
        };

        void Palm(int x, int y, int tilt)
        {
            for (int j = 0; j < Leaves.Length; j++)
            for (int i = 0; i < Leaves[j].Length; i++)
                if (Leaves[j][i] == '#') Box(x+i-9,y+j-4,1,1,Night);
            for (int j = y; j < 32; j++)
                Box(x + tilt * (j-y) / 5,j,2,1,Night);
        }

        void Shore()
        {
            Box(0,29,Width,9,Night);
            for (int j = 29; j < 35; j++)
            {
                for (int x = 30; x < 191; x += random.Next(6,12))
                    Box(x,j,random.Next(2,9),1,random.Next(4)==0 ? 0x843B19 : 0x321D16);
                int w = random.Next(5,16);
                Box(Sun-w/2+random.Next(-3,4),j,w,1,j%2==0 ? 0xFF8428 : 0xAC461C);
            }
            for (int x = 145; x < Width; x++)
                Box(x,Math.Max(25,33 - (x-145)/5) + random.Next(2),1,12,Night);
            Palm(177,10,1);
            Palm(192,16,-1);
            Palm(154,12,1);
        }

        void Fade()
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                double edge = Math.Min(1, x / 72.0) * Math.Min(1, (Width-x-1) / 16.0);
                edge *= Math.Min(1, (Height-1-y) / 6.0);
                pixels[y*Width+x] = Blend(Night,pixels[y*Width+x],edge);
            }
        }
    }
}
