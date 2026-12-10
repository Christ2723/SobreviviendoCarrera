using System;
using System.IO;
using UnityEditor;
using UnityEngine;

//Herramientas para dibujar pixel art desde código y guardarlo como sprites PNG con fondo transparente
public static partial class ConstructorProyecto {

	public class Lienzo {
		public readonly int w, h;
		public readonly Color[] px;

		public Lienzo(int w, int h) {
			this.w = w;
			this.h = h;
			px = new Color[w * h];
		}

		public bool Dentro(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;

		public void P(int x, int y, Color c) {
			if (!Dentro(x, y)) return;
			if (c.a >= 0.999f) px[y * w + x] = c;
			else if (c.a > 0f) px[y * w + x] = Color.Lerp(px[y * w + x], new Color(c.r, c.g, c.b, 1f), c.a);
		}

		public void Poner(int x, int y, Color c) {
			if (Dentro(x, y)) px[y * w + x] = c;
		}

		public Color G(int x, int y) => Dentro(x, y) ? px[y * w + x] : Color.clear;
		public bool Opaco(int x, int y) => G(x, y).a > 0.5f;

		public void R(int x0, int y0, int x1, int y1, Color c) {
			if (x1 < x0) (x0, x1) = (x1, x0);
			if (y1 < y0) (y0, y1) = (y1, y0);
			for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) P(x, y, c);
		}

		public void Elipse(float cx, float cy, float rx, float ry, Color c) {
			for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
				for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++) {
					float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
					if (dx * dx + dy * dy <= 1f) P(x, y, c);
				}
		}

		public void Linea(int x0, int y0, int x1, int y1, Color c) {
			int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
			while (true) {
				P(x0, y0, c);
				if (x0 == x1 && y0 == y1) break;
				int e2 = 2 * err;
				if (e2 >= dy) { err += dy; x0 += sx; }
				if (e2 <= dx) { err += dx; y0 += sy; }
			}
		}

		//Borde oscuro alrededor de lo opaco (4 vecinos)
		public void Contorno(Color c) {
			var copia = (Color[])px.Clone();
			for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
				if (copia[y * w + x].a > 0.5f) continue;
				bool v = false;
				if (x > 0 && copia[y * w + x - 1].a > 0.5f) v = true;
				if (x < w - 1 && copia[y * w + x + 1].a > 0.5f) v = true;
				if (y > 0 && copia[(y - 1) * w + x].a > 0.5f) v = true;
				if (y < h - 1 && copia[(y + 1) * w + x].a > 0.5f) v = true;
				if (v) px[y * w + x] = c;
			}
		}

		//Oscurece los píxeles opacos del lado derecho de cada fila (volumen sencillo)
		public void Sombrear(Func<int, int, bool> donde, float factor) {
			for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
				var c = px[y * w + x];
				if (c.a > 0.5f && donde(x, y)) px[y * w + x] = new Color(c.r * factor, c.g * factor, c.b * factor, c.a);
			}
		}

		public Lienzo Volteado() {
			var l = new Lienzo(w, h);
			for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) l.px[y * w + x] = px[y * w + (w - 1 - x)];
			return l;
		}

		public Lienzo Recorte(int x0, int y0, int ancho, int alto) {
			var l = new Lienzo(ancho, alto);
			for (int y = 0; y < alto; y++) for (int x = 0; x < ancho; x++) l.px[y * ancho + x] = G(x0 + x, y0 + y);
			return l;
		}

		public void Pegar(Lienzo o, int dx, int dy) {
			for (int y = 0; y < o.h; y++) for (int x = 0; x < o.w; x++) {
				var c = o.px[y * o.w + x];
				if (c.a > 0f) P(x + dx, y + dy, c);
			}
		}

		//Texto con la fuente de pixel art del juego (y = línea base de las mayúsculas)
		public void Texto(string s, int x, int y, Color c) {
			foreach (char ch in s) {
				if (ch == ' ') { x += 4; continue; }
				var g = FuentePixel.De(ch);
				var tex = FuentePixel.Textura;
				for (int gy = 0; gy < FuentePixel.ALTO; gy++)
					for (int gx = 0; gx < g.ancho; gx++)
						if (tex.GetPixel(g.x + gx, g.y + gy).a > 0.5f) P(x + gx, y + gy - 2, c);
				x += g.ancho + 1;
			}
		}

		public Texture2D Tex() {
			var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
			t.SetPixels(px);
			t.Apply();
			return t;
		}
	}

	static Color Hex(string h, float a = 1f) {
		ColorUtility.TryParseHtmlString("#" + h, out var c);
		c.a = a;
		return c;
	}

	static Color Osc(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
	static Color Cla(Color c, float f) => Color.Lerp(c, Color.white, f);

	static float Ruido(int x, int y, int s) {
		unchecked {
			int h = x * 374761393 + y * 668265263 + s * 982451653;
			h = (h ^ (h >> 13)) * 1274126177;
			h ^= h >> 16;
			return (h & 0xFFFFFF) / (float)0x1000000;
		}
	}

	static readonly Color CONTORNO = Hex("1b1420");

	//Guarda un lienzo como sprite en Assets/Sprites/<ruta>.png
	static Sprite Guardar(string ruta, Lienzo l, Vector2 pivote, int ppu = 20, Vector4 borde = default) {
		string archivo = "Assets/Sprites/" + ruta + ".png";
		Directory.CreateDirectory(Path.GetDirectoryName(archivo));
		var tex = l.Tex();
		File.WriteAllBytes(archivo, tex.EncodeToPNG());
		UnityEngine.Object.DestroyImmediate(tex);
		AssetDatabase.ImportAsset(archivo, ImportAssetOptions.ForceSynchronousImport);
		var imp = (TextureImporter)AssetImporter.GetAtPath(archivo);
		imp.textureType = TextureImporterType.Sprite;
		imp.spriteImportMode = SpriteImportMode.Single;
		imp.spritePixelsPerUnit = ppu;
		imp.filterMode = FilterMode.Point;
		imp.textureCompression = TextureImporterCompression.Uncompressed;
		imp.mipmapEnabled = false;
		imp.alphaIsTransparency = true;
		imp.wrapMode = TextureWrapMode.Clamp;
		var s = new TextureImporterSettings();
		imp.ReadTextureSettings(s);
		s.spriteMeshType = SpriteMeshType.FullRect;
		s.spriteAlignment = (int)SpriteAlignment.Custom;
		s.spritePivot = pivote;
		s.spriteBorder = borde;
		s.spriteExtrude = 1;
		imp.SetTextureSettings(s);
		imp.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<Sprite>(archivo);
	}

	static readonly Vector2 ABAJO = new Vector2(0.5f, 0f);
	static readonly Vector2 CENTRO = new Vector2(0.5f, 0.5f);
}
