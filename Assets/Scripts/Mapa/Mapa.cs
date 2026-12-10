using System.Collections.Generic;
using UnityEngine;

//Datos de un nivel: una cuadrícula de celdas (1 celda = 1 unidad del mundo) con salas, puertas y muebles.
//La celda (x, y) ocupa en el mundo el cuadrado [x, x+1] × [y, y+1] del plano XZ.

public enum Celda : byte { Vacio = 0, Suelo = 1, Muro = 2, Mueble = 3, Puerta = 4 }

public enum TipoSala { Entrada, Combate, Descanso, Jefe }

public enum Estilo : byte { Zona = 0, Campus = 1, Pasillo = 2 }

public class Puerta {
	public Vector2Int[] celdas;
	public Vector2Int dir;       //hacia afuera de la sala
	public int sala;
	public int vecina = -1;      //-1 = salida del nivel
	public bool Salida => vecina < 0;
}

public class SalaDatos {
	public int indice;
	public TipoSala tipo;
	public RectInt rect;          //incluye las paredes del borde
	public Vector2Int macro;
	public string plantilla = "";
	public readonly List<Puerta> puertas = new List<Puerta>();
	public readonly List<Vector2Int> apariciones = new List<Vector2Int>();
	public Vector2Int especial = new Vector2Int(-1, -1);   //jefe, café o letrero

	public Vector2Int Centro => new Vector2Int(rect.x + rect.width / 2, rect.y + rect.height / 2);
	public Vector2 CentroMundo => new Vector2(Centro.x + 0.5f, Centro.y + 0.5f);

	//¿La celda está dentro del interior de la sala, a "margen" celdas o más del borde?
	public bool Contiene(Vector2Int c, int margen = 1) =>
		c.x >= rect.xMin + margen && c.x < rect.xMax - margen && c.y >= rect.yMin + margen && c.y < rect.yMax - margen;

	public Rect InteriorMundo => new Rect(rect.xMin + 1, rect.yMin + 1, rect.width - 2, rect.height - 2);
}

public class Mapa {

	public readonly int ancho, alto;
	public readonly Celda[,] c;
	public readonly char[,] mueble;
	public readonly byte[,] suelo;
	public readonly Estilo[,] estilo;
	public readonly short[,] sala;
	public readonly bool[,] cerrada;
	public readonly List<SalaDatos> salas = new List<SalaDatos>();
	public ZonaId zona;
	public int nivel;
	public int salaInicio, salaJefe = -1;
	public Vector2Int inicio;
	public Puerta salida;
	public int macroAncho, macroAlto, tamSlot;
	public string letrero = "UTESA";

	public Mapa(int w, int h) {
		ancho = w;
		alto = h;
		c = new Celda[w, h];
		mueble = new char[w, h];
		suelo = new byte[w, h];
		estilo = new Estilo[w, h];
		sala = new short[w, h];
		cerrada = new bool[w, h];
		for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) sala[x, y] = -1;
	}

	public bool Dentro(int x, int y) => x >= 0 && y >= 0 && x < ancho && y < alto;
	public bool Dentro(Vector2Int p) => Dentro(p.x, p.y);

	public Celda En(int x, int y) => Dentro(x, y) ? c[x, y] : Celda.Vacio;

	public bool Transitable(int x, int y) {
		if (!Dentro(x, y)) return false;
		var t = c[x, y];
		return t == Celda.Suelo || (t == Celda.Puerta && !cerrada[x, y]);
	}

	public bool Bloquea(int x, int y) => !Transitable(x, y);

	//Lo que detiene a los proyectiles: paredes, muebles y puertas cerradas
	public bool BloqueaBala(int x, int y) => !Transitable(x, y);

	//Para los ataques en el suelo (pisable, aunque haya muebles bajos)
	public bool EsPiso(int x, int y) {
		var t = En(x, y);
		return t == Celda.Suelo || t == Celda.Puerta || t == Celda.Mueble;
	}

	public static Vector2Int CeldaDe(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
	public static Vector2 CentroDe(Vector2Int c) => new Vector2(c.x + 0.5f, c.y + 0.5f);

	public int SalaEn(Vector2 p) {
		var k = CeldaDe(p);
		return Dentro(k) ? sala[k.x, k.y] : -1;
	}

	// ------------------------------------------------ Colisiones (caja de medio lado "r" contra la cuadrícula)

	public bool Choca(Vector2 p, float r) {
		int x0 = Mathf.FloorToInt(p.x - r), x1 = Mathf.FloorToInt(p.x + r);
		int y0 = Mathf.FloorToInt(p.y - r), y1 = Mathf.FloorToInt(p.y + r);
		for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (Bloquea(x, y)) return true;
		return false;
	}

	public Vector2 Mover(Vector2 p, Vector2 d, float r) {
		int pasos = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.3f));
		Vector2 paso = d / pasos;
		for (int i = 0; i < pasos; i++) {
			if (paso.x != 0f) {
				float nx = p.x + paso.x;
				if (!Choca(new Vector2(nx, p.y), r)) p.x = nx;
				else if (paso.x > 0f) p.x = Mathf.Max(p.x, Mathf.Floor(nx + r) - r - 0.001f);
				else p.x = Mathf.Min(p.x, Mathf.Floor(nx - r) + 1f + r + 0.001f);
			}
			if (paso.y != 0f) {
				float ny = p.y + paso.y;
				if (!Choca(new Vector2(p.x, ny), r)) p.y = ny;
				else if (paso.y > 0f) p.y = Mathf.Max(p.y, Mathf.Floor(ny + r) - r - 0.001f);
				else p.y = Mathf.Min(p.y, Mathf.Floor(ny - r) + 1f + r + 0.001f);
			}
		}
		return p;
	}

	//¿Hay línea de visión libre entre dos puntos?
	public bool Visible(Vector2 a, Vector2 b) {
		float dist = Vector2.Distance(a, b);
		int n = Mathf.CeilToInt(dist / 0.25f);
		for (int i = 1; i < n; i++) {
			var q = Vector2.Lerp(a, b, i / (float)n);
			var k = CeldaDe(q);
			if (BloqueaBala(k.x, k.y)) return false;
		}
		return true;
	}

	// ------------------------------------------------ Caminos

	static readonly Vector2Int[] dirs4 = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
	static readonly Vector2Int[] dirs8 = {
		Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
		new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
	};

	//Distancias (en pasos) desde "origen" dentro de un rectángulo. -1 = inalcanzable.
	public void Distancias(Vector2Int origen, RectInt limite, int[,] dist, bool ignorarPuertas = false) {
		for (int y = limite.yMin; y < limite.yMax; y++) for (int x = limite.xMin; x < limite.xMax; x++) if (Dentro(x, y)) dist[x, y] = -1;
		if (!Dentro(origen)) return;
		var cola = new Queue<Vector2Int>();
		dist[origen.x, origen.y] = 0;
		cola.Enqueue(origen);
		while (cola.Count > 0) {
			var p = cola.Dequeue();
			foreach (var d in dirs4) {
				var q = p + d;
				if (!limite.Contains(q) || !Dentro(q) || dist[q.x, q.y] >= 0) continue;
				bool pasa = ignorarPuertas ? (c[q.x, q.y] == Celda.Suelo || c[q.x, q.y] == Celda.Puerta) : Transitable(q.x, q.y);
				if (!pasa) continue;
				dist[q.x, q.y] = dist[p.x, p.y] + 1;
				cola.Enqueue(q);
			}
		}
	}

	public RectInt Todo => new RectInt(0, 0, ancho, alto);

	//¿Se puede caminar de "a" a "b" (sin contar las puertas cerradas)?
	public bool HayCamino(Vector2Int a, Vector2Int b) {
		var dist = new int[ancho, alto];
		Distancias(a, Todo, dist, true);
		return Dentro(b) && dist[b.x, b.y] >= 0;
	}

	//Paso siguiente hacia el destino según un campo de distancias (8 direcciones sin cortar esquinas)
	public Vector2Int Siguiente(Vector2Int desde, int[,] dist) {
		if (!Dentro(desde) || dist[desde.x, desde.y] < 0) return desde;
		var mejor = desde;
		int mejorD = dist[desde.x, desde.y];
		foreach (var d in dirs8) {
			var q = desde + d;
			if (!Dentro(q) || dist[q.x, q.y] < 0 || dist[q.x, q.y] >= mejorD) continue;
			if (d.x != 0 && d.y != 0 && (Bloquea(desde.x + d.x, desde.y) || Bloquea(desde.x, desde.y + d.y))) continue;
			mejor = q;
			mejorD = dist[q.x, q.y];
		}
		return mejor;
	}

	//Celda transitable libre más cercana a un punto (para colocar cosas)
	public Vector2Int Libre(Vector2Int cerca, int radioMax = 6) {
		if (Transitable(cerca.x, cerca.y)) return cerca;
		for (int r = 1; r <= radioMax; r++) {
			for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) {
				if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
				if (Transitable(cerca.x + dx, cerca.y + dy)) return new Vector2Int(cerca.x + dx, cerca.y + dy);
			}
		}
		return cerca;
	}

	//Firma del mapa (para comprobar que dos intentos generan mapas distintos)
	public string Firma() {
		var sb = new System.Text.StringBuilder();
		sb.Append(zona).Append('|');
		foreach (var s in salas) sb.Append(s.tipo).Append(s.macro).Append(s.plantilla).Append(';');
		int h = 17;
		for (int y = 0; y < alto; y++) for (int x = 0; x < ancho; x++) h = unchecked(h * 31 + (int)c[x, y] * 7 + mueble[x, y]);
		sb.Append(h);
		return sb.ToString();
	}
}
