using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

//Interfaz durante la partida: salud, monedas, nivel, zona, tiempo, minimapa, barra del jefe, anuncios y pausa.
public class HUD : MonoBehaviour {

	public static HUD I;

	[Header("Jugador")]
	public Image retrato;
	public TextoPixel nombre, textoVida, monedas, nivel, zona, tiempo;
	public Image barraVida, barraVidaRetraso, esquiva;

	[Header("Jefe")]
	public GameObject panelJefe;
	public TextoPixel nombreJefe, subJefe;
	public Image barraJefe, barraJefeRetraso;
	public RectTransform separadores;

	[Header("Anuncios")]
	public CanvasGroup anuncio;
	public TextoPixel anuncioTitulo, anuncioSub, anuncioDetalle;
	public TextoPixel mensaje;
	public Image fundido;

	[Header("Pausa")]
	public GameObject panelPausa, panelControles;

	[Header("Minimapa")]
	public RawImage minimapa;
	public RectTransform marcador;

	[Header("Mira")]
	public RectTransform mira;

	Jefe jefe;
	float tiempoAnuncio, tiempoMensaje, vidaMostrada = -1f, jefeMostrado = 1f;
	Texture2D texMapa;
	Mapa mapa;
	readonly HashSet<int> visitadas = new HashSet<int>();
	Coroutine rutinaFundido;

	void Awake() {
		I = this;
		if (panelJefe != null) panelJefe.SetActive(false);
		if (panelPausa != null) panelPausa.SetActive(false);
		if (panelControles != null) panelControles.SetActive(false);
		if (anuncio != null) anuncio.alpha = 0f;
		if (mensaje != null) mensaje.text = "";
	}

	void OnDestroy() {
		if (I == this) I = null;
		if (texMapa != null) Destroy(texMapa);
		Cursor.visible = true;
	}

	void Start() {
		var b = Biblioteca.I;
		int p = Partida.personaje;
		if (retrato != null) retrato.sprite = b.personajes[p].retrato;
		if (nombre != null) nombre.text = Personajes.Todos[p].nombre.ToUpper();
		if (nombre != null) nombre.color = Color.Lerp(Personajes.Todos[p].color, Color.white, 0.3f);
	}

	void Update() {
		float dt = Time.unscaledDeltaTime;
		var j = Jugador.I;
		if (j != null) {
			float frac = Mathf.Clamp01(j.vida / j.est.vidaMax);
			if (vidaMostrada < 0f) vidaMostrada = frac;
			vidaMostrada = frac < vidaMostrada ? Mathf.MoveTowards(vidaMostrada, frac, dt * 0.6f) : frac;
			if (barraVida != null) barraVida.fillAmount = frac;
			if (barraVidaRetraso != null) barraVidaRetraso.fillAmount = vidaMostrada;
			if (textoVida != null) textoVida.text = Mathf.CeilToInt(j.vida) + " / " + Mathf.RoundToInt(j.est.vidaMax);
			if (esquiva != null) esquiva.fillAmount = j.EsquivaLista;
			if (marcador != null && mapa != null) {
				var r = minimapa.rectTransform.rect;
				marcador.anchoredPosition = new Vector2((j.pos.x / mapa.ancho - 0.5f) * r.width, (j.pos.y / mapa.alto - 0.5f) * r.height);
			}
		}
		//mira del ratón (el cursor del sistema se oculta mientras se juega)
		bool pausado = Nivel.I != null && Nivel.I.Pausado;
		Cursor.visible = pausado || Application.isBatchMode;
		if (mira != null) {
			mira.gameObject.SetActive(!pausado);
			var lienzo = (RectTransform)mira.parent;
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, Input.mousePosition, null, out var local)) mira.localPosition = local;
		}
		if (monedas != null) monedas.text = Progreso.Monedas.ToString();
		if (nivel != null) nivel.text = "NIVEL " + Partida.nivel + "/" + Partida.NIVELES;
		if (zona != null) zona.text = Partida.DefZona.nombre;
		if (tiempo != null) tiempo.text = Formato(Partida.tiempo);

		if (jefe != null && panelJefe != null && panelJefe.activeSelf) {
			float f = jefe.Fraccion;
			barraJefe.fillAmount = f;
			jefeMostrado = f < jefeMostrado ? Mathf.MoveTowards(jefeMostrado, f, dt * 0.4f) : f;
			if (barraJefeRetraso != null) barraJefeRetraso.fillAmount = jefeMostrado;
			if (jefe is JefeDefensa d && d.fase >= 0 && d.fase < 4) {
				subJefe.text = "Fase " + (d.fase + 1) + " de 4 · " + Zonas.Todas[JefeDefensa.IndiceProfesor(Partida.orden[d.fase])].jefe;
			}
		}

		if (anuncio != null && tiempoAnuncio > 0f) {
			tiempoAnuncio -= dt;
			anuncio.alpha = Mathf.Clamp01(tiempoAnuncio / 0.5f);
		}
		if (mensaje != null && tiempoMensaje > 0f) {
			tiempoMensaje -= dt;
			var c = mensaje.color;
			c.a = Mathf.Clamp01(tiempoMensaje / 0.4f);
			mensaje.color = c;
		}
	}

	public static string Formato(float s) {
		int t = Mathf.FloorToInt(s);
		return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
	}

	public void Anunciar(string titulo, string sub, string detalle, float duracion) {
		if (anuncio == null) return;
		anuncioTitulo.text = titulo;
		anuncioSub.text = sub;
		anuncioDetalle.text = detalle;
		anuncio.alpha = 1f;
		tiempoAnuncio = duracion;
	}

	public void Mensaje(string texto, Color color) {
		if (mensaje == null) return;
		mensaje.text = texto;
		mensaje.color = color;
		tiempoMensaje = 2.6f;
	}

	public void MostrarJefe(Jefe j) {
		jefe = j;
		jefeMostrado = 1f;
		if (panelJefe == null) return;
		panelJefe.SetActive(true);
		nombreJefe.text = j.nombre.ToUpper();
		subJefe.text = j.subtitulo;
		if (separadores != null) {
			for (int i = 0; i < separadores.childCount; i++) separadores.GetChild(i).gameObject.SetActive(j.Segmentos > 1);
		}
	}

	public void OcultarJefe() {
		if (panelJefe != null) panelJefe.SetActive(false);
	}

	public void MostrarPausa(bool p) {
		if (panelPausa != null) panelPausa.SetActive(p);
		if (!p && panelControles != null) panelControles.SetActive(false);
	}

	// Botones de la pausa
	public void BotonContinuar() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.6f, 0f);
		Nivel.I?.Pausar(false);
	}

	public void BotonControles() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.6f, 0f);
		if (panelControles != null) panelControles.SetActive(!panelControles.activeSelf);
	}

	public void BotonAbandonar() {
		Sonido.Efecto(Sonido.I?.sBoton, 0.6f, 0f);
		Nivel.I?.Abandonar();
	}

	public void Fundido(float desde, float hasta, float duracion) {
		if (fundido == null) return;
		if (rutinaFundido != null) StopCoroutine(rutinaFundido);
		rutinaFundido = StartCoroutine(Fundir(desde, hasta, duracion));
	}

	IEnumerator Fundir(float desde, float hasta, float duracion) {
		fundido.gameObject.SetActive(true);
		float t = 0f;
		while (t < duracion) {
			t += Time.unscaledDeltaTime;
			fundido.color = new Color(0f, 0f, 0f, Mathf.Lerp(desde, hasta, t / duracion));
			yield return null;
		}
		fundido.color = new Color(0f, 0f, 0f, hasta);
		if (hasta <= 0f) fundido.gameObject.SetActive(false);
	}

	// ------------------------------------------------ Minimapa

	public void PrepararMapa(Mapa m) {
		mapa = m;
		visitadas.Clear();
		if (minimapa == null) return;
		if (texMapa != null) Destroy(texMapa);
		texMapa = new Texture2D(m.ancho, m.alto, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
		var vacio = new Color32[m.ancho * m.alto];
		texMapa.SetPixels32(vacio);
		texMapa.Apply();
		minimapa.texture = texMapa;
		//conserva la proporción del mapa dentro de un cuadro de 150 x 150
		float lado = 150f / Mathf.Max(m.ancho, m.alto);
		minimapa.rectTransform.sizeDelta = new Vector2(m.ancho * lado, m.alto * lado);
	}

	public void RevelarSala(SalaDatos s) {
		if (mapa == null || texMapa == null) return;
		visitadas.Add(s.indice);
		var px = texMapa.GetPixels32();
		//la sala visitada, las vecinas (atenuadas) y los pasillos entre ellas
		foreach (var otra in mapa.salas) {
			bool visitada = visitadas.Contains(otra.indice);
			bool vecina = !visitada && EsVecina(otra);
			if (!visitada && !vecina) continue;
			Color32 suelo = otra.tipo == TipoSala.Jefe ? new Color32(220, 70, 70, 255) :
				otra.tipo == TipoSala.Entrada ? new Color32(110, 200, 120, 255) :
				otra.tipo == TipoSala.Descanso ? new Color32(230, 190, 90, 255) : new Color32(200, 205, 225, 255);
			if (!visitada) suelo = new Color32((byte)(suelo.r / 2), (byte)(suelo.g / 2), (byte)(suelo.b / 2), 200);
			if (otra.indice == s.indice) suelo = new Color32(255, 255, 255, 255);
			for (int y = otra.rect.yMin; y < otra.rect.yMax; y++)
				for (int x = otra.rect.xMin; x < otra.rect.xMax; x++) {
					var c = mapa.c[x, y];
					px[y * mapa.ancho + x] = c == Celda.Muro ? new Color32(30, 30, 45, 255) : suelo;
				}
		}
		//pasillos de las salas visitadas
		for (int y = 0; y < mapa.alto; y++) for (int x = 0; x < mapa.ancho; x++) {
			if (mapa.sala[x, y] >= 0 || mapa.c[x, y] != Celda.Suelo) continue;
			if (CercaDeVisitada(x, y)) px[y * mapa.ancho + x] = new Color32(150, 150, 165, 255);
		}
		texMapa.SetPixels32(px);
		texMapa.Apply();
	}

	bool EsVecina(SalaDatos otra) {
		foreach (int v in visitadas) {
			var s = mapa.salas[v];
			foreach (var p in s.puertas) if (p.vecina == otra.indice) return true;
		}
		return false;
	}

	bool CercaDeVisitada(int x, int y) {
		foreach (int v in visitadas) {
			var r = mapa.salas[v].rect;
			int dx = x < r.xMin ? r.xMin - x : x >= r.xMax ? x - r.xMax + 1 : 0;
			int dy = y < r.yMin ? r.yMin - y : y >= r.yMax ? y - r.yMax + 1 : 0;
			if ((dx == 0 && dy <= Generador.SLOT / 2) || (dy == 0 && dx <= Generador.SLOT / 2)) {
				if (dx <= Generador.SLOT / 2 && dy <= Generador.SLOT / 2) return true;
			}
		}
		return false;
	}
}
