using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

//Hojas de revisión del arte generado (sprites ampliados sin suavizado)
public static class Capturas {

	[MenuItem("Carrera/Hoja de sprites")]
	public static void HojaSprites() {
		Directory.CreateDirectory("Documentacion");
		Hoja("Documentacion/hoja_personajes.png", new[] { "Assets/Sprites/Personajes" }, 4, 12);
		//una hoja por profesor, en el orden de la hoja de referencia
		string[] orden = { "reposo_0", "reposo_2", "caminata_1", "caminata_3", "ataque_principal_0", "ataque_principal_1", "ataque_principal_2", "ataque_principal_3",
			"ataque_secundario_0", "ataque_secundario_1", "ataque_secundario_2", "ataque_secundario_3",
			"especial_0", "especial_1", "especial_2", "especial_3", "especial_4", "especial_5", "dano_0", "dano_1", "derrota_0", "derrota_1", "derrota_2", "sentado" };
		foreach (var p in new[] { "Fausto", "Ivan", "Gioberty", "Santana", "Integrador" })
			Hoja("Documentacion/hoja_profesor_" + p.ToLower() + ".png", orden.Select(n => "Assets/Sprites/Profesores/" + p + "/" + n + ".png").Where(File.Exists).ToList(), 3, 8);
		Hoja("Documentacion/hoja_cosas.png", new[] { "Assets/Sprites/Enemigos", "Assets/Sprites/Efectos", "Assets/Sprites/Objetos", "Assets/Sprites/Decoracion", "Assets/Sprites/Interfaz" }, 3, 16);
		var atlas = Leer("Assets/Texturas/Atlas.png");
		Escribir("Documentacion/atlas.png", Ampliar(atlas, 3));
		Debug.Log("Capturas: hojas listas");
	}

	static Texture2D Leer(string ruta) {
		var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
		t.LoadImage(File.ReadAllBytes(ruta));
		return t;
	}

	static Texture2D Ampliar(Texture2D t, int k) {
		var r = new Texture2D(t.width * k, t.height * k, TextureFormat.RGBA32, false);
		var src = t.GetPixels32();
		var dst = new Color32[r.width * r.height];
		for (int y = 0; y < r.height; y++) for (int x = 0; x < r.width; x++) dst[y * r.width + x] = src[(y / k) * t.width + x / k];
		r.SetPixels32(dst);
		r.Apply();
		return r;
	}

	static void Escribir(string ruta, Texture2D t) => File.WriteAllBytes(ruta, t.EncodeToPNG());

	static void Hoja(string salida, string[] carpetas, int k, int columnas) =>
		Hoja(salida, carpetas.SelectMany(c => Directory.GetFiles(c, "*.png", SearchOption.AllDirectories)).OrderBy(a => a).ToList(), k, columnas);

	static void Hoja(string salida, List<string> archivos, int k, int columnas) {
		var texs = archivos.Select(Leer).ToList();
		int celda = texs.Max(t => Mathf.Max(t.width, t.height)) * k + 8;
		int filas = Mathf.CeilToInt(texs.Count / (float)columnas);
		var hoja = new Texture2D(columnas * celda, filas * celda, TextureFormat.RGBA32, false);
		var px = new Color32[hoja.width * hoja.height];
		for (int y = 0; y < hoja.height; y++) for (int x = 0; x < hoja.width; x++) {
			bool cuadro = ((x / celda) + (y / celda)) % 2 == 0;
			px[y * hoja.width + x] = cuadro ? new Color32(70, 74, 90, 255) : new Color32(82, 86, 104, 255);
		}
		for (int i = 0; i < texs.Count; i++) {
			var t = texs[i];
			int cx = (i % columnas) * celda, cy = (filas - 1 - i / columnas) * celda;
			int ox = cx + (celda - t.width * k) / 2, oy = cy + 4;
			var src = t.GetPixels32();
			for (int y = 0; y < t.height * k; y++) for (int x = 0; x < t.width * k; x++) {
				var c = src[(y / k) * t.width + x / k];
				if (c.a < 10) continue;
				int X = ox + x, Y = oy + y;
				if (X < 0 || Y < 0 || X >= hoja.width || Y >= hoja.height) continue;
				px[Y * hoja.width + X] = c.a > 250 ? c : Color32.Lerp(px[Y * hoja.width + X], c, c.a / 255f);
			}
		}
		hoja.SetPixels32(px);
		hoja.Apply();
		Escribir(salida, hoja);
		Debug.Log("Capturas: " + salida + " (" + texs.Count + " sprites)");
	}
}
