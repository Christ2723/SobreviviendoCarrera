using System.Collections.Generic;
using UnityEngine;

//Convierte un Mapa en objetos del mundo: una malla para suelos, paredes y muebles (con el atlas de baldosas),
//objetos de pie (palmeras, monitores, faroles), decoraciones en las paredes y barreras de las puertas.
public class ConstructorMapa {

	public const float ALTO_PARED = 2f, ALTO_FACHADA = 3f, ALTO_BAJO = 0.4f;

	public class Resultado {
		public GameObject raiz;
		public readonly Dictionary<Puerta, List<GameObject>> barreras = new Dictionary<Puerta, List<GameObject>>();
		public readonly List<Vector2> computadoras = new List<Vector2>();
		public readonly List<Vector2> mesaJurado = new List<Vector2>();
		public GameObject letreroSalida;
	}

	readonly Mapa m;
	readonly Biblioteca b;
	readonly System.Random r;
	readonly Malla malla = new Malla();
	Resultado res;

	public ConstructorMapa(Mapa mapa, int semilla) {
		m = mapa;
		b = Biblioteca.I;
		r = new System.Random(semilla);
	}

	public static Resultado Construir(Mapa mapa, int semilla, Transform padre = null) => new ConstructorMapa(mapa, semilla).Hacer(padre);

	Resultado Hacer(Transform padre) {
		res = new Resultado { raiz = new GameObject("Mapa") };
		if (padre != null) res.raiz.transform.SetParent(padre, false);

		for (int y = 0; y < m.alto; y++) for (int x = 0; x < m.ancho; x++) {
			var t = m.c[x, y];
			if (t == Celda.Vacio) continue;
			if (t == Celda.Muro) Pared(x, y);
			else {
				Suelo(x, y);
				if (t == Celda.Mueble) MuebleEn(x, y);
			}
		}

		var go = new GameObject("Geometria");
		go.transform.SetParent(res.raiz.transform, false);
		go.AddComponent<MeshFilter>().sharedMesh = malla.Crear("Nivel");
		var mr = go.AddComponent<MeshRenderer>();
		mr.sharedMaterial = b.matMundo;
		mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		mr.receiveShadows = false;

		DecorarParedes();
		foreach (var s in m.salas) foreach (var p in s.puertas) Barreras(p);
		return res;
	}

	// ------------------------------------------------ Suelo

	void Suelo(int x, int y) {
		var uv = Tiles.UV(m.suelo[x, y]);
		//sombra suave al pie de las paredes
		Color32 V(int vx, int vy) {
			int muros = 0;
			for (int dy = -1; dy <= 0; dy++) for (int dx = -1; dx <= 0; dx++) if (m.En(vx + dx, vy + dy) == Celda.Muro) muros++;
			byte k = (byte)Mathf.Clamp(255 - muros * 34, 150, 255);
			return new Color32(k, k, k, 255);
		}
		malla.Quad(new Vector3(x, 0, y), new Vector3(x, 0, y + 1), new Vector3(x + 1, 0, y + 1), new Vector3(x + 1, 0, y),
			uv, V(x, y), V(x, y + 1), V(x + 1, y + 1), V(x + 1, y));
	}

	// ------------------------------------------------ Paredes

	bool EsPisoVisible(int x, int y) {
		var t = m.En(x, y);
		return t == Celda.Suelo || t == Celda.Mueble || t == Celda.Puerta;
	}

	//Una pared es baja si tapa suelo que está detrás de ella (vista desde la cámara al suroeste)
	public static bool ParedBaja(Mapa m, int x, int y) {
		bool Piso(int px, int py) { var t = m.En(px, py); return t == Celda.Suelo || t == Celda.Mueble || t == Celda.Puerta; }
		return Piso(x + 1, y) || Piso(x, y + 1) || Piso(x + 1, y + 1);
	}

	public float AltoPared(int x, int y) {
		if (m.En(x, y) != Celda.Muro) return 0f;
		if (ParedBaja(m, x, y)) return ALTO_BAJO;
		return m.estilo[x, y] == Estilo.Campus ? ALTO_FACHADA : ALTO_PARED;
	}

	int TexturaPared(int x, int y, bool baja) {
		switch (m.estilo[x, y]) {
			case Estilo.Campus: return baja ? Tiles.PARED_CAMPUS2 : Tiles.PARED_CAMPUS;
			case Estilo.Pasillo: return Tiles.PARED_PASILLO;
		}
		switch (m.zona) {
			case ZonaId.Programacion: return Tiles.PARED_LAB;
			case ZonaId.Biblioteca: return Tiles.PARED_BIB;
			case ZonaId.Redes: return Tiles.PARED_RED;
			case ZonaId.Computos: return Tiles.PARED_COMP;
			default: return Tiles.PARED_AUD;
		}
	}

	int TapaPared(int x, int y) {
		switch (m.estilo[x, y]) {
			case Estilo.Campus: return Tiles.TAPA_CAMPUS;
			case Estilo.Pasillo: return Tiles.TAPA_PASILLO;
		}
		switch (m.zona) {
			case ZonaId.Programacion: return Tiles.TAPA_LAB;
			case ZonaId.Biblioteca: return Tiles.TAPA_BIB;
			case ZonaId.Redes: return Tiles.TAPA_RED;
			case ZonaId.Computos: return Tiles.TAPA_COMP;
			default: return Tiles.TAPA_AUD;
		}
	}

	static readonly Color32 TAPA = new Color32(255, 255, 255, 255);
	static readonly Color32 SUR = new Color32(222, 222, 222, 255);
	static readonly Color32 OESTE = new Color32(186, 186, 190, 255);

	void Pared(int x, int y) {
		float h = AltoPared(x, y);
		bool baja = h <= ALTO_BAJO + 0.01f;
		int lado = TexturaPared(x, y, baja);
		var uvTapa = Tiles.UV(TapaPared(x, y));
		malla.Quad(new Vector3(x, h, y), new Vector3(x, h, y + 1), new Vector3(x + 1, h, y + 1), new Vector3(x + 1, h, y), uvTapa, TAPA);
		//cara sur: visible si la celda de abajo es más baja
		float hs = AltoPared(x, y - 1);
		if (hs < h) CaraSur(x, y, hs, h, lado, SUR);
		float ho = AltoPared(x - 1, y);
		if (ho < h) CaraOeste(x, y, ho, h, lado, OESTE);
	}

	//Las caras laterales usan una región de 1 × 2 baldosas que representa 2 unidades de alto
	void CaraSur(float x, float z, float y0, float y1, int region, Color32 col, float x1 = -1f) {
		if (x1 < 0f) x1 = x + 1f;
		foreach (var (a, bb, uv) in Tramos(region, y0, y1))
			malla.Quad(new Vector3(x, a, z), new Vector3(x, bb, z), new Vector3(x1, bb, z), new Vector3(x1, a, z), uv, col);
	}

	void CaraOeste(float x, float z, float y0, float y1, int region, Color32 col, float z1 = -1f) {
		if (z1 < 0f) z1 = z + 1f;
		foreach (var (a, bb, uv) in Tramos(region, y0, y1))
			malla.Quad(new Vector3(x, a, z1), new Vector3(x, bb, z1), new Vector3(x, bb, z), new Vector3(x, a, z), uv, col);
	}

	//Divide una cara alta en tramos de 2 unidades; los tramos superiores repiten la mitad alta de la textura
	static IEnumerable<(float, float, Rect)> Tramos(int region, float y0, float y1) {
		var uv = Tiles.UV(region, 2);
		float y = y0;
		while (y < y1 - 0.001f) {
			float baseTramo = y < 2f ? 0f : 2f;
			float fin = Mathf.Min(y1, baseTramo + 2f);
			float va = y - baseTramo, vb = fin - baseTramo;
			if (baseTramo >= 2f) { va = 1f + (va * 0.5f); vb = 1f + (vb * 0.5f); }
			var r = new Rect(uv.x, uv.y + uv.height * va / 2f, uv.width, uv.height * (vb - va) / 2f);
			yield return (y, fin, r);
			y = fin;
		}
	}

	// ------------------------------------------------ Muebles

	struct DefMueble {
		public float alto, margen;
		public int tile;
		public DefMueble(float a, float mg, int t) { alto = a; margen = mg; tile = t; }
	}

	static DefMueble Def(char c) {
		switch (c) {
			case 'E': return new DefMueble(0.75f, 0.04f, Tiles.ESCRITORIO);
			case 'S': return new DefMueble(1.8f, 0.04f, Tiles.ESTANTE);
			case 'R': return new DefMueble(1.8f, 0.08f, Tiles.RACK);
			case 'V': return new DefMueble(1.9f, 0.06f, Tiles.SERVIDOR);
			case 'M': return new DefMueble(0.7f, 0.06f, Tiles.MESA);
			case 'K': return new DefMueble(0.55f, 0.14f, Tiles.CAJA_CABLES);
			case 'C': return new DefMueble(2f, 0.16f, Tiles.COLUMNA);
			case 'B': return new DefMueble(0.45f, 0.12f, Tiles.BANCO);
			case 'J': return new DefMueble(0.5f, 0.02f, Tiles.JARDINERA);
			case 'T': return new DefMueble(0.8f, 0.02f, Tiles.MOSTRADOR);
			case 'U': return new DefMueble(0.6f, 0.1f, Tiles.BUTACA);
			case 'N': return new DefMueble(0.75f, 0.1f, Tiles.ESCRITORIO);
			default: return new DefMueble(0f, 0f, -1);
		}
	}

	void MuebleEn(int x, int y) {
		char c = m.mueble[x, y];
		var d = Def(c);
		if (d.tile >= 0) Caja(x, y, d, c);
		var centro = new Vector2(x + 0.5f, y + 0.5f);
		switch (c) {
			case 'E':
				if ((x + y) % 2 == 0 || m.zona != ZonaId.Computos) Objeto(b.monitorMesa, centro + new Vector2(0.05f, 0.1f), d.alto);
				break;
			case 'N':
				Objeto(b.router, centro, d.alto);
				res.computadoras.Add(centro);
				break;
			case 'P': Objeto(b.palmera, centro, 0f); break;
			case 'F': Objeto(b.farol, centro, 0f); break;
			case 'J': if ((x + y) % 2 == 0) Objeto(b.arbusto, centro, d.alto); break;
			case 'Q': Objeto(b.maquinaCafe, centro, 0f); break;
			case 'A': Objeto(b.arbol, centro, 0f); break;
			case 'Z': Objeto(b.zafacon, centro, 0f); break;
			case 'W': Objeto(b.mapaCampus, centro, 0f); break;
			case 'D': Objeto(b.bandera, centro, 0f); break;
			case 'G':
				//carpa de 2 × 2: se dibuja una vez, desde la celda de abajo a la izquierda
				if ((x == 0 || m.mueble[x - 1, y] != 'G') && (y == 0 || m.mueble[x, y - 1] != 'G')) Objeto(b.carpa, centro + new Vector2(0.5f, 0.5f), 0f);
				break;
			case 'T': res.mesaJurado.Add(centro); break;
			case 'L': {
				var go = Objeto(b.letrero, centro, 0f);
				var t = TextoMundo.Crear(go.transform.parent, m.letrero, new Color(0.12f, 0.3f, 0.16f), 1, false);
				t.transform.position = Iso.V3(centro, 1.2f) - new Vector3(Iso.Arriba.x, 0f, Iso.Arriba.y) * 0.05f;
				t.Ajustar(74);
				break;
			}
		}
	}

	void Caja(int x, int y, DefMueble d, char c) {
		float x0 = x + d.margen, x1 = x + 1 - d.margen, z0 = y + d.margen, z1 = y + 1 - d.margen;
		//muebles de varias celdas seguidas se unen sin hueco
		if (m.mueble.GetLength(0) > x + 1 && SeUne(c, x + 1, y)) x1 = x + 1;
		if (x > 0 && SeUne(c, x - 1, y)) x0 = x;
		if (y + 1 < m.alto && SeUne(c, x, y + 1)) z1 = y + 1;
		if (y > 0 && SeUne(c, x, y - 1)) z0 = y;
		float h = d.alto;
		var uvTapa = Tiles.UV(d.tile);
		malla.Quad(new Vector3(x0, h, z0), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0), uvTapa, TAPA);
		int lado = d.tile + Tiles.LADO;
		if (!(y > 0 && SeUne(c, x, y - 1))) CaraSur(x0, z0, 0f, h, lado, SUR, x1);
		if (!(x > 0 && SeUne(c, x - 1, y))) CaraOeste(x0, z0, 0f, h, lado, OESTE, z1);
	}

	bool SeUne(char c, int x, int y) {
		if (!m.Dentro(x, y) || m.c[x, y] != Celda.Mueble || m.mueble[x, y] != c) return false;
		return c == 'E' || c == 'S' || c == 'M' || c == 'T' || c == 'J' || c == 'B' || c == 'U' || c == 'V' || c == 'R';
	}

	GameObject Objeto(Sprite s, Vector2 pos, float altura) {
		var go = new GameObject(s != null ? s.name : "Objeto");
		go.transform.SetParent(res.raiz.transform, false);
		go.transform.position = Iso.V3(pos, altura);
		Iso.DePie(go.transform);
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = s;
		sr.sharedMaterial = b.matSprite;
		return go;
	}

	// ------------------------------------------------ Decoración de paredes (pizarras, ventanas, letreros…)

	void DecorarParedes() {
		var usadas = new HashSet<Vector2Int>();
		for (int y = 0; y < m.alto; y++) for (int x = 0; x < m.ancho; x++) {
			if (m.c[x, y] != Celda.Muro || ParedBaja(m, x, y)) continue;
			//cara sur visible hacia una sala
			if (EsPisoVisible(x, y - 1) && m.sala[x, y - 1] >= 0) Decoracion(x, y, true, usadas);
			else if (EsPisoVisible(x - 1, y) && m.sala[x - 1, y] >= 0) Decoracion(x, y, false, usadas);
		}
	}

	void Decoracion(int x, int y, bool sur, HashSet<Vector2Int> usadas) {
		var estilo = m.estilo[x, y];
		double prob = estilo == Estilo.Campus ? 0.5 : estilo == Estilo.Pasillo ? 0.12 : 0.22;
		if (r.NextDouble() > prob) return;
		var k = new Vector2Int(x, y);
		//no pegar dos decoraciones seguidas
		foreach (var v in new[] { k + Vector2Int.left, k + Vector2Int.right, k + Vector2Int.up, k + Vector2Int.down })
			if (usadas.Contains(v)) return;
		int indice = ElegirDecoracion(estilo);
		if (indice < 0 || b.decoracionPared == null || indice >= b.decoracionPared.Length) return;
		usadas.Add(k);
		var go = new GameObject("Decoracion");
		go.transform.SetParent(res.raiz.transform, false);
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = b.decoracionPared[indice];
		sr.sharedMaterial = b.matSprite;
		float altura = estilo == Estilo.Campus ? 0.55f : 0.5f;
		if (sur) {
			go.transform.position = new Vector3(x + 0.5f, altura, y - 0.02f);
			go.transform.rotation = Quaternion.identity;
		} else {
			go.transform.position = new Vector3(x - 0.02f, altura, y + 0.5f);
			go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
		}
	}

	//0 pizarra, 1 póster de código, 2 ventana, 3 reloj, 4 puerta de aula, 5 tablón, 6 pantalla de red,
	//7 estante de pared, 8 cortina, 9 ventana del campus, 10 letrero UTESA, 11 cronograma
	int ElegirDecoracion(Estilo estilo) {
		int[] opciones;
		if (estilo == Estilo.Campus) opciones = new[] { 9, 9, 9, 10 };
		else if (estilo == Estilo.Pasillo) opciones = new[] { 4, 5, 2, 1 };
		else switch (m.zona) {
			case ZonaId.Programacion: opciones = new[] { 0, 0, 1, 2, 3 }; break;
			case ZonaId.Biblioteca: opciones = new[] { 7, 7, 2, 3, 5 }; break;
			case ZonaId.Redes: opciones = new[] { 6, 6, 0, 2 }; break;
			case ZonaId.Computos: opciones = new[] { 11, 6, 3, 0 }; break;
			default: opciones = new[] { 8, 8, 3 }; break;
		}
		return opciones[r.Next(opciones.Length)];
	}

	// ------------------------------------------------ Barreras de las puertas

	void Barreras(Puerta p) {
		var lista = new List<GameObject>();
		foreach (var celda in p.celdas) {
			var go = new GameObject("Barrera");
			go.transform.SetParent(res.raiz.transform, false);
			var sr = go.AddComponent<SpriteRenderer>();
			sr.sprite = b.barrera;
			sr.sharedMaterial = b.matTransparente;
			sr.color = p.Salida ? new Color(1f, 0.85f, 0.3f, 0.85f) : new Color(1f, 0.3f, 0.3f, 0.85f);
			bool horizontal = p.dir.y != 0;
			go.transform.position = new Vector3(celda.x + 0.5f, 0f, celda.y + 0.5f);
			go.transform.rotation = horizontal ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
			go.SetActive(m.cerrada[celda.x, celda.y]);
			lista.Add(go);
		}
		res.barreras[p] = lista;
		if (p.Salida) {
			var centro = p.celdas[1] + p.dir * 2;
			var go = Objeto(b.flecha, new Vector2(centro.x + 0.5f, centro.y + 0.5f), 0.1f);
			go.name = "LetreroSalida";
			go.SetActive(false);
			res.letreroSalida = go;
		}
	}
}

//Acumula cuadriláteros con UV y color por vértice y crea la malla final
public class Malla {
	readonly List<Vector3> v = new List<Vector3>();
	readonly List<Vector2> uv = new List<Vector2>();
	readonly List<Color32> col = new List<Color32>();
	readonly List<int> tri = new List<int>();

	const float MARGEN_UV = 0.02f / 256f;

	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect r, Color32 color) => Quad(a, b, c, d, r, color, color, color, color);

	//a = abajo-izquierda, b = arriba-izquierda, c = arriba-derecha, d = abajo-derecha (vistos desde el frente)
	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect r, Color32 ca, Color32 cb, Color32 cc, Color32 cd) {
		int i = v.Count;
		v.Add(a); v.Add(b); v.Add(c); v.Add(d);
		float x0 = r.xMin + MARGEN_UV, x1 = r.xMax - MARGEN_UV, y0 = r.yMin + MARGEN_UV, y1 = r.yMax - MARGEN_UV;
		uv.Add(new Vector2(x0, y0)); uv.Add(new Vector2(x0, y1)); uv.Add(new Vector2(x1, y1)); uv.Add(new Vector2(x1, y0));
		col.Add(ca); col.Add(cb); col.Add(cc); col.Add(cd);
		tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
		tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
	}

	public Mesh Crear(string nombre) {
		var mesh = new Mesh { name = nombre };
		if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
		mesh.SetVertices(v);
		mesh.SetUVs(0, uv);
		mesh.SetColors(col);
		mesh.SetTriangles(tri, 0);
		mesh.RecalculateBounds();
		return mesh;
	}
}
