using UnityEngine;

//Estudiante controlado por el jugador: WASD según la pantalla, ratón para apuntar, clic para atacar, espacio para esquivar.
public class Jugador : MonoBehaviour {

	public static Jugador I;
	public const float RADIO = 0.3f;
	const float ACELERACION = 60f;
	const float VEL_ESQUIVA = 17f;
	const float DURACION_ESQUIVA = 0.17f;
	const float INVULNERABLE_GOLPE = 0.75f;

	public int personaje;
	public Estadisticas est;
	public float vida;
	public Vector2 pos;
	public Vector2 mirar = new Vector2(-0.7071f, -0.7071f);
	public bool Muerto { get; private set; }
	public bool Bloqueado;           //sin control (transiciones, escenas)
	public bool Invencible;          //para las pruebas
	public int disparos, golpesRecibidos;

	Vector2 vel, dirEsquiva, empuje;
	float enfriaDisparo, enfriaEsquiva, tiempoEsquiva, invulnerable, animT, tiempoAtaque, tiempoEstela;
	Cuerpo cuerpo;
	SpritesPersonaje spr;
	Color colorPersonaje;

	public bool Esquivando => tiempoEsquiva > 0f;
	public bool PuedeRecibir => !Muerto && !Esquivando && invulnerable <= 0f && !Bloqueado;
	public float EsquivaLista => enfriaEsquiva <= 0f ? 1f : 1f - enfriaEsquiva / est.enfriamientoEsquiva;

	public static Jugador Crear(int personaje, Vector2 pos, float vida) {
		var go = new GameObject("Jugador");
		var j = go.AddComponent<Jugador>();
		j.personaje = personaje;
		j.est = Estadisticas.Calcular(personaje, Progreso.D.mejoras);
		j.vida = vida < 0f ? j.est.vidaMax : Mathf.Min(vida, j.est.vidaMax);
		j.pos = pos;
		j.spr = Biblioteca.I.personajes[personaje];
		j.colorPersonaje = Personajes.Todos[personaje].color;
		j.cuerpo = Cuerpo.Crear(go.transform, j.spr.quietoFrente[0], 0.9f, true);
		j.cuerpo.silueta.color = new Color(j.colorPersonaje.r, j.colorPersonaje.g, j.colorPersonaje.b, 0.55f);
		go.transform.position = Iso.V3(pos);
		I = j;
		return j;
	}

	void OnDestroy() {
		if (I == this) I = null;
	}

	void Update() {
		float dt = Time.deltaTime;
		if (dt <= 0f) return;
		animT += dt;
		invulnerable -= dt;
		enfriaDisparo -= dt;
		enfriaEsquiva -= dt;
		tiempoAtaque -= dt;
		var m = Mundo.Mapa;

		if (Muerto) {
			cuerpo.Mostrar(spr.derrota, false);
			return;
		}

		Vector2 entrada = Bloqueado ? Vector2.zero : Iso.DesdePantalla(Entrada.Movimiento);

		//Apuntar
		var ap = Bloqueado ? null : Entrada.Apuntado;
		if (ap.HasValue) {
			var d = ap.Value - pos;
			if (d.sqrMagnitude > 0.04f) mirar = d.normalized;
		} else if (entrada.sqrMagnitude > 0.01f && tiempoAtaque <= 0f) mirar = entrada.normalized;

		//Esquiva
		if (!Bloqueado && Entrada.Esquivar && enfriaEsquiva <= 0f && !Esquivando) {
			dirEsquiva = entrada.sqrMagnitude > 0.01f ? entrada.normalized : mirar;
			tiempoEsquiva = DURACION_ESQUIVA;
			enfriaEsquiva = est.enfriamientoEsquiva + DURACION_ESQUIVA;
			Sonido.Efecto(Sonido.I?.sEsquiva, 0.6f);
		}

		if (Esquivando) {
			tiempoEsquiva -= dt;
			var antes = pos;
			pos = m != null ? m.Mover(pos, dirEsquiva * VEL_ESQUIVA * dt, RADIO) : pos + dirEsquiva * VEL_ESQUIVA * dt;
			vel = dirEsquiva * est.velocidad;
			tiempoEstela -= dt;
			if (tiempoEstela <= 0f) {
				tiempoEstela = 0.035f;
				Efectos.Estela(cuerpo.sr, new Color(colorPersonaje.r, colorPersonaje.g, colorPersonaje.b, 0.55f));
			}
			if (tiempoEsquiva <= 0f) invulnerable = Mathf.Max(invulnerable, 0.08f);
		} else {
			vel = Vector2.MoveTowards(vel, entrada * est.velocidad, ACELERACION * dt);
			var mov = vel + empuje;
			pos = m != null ? m.Mover(pos, mov * dt, RADIO) : pos + mov * dt;
		}
		empuje = Vector2.MoveTowards(empuje, Vector2.zero, 30f * dt);

		//Ataque principal (mantener el clic dispara en ráfaga)
		if (!Bloqueado && Entrada.Disparando && enfriaDisparo <= 0f && !Esquivando) Disparar();

		transform.position = Iso.V3(pos);
		Animar(entrada);
	}

	void Disparar() {
		enfriaDisparo = est.cadencia;
		tiempoAtaque = 0.18f;
		disparos++;
		bool critico = personaje == Personajes.RAIDIMIL && Random.value < 0.2f;
		float dano = est.dano * (critico ? 1.8f : 1f) * Random.Range(0.92f, 1.08f);
		float rapidez = personaje == Personajes.CHRISTOPHER ? 17f : 15f;
		var origen = pos + mirar * 0.35f;
		var b = Biblioteca.I;
		var p = Proyectil.Crear(origen, mirar * rapidez, dano, personaje == Personajes.RAIDIMIL ? 0.27f : 0.22f, b.proyectilJugador, true,
			Color.Lerp(colorPersonaje, Color.white, 0.25f), est.alcance / rapidez, critico ? 1.35f : 1f);
		p.critico = critico;
		Sonido.Efecto(Sonido.I?.sDisparo, 0.35f, 0.08f);
	}

	void Animar(Vector2 entrada) {
		var s = Iso.APantalla(mirar);
		bool espalda = s.y > 0.25f;
		bool voltear = s.x < 0f;
		Sprite cuadro;
		if (Esquivando) cuadro = spr.esquiva;
		else if (invulnerable > INVULNERABLE_GOLPE - 0.2f) cuadro = spr.dano;
		else if (tiempoAtaque > 0f) cuadro = espalda ? spr.ataqueEspalda : spr.ataqueFrente;
		else if (vel.sqrMagnitude > 0.5f) cuadro = Cuerpo.Cuadro(espalda ? spr.caminarEspalda : spr.caminarFrente, animT, 10f);
		else cuadro = Cuerpo.Cuadro(espalda ? spr.quietoEspalda : spr.quietoFrente, animT, 2.5f);
		cuerpo.Mostrar(cuadro, voltear);
		//parpadeo mientras es invulnerable tras un golpe
		bool visible = invulnerable <= 0f || Esquivando || Mathf.Repeat(invulnerable, 0.12f) > 0.05f;
		cuerpo.sr.enabled = visible;
	}

	public void Danar(float cantidad, Vector2 desde) {
		if (!PuedeRecibir) return;
		float real = cantidad * (1f - est.defensa);
		golpesRecibidos++;
		if (!Invencible) vida -= real;
		invulnerable = INVULNERABLE_GOLPE;
		var dir = (pos - desde).sqrMagnitude > 0.001f ? (pos - desde).normalized : -mirar;
		empuje = dir * 6f;
		cuerpo.Destellar(1f, new Color(1f, 0.3f, 0.3f));
		Efectos.Numero(pos, real, new Color(1f, 0.35f, 0.35f));
		Efectos.Particulas(pos, new Color(1f, 0.4f, 0.4f), 6, 3f);
		CamaraIso.I?.Temblar(0.18f, 0.2f);
		Sonido.Efecto(Sonido.I?.sDanoJugador, 0.8f);
		if (vida <= 0f) Morir();
	}

	public void Curar(float cantidad) {
		if (Muerto) return;
		float antes = vida;
		vida = Mathf.Min(est.vidaMax, vida + cantidad);
		if (vida > antes) Efectos.Texto(pos, "+" + Mathf.RoundToInt(vida - antes), new Color(0.4f, 1f, 0.5f));
	}

	public void Morir() {
		if (Muerto) return;
		vida = 0f;
		Muerto = true;
		cuerpo.sr.enabled = true;
		CamaraIso.I?.Temblar(0.3f, 0.4f);
		Efectos.Particulas(pos, colorPersonaje, 16, 4f);
		Nivel.I?.JugadorMurio();
	}

	public void Teletransportar(Vector2 p) {
		pos = p;
		vel = Vector2.zero;
		empuje = Vector2.zero;
		transform.position = Iso.V3(pos);
	}

	public SpriteRenderer Sprite => cuerpo.sr;
}
