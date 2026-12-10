using System;
using System.IO;
using UnityEditor;
using UnityEngine;

//Atlas de baldosas del mundo 3D: suelos, paredes, tapas de pared y muebles de cada zona del recinto
public static partial class ConstructorProyecto {

	const int ATLAS = 256, B = 16;
	static readonly Color HUECO = new Color(0.12f, 0.11f, 0.14f, 1f);

	static Texture2D CrearAtlas() {
		var l = new Lienzo(ATLAS, ATLAS);
		for (int i = 0; i < l.px.Length; i++) l.px[i] = Hex("ff00ff");

		//dibuja una región (índice del atlas, alto en baldosas) con y = 0 abajo
		void Region(int indice, int alto, Func<int, int, Color> f) {
			int col = indice % Tiles.COLUMNAS, fila = indice / Tiles.COLUMNAS;
			int x0 = col * B, y0 = ATLAS - (fila + alto) * B;
			for (int y = 0; y < alto * B; y++) for (int x = 0; x < B; x++) l.Poner(x0 + x, y0 + y, f(x, y));
		}
		float N(int x, int y, int s) => Ruido(x, y, s) - 0.5f;
		Color V(Color c, float n) => new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);

		// ---- Suelos (fila 0), sin costuras
		Color Vinilo(int x, int y, Color c, int s, bool motas) {
			var r = V(c, N(x, y, s) * 0.04f);
			if (x % 8 == 0 || y % 8 == 0) r = Osc(c, 0.9f);
			if (motas && Ruido(x, y, s + 9) > 0.93f) r = Osc(c, 0.8f);
			return r;
		}
		Region(Tiles.SUELO_LAB, 1, (x, y) => Vinilo(x, y, Hex("c3c6d8"), 1, false));
		Region(Tiles.SUELO_LAB2, 1, (x, y) => (x / 8 + y / 8) % 2 == 0 ? Vinilo(x, y, Hex("c3c6d8"), 2, true) : Vinilo(x, y, Hex("b3b0cc"), 2, true));
		Color Madera(int x, int y, Color c, int s) {
			int tabla = y / 4;
			int junta = (tabla * 7) % 16;
			var r = V(Tabla(c, tabla), N(x / 3, y, s) * 0.05f);
			if (y % 4 == 0) r = Osc(c, 0.7f);
			else if (x == junta) r = Osc(c, 0.75f);
			else if (Ruido(x, y, s) > 0.9f) r = Osc(r, 0.9f);
			return r;
		}
		Color Tabla(Color c, int tabla) => Osc(c, 0.92f + (tabla * 37 % 5) * 0.03f);
		Region(Tiles.SUELO_BIB, 1, (x, y) => Madera(x, y, Hex("a8743e"), 3));
		Region(Tiles.SUELO_BIB2, 1, (x, y) => {
			//alfombra verde con borde dorado
			var c = V(Hex("3f6a52"), N(x, y, 4) * 0.05f);
			if ((x + y) % 4 == 0) c = Osc(c, 0.92f);
			return c;
		});
		Region(Tiles.SUELO_RED, 1, (x, y) => {
			//piso técnico elevado: paneles de 8 x 8 con perforaciones
			int lx = x % 8, ly = y % 8;
			var c = V(Hex("5d6680"), N(x, y, 5) * 0.03f);
			if (lx == 0 || ly == 7) c = Hex("7a849e");
			else if (lx == 7 || ly == 0) c = Hex("464e64");
			else if (lx % 2 == 1 && ly % 2 == 1 && (x / 8 + y / 8) % 2 == 0) c = Hex("3a4054");
			return c;
		});
		Region(Tiles.SUELO_RED2, 1, (x, y) => {
			int lx = x % 8, ly = y % 8;
			var c = V(Hex("566078"), N(x, y, 6) * 0.03f);
			if (lx == 0 || ly == 7) c = Hex("72809a");
			else if (lx == 7 || ly == 0) c = Hex("424a60");
			else if (ly % 2 == 0 && (x / 8 + y / 8) % 2 == 1) c = Hex("2e3446");
			return c;
		});
		Region(Tiles.SUELO_COMP, 1, (x, y) => {
			var c = V(Hex("b9cbbf"), N(x, y, 7) * 0.04f);
			if (x == 0 || y == 0) c = Hex("98ad9f");
			if (x == 15 || y == 15) c = Hex("cbdccf");
			return c;
		});
		Region(Tiles.SUELO_COMP2, 1, (x, y) => {
			var c = (x / 8 + y / 8) % 2 == 0 ? Hex("b9cbbf") : Hex("a3baa9");
			c = V(c, N(x, y, 8) * 0.04f);
			if (x % 8 == 0 || y % 8 == 0) c = Hex("90a596");
			return c;
		});
		Region(Tiles.SUELO_AUD, 1, (x, y) => {
			//alfombra roja del auditorio
			var c = V(Hex("8e2632"), N(x, y, 9) * 0.05f);
			if ((x + 2 * y) % 8 == 0) c = Hex("a43440");
			if (((x + 4) % 16 == 0 && (y + 4) % 8 == 0)) c = Hex("e0b030");
			return c;
		});
		Region(Tiles.SUELO_AUD2, 1, (x, y) => Madera(x, y, Hex("8a5a34"), 10));
		Region(Tiles.ACERA, 1, (x, y) => {
			//acera de losas grises claras
			var c = V(Hex("d6d7d2"), N(x, y, 11) * 0.04f);
			if (x == 0 || y == 0 || x == 8) c = Hex("b4b6b0");
			if (Ruido(x, y, 12) > 0.95f) c = Hex("c6c8c2");
			return c;
		});
		Color Cesped(int x, int y, int s) {
			float n = Ruido(x, y, s);
			var c = Hex("4c9a3c");
			if (n > 0.78f) c = Hex("5fb04a");
			else if (n < 0.18f) c = Hex("3f8634");
			if (Ruido(x, y + 1, s) > 0.88f) c = Hex("6cc056");
			return c;
		}
		Region(Tiles.CESPED, 1, (x, y) => Cesped(x, y, 13));
		Region(Tiles.ADOQUIN, 1, (x, y) => {
			//plaza de adoquines de concreto gris, con una losa más oscura de vez en cuando
			bool oscura = ((x / 8) + (y / 8)) % 2 == 0;
			var c = V(oscura ? Hex("c2c3be") : Hex("cfd0cb"), N(x, y, 14) * 0.04f);
			if (x % 8 == 0 || y % 8 == 0) c = Hex("a6a8a2");
			if (x % 8 == 1 && y % 8 != 0) c = Cla(c, 0.06f);
			return c;
		});
		Region(Tiles.CESPED2, 1, (x, y) => {
			var c = Cesped(x, y, 15);
			if ((x == 4 && y == 11) || (x == 12 && y == 3)) c = Hex("ffe14d");
			if ((x == 10 && y == 12) || (x == 3 && y == 4)) c = Hex("ff7aa8");
			return c;
		});
		Region(Tiles.PASILLO, 1, (x, y) => {
			//granito blanco con motas, juntas cada baldosa
			var c = V(Hex("e6e2d6"), N(x, y, 16) * 0.03f);
			float n = Ruido(x, y, 17);
			if (n > 0.9f) c = Hex("b8b4a8");
			else if (n < 0.05f) c = Hex("7aa88a");
			if (x == 0 || y == 0) c = Hex("c8c4b8");
			return c;
		});
		Region(Tiles.UMBRAL, 1, (x, y) => {
			var c = V(Hex("8a909c"), N(x, y, 18) * 0.03f);
			if (y == 0 || y == 15 || x == 0 || x == 15) c = Hex("6a707c");
			if ((x + y) % 6 == 0) c = Hex("9aa0ac");
			return c;
		});

		// ---- Paredes (filas 2 y 3): 16 x 32, y = 0 al pie de la pared
		Color Zocalo(int y, Color c) => y <= 1 ? Osc(c, 0.55f) : y == 2 ? Osc(c, 0.75f) : Color.clear;
		Region(Tiles.PARED_LAB, 2, (x, y) => {
			var z = Zocalo(y, Hex("4a3a70")); if (z.a > 0) return z;
			if (y <= 13) return x % 8 == 0 ? Hex("7a68aa") : V(Hex("8a76bc"), N(x, y, 20) * 0.03f);
			if (y <= 15) return Hex("5a3e9a");
			if (y >= 30) return Hex("d0cce0");
			return V(Hex("e8e6f0"), N(x, y, 21) * 0.02f);
		});
		Region(Tiles.PARED_BIB, 2, (x, y) => {
			var z = Zocalo(y, Hex("4a2a14")); if (z.a > 0) return z;
			if (y <= 14) { var c = V(Hex("7a4e2c"), N(x, y / 3, 22) * 0.05f); if (x % 8 == 0) c = Hex("5a361c"); if (x % 8 == 4 && y > 4 && y < 12) c = Hex("8a5e3a"); return c; }
			if (y <= 16) return Hex("4a2a14");
			if (y >= 30) return Hex("cfc0a0");
			return V(Hex("e8dcc0"), N(x, y, 23) * 0.02f);
		});
		Region(Tiles.PARED_RED, 2, (x, y) => {
			var z = Zocalo(y, Hex("2a3040")); if (z.a > 0) return z;
			if (y >= 19 && y <= 22) {
				if (y == 19 || y == 22) return Hex("23283a");
				string[] cables = { "4fb6ff", "ffd34d", "40ff70", "ff6a5a" };
				return Hex(cables[(x / 4 + y) % 4]);
			}
			var c = y < 19 ? V(Hex("4c5a78"), N(x, y, 24) * 0.03f) : V(Hex("6a7896"), N(x, y, 25) * 0.03f);
			if (y < 19 && (x == 0 || x == 15)) c = Hex("3e4a66");
			if (y == 12 && x % 4 == 1) c = Hex("40ff70");
			return c;
		});
		Region(Tiles.PARED_COMP, 2, (x, y) => {
			var z = Zocalo(y, Hex("1f6a38")); if (z.a > 0) return z;
			if (y >= 10 && y <= 13) return y == 10 || y == 13 ? Hex("1f7a3a") : Hex("2fa84f");
			if (y >= 30) return Hex("d0d6cc");
			return V(Hex("eceee8"), N(x, y, 26) * 0.02f);
		});
		Region(Tiles.PARED_AUD, 2, (x, y) => {
			var z = Zocalo(y, Hex("2a1008")); if (z.a > 0) return z;
			if (y <= 11) { var c = V(Hex("5a3020"), N(x, y, 27) * 0.04f); if (x % 8 == 0) c = Hex("3a1e12"); return c; }
			if (y == 12) return Hex("e0b030");
			var v = Hex("7a1e28");
			return V(x % 4 == 0 ? Osc(v, 0.75f) : x % 4 == 2 ? Cla(v, 0.1f) : v, N(x, y, 28) * 0.02f);
		});
		Region(Tiles.PARED_CAMPUS, 2, (x, y) => {
			//fachada blanca con franjas verdes y ventanas (edificios de UTESA)
			var z = Zocalo(y, Hex("8a8a84")); if (z.a > 0) return z;
			if ((y >= 5 && y <= 7) || (y >= 26 && y <= 28)) return y == 5 || y == 26 ? Hex("1f7a3a") : Hex("2fa84f");
			if (x >= 3 && x <= 12 && y >= 11 && y <= 22) {
				if (x == 3 || x == 12 || y == 11 || y == 22) return Hex("c8c8c0");
				if (x == 7 || x == 8) return Hex("d8d8d0");
				var vidrio = y > 18 ? Hex("3f6c78") : Hex("2c4f5a");
				if (x - y % 10 == 0) vidrio = Hex("8fbccc");
				return vidrio;
			}
			if (y == 9) return Hex("f2c230");
			return V(Hex("f2f2ec"), N(x, y, 29) * 0.02f);
		});
		Region(Tiles.PARED_PASILLO, 2, (x, y) => {
			var z = Zocalo(y, Hex("6a6a64")); if (z.a > 0) return z;
			if (y >= 8 && y <= 10) return y == 8 ? Hex("1f7a3a") : Hex("2fa84f");
			if (y >= 30) return Hex("d8d8d0");
			return V(Hex("efefea"), N(x, y, 30) * 0.02f);
		});
		Region(Tiles.PARED_CAMPUS2, 2, (x, y) => {
			//muro bajo del jardín: bloques blancos con remate verde
			if (y <= 1) return Hex("7a7a74");
			if (y <= 4) return x % 8 == 0 ? Hex("d0d0c8") : V(Hex("ecece4"), N(x, y, 31) * 0.02f);
			if (y <= 6) return Hex("2fa84f");
			return Cesped(x, y, 32);
		});

		// ---- Tapas de pared (fila 4)
		Color Tapa(int x, int y, Color c, int s) {
			var r = V(c, N(x, y, s) * 0.03f);
			if (x == 0 || y == 15) r = Cla(c, 0.12f);
			return r;
		}
		Region(Tiles.TAPA_LAB, 1, (x, y) => Tapa(x, y, Hex("3c3354"), 40));
		Region(Tiles.TAPA_BIB, 1, (x, y) => Tapa(x, y, Hex("4a3020"), 41));
		Region(Tiles.TAPA_RED, 1, (x, y) => Tapa(x, y, Hex("2c3348"), 42));
		Region(Tiles.TAPA_COMP, 1, (x, y) => Tapa(x, y, Hex("2f5a3c"), 43));
		Region(Tiles.TAPA_AUD, 1, (x, y) => Tapa(x, y, Hex("3a1418"), 44));
		Region(Tiles.TAPA_CAMPUS, 1, (x, y) => {
			var c = V(Hex("cfd2cc"), N(x, y, 45) * 0.04f);
			if (x % 8 == 0 || y % 8 == 0) c = Hex("b8bab4");
			return c;
		});
		Region(Tiles.TAPA_PASILLO, 1, (x, y) => Tapa(x, y, Hex("6a7068"), 46));

		// ---- Muebles: tapa (fila 5) y lado (filas 6 y 7, 16 px = 1 unidad de alto)
		void Mueble(int tile, Func<int, int, Color> tapa, Func<int, int, Color> lado) {
			Region(tile, 1, tapa);
			Region(tile + Tiles.LADO, 2, lado);
		}
		Mueble(Tiles.ESCRITORIO,
			(x, y) => { var c = V(Hex("d6cfbf"), N(x, y, 50) * 0.03f); if (y == 0 || y == 15) c = Hex("b0a898"); if (y >= 3 && y <= 6 && x >= 3 && x <= 12) c = (x + y) % 2 == 0 ? Hex("3a3d48") : Hex("4a4e5a"); return c; },
			(x, y) => {
				if (y >= 10) return y == 11 ? Hex("e0d8c8") : Hex("b8b0a0");
				if (x <= 1 || x >= 14) return Hex("5a5a62");
				if (y >= 4) return Hex("a49c8c");
				return Hex("2a2a30");
			});
		Mueble(Tiles.ESTANTE,
			(x, y) => { var c = V(Hex("6a4426"), N(x, y, 51) * 0.04f); if (x == 0 || x == 15) c = Hex("4a2c14"); return c; },
			(x, y) => {
				if (x == 0 || x == 15 || y <= 1) return Hex("4a2c14");
				if (y % 7 == 0) return Hex("5a3a1c");
				string[] lomos = { "c0282d", "2a5bd8", "2fa84f", "e0b030", "7b3fc4", "e06a2a", "f0f0e8" };
				int estante = y / 7;
				int k = (x / 2 + estante * 3) % lomos.Length;
				var c = Hex(lomos[k]);
				if (x % 2 == 0) c = Osc(c, 0.8f);
				if (y % 7 == 6 && (x + estante) % 3 == 0) return Hex("2a1a0c");
				if (y % 7 == 3) c = Cla(c, 0.25f);
				return c;
			});
		Mueble(Tiles.RACK,
			(x, y) => { var c = Hex("2a2d36"); if (x % 3 == 1 && y > 2 && y < 13) c = Hex("1a1c22"); if (x == 0 || y == 0 || x == 15 || y == 15) c = Hex("3a3e4a"); return c; },
			(x, y) => {
				if (x == 0 || x == 15 || y <= 1) return Hex("3a3e4a");
				if (y % 4 == 0) return Hex("1a1c22");
				var c = Hex("2a2d36");
				if (y % 4 == 2 && x >= 10 && x <= 13 && x % 2 == 0) c = (x + y) % 3 == 0 ? Hex("ffb030") : Hex("40ff70");
				if (y % 4 == 2 && x >= 2 && x <= 7) c = Hex("4a4e5a");
				return c;
			});
		Mueble(Tiles.SERVIDOR,
			(x, y) => { var c = Hex("3a4050"); if (x == 0 || y == 0 || x == 15 || y == 15) c = Hex("4a5266"); if ((x + y) % 4 == 0 && x > 2 && x < 13) c = Hex("2a3040"); return c; },
			(x, y) => {
				if (x == 0 || x == 15 || y <= 1) return Hex("4a5266");
				if (x <= 2 || x >= 13) return Hex("3a4050");
				var c = Hex("1e2a3e");
				if (y % 5 == 0) c = Hex("2e3a50");
				if (y % 5 == 2 && x % 3 == 0) c = (x + y) % 2 == 0 ? Hex("4fb6ff") : Hex("40ff70");
				return c;
			});
		Mueble(Tiles.BANCO,
			//banco verde con patas de concreto
			(x, y) => { var c = V(Hex("2f9a4f"), N(x, y, 52) * 0.04f); if (y % 4 == 0) c = Hex("1f6a38"); return c; },
			(x, y) => {
				if (y >= 5) return y == 7 ? Hex("4fc06a") : Hex("2f9a4f");
				if (x <= 2 || x >= 13) return Hex("c8c4b8");
				return HUECO;
			});
		Mueble(Tiles.JARDINERA,
			(x, y) => {
				if (x <= 1 || x >= 14 || y <= 1 || y >= 14) return Hex("c8c4b8");
				var c = Cesped(x, y, 53);
				if (Ruido(x, y, 54) > 0.8f) c = Hex("6a4a2a");
				return c;
			},
			(x, y) => {
				if (y >= 6) return Hex("2fa84f");
				var c = V(Hex("d0ccc0"), N(x, y, 55) * 0.03f);
				if (x == 0 || y == 0) c = Hex("a8a498");
				return c;
			});
		Mueble(Tiles.COLUMNA,
			(x, y) => { var c = V(Hex("e8e8e0"), N(x, y, 56) * 0.02f); if (x == 0 || y == 0 || x == 15 || y == 15) c = Hex("c8c8c0"); return c; },
			(x, y) => {
				if (y <= 2) return Hex("8a8a84");
				if ((y >= 4 && y <= 5) || (y >= 28 && y <= 29)) return Hex("2fa84f");
				var c = V(Hex("f0f0ea"), N(x, y, 57) * 0.02f);
				if (x == 0) c = Hex("d8d8d0");
				if (x == 15) c = Hex("c8c8c0");
				return c;
			});
		Mueble(Tiles.MESA,
			(x, y) => { var c = V(Hex("e2dac8"), N(x, y, 58) * 0.03f); if (y == 0 || y == 15 || x == 0 || x == 15) c = Hex("c0b8a6"); return c; },
			(x, y) => {
				if (y >= 9) return y == 10 ? Hex("ece4d2") : Hex("c0b8a6");
				if (x <= 1 || x >= 14) return Hex("6a6a72");
				return HUECO;
			});
		Mueble(Tiles.ESCENARIO,
			(x, y) => Madera(x, y, Hex("8a5a34"), 59),
			(x, y) => { var c = V(Hex("4a2a18"), N(x, y, 60) * 0.03f); if (x % 4 == 0) c = Hex("3a1e10"); if (y >= 14) c = Hex("e0b030"); return c; });
		Mueble(Tiles.CAJA_CABLES,
			(x, y) => {
				var c = Hex("4a4a52");
				if (x == 0 || y == 0 || x == 15 || y == 15) c = Hex("ffd34d");
				if ((x == 5 || x == 10) && y > 2 && y < 13) c = x == 5 ? Hex("4fb6ff") : Hex("ff6a5a");
				return c;
			},
			(x, y) => {
				if (y >= 8) return (x / 2) % 2 == 0 ? Hex("ffd34d") : Hex("1a1a1a");
				var c = Hex("5a5a62");
				if (y == 3 && x % 4 == 1) c = Hex("40ff70");
				return c;
			});
		Mueble(Tiles.MOSTRADOR,
			(x, y) => {
				//mesa del jurado con mantel verde y ribete dorado
				var c = V(Hex("2f7a4a"), N(x, y, 61) * 0.03f);
				if (y <= 1) c = Hex("e0b030");
				if (y >= 6 && y <= 9 && x >= 5 && x <= 10) c = Hex("f4f4f0");
				return c;
			},
			(x, y) => {
				if (y >= 11) return Hex("e0b030");
				if (y == 10) return Hex("1f5a34");
				var c = V(Hex("2f7a4a"), N(x, y, 62) * 0.03f);
				if (x % 5 == 0) c = Hex("27683e");
				return c;
			});
		Mueble(Tiles.BUTACA,
			(x, y) => {
				var c = Hex("a02a34");
				if (y >= 11) c = Hex("7a1e28");
				if (x <= 1 || x >= 14) c = Hex("3a3a40");
				return c;
			},
			(x, y) => {
				if (y >= 6 && y <= 9) return x <= 1 || x >= 14 ? Hex("3a3a40") : Hex("b8323e");
				if (y < 6) return x <= 2 || x >= 13 ? Hex("2a2a30") : Hex("7a1e28");
				return HUECO;
			});

		const string ruta = "Assets/Texturas/Atlas.png";
		Directory.CreateDirectory("Assets/Texturas");
		var tex = l.Tex();
		File.WriteAllBytes(ruta, tex.EncodeToPNG());
		UnityEngine.Object.DestroyImmediate(tex);
		AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
		var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
		imp.textureType = TextureImporterType.Default;
		imp.filterMode = FilterMode.Point;
		imp.mipmapEnabled = false;
		imp.wrapMode = TextureWrapMode.Clamp;
		imp.textureCompression = TextureImporterCompression.Uncompressed;
		imp.alphaIsTransparency = false;
		imp.npotScale = TextureImporterNPOTScale.None;
		imp.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
	}
}
