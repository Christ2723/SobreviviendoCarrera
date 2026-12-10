using System.Collections.Generic;
using UnityEngine;

//Fuente de pixel art propia (letras de 7 píxeles de alto, con tildes, ñ y signos de apertura).
//La textura se dibuja en tiempo de ejecución a partir de estas definiciones.
public static class FuentePixel {

	public const int ALTO = 11;       //2 filas para tildes de mayúsculas + 7 de letra + 2 de descendentes
	public const int ESPACIADO = 1;

	public struct Glifo {
		public Rect uv;
		public int ancho;
		public int x, y;     //posición en píxeles dentro de la textura
	}

	static Texture2D textura;
	static Dictionary<char, Glifo> glifos;

	public static Texture2D Textura {
		get {
			if (textura == null) Construir();
			return textura;
		}
	}

	public static bool Tiene(char c) {
		if (glifos == null) Construir();
		return glifos.ContainsKey(c);
	}

	public static Glifo De(char c) {
		if (glifos == null) Construir();
		if (glifos.TryGetValue(c, out var g)) return g;
		return glifos['?'];
	}

	public static int AnchoCaracter(char c) => c == ' ' ? 3 : De(c).ancho;

	public static int AnchoTexto(string s) {
		int w = 0, max = 0;
		foreach (char c in s) {
			if (c == '\n') { max = Mathf.Max(max, w); w = 0; continue; }
			w += AnchoCaracter(c) + ESPACIADO;
		}
		return Mathf.Max(max, w) - (s.Length > 0 ? ESPACIADO : 0);
	}

	// Filas desde la parte alta de la letra (7 filas) y, si hace falta, 2 filas de descendentes.
	static readonly Dictionary<char, string> defs = new Dictionary<char, string> {
		{'A', ".###./#...#/#...#/#####/#...#/#...#/#...#"},
		{'B', "####./#...#/#...#/####./#...#/#...#/####."},
		{'C', ".###./#...#/#..../#..../#..../#...#/.###."},
		{'D', "####./#...#/#...#/#...#/#...#/#...#/####."},
		{'E', "#####/#..../#..../####./#..../#..../#####"},
		{'F', "#####/#..../#..../####./#..../#..../#...."},
		{'G', ".###./#...#/#..../#.###/#...#/#...#/.####"},
		{'H', "#...#/#...#/#...#/#####/#...#/#...#/#...#"},
		{'I', "###/.#./.#./.#./.#./.#./###"},
		{'J', "..###/...#./...#./...#./#..#./#..#./.##.."},
		{'K', "#...#/#..#./#.#../##.../#.#../#..#./#...#"},
		{'L', "#..../#..../#..../#..../#..../#..../#####"},
		{'M', "#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#"},
		{'N', "#...#/##..#/#.#.#/#..##/#...#/#...#/#...#"},
		{'O', ".###./#...#/#...#/#...#/#...#/#...#/.###."},
		{'P', "####./#...#/#...#/####./#..../#..../#...."},
		{'Q', ".###./#...#/#...#/#...#/#.#.#/#..#./.##.#"},
		{'R', "####./#...#/#...#/####./#.#../#..#./#...#"},
		{'S', ".####/#..../#..../.###./....#/....#/####."},
		{'T', "#####/..#../..#../..#../..#../..#../..#.."},
		{'U', "#...#/#...#/#...#/#...#/#...#/#...#/.###."},
		{'V', "#...#/#...#/#...#/#...#/#...#/.#.#./..#.."},
		{'W', "#...#/#...#/#...#/#.#.#/#.#.#/#.#.#/.#.#."},
		{'X', "#...#/#...#/.#.#./..#../.#.#./#...#/#...#"},
		{'Y', "#...#/#...#/.#.#./..#../..#../..#../..#.."},
		{'Z', "#####/....#/...#./..#../.#.../#..../#####"},

		{'a', "...../...../.###./....#/.####/#...#/.####"},
		{'b', "#..../#..../####./#...#/#...#/#...#/####."},
		{'c', "..../..../.###/#.../#.../#.../.###"},
		{'d', "....#/....#/.####/#...#/#...#/#...#/.####"},
		{'e', "...../...../.###./#...#/#####/#..../.###."},
		{'f', "..##/.#../.#../###./.#../.#../.#.."},
		{'g', "...../...../.####/#...#/#...#/#...#/.####/....#/.###."},
		{'h', "#..../#..../####./#...#/#...#/#...#/#...#"},
		{'i', "#/./#/#/#/#/#"},
		{'j', "..#/.../..#/..#/..#/..#/..#/#.#/.#."},
		{'k', "#.../#.../#..#/#.#./##../#.#./#..#"},
		{'l', "#./#./#./#./#./#./.#"},
		{'m', "...../...../##.#./#.#.#/#.#.#/#.#.#/#.#.#"},
		{'n', "..../..../###./#..#/#..#/#..#/#..#"},
		{'o', "..../..../.##./#..#/#..#/#..#/.##."},
		{'p', "..../..../###./#..#/#..#/#..#/###./#.../#..."},
		{'q', "..../..../.###/#..#/#..#/#..#/.###/...#/...#"},
		{'r', "..../..../#.##/##../#.../#.../#..."},
		{'s', "..../..../.###/#.../.##./...#/###."},
		{'t', ".#../.#../###./.#../.#../.#../..##"},
		{'u', "..../..../#..#/#..#/#..#/#..#/.###"},
		{'v', "...../...../#...#/#...#/#...#/.#.#./..#.."},
		{'w', "...../...../#...#/#...#/#.#.#/#.#.#/.#.#."},
		{'x', "..../..../#..#/#..#/.##./#..#/#..#"},
		{'y', "..../..../#..#/#..#/#..#/#..#/.###/...#/.##."},
		{'z', "..../..../####/...#/.##./#.../####"},

		{'0', ".###./#...#/#..##/#.#.#/##..#/#...#/.###."},
		{'1', "..#../.##../..#../..#../..#../..#../.###."},
		{'2', ".###./#...#/....#/...#./..#../.#.../#####"},
		{'3', "####./....#/....#/.###./....#/....#/####."},
		{'4', "...#./..##./.#.#./#..#./#####/...#./...#."},
		{'5', "#####/#..../####./....#/....#/#...#/.###."},
		{'6', ".###./#..../#..../####./#...#/#...#/.###."},
		{'7', "#####/....#/...#./..#../.#.../.#.../.#..."},
		{'8', ".###./#...#/#...#/.###./#...#/#...#/.###."},
		{'9', ".###./#...#/#...#/.####/....#/....#/.###."},

		{'.', "././././././#"},
		{',', "././././././#/#"},
		{':', "./././#/././#"},
		{';', "./././#/././#/#"},
		{'!', "#/#/#/#/#/./#"},
		{'¡', "#/./#/#/#/#/#"},
		{'?', ".###./#...#/....#/...#./..#../...../..#.."},
		{'¿', "..#../...../..#../.#.../#..../#...#/.###."},
		{'-', "..../..../..../####/..../..../...."},
		{'+', "...../..#../..#../#####/..#../..#../....."},
		{'/', "....#/...#./...#./..#../.#.../.#.../#...."},
		{'(', ".#/#./#./#./#./#./.#"},
		{')', "#./.#/.#/.#/.#/.#/#."},
		{'{', "..##/.#../.#../#.../.#../.#../..##"},
		{'}', "##../..#./..#./...#/..#./..#./##.."},
		{'[', "##/#./#./#./#./#./##"},
		{']', "##/.#/.#/.#/.#/.#/##"},
		{'<', "...#/..#./.#../#.../.#../..#./...#"},
		{'>', "#.../.#../..#./...#/..#./.#../#..."},
		{'=', "..../..../####/..../####/..../...."},
		{'%', "##..#/##.#./...#./..#../.#.../.#.##/#..##"},
		{'#', ".#.#./#####/.#.#./.#.#./.#.#./#####/.#.#."},
		{'*', "...../#.#.#/.###./#####/.###./#.#.#/....."},
		{'_', "..../..../..../..../..../..../####"},
		{'\'', "#/#/././././."},
		{'"', "#.#/#.#/.../.../.../.../..."},
		{'|', "#/#/#/#/#/#/#"},
		{'·', "./././#/././."},
		{'×', "...../...../#...#/.#.#./..#../.#.#./#...#"},
		{'→', "...../..#../...#./#####/...#./..#../....."},
		{'←', "...../..#../.#.../#####/.#.../..#../....."},
		{'&', ".##../#..#./#.#../.#.../#.#.#/#..#./.##.#"},
		{'$', "..#../.####/#.#../.###./..#.#/####./..#.."},
		{'✓', "....#/....#/...#./#..#./.##../.#.../....."},
		{'■', "...../#####/#####/#####/#####/#####/....."},
		{'□', "...../#####/#...#/#...#/#...#/#####/....."},
		{'♥', "...../.#.#./#####/#####/.###./..#../....."},
		{'•', "./././#/././."},
		{'…', "...../...../...../...../...../...../#.#.#"},
		{'º', ".#./#.#/.#./.../.../.../..."},
	};

	static string[] Filas(string def) => def.Split('/');

	static void Construir() {
		var lista = new List<(char, string[], string[])>(); //caracter, filas de letra, filas de tilde (2)
		foreach (var kv in defs) lista.Add((kv.Key, Filas(kv.Value), null));

		//Vocales con tilde, diéresis y eñes
		void Compuesta(char c, char baseC, string tipo) {
			var filas = (string[])Filas(defs[baseC]).Clone();
			int w = filas[0].Length;
			bool mayus = char.IsUpper(baseC);
			string f0 = new string('.', w), f1 = new string('.', w);
			char[] a0 = f0.ToCharArray(), a1 = f1.ToCharArray();
			int cx = w / 2;
			if (tipo == "aguda") { a0[Mathf.Min(w - 1, cx + 1)] = '#'; a1[cx] = '#'; }
			else if (tipo == "dieresis") { a1[w >= 5 ? 1 : 0] = '#'; a1[w >= 5 ? w - 2 : w - 1] = '#'; }
			else if (tipo == "tilde") {
				if (w >= 5) { a0 = ".##.#".ToCharArray(); a1 = "#..#.".ToCharArray(); }
				else { a0 = ".#.#".ToCharArray(); a1 = "#.#.".ToCharArray(); }
			}
			string s0 = new string(a0), s1 = new string(a1);
			if (mayus) {
				lista.Add((c, filas, new[] { s0, s1 }));
			} else {
				filas[0] = s0;
				filas[1] = s1;
				lista.Add((c, filas, null));
			}
		}
		Compuesta('á', 'a', "aguda"); Compuesta('é', 'e', "aguda"); Compuesta('ó', 'o', "aguda"); Compuesta('ú', 'u', "aguda");
		Compuesta('Á', 'A', "aguda"); Compuesta('É', 'E', "aguda"); Compuesta('Í', 'I', "aguda"); Compuesta('Ó', 'O', "aguda");
		Compuesta('Ú', 'U', "aguda"); Compuesta('ü', 'u', "dieresis"); Compuesta('Ü', 'U', "dieresis");
		Compuesta('ñ', 'n', "tilde"); Compuesta('Ñ', 'N', "tilde");
		lista.Add(('í', Filas(".#/#./.#/.#/.#/.#/.#"), null));

		const int ANCHO_TEX = 256;
		int x = 1, y = 1;
		var colocados = new List<(char, int, int, string[], string[])>();
		foreach (var (c, filas, tilde) in lista) {
			int w = filas[0].Length;
			if (x + w + 1 > ANCHO_TEX) { x = 1; y += ALTO + 1; }
			colocados.Add((c, x, y, filas, tilde));
			x += w + 1;
		}
		int altoTex = Mathf.NextPowerOfTwo(y + ALTO + 1);
		textura = new Texture2D(ANCHO_TEX, altoTex, TextureFormat.RGBA32, false) {
			filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "FuentePixel", hideFlags = HideFlags.DontSave
		};
		var px = new Color32[ANCHO_TEX * altoTex];
		var blanco = new Color32(255, 255, 255, 255);
		glifos = new Dictionary<char, Glifo>();
		foreach (var (c, gx, gy, filas, tilde) in colocados) {
			int w = filas[0].Length;
			//fila 0 de la celda = arriba; en la textura y crece hacia arriba
			void Poner(int fila, string s) {
				for (int i = 0; i < w && i < s.Length; i++) {
					if (s[i] != '#') continue;
					int ty = gy + (ALTO - 1 - fila);
					px[ty * ANCHO_TEX + gx + i] = blanco;
				}
			}
			for (int f = 0; f < filas.Length; f++) Poner(2 + f, filas[f]);
			if (tilde != null) { Poner(0, tilde[0]); Poner(1, tilde[1]); }
			glifos[c] = new Glifo {
				ancho = w, x = gx, y = gy,
				uv = new Rect(gx / (float)ANCHO_TEX, gy / (float)altoTex, w / (float)ANCHO_TEX, ALTO / (float)altoTex)
			};
		}
		textura.SetPixels32(px);
		textura.Apply(false, false);
	}

	// ------------------------------------------------ Texto con colores: <#rrggbb>texto</>

	public struct Car {
		public char c;
		public Color color;
	}

	public static List<Car> Analizar(string s, Color baseColor) {
		var r = new List<Car>(s.Length);
		var pila = new Stack<Color>();
		Color actual = baseColor;
		for (int i = 0; i < s.Length; i++) {
			if (s[i] == '<') {
				if (i + 1 < s.Length && s[i + 1] == '#') {
					int fin = s.IndexOf('>', i);
					if (fin > 0 && ColorUtility.TryParseHtmlString(s.Substring(i + 1, fin - i - 1), out var col)) {
						pila.Push(actual);
						actual = new Color(col.r, col.g, col.b, baseColor.a);
						i = fin;
						continue;
					}
				} else if (i + 2 < s.Length && s[i + 1] == '/' && s[i + 2] == '>') {
					actual = pila.Count > 0 ? pila.Pop() : baseColor;
					i += 2;
					continue;
				}
			}
			r.Add(new Car { c = s[i], color = actual });
		}
		return r;
	}

	//Corta el texto en líneas que caben en "anchoMax" píxeles de fuente (0 = sin límite)
	public static List<List<Car>> Lineas(List<Car> cars, int anchoMax) {
		var lineas = new List<List<Car>>();
		var linea = new List<Car>();
		int anchoLinea = 0;
		int i = 0;
		while (i < cars.Count) {
			if (cars[i].c == '\n') {
				lineas.Add(linea);
				linea = new List<Car>();
				anchoLinea = 0;
				i++;
				continue;
			}
			//siguiente palabra (incluye el espacio previo)
			int j = i;
			int anchoPalabra = 0;
			while (j < cars.Count && cars[j].c != '\n' && (j == i || cars[j].c != ' ')) {
				anchoPalabra += AnchoCaracter(cars[j].c) + ESPACIADO;
				j++;
			}
			if (anchoMax > 0 && linea.Count > 0 && anchoLinea + anchoPalabra > anchoMax + ESPACIADO) {
				lineas.Add(linea);
				linea = new List<Car>();
				anchoLinea = 0;
				if (cars[i].c == ' ') { anchoPalabra -= AnchoCaracter(' ') + ESPACIADO; i++; }
			}
			for (int k = i; k < j; k++) linea.Add(cars[k]);
			anchoLinea += anchoPalabra;
			i = j;
		}
		lineas.Add(linea);
		return lineas;
	}

	public static int AnchoLinea(List<Car> linea) {
		int w = 0;
		foreach (var c in linea) w += AnchoCaracter(c.c) + ESPACIADO;
		return Mathf.Max(0, w - ESPACIADO);
	}
}
