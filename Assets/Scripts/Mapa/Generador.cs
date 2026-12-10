using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//Generador procedural de niveles. Coloca salas diseñadas a mano sobre una cuadrícula de 4 × 4 "casillas",
//siguiendo un camino aleatorio entrada → salas de combate → sala del jefe, y las une con pasillos.
//El camino se construye sala a sala, así que siempre existe una ruta transitable de la entrada al jefe.
public static class Generador {

	public const int SLOT = 26;
	public const int MACRO = 4;

	public static Mapa Generar(int semilla, int nivel, ZonaId zona) {
		var r = new System.Random(semilla);
		int combates = zona == ZonaId.Auditorio ? 3 : (nivel <= 2 ? 3 : 4);
		int largo = combates + 2;

		var camino = BuscarCamino(r, largo);
		var m = new Mapa(MACRO * SLOT, MACRO * SLOT) {
			zona = zona, nivel = nivel, macroAncho = MACRO, macroAlto = MACRO, tamSlot = SLOT
		};
		m.letrero = Letrero(zona);

		//Plantillas de combate sin repetir dentro del nivel
		var nombres = Plantillas.Combate.Keys.OrderBy(k => r.Next()).ToList();

		for (int i = 0; i < largo; i++) {
			SalaDatos s;
			if (i == 0) {
				s = ColocarCampus(m, r, camino[0], camino[1] - camino[0]);
				m.salaInicio = s.indice;
			} else if (i == largo - 1) {
				s = ColocarPlantilla(m, r, camino[i], TipoSala.Jefe, "Arena", Plantillas.Arenas[zona], false, false);
				m.salaJefe = s.indice;
			} else {
				string n = nombres[(i - 1) % nombres.Count];
				s = ColocarPlantilla(m, r, camino[i], TipoSala.Combate, n, Plantillas.Combate[n], r.Next(2) == 0, r.Next(2) == 0);
			}
		}
		for (int i = 0; i + 1 < largo; i++) Conectar(m, m.salas[i], m.salas[i + 1]);

		//Cafetería opcional pegada a una sala de combate
		var ocupadas = new HashSet<Vector2Int>(camino);
		var candidatas = Enumerable.Range(1, largo - 2).OrderBy(k => r.Next()).ToList();
		foreach (int k in candidatas) {
			var libres = Vecinos(camino[k]).Where(v => !ocupadas.Contains(v)).ToList();
			if (libres.Count == 0) continue;
			var v = libres[r.Next(libres.Count)];
			var descanso = ColocarPlantilla(m, r, v, TipoSala.Descanso, "Cafeteria", Plantillas.Descanso, r.Next(2) == 0, false);
			Conectar(m, m.salas[k], descanso);
			break;
		}

		//Salida del nivel en la sala del jefe (no hace falta en el auditorio: allí termina la carrera)
		var jefe = m.salas[m.salaJefe];
		if (zona != ZonaId.Auditorio) {
			var entrada = camino[largo - 2] - camino[largo - 1];
			var lados = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.left, Vector2Int.down };
			var lado = lados.First(d => d != entrada);
			m.salida = CrearSalida(m, jefe, lado);
		}

		foreach (var s in m.salas) AsegurarConexiones(m, s);

		var ini = m.salas[m.salaInicio];
		m.inicio = ini.especial.x >= 0 ? m.Libre(ini.Centro) : ini.Centro;
		return m;
	}

	//Texto corto para el letrero de la entrada de cada zona
	public static string Letrero(ZonaId z) {
		switch (z) {
			case ZonaId.Programacion: return "PROGRAMACIÓN";
			case ZonaId.Biblioteca: return "BIBLIOTECA";
			case ZonaId.Redes: return "REDES";
			case ZonaId.Computos: return "CÓMPUTOS";
			default: return "AUDITORIO";
		}
	}

	static IEnumerable<Vector2Int> Vecinos(Vector2Int p) {
		foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }) {
			var q = p + d;
			if (q.x >= 0 && q.y >= 0 && q.x < MACRO && q.y < MACRO) yield return q;
		}
	}

	//Camino aleatorio sin repetir casillas. El último paso entra a la sala del jefe desde el sur o el oeste
	//para que el jefe (y la salida) queden al fondo de la pantalla.
	static List<Vector2Int> BuscarCamino(System.Random r, int largo) {
		for (int intento = 0; intento < 200; intento++) {
			var inicio = new Vector2Int(r.Next(MACRO), r.Next(MACRO));
			var camino = new List<Vector2Int> { inicio };
			if (Extender(r, camino, largo)) return camino;
		}
		//Respaldo: una "serpiente" fija que siempre funciona
		var s = new List<Vector2Int>();
		for (int y = 0; y < MACRO && s.Count < largo; y++)
			for (int i = 0; i < MACRO && s.Count < largo; i++) s.Add(new Vector2Int(y % 2 == 0 ? i : MACRO - 1 - i, y));
		return s;
	}

	static bool Extender(System.Random r, List<Vector2Int> camino, int largo) {
		if (camino.Count == largo) {
			var d = camino[largo - 1] - camino[largo - 2];
			return d == Vector2Int.up || d == Vector2Int.right;
		}
		var ultimo = camino[camino.Count - 1];
		foreach (var v in Vecinos(ultimo).OrderBy(_ => r.Next()).ToList()) {
			if (camino.Contains(v)) continue;
			camino.Add(v);
			if (Extender(r, camino, largo)) return true;
			camino.RemoveAt(camino.Count - 1);
		}
		return false;
	}

	// ------------------------------------------------ Colocación de salas

	static RectInt RectEnSlot(Vector2Int macro, int w, int h) =>
		new RectInt(macro.x * SLOT + (SLOT - w) / 2, macro.y * SLOT + (SLOT - h) / 2, w, h);

	public static int SueloZona(ZonaId z, bool variante) {
		switch (z) {
			case ZonaId.Programacion: return variante ? Tiles.SUELO_LAB2 : Tiles.SUELO_LAB;
			case ZonaId.Biblioteca: return variante ? Tiles.SUELO_BIB2 : Tiles.SUELO_BIB;
			case ZonaId.Redes: return variante ? Tiles.SUELO_RED2 : Tiles.SUELO_RED;
			case ZonaId.Computos: return variante ? Tiles.SUELO_COMP2 : Tiles.SUELO_COMP;
			default: return variante ? Tiles.SUELO_AUD2 : Tiles.SUELO_AUD;
		}
	}

	static char MueblePrincipal(ZonaId z) {
		switch (z) {
			case ZonaId.Programacion: return 'E';
			case ZonaId.Biblioteca: return 'S';
			case ZonaId.Redes: return 'R';
			case ZonaId.Computos: return 'V';
			default: return 'U';
		}
	}

	static char MuebleBajo(ZonaId z) {
		switch (z) {
			case ZonaId.Programacion: return 'M';
			case ZonaId.Biblioteca: return 'M';
			case ZonaId.Redes: return 'K';
			case ZonaId.Computos: return 'E';
			default: return 'U';
		}
	}

	static SalaDatos NuevaSala(Mapa m, TipoSala tipo, Vector2Int macro, RectInt rect, string plantilla) {
		var s = new SalaDatos { indice = m.salas.Count, tipo = tipo, macro = macro, rect = rect, plantilla = plantilla };
		m.salas.Add(s);
		return s;
	}

	static SalaDatos ColocarPlantilla(Mapa m, System.Random r, Vector2Int macro, TipoSala tipo, string nombre, string[] filas, bool espejoX, bool espejoY) {
		int h = filas.Length, w = filas[0].Length;
		var rect = RectEnSlot(macro, w, h);
		var s = NuevaSala(m, tipo, macro, rect, nombre + (espejoX ? "X" : "") + (espejoY ? "Y" : ""));
		var z = m.zona;
		for (int fila = 0; fila < h; fila++) {
			for (int col = 0; col < w; col++) {
				int tf = espejoY ? h - 1 - fila : fila;
				int tc = espejoX ? w - 1 - col : col;
				char ch = filas[tf][tc];
				int x = rect.x + col, y = rect.y + (h - 1 - fila);
				m.sala[x, y] = (short)s.indice;
				m.estilo[x, y] = tipo == TipoSala.Descanso ? Estilo.Pasillo : Estilo.Zona;
				m.suelo[x, y] = (byte)SueloZona(z, false);
				if (tipo == TipoSala.Descanso) m.suelo[x, y] = (byte)Tiles.PASILLO;
				switch (ch) {
					case '#': m.c[x, y] = Celda.Muro; break;
					case ',': m.c[x, y] = Celda.Suelo; m.suelo[x, y] = (byte)(tipo == TipoSala.Descanso ? Tiles.UMBRAL : SueloZona(z, true)); break;
					case '_': m.c[x, y] = Celda.Suelo; m.suelo[x, y] = Tiles.SUELO_AUD2; break;
					case 'e': m.c[x, y] = Celda.Suelo; s.apariciones.Add(new Vector2Int(x, y)); break;
					case 'B':
					case 'c': m.c[x, y] = Celda.Suelo; s.especial = new Vector2Int(x, y); break;
					case 'O': Mueble(m, x, y, MueblePrincipal(z)); break;
					case 'o': Mueble(m, x, y, tipo == TipoSala.Descanso ? 'M' : MuebleBajo(z)); break;
					case 'X': Mueble(m, x, y, 'C'); break;
					case 'P': Mueble(m, x, y, 'N'); break;
					case 'T': Mueble(m, x, y, 'T'); m.suelo[x, y] = Tiles.SUELO_AUD2; break;
					case 'm': Mueble(m, x, y, 'Q'); break;
					default: m.c[x, y] = Celda.Suelo; break;
				}
			}
		}
		//Si la plantilla no marca apariciones, cualquier celda libre sirve
		if (tipo == TipoSala.Combate && s.apariciones.Count == 0) {
			for (int i = 0; i < 6; i++) s.apariciones.Add(new Vector2Int(rect.x + 2 + r.Next(w - 4), rect.y + 2 + r.Next(h - 4)));
		}
		return s;
	}

	static void Mueble(Mapa m, int x, int y, char tipo) {
		m.c[x, y] = Celda.Mueble;
		m.mueble[x, y] = tipo;
	}

	//Entrada de cada nivel: una plaza del recinto con edificios blancos de franjas verdes, aceras, jardines,
	//palmeras, bancos, faroles y un letrero. Las piezas se reorganizan en cada partida.
	static SalaDatos ColocarCampus(Mapa m, System.Random r, Vector2Int macro, Vector2Int dirPuerta) {
		const int W = 19, H = 15;
		var rect = RectEnSlot(macro, W, H);
		var s = NuevaSala(m, TipoSala.Entrada, macro, rect, "Campus");
		for (int y = rect.yMin; y < rect.yMax; y++) {
			for (int x = rect.xMin; x < rect.xMax; x++) {
				bool borde = x == rect.xMin || y == rect.yMin || x == rect.xMax - 1 || y == rect.yMax - 1;
				m.sala[x, y] = (short)s.indice;
				m.estilo[x, y] = Estilo.Campus;
				m.c[x, y] = borde ? Celda.Muro : Celda.Suelo;
				m.suelo[x, y] = (byte)(r.NextDouble() < 0.15 ? Tiles.CESPED2 : Tiles.CESPED);
			}
		}
		var cen = s.Centro;
		//Plaza central de adoquines
		for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) m.suelo[cen.x + dx, cen.y + dy] = Tiles.ADOQUIN;
		//Aceras: hacia la puerta y una perpendicular aleatoria
		void Acera(Vector2Int d) {
			var p = cen;
			var perp = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));
			while (s.Contiene(p, 1)) {
				for (int k = -1; k <= 1; k++) {
					var q = p + perp * k;
					if (s.Contiene(q, 1) && m.suelo[q.x, q.y] != Tiles.ADOQUIN) m.suelo[q.x, q.y] = Tiles.ACERA;
				}
				p += d;
			}
		}
		Acera(dirPuerta);
		var perpendicular = new Vector2Int(dirPuerta.y, dirPuerta.x) * (r.Next(2) == 0 ? 1 : -1);
		Acera(perpendicular);
		if (r.Next(2) == 0) Acera(-dirPuerta);

		//Celda junto a la puerta (debe seguir libre)
		var puertaInterior = cen;
		while (s.Contiene(puertaInterior + dirPuerta, 1)) puertaInterior += dirPuerta;

		bool Libre(Vector2Int q) =>
			s.Contiene(q, 1) && m.c[q.x, q.y] == Celda.Suelo && m.suelo[q.x, q.y] != Tiles.ACERA && m.suelo[q.x, q.y] != Tiles.ADOQUIN;

		//Nada alto delante del monumento (la cámara mira desde el suroeste) ni pegado a él
		bool TapaLetrero(Vector2Int k, char codigo) {
			if (s.especial.x < 0) return false;
			int dx = k.x - s.especial.x, dy = k.y - s.especial.y;
			if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) <= 1) return true;
			int delante = -(dx + dy);
			bool alto = codigo == 'P' || codigo == 'A' || codigo == 'G' || codigo == 'D' || codigo == 'F' || codigo == 'W';
			if (delante <= 0 || Mathf.Abs(dx - dy) > 4) return false;
			return alto ? delante <= 8 : delante <= 2;
		}

		bool JuntoAcera(Vector2Int q) {
			foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down }) {
				var v = q + d;
				if (s.Contiene(v, 1) && (m.suelo[v.x, v.y] == Tiles.ACERA || m.suelo[v.x, v.y] == Tiles.ADOQUIN)) return true;
			}
			return false;
		}

		var dist = new int[m.ancho, m.alto];
		bool Conectado() {
			m.Distancias(cen, rect, dist);
			return dist[puertaInterior.x, puertaInterior.y] >= 0;
		}

		//Letrero de la zona junto a la plaza; mejor al fondo de la plaza (detrás del jugador, a la vista)
		for (int intento = 0; intento < 80; intento++) {
			var q = cen + new Vector2Int(r.Next(-4, 5), r.Next(-4, 5));
			if (!Libre(q) || !JuntoAcera(q)) continue;
			if (intento < 60 && q.x + q.y < cen.x + cen.y) continue;
			Mueble(m, q.x, q.y, 'L');
			s.especial = q;
			break;
		}

		//Piezas del campus en posiciones aleatorias (palmeras, árboles, bancos verdes, jardineras, faroles,
		//zafacones, banderas, el mapa del campus y a veces una carpa de UTESA)
		int piezas = 11 + r.Next(5);
		bool hayMapa = false, hayCarpa = false;
		for (int intento = 0; intento < 260 && piezas > 0; intento++) {
			var q = new Vector2Int(rect.xMin + 1 + r.Next(W - 2), rect.yMin + 1 + r.Next(H - 2));
			if (!Libre(q)) continue;
			int tipo = r.Next(16);
			var celdas = new List<Vector2Int> { q };
			char codigo;
			if (tipo < 3) codigo = 'P';                         //palmera
			else if (tipo < 5) codigo = 'A';                    //árbol
			else if (tipo == 10 || tipo == 11) {                //zafacón o bandera junto a la acera
				if (!JuntoAcera(q)) continue;
				codigo = tipo == 10 ? 'Z' : 'D';
			} else if (tipo == 12) {                            //mapa del campus (uno por plaza)
				if (hayMapa || !JuntoAcera(q)) continue;
				codigo = 'W';
				hayMapa = true;
			} else if (tipo == 13) {                            //carpa de 2 × 2 (como mucho una)
				if (hayCarpa) continue;
				celdas.Add(q + Vector2Int.right);
				celdas.Add(q + Vector2Int.up);
				celdas.Add(q + Vector2Int.one);
				codigo = 'G';
				hayCarpa = true;
			} else if (tipo > 13) codigo = 'F';                 //farol
			else if (tipo < 7) {                                //banco de 2 celdas junto a la acera
				if (!JuntoAcera(q)) continue;
				var d = r.Next(2) == 0 ? Vector2Int.right : Vector2Int.up;
				celdas.Add(q + d);
				codigo = 'B';
			} else if (tipo < 10) {                             //jardinera de 2 × 2
				celdas.Add(q + Vector2Int.right);
				celdas.Add(q + Vector2Int.up);
				celdas.Add(q + Vector2Int.one);
				codigo = 'J';
			} else continue;
			if (celdas.Any(k => !Libre(k) || TapaLetrero(k, codigo))) { if (codigo == 'W') hayMapa = false; if (codigo == 'G') hayCarpa = false; continue; }
			foreach (var k in celdas) Mueble(m, k.x, k.y, codigo);
			if (!Conectado()) {
				foreach (var k in celdas) { m.c[k.x, k.y] = Celda.Suelo; m.mueble[k.x, k.y] = '\0'; }
				if (codigo == 'W') hayMapa = false;
				if (codigo == 'G') hayCarpa = false;
				continue;
			}
			piezas--;
		}
		return s;
	}

	// ------------------------------------------------ Puertas y pasillos

	static Vector2Int BordeCentral(SalaDatos s, Vector2Int d) {
		var c = s.Centro;
		if (d.x > 0) return new Vector2Int(s.rect.xMax - 1, c.y);
		if (d.x < 0) return new Vector2Int(s.rect.xMin, c.y);
		if (d.y > 0) return new Vector2Int(c.x, s.rect.yMax - 1);
		return new Vector2Int(c.x, s.rect.yMin);
	}

	static Puerta Abrir(Mapa m, SalaDatos s, Vector2Int d) {
		var b = BordeCentral(s, d);
		var perp = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));
		var p = new Puerta { dir = d, sala = s.indice, celdas = new Vector2Int[3] };
		for (int k = -1; k <= 1; k++) {
			var q = b + perp * k;
			p.celdas[k + 1] = q;
			m.c[q.x, q.y] = Celda.Puerta;
			m.mueble[q.x, q.y] = '\0';
			m.suelo[q.x, q.y] = Tiles.UMBRAL;
			//que no haya muebles justo delante de la puerta
			var dentro = q - d;
			if (m.c[dentro.x, dentro.y] == Celda.Mueble) { m.c[dentro.x, dentro.y] = Celda.Suelo; m.mueble[dentro.x, dentro.y] = '\0'; }
		}
		s.puertas.Add(p);
		return p;
	}

	static void Conectar(Mapa m, SalaDatos a, SalaDatos b) {
		var d = b.macro - a.macro;
		var pa = Abrir(m, a, d);
		var pb = Abrir(m, b, -d);
		pa.vecina = b.indice;
		pb.vecina = a.indice;
		var ini = BordeCentral(a, d) + d;
		var fin = BordeCentral(b, -d) - d;
		var perp = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));
		var p = ini;
		int guardia = 0;
		while (guardia++ < SLOT * 2) {
			for (int k = -2; k <= 2; k++) {
				var q = p + perp * k;
				if (Mathf.Abs(k) == 2) {
					if (m.c[q.x, q.y] == Celda.Vacio) { m.c[q.x, q.y] = Celda.Muro; m.estilo[q.x, q.y] = Estilo.Pasillo; }
				} else {
					m.c[q.x, q.y] = Celda.Suelo;
					m.estilo[q.x, q.y] = Estilo.Pasillo;
					m.suelo[q.x, q.y] = Tiles.PASILLO;
				}
			}
			if (p == fin) break;
			p += d;
		}
	}

	static Puerta CrearSalida(Mapa m, SalaDatos s, Vector2Int d) {
		var p = Abrir(m, s, d);
		p.vecina = -1;
		var perp = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));
		var b = BordeCentral(s, d);
		for (int paso = 1; paso <= 3; paso++) {
			for (int k = -2; k <= 2; k++) {
				var q = b + d * paso + perp * k;
				if (!m.Dentro(q)) continue;
				bool pared = Mathf.Abs(k) == 2 || paso == 3;
				m.c[q.x, q.y] = pared ? Celda.Muro : Celda.Suelo;
				m.estilo[q.x, q.y] = Estilo.Pasillo;
				m.suelo[q.x, q.y] = Tiles.UMBRAL;
				m.sala[q.x, q.y] = (short)s.indice;
			}
		}
		foreach (var q in p.celdas) m.cerrada[q.x, q.y] = true;
		return p;
	}

	//Garantiza que desde el centro de la sala se llega a todas sus puertas, apariciones y al punto especial.
	static void AsegurarConexiones(Mapa m, SalaDatos s) {
		var dist = new int[m.ancho, m.alto];
		var c = s.Centro;
		if (m.c[c.x, c.y] == Celda.Mueble) { m.c[c.x, c.y] = Celda.Suelo; m.mueble[c.x, c.y] = '\0'; }
		var limite = new RectInt(s.rect.x - 1, s.rect.y - 1, s.rect.width + 2, s.rect.height + 2);
		for (int vuelta = 0; vuelta < 4; vuelta++) {
			m.Distancias(c, limite, dist, true);
			bool todo = true;
			foreach (var p in s.puertas) {
				var dentro = p.celdas[1] - p.dir;
				if (dist[dentro.x, dentro.y] >= 0) continue;
				todo = false;
				//abrir una línea recta desde la puerta hasta el centro
				var q = dentro;
				int guardia = 0;
				while (q != c && guardia++ < 40) {
					if (m.c[q.x, q.y] == Celda.Mueble) { m.c[q.x, q.y] = Celda.Suelo; m.mueble[q.x, q.y] = '\0'; }
					if (q.x != c.x) q.x += System.Math.Sign(c.x - q.x);
					else q.y += System.Math.Sign(c.y - q.y);
				}
			}
			if (todo) break;
		}
		m.Distancias(c, limite, dist, true);
		s.apariciones.RemoveAll(a => !m.Dentro(a) || dist[a.x, a.y] < 0);
	}

	//Una sola sala sin puertas para los fondos del menú, la sala de mejoras y la graduación
	public static Mapa Suelta(int semilla, ZonaId zona, TipoSala tipo) {
		var r = new System.Random(semilla);
		var m = new Mapa(SLOT, SLOT) { zona = zona, nivel = 1, macroAncho = 1, macroAlto = 1, tamSlot = SLOT };
		SalaDatos s;
		if (tipo == TipoSala.Entrada) s = ColocarCampus(m, r, Vector2Int.zero, Vector2Int.up);
		else if (tipo == TipoSala.Descanso) s = ColocarPlantilla(m, r, Vector2Int.zero, TipoSala.Descanso, "Cafeteria", Plantillas.Descanso, false, false);
		else s = ColocarPlantilla(m, r, Vector2Int.zero, TipoSala.Jefe, "Arena", Plantillas.Arenas[zona], false, false);
		m.salaInicio = s.indice;
		if (tipo == TipoSala.Jefe) m.salaJefe = s.indice;
		m.inicio = s.Centro;
		return m;
	}

	//Comprobación usada por las pruebas: hay camino de la entrada a la sala del jefe y a la salida
	public static bool CaminoValido(Mapa m) {
		var jefe = m.salas[m.salaJefe];
		if (!m.HayCamino(m.inicio, jefe.Centro)) return false;
		if (m.salida != null) {
			var fuera = m.salida.celdas[1] + m.salida.dir;
			if (!m.HayCamino(m.inicio, fuera)) return false;
		}
		return true;
	}
}
