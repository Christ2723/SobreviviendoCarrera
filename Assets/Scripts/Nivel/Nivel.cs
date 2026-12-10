using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Escenas {
	public const string MENU = "00 Menu";
	public const string MEJORAS = "01 Sala de Mejoras";
	public const string PARTIDA = "02 Partida";
	public const string FINAL = "03 Final";

	public static void Cargar(string escena) {
		Time.timeScale = 1f;
		SceneManager.LoadScene(escena);
	}
}

//Dirige un nivel: genera el mapa, coloca al jugador, detecta en qué sala está, abre y cierra puertas,
//despierta al jefe, cuenta el tiempo activo y pasa al siguiente nivel o a la pantalla final.
public class Nivel : MonoBehaviour {

	public static Nivel I;

	public Mapa mapa;
	public ConstructorMapa.Resultado geo;
	public readonly List<Sala> salas = new List<Sala>();
	public Sala salaActual;
	public Jefe jefe;
	public bool jefeDerrotado;
	public bool Pausado { get; private set; }
	public bool Terminando { get; private set; }
	public int[,] Flujo;
	Vector2Int origenFlujo = new Vector2Int(-1, -1);
	RectInt limiteFlujo;

	public event System.Action<Sala> AlEntrarSala;

	void Awake() {
		I = this;
		Time.timeScale = 1f;
	}

	void OnDestroy() {
		if (I == this) I = null;
		Time.timeScale = 1f;
	}

	void Start() {
		if (!Partida.Activa || Partida.terminada) Partida.Nueva(Progreso.D.ultimoPersonaje);
		Enemigo.Vivos = 0;
		Objetivos.Lista.Clear();
		Proyectil.Activos.Clear();
		Jefe.Activo = null;

		var zona = Partida.DefZona;
		mapa = Generador.Generar(Partida.SemillaNivel, Partida.nivel, Partida.Zona);
		Mundo.Mapa = mapa;
		geo = ConstructorMapa.Construir(mapa, Partida.SemillaNivel, transform);
		foreach (var d in mapa.salas) salas.Add(new Sala(d, this));
		Flujo = new int[mapa.ancho, mapa.alto];

		//café y monedas en la cafetería: las monedas esperan ahí hasta que el jugador llegue
		foreach (var s in mapa.salas)
			if (s.tipo == TipoSala.Descanso && s.especial.x >= 0) {
				Recogible.Crear(Recogible.Tipo.Cafe, Mapa.CentroDe(s.especial), 0);
				Efectos.Monedas(Mapa.CentroDe(s.especial) + Vector2.up, 10 + 5 * Partida.nivel, 3f);
			}

		var j = Jugador.Crear(Partida.personaje, Mapa.CentroDe(mapa.inicio), Partida.vida);
		var cam = CamaraIso.I;
		if (cam != null) {
			cam.objetivo = j.transform;
			cam.Fijar(j.pos);
			cam.Fondo(zona.fondo);
		}
		Sonido.Musica(Sonido.I != null && Sonido.I.mZonas != null && Sonido.I.mZonas.Length > (int)Partida.Zona ? Sonido.I.mZonas[(int)Partida.Zona] : null);
		var hud = HUD.I;
		if (hud != null) {
			hud.PrepararMapa(mapa);
			hud.Anunciar("NIVEL " + Partida.nivel + " DE " + Partida.NIVELES, zona.nombre,
				Partida.nivel == Partida.NIVELES ? "La Defensa Final te espera" : "Profesor: " + zona.jefe, 3.2f);
			hud.Fundido(1f, 0f, 0.6f);
		}
	}

	void Update() {
		if (!Terminando && Entrada.Pausa) Pausar(!Pausado);
		if (Pausado) return;
		var j = Jugador.I;
		if (j == null) return;
		if (!Terminando && !j.Muerto) Partida.tiempo += Time.deltaTime;

		//¿En qué sala está el jugador?
		var k = Mapa.CeldaDe(j.pos);
		if (mapa.Dentro(k)) {
			int si = mapa.sala[k.x, k.y];
			if (si >= 0 && (salaActual == null || salaActual.datos.indice != si) && salas[si].datos.Contiene(k, 2)) {
				salaActual = salas[si];
				salaActual.Entrar();
				AlEntrarSala?.Invoke(salaActual);
				HUD.I?.RevelarSala(salaActual.datos);
			}
		}
		salaActual?.Actualizar();

		//Campo de distancias hacia el jugador (para que los enemigos rodeen los muebles)
		if (k != origenFlujo && salaActual != null) {
			origenFlujo = k;
			var r = salaActual.datos.rect;
			limiteFlujo = new RectInt(r.x - 1, r.y - 1, r.width + 2, r.height + 2);
			mapa.Distancias(k, limiteFlujo, Flujo);
		}

		//Salida del nivel
		if (jefeDerrotado && !Terminando && mapa.salida != null) {
			var fuera = mapa.salida.celdas[1] + mapa.salida.dir;
			var d = k - mapa.salida.celdas[1];
			if (Vector2.Dot(d, mapa.salida.dir) >= 1f && Mathf.Abs(Vector2.Dot(d, new Vector2(mapa.salida.dir.y, mapa.salida.dir.x))) <= 1.5f) StartCoroutine(SiguienteNivel());
			else if (k == fuera) StartCoroutine(SiguienteNivel());
		}
	}

	// ------------------------------------------------ Puertas

	public void CerrarPuertas(SalaDatos s, bool cerrar) {
		foreach (var p in s.puertas) {
			if (p.Salida && !cerrar && !jefeDerrotado) continue;
			foreach (var c in p.celdas) mapa.cerrada[c.x, c.y] = cerrar;
			if (geo.barreras.TryGetValue(p, out var lista)) foreach (var b in lista) b.SetActive(cerrar);
		}
		//si el jugador quedó encima de una puerta al cerrarse, empujarlo hacia dentro
		var j = Jugador.I;
		if (cerrar && j != null && mapa.Choca(j.pos, Jugador.RADIO)) j.Teletransportar(Mapa.CentroDe(mapa.Libre(Mapa.CeldaDe(j.pos))));
		Sonido.Efecto(cerrar ? Sonido.I?.sPuertaCierra : Sonido.I?.sPuertaAbre, 0.6f);
		origenFlujo = new Vector2Int(-1, -1);
	}

	public void SalaCompletada(Sala s) {
		HUD.I?.Mensaje("¡Sala superada!", new Color(0.5f, 1f, 0.6f));
		if (Random.value < 0.25f) Recogible.Crear(Recogible.Tipo.Cafe, s.datos.CentroMundo, 0);
		Progreso.Guardar();
	}

	// ------------------------------------------------ Jefe

	public void IniciarJefe(Sala s) {
		jefe = Jefe.Crear(Partida.Zona, s.datos, geo, Partida.nivel);
		Sonido.Musica(Partida.Zona == ZonaId.Auditorio ? Sonido.I?.mFinal : Sonido.I?.mJefe);
	}

	public void JefeDerrotado(Jefe j) {
		if (jefeDerrotado) return;
		jefeDerrotado = true;
		Partida.jefesDerrotados.Add(j.nombre);
		Proyectil.LimpiarEnemigas();
		foreach (var o in Objetivos.Lista.ToList()) if (o is Enemigo e) e.Morir();
		Efectos.Monedas(j.Pos, 30 + 20 * Partida.nivel);
		var jugador = Jugador.I;
		if (jugador != null && !jugador.Muerto) jugador.Curar(jugador.est.vidaMax * 0.3f);
		Sonido.Efecto(Sonido.I?.sJefeDerrotado, 1f, 0f);
		Progreso.Guardar();
		if (Partida.nivel >= Partida.NIVELES) {
			StartCoroutine(Graduacion());
			return;
		}
		var sala = salas[mapa.salaJefe];
		sala.activa = false;
		sala.completada = true;
		foreach (var c in mapa.salida.celdas) mapa.cerrada[c.x, c.y] = false;
		CerrarPuertas(sala.datos, false);
		if (geo.letreroSalida != null) geo.letreroSalida.SetActive(true);
		Sonido.Musica(Sonido.I?.mZonas != null ? Sonido.I.mZonas[(int)Partida.Zona] : null);
		HUD.I?.Anunciar("¡" + j.nombre.ToUpper() + " APROBADO!", "La salida al nivel " + (Partida.nivel + 1) + " está abierta",
			"Sigue la flecha dorada", 3.5f);
	}

	// ------------------------------------------------ Fin del nivel

	IEnumerator SiguienteNivel() {
		Terminando = true;
		var j = Jugador.I;
		if (j != null) j.Bloqueado = true;
		Sonido.Efecto(Sonido.I?.sNivel, 0.9f, 0f);
		HUD.I?.Fundido(0f, 1f, 0.7f);
		yield return new WaitForSecondsRealtime(0.8f);
		Partida.vida = j != null ? j.vida : -1f;
		Partida.nivel++;
		Escenas.Cargar(Escenas.PARTIDA);
	}

	IEnumerator Graduacion() {
		Terminando = true;
		var j = Jugador.I;
		if (j != null) j.Bloqueado = true;
		HUD.I?.Anunciar("¡DEFENSA APROBADA!", "El jurado firma tu acta de grado", "", 3f);
		yield return new WaitForSeconds(2.6f);
		HUD.I?.Fundido(0f, 1f, 0.8f);
		yield return new WaitForSecondsRealtime(0.9f);
		Partida.Terminar(true);
		Escenas.Cargar(Escenas.FINAL);
	}

	public void JugadorMurio() {
		if (Terminando) return;
		StartCoroutine(Derrota());
	}

	IEnumerator Derrota() {
		Terminando = true;
		Sonido.Musica(Sonido.I?.mDerrota);
		HUD.I?.Anunciar("TE QUEMASTE", "Perdiste toda tu energía en el nivel " + Partida.nivel, "Las monedas ganadas se conservan", 3f);
		yield return new WaitForSeconds(2.2f);
		HUD.I?.Fundido(0f, 1f, 0.7f);
		yield return new WaitForSecondsRealtime(0.8f);
		Partida.vida = -1f;
		Partida.Terminar(false);
		Escenas.Cargar(Escenas.FINAL);
	}

	public void Pausar(bool p) {
		if (Terminando && p) return;
		Pausado = p;
		Time.timeScale = p ? 0f : 1f;
		HUD.I?.MostrarPausa(p);
	}

	public void Abandonar() {
		if (Terminando) return;
		Terminando = true;
		Pausado = false;
		Time.timeScale = 1f;
		Partida.rendicion = true;
		Partida.vida = -1f;
		Partida.Terminar(false);
		Escenas.Cargar(Escenas.FINAL);
	}
}
