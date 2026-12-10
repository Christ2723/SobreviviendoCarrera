using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//Base de los jefes. Contiene las habilidades características de cada profesor como corrutinas reutilizables:
//los jefes de cada zona las combinan y la Defensa Final usa versiones breves de todas.
public abstract class Jefe : MonoBehaviour, IObjetivo {

	public static Jefe Activo;

	public static readonly Color VIOLETA = new Color(0.72f, 0.38f, 1f);
	public static readonly Color DORADO = new Color(1f, 0.82f, 0.25f);
	public static readonly Color CIAN = new Color(0.3f, 0.82f, 1f);
	public static readonly Color VERDE = new Color(0.3f, 0.95f, 0.45f);

	public string nombre, subtitulo, frase;
	public float vida, vidaMax;
	public int nivel;
	public float k;                  //0 en el nivel 1 … 4 en el nivel 5
	public Rect arena;
	public Vector2 centro;
	public SalaDatos sala;
	public ConstructorMapa.Resultado geo;
	public Profesor actor;
	public bool invulnerable;
	public float multiplicador = 1f;
	public bool Peleando;
	public bool Muerto { get; protected set; }
	public int iteraciones;          //vueltas completas del patrón (las pruebas lo leen)
	public static readonly List<string> Registro = new List<string>();   //habilidades usadas (las pruebas lo leen)
	protected readonly List<GameObject> temporales = new List<GameObject>();
	protected Biblioteca b;

	public Vector2 Pos => actor != null ? actor.pos : centro;
	public float Radio => 0.65f;
	public virtual bool Golpeable => Peleando && !Muerto && actor != null;
	public virtual int Segmentos => 1;
	public float Fraccion => vidaMax > 0f ? Mathf.Clamp01(vida / vidaMax) : 0f;

	//Daño y ritmo según el nivel en que aparece el profesor
	public float Dano => 13f * (1f + 0.22f * k) * Mathf.Sqrt(Partida.FactorTiempo);
	public float DanoBala => 10f * (1f + 0.2f * k) * Mathf.Sqrt(Partida.FactorTiempo);
	public float Rapidez(float v) => v * (1f + 0.07f * k);
	public float Aviso(float a) => a * Mathf.Max(0.68f, 1f - 0.07f * k);

	protected Vector2 PJ => Jugador.I != null ? Jugador.I.pos : centro;

	public static Jefe Crear(ZonaId zona, SalaDatos sala, ConstructorMapa.Resultado geo, int nivel) {
		var go = new GameObject("Jefe " + zona);
		Jefe j;
		switch (zona) {
			case ZonaId.Programacion: j = go.AddComponent<JefeFausto>(); break;
			case ZonaId.Biblioteca: j = go.AddComponent<JefeIvan>(); break;
			case ZonaId.Redes: j = go.AddComponent<JefeGioberty>(); break;
			case ZonaId.Computos: j = go.AddComponent<JefeSantana>(); break;
			default: j = go.AddComponent<JefeDefensa>(); break;
		}
		j.b = Biblioteca.I;
		j.sala = sala;
		j.geo = geo;
		j.nivel = nivel;
		j.k = nivel - 1;
		j.arena = sala.InteriorMundo;
		j.centro = sala.especial.x >= 0 ? Mapa.CentroDe(sala.especial) : sala.CentroMundo;
		j.Configurar();
		j.vida = j.vidaMax;
		Objetivos.Lista.Add(j);
		Activo = j;
		j.StartCoroutine(j.Principal());
		return j;
	}

	protected abstract void Configurar();
	protected abstract IEnumerator Ciclo();

	IEnumerator Principal() {
		yield return Intro();
		Peleando = true;
		HUD.I?.MostrarJefe(this);
		yield return Ciclo();
	}

	protected virtual IEnumerator Intro() {
		Sonido.Efecto(b != null ? Sonido.I?.sJefeAparece : null, 0.9f, 0f);
		HUD.I?.Anunciar(nombre.ToUpper(), subtitulo, Zonas.De(Partida.Zona).materia, 2.6f);
		if (actor != null) {
			actor.Mirar(PJ);
			actor.Pose(actor.spr.especial, 1.6f);
			actor.Decir(frase, 2.6f);
		}
		yield return new WaitForSeconds(2.2f);
	}

	void OnDestroy() {
		Objetivos.Lista.Remove(this);
		if (Activo == this) Activo = null;
	}

	public virtual void Golpear(float d, Vector2 dir, bool critico) {
		if (!Golpeable) return;
		if (invulnerable) {
			Efectos.Texto(Pos, "BLOQUEADO", CIAN, 2.2f, 0.5f);
			Sonido.Efecto(Sonido.I?.sEscudo, 0.3f, 0.1f);
			return;
		}
		float real = d * multiplicador;
		vida = Mathf.Max(LimiteVida, vida - real);
		actor.cuerpo.Destellar();
		Efectos.Numero(Pos, real, critico || multiplicador > 1.01f ? new Color(1f, 0.85f, 0.2f) : Color.white, critico);
		Sonido.Efecto(Sonido.I?.sGolpe, 0.45f, 0.12f);
		if (vida <= 0f) Morir();
	}

	//La Defensa Final no deja bajar la barra más allá de la fase actual
	protected virtual float LimiteVida => 0f;

	public void Matar() {
		vida = 0f;
		Morir();
	}

	protected virtual void Morir() {
		if (Muerto) return;
		Muerto = true;
		Peleando = false;
		vida = 0f;
		StopAllCoroutines();
		LimpiarAtaques();
		if (actor != null) {
			actor.Fijar(actor.spr.derrota);
			actor.Decir("Aprobado…", 3f);
		}
		Objetivos.Lista.Remove(this);
		HUD.I?.OcultarJefe();
		CamaraIso.I?.Temblar(0.35f, 0.5f);
		if (actor != null) Efectos.Particulas(actor.pos, DORADO, 30, 6f, 1f);
		Nivel.I?.JefeDerrotado(this);
	}

	protected void LimpiarAtaques() {
		foreach (var t in temporales) if (t != null) Destroy(t);
		temporales.Clear();
		foreach (var p in FindObjectsByType<Peligro>()) Destroy(p.gameObject);
		foreach (var o in FindObjectsByType<Onda>()) Destroy(o.gameObject);
		Proyectil.LimpiarEnemigas();
	}

	// ------------------------------------------------ Utilidades

	protected Vector2 EnArena(Vector2 p, float margen = 0.8f) =>
		new Vector2(Mathf.Clamp(p.x, arena.xMin + margen, arena.xMax - margen), Mathf.Clamp(p.y, arena.yMin + margen, arena.yMax - margen));

	protected static Vector2 Rotar(Vector2 v, float grados) {
		float a = grados * Mathf.Deg2Rad;
		return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));
	}

	//Sprite que mira de frente a la cámara (ventanas, llaves, libros, nodos)
	protected GameObject Flotante(Sprite s, Vector2 pos, float altura, Color? color = null, float giro = 0f, float escala = 1f, bool transparente = false) {
		var go = new GameObject(s != null ? s.name : "Flotante");
		go.transform.SetParent(Efectos.Contenedor, false);
		go.transform.position = Iso.V3(pos, altura);
		go.transform.rotation = Quaternion.Euler(Iso.INCLINACION, Iso.GIRO, 0f) * Quaternion.Euler(0f, 0f, giro);
		go.transform.localScale = Vector3.one * escala;
		var sr = go.AddComponent<SpriteRenderer>();
		sr.sprite = s;
		sr.sharedMaterial = transparente ? b.matTransparente : b.matSprite;
		if (color.HasValue) sr.color = color.Value;
		temporales.Add(go);
		return go;
	}

	protected Proyectil Bala(Vector2 desde, Vector2 dir, float rapidez, Sprite s, Color c, float radio = 0.22f, float escala = 1f, float dano = -1f) {
		var p = Proyectil.Crear(desde, dir.normalized * rapidez, dano < 0f ? DanoBala : dano, radio, s, false, c, 7f, escala);
		return p;
	}

	protected void Destruir(GameObject go) {
		if (go == null) return;
		temporales.Remove(go);
		Destroy(go);
	}

	//Icono que flota sobre la cabeza del profesor un momento (el "2" de Fausto, el chip de Iván)
	protected void Sobre(Profesor p, Sprite s, float duracion, float altura) {
		var go = Flotante(s, p.pos, altura);
		StartCoroutine(SobreRutina(p, go, duracion, altura));
	}

	IEnumerator SobreRutina(Profesor p, GameObject go, float duracion, float altura) {
		float t = 0f;
		while (t < duracion && go != null && p != null) {
			t += Time.deltaTime;
			go.transform.position = Iso.V3(p.pos, altura + Mathf.Sin(t * 6f) * 0.08f);
			go.transform.localScale = Vector3.one * Mathf.Min(1f, t * 5f);
			yield return null;
		}
		Destruir(go);
	}

	protected IEnumerator Esperar(float s) {
		yield return new WaitForSeconds(s);
	}

	//Camina a otro punto de la arena, a buena distancia del jugador
	protected IEnumerator Reposicionar(Profesor p, float rapidez = 2.6f) {
		var m = Mundo.Mapa;
		Vector2 destino = p.pos;
		for (int i = 0; i < 20; i++) {
			var cand = EnArena(PJ + Random.insideUnitCircle.normalized * Random.Range(4f, 6.5f), 1.5f);
			var c = Mapa.CeldaDe(cand);
			if (m != null && !m.Transitable(c.x, c.y)) continue;
			destino = cand;
			break;
		}
		float limite = 1.8f;
		var rutina = p.Caminar(destino, rapidez);
		while (limite > 0f && rutina.MoveNext()) {
			limite -= Time.deltaTime;
			yield return rutina.Current;
		}
		p.Detener();
	}

	// ================================================ Fausto: Laboratorio de Programación

	//Tres ventanas de código disparan siempre la misma secuencia (el "bucle"): abanico, anillo y tres balas dirigidas.
	//Con "variacion" (Programación 2) el segundo ataque cambia a un anillo doble en espiral.
	protected IEnumerator VentanasCodigo(Profesor p, bool variacion, int iteracion) {
		Registro.Add("VentanasCodigo");
		p.Mirar(PJ);
		p.Pose(p.spr.ataque1, 1.6f);
		p.Decir(variacion ? "Programación 2: i = " + (iteracion + 1) : "for (i = 0; i < 3; i++)", 1.6f, VIOLETA);
		Sonido.Efecto(Sonido.I?.sAviso, 0.5f, 0f);
		Vector2[] desplaz = { -Iso.Derecha * 2.3f, Iso.Arriba * 1.7f, Iso.Derecha * 2.3f };
		var ventanas = new GameObject[3];
		for (int i = 0; i < 3; i++) {
			ventanas[i] = Flotante(b.ventanaCodigo, p.pos + desplaz[i], 1.5f);
			yield return new WaitForSeconds(0.12f);
		}
		yield return new WaitForSeconds(Aviso(0.45f));
		var col = VIOLETA;
		//1: abanico de cinco
		var o = p.pos + desplaz[0];
		var d = (PJ - o).normalized;
		for (int a = -2; a <= 2; a++) Bala(o, Rotar(d, a * 14f), Rapidez(6.5f), b.balaRoja, col);
		Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.5f);
		yield return new WaitForSeconds(0.45f);
		//2: anillo (o espiral doble en la variación)
		o = p.pos + desplaz[1];
		int n = 10 + 2 * Mathf.FloorToInt(k);
		for (int i = 0; i < n; i++) Bala(o, Rotar(Vector2.right, i * 360f / n), Rapidez(4.8f), b.balaRoja, col);
		Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.5f);
		if (variacion) {
			yield return new WaitForSeconds(0.22f);
			for (int i = 0; i < n; i++) Bala(o, Rotar(Vector2.right, i * 360f / n + 180f / n), Rapidez(5.6f), b.balaRoja, new Color(1f, 0.55f, 0.95f));
		}
		yield return new WaitForSeconds(0.45f);
		//3: tres balas dirigidas
		o = p.pos + desplaz[2];
		for (int i = 0; i < 3; i++) {
			Bala(o, PJ - o, Rapidez(8.5f), b.balaRoja, col);
			Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.4f);
			yield return new WaitForSeconds(0.15f);
		}
		yield return new WaitForSeconds(0.25f);
		foreach (var v in ventanas) Destruir(v);
	}

	//Pares de llaves { } que se cierran sobre la posición marcada del jugador
	protected IEnumerator Llaves(Profesor p, int pares, bool vertical) {
		Registro.Add("Llaves");
		p.Pose(p.spr.ataque2, 0.9f);
		for (int i = 0; i < pares; i++) {
			var marca = PJ;
			var eje = vertical ? Iso.Arriba : Iso.Derecha;
			float aviso = Aviso(0.95f);
			float ang = Mathf.Atan2(-eje.y, eje.x) * Mathf.Rad2Deg;
			Peligro.Rect(marca, new Vector2(1.5f, 0.85f), ang, aviso, 0.15f, Dano, VIOLETA);
			StartCoroutine(AnimarLlaves(marca, eje, aviso, vertical));
			Sonido.Efecto(Sonido.I?.sLlaves, 0.55f, 0.05f);
			yield return new WaitForSeconds(aviso * 0.6f);
		}
		yield return new WaitForSeconds(Aviso(0.95f) * 0.5f);
	}

	IEnumerator AnimarLlaves(Vector2 marca, Vector2 eje, float t, bool vertical) {
		float giro = vertical ? 90f : 0f;
		var a = Flotante(b.llaveAbre, marca - eje * 3.2f, 0.7f, VIOLETA, giro);
		var c = Flotante(b.llaveCierra, marca + eje * 3.2f, 0.7f, VIOLETA, giro);
		float x = 0f;
		while (x < t) {
			x += Time.deltaTime;
			float f = Mathf.Pow(Mathf.Clamp01(x / t), 2.2f);
			float dist = Mathf.Lerp(3.2f, 0.5f, f);
			if (a != null) a.transform.position = Iso.V3(marca - eje * dist, 0.7f);
			if (c != null) c.transform.position = Iso.V3(marca + eje * dist, 0.7f);
			yield return null;
		}
		Efectos.Particulas(marca, VIOLETA, 8, 3f, 0.7f);
		yield return new WaitForSeconds(0.15f);
		Destruir(a);
		Destruir(c);
	}

	// ================================================ Iván: Biblioteca de Estructuras de Datos

	static readonly Color[] coloresLibro = { new Color(1f, 0.35f, 0.3f), new Color(0.35f, 0.55f, 1f), new Color(0.4f, 0.9f, 0.4f) };

	//Pila de libros: entran uno a uno (push) y salen en orden inverso (pop). El color dice el tipo de lanzamiento:
	//rojo = uno rápido, azul = tres en abanico, verde = uno grande que estalla.
	protected IEnumerator PilaLibros(Profesor p, int n) {
		Registro.Add("PilaLibros");
		p.Mirar(PJ);
		p.Pose(p.spr.ataque1, n * 0.5f);
		p.Decir("push()", n * 0.45f, DORADO);
		var pila = new List<(GameObject go, int tipo)>();
		for (int i = 0; i < n; i++) {
			int tipo = Random.Range(0, 3);
			var origen = new Vector2(Random.value < 0.5f ? arena.xMin + 0.5f : arena.xMax - 0.5f, Random.Range(arena.yMin + 1f, arena.yMax - 1f));
			var go = Flotante(b.libro, origen, 1.4f, coloresLibro[tipo]);
			pila.Add((go, tipo));
			Sonido.Efecto(Sonido.I?.sLibro, 0.45f, 0.1f);
			float altura = 2.9f + i * 0.34f;
			float t = 0f, dur = 0.35f;
			var inicio = go.transform.position;
			while (t < dur) {
				t += Time.deltaTime;
				if (go != null) go.transform.position = Vector3.Lerp(inicio, Iso.V3(p.pos, altura), t / dur);
				yield return null;
			}
			yield return new WaitForSeconds(Aviso(0.12f));
		}
		yield return new WaitForSeconds(0.5f);
		p.Decir("pop()", n * 0.7f, DORADO);
		p.Pose(p.spr.ataque2, n * 0.7f);
		for (int i = n - 1; i >= 0; i--) {
			var (go, tipo) = pila[i];
			var desde = p.pos;
			var dir = (PJ - desde).normalized;
			var linea = Lineas.Crear(null, new[] { desde, desde + dir * 9f }, new Color(coloresLibro[tipo].r, coloresLibro[tipo].g, coloresLibro[tipo].b, 0.45f), 0.3f);
			temporales.Add(linea.gameObject);
			yield return new WaitForSeconds(Aviso(0.34f));
			Destruir(linea.gameObject);
			Destruir(go);
			Sonido.Efecto(Sonido.I?.sLibro, 0.6f, 0.1f);
			switch (tipo) {
				case 0: {
					var pr = Bala(desde, dir, Rapidez(11f), b.libro, coloresLibro[0], 0.3f);
					pr.giro = 720f;
					break;
				}
				case 1:
					for (int a = -1; a <= 1; a++) {
						var pr = Bala(desde, Rotar(dir, a * 18f), Rapidez(7.5f), b.libro, coloresLibro[1], 0.28f);
						pr.giro = 540f;
					}
					break;
				default: {
					var grande = Bala(desde, dir, Rapidez(4.8f), b.libro, coloresLibro[2], 0.45f, 1.7f, Dano);
					grande.giro = 200f;
					grande.vida = 1.3f;
					grande.alMorir = pr => {
						for (int s = 0; s < 6; s++) {
							var hija = Proyectil.Crear(pr.pos, Rotar(Vector2.right, s * 60f + 30f) * Rapidez(5f), DanoBala * 0.8f, 0.22f, b.libro, false, coloresLibro[2], 3f, 0.8f);
							hija.giro = 600f;
						}
					};
					break;
				}
			}
			yield return new WaitForSeconds(0.28f);
		}
	}

	//Árbol de nodos dorados: los nodos se iluminan en preorden y luego disparan en ese mismo orden
	protected IEnumerator ArbolNodos(Profesor p, int profundidad) {
		Registro.Add("ArbolNodos");
		p.Pose(p.spr.ataque2, 1.5f);
		p.Decir("Recorrido en preorden", 1.6f, DORADO);
		var raiz = EnArena(p.pos + (PJ - p.pos).normalized * 1.2f);
		var u = (PJ - raiz).sqrMagnitude > 0.01f ? (PJ - raiz).normalized : Vector2.up;
		var v = new Vector2(-u.y, u.x);
		var nodos = new List<Vector2>();
		var aristas = new List<(Vector2, Vector2)>();
		void Agregar(Vector2 q, int d, float ancho) {
			nodos.Add(q);
			if (d >= profundidad) return;
			var izq = EnArena(q + u * 2.3f - v * ancho);
			var der = EnArena(q + u * 2.3f + v * ancho);
			aristas.Add((q, izq));
			Agregar(izq, d + 1, ancho * 0.5f);
			aristas.Add((q, der));
			Agregar(der, d + 1, ancho * 0.5f);
		}
		Agregar(raiz, 0, 3.4f);
		foreach (var (a, c) in aristas) temporales.Add(Lineas.Crear(null, new[] { a, c }, new Color(1f, 0.8f, 0.3f, 0.5f), 0.12f, 0.05f).gameObject);
		var sprites = nodos.Select(n => Flotante(b.nodo, n, 0.9f, new Color(0.6f, 0.5f, 0.2f))).ToList();
		var etiquetas = new List<GameObject>();
		yield return new WaitForSeconds(0.3f);
		for (int i = 0; i < nodos.Count; i++) {
			if (sprites[i] != null) sprites[i].GetComponent<SpriteRenderer>().color = Color.white;
			var t = TextoMundo.Crear(Efectos.Contenedor, (i + 1).ToString(), DORADO);
			t.transform.position = Iso.V3(nodos[i], 1.5f);
			etiquetas.Add(t.gameObject);
			temporales.Add(t.gameObject);
			Sonido.Efecto(Sonido.I?.sTarea, 0.35f, 0f);
			yield return new WaitForSeconds(Aviso(0.24f));
		}
		yield return new WaitForSeconds(0.35f);
		for (int i = 0; i < nodos.Count; i++) {
			int balas = 6;
			float desfase = Random.Range(0f, 60f);
			for (int s = 0; s < balas; s++) Bala(nodos[i], Rotar(Vector2.right, desfase + s * 360f / balas), Rapidez(4.6f), b.nodo, DORADO, 0.22f, 0.6f);
			Destruir(sprites[i]);
			Destruir(etiquetas[i]);
			Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.35f);
			yield return new WaitForSeconds(0.16f);
		}
		LimpiarLineas();
	}

	protected void LimpiarLineas() {
		foreach (var t in temporales.ToList()) if (t != null && t.GetComponent<LineRenderer>() != null) Destruir(t);
	}

	//Ventanas de código violetas lanzadas como proyectiles lentos y grandes
	protected IEnumerator VentanasVioletas(Profesor p, int n) {
		Registro.Add("VentanasVioletas");
		p.Pose(p.spr.ataque1, n * 0.4f);
		for (int i = 0; i < n; i++) {
			if (p == null) yield break;
			var d = (PJ - p.pos).normalized;
			var pr = Bala(p.pos, Rotar(d, Random.Range(-8f, 8f)), Rapidez(5.2f), b.ventanaCodigo, Color.white, 0.45f);
			pr.giro = 0f;
			Sonido.Efecto(Sonido.I?.sDisparoEnemigo, 0.4f, 0.1f);
			yield return new WaitForSeconds(0.38f);
		}
	}

	//Especial "Paralelo": dos copias atacan a la vez desde posiciones distintas
	protected IEnumerator Paralelo(Profesor p) {
		Registro.Add("Paralelo");
		p.Decir("¡Paralelo!", 1.6f, VIOLETA);
		p.Pose(p.spr.especial, 1.2f);
		Sobre(p, b.chip, 1.6f, 3.75f);
		Sonido.Efecto(Sonido.I?.sAviso, 0.7f, 0f);
		yield return new WaitForSeconds(0.6f);
		var lado = new Vector2(-(PJ - p.pos).y, (PJ - p.pos).x).normalized;
		if (lado.sqrMagnitude < 0.1f) lado = Vector2.right;
		var copias = new List<Profesor>();
		foreach (float s in new[] { -1f, 1f }) {
			var q = EnArena(PJ + lado * 5f * s + (p.pos - PJ).normalized * 1.5f, 1.2f);
			var c = Profesor.Crear(p.indice, q);
			c.HacerFantasma(new Color(0.8f, 0.55f, 1f, 0.6f));
			c.Mirar(PJ);
			c.Pose(c.spr.ataque1, 0.8f);
			copias.Add(c);
			temporales.Add(c.gameObject);
			Efectos.Particulas(q, VIOLETA, 12, 4f, 1f);
		}
		yield return new WaitForSeconds(Aviso(0.6f));
		var r1 = StartCoroutine(VentanasVioletas(p, 3));
		var r2 = StartCoroutine(VentanasVioletas(copias[0], 3));
		var r3 = StartCoroutine(VentanasVioletas(copias[1], 3));
		yield return r1;
		yield return r2;
		yield return r3;
		yield return new WaitForSeconds(0.4f);
		foreach (var c in copias) {
			if (c == null) continue;
			Efectos.Particulas(c.pos, VIOLETA, 10, 3f, 1f);
			Destruir(c.gameObject);
		}
	}

	// ================================================ Gioberty: Laboratorio de Redes

	List<Vector2> Computadoras() {
		var lista = geo != null ? geo.computadoras.Where(c => arena.Contains(c)).ToList() : new List<Vector2>();
		if (lista.Count >= 3) return lista;
		//en el auditorio no hay computadoras: nodos virtuales repartidos por la arena
		lista = new List<Vector2>();
		for (int i = 0; i < 6; i++) {
			float a = i * 60f * Mathf.Deg2Rad;
			lista.Add(EnArena(arena.center + new Vector2(Mathf.Cos(a) * arena.width * 0.4f, Mathf.Sin(a) * arena.height * 0.4f), 1.2f));
		}
		return lista;
	}

	static float DistanciaSegmento(Vector2 p, Vector2 a, Vector2 c) {
		var ab = c - a;
		float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
		return Vector2.Distance(p, a + ab * t);
	}

	//Marca en el suelo la ruta de un paquete entre computadoras; tras la señal, los paquetes la recorren
	protected IEnumerator RutaPaquete(Profesor p, int paquetes, float avisoBase = 1.15f) {
		Registro.Add("RutaPaquete");
		var comps = Computadoras();
		bool virtuales = geo == null || geo.computadoras.Count(c => arena.Contains(c)) < 3;
		var nodosVirtuales = new List<GameObject>();
		if (virtuales) foreach (var c in comps) nodosVirtuales.Add(Flotante(b.router, c, 0.2f, null, 0f, 1f));
		var ruta = new List<Vector2>();
		var inicio = comps.OrderBy(c => (c - p.pos).sqrMagnitude).First();
		ruta.Add(inicio);
		var resto = comps.Where(c => c != inicio).ToList();
		//el primer salto pasa lo más cerca posible del jugador
		var siguiente = resto.OrderBy(c => DistanciaSegmento(PJ, inicio, c) + Random.Range(0f, 0.6f)).First();
		ruta.Add(siguiente);
		resto.Remove(siguiente);
		for (int i = 0; i < 2 && resto.Count > 0; i++) {
			var n = resto[Random.Range(0, resto.Count)];
			ruta.Add(n);
			resto.Remove(n);
		}
		p.Mirar(PJ);
		p.Pose(p.spr.ataque1, avisoBase + 0.5f);
		p.Decir("ping " + (192 + Random.Range(0, 8)) + ".168.0." + Random.Range(2, 250), avisoBase + 0.5f, CIAN);
		Sonido.Efecto(Sonido.I?.sAviso, 0.5f, 0.05f);
		var lr = Lineas.Crear(null, ruta.ToArray(), new Color(CIAN.r, CIAN.g, CIAN.b, 0.35f), 0.9f);
		temporales.Add(lr.gameObject);
		float aviso = Aviso(avisoBase), t = 0f;
		while (t < aviso) {
			t += Time.deltaTime;
			float a = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(t * 12f));
			lr.startColor = lr.endColor = new Color(CIAN.r, CIAN.g, CIAN.b, a);
			yield return null;
		}
		lr.startColor = lr.endColor = new Color(0.7f, 0.95f, 1f, 0.6f);
		float rapidez = Rapidez(9.5f);
		Sonido.Efecto(Sonido.I?.sPaquete, 0.6f, 0.05f);
		for (int i = 0; i < paquetes; i++) {
			var pr = Proyectil.Crear(ruta[0], Vector2.zero, DanoBala, 0.38f, b.paquete, false, Color.white, 20f, 1f, false);
			pr.ruta = ruta.Skip(1).ToList();
			pr.rapidez = rapidez;
			pr.atraviesaParedes = true;
			pr.altura = 0.35f;
			yield return new WaitForSeconds(0.11f);
		}
		float largo = 0f;
		for (int i = 1; i < ruta.Count; i++) largo += Vector2.Distance(ruta[i - 1], ruta[i]);
		yield return new WaitForSeconds(largo / rapidez + 0.1f);
		Destruir(lr.gameObject);
		foreach (var n in nodosVirtuales) Destruir(n);
	}

	//Antena: ondas azules con un hueco por donde pasar
	protected IEnumerator Antena(Profesor p, int ondas) {
		Registro.Add("Antena");
		p.Pose(p.spr.ataque2, ondas * 0.85f + 0.3f);
		p.Decir("Señal de antena", 1.2f, CIAN);
		for (int w = 0; w < ondas; w++) {
			float hueco = Random.Range(0f, 360f);
			//en la primera onda el hueco queda hacia el jugador para enseñar el patrón
			if (w == 0) hueco = Mathf.Atan2((PJ - p.pos).y, (PJ - p.pos).x) * Mathf.Rad2Deg - 30f + Random.Range(-60f, 60f);
			var o = Onda.Crear(p.pos, Rapidez(4.6f), Dano, hueco, Mathf.Max(48f, 64f - 4f * k), CIAN);
			temporales.Add(o.gameObject);
			Sonido.Efecto(Sonido.I?.sOnda, 0.6f, 0.05f);
			yield return new WaitForSeconds(Aviso(0.85f));
		}
	}

	// ================================================ Santana: Centro de Cómputos

	//Cronograma: la arena se divide en franjas; las barras verdes indican qué franjas se activan y en qué orden.
	//Siempre quedan franjas seguras (marcadas con ✓). Devuelve las franjas seguras en "seguras".
	protected IEnumerator Cronograma(Profesor p, int grupos, List<Rect> seguras = null, float extra = 0f) {
		Registro.Add("Cronograma");
		if (p != null) {
			p.Pose(p.spr.ataque1, 1.6f);
			p.Decir("Cronograma", 1.6f, VERDE);
		}
		Sonido.Efecto(Sonido.I?.sAviso, 0.5f, 0f);
		bool filas = Random.value < 0.5f;
		const int N = 7;
		float ancho = (filas ? arena.height : arena.width) / N;
		var orden = Enumerable.Range(0, N).OrderBy(_ => Random.value).ToList();
		int nSeguras = grupos >= 3 ? 1 : 2;
		var franjas = new List<Rect>();
		for (int i = 0; i < N; i++) {
			franjas.Add(filas
				? new Rect(arena.xMin, arena.yMin + ancho * i, arena.width, ancho)
				: new Rect(arena.xMin + ancho * i, arena.yMin, ancho, arena.height));
		}
		float avisoBase = Aviso(1.4f) + extra, intervalo = Aviso(0.75f);
		var etiquetas = new List<GameObject>();
		for (int j = 0; j < N; j++) {
			int i = orden[j];
			var f = franjas[i];
			if (j < nSeguras) {
				seguras?.Add(f);
				var marco = new GameObject("Segura");
				marco.transform.SetParent(Efectos.Contenedor, false);
				marco.transform.position = Iso.V3(f.center, 0.03f);
				marco.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
				var sr = marco.AddComponent<SpriteRenderer>();
				sr.sprite = b.marco;
				sr.sharedMaterial = b.matTransparente;
				sr.color = new Color(0.8f, 1f, 0.85f, 0.9f);
				marco.transform.localScale = new Vector3(f.width / b.marco.bounds.size.x, f.height / b.marco.bounds.size.y, 1f);
				temporales.Add(marco);
				etiquetas.Add(marco);
				var t = TextoMundo.Crear(Efectos.Contenedor, "✓", new Color(0.75f, 1f, 0.8f), 3, false);
				t.transform.position = Iso.V3(f.center, 0.4f);
				temporales.Add(t.gameObject);
				etiquetas.Add(t.gameObject);
				continue;
			}
			int g = (j - nSeguras) % grupos;
			Peligro.Rect(f.center, f.size * 0.5f, 0f, avisoBase + g * intervalo, 0.3f, Dano, VERDE);
			var num = TextoMundo.Crear(Efectos.Contenedor, (g + 1).ToString(), VERDE, 2, false);
			num.transform.position = Iso.V3(f.center, 0.3f);
			temporales.Add(num.gameObject);
			etiquetas.Add(num.gameObject);
		}
		yield return new WaitForSeconds(avisoBase + grupos * intervalo + 0.35f);
		foreach (var e in etiquetas) Destruir(e);
	}

	//Lista de tareas: marca objetivos sobre el jugador; cada tarea se tacha en orden y su objetivo estalla
	protected IEnumerator ListaTareas(Profesor p, int n, List<Rect> evitar = null) {
		Registro.Add("ListaTareas");
		if (p != null) {
			p.Pose(p.spr.ataque2, 1.4f);
			p.Decir("Gestión: lista de tareas", 1.4f, VERDE);
		}
		var hechas = new bool[n];
		string Texto() {
			var sb = new System.Text.StringBuilder();
			for (int i = 0; i < n; i++) sb.Append(hechas[i] ? "<#7dff8a>✓ Tarea " + (i + 1) + "</>" : "□ Tarea " + (i + 1)).Append(i < n - 1 ? "\n" : "");
			return sb.ToString();
		}
		var lista = TextoMundo.Crear(Efectos.Contenedor, Texto(), Color.white);
		lista.fondo = true;
		lista.Texto = Texto() + " ";
		lista.transform.position = Iso.V3((p != null ? p.pos : centro) - Iso.Derecha * 2.7f, 1.2f);
		temporales.Add(lista.gameObject);
		var marcas = new List<GameObject>();
		float aviso0 = Aviso(1.3f);
		for (int i = 0; i < n; i++) {
			var pos = EnArena(PJ + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 1.3f), 1f);
			if (evitar != null) {
				foreach (var f in evitar) {
					if (!f.Contains(pos)) continue;
					//fuera de la franja segura: al borde más cercano y un poco más
					bool filas = f.width > f.height;
					if (filas) pos.y = pos.y - f.yMin < f.yMax - pos.y ? f.yMin - 1.3f : f.yMax + 1.3f;
					else pos.x = pos.x - f.xMin < f.xMax - pos.x ? f.xMin - 1.3f : f.xMax + 1.3f;
					pos = EnArena(pos, 0.5f);
				}
			}
			int indice = i;
			var pel = Peligro.Circulo(pos, 1.25f, aviso0 + i * Aviso(0.42f) - i * 0.35f, 0.2f, Dano, VERDE);
			pel.alActivar = () => {
				hechas[indice] = true;
				if (lista != null) lista.Texto = Texto();
				Sonido.Efecto(Sonido.I?.sTarea, 0.5f, 0f);
			};
			var num = TextoMundo.Crear(Efectos.Contenedor, (i + 1).ToString(), VERDE, 2, false);
			num.transform.position = Iso.V3(pos, 0.3f);
			marcas.Add(num.gameObject);
			temporales.Add(num.gameObject);
			yield return new WaitForSeconds(0.35f);
		}
		yield return new WaitForSeconds(aviso0 + n * 0.1f + 0.4f);
		foreach (var m in marcas) Destruir(m);
		Destruir(lista.gameObject);
	}
}
