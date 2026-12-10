using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

//Prueba automática en modo Play: menú, controles, sala de mejoras (compras), los tres protagonistas,
//movimiento relativo a la pantalla, disparo, esquiva, una sala de combate real, los cinco jefes con sus
//especiales, la salida que se abre tras cada jefe, la Defensa Final por fases, la graduación, la derrota
//con mapa nuevo, la pausa, la dificultad y el generador de mapas. También toma capturas.
//La persistencia de las mejoras se prueba en un segundo proceso de Unity (PruebaAutomatica.Persistencia).
//Uso: Unity -batchmode -projectPath . -executeMethod PruebaAutomatica.Ejecutar   (sin -quit)
public static class PruebaAutomatica {

	const string CAPTURAS = "Documentacion/capturas";
	const string ARCHIVO = "progreso_prueba.json";

	static IEnumerator<float> pasos;
	static double siguiente;
	static string salida;
	static readonly List<string> resultados = new List<string>();
	static readonly List<string> errores = new List<string>();
	static int fallos;
	static bool escuchando;

	[MenuItem("Carrera/Prueba automática")]
	public static void Ejecutar() => Iniciar(Pasos(), true, "Logs/prueba.txt");

	[MenuItem("Carrera/Prueba de persistencia (segundo proceso)")]
	public static void Persistencia() => Iniciar(PasosPersistencia(), false, "Logs/prueba_persistencia.txt");

	static void Iniciar(IEnumerator<float> p, bool borrar, string archivo) {
		EditorSettings.enterPlayModeOptionsEnabled = true;
		EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
		Directory.CreateDirectory(CAPTURAS);
		Progreso.NombreArchivo = ARCHIVO;
		Progreso.Descartar();
		if (borrar) Progreso.Borrar();
		EditorSceneManager.OpenScene("Assets/Scenes/" + Escenas.MENU + ".unity");
		if (!escuchando) {
			escuchando = true;
			Application.logMessageReceived += (msg, pila, tipo) => {
				if ((tipo == LogType.Exception || tipo == LogType.Error || tipo == LogType.Assert) && !pila.Contains("UnityEditor.Search")) errores.Add(msg + "\n" + pila);
			};
		}
		resultados.Clear();
		errores.Clear();
		fallos = 0;
		salida = archivo;
		pasos = p;
		siguiente = EditorApplication.timeSinceStartup + 0.5;
		EditorApplication.update += Avanzar;
		EditorApplication.EnterPlaymode();
	}

	static void Avanzar() {
		if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < siguiente) return;
		bool sigue;
		try {
			sigue = pasos.MoveNext();
		} catch (Exception e) {
			Revisar(false, "Excepción en la prueba: " + e);
			sigue = false;
		}
		if (sigue) {
			siguiente = EditorApplication.timeSinceStartup + pasos.Current;
			return;
		}
		EditorApplication.update -= Avanzar;
		Entrada.DejarDeSimular();
		Time.timeScale = 1f;
		foreach (var e in errores.Distinct()) Revisar(false, "Error en consola: " + e);
		resultados.Add(fallos == 0 ? "RESULTADO: TODO OK" : "RESULTADO: " + fallos + " FALLOS");
		Directory.CreateDirectory("Logs");
		File.WriteAllLines(salida, resultados);
		Debug.Log("PRUEBA\n" + string.Join("\n", resultados));
		EditorSettings.enterPlayModeOptionsEnabled = false;
		EditorApplication.ExitPlaymode();
		Progreso.NombreArchivo = "progreso.json";
		Progreso.Descartar();
		if (Application.isBatchMode) EditorApplication.Exit(fallos == 0 ? 0 : 1);
	}

	static void Revisar(bool ok, string que) {
		resultados.Add((ok ? "[OK]    " : "[FALLA] ") + que);
		if (!ok) fallos++;
	}

	static void Nota(string que) => resultados.Add("        " + que);

	static string Escena => SceneManager.GetActiveScene().name;

	// ------------------------------------------------ Ayudas

	//Espera (en tiempo real) hasta que se cumpla la condición
	static IEnumerable<float> Hasta(Func<bool> c, float max) {
		double fin = EditorApplication.timeSinceStartup + max;
		while (!c() && EditorApplication.timeSinceStartup < fin) yield return 0.1f;
	}

	static IEnumerable<float> CargarEscena(string nombre, float max = 10f) {
		foreach (var w in Hasta(() => Escena == nombre, max)) yield return w;
		yield return 0.6f;
	}

	static void Pulsar(Button b) {
		b.onClick.Invoke();
	}

	//Apunta al enemigo (o jefe) más cercano, dispara si lo ve y se acerca si está lejos
	static void Combatir(Vector2 refugio) {
		var j = Jugador.I;
		if (j == null) return;
		Entrada.Simulando = true;
		IObjetivo mejor = null;
		float dmin = float.MaxValue;
		foreach (var o in Objetivos.Lista) {
			if (!o.Golpeable) continue;
			float d = (o.Pos - j.pos).sqrMagnitude;
			if (d < dmin) { dmin = d; mejor = o; }
		}
		if (mejor == null) {
			Entrada.disparoSimulado = false;
			var r = refugio - j.pos;
			Entrada.movimientoSimulado = r.magnitude > 1f ? Iso.APantalla(r.normalized) : Vector2.zero;
			return;
		}
		Entrada.apuntarSimulado = mejor.Pos;
		bool ve = Mundo.Mapa.Visible(j.pos, mejor.Pos);
		Entrada.disparoSimulado = ve;
		var dir = mejor.Pos - j.pos;
		Entrada.movimientoSimulado = !ve || dir.magnitude > j.est.alcance * 0.75f ? Iso.APantalla(dir.normalized) : Vector2.zero;
	}

	static void Quieto() {
		Entrada.movimientoSimulado = Vector2.zero;
		Entrada.disparoSimulado = false;
	}

	//Punto dentro de una sala, a unas celdas de una de sus puertas
	static Vector2 JuntoAPuerta(SalaDatos s, int celdas, bool salidaDelNivel = false) {
		var p = s.puertas.FirstOrDefault(x => salidaDelNivel ? x.vecina == -1 : x.vecina >= 0) ?? s.puertas[0];
		return Mapa.CentroDe(p.celdas[1]) - (Vector2)p.dir * celdas;
	}

	static void Foto(string nombre) {
		const int ANCHO = 1280, ALTO = 720;
		var principal = CamaraIso.I != null ? CamaraIso.I.cam : Camera.main;
		if (principal == null) return;
		if (Jugador.I != null) Jugador.I.Sprite.enabled = true;
		principal.Render();
		var go = new GameObject("Camara de captura");
		var foto = go.AddComponent<Camera>();
		foto.clearFlags = CameraClearFlags.SolidColor;
		foto.backgroundColor = Color.black;
		foto.cullingMask = 1 << 5;
		foto.orthographic = true;
		foto.transform.position = new Vector3(0f, -1000f, 0f);
		var rt = new RenderTexture(ANCHO, ALTO, 24);
		foto.targetTexture = rt;
		var lienzos = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
		var capas = new Dictionary<Transform, int>();
		foreach (var l in lienzos) {
			foreach (var t in l.GetComponentsInChildren<Transform>(true)) { capas[t] = t.gameObject.layer; t.gameObject.layer = 5; }
			l.renderMode = RenderMode.ScreenSpaceCamera;
			l.worldCamera = foto;
			l.planeDistance = 1f;
		}
		Canvas.ForceUpdateCanvases();
		foto.Render();
		RenderTexture.active = rt;
		var tex = new Texture2D(ANCHO, ALTO, TextureFormat.RGB24, false);
		tex.ReadPixels(new Rect(0, 0, ANCHO, ALTO), 0, 0);
		tex.Apply();
		File.WriteAllBytes(CAPTURAS + "/" + nombre + ".png", tex.EncodeToPNG());
		Object.DestroyImmediate(tex);
		RenderTexture.active = null;
		foreach (var l in lienzos) {
			l.renderMode = RenderMode.ScreenSpaceOverlay;
			l.worldCamera = null;
		}
		foreach (var kv in capas) if (kv.Key != null) kv.Key.gameObject.layer = kv.Value;
		foto.targetTexture = null;
		rt.Release();
		Object.DestroyImmediate(go);
	}

	static string Texto(Button b) => b.GetComponentInChildren<TextoPixel>().text;

	//Centra la cámara entre dos puntos (para que el jugador y el jefe salgan en la captura)
	static void Encuadrar(Vector2 a, Vector2 b) {
		if (CamaraIso.I != null) CamaraIso.I.Fijar((a + b) * 0.5f);
	}

	// ------------------------------------------------ Recorrido principal

	static IEnumerator<float> Pasos() {
		yield return 1.5f;
		Revisar(Progreso.NombreArchivo == ARCHIVO, "La prueba usa un archivo de guardado propio (" + Progreso.Ruta + ")");
		if (Progreso.NombreArchivo != ARCHIVO) yield break;
		CamaraIso.AspectoForzado = 16f / 9f;
		yield return 0.5f;

		// ---------------- Menú principal
		var menu = Object.FindAnyObjectByType<Menu>();
		Revisar(menu != null && Escena == Escenas.MENU, "El juego abre en el menú principal (escena «" + Escenas.MENU + "»)");
		Revisar(Texto(menu.jugar) == "JUGAR" && Texto(menu.controles) == "CONTROLES" && Texto(menu.salir) == "SALIR", "El menú tiene Jugar, Controles y Salir");
		Revisar(Object.FindObjectsByType<Figura>().Length == 3, "Los tres protagonistas aparecen en el campus del menú");
		Foto("01_menu");
		Pulsar(menu.controles);
		yield return 0.3f;
		Revisar(menu.panelControles.activeSelf, "El botón Controles muestra los controles");
		Foto("02_controles");
		Pulsar(menu.cerrarControles);
		yield return 0.2f;
		Revisar(!menu.panelControles.activeSelf, "Los controles se cierran");

		// ---------------- Sala de mejoras
		Progreso.D.monedas = 400;   //monedas de partida para probar las compras
		Pulsar(menu.jugar);
		foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
		var sm = Object.FindAnyObjectByType<SalaMejoras>();
		Revisar(sm != null, "Jugar lleva a la sala de mejoras");
		bool filas = sm.filas.Length == 4 && sm.filas.All(f => f.precio.text.Contains(Mejoras.Precio(0).ToString()) && f.nivel.text.Contains("Nivel 0/10") && f.efecto.text.Contains("→"));
		Revisar(filas, "Cada mejora muestra precio, nivel actual y efecto antes de comprar (" + sm.filas[0].precio.text + " · " + sm.filas[0].nivel.text + " · " + sm.filas[0].efecto.text.Replace("\n", " / ") + ")");
		int antes = Progreso.Monedas;
		bool compra = sm.Comprar(Mejoras.SALUD);
		Revisar(compra && Progreso.NivelMejora(Mejoras.SALUD) == 1 && Progreso.Monedas == antes - Mejoras.Precio(0), "Comprar Salud máxima: nivel 1 y cuesta " + Mejoras.Precio(0) + " monedas (" + antes + " → " + Progreso.Monedas + ")");
		sm.Comprar(Mejoras.DANO);
		sm.Comprar(Mejoras.SALUD);
		Revisar(sm.filas[Mejoras.SALUD].nivel.text.Contains("Nivel 2/10") && Progreso.NivelMejora(Mejoras.DANO) == 1, "La fila se actualiza tras comprar (Salud nivel 2, Daño nivel 1)");
		var guardado = File.Exists(Progreso.Ruta) ? File.ReadAllText(Progreso.Ruta) : "";
		var leido = guardado.Length > 0 ? JsonUtility.FromJson<DatosGuardados>(guardado) : null;
		Revisar(leido != null && leido.mejoras[0] == 2 && leido.mejoras[1] == 1 && leido.monedas == Progreso.Monedas, "La compra se guarda en disco al instante (" + Path.GetFileName(Progreso.Ruta) + ")");
		int quedan = Progreso.Monedas;
		Progreso.D.monedas = 0;
		sm.Refrescar();
		Revisar(!sm.filas[Mejoras.VELOCIDAD].comprar.interactable && !sm.Comprar(Mejoras.VELOCIDAD), "Sin monedas suficientes no se puede comprar");
		Progreso.D.monedas = quedan;
		sm.Refrescar();
		sm.Seleccionar(0);
		yield return 0.3f;
		Foto("03_sala_de_mejoras");

		// ---------------- Los tres protagonistas
		for (int p = 0; p < 3; p++) {
			var def = Personajes.Todos[p];
			sm = Object.FindAnyObjectByType<SalaMejoras>();
			Pulsar(sm.tarjetas[p].boton);
			yield return 0.2f;
			Revisar(sm.seleccionado == p && sm.tarjetas[p].nombre.text == def.nombre.ToUpper(), "Se puede elegir a " + def.nombre + " en la sala de mejoras");
			if (p == 2) Foto("04_eleccion_raidimil");
			Pulsar(sm.comenzar);
			foreach (var w in Hasta(() => Escena == Escenas.PARTIDA && Jugador.I != null, 10f)) yield return w;
			yield return 1.2f;
			var j = Jugador.I;
			var spr = Biblioteca.I.personajes[p];
			Revisar(j != null && Partida.personaje == p && j.personaje == p, "La partida empieza con " + def.nombre);
			if (j == null) yield break;
			Revisar(spr.quietoFrente.Concat(spr.quietoEspalda).Concat(spr.caminarFrente).Concat(spr.caminarEspalda).Contains(j.Sprite.sprite), def.nombre + " usa su propio sprite (" + j.Sprite.sprite.name + ")");
			var e = Estadisticas.Calcular(p, Progreso.D.mejoras);
			Revisar(Mathf.Approximately(j.est.vidaMax, e.vidaMax) && j.est.vidaMax > def.vida, "Las mejoras se aplican a " + def.nombre + " (vida " + def.vida + " → " + j.est.vidaMax + ")");
			Revisar(Partida.nivel == 1 && Partida.Zona == Partida.orden[0] && Partida.orden[4] == ZonaId.Auditorio, "Empieza en el nivel 1 (" + Partida.DefZona.nombre + "); el Auditorio es el nivel 5");
			if (p == 0) {
				var hud = HUD.I;
				Revisar(hud.nivel.text == "NIVEL 1/5" && hud.zona.text == Partida.DefZona.nombre && hud.tiempo.text.StartsWith("00:0") && hud.textoVida.text.Contains("/") && hud.monedas.text == Progreso.Monedas.ToString(),
					"El HUD muestra vida (" + hud.textoVida.text + "), monedas (" + hud.monedas.text + "), nivel, zona (" + hud.zona.text + ") y tiempo (" + hud.tiempo.text + ")");
				yield return 2.5f;
				Foto("05_inicio_nivel1");
			}

			//Movimiento relativo a la pantalla
			Entrada.Simulando = true;
			var ini = j.pos;
			Entrada.movimientoSimulado = Vector2.right;
			yield return 0.4f;
			var d1 = j.pos - ini;
			ini = j.pos;
			Entrada.movimientoSimulado = Vector2.up;
			yield return 0.4f;
			var d2 = j.pos - ini;
			Quieto();
			Revisar(d1.magnitude > 0.5f && Vector2.Dot(d1.normalized, Iso.Derecha) > 0.9f && d2.magnitude > 0.5f && Vector2.Dot(d2.normalized, Iso.Arriba) > 0.9f,
				"D mueve a la derecha de la pantalla y W hacia arriba (" + d1.magnitude.ToString("0.0") + " y " + d2.magnitude.ToString("0.0") + " u)");

			//Disparo hacia el ratón
			int disparos = j.disparos;
			Entrada.apuntarSimulado = j.pos - Iso.Arriba * 3f;
			Entrada.disparoSimulado = true;
			yield return 0.15f;
			var bala = Proyectil.Activos.FirstOrDefault(b => b.delJugador);
			bool haciaRaton = bala != null && Vector2.Dot(bala.vel.normalized, -Iso.Arriba) > 0.9f;
			yield return 0.6f;
			Quieto();
			Revisar(j.disparos >= disparos + 2 && haciaRaton, "El clic izquierdo dispara hacia el puntero (" + (j.disparos - disparos) + " disparos manteniendo pulsado)");

			//Esquiva
			ini = j.pos;
			Entrada.movimientoSimulado = Vector2.left;
			Entrada.SimularEsquiva();
			yield return 0.05f;
			bool esquivando = j.Esquivando && !j.PuedeRecibir;
			yield return 0.3f;
			Quieto();
			Revisar(esquivando && (j.pos - ini).magnitude > 1.2f, "Espacio esquiva: impulso de " + (j.pos - ini).magnitude.ToString("0.0") + " u y sin recibir daño durante la esquiva");

			if (p < 2) {
				Nivel.I.Abandonar();
				foreach (var w in CargarEscena(Escenas.FINAL)) yield return w;
				var fin = Object.FindAnyObjectByType<Final>();
				foreach (var w in Hasta(() => fin.listo, 8f)) yield return w;
				Revisar(fin.resumen.text.Contains(def.nombre), "El resumen final indica el personaje usado (" + def.nombre + ")");
				Pulsar(fin.otraVez);
				foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
			}
		}

		// ---------------- Partida completa con Raidimil
		var nivel = Nivel.I;
		var jug = Jugador.I;
		jug.Invencible = true;

		//Sala de combate real del nivel 1
		var combate = nivel.salas.Where(s => s.datos.tipo == TipoSala.Combate).OrderBy(s => (s.datos.CentroMundo - jug.pos).sqrMagnitude).First();
		jug.Teletransportar(JuntoAPuerta(combate.datos, 3));
		foreach (var w in Hasta(() => nivel.salaActual == combate && combate.activa, 3f)) yield return w;
		var puerta = combate.datos.puertas[0];
		Revisar(combate.activa && nivel.mapa.cerrada[puerta.celdas[1].x, puerta.celdas[1].y], "Al entrar en una sala de combate se cierran las puertas");
		int eliminados = Partida.enemigosEliminados;
		bool foto = false;
		Time.timeScale = 2f;
		double finCombate = EditorApplication.timeSinceStartup + 120.0;
		while (!combate.completada && EditorApplication.timeSinceStartup < finCombate) {
			Combatir(combate.datos.CentroMundo);
			if (!foto && Enemigo.Vivos >= 3) {
				yield return 0.6f;
				Quieto();
				Foto("06_combate");
				foto = true;
			}
			yield return 0.1f;
		}
		Quieto();
		Time.timeScale = 1f;
		Revisar(combate.completada && Partida.enemigosEliminados > eliminados, "La sala se completa al eliminar a todos los enemigos (" + (Partida.enemigosEliminados - eliminados) + " eliminados, " + combate.oleadas + " oleada/s)");
		yield return 0.5f;
		Revisar(!nivel.mapa.cerrada[puerta.celdas[1].x, puerta.celdas[1].y], "Las puertas se abren al completar la sala");
		//recoger las monedas
		for (int i = 0; i < 20; i++) { Combatir(combate.datos.CentroMundo); yield return 0.1f; }
		Quieto();
		yield return 1f;
		Revisar(Partida.monedasGanadas > 0, "Los enemigos sueltan monedas y se recogen (" + Partida.monedasGanadas + " en este intento)");

		// ---------------- Jefes de los niveles 1 a 4
		var especiales = new Dictionary<ZonaId, string[]> {
			{ ZonaId.Programacion, new[] { "VentanasCodigo", "Llaves", "Programación 2" } },
			{ ZonaId.Biblioteca, new[] { "PilaLibros", "ArbolNodos", "VentanasVioletas", "Paralelo" } },
			{ ZonaId.Redes, new[] { "RutaPaquete", "Antena", "Ciberseguridad" } },
			{ ZonaId.Computos, new[] { "Cronograma", "ListaTareas", "Ingeniería de Software" } },
		};
		for (int L = 1; L <= 4; L++) {
			nivel = Nivel.I;
			jug = Jugador.I;
			jug.Invencible = true;
			var zona = Partida.Zona;
			var def = Partida.DefZona;
			var m = nivel.mapa;
			var ex = m.salida;
			Revisar(ex != null && m.cerrada[ex.celdas[1].x, ex.celdas[1].y] && !m.Transitable(ex.celdas[1].x, ex.celdas[1].y),
				"Nivel " + L + " (" + def.nombre + "): la salida está cerrada mientras el jefe siga en pie");
			var salaJefe = nivel.salas[m.salaJefe];
			Jefe.Registro.Clear();
			jug.Teletransportar(JuntoAPuerta(salaJefe.datos, 3));
			foreach (var w in Hasta(() => Jefe.Activo != null && Jefe.Activo.Peleando, 12f)) yield return w;
			var jefe = Jefe.Activo;
			Revisar(jefe != null && jefe.nombre == def.jefe && HUD.I.panelJefe.activeSelf, "Aparece el jefe " + def.jefe + " con su barra de vida");
			if (jefe == null) yield break;
			Time.timeScale = 3f;
			var esperadas = especiales[zona];
			bool escudoProbado = false, ventanaProbada = false;
			int fotos = 0;
			double fin = EditorApplication.timeSinceStartup + 50.0;
			while (EditorApplication.timeSinceStartup < fin && !(esperadas.All(h => Jefe.Registro.Contains(h)) && fotos >= 2 && (zona != ZonaId.Redes || ventanaProbada))) {
				//esquivar en círculo alrededor del centro de la arena
				var c = salaJefe.datos.CentroMundo;
				float ang = (float)EditorApplication.timeSinceStartup * 0.9f;
				var meta = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 4f;
				var r = meta - jug.pos;
				Entrada.Simulando = true;
				Entrada.movimientoSimulado = r.magnitude > 0.5f ? Iso.APantalla(r.normalized) : Vector2.zero;
				Entrada.apuntarSimulado = jefe.Pos;
				Entrada.disparoSimulado = false;
				if (fotos == 0 && Jefe.Registro.Count >= 2) { Encuadrar(jug.pos, jefe.Pos); Foto("07_jefe_" + L + "_" + Carpeta(def.jefe) + "_a"); fotos++; }
				if (fotos == 1 && Jefe.Registro.Contains(esperadas.Last())) { yield return 0.5f; Encuadrar(jug.pos, jefe.Pos); Foto("07_jefe_" + L + "_" + Carpeta(def.jefe) + "_especial"); fotos++; }
				//Ciberseguridad: el escudo bloquea y luego hay una ventana de contraataque
				if (zona == ZonaId.Redes && jefe.invulnerable && !escudoProbado) {
					float v0 = jefe.vida;
					jefe.Golpear(50f, Vector2.zero, false);
					Revisar(Mathf.Approximately(jefe.vida, v0), "Gioberty: el escudo de Ciberseguridad bloquea el daño");
					escudoProbado = true;
				}
				if (zona == ZonaId.Redes && escudoProbado && !ventanaProbada && !jefe.invulnerable && jefe.multiplicador > 1.01f) {
					float v0 = jefe.vida;
					jefe.Golpear(10f, Vector2.zero, false);
					Revisar(v0 - jefe.vida > 14f, "Gioberty: tras apagarse el escudo hay ventana de contraataque (10 de daño → " + (v0 - jefe.vida).ToString("0") + ")");
					ventanaProbada = true;
				}
				yield return 0.1f;
			}
			Quieto();
			var vistas = esperadas.Where(h => Jefe.Registro.Contains(h)).ToList();
			Revisar(vistas.Count == esperadas.Length, def.jefe + ": usa " + string.Join(", ", esperadas) + " (vistas: " + string.Join(", ", Jefe.Registro.Distinct()) + ")");
			Revisar(jefe.iteraciones >= 1, def.jefe + ": el patrón se repite en bucle (" + jefe.iteraciones + " vueltas)");
			//daño real del jugador
			float vidaAntes = jefe.vida;
			for (int i = 0; i < 25; i++) { Combatir(salaJefe.datos.CentroMundo); yield return 0.1f; }
			Quieto();
			Revisar(jefe.vida < vidaAntes || jefe.invulnerable, def.jefe + ": los disparos le quitan vida (" + vidaAntes.ToString("0") + " → " + jefe.vida.ToString("0") + ")");
			jefe.Matar();
			Time.timeScale = 1f;
			yield return 1.5f;
			var b = nivel.geo.barreras.TryGetValue(ex, out var lista) ? lista : null;
			Revisar(nivel.jefeDerrotado && Partida.jefesDerrotados.Contains(def.jefe) && !m.cerrada[ex.celdas[1].x, ex.celdas[1].y] && (b == null || b.All(x => !x.activeSelf)),
				def.jefe + " derrotado: la salida del nivel se abre");
			//caminar hacia la salida
			jug.Teletransportar(Mapa.CentroDe(ex.celdas[1] - ex.dir * 2));
			yield return 0.2f;
			Entrada.Simulando = true;
			Entrada.movimientoSimulado = Iso.APantalla(new Vector2(ex.dir.x, ex.dir.y).normalized);
			var viejo = nivel;
			foreach (var w in Hasta(() => Partida.nivel == L + 1 && Nivel.I != null && Nivel.I != viejo && Jugador.I != null, 12f)) yield return w;
			Quieto();
			yield return 1f;
			Revisar(Partida.nivel == L + 1 && Partida.Zona == Partida.orden[L], "Cruzar la salida carga el nivel " + (L + 1) + " (" + Partida.DefZona.nombre + ")");
			if (Partida.nivel != L + 1) yield break;
			if (L == 1) Foto("08_inicio_nivel2");
		}

		// ---------------- Nivel 5: Defensa Final
		nivel = Nivel.I;
		jug = Jugador.I;
		jug.Invencible = true;
		Revisar(Partida.Zona == ZonaId.Auditorio, "El nivel 5 siempre es el Auditorio de Graduación");
		Jefe.Registro.Clear();
		var salaFinal = nivel.salas[nivel.mapa.salaJefe];
		jug.Teletransportar(JuntoAPuerta(salaFinal.datos, 3));
		foreach (var w in Hasta(() => Jefe.Activo is JefeDefensa jd && jd.Peleando && jd.fase >= 0, 15f)) yield return w;
		var defensa = Jefe.Activo as JefeDefensa;
		Revisar(defensa != null && defensa.miembros.All(x => x != null) && defensa.presidente != null, "La Defensa Final: los cuatro profesores forman el jurado y preside el Profesor del Proyecto Integrador");
		if (defensa == null) yield break;
		Time.timeScale = 2f;
		for (int f = 0; f < 4; f++) {
			foreach (var w in Hasta(() => defensa.fase == f && defensa.Golpeable, 20f)) yield return w;
			int prof = JefeDefensa.IndiceProfesor(Partida.orden[f]);
			string habilidad = f < 3 ? "Breve " + prof : "Combinada";
			foreach (var w in Hasta(() => Jefe.Registro.Contains(habilidad), 8f)) yield return w;
			yield return 1.2f;
			Revisar(defensa.fase == f && Jefe.Registro.Contains(habilidad) && HUD.I.subJefe.text.Contains("Fase " + (f + 1) + " de 4"),
				"Defensa Final, fase " + (f + 1) + ": " + Zonas.Todas[prof].jefe + (f == 3 ? " combina dos patrones" : " usa una versión breve de su habilidad"));
			if (f == 0) { Encuadrar(jug.pos, defensa.Pos); Foto("09_defensa_fase1"); }
			if (f == 3) {
				int desde = Jefe.Registro.LastIndexOf("Combinada");
				int seguras = 0;
				double limite = EditorApplication.timeSinceStartup + 15.0;
				while (seguras == 0 && EditorApplication.timeSinceStartup < limite) {
					seguras = Object.FindObjectsByType<TextoMundo>().Count(t => t.Texto == "✓");
					if (seguras == 0) yield return 0.05f;
				}
				Encuadrar(jug.pos, defensa.Pos);
				Foto("10_defensa_fase4");
				foreach (var w in Hasta(() => Jefe.Registro.Skip(desde).Any(h => h == "VentanasCodigo" || h == "VentanasVioletas" || h == "Antena" || h == "ListaTareas"), 10f)) yield return w;
				var otros = Jefe.Registro.Skip(desde + 1).Where(h => h != "Cronograma").Distinct().ToList();
				Revisar(Jefe.Registro.Skip(desde).Contains("Cronograma") && seguras > 0 && otros.Count > 0,
					"Fase final: cronograma con franjas seguras marcadas con ✓ (" + seguras + ") combinado con " + string.Join(", ", otros));
			}
			while (defensa.fase == f && !defensa.Muerto) {
				defensa.Golpear(60f, Vector2.zero, false);
				yield return 0.1f;
			}
		}
		Time.timeScale = 1f;
		foreach (var w in CargarEscena(Escenas.FINAL, 25f)) yield return w;
		var final = Object.FindAnyObjectByType<Final>();
		Revisar(final != null && Partida.victoria && Partida.jefesDerrotados.Count == 5, "Vencer la Defensa Final lleva a la graduación (" + string.Join(", ", Partida.jefesDerrotados) + ")");
		if (final == null) yield break;
		foreach (var w in Hasta(() => final.grande.text.Length > 0, 25f)) yield return w;
		yield return 0.8f;
		var figura = Object.FindObjectsByType<Figura>().FirstOrDefault();
		var graduado = Biblioteca.I.personajes[2].graduado;
		Revisar(final.grande.text == "¡Completaste la carrera!" && figura != null && graduado.Contains(figura.cuerpo.sr.sprite),
			"Raidimil recibe el diploma con toga y aparece «" + final.grande.text + "»");
		Foto("11_graduacion");
		foreach (var w in Hasta(() => final.listo, 10f)) yield return w;
		yield return 0.5f;
		Revisar(final.panelResumen.activeSelf && final.resumen.text.Contains("Raidimil") && final.resumen.text.Contains("5 de 5") && final.resumen.text.Contains("Monedas ganadas"),
			"El resumen de victoria muestra personaje, jefes derrotados y monedas ganadas");
		Revisar(Progreso.D.graduaciones == 1, "La graduación queda registrada");
		Foto("12_graduacion_resumen");

		// ---------------- Derrota: conserva monedas y genera un mapa nuevo
		Pulsar(final.otraVez);
		foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
		sm = Object.FindAnyObjectByType<SalaMejoras>();
		sm.Seleccionar(0);
		Pulsar(sm.comenzar);
		foreach (var w in Hasta(() => Escena == Escenas.PARTIDA && Jugador.I != null, 10f)) yield return w;
		yield return 1f;
		nivel = Nivel.I;
		jug = Jugador.I;
		string firma1 = nivel.mapa.Firma();
		int semilla1 = Partida.semilla;

		//Pausa: detiene el tiempo
		yield return 1f;
		Entrada.SimularPausa();
		yield return 0.2f;
		float t0 = Partida.tiempo;
		bool pausado = nivel.Pausado && Time.timeScale == 0f && HUD.I.panelPausa.activeSelf;
		yield return 1.2f;
		Revisar(pausado && Mathf.Approximately(Partida.tiempo, t0), "Esc pausa el juego y el tiempo se detiene (" + HUD.Formato(t0) + ")");
		Foto("13_pausa");
		Entrada.SimularPausa();
		yield return 1f;
		Revisar(!nivel.Pausado && Partida.tiempo > t0 + 0.5f, "Al continuar el tiempo vuelve a correr (" + HUD.Formato(Partida.tiempo) + ")");

		//quieto en la entrada unos segundos: las monedas de la cafetería no deben llegar solas
		int ganadas0 = Partida.monedasGanadas;
		Revisar(ganadas0 == 0, "Las monedas de la cafetería esperan en la cafetería: no vuelan solas hacia el jugador (" + ganadas0 + " recogidas en la entrada)");
		int monedas0 = Progreso.Monedas;
		Partida.GanarMonedas(7);
		jug.Danar(99999f, jug.pos + Vector2.right);
		foreach (var w in CargarEscena(Escenas.FINAL, 12f)) yield return w;
		final = Object.FindAnyObjectByType<Final>();
		foreach (var w in Hasta(() => final != null && final.listo, 8f)) yield return w;
		Revisar(final != null && !Partida.victoria && final.resumen.text.Contains("Stanley") && final.resumen.text.Contains("Monedas ganadas: <#ffd34d>" + (ganadas0 + 7) + "<"),
			"Al morir se muestra el resumen de la derrota (Stanley, jefes 0 de 5, " + (ganadas0 + 7) + " monedas ganadas)");
		Revisar(Progreso.Monedas == monedas0 + 7, "Las monedas se conservan tras la derrota (" + monedas0 + " → " + Progreso.Monedas + ")");
		Foto("14_derrota");
		Pulsar(final.otraVez);
		foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
		Pulsar(Object.FindAnyObjectByType<SalaMejoras>().comenzar);
		foreach (var w in Hasta(() => Escena == Escenas.PARTIDA && Jugador.I != null, 10f)) yield return w;
		yield return 1f;
		Revisar(Partida.nivel == 1 && Partida.semilla != semilla1 && Nivel.I.mapa.Firma() != firma1, "Tras la derrota se reinicia en el nivel 1 con un mapa nuevo");
		Nivel.I.Abandonar();
		foreach (var w in CargarEscena(Escenas.FINAL)) yield return w;
		Pulsar(Object.FindAnyObjectByType<Final>().menu);
		foreach (var w in CargarEscena(Escenas.MENU)) yield return w;
		Revisar(Escena == Escenas.MENU, "Desde el resumen se vuelve al menú principal");

		// ---------------- Generador, orden de zonas y dificultad
		int malos = 0, total = 0;
		var sw = System.Diagnostics.Stopwatch.StartNew();
		for (int s = 1; s <= 150; s++) for (int n = 1; n <= 5; n++) {
			var z = n == 5 ? ZonaId.Auditorio : (ZonaId)((s + n) % 4);
			var m = Generador.Generar(s * 7919, n, z);
			total++;
			string falla = m.salaJefe < 0 ? "sin sala del jefe" : !Generador.CaminoValido(m) ? "sin camino" : (z != ZonaId.Auditorio && m.salida == null) ? "sin salida" : (z == ZonaId.Auditorio && m.salida != null) ? "salida en el auditorio" : m.salas.Count(x => x.tipo == TipoSala.Combate) < 3 ? "pocas salas de combate" : null;
			if (falla != null) { malos++; if (malos <= 5) Nota("Mapa inválido: semilla " + (s * 7919) + ", nivel " + n + ", " + z + ": " + falla); }
		}
		Revisar(malos == 0, "Generador: " + total + " mapas con camino garantizado entrada → jefe → salida (" + sw.ElapsedMilliseconds / total + " ms por mapa)");
		var firmas = new HashSet<string>();
		for (int s = 1; s <= 10; s++) firmas.Add(Generador.Generar(s * 31, 1, ZonaId.Programacion).Firma());
		Revisar(firmas.Count == 10, "Diez semillas distintas generan diez mapas distintos");
		var ordenes = new HashSet<string>();
		bool ordenOk = true;
		for (int i = 0; i < 30; i++) {
			Partida.semillaForzada = 1000 + i * 37;
			Partida.Nueva(0);
			ordenOk &= Partida.orden[4] == ZonaId.Auditorio && Partida.orden.Take(4).Distinct().Count() == 4 && !Partida.orden.Take(4).Contains(ZonaId.Auditorio);
			ordenes.Add(string.Join(",", Partida.orden));
		}
		Partida.Activa = false;
		Revisar(ordenOk && ordenes.Count >= 8, "Las 4 primeras zonas se barajan en cada intento (" + ordenes.Count + " órdenes distintos en 30) y el Auditorio siempre es el 5.º");
		Partida.nivel = 1; Partida.tiempo = 0f;
		float d11 = Partida.Dificultad;
		Partida.nivel = 3;
		float d3 = Partida.Dificultad;
		Partida.tiempo = 900f;
		float d3t = Partida.Dificultad;
		Revisar(Mathf.Approximately(d11, 1f) && d3 > d11 && d3t > d3, "La dificultad sube por nivel y por tiempo activo (" + d11.ToString("0.00") + " / " + d3.ToString("0.00") + " / " + d3t.ToString("0.00") + ")");

		// ---------------- Accesibilidad del nivel 1: cada protagonista, sin mejoras ni invencibilidad,
		// limpia una sala de combate con un bot que dispara pero nunca esquiva
		var copia = (int[])Progreso.D.mejoras.Clone();
		foreach (int p in new[] { 1, 0, 2 }) {
			Progreso.D.mejoras = new int[4];
			Partida.semillaForzada = 424242;
			Pulsar(Object.FindAnyObjectByType<Menu>().jugar);
			foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
			sm = Object.FindAnyObjectByType<SalaMejoras>();
			sm.Seleccionar(p);
			Pulsar(sm.comenzar);
			foreach (var w in Hasta(() => Escena == Escenas.PARTIDA && Jugador.I != null, 10f)) yield return w;
			yield return 1f;
			nivel = Nivel.I;
			jug = Jugador.I;
			var sala = nivel.salas.Where(s => s.datos.tipo == TipoSala.Combate).OrderBy(s => (s.datos.CentroMundo - jug.pos).sqrMagnitude).First();
			jug.Teletransportar(JuntoAPuerta(sala.datos, 3));
			Time.timeScale = 2f;
			double limite = EditorApplication.timeSinceStartup + 120.0;
			while (!sala.completada && !jug.Muerto && EditorApplication.timeSinceStartup < limite) {
				Combatir(sala.datos.CentroMundo);
				yield return 0.1f;
			}
			Quieto();
			Time.timeScale = 1f;
			string nombre = Personajes.Todos[p].nombre;
			Revisar(sala.completada && !jug.Muerto, "Nivel 1 accesible: " + nombre + " sin mejoras limpia una sala sin esquivar (vida " + Mathf.CeilToInt(jug.vida) + " de " + jug.est.vidaMax + ", " + jug.golpesRecibidos + " golpes recibidos)");
			if (!jug.Muerto) Nivel.I.Abandonar();
			foreach (var w in CargarEscena(Escenas.FINAL, 12f)) yield return w;
			var fin = Object.FindAnyObjectByType<Final>();
			foreach (var w in Hasta(() => fin.listo, 8f)) yield return w;
			Pulsar(fin.menu);
			foreach (var w in CargarEscena(Escenas.MENU)) yield return w;
		}
		Progreso.D.mejoras = copia;
		Progreso.Guardar();
		Nota("Monedas guardadas al final: " + Progreso.Monedas + " · mejoras " + string.Join(",", Progreso.D.mejoras));
	}

	static string Carpeta(string n) => n.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace(" ", "_").ToLower();

	// ------------------------------------------------ Segundo proceso: persistencia

	static IEnumerator<float> PasosPersistencia() {
		yield return 1.5f;
		Revisar(Progreso.NombreArchivo == ARCHIVO && File.Exists(Progreso.Ruta), "Existe el guardado de la primera prueba (" + Progreso.Ruta + ")");
		if (!File.Exists(Progreso.Ruta)) yield break;
		Revisar(Progreso.D.mejoras[Mejoras.SALUD] == 2 && Progreso.D.mejoras[Mejoras.DANO] == 1, "Tras cerrar y abrir Unity las mejoras siguen compradas (Salud 2, Daño 1)");
		var menu = Object.FindAnyObjectByType<Menu>();
		Pulsar(menu.jugar);
		foreach (var w in CargarEscena(Escenas.MEJORAS)) yield return w;
		var sm = Object.FindAnyObjectByType<SalaMejoras>();
		Revisar(sm.filas[Mejoras.SALUD].nivel.text.Contains("Nivel 2/10"), "La sala de mejoras muestra el nivel guardado (" + sm.filas[Mejoras.SALUD].nivel.text + ")");
		sm.Seleccionar(1);
		Pulsar(sm.comenzar);
		foreach (var w in Hasta(() => Escena == Escenas.PARTIDA && Jugador.I != null, 10f)) yield return w;
		yield return 0.5f;
		var j = Jugador.I;
		float esperado = Mathf.Round(Personajes.Todos[1].vida * Mejoras.FactorSalud(2));
		Revisar(j != null && Mathf.Approximately(j.est.vidaMax, esperado) && Mathf.Approximately(j.est.dano, Personajes.Todos[1].dano * Mejoras.FactorDano(1)),
			"La mejora sigue activa en la partida: Christopher con " + (j != null ? j.est.vidaMax : 0) + " de vida (base " + Personajes.Todos[1].vida + ")");
		Nivel.I.Abandonar();
		yield return 1f;
		Progreso.Borrar();
		Nota("Guardado de prueba borrado.");
	}
}
