using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//Las 4 escenas: menú principal, sala de mejoras, partida (HUD) y pantalla final (graduación o derrota)
public static partial class ConstructorProyecto {

	static Biblioteca bib;

	static readonly Color VERDE_UTESA = Hex("2fa84f");
	static readonly Color DORADO = Hex("ffd34d");
	static readonly Color GRIS_BOTON = Hex("3b4466");
	static readonly Color ROJO_BOTON = Hex("b8363a");
	static readonly Color TEXTO_SUAVE = Hex("c8cce0");

	const string TEXTO_CONTROLES =
		"<#ffd34d>W A S D</> o flechas   Moverse (relativo a la pantalla)\n" +
		"<#ffd34d>Ratón</>                Apuntar\n" +
		"<#ffd34d>Clic izquierdo</>       Ataque principal (mantener = ráfaga)\n" +
		"<#ffd34d>Espacio</>              Esquivar (invulnerable un instante)\n" +
		"<#ffd34d>Esc</> o <#ffd34d>P</>              Pausa\n\n" +
		"<#8fd0ff>Consejos</>\n" +
		"· Las marcas en el suelo avisan los ataques: sal antes de que se llenen.\n" +
		"· Las puertas se cierran hasta vencer a todos los enemigos de la sala.\n" +
		"· El café de la cafetería te cura.\n" +
		"· Si pierdes, conservas las monedas: gástalas en la sala de mejoras.";

	// ------------------------------------------------ Utilidades de interfaz

	static RectTransform UI(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null) {
		var go = new GameObject(nombre, typeof(RectTransform));
		go.layer = 5;
		var rt = (RectTransform)go.transform;
		rt.SetParent(padre, false);
		rt.anchorMin = rt.anchorMax = ancla;
		rt.pivot = pivote ?? ancla;
		rt.anchoredPosition = pos;
		rt.sizeDelta = tam;
		return rt;
	}

	static RectTransform Estirar(string nombre, Transform padre, float margen = 0f) {
		var rt = UI(nombre, padre, Vector2.zero, Vector2.zero, Vector2.zero);
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.offsetMin = new Vector2(margen, margen);
		rt.offsetMax = new Vector2(-margen, -margen);
		return rt;
	}

	static Image Imagen(Transform padre, string nombre, Sprite s, Color c, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null) {
		var img = UI(nombre, padre, ancla, pos, tam, pivote).gameObject.AddComponent<Image>();
		Configurar(img, s, c);
		return img;
	}

	static void Configurar(Image img, Sprite s, Color c) {
		img.sprite = s;
		img.color = c;
		img.raycastTarget = false;
		if (s != null && s.border != Vector4.zero) {
			img.type = Image.Type.Sliced;
			img.pixelsPerUnitMultiplier = 4f / 3f;
		}
	}

	static Image Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null, float alfa = 1f) =>
		Imagen(padre, nombre, bib.panel, new Color(1f, 1f, 1f, alfa), ancla, pos, tam, pivote);

	static Image Barra(Transform padre, string nombre, Color c, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null) {
		var img = Imagen(padre, nombre, bib.blanco, c, ancla, pos, tam, pivote);
		img.type = Image.Type.Filled;
		img.fillMethod = Image.FillMethod.Horizontal;
		img.fillOrigin = 0;
		img.fillAmount = 1f;
		return img;
	}

	static TextoPixel Texto(Transform padre, string nombre, string t, int escala, Color c, TextAnchor al, Vector2 ancla, Vector2 pos, Vector2 tam, Vector2? pivote = null) {
		var tx = UI(nombre, padre, ancla, pos, tam, pivote).gameObject.AddComponent<TextoPixel>();
		tx.text = t;
		tx.escala = escala;
		tx.color = c;
		tx.alineacion = al;
		tx.raycastTarget = false;
		return tx;
	}

	static Button Boton(Transform padre, string nombre, string etiqueta, Color c, Vector2 ancla, Vector2 pos, Vector2 tam, int escala = 3) {
		var rt = UI(nombre, padre, ancla, pos, tam);
		var img = rt.gameObject.AddComponent<Image>();
		Configurar(img, bib.boton, Color.white);
		img.raycastTarget = true;
		var b = rt.gameObject.AddComponent<Button>();
		b.targetGraphic = img;
		b.navigation = new Navigation { mode = Navigation.Mode.None };
		var colores = b.colors;
		colores.normalColor = c;
		colores.highlightedColor = Color.Lerp(c, Color.white, 0.3f);
		colores.selectedColor = c;
		colores.pressedColor = Color.Lerp(c, Color.black, 0.3f);
		colores.disabledColor = new Color(0.3f, 0.31f, 0.36f, 1f);
		colores.fadeDuration = 0.05f;
		b.colors = colores;
		var t = Texto(rt, "Etiqueta", etiqueta, escala, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), tam);
		t.ajustar = false;
		return b;
	}

	static Transform NuevoLienzo(string nombre, int orden = 0) {
		var go = new GameObject(nombre, typeof(RectTransform));
		go.layer = 5;
		var c = go.AddComponent<Canvas>();
		c.renderMode = RenderMode.ScreenSpaceOverlay;
		c.sortingOrder = orden;
		c.pixelPerfect = false;
		var cs = go.AddComponent<CanvasScaler>();
		cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		cs.referenceResolution = new Vector2(1280f, 720f);
		cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		cs.matchWidthOrHeight = 1f;
		go.AddComponent<GraphicRaycaster>();
		return go.transform;
	}

	static void SistemaEventos() {
		var go = new GameObject("EventSystem");
		go.AddComponent<EventSystem>();
		go.AddComponent<StandaloneInputModule>();
	}

	static GameObject PanelControles(Transform lienzo, out Button cerrar) {
		var fondo = Imagen(lienzo, "Panel controles", bib.blanco, new Color(0f, 0f, 0f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
		fondo.raycastTarget = true;
		var p = Panel(fondo.transform, "Marco", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 540f));
		Texto(p.transform, "Titulo", "CONTROLES", 4, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(800f, 50f));
		var t = Texto(p.transform, "Texto", TEXTO_CONTROLES, 2, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(760f, 340f), new Vector2(0.5f, 1f));
		t.interlineado = 4;
		cerrar = Boton(p.transform, "Cerrar", "Cerrar", GRIS_BOTON, new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(200f, 50f));
		return fondo.gameObject;
	}

	static Diorama NuevoDiorama(string nombre, Diorama.Tipo tipo, int semilla, Color fondo, bool panear) {
		var go = new GameObject(nombre);
		var d = go.AddComponent<Diorama>();
		d.tipo = tipo;
		d.semilla = semilla;
		d.fondo = fondo;
		d.panear = panear;
		return d;
	}

	// ------------------------------------------------ 00 Menu

	static void CrearEscenaMenu(Biblioteca b) {
		bib = b;
		NuevaEscena();
		var fondo = Hex("1d2b26");
		NuevaCamara(fondo);
		NuevoDiorama("Campus", Diorama.Tipo.Campus, 7, fondo, true);
		var l = NuevoLienzo("Interfaz");
		var menu = l.gameObject.AddComponent<Menu>();

		//viñeta oscura arriba y abajo para que se lea el título
		Imagen(l, "Sombra arriba", bib.blanco, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 226f));
		Imagen(l, "Sombra abajo", bib.blanco, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000f, 70f));
		Texto(l, "Titulo 1", "SOBREVIVIENDO", 8, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 96f)).colorSombra = Hex("1f5a34");
		Texto(l, "Titulo 2", "A LA CARRERA", 6, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(1200f, 66f));
		Texto(l, "Subtitulo", "Un roguelite en el recinto UTESA · Ingeniería en Sistemas", 2, TEXTO_SUAVE, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(1200f, 26f));

		var p = Panel(l, "Botones", new Vector2(0f, 0.5f), new Vector2(40f, -40f), new Vector2(300f, 270f), new Vector2(0f, 0.5f), 0.92f);
		menu.jugar = Boton(p.transform, "Jugar", "JUGAR", VERDE_UTESA, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(240f, 62f), 4);
		menu.controles = Boton(p.transform, "Controles", "CONTROLES", GRIS_BOTON, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(240f, 56f));
		menu.salir = Boton(p.transform, "Salir", "SALIR", ROJO_BOTON, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(240f, 56f));
		menu.record = Texto(l, "Record", "", 2, TEXTO_SUAVE, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(24f, 35f), new Vector2(900f, 30f), new Vector2(0f, 0.5f));
		Texto(l, "Creditos", "Proyecto final · Videojuegos", 2, TEXTO_SUAVE, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-24f, 35f), new Vector2(600f, 30f), new Vector2(1f, 0.5f));
		menu.panelControles = PanelControles(l, out menu.cerrarControles);
		SistemaEventos();
		GuardarEscena(Escenas.MENU);
	}

	// ------------------------------------------------ 01 Sala de Mejoras

	static void CrearEscenaMejoras(Biblioteca b) {
		bib = b;
		NuevaEscena();
		var fondo = Hex("1a1620");
		NuevaCamara(fondo);
		NuevoDiorama("Cafeteria", Diorama.Tipo.Cafeteria, 21, fondo, false);
		var l = NuevoLienzo("Interfaz");
		var sm = l.gameObject.AddComponent<SalaMejoras>();

		Imagen(l, "Sombra arriba", bib.blanco, new Color(0f, 0f, 0f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000f, 76f));
		Texto(l, "Titulo", "SALA DE MEJORAS", 4, DORADO, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24f, -38f), new Vector2(600f, 50f), new Vector2(0f, 0.5f));
		Texto(l, "Ayuda", "Elige a tu protagonista y mejora antes del intento", 2, TEXTO_SUAVE, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(560f, 30f));
		var mon = Panel(l, "Monedas", new Vector2(1f, 1f), new Vector2(-16f, -12f), new Vector2(200f, 52f), new Vector2(1f, 1f));
		Imagen(mon.transform, "Icono", bib.iconoMoneda, Color.white, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(30f, 30f), new Vector2(0f, 0.5f));
		sm.monedas = Texto(mon.transform, "Cantidad", "0", 3, DORADO, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(140f, 40f), new Vector2(1f, 0.5f));

		//tarjetas de personaje (columna izquierda)
		Texto(l, "Protagonista", "PROTAGONISTA", 3, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(24f, -100f), new Vector2(380f, 30f), new Vector2(0f, 0.5f));
		sm.tarjetas = new SalaMejoras.Tarjeta[3];
		for (int i = 0; i < 3; i++) {
			var rt = UI("Tarjeta " + Personajes.Todos[i].nombre, l, new Vector2(0f, 1f), new Vector2(20f, -122f - i * 134f), new Vector2(390f, 124f), new Vector2(0f, 1f));
			var img = rt.gameObject.AddComponent<Image>();
			Configurar(img, bib.panel, Color.white);
			img.raycastTarget = true;
			var bt = rt.gameObject.AddComponent<Button>();
			bt.targetGraphic = img;
			bt.navigation = new Navigation { mode = Navigation.Mode.None };
			var cb = bt.colors;
			cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
			cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
			bt.colors = cb;
			var t = new SalaMejoras.Tarjeta { boton = bt, fondo = img };
			var marco = Imagen(rt, "Marco retrato", bib.panel, Color.white, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(100f, 100f), new Vector2(0f, 0.5f));
			t.retrato = Imagen(marco.transform, "Retrato", bib.personajes[i].retrato, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
			t.retrato.preserveAspect = true;
			t.nombre = Texto(rt, "Nombre", "", 3, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(124f, -22f), new Vector2(256f, 30f), new Vector2(0f, 0.5f));
			t.especialidad = Texto(rt, "Especialidad", "", 2, DORADO, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-14f, -104f), new Vector2(140f, 24f), new Vector2(1f, 0.5f));
			t.datos = Texto(rt, "Datos", "", 2, TEXTO_SUAVE, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(124f, -44f), new Vector2(256f, 76f), new Vector2(0f, 1f));
			t.datos.interlineado = 3;
			sm.tarjetas[i] = t;
		}
		var desc = Panel(l, "Descripcion", new Vector2(0f, 1f), new Vector2(20f, -528f), new Vector2(390f, 104f), new Vector2(0f, 1f), 0.92f);
		sm.descripcion = Texto(desc.transform, "Texto", "", 2, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(362f, 88f));

		//mejoras (columna derecha)
		Texto(l, "Mejoras", "MEJORAS PERMANENTES", 3, Color.white, TextAnchor.MiddleLeft, new Vector2(1f, 1f), new Vector2(-500f, -100f), new Vector2(480f, 30f), new Vector2(0f, 0.5f));
		Texto(l, "Compartidas", "(para los tres)", 2, TEXTO_SUAVE, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-20f, -100f), new Vector2(200f, 30f), new Vector2(1f, 0.5f));
		sm.filas = new SalaMejoras.Fila[4];
		for (int i = 0; i < 4; i++) {
			var p = Panel(l, "Mejora " + Mejoras.Nombres[i], new Vector2(1f, 1f), new Vector2(-20f, -122f - i * 126f), new Vector2(500f, 118f), new Vector2(1f, 1f), 0.94f);
			var f = new SalaMejoras.Fila();
			f.icono = Imagen(p.transform, "Icono", bib.iconosMejora[i], Color.white, new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(36f, 36f), new Vector2(0f, 1f));
			f.nombre = Texto(p.transform, "Nombre", "", 3, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(60f, -26f), new Vector2(260f, 30f), new Vector2(0f, 0.5f));
			f.nivel = Texto(p.transform, "Nivel", "", 2, DORADO, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(14f, -52f), new Vector2(330f, 24f), new Vector2(0f, 0.5f));
			f.nivel.ajustar = false;
			f.efecto = Texto(p.transform, "Efecto", "", 2, TEXTO_SUAVE, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(14f, -64f), new Vector2(350f, 52f), new Vector2(0f, 1f));
			f.efecto.interlineado = 2;
			f.precio = Texto(p.transform, "Precio", "", 2, DORADO, TextAnchor.MiddleCenter, new Vector2(1f, 1f), new Vector2(-75f, -28f), new Vector2(140f, 24f));
			f.comprar = Boton(p.transform, "Comprar", "Comprar", VERDE_UTESA, new Vector2(1f, 1f), new Vector2(-75f, -72f), new Vector2(128f, 46f));
			sm.filas[i] = f;
		}

		//pie
		sm.comenzar = Boton(l, "Comenzar", "COMENZAR INTENTO", VERDE_UTESA, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(330f, 62f), 3);
		sm.menu = Boton(l, "Menu", "Menú", GRIS_BOTON, new Vector2(0f, 0f), new Vector2(20f, 16f), new Vector2(150f, 48f));
		sm.estadisticas = Texto(l, "Estadisticas", "", 2, TEXTO_SUAVE, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-20f, 14f), new Vector2(760f, 24f), new Vector2(1f, 0.5f));
		SistemaEventos();
		GuardarEscena(Escenas.MEJORAS);
	}

	// ------------------------------------------------ 02 Partida

	static void CrearEscenaPartida(Biblioteca b) {
		bib = b;
		NuevaEscena();
		NuevaCamara(Hex("141018"));
		new GameObject("Nivel").AddComponent<Nivel>();
		var l = NuevoLienzo("HUD");
		var h = l.gameObject.AddComponent<HUD>();

		//jugador (arriba a la izquierda)
		var pj = Panel(l, "Jugador", new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(400f, 118f), new Vector2(0f, 1f), 0.9f);
		var marco = Imagen(pj.transform, "Marco", bib.panel, Color.white, new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(76f, 76f), new Vector2(0f, 1f));
		h.retrato = Imagen(marco.transform, "Retrato", bib.personajes[0].retrato, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66f, 66f));
		h.retrato.preserveAspect = true;
		h.nombre = Texto(pj.transform, "Nombre", "", 3, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(96f, -24f), new Vector2(200f, 30f), new Vector2(0f, 0.5f));
		Imagen(pj.transform, "Icono vida", bib.iconoVida, Color.white, new Vector2(0f, 1f), new Vector2(96f, -52f), new Vector2(22f, 22f), new Vector2(0f, 0.5f));
		Imagen(pj.transform, "Fondo vida", bib.blanco, Hex("1a1520"), new Vector2(0f, 1f), new Vector2(124f, -52f), new Vector2(262f, 22f), new Vector2(0f, 0.5f));
		h.barraVidaRetraso = Barra(pj.transform, "Vida retraso", Hex("f0e0a0"), new Vector2(0f, 1f), new Vector2(126f, -52f), new Vector2(258f, 18f), new Vector2(0f, 0.5f));
		h.barraVida = Barra(pj.transform, "Vida", Hex("e8384a"), new Vector2(0f, 1f), new Vector2(126f, -52f), new Vector2(258f, 18f), new Vector2(0f, 0.5f));
		h.textoVida = Texto(pj.transform, "Texto vida", "", 2, Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(255f, -51f), new Vector2(258f, 20f), new Vector2(0.5f, 0.5f));
		Imagen(pj.transform, "Icono esquiva", bib.iconoEsquiva, Color.white, new Vector2(0f, 1f), new Vector2(96f, -78f), new Vector2(18f, 18f), new Vector2(0f, 0.5f));
		Imagen(pj.transform, "Fondo esquiva", bib.blanco, Hex("1a1520"), new Vector2(0f, 1f), new Vector2(124f, -78f), new Vector2(120f, 10f), new Vector2(0f, 0.5f));
		h.esquiva = Barra(pj.transform, "Esquiva", Hex("8fd0ff"), new Vector2(0f, 1f), new Vector2(125f, -78f), new Vector2(118f, 8f), new Vector2(0f, 0.5f));
		Imagen(pj.transform, "Icono monedas", bib.iconoMoneda, Color.white, new Vector2(0f, 1f), new Vector2(256f, -79f), new Vector2(22f, 22f), new Vector2(0f, 0.5f));
		h.monedas = Texto(pj.transform, "Monedas", "0", 3, DORADO, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(284f, -79f), new Vector2(110f, 26f), new Vector2(0f, 0.5f));
		h.monedas.ajustar = false;
		Texto(pj.transform, "Ayuda", "Esc o P: pausa y controles", 2, TEXTO_SUAVE, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(10f, 14f), new Vector2(300f, 20f), new Vector2(0f, 0.5f));

		//nivel, zona y tiempo (arriba al centro)
		var pz = Panel(l, "Zona", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(420f, 92f), new Vector2(0.5f, 1f), 0.85f);
		h.nivel = Texto(pz.transform, "Nivel", "NIVEL 1/5", 2, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(400f, 22f));
		h.zona = Texto(pz.transform, "Zona", "", 3, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(410f, 30f));
		h.zona.ajustar = false;
		Imagen(pz.transform, "Icono reloj", bib.iconoReloj, Color.white, new Vector2(0.5f, 1f), new Vector2(-40f, -76f), new Vector2(18f, 18f), new Vector2(0.5f, 0.5f));
		h.tiempo = Texto(pz.transform, "Tiempo", "00:00", 2, TEXTO_SUAVE, TextAnchor.MiddleLeft, new Vector2(0.5f, 1f), new Vector2(-26f, -76f), new Vector2(120f, 22f), new Vector2(0f, 0.5f));

		//minimapa (arriba a la derecha, girado como la cámara)
		var zm = UI("Minimapa", l, new Vector2(1f, 1f), new Vector2(-120f, -120f), new Vector2(150f, 150f), new Vector2(0.5f, 0.5f));
		zm.localRotation = Quaternion.Euler(0f, 0f, 45f);
		var fm = zm.gameObject.AddComponent<Image>();
		Configurar(fm, bib.blanco, new Color(0.05f, 0.05f, 0.09f, 0.55f));
		var raw = UI("Mapa", zm, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f), new Vector2(0.5f, 0.5f)).gameObject.AddComponent<RawImage>();
		raw.raycastTarget = false;
		h.minimapa = raw;
		h.marcador = Imagen(raw.transform, "Marcador", bib.blanco, Hex("ffd34d"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f)).rectTransform;

		//jefe (abajo al centro)
		var pjf = Panel(l, "Jefe", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(760f, 84f), new Vector2(0.5f, 0f), 0.9f);
		h.panelJefe = pjf.gameObject;
		h.nombreJefe = Texto(pjf.transform, "Nombre", "", 3, Hex("ff8a8a"), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(16f, -22f), new Vector2(360f, 30f), new Vector2(0f, 0.5f));
		h.subJefe = Texto(pjf.transform, "Subtitulo", "", 2, TEXTO_SUAVE, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-16f, -22f), new Vector2(380f, 26f), new Vector2(1f, 0.5f));
		Imagen(pjf.transform, "Fondo barra", bib.blanco, Hex("1a1520"), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(728f, 26f), new Vector2(0.5f, 0f));
		h.barraJefeRetraso = Barra(pjf.transform, "Retraso", Hex("f0e0a0"), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(724f, 22f), new Vector2(0.5f, 0f));
		h.barraJefe = Barra(pjf.transform, "Vida", Hex("c03a6a"), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(724f, 22f), new Vector2(0.5f, 0f));
		var sep = UI("Separadores", pjf.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(724f, 22f), new Vector2(0.5f, 0f));
		for (int i = 1; i < 4; i++) Imagen(sep, "Fase " + i, bib.blanco, Hex("1a1520"), new Vector2(i / 4f, 0.5f), Vector2.zero, new Vector2(4f, 26f), new Vector2(0.5f, 0.5f));
		h.separadores = sep;

		//mira del ratón
		h.mira = Imagen(l, "Mira", bib.mira, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f)).rectTransform;

		//anuncios
		var an = UI("Anuncio", l, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 200f));
		h.anuncio = an.gameObject.AddComponent<CanvasGroup>();
		h.anuncio.blocksRaycasts = false;
		h.anuncio.interactable = false;
		Imagen(an, "Fondo", bib.blanco, new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 170f));
		h.anuncioTitulo = Texto(an, "Titulo", "", 3, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(1000f, 40f));
		h.anuncioSub = Texto(an, "Sub", "", 6, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(1200f, 70f));
		h.anuncioSub.ajustar = false;
		h.anuncioDetalle = Texto(an, "Detalle", "", 2, TEXTO_SUAVE, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1000f, 30f));
		h.mensaje = Texto(l, "Mensaje", "", 3, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(1100f, 40f));

		//pausa
		var pausa = Imagen(l, "Pausa", bib.blanco, new Color(0f, 0f, 0f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
		pausa.raycastTarget = true;
		h.panelPausa = pausa.gameObject;
		var pp = Panel(pausa.transform, "Marco", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380f, 330f));
		Texto(pp.transform, "Titulo", "PAUSA", 5, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(340f, 60f));
		Texto(pp.transform, "Nota", "El tiempo está detenido", 2, TEXTO_SUAVE, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(340f, 24f));
		var bc = Boton(pp.transform, "Continuar", "Continuar", VERDE_UTESA, new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(260f, 54f));
		var bk = Boton(pp.transform, "Controles", "Controles", GRIS_BOTON, new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(260f, 54f));
		var ba = Boton(pp.transform, "Abandonar", "Abandonar intento", ROJO_BOTON, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(260f, 54f), 2);
		UnityEventTools.AddPersistentListener(bc.onClick, h.BotonContinuar);
		UnityEventTools.AddPersistentListener(bk.onClick, h.BotonControles);
		UnityEventTools.AddPersistentListener(ba.onClick, h.BotonAbandonar);
		h.panelControles = PanelControles(l, out var cerrar);
		UnityEventTools.AddPersistentListener(cerrar.onClick, h.BotonControles);

		//fundido a negro
		var fu = Imagen(l, "Fundido", bib.blanco, Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
		h.fundido = fu;
		SistemaEventos();
		GuardarEscena(Escenas.PARTIDA);
	}

	// ------------------------------------------------ 03 Final

	static void CrearEscenaFinal(Biblioteca b) {
		bib = b;
		NuevaEscena();
		NuevaCamara(Hex("120c12"));
		var f = new GameObject("Final").AddComponent<Final>();
		f.graduacion = NuevoDiorama("Auditorio", Diorama.Tipo.Auditorio, 5, Hex("160c10"), false);
		f.derrota = NuevoDiorama("Campus de noche", Diorama.Tipo.Campus, 13, Hex("0c1014"), false);
		var l = NuevoLienzo("Interfaz");
		f.grande = Texto(l, "Grande", "", 6, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(1260f, 80f));
		f.grande.ajustar = false;
		f.grande.colorSombra = Hex("5a3a00");
		var p = Panel(l, "Resumen", new Vector2(1f, 0.5f), new Vector2(-24f, -50f), new Vector2(500f, 540f), new Vector2(1f, 0.5f), 0.95f);
		f.panelResumen = p.gameObject;
		f.titulo = Texto(p.transform, "Titulo", "", 4, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(470f, 46f));
		f.subtitulo = Texto(p.transform, "Subtitulo", "", 2, DORADO, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(470f, 26f));
		f.resumen = Texto(p.transform, "Resumen", "", 2, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(450f, 340f), new Vector2(0.5f, 1f));
		f.resumen.interlineado = 3;
		f.otraVez = Boton(p.transform, "Otra vez", "Nuevo intento", VERDE_UTESA, new Vector2(0.5f, 0f), new Vector2(-112f, 46f), new Vector2(210f, 56f));
		f.menu = Boton(p.transform, "Menu", "Menú principal", GRIS_BOTON, new Vector2(0.5f, 0f), new Vector2(112f, 46f), new Vector2(210f, 56f));
		SistemaEventos();
		GuardarEscena(Escenas.FINAL);
	}
}
