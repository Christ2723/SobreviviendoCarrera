using UnityEngine;

//Enemigos, proyectiles, efectos, objetos del escenario, decoraciones de pared e iconos de la interfaz
public static partial class ConstructorProyecto {

	// ------------------------------------------------ Enemigos

	static SpritesEnemigo[] CrearEnemigos() {
		return new[] { Bicho(), Virus(), Monitor(), Impresora(), VentanaError() };
	}

	static SpritesEnemigo Bicho() {
		Lienzo F(int cuadro, bool aviso) {
			var l = new Lienzo(20, 16);
			var cuerpo = aviso ? Hex("ff5040") : Hex("d8342a");
			//patas
			var pata = Hex("3a1a14");
			for (int i = 0; i < 3; i++) {
				int dy = (i + cuadro) % 2;
				l.R(3, 2 + i * 3 + dy, 5, 2 + i * 3 + dy, pata);
				l.R(14, 2 + i * 3 + (1 - dy), 16, 2 + i * 3 + (1 - dy), pata);
			}
			l.Elipse(10f, 7f, 5.5f, 5f, cuerpo);
			l.R(10, 3, 10, 11, Osc(cuerpo, 0.65f));
			l.Elipse(8f, 9f, 1.5f, 1.2f, Cla(cuerpo, 0.4f));
			//cabeza con ojos
			l.Elipse(10f, 12.5f, 3.5f, 2.5f, Hex("2a1a20"));
			l.P(8, 13, Color.white); l.P(11, 13, Color.white);
			l.P(9, 13, aviso ? Hex("ffe14d") : Hex("ff4040")); l.P(12, 13, aviso ? Hex("ffe14d") : Hex("ff4040"));
			//antenas
			l.Linea(8, 14, 6 - cuadro, 15, pata);
			l.Linea(12, 14, 14 + cuadro, 15, pata);
			l.Contorno(CONTORNO);
			return l;
		}
		return new SpritesEnemigo {
			mover = new[] { Guardar("Enemigos/Bicho/mover_0", F(0, false), ABAJO), Guardar("Enemigos/Bicho/mover_1", F(1, false), ABAJO) },
			aviso = Guardar("Enemigos/Bicho/aviso", F(0, true), ABAJO)
		};
	}

	static SpritesEnemigo Virus() {
		Lienzo F(int cuadro, bool aviso) {
			var l = new Lienzo(22, 22);
			var c = aviso ? Hex("c8ff3a") : Hex("5bd43a");
			float r = 6.5f + cuadro * 0.5f;
			for (int i = 0; i < 8; i++) {
				float a = i * Mathf.PI / 4f + cuadro * 0.2f;
				int x0 = Mathf.RoundToInt(11 + Mathf.Cos(a) * r), y0 = Mathf.RoundToInt(10 + Mathf.Sin(a) * r);
				int x1 = Mathf.RoundToInt(11 + Mathf.Cos(a) * (r + 3f)), y1 = Mathf.RoundToInt(10 + Mathf.Sin(a) * (r + 3f));
				l.Linea(x0, y0, x1, y1, Osc(c, 0.7f));
				l.Elipse(x1 + 0.5f, y1 + 0.5f, 1.3f, 1.3f, aviso ? Hex("ff4040") : Hex("b8ff6a"));
			}
			l.Elipse(11f, 10f, r, r, c);
			l.Elipse(9f, 12f, 2.5f, 2f, Cla(c, 0.35f));
			l.Sombrear((x, y) => x > 13 && y < 9, 0.8f);
			//cara enojada
			var o = Hex("1a2a10");
			l.R(8, 10, 9, 11, Color.white); l.R(13, 10, 14, 11, Color.white);
			l.P(9, 10, o); l.P(13, 10, o);
			l.Linea(7, 13, 9, 12, o); l.Linea(15, 13, 13, 12, o);
			l.R(9, 7, 13, 7, o);
			if (aviso) l.R(10, 6, 12, 6, Hex("ff4040"));
			l.Contorno(CONTORNO);
			return l;
		}
		return new SpritesEnemigo {
			mover = new[] { Guardar("Enemigos/Virus/mover_0", F(0, false), new Vector2(0.5f, 0.05f)), Guardar("Enemigos/Virus/mover_1", F(1, false), new Vector2(0.5f, 0.05f)) },
			aviso = Guardar("Enemigos/Virus/aviso", F(0, true), new Vector2(0.5f, 0.05f))
		};
	}

	static SpritesEnemigo Monitor() {
		Lienzo F(int cuadro, bool aviso) {
			var l = new Lienzo(22, 24);
			var caja = Hex("d8cfb0");
			//patas de cable
			var cable = Hex("2a2a30");
			l.Linea(7, 6, 5 - cuadro, 0, cable);
			l.Linea(14, 6, 16 + cuadro, 0, cable);
			l.R(9, 4, 12, 6, Hex("9a937a"));
			//carcasa del monitor CRT
			l.R(3, 6, 18, 21, caja);
			l.R(18, 7, 18, 21, Osc(caja, 0.8f));
			l.R(3, 6, 18, 6, Osc(caja, 0.75f));
			//pantalla
			var pant = aviso ? Hex("7a1010") : Hex("0e2a4a");
			l.R(5, 9, 16, 19, pant);
			for (int y = 9; y <= 19; y += 2) l.R(5, y, 16, y, Osc(pant, 1.25f));
			//grieta
			var grieta = Hex("e8f4ff");
			l.Linea(13, 19, 11, 15, grieta);
			l.Linea(11, 15, 13, 12, grieta);
			l.P(14, 14, grieta);
			//cara
			var ojo = aviso ? Hex("ffe14d") : Hex("5ff0ff");
			l.R(7, 15, 8, 16, ojo);
			l.R(12 - cuadro, 15, 13 - cuadro, 16, ojo);
			l.R(8, 11, 12, 11, ojo);
			l.P(7, 12, ojo); l.P(13, 12, ojo);
			l.R(15, 7, 16, 7, Hex("3fe060"));
			l.Contorno(CONTORNO);
			return l;
		}
		return new SpritesEnemigo {
			mover = new[] { Guardar("Enemigos/Monitor/mover_0", F(0, false), ABAJO), Guardar("Enemigos/Monitor/mover_1", F(1, false), ABAJO) },
			aviso = Guardar("Enemigos/Monitor/aviso", F(0, true), ABAJO)
		};
	}

	static SpritesEnemigo Impresora() {
		Lienzo F(int cuadro, bool aviso) {
			var l = new Lienzo(26, 20);
			var caja = Hex("c9c4b8");
			l.R(2, 2, 23, 12, caja);
			l.R(2, 2, 23, 3, Osc(caja, 0.75f));
			l.R(23, 3, 23, 12, Osc(caja, 0.85f));
			//bandeja superior con hojas
			l.R(5, 13, 20, 15, Hex("9c978c"));
			l.R(6, 15, 19, 17 + cuadro, Hex("fafafa"));
			l.R(7, 16, 17, 16, Hex("d0d0d0"));
			//ranura y lengua de papel
			l.R(5, 6, 20, 7, Hex("33302a"));
			l.R(8, 3 - cuadro, 17, 6, Hex("ffffff"));
			l.R(9, 4 - cuadro, 15, 4 - cuadro, Hex("8a8a8a"));
			//luces (ojos)
			var led = aviso ? Hex("ff3030") : Hex("40ff70");
			l.R(17, 9, 18, 10, led);
			l.R(20, 9, 21, 10, aviso ? led : Hex("ffb030"));
			//ruedas
			l.R(4, 0, 6, 1, Hex("222222"));
			l.R(19, 0, 21, 1, Hex("222222"));
			l.Contorno(CONTORNO);
			return l;
		}
		return new SpritesEnemigo {
			mover = new[] { Guardar("Enemigos/Impresora/mover_0", F(0, false), ABAJO), Guardar("Enemigos/Impresora/mover_1", F(1, false), ABAJO) },
			aviso = Guardar("Enemigos/Impresora/aviso", F(1, true), ABAJO)
		};
	}

	static SpritesEnemigo VentanaError() {
		Lienzo F(int cuadro, bool aviso) {
			var l = new Lienzo(24, 20);
			int dy = cuadro;
			var barra = aviso ? Hex("d82020") : Hex("2a5bd8");
			l.R(1, 2 + dy, 22, 17 + dy, Hex("eeeef4"));
			l.R(1, 14 + dy, 22, 17 + dy, barra);
			l.R(19, 15 + dy, 21, 16 + dy, Hex("e04040"));
			l.P(20, 15 + dy, Color.white); l.P(20, 16 + dy, Color.white);
			l.R(16, 15 + dy, 17, 16 + dy, Hex("c0c8e0"));
			//icono de error y texto
			l.Elipse(6f, 8.5f + dy, 3f, 3f, Hex("e02828"));
			l.R(6, 7 + dy, 6, 10 + dy, Color.white);
			l.R(11, 10 + dy, 20, 10 + dy, Hex("505060"));
			l.R(11, 8 + dy, 18, 8 + dy, Hex("505060"));
			l.R(11, 6 + dy, 19, 6 + dy, Hex("505060"));
			l.R(13, 3 + dy, 19, 4 + dy, Hex("c8c8d4"));
			l.R(1, 2 + dy, 22, 2 + dy, Hex("a8a8b8"));
			l.Contorno(CONTORNO);
			return l;
		}
		return new SpritesEnemigo {
			mover = new[] { Guardar("Enemigos/Ventana/mover_0", F(0, false), ABAJO), Guardar("Enemigos/Ventana/mover_1", F(1, false), ABAJO) },
			aviso = Guardar("Enemigos/Ventana/aviso", F(0, true), ABAJO)
		};
	}

	// ------------------------------------------------ Proyectiles y efectos

	static void CrearEfectos(Biblioteca b) {
		var l = new Lienzo(12, 6);
		l.Elipse(6f, 3f, 6f, 2.6f, Hex("d0d0d0"));
		l.Elipse(7f, 3f, 4f, 1.6f, Color.white);
		b.proyectilJugador = Guardar("Efectos/proyectil_jugador", l, CENTRO);

		l = new Lienzo(7, 7);
		l.Elipse(3.5f, 3.5f, 3.5f, 3.5f, Hex("c8c8c8"));
		l.Elipse(3f, 4f, 1.8f, 1.8f, Color.white);
		b.balaRoja = Guardar("Efectos/bala", l, CENTRO);

		l = new Lienzo(9, 11);
		l.R(1, 0, 8, 10, Hex("f6f6f0"));
		for (int y = 2; y <= 8; y += 2) l.R(2, y, 7, y, Hex("9aa0b8"));
		l.R(1, 0, 8, 0, Hex("c8c8c0"));
		l.Contorno(Hex("5a5a6a"));
		b.hoja = Guardar("Efectos/hoja", l, CENTRO);

		l = new Lienzo(5, 5);
		l.R(1, 1, 3, 3, Color.white);
		l.P(2, 0, Color.white); l.P(2, 4, Color.white); l.P(0, 2, Color.white); l.P(4, 2, Color.white);
		b.chispa = Guardar("Efectos/chispa", l, CENTRO);

		l = new Lienzo(3, 2);
		l.R(0, 0, 2, 1, Color.white);
		b.confeti = Guardar("Efectos/confeti", l, CENTRO);

		//ventana de código violeta (Fausto e Iván)
		l = new Lienzo(26, 20);
		l.R(0, 0, 25, 19, Hex("1d1530"));
		l.R(0, 16, 25, 19, Hex("8b4dff"));
		l.R(22, 17, 24, 18, Hex("ff6a8a"));
		l.R(18, 17, 20, 18, Hex("ffd34d"));
		string[] codigo = { "c08aff", "6fd0ff", "ffd34d", "c08aff", "7dff8a" };
		int[] largos = { 14, 18, 10, 16, 8 };
		for (int i = 0; i < 5; i++) l.R(2 + (i % 2) * 2, 13 - i * 3, 2 + (i % 2) * 2 + largos[i], 13 - i * 3, Hex(codigo[i]));
		l.Contorno(Hex("e0c8ff"));
		b.ventanaCodigo = Guardar("Efectos/ventana_codigo", l, CENTRO);

		//llaves { }
		var llave = new Lienzo(10, 22);
		var cl = Color.white;
		llave.R(5, 1, 8, 2, cl); llave.R(4, 2, 5, 8, cl); llave.R(1, 9, 3, 12, cl); llave.R(4, 13, 5, 19, cl); llave.R(5, 19, 8, 20, cl);
		llave.R(3, 8, 4, 9, cl); llave.R(3, 12, 4, 13, cl);
		llave.Contorno(Hex("4a1a80"));
		b.llaveAbre = Guardar("Efectos/llave_abre", llave, CENTRO);
		b.llaveCierra = Guardar("Efectos/llave_cierra", llave.Volteado(), CENTRO);

		l = new Lienzo(12, 12);
		l.Elipse(6f, 6f, 5.5f, 5.5f, Hex("ffd34d"));
		l.Elipse(6f, 6f, 3.5f, 3.5f, Hex("fff0a0"));
		l.Elipse(5f, 7f, 1.5f, 1.5f, Color.white);
		l.Contorno(Hex("7a5010"));
		b.nodo = Guardar("Efectos/nodo", l, CENTRO);

		//paquete de datos: cubo azul brillante con bits
		l = new Lienzo(12, 12);
		l.R(1, 1, 10, 10, Hex("2f7fe0"));
		l.R(1, 8, 10, 10, Hex("4fb6ff"));
		l.R(8, 1, 10, 10, Hex("1f5fbf"));
		l.R(1, 10, 10, 10, Hex("c8ecff"));
		l.R(3, 3, 4, 5, Hex("c8ecff")); l.R(6, 3, 6, 5, Hex("c8ecff"));
		l.Contorno(Hex("0a2a5a"));
		b.paquete = Guardar("Efectos/paquete", l, CENTRO);

		//el "2" de Programación 2 (Fausto)
		l = new Lienzo(25, 31);
		Glifo(l, G_DOS, 2, 3, Hex("e6ccff"), 3); Glifo(l, G_DOS, 4, 3, Hex("e6ccff"), 3);
		Glifo(l, G_DOS, 3, 2, Hex("e6ccff"), 3); Glifo(l, G_DOS, 3, 4, Hex("e6ccff"), 3);
		Glifo(l, G_DOS, 3, 3, Hex("b46bff"), 3);
		l.Contorno(Hex("3a1470"));
		b.dos = Guardar("Efectos/dos", l, CENTRO);

		//chip violeta del Paralelo (Iván)
		l = new Lienzo(17, 17);
		Chip(l, 4, 4, true);
		l.Contorno(Hex("2a1050"));
		b.chip = Guardar("Efectos/chip", l, CENTRO);

		l = new Lienzo(13, 9);
		l.R(1, 1, 11, 7, Hex("f0f0f0"));
		l.R(1, 1, 2, 7, Hex("c8c8c8"));
		l.R(3, 2, 11, 2, Hex("fffbe8"));
		l.R(3, 6, 11, 6, Hex("fffbe8"));
		l.Contorno(Hex("3a3a3a"));
		b.libro = Guardar("Efectos/libro", l, CENTRO);

		l = new Lienzo(48, 48);
		for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++) {
			float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(24f, 24f));
			if (d > 23.5f) continue;
			bool borde = d > 21f;
			bool hex = ((x / 6) + (y / 5)) % 2 == 0 && (x % 6 == 0 || y % 5 == 0);
			l.Poner(x, y, borde ? new Color(0.7f, 0.95f, 1f, 0.95f) : hex ? new Color(0.6f, 0.9f, 1f, 0.5f) : new Color(0.4f, 0.75f, 1f, 0.22f));
		}
		//escudo con candado en el centro, como en la hoja de referencia
		{
			var emblema = new Lienzo(48, 48);
			Escudo(emblema, 24, 12, 22, 24, 0);
			for (int i = 0; i < emblema.px.Length; i++) if (emblema.px[i].a > 0.5f) l.px[i] = new Color(emblema.px[i].r, emblema.px[i].g, emblema.px[i].b, 0.92f);
		}
		b.escudo = Guardar("Efectos/escudo", l, new Vector2(0.5f, 0.12f));

		//formas para marcas en el suelo
		l = new Lienzo(20, 20);
		l.R(0, 0, 19, 19, Color.white);
		b.blanco = Guardar("Efectos/blanco", l, CENTRO);
		l = new Lienzo(40, 40);
		l.Elipse(20f, 20f, 20f, 20f, Color.white);
		b.circulo = Guardar("Efectos/circulo", l, CENTRO);
		l = new Lienzo(40, 40);
		for (int y = 0; y < 40; y++) for (int x = 0; x < 40; x++) {
			float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(20f, 20f));
			if (d <= 20f && d >= 18.4f) l.Poner(x, y, Color.white);
		}
		b.anillo = Guardar("Efectos/anillo", l, CENTRO);
		l = new Lienzo(20, 20);
		l.R(0, 0, 19, 0, Color.white); l.R(0, 19, 19, 19, Color.white); l.R(0, 0, 0, 19, Color.white); l.R(19, 0, 19, 19, Color.white);
		b.marco = Guardar("Efectos/marco", l, CENTRO, 20, new Vector4(2, 2, 2, 2));
		l = new Lienzo(16, 8);
		l.Elipse(8f, 4f, 8f, 4f, Color.white);
		b.sombra = Guardar("Efectos/sombra", l, CENTRO, 16);
		l = new Lienzo(15, 15);
		l.R(7, 0, 7, 4, Color.white); l.R(7, 10, 7, 14, Color.white); l.R(0, 7, 4, 7, Color.white); l.R(10, 7, 14, 7, Color.white);
		b.mira = Guardar("Efectos/mira", l, CENTRO);
		l = new Lienzo(8, 8);
		l.Elipse(4f, 4f, 3.5f, 3.5f, new Color(1f, 1f, 1f, 0.6f));
		b.humo = Guardar("Efectos/humo", l, CENTRO);

		//barrera de las puertas: franjas
		l = new Lienzo(20, 34);
		for (int y = 0; y < 34; y++) for (int x = 0; x < 20; x++) {
			bool franja = ((x + y) / 4) % 2 == 0;
			l.Poner(x, y, new Color(1f, 1f, 1f, franja ? 0.75f : 0.3f));
		}
		for (int x = 0; x < 20; x++) { l.Poner(x, 33, Color.white); l.Poner(x, 32, Color.white); }
		b.barrera = Guardar("Efectos/barrera", l, ABAJO);

		//flecha de la salida (apunta hacia abajo, a la puerta)
		l = new Lienzo(16, 20);
		var oro = Hex("ffd34d");
		l.R(5, 8, 10, 19, oro);
		for (int i = 0; i < 8; i++) l.R(i, 8 - i, 15 - i, 8 - i, oro);
		l.R(6, 9, 7, 18, Cla(oro, 0.5f));
		l.Contorno(Hex("6a4a00"));
		b.flecha = Guardar("Efectos/flecha_salida", l, new Vector2(0.5f, -0.4f));

		b.moneda = new Sprite[4];
		int[] anchos = { 4, 3, 1, 3 };
		for (int i = 0; i < 4; i++) {
			l = new Lienzo(10, 10);
			float rx = anchos[i] + 0.5f;
			l.Elipse(5f, 5f, rx, 4.5f, Hex("f5b82e"));
			if (rx > 2f) { l.Elipse(5f, 5f, rx - 1.5f, 3f, Hex("ffd95a")); l.R(5, 3, 5, 7, Hex("c88a10")); }
			l.Contorno(Hex("6a4000"));
			b.moneda[i] = Guardar("Efectos/moneda_" + i, l, new Vector2(0.5f, 0.1f));
		}

		l = new Lienzo(12, 14);
		l.R(2, 1, 8, 8, Hex("f4f4f4"));
		l.R(2, 6, 8, 7, Hex("6a3a1a"));
		l.R(9, 3, 10, 6, Hex("f4f4f4"));
		l.R(2, 1, 8, 1, Hex("c8c8c8"));
		l.R(3, 3, 6, 4, Hex("2fa84f"));
		for (int i = 0; i < 3; i++) { l.P(3 + i * 2, 10 + i % 2, new Color(1f, 1f, 1f, 0.7f)); l.P(4 + i * 2, 12 - i % 2, new Color(1f, 1f, 1f, 0.5f)); }
		l.Contorno(CONTORNO);
		b.cafe = Guardar("Objetos/cafe", l, ABAJO);
	}

	// ------------------------------------------------ Objetos del escenario

	static void CrearObjetos(Biblioteca b) {
		//palmera
		var l = new Lienzo(44, 70);
		var tronco = Hex("8a6a44");
		for (int y = 0; y < 52; y++) {
			int x = 21 + Mathf.RoundToInt(Mathf.Sin(y / 18f) * 3f);
			l.R(x - 2, y, x + 2, y, y % 5 == 0 ? Osc(tronco, 0.75f) : tronco);
			l.P(x + 2, y, Osc(tronco, 0.8f));
		}
		int tx = 21 + Mathf.RoundToInt(Mathf.Sin(52 / 18f) * 3f);
		var hoja = Hex("3f9a3a");
		for (int i = 0; i < 7; i++) {
			float a = Mathf.Lerp(-0.2f, Mathf.PI + 0.2f, i / 6f);
			for (int s = 0; s < 18; s++) {
				float t = s / 17f;
				float px = tx + Mathf.Cos(a) * s * 1.15f;
				float py = 54 + Mathf.Sin(a) * s * 0.7f - t * t * 9f;
				l.Elipse(px, py, 1.8f - t, 1.3f, s % 3 == 0 ? Osc(hoja, 0.8f) : hoja);
			}
		}
		l.Elipse(tx, 54f, 3f, 2.5f, Hex("5a3a1a"));
		l.Elipse(tx - 1.5f, 53f, 1.2f, 1.2f, Hex("7a5a2a"));
		l.Contorno(CONTORNO);
		b.palmera = Guardar("Objetos/palmera", l, new Vector2(0.48f, 0f));

		l = new Lienzo(22, 14);
		l.Elipse(11f, 6f, 10f, 6f, Hex("3d8a3a"));
		l.Elipse(8f, 8f, 5f, 4f, Hex("4fa84a"));
		for (int i = 0; i < 5; i++) l.P(4 + i * 3, 5 + (i % 2) * 3, i % 2 == 0 ? Hex("ff6fa8") : Hex("ffe14d"));
		l.Contorno(CONTORNO);
		b.arbusto = Guardar("Objetos/arbusto", l, new Vector2(0.5f, 0.15f));

		//farol negro de dos globos blancos
		l = new Lienzo(18, 54);
		l.R(8, 0, 9, 44, Hex("2a2d33"));
		l.R(6, 0, 11, 2, Hex("2a2d33"));
		l.R(3, 43, 14, 44, Hex("2a2d33"));
		l.R(3, 45, 3, 46, Hex("2a2d33")); l.R(14, 45, 14, 46, Hex("2a2d33"));
		foreach (float gx in new[] { 3.5f, 14.5f }) {
			l.Elipse(gx, 49.5f, 3.1f, 3.1f, Hex("f4f4ec"));
			l.Elipse(gx - 1f, 50.5f, 1.2f, 1.2f, Color.white);
			l.R(Mathf.FloorToInt(gx) - 1, 53, Mathf.FloorToInt(gx), 53, Hex("2a2d33"));
		}
		l.Contorno(CONTORNO);
		b.farol = Guardar("Objetos/farol", l, ABAJO);

		l = new Lienzo(16, 14);
		l.R(1, 4, 14, 13, Hex("2a2d38"));
		l.R(2, 5, 13, 12, Hex("12182a"));
		string[] cod = { "c08aff", "6fd0ff", "7dff8a", "ffd34d" };
		for (int i = 0; i < 4; i++) l.R(3 + (i % 2), 11 - i * 2, 3 + (i % 2) + 4 + i * 2 % 6, 11 - i * 2, Hex(cod[i]));
		l.R(7, 1, 8, 3, Hex("2a2d38"));
		l.R(5, 0, 10, 0, Hex("2a2d38"));
		l.Contorno(CONTORNO);
		b.monitorMesa = Guardar("Objetos/monitor", l, ABAJO);

		l = new Lienzo(18, 16);
		l.R(2, 0, 15, 7, Hex("3a3f4a"));
		l.R(3, 1, 14, 6, Hex("2a2e36"));
		for (int i = 0; i < 5; i++) l.P(4 + i * 2, 3, i % 2 == 0 ? Hex("40ff70") : Hex("ffb030"));
		l.R(4, 8, 4, 15, Hex("c8d0e0")); l.R(13, 8, 13, 14, Hex("c8d0e0"));
		l.Elipse(4.5f, 15f, 1.2f, 1.2f, Hex("4fb6ff"));
		l.Contorno(CONTORNO);
		b.router = Guardar("Objetos/router", l, ABAJO);

		//monumento blanco de UTESA con franja verde y amarilla (el nombre de la zona se escribe encima)
		l = new Lienzo(82, 46);
		l.R(2, 0, 79, 3, Hex("a8a8a0"));
		l.R(2, 3, 79, 3, Hex("c8c8c0"));
		l.R(4, 4, 77, 36, Hex("f4f4ee"));
		l.R(74, 4, 77, 36, Hex("d8d8d0"));
		for (int x = 4; x <= 73; x++) {
			int borde = 6 + Mathf.RoundToInt((x - 4) * 0.12f);
			l.R(x, 4, x, borde, Hex("2fa84f"));
			l.R(x, borde + 1, x, borde + 2, Hex("f2c230"));
		}
		Emblema(l, 41f, 40.5f, 5.2f);
		l.Contorno(CONTORNO);
		b.letrero = Guardar("Objetos/letrero", l, ABAJO);
		CrearObjetosCampus(b);

		l = new Lienzo(28, 36);
		l.R(1, 0, 26, 34, Hex("8a2a22"));
		l.R(26, 0, 26, 34, Hex("6a1a14"));
		l.R(3, 18, 24, 31, Hex("1e1a1a"));
		l.Texto("CAFE", 4, 23, Hex("ffd34d"));
		l.R(9, 5, 18, 13, Hex("2a2020"));
		l.R(11, 6, 15, 9, Hex("f4f4f4"));
		l.R(21, 14, 23, 16, Hex("40ff70"));
		l.Contorno(CONTORNO);
		b.maquinaCafe = Guardar("Objetos/maquina_cafe", l, ABAJO);

		b.decoracionPared = new[] {
			Pizarra(), PosterCodigo(), Ventana(), Reloj(), PuertaAula(), Tablon(), PantallaRed(), EstantePared(), Cortina(), VentanaCampus(), LetreroUtesa(), Gantt()
		};
	}

	static Sprite Pizarra() {
		var l = new Lienzo(30, 20);
		l.R(0, 0, 29, 19, Hex("9aa0ac"));
		l.R(1, 2, 28, 18, Hex("f8f8f8"));
		l.R(2, 0, 27, 1, Hex("7a808c"));
		l.Linea(4, 14, 12, 16, Hex("2a5bd8")); l.Linea(4, 12, 16, 12, Hex("2a5bd8"));
		l.Texto("i++", 4, 5, Hex("d82a2a"));
		l.Linea(18, 6, 26, 14, Hex("2fa84f")); l.R(18, 6, 26, 6, Hex("2fa84f"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/pizarra", l, ABAJO);
	}

	static Sprite PosterCodigo() {
		var l = new Lienzo(16, 20);
		l.R(0, 0, 15, 19, Hex("1d1530"));
		l.Texto("{}", 3, 12, Hex("c08aff"));
		l.R(2, 8, 12, 8, Hex("6fd0ff")); l.R(3, 6, 10, 6, Hex("7dff8a")); l.R(2, 4, 13, 4, Hex("ffd34d")); l.R(3, 2, 8, 2, Hex("c08aff"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/poster_codigo", l, ABAJO);
	}

	static Sprite Ventana() {
		var l = new Lienzo(18, 22);
		l.R(0, 0, 17, 21, Hex("e8e8e8"));
		l.R(2, 2, 15, 19, Hex("8fd0f0"));
		l.R(8, 2, 9, 19, Hex("e8e8e8")); l.R(2, 10, 15, 11, Hex("e8e8e8"));
		l.Linea(3, 14, 6, 17, Hex("d8f4ff")); l.Linea(11, 4, 14, 7, Hex("d8f4ff"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/ventana", l, ABAJO);
	}

	static Sprite Reloj() {
		var l = new Lienzo(12, 12);
		l.Elipse(6f, 6f, 5.5f, 5.5f, Hex("2a2a33"));
		l.Elipse(6f, 6f, 4.5f, 4.5f, Hex("f8f8f8"));
		l.R(6, 6, 6, 9, Hex("1a1a1a")); l.R(6, 6, 8, 6, Hex("d82a2a"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/reloj", l, ABAJO);
	}

	static Sprite PuertaAula() {
		var l = new Lienzo(18, 30);
		l.R(0, 0, 17, 29, Hex("e8e4d8"));
		l.R(2, 0, 15, 27, Hex("8a5a2b"));
		l.R(3, 1, 14, 26, Hex("9c6a38"));
		l.R(5, 16, 12, 23, Hex("b8e0f0"));
		l.R(12, 11, 13, 12, Hex("ffd34d"));
		l.R(5, 5, 12, 9, Hex("f4f4f4"));
		l.Texto("B3", 6, 6, Hex("2a2a33"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/puerta_aula", l, ABAJO);
	}

	static Sprite Tablon() {
		var l = new Lienzo(24, 18);
		l.R(0, 0, 23, 17, Hex("6a4a2a"));
		l.R(1, 1, 22, 16, Hex("c8a06a"));
		string[] notas = { "fff08a", "8affc0", "ffffff", "ff9ac0", "9ad8ff" };
		for (int i = 0; i < 5; i++) {
			int x = 2 + (i * 4) % 18, y = 2 + (i * 5) % 10;
			l.R(x, y, x + 4, y + 4, Hex(notas[i]));
			l.P(x + 2, y + 4, Hex("d82a2a"));
		}
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/tablon", l, ABAJO);
	}

	static Sprite PantallaRed() {
		var l = new Lienzo(26, 18);
		l.R(0, 0, 25, 17, Hex("2a2d38"));
		l.R(1, 1, 24, 16, Hex("0a1a2a"));
		Vector2Int[] n = { new Vector2Int(5, 12), new Vector2Int(13, 14), new Vector2Int(20, 11), new Vector2Int(9, 5), new Vector2Int(18, 4) };
		var c = Hex("4fd0ff");
		l.Linea(5, 12, 13, 14, c); l.Linea(13, 14, 20, 11, c); l.Linea(5, 12, 9, 5, c); l.Linea(9, 5, 18, 4, c); l.Linea(18, 4, 20, 11, c); l.Linea(13, 14, 9, 5, c);
		foreach (var p in n) l.R(p.x - 1, p.y - 1, p.x + 1, p.y + 1, Hex("ffffff"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/pantalla_red", l, ABAJO);
	}

	static Sprite EstantePared() {
		var l = new Lienzo(22, 20);
		l.R(0, 0, 21, 19, Hex("6a4a2a"));
		string[] libros = { "c0282d", "2a5bd8", "2fa84f", "e0b030", "7b3fc4", "e06a2a" };
		for (int fila = 0; fila < 2; fila++) {
			int y0 = 2 + fila * 9;
			l.R(1, y0 - 1, 20, y0 - 1, Hex("4a3018"));
			int x = 2;
			int k = fila * 3;
			while (x < 19) {
				int ancho = 2 + (k % 2);
				l.R(x, y0, x + ancho - 1, y0 + 5 + (k % 3 == 0 ? 1 : 0), Hex(libros[k % libros.Length]));
				x += ancho + (k % 4 == 0 ? 1 : 0);
				k++;
			}
		}
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/estante_pared", l, ABAJO);
	}

	static Sprite Cortina() {
		var l = new Lienzo(20, 30);
		for (int x = 0; x < 20; x++) {
			var c = (x / 2) % 2 == 0 ? Hex("a01e2a") : Hex("7a1420");
			l.R(x, 0, x, 27, c);
		}
		l.R(0, 26, 19, 29, Hex("e0b030"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/cortina", l, ABAJO);
	}

	static Sprite VentanaCampus() {
		var l = new Lienzo(16, 16);
		l.R(0, 0, 15, 15, Hex("f4f4f0"));
		l.R(2, 3, 13, 14, Hex("2a4a6a"));
		l.R(2, 3, 13, 4, Hex("3a6a8a"));
		l.R(7, 3, 8, 14, Hex("f4f4f0"));
		l.R(0, 0, 15, 1, Hex("2fa84f"));
		l.Linea(3, 12, 5, 14, Hex("6a9aba"));
		return Guardar("Decoracion/ventana_campus", l, ABAJO);
	}

	// ------------------------------------------------ Objetos del campus (según la hoja de referencia)

	static void Emblema(Lienzo l, float cx, float cy, float r) {
		l.Elipse(cx, cy, r, r, Hex("1f7a3a"));
		l.Elipse(cx, cy, r - 1.2f, r - 1.2f, Hex("f2c230"));
		l.Elipse(cx, cy, r - 2.4f, r - 2.4f, Hex("2fa84f"));
		l.R(Mathf.RoundToInt(cx) - 1, Mathf.RoundToInt(cy - r * 0.5f), Mathf.RoundToInt(cx), Mathf.RoundToInt(cy + r * 0.4f), Hex("f2c230"));
	}

	static void CrearObjetosCampus(Biblioteca b) {
		//árbol frondoso
		var l = new Lienzo(40, 54);
		var tronco = Hex("6a4a2c");
		l.R(18, 0, 22, 22, tronco);
		l.R(22, 0, 22, 22, Osc(tronco, 0.75f));
		l.Linea(20, 16, 13, 24, tronco); l.Linea(21, 16, 28, 25, tronco);
		var hojas = new[] { Hex("2f7a2e"), Hex("3f9a3a"), Hex("5bb54a") };
		var copas = new[] { (20f, 36f, 15f, 13f), (10f, 30f, 8f, 7f), (30f, 31f, 8f, 7f), (14f, 42f, 8f, 7f), (26f, 43f, 9f, 7f), (20f, 47f, 8f, 5f) };
		foreach (var (cx, cy, rx, ry) in copas) l.Elipse(cx, cy, rx, ry, hojas[0]);
		foreach (var (cx, cy, rx, ry) in copas) l.Elipse(cx - 1.5f, cy + 1.5f, rx - 2.5f, ry - 2.5f, hojas[1]);
		for (int i = 0; i < 40; i++) {
			int x = 6 + Mathf.FloorToInt(Ruido(i, 3, 81) * 28), y = 26 + Mathf.FloorToInt(Ruido(3, i, 82) * 24);
			if (l.Opaco(x, y) && l.G(x, y) == hojas[1]) { l.P(x, y, hojas[2]); l.P(x + 1, y, hojas[2]); }
		}
		l.Contorno(CONTORNO);
		b.arbol = Guardar("Objetos/arbol", l, new Vector2(0.5f, 0f));

		//zafacón verde de reciclaje
		l = new Lienzo(14, 20);
		l.R(2, 0, 11, 15, Hex("2a8a4a"));
		l.R(9, 0, 11, 15, Hex("1f6a38"));
		l.R(1, 16, 12, 18, Hex("23743e"));
		l.R(4, 17, 9, 17, Hex("1a1a1a"));
		l.R(4, 6, 8, 6, Color.white); l.Linea(4, 6, 6, 10, Color.white); l.Linea(8, 6, 6, 10, Color.white);
		l.P(6, 8, Hex("2a8a4a"));
		l.Contorno(CONTORNO);
		b.zafacon = Guardar("Objetos/zafacon", l, ABAJO);

		//carpa verde de UTESA
		l = new Lienzo(56, 50);
		var gris = Hex("6a6e78");
		l.R(5, 0, 6, 28, gris); l.R(49, 0, 50, 28, gris);
		l.R(15, 4, 16, 26, Osc(gris, 0.8f)); l.R(39, 4, 40, 26, Osc(gris, 0.8f));
		for (int y = 0; y < 16; y++) {
			int media = Mathf.RoundToInt(Mathf.Lerp(26f, 1f, y / 15f));
			l.R(28 - media, 34 + y, 27, 34 + y, Hex("2fa84f"));
			l.R(28, 34 + y, 28 + media - 1, 34 + y, Hex("23843e"));
		}
		l.R(2, 26, 53, 34, Hex("1f7a3a"));
		l.R(2, 33, 53, 34, Hex("2fa84f"));
		for (int x = 2; x <= 53; x += 4) l.R(x, 26, x + 1, 26, Hex("16602c"));
		l.Texto("UTESA", 16, 28, Color.white);
		l.Contorno(CONTORNO);
		b.carpa = Guardar("Objetos/carpa", l, ABAJO);

		//mapa del campus con marco verde
		l = new Lienzo(26, 36);
		l.R(4, 0, 5, 14, Hex("1f7a3a")); l.R(20, 0, 21, 14, Hex("1f7a3a"));
		l.R(0, 14, 25, 35, Hex("1f7a3a"));
		l.R(2, 16, 23, 31, Hex("cfe8c4"));
		l.R(2, 32, 23, 33, Hex("2fa84f"));
		Emblema(l, 6f, 33f, 1.6f);
		l.R(5, 19, 10, 23, Hex("f4f4f0")); l.R(13, 25, 19, 29, Hex("f4f4f0")); l.R(15, 17, 21, 21, Hex("f4f4f0"));
		l.R(3, 24, 22, 24, Hex("d8d0b0")); l.R(11, 17, 11, 30, Hex("d8d0b0"));
		l.Elipse(18f, 23.5f, 1.4f, 1.4f, Hex("e04040"));
		l.Contorno(CONTORNO);
		b.mapaCampus = Guardar("Objetos/mapa_campus", l, ABAJO);

		//poste con bandera verde y amarilla
		l = new Lienzo(22, 60);
		l.R(2, 0, 3, 56, Hex("2a2d33"));
		l.R(1, 56, 4, 57, Hex("2a2d33"));
		l.R(4, 30, 15, 52, Hex("2fa84f"));
		l.R(4, 30, 6, 52, Hex("f2c230"));
		l.R(4, 52, 15, 53, Hex("1f7a3a"));
		Emblema(l, 10.5f, 44f, 3.6f);
		l.R(8, 34, 13, 35, Color.white);
		l.Contorno(CONTORNO);
		b.bandera = Guardar("Objetos/bandera", l, new Vector2(0.15f, 0f));
	}

	static Sprite LetreroUtesa() {
		//letrero de fachada: blanco con el emblema y el nombre en verde
		var l = new Lienzo(46, 15);
		l.R(0, 0, 45, 14, Hex("1f7a3a"));
		l.R(1, 1, 44, 13, Hex("f4f4ee"));
		l.R(1, 1, 44, 2, Hex("f2c230"));
		Emblema(l, 8f, 8f, 4.4f);
		l.Texto("UTESA", 15, 5, Hex("1f7a3a"));
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/letrero_utesa", l, ABAJO);
	}

	static Sprite Gantt() {
		var l = new Lienzo(26, 18);
		l.R(0, 0, 25, 17, Hex("9aa0ac"));
		l.R(1, 1, 24, 16, Hex("f8f8f8"));
		for (int i = 0; i < 4; i++) {
			int y = 13 - i * 3;
			l.R(2, y, 4, y + 1, Hex("707070"));
			l.R(6 + i * 4, y, 12 + i * 4, y + 1, Hex("2fa84f"));
		}
		l.Contorno(CONTORNO);
		return Guardar("Decoracion/cronograma", l, ABAJO);
	}

	// ------------------------------------------------ Interfaz

	static void CrearInterfaz(Biblioteca b) {
		const int PPU_UI = 25;
		var l = new Lienzo(16, 16);
		l.R(0, 0, 15, 15, Hex("2a2440"));
		l.R(1, 1, 14, 14, Hex("12101e", 0.94f));
		l.R(1, 14, 14, 14, Hex("3a3458"));
		b.panel = Guardar("Interfaz/panel", l, CENTRO, PPU_UI, new Vector4(4, 4, 4, 4));

		l = new Lienzo(16, 16);
		l.R(0, 0, 15, 15, Hex("1a1626"));
		l.R(1, 2, 14, 15, Hex("ffffff"));
		l.R(1, 1, 14, 2, Hex("b8b8c8"));
		l.R(2, 13, 13, 14, Hex("ffffff"));
		b.boton = Guardar("Interfaz/boton", l, CENTRO, PPU_UI, new Vector4(4, 4, 4, 4));

		l = new Lienzo(16, 16);
		l.R(0, 0, 15, 15, Hex("ffd34d"));
		l.R(1, 1, 14, 14, Hex("ffffff", 0f));
		for (int y = 1; y < 15; y++) for (int x = 1; x < 15; x++) l.Poner(x, y, Color.clear);
		b.botonActivo = Guardar("Interfaz/marco_activo", l, CENTRO, PPU_UI, new Vector4(3, 3, 3, 3));

		l = new Lienzo(9, 9);
		l.R(1, 3, 7, 6, Hex("e8384a")); l.R(2, 2, 6, 2, Hex("e8384a")); l.R(3, 1, 5, 1, Hex("e8384a")); l.P(4, 0, Hex("e8384a"));
		l.R(0, 4, 0, 6, Hex("e8384a")); l.R(8, 4, 8, 6, Hex("e8384a")); l.R(1, 7, 3, 7, Hex("e8384a")); l.R(5, 7, 7, 7, Hex("e8384a"));
		l.P(2, 5, Hex("ff9aa8"));
		l.Contorno(CONTORNO);
		b.iconoVida = Guardar("Interfaz/icono_vida", l, CENTRO, PPU_UI);

		l = new Lienzo(10, 10);
		l.Elipse(5f, 5f, 4.5f, 4.5f, Hex("f5b82e"));
		l.Elipse(5f, 5f, 3f, 3f, Hex("ffd95a"));
		l.R(5, 3, 5, 7, Hex("c88a10"));
		l.Contorno(Hex("6a4000"));
		b.iconoMoneda = Guardar("Interfaz/icono_moneda", l, CENTRO, PPU_UI);

		l = new Lienzo(10, 10);
		l.Elipse(5f, 5f, 4.5f, 4.5f, Hex("f4f4f4"));
		l.R(5, 5, 5, 8, Hex("2a2a33")); l.R(5, 5, 7, 5, Hex("2a2a33"));
		l.Contorno(CONTORNO);
		b.iconoReloj = Guardar("Interfaz/icono_reloj", l, CENTRO, PPU_UI);

		l = new Lienzo(10, 10);
		l.R(1, 1, 8, 8, Hex("2fa84f")); l.R(3, 3, 6, 6, Hex("ffffff"));
		l.Contorno(CONTORNO);
		b.iconoNivel = Guardar("Interfaz/icono_nivel", l, CENTRO, PPU_UI);

		l = new Lienzo(10, 10);
		l.Linea(1, 1, 8, 8, Hex("8fd0ff")); l.Linea(1, 3, 6, 8, Hex("8fd0ff")); l.Linea(3, 1, 8, 6, Hex("8fd0ff"));
		l.Contorno(CONTORNO);
		b.iconoEsquiva = Guardar("Interfaz/icono_esquiva", l, CENTRO, PPU_UI);

		b.iconosMejora = new Sprite[4];
		//salud (corazón), daño (espada de código), defensa (escudo), velocidad (zapato con alas)
		l = new Lienzo(12, 12);
		l.Elipse(4f, 7.5f, 3f, 3f, Hex("e8384a")); l.Elipse(8f, 7.5f, 3f, 3f, Hex("e8384a"));
		for (int i = 0; i < 6; i++) l.R(1 + i, 6 - i, 10 - i, 6 - i, Hex("e8384a"));
		l.R(3, 3, 8, 3, Hex("e8384a"));
		l.P(3, 8, Hex("ffb0b8"));
		l.Contorno(CONTORNO);
		b.iconosMejora[0] = Guardar("Interfaz/mejora_salud", l, CENTRO, PPU_UI);
		l = new Lienzo(12, 12);
		foreach (int g in new[] { 0, 1 }) { var cd = Hex("ffd34d"); l.Linea(4 + g, 10, 1 + g, 6, cd); l.Linea(1 + g, 6, 4 + g, 2, cd); l.Linea(7 + g, 10, 10 + g, 6, cd); l.Linea(10 + g, 6, 7 + g, 2, cd); }
		l.Linea(5, 1, 6, 11, Hex("ffffff"));
		l.Contorno(CONTORNO);
		b.iconosMejora[1] = Guardar("Interfaz/mejora_dano", l, CENTRO, PPU_UI);
		l = new Lienzo(12, 12);
		l.R(2, 4, 9, 10, Hex("4f8aff")); for (int i = 0; i < 4; i++) l.R(2 + i, 4 - i, 9 - i, 4 - i, Hex("4f8aff"));
		l.R(5, 2, 6, 9, Hex("bcd4ff")); l.R(3, 7, 8, 8, Hex("bcd4ff"));
		l.Contorno(CONTORNO);
		b.iconosMejora[2] = Guardar("Interfaz/mejora_defensa", l, CENTRO, PPU_UI);
		l = new Lienzo(12, 12);
		l.R(2, 1, 9, 3, Hex("f2c12e")); l.R(2, 4, 5, 7, Hex("f2c12e")); l.R(9, 1, 10, 2, Hex("ffffff"));
		l.Linea(6, 6, 10, 9, Hex("ffffff")); l.Linea(6, 5, 11, 7, Hex("ffffff"));
		l.Contorno(CONTORNO);
		b.iconosMejora[3] = Guardar("Interfaz/mejora_velocidad", l, CENTRO, PPU_UI);
	}
}
