using System.Collections.Generic;
using UnityEngine;

//Personajes en pixel art: los tres estudiantes y los profesores, con todas sus poses.
//Todos se dibujan con el mismo "muñeco" paramétrico (proporciones, ropa, peinado, accesorios y objeto en la mano).
public static partial class ConstructorProyecto {

	class Proporciones {
		public int W, H, zapatoH, piernaH, piernaW, sep, torsoH, torsoW, brazoW, brazoH, cuelloH, cabezaW, cabezaH;
	}

	static readonly Proporciones ESTUDIANTE = new Proporciones {
		W = 34, H = 38, zapatoH = 2, piernaH = 7, piernaW = 3, sep = 2, torsoH = 10, torsoW = 10, brazoW = 2, brazoH = 8, cuelloH = 1, cabezaW = 12, cabezaH = 12
	};

	//Lienzo de 64 × 64: deja sitio a los objetos de cada ataque (ventanas, escudo, diagrama de Gantt…)
	static readonly Proporciones PROFESOR = new Proporciones {
		W = 64, H = 64, zapatoH = 2, piernaH = 12, piernaW = 4, sep = 2, torsoH = 13, torsoW = 14, brazoW = 3, brazoH = 11, cuelloH = 2, cabezaW = 13, cabezaH = 13
	};

	class Apariencia {
		public string nombre;
		public Proporciones pr;
		public Color piel, pelo, camisa, pantalon, zapatos, chaqueta = Color.clear, detalle = Color.clear, efecto = Color.white;
		public string peinado = "corto";   //corto, rizado, rizadoCorto, largo, puntas, calvo, rapado, gorra, canoso, entrecano
		public bool gafas, barba, bigote, corbata, mochila, capucha, banda, falda, sueter;
		public string objeto = "";         //laptop, libro, antena, portapapeles, diploma, orbe
	}

	class Pose {
		public int cuerpoY;                //desplazamiento vertical de torso, brazos y cabeza
		public int levantaIzq, levantaDer; //pierna levantada
		public int brazoIzq, brazoDer;     //0 abajo, 1 adelante, 2 extendido, 3 arriba, 4 al pecho, 5 atrás, 6 cruzados, 8 apoyado en el suelo
		public bool espalda, ojosX, ojosCerrados, arrodillado, sentado, inclinado, aGatas;
		public Color brilloColor = Color.clear;
		public bool objetoVisible = true;
		public bool brillo;                //aura del color de efecto
		public bool toga, diploma, diplomaArriba;
	}

	// ------------------------------------------------ Dibujo del muñeco

	//Puntos de referencia del dibujo, para colocar los objetos de cada ataque
	struct Anclas {
		public int cx, hombro, torsoL, torsoR, torsoTop, cuerpoBase, cabezaBase, cabezaTop;
		public Vector2Int manoDer, manoIzq;
	}

	static Lienzo Dibujar(Apariencia a, Pose p) => Dibujar(a, p, out _);

	static Lienzo Dibujar(Apariencia a, Pose p, out Anclas an) {
		var pr = a.pr;
		var l = new Lienzo(pr.W, pr.H);
		int cx = pr.W / 2;
		int baseY = 0;
		int piernaH = pr.piernaH;
		if (p.arrodillado || p.aGatas) { piernaH = Mathf.Max(2, pr.piernaH / 2 - 1); }
		if (p.sentado) { piernaH = 3; }
		int cuerpoBase = baseY + pr.zapatoH + piernaH + p.cuerpoY;
		int torsoTop = cuerpoBase + pr.torsoH - 1;
		int torsoL = cx - pr.torsoW / 2, torsoR = cx + pr.torsoW / 2 - 1;
		int cabezaBase = torsoTop + 1 + pr.cuelloH;
		int cabezaL = cx - pr.cabezaW / 2, cabezaR = cabezaL + pr.cabezaW - 1;
		int cabezaTop = cabezaBase + pr.cabezaH - 1;
		int incl = p.inclinado ? 1 : 0;

		Color pielS = Osc(a.piel, 0.82f);
		Color ropaTorso = a.chaqueta.a > 0f ? a.chaqueta : a.camisa;
		Color manga = ropaTorso;
		Color pant = a.pantalon;
		if (p.toga) { ropaTorso = Hex("1d1d2a"); manga = ropaTorso; pant = Hex("1d1d2a"); }

		// ---- Piernas y zapatos
		int pIzqL = cx - pr.sep / 2 - pr.piernaW, pDerL = cx + pr.sep / 2 + (pr.sep % 2);
		void Pierna(int x0, int levanta) {
			int alto = piernaH - levanta;
			int y0 = baseY + levanta;
			if (p.sentado) {
				//muslos hacia el frente (se ven cortos)
				l.R(x0, y0 + pr.zapatoH, x0 + pr.piernaW - 1, y0 + pr.zapatoH + alto - 1, pant);
				l.R(x0, y0, x0 + pr.piernaW - 1, y0 + pr.zapatoH - 1, a.zapatos);
				return;
			}
			l.R(x0, y0 + pr.zapatoH, x0 + pr.piernaW - 1, y0 + pr.zapatoH + alto - 1, pant);
			l.R(x0 + pr.piernaW - 1, y0 + pr.zapatoH, x0 + pr.piernaW - 1, y0 + pr.zapatoH + alto - 1, Osc(pant, 0.8f));
			l.R(x0 - (x0 < cx ? 1 : 0), y0, x0 + pr.piernaW - 1 + (x0 < cx ? 0 : 1), y0 + pr.zapatoH - 1, a.zapatos);
			l.R(x0, y0 + pr.zapatoH - 1, x0 + pr.piernaW - 1, y0 + pr.zapatoH - 1, Cla(a.zapatos, 0.25f));
		}
		if (a.falda && !p.toga && !p.sentado) {
			Pierna(pIzqL, p.levantaIzq);
			Pierna(pDerL, p.levantaDer);
			//falda sobre la parte alta de las piernas
			int fy = cuerpoBase - piernaH / 2;
			l.R(torsoL, fy, torsoR, cuerpoBase - 1, pant);
			l.R(torsoL - 1, fy, torsoL - 1, fy + 1, pant);
			l.R(torsoR + 1, fy, torsoR + 1, fy + 1, pant);
			//medias color piel
			l.R(pIzqL, baseY + pr.zapatoH + p.levantaIzq, pIzqL + pr.piernaW - 1, fy - 1, pielS);
			l.R(pDerL, baseY + pr.zapatoH + p.levantaDer, pDerL + pr.piernaW - 1, fy - 1, pielS);
		} else {
			Pierna(pIzqL, p.levantaIzq);
			Pierna(pDerL, p.levantaDer);
		}
		if (p.toga) l.R(torsoL, baseY + pr.zapatoH, torsoR, cuerpoBase - 1, ropaTorso);

		// ---- Brazos (los de atrás se dibujan antes del torso)
		void Brazo(bool izq, int modo, bool despues) {
			bool alFrente = modo == 4 || modo == 2 || modo == 3 || modo == 6;
			if (alFrente != despues) return;
			int x0 = izq ? torsoL - pr.brazoW : torsoR + 1;
			int x1 = x0 + pr.brazoW - 1;
			int hombro = torsoTop - 1;
			int signo = izq ? -1 : 1;
			switch (modo) {
				case 0:
				case 1:
				case 5: {
					int subir = modo == 1 ? 1 : 0;
					int y0 = hombro - pr.brazoH + 1 + subir;
					l.R(x0, y0 + 2, x1, hombro, manga);
					l.R(x0, y0, x1, y0 + 1, p.toga ? manga : a.piel);
					if (p.toga) l.R(x0, y0, x1, y0, a.piel);
					l.R(izq ? x0 : x1, y0 + 2, izq ? x0 : x1, hombro, Osc(manga, 0.82f));
					if (a.sueter) l.R(x0, y0 + 2, x1, y0 + 2, Osc(manga, 0.82f));
					break;
				}
				case 6: { //brazos cruzados sobre el pecho
					int codo = hombro - pr.brazoH / 2 - 1;
					l.R(x0, codo, x1, hombro, manga);
					l.R(izq ? x0 : x1, codo, izq ? x0 : x1, hombro, Osc(manga, 0.82f));
					//saco abotonado bajo los brazos (tapa la camisa)
					if (izq && a.chaqueta.a > 0f) {
						l.R(cx - 2, cuerpoBase + 1, cx + 1, codo - 1, a.chaqueta);
						l.P(cx, cuerpoBase + 3, Osc(a.chaqueta, 0.6f));
						l.R(cx, cuerpoBase + 1, cx, codo - 1, Osc(a.chaqueta, 0.8f));
					}
					//antebrazo cruzando: el izquierdo abajo, el derecho encima
					int yb = izq ? codo - 1 : codo + 2;
					int xa = izq ? x0 : torsoL + 1, xb = izq ? torsoR - 1 : x1;
					var mg = izq ? Osc(manga, 0.88f) : Cla(manga, 0.08f);
					l.R(xa, yb, xb, yb + 3, mg);
					l.R(xa, yb, xb, yb, Osc(manga, 0.62f));
					l.R(xa, yb + 3, xb, yb + 3, Osc(mg, 0.85f));
					if (a.sueter) { l.R(izq ? xb - 3 : xa + 2, yb, izq ? xb - 3 : xa + 2, yb + 2, Osc(mg, 0.82f)); }
					//mano que asoma bajo el otro brazo
					if (izq) l.R(xb + 1, yb + 1, xb + 2, yb + 2, a.piel); else l.R(xa - 2, yb + 1, xa - 1, yb + 2, a.piel);
					break;
				}
				case 8: { //apoyado en el suelo (derrota a gatas)
					l.R(x0, 2, x1, hombro, manga);
					l.R(x0, 0, x1, 1, a.piel);
					l.R(izq ? x0 : x1, 2, izq ? x0 : x1, hombro, Osc(manga, 0.82f));
					break;
				}
				case 2: { //extendido hacia el lado (ataque)
					int largo = Mathf.Min(pr.brazoH, 8);
					int xa = izq ? x1 : x0;
					int xb = xa + signo * (largo - 1);
					int ya = hombro - pr.brazoW + 1;
					l.R(xa, ya, xb - signo * 2, hombro, manga);
					l.R(xb - signo, ya, xb, hombro, a.piel);
					l.R(xa, ya, xb - signo * 2, ya, Osc(manga, 0.8f));
					break;
				}
				case 3: { //arriba
					int y0 = hombro;
					int y1 = hombro + pr.brazoH - 1;
					int xs = izq ? x0 - 1 : x0 + 1;
					l.R(xs, y0, xs + pr.brazoW - 1, y1 - 2, manga);
					l.R(xs, y1 - 1, xs + pr.brazoW - 1, y1, a.piel);
					break;
				}
				case 4: { //al pecho
					int codo = hombro - pr.brazoH / 2;
					l.R(x0, codo, x1, hombro, manga);
					int xin = izq ? torsoL + 1 : torsoR - 1;
					int xa = Mathf.Min(x0, xin), xb = Mathf.Max(x1, xin);
					l.R(xa, codo - 1, xb, codo + 1, manga);
					l.R(izq ? xb - 1 : xa, codo - 1, izq ? xb : xa + 1, codo + 1, a.piel);
					break;
				}
			}
		}
		int bi = p.espalda ? p.brazoDer : p.brazoIzq;
		int bd = p.espalda ? p.brazoIzq : p.brazoDer;
		Brazo(true, bi, false);
		Brazo(false, bd, false);

		// ---- Torso
		l.R(torsoL + incl, cuerpoBase, torsoR + incl, torsoTop, ropaTorso);
		l.R(torsoR + incl, cuerpoBase, torsoR + incl, torsoTop, Osc(ropaTorso, 0.82f));
		l.R(torsoL + incl, cuerpoBase, torsoR + incl, cuerpoBase, Osc(ropaTorso, 0.85f));
		if (!p.espalda && !p.toga) {
			if (a.chaqueta.a > 0f) {
				//camisa visible en el centro
				l.R(cx - 2 + incl, cuerpoBase + 2, cx + 1 + incl, torsoTop, a.camisa);
				l.R(cx - 3 + incl, torsoTop - 3, cx - 3 + incl, torsoTop, Osc(a.chaqueta, 0.75f));
				l.R(cx + 2 + incl, torsoTop - 3, cx + 2 + incl, torsoTop, Osc(a.chaqueta, 0.75f));
			} else {
				//cuello de la camisa
				l.R(cx - 2 + incl, torsoTop, cx + 1 + incl, torsoTop, Osc(a.camisa, 0.75f));
			}
			if (a.corbata) {
				l.R(cx - 1 + incl, torsoTop - 6, cx + incl, torsoTop, a.detalle);
				l.R(cx - 1 + incl, torsoTop - 7, cx + incl, torsoTop - 7, Osc(a.detalle, 0.7f));
			}
			if (a.capucha) {
				l.R(torsoL + 1 + incl, torsoTop - 1, torsoR - 1 + incl, torsoTop, Osc(a.camisa, 0.7f));
				l.R(cx - 2 + incl, cuerpoBase + 1, cx + 1 + incl, cuerpoBase + 3, Osc(a.camisa, 0.85f));
				l.P(cx - 1 + incl, torsoTop - 2, Hex("e8e8e8"));
				l.P(cx + incl, torsoTop - 3, Hex("e8e8e8"));
			}
			if (a.detalle.a > 0f && !a.corbata && !a.capucha) {
				//franja de la chaqueta deportiva o del polo
				l.R(torsoL + incl, cuerpoBase + pr.torsoH / 2, torsoR + incl, cuerpoBase + pr.torsoH / 2, a.detalle);
			}
			if (a.mochila) {
				l.R(torsoL + 1 + incl, cuerpoBase + 2, torsoL + 1 + incl, torsoTop, Hex("2a2a33"));
				l.R(torsoR - 1 + incl, cuerpoBase + 2, torsoR - 1 + incl, torsoTop, Hex("2a2a33"));
			}
		}
		if (a.sueter && !p.espalda) {
			//punto de suéter: costillas verticales, bajo y cuello redondo
			for (int x = torsoL + 1; x < torsoR; x += 3) l.R(x + incl, cuerpoBase + 2, x + incl, torsoTop - 2, Osc(a.camisa, 0.92f));
			for (int x = torsoL; x <= torsoR; x += 2) l.R(x + incl, cuerpoBase, x + incl, cuerpoBase + 1, Osc(a.camisa, 0.8f));
			l.R(cx - 3 + incl, torsoTop - 1, cx + 2 + incl, torsoTop, Osc(a.camisa, 0.78f));
			l.R(cx - 2 + incl, torsoTop, cx + 1 + incl, torsoTop, Osc(a.piel, 0.82f));
		}
		if (p.espalda && a.mochila) {
			l.R(torsoL + 1, cuerpoBase + 1, torsoR - 1, torsoTop - 1, Hex("33384a"));
			l.R(torsoL + 2, cuerpoBase + 2, torsoR - 2, cuerpoBase + 4, Hex("454b63"));
			l.R(torsoL + 1, torsoTop - 1, torsoR - 1, torsoTop - 1, Hex("22252f"));
		}
		if (p.toga) {
			//estola verde y blanca
			l.R(cx - 3, cuerpoBase - piernaH / 2, cx - 2, torsoTop, Hex("2fa84f"));
			l.R(cx + 1, cuerpoBase - piernaH / 2, cx + 2, torsoTop, Hex("2fa84f"));
			l.R(cx - 1, torsoTop - 1, cx, torsoTop, Hex("ffffff"));
		}

		// ---- Cuello y cabeza
		l.R(cx - 2 + incl, torsoTop + 1, cx + 1 + incl, cabezaBase - 1 + 0, pielS);
		void Cabeza(int dx) {
			int L = cabezaL + dx, Rr = cabezaR + dx;
			l.R(L, cabezaBase + 1, Rr, cabezaTop - 1, a.piel);
			l.R(L + 1, cabezaBase, Rr - 1, cabezaTop, a.piel);
			//orejas
			l.P(L - 1, cabezaBase + pr.cabezaH / 2 - 1, pielS);
			l.P(L - 1, cabezaBase + pr.cabezaH / 2, pielS);
			l.P(Rr + 1, cabezaBase + pr.cabezaH / 2 - 1, pielS);
			l.P(Rr + 1, cabezaBase + pr.cabezaH / 2, pielS);
			//sombra lateral
			l.R(Rr, cabezaBase + 1, Rr, cabezaTop - 2, pielS);
		}
		Cabeza(incl);
		int ojoY = cabezaBase + pr.cabezaH * 2 / 5;
		if (!p.espalda) {
			int oi = cx - 3 + incl, od = cx + 2 + incl;
			var ojo = Hex("1a1622");
			if (p.ojosX) {
				foreach (int ox in new[] { oi, od }) { l.P(ox - 1, ojoY + 1, ojo); l.P(ox + 1, ojoY + 1, ojo); l.P(ox, ojoY, ojo); l.P(ox - 1, ojoY - 1, ojo); l.P(ox + 1, ojoY - 1, ojo); }
			} else if (p.ojosCerrados) {
				l.R(oi - 1, ojoY, oi, ojoY, ojo);
				l.R(od, ojoY, od + 1, ojoY, ojo);
			} else {
				l.R(oi, ojoY, oi, ojoY + 1, ojo);
				l.R(od, ojoY, od, ojoY + 1, ojo);
				l.P(oi, ojoY + 1, Hex("3a3450"));
				l.P(od, ojoY + 1, Hex("3a3450"));
			}
			//boca y mejillas
			int bocaY = cabezaBase + 2;
			l.R(cx - 1 + incl, bocaY, cx + incl, bocaY, p.ojosX ? Hex("6a2020") : Osc(a.piel, 0.6f));
			if (p.brillo || p.diplomaArriba) { l.P(cx - 2 + incl, bocaY + 1, Osc(a.piel, 0.6f)); l.P(cx + 1 + incl, bocaY + 1, Osc(a.piel, 0.6f)); }
			l.P(oi - 1, ojoY - 2, Color.Lerp(a.piel, Hex("ff8080"), 0.35f));
			l.P(od + 1, ojoY - 2, Color.Lerp(a.piel, Hex("ff8080"), 0.35f));
			if (a.gafas) {
				var mont = Hex("2b2b38");
				foreach (int ox in new[] { oi, od }) {
					l.R(ox - 1, ojoY - 1, ox + 1, ojoY - 1, mont);
					l.R(ox - 1, ojoY + 2, ox + 1, ojoY + 2, mont);
					l.R(ox - 1, ojoY - 1, ox - 1, ojoY + 2, mont);
					l.R(ox + 1, ojoY - 1, ox + 1, ojoY + 2, mont);
				}
				l.R(oi + 2, ojoY + 1, od - 2, ojoY + 1, mont);
				l.P(oi, ojoY - 0, Hex("9fd6ff", 1f));
			}
			if (a.barba) {
				l.R(cabezaL + 1 + incl, cabezaBase, cabezaR - 1 + incl, cabezaBase + 1, a.pelo);
				l.R(cabezaL + incl, cabezaBase + 1, cabezaL + incl, cabezaBase + 4, a.pelo);
				l.R(cabezaR + incl, cabezaBase + 1, cabezaR + incl, cabezaBase + 4, a.pelo);
				l.R(cx - 1 + incl, cabezaBase + 2, cx + incl, cabezaBase + 2, Osc(a.piel, 0.55f));
				l.R(cx - 2 + incl, cabezaBase + 3, cx + 1 + incl, cabezaBase + 3, a.pelo);
			}
			if (a.bigote) l.R(cx - 2 + incl, cabezaBase + 3, cx + 1 + incl, cabezaBase + 3, a.pelo);
		}

		// ---- Peinado
		var pelo = a.pelo;
		var peloS = Osc(pelo, 0.75f);
		int Lh = cabezaL + incl, Rh = cabezaR + incl;
		void Brillo() {
			//reflejo de la calva
			if (p.espalda) return;
			l.R(Lh + 2, cabezaTop - 2, Lh + 4, cabezaTop - 2, Cla(a.piel, 0.3f));
			l.P(Lh + 2, cabezaTop - 3, Cla(a.piel, 0.3f));
			l.R(Lh + 1, cabezaTop, Rh - 1, cabezaTop, Cla(a.piel, 0.08f));
		}
		switch (a.peinado) {
			case "calvo":
				if (p.espalda) l.R(Lh + 1, cabezaBase + 2, Rh - 1, cabezaBase + 4, pelo);
				l.R(Lh - 1, ojoY, Lh, ojoY + 4, pelo);
				l.R(Rh, ojoY, Rh + 1, ojoY + 4, pelo);
				l.R(Lh + 1, ojoY + 5, Lh + 1, ojoY + 5, pelo);
				l.R(Rh - 1, ojoY + 5, Rh - 1, ojoY + 5, pelo);
				Brillo();
				break;
			case "rapado":
				l.R(Lh - 1, ojoY + 1, Lh - 1, ojoY + 3, Osc(a.piel, 0.7f));
				l.R(Rh + 1, ojoY + 1, Rh + 1, ojoY + 3, Osc(a.piel, 0.7f));
				Brillo();
				break;
			case "rizadoCorto":
				l.Elipse(cx + incl, cabezaTop - 0.5f, pr.cabezaW / 2f + 1f, 3.6f, pelo);
				for (int i = Lh; i <= Rh; i += 2) l.P(i, cabezaTop + 3, pelo);
				for (int i = Lh + 1; i <= Rh; i += 3) { l.P(i, cabezaTop + 1, peloS); l.P(i + 1, cabezaTop - 1, peloS); }
				l.R(Lh - 1, ojoY + 2, Lh, cabezaTop, pelo);
				l.R(Rh, ojoY + 2, Rh + 1, cabezaTop, pelo);
				if (p.espalda) l.R(Lh - 1, cabezaBase + 2, Rh + 1, cabezaTop, pelo);
				break;
			case "entrecano": {
				//canoso con volumen, peinado hacia atrás
				var claro = Cla(pelo, 0.45f);
				l.R(Lh - 1, cabezaTop - 2, Rh + 1, cabezaTop + 1, pelo);
				l.R(Lh, cabezaTop + 2, Rh, cabezaTop + 3, pelo);
				l.R(Lh + 2, cabezaTop + 4, Rh - 2, cabezaTop + 4, pelo);
				l.R(Lh - 1, ojoY + 1, Lh, cabezaTop, pelo);
				l.R(Rh, ojoY + 1, Rh + 1, cabezaTop, pelo);
				for (int i = Lh; i <= Rh - 1; i += 3) l.Linea(i, cabezaTop - 1, i + 2, cabezaTop + 2, claro);
				l.R(Lh + 1, cabezaTop + 3, Rh - 2, cabezaTop + 3, claro);
				l.R(Rh + 1, ojoY + 1, Rh + 1, cabezaTop, peloS);
				if (p.espalda) l.R(Lh - 1, cabezaBase + 2, Rh + 1, cabezaTop, pelo);
				break;
			}
			case "rizado":
				l.Elipse(cx + incl, cabezaTop - 1.5f, pr.cabezaW / 2f + 1.5f, 4.6f, pelo);
				for (int i = Lh - 1; i <= Rh + 1; i += 2) l.P(i, cabezaTop + 3, pelo);
				for (int i = Lh; i <= Rh; i += 3) l.P(i, cabezaTop + 1, peloS);
				l.R(Lh - 1, ojoY + 1, Lh, cabezaTop, pelo);
				l.R(Rh, ojoY + 1, Rh + 1, cabezaTop, pelo);
				if (p.espalda) l.R(Lh - 1, cabezaBase + 1, Rh + 1, cabezaTop, pelo);
				break;
			case "largo":
				l.R(Lh - 1, cabezaTop - 3, Rh + 1, cabezaTop + 1, pelo);
				l.R(Lh, cabezaTop + 2, Rh, cabezaTop + 2, pelo);
				l.R(Lh - 1, torsoTop - 3, Lh + 1, cabezaTop, pelo);
				l.R(Rh - 1, torsoTop - 3, Rh + 1, cabezaTop, pelo);
				l.R(Lh + 2, cabezaTop - 4, cx - 1 + incl, cabezaTop - 4, pelo);
				if (p.espalda) l.R(Lh - 1, torsoTop - 4, Rh + 1, cabezaTop, pelo);
				l.R(Rh + 1, torsoTop - 3, Rh + 1, cabezaTop, peloS);
				break;
			case "puntas":
				l.R(Lh - 1, cabezaTop - 2, Rh + 1, cabezaTop + 1, pelo);
				for (int i = Lh - 1; i <= Rh; i += 3) { l.P(i, cabezaTop + 2, pelo); l.P(i + 1, cabezaTop + 2, pelo); l.P(i + 1, cabezaTop + 3, pelo); }
				l.R(Lh - 1, ojoY + 2, Lh, cabezaTop, pelo);
				l.R(Rh, ojoY + 2, Rh + 1, cabezaTop, pelo);
				l.R(Lh + 1, cabezaTop - 3, Lh + 3, cabezaTop - 3, pelo);
				if (p.espalda) l.R(Lh - 1, cabezaBase + 2, Rh + 1, cabezaTop, pelo);
				break;
			case "gorra": {
				var gorra = a.detalle.a > 0f ? a.detalle : Hex("222222");
				l.R(Lh - 1, cabezaTop - 2, Rh + 1, cabezaTop + 1, gorra);
				l.R(Lh, cabezaTop + 2, Rh, cabezaTop + 2, gorra);
				l.R(cx - 1 + incl, cabezaTop - 1, cx + incl, cabezaTop, Hex("ffffff"));
				//visera hacia atrás: asoma por arriba a un lado
				l.R(Rh - 1, cabezaTop + 1, Rh + 2, cabezaTop + 2, Osc(gorra, 0.7f));
				l.R(Lh - 1, ojoY + 1, Lh, cabezaTop - 3, pelo);
				l.R(Rh, ojoY + 1, Rh + 1, cabezaTop - 3, pelo);
				if (p.espalda) l.R(Lh - 1, cabezaBase + 2, Rh + 1, cabezaTop - 3, pelo);
				break;
			}
			default: //corto y canoso
				l.R(Lh - 1, cabezaTop - 2, Rh + 1, cabezaTop + 1, pelo);
				l.R(Lh, cabezaTop + 2, Rh, cabezaTop + 2, pelo);
				l.R(Lh - 1, ojoY + 2, Lh, cabezaTop, pelo);
				l.R(Rh, ojoY + 2, Rh + 1, cabezaTop, pelo);
				l.R(Lh + 1, cabezaTop - 3, cx + 1 + incl, cabezaTop - 3, pelo);
				if (a.peinado == "canoso") { l.R(Lh - 1, ojoY + 2, Lh - 1, ojoY + 4, Hex("d8d8d8")); l.R(Rh + 1, ojoY + 2, Rh + 1, ojoY + 4, Hex("d8d8d8")); }
				if (p.espalda) l.R(Lh - 1, cabezaBase + 2, Rh + 1, cabezaTop, pelo);
				l.R(Lh, cabezaTop + 1, Rh, cabezaTop + 1, Cla(pelo, 0.15f));
				break;
		}
		if (a.banda) l.R(Lh - 1, cabezaTop - 4, Rh + 1, cabezaTop - 3, a.detalle);
		if (p.toga) {
			//birrete
			var bir = Hex("15151c");
			l.R(Lh - 1, cabezaTop, Rh + 1, cabezaTop + 2, bir);
			l.R(Lh - 4, cabezaTop + 3, Rh + 4, cabezaTop + 3, bir);
			l.R(Lh - 2, cabezaTop + 4, Rh + 2, cabezaTop + 4, Osc(bir, 1.4f));
			l.R(Rh + 3, cabezaTop - 3, Rh + 3, cabezaTop + 3, Hex("ffd23c"));
			l.P(Rh + 3, cabezaTop - 4, Hex("ffd23c"));
		}

		// ---- Brazos de delante y objeto
		Brazo(true, bi, true);
		Brazo(false, bd, true);
		if (p.objetoVisible) Objeto(l, a, p, pr, cx, torsoL, torsoR, torsoTop, cuerpoBase);
		if (p.diploma || p.diplomaArriba) Diploma(l, p, pr, cx, torsoL, torsoR, torsoTop);

		l.Contorno(CONTORNO);
		if (p.brillo) l.Contorno(p.brilloColor.a > 0f ? p.brilloColor : a.efecto);

		int hb = torsoTop - 1;
		Vector2Int Mano(int modo, bool izq) {
			int s = izq ? -1 : 1;
			int borde = izq ? torsoL : torsoR;
			switch (modo) {
				case 2: return new Vector2Int(borde + s * Mathf.Min(pr.brazoH, 8), hb - 1);
				case 3: return new Vector2Int(borde + s * 3, hb + pr.brazoH - 1);
				case 4: case 6: return new Vector2Int(cx + s * 2, hb - pr.brazoH / 2);
				default: return new Vector2Int(borde + s * (1 + pr.brazoW / 2), hb - pr.brazoH + 1);
			}
		}
		an = new Anclas {
			cx = cx + incl, hombro = hb, torsoL = torsoL + incl, torsoR = torsoR + incl, torsoTop = torsoTop, cuerpoBase = cuerpoBase,
			cabezaBase = cabezaBase, cabezaTop = cabezaTop,
			manoDer = Mano(bd, false) + new Vector2Int(incl, 0), manoIzq = Mano(bi, true) + new Vector2Int(incl, 0)
		};
		return l;
	}

	static void Aura(Lienzo l, Color c) {
		var copia = (Color[])l.px.Clone();
		for (int y = 0; y < l.h; y++) for (int x = 0; x < l.w; x++) {
			if (copia[y * l.w + x].a > 0.5f) continue;
			int n = 0;
			for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) {
				int xx = x + dx, yy = y + dy;
				if (xx >= 0 && yy >= 0 && xx < l.w && yy < l.h && copia[yy * l.w + xx].a > 0.5f) n++;
			}
			if (n > 0 && (x + y) % 2 == 0) l.Poner(x, y, new Color(c.r, c.g, c.b, 1f));
		}
	}

	static void Objeto(Lienzo l, Apariencia a, Pose p, Proporciones pr, int cx, int torsoL, int torsoR, int torsoTop, int cuerpoBase) {
		int hombro = torsoTop - 1;
		var e = a.efecto;
		//mano derecha según la pose
		int manoX = p.brazoDer == 2 ? torsoR + Mathf.Min(pr.brazoH, 8) : torsoR + 1 + pr.brazoW / 2;
		int manoY = p.brazoDer == 2 ? hombro - pr.brazoW / 2 : p.brazoDer == 3 ? hombro + pr.brazoH : hombro - pr.brazoH + 1;
		switch (a.objeto) {
			case "orbe":
				if (p.brazoDer != 2) return;
				l.Elipse(manoX + 1.5f, manoY + 0.5f, 2.6f, 2.6f, e);
				l.Elipse(manoX + 1.5f, manoY + 0.5f, 1.2f, 1.2f, Color.white);
				break;
			case "laptop":
				if (p.brazoDer == 4 || p.brazoIzq == 4) {
					//portátil abierto frente al pecho, pantalla violeta
					int y0 = hombro - pr.brazoH / 2 - 1;
					l.R(cx - 5, y0 - 1, cx + 4, y0, Hex("9aa0b0"));
					l.R(cx - 4, y0 + 1, cx + 3, y0 + 6, Hex("3a3f52"));
					l.R(cx - 3, y0 + 2, cx + 2, y0 + 5, e);
					l.R(cx - 2, y0 + 4, cx, y0 + 4, Color.white);
					l.R(cx - 2, y0 + 3, cx + 1, y0 + 3, Cla(e, 0.5f));
				} else if (p.brazoDer == 2) {
					l.R(manoX - 1, manoY - 2, manoX + 3, manoY + 3, Cla(e, 0.3f));
					l.R(manoX, manoY - 1, manoX + 2, manoY + 2, Color.white);
				} else {
					//portátil cerrado bajo el brazo
					l.R(torsoR + 1, hombro - pr.brazoH + 2, torsoR + 2, hombro - 2, Hex("8e94a6"));
				}
				break;
			case "libro":
				if (p.brazoDer == 2) {
					l.Elipse(manoX + 1.5f, manoY + 0.5f, 2.4f, 2.4f, Hex("ffd34d"));
					l.Elipse(manoX + 1.5f, manoY + 0.5f, 1f, 1f, Color.white);
				} else {
					int bx = torsoL - pr.brazoW - 2, by = hombro - pr.brazoH + 2;
					if (p.brazoIzq == 3) by = hombro + pr.brazoH - 2;
					l.R(bx, by, bx + 3, by + 5, Hex("7a2b2b"));
					l.R(bx + 1, by + 1, bx + 3, by + 4, Hex("f1e6c8"));
					l.R(bx, by + 2, bx, by + 3, Hex("ffd34d"));
				}
				break;
			case "antena": {
				int ax = p.brazoDer == 2 ? manoX : torsoR + 1 + pr.brazoW / 2;
				int ay0 = p.brazoDer == 3 ? hombro + pr.brazoH - 1 : p.brazoDer == 2 ? manoY : hombro - pr.brazoH + 2;
				int largo = p.brazoDer == 3 ? 8 : 14;
				l.R(ax, ay0, ax, ay0 + largo, Hex("b8c0d0"));
				l.R(ax - 1, ay0 + largo - 4, ax + 1, ay0 + largo - 4, Hex("b8c0d0"));
				l.Elipse(ax + 0.5f, ay0 + largo + 1.5f, 1.8f, 1.8f, e);
				l.P(ax, ay0 + largo + 2, Color.white);
				break;
			}
			case "portapapeles": {
				int bx, by;
				if (p.brazoIzq == 4 || p.brazoDer == 4) { bx = cx - 3; by = hombro - pr.brazoH / 2 - 2; }
				else { bx = torsoL - pr.brazoW - 3; by = hombro - pr.brazoH + 1; }
				l.R(bx, by, bx + 5, by + 7, Hex("8a5a2b"));
				l.R(bx + 1, by + 1, bx + 4, by + 6, Hex("f7f7f2"));
				l.R(bx + 2, by + 7, bx + 3, by + 7, Hex("c0c0c0"));
				for (int i = 0; i < 3; i++) { l.P(bx + 1, by + 5 - i * 2, e); l.R(bx + 2, by + 5 - i * 2, bx + 4, by + 5 - i * 2, Hex("707070")); }
				if (p.brazoDer == 2) {
					l.Elipse(manoX + 1.5f, manoY + 0.5f, 2.4f, 2.4f, e);
					l.Elipse(manoX + 1.5f, manoY + 0.5f, 1f, 1f, Color.white);
				}
				break;
			}
			case "diploma":
				if (p.brazoDer == 2) {
					l.R(manoX - 1, manoY - 1, manoX + 4, manoY + 1, Hex("f7f2e0"));
					l.R(manoX + 1, manoY - 1, manoX + 1, manoY + 1, Hex("c0282d"));
				}
				break;
		}
	}

	static void Diploma(Lienzo l, Pose p, Proporciones pr, int cx, int torsoL, int torsoR, int torsoTop) {
		if (p.diplomaArriba) {
			int x = torsoR + 2, y = torsoTop + pr.brazoH + 1;
			l.R(x - 1, y - 2, x + 1, y + 3, Hex("f7f2e0"));
			l.R(x - 1, y, x + 1, y, Hex("c0282d"));
			return;
		}
		int y0 = torsoTop - pr.brazoH / 2 - 1;
		l.R(cx - 4, y0, cx + 3, y0 + 2, Hex("f7f2e0"));
		l.R(cx - 1, y0, cx, y0 + 2, Hex("c0282d"));
		l.P(cx - 4, y0 + 1, Hex("d8d0b8"));
	}

	// ------------------------------------------------ Personajes

	static Apariencia[] Estudiantes() => new[] {
		new Apariencia { nombre = "Stanley", pr = ESTUDIANTE, piel = Hex("7a4a2c"), pelo = Hex("1c1410"), camisa = Hex("2f6fd6"),
			pantalon = Hex("2c3a63"), zapatos = Hex("f0f0f0"), peinado = "rizado", capucha = true, mochila = true, objeto = "orbe", efecto = Hex("6fb4ff") },
		new Apariencia { nombre = "Christopher", pr = ESTUDIANTE, piel = Hex("e2ad80"), pelo = Hex("5a3a22"), camisa = Hex("f2c12e"),
			pantalon = Hex("23232b"), zapatos = Hex("e0453a"), peinado = "gorra", detalle = Hex("1e1e28"), objeto = "orbe", efecto = Hex("ffe14d") },
		new Apariencia { nombre = "Raidimil", pr = ESTUDIANTE, piel = Hex("b8794d"), pelo = Hex("15100c"), camisa = Hex("d63a2f"),
			pantalon = Hex("3a3a44"), zapatos = Hex("1d1d22"), peinado = "puntas", banda = true, detalle = Hex("ffffff"), objeto = "orbe", efecto = Hex("ff7a5a") },
	};

	static SpritesPersonaje CrearEstudiante(Apariencia a) {
		string c = "Personajes/" + Carpeta(a.nombre) + "/";
		Sprite S(string n, Pose p) => Guardar(c + n, Dibujar(a, p), ABAJO);
		var r = new SpritesPersonaje { nombre = a.nombre };
		r.quietoFrente = new[] { S("quieto_frente_0", new Pose()), S("quieto_frente_1", new Pose { cuerpoY = -1 }) };
		r.quietoEspalda = new[] { S("quieto_espalda_0", new Pose { espalda = true }), S("quieto_espalda_1", new Pose { espalda = true, cuerpoY = -1 }) };
		r.caminarFrente = new[] {
			S("caminar_frente_0", new Pose()),
			S("caminar_frente_1", new Pose { levantaIzq = 1, cuerpoY = 1, brazoDer = 1 }),
			S("caminar_frente_2", new Pose()),
			S("caminar_frente_3", new Pose { levantaDer = 1, cuerpoY = 1, brazoIzq = 1 }),
		};
		r.caminarEspalda = new[] {
			S("caminar_espalda_0", new Pose { espalda = true }),
			S("caminar_espalda_1", new Pose { espalda = true, levantaIzq = 1, cuerpoY = 1, brazoDer = 1 }),
			S("caminar_espalda_2", new Pose { espalda = true }),
			S("caminar_espalda_3", new Pose { espalda = true, levantaDer = 1, cuerpoY = 1, brazoIzq = 1 }),
		};
		r.ataqueFrente = S("ataque_frente", new Pose { brazoDer = 2, brillo = false });
		r.ataqueEspalda = S("ataque_espalda", new Pose { espalda = true, brazoDer = 2 });
		r.esquiva = S("esquiva", new Pose { levantaIzq = 2, cuerpoY = 1, brazoIzq = 5, brazoDer = 5, inclinado = true });
		r.dano = S("dano", new Pose { ojosX = true, brazoIzq = 3, brazoDer = 3, objetoVisible = false });
		r.derrota = S("derrota", new Pose { arrodillado = true, ojosCerrados = true, cuerpoY = 0, objetoVisible = false });
		r.graduado = new[] {
			S("graduado_0", new Pose { toga = true, objetoVisible = false }),
			S("graduado_1", new Pose { toga = true, brazoIzq = 4, brazoDer = 4, diploma = true, objetoVisible = false }),
			S("graduado_2", new Pose { toga = true, brazoDer = 3, diplomaArriba = true, objetoVisible = false, cuerpoY = 1 }),
		};
		var frente = Dibujar(a, new Pose());
		r.retrato = Guardar(c + "retrato", frente.Recorte(0, a.pr.H - 22, a.pr.W, 22), CENTRO);
		return r;
	}

	// ------------------------------------------------ Profesores (según la hoja de referencia)

	static Apariencia[] Profesores() => new[] {
		//Fausto: calvo con pelo a los lados, traje azul marino, corbata roja
		new Apariencia { nombre = "Fausto", pr = PROFESOR, piel = Hex("c8946a"), pelo = Hex("2a201c"), camisa = Hex("f4f4f0"), chaqueta = Hex("27305a"),
			pantalon = Hex("232a4a"), zapatos = Hex("3a2418"), peinado = "calvo", corbata = true, detalle = Hex("c62a2f"), efecto = Hex("b46bff") },
		//Iván: pelo rizado corto, suéter crema, pantalón azul oscuro
		new Apariencia { nombre = "Iván", pr = PROFESOR, piel = Hex("e2b48c"), pelo = Hex("2a1c14"), camisa = Hex("ece0c4"),
			pantalon = Hex("2a2f4c"), zapatos = Hex("3a2418"), peinado = "rizadoCorto", sueter = true, efecto = Hex("b46bff") },
		//Gioberty: calvo con barba, traje azul marino, corbata azul
		new Apariencia { nombre = "Gioberty", pr = PROFESOR, piel = Hex("d6a27a"), pelo = Hex("2a1e18"), camisa = Hex("f4f4f0"), chaqueta = Hex("2a3566"),
			pantalon = Hex("262e58"), zapatos = Hex("2a1a10"), peinado = "rapado", barba = true, bigote = true, corbata = true, detalle = Hex("3a78d8"), efecto = Hex("4fb6ff") },
		//Santana: canoso peinado hacia atrás, saco caqui, camisa celeste
		new Apariencia { nombre = "Santana", pr = PROFESOR, piel = Hex("cf9c72"), pelo = Hex("a8a8ac"), camisa = Hex("a9cbea"), chaqueta = Hex("b99467"),
			pantalon = Hex("34343e"), zapatos = Hex("4a2e1a"), peinado = "entrecano", efecto = Hex("4fe07a") },
		//Profesor del Proyecto Integrador (presidente del jurado; no aparece en la hoja de referencia)
		new Apariencia { nombre = "Integrador", pr = PROFESOR, piel = Hex("d6a77a"), pelo = Hex("c8c8c8"), camisa = Hex("f4f4f4"), chaqueta = Hex("4a4f5a"),
			pantalon = Hex("3a3e48"), zapatos = Hex("151515"), peinado = "canoso", bigote = true, corbata = true, detalle = Hex("b0282d"), objeto = "diploma", efecto = Hex("ffd34d") },
	};

	static readonly Color VIOLETA = Hex("b46bff"), VIOLETA_C = Hex("e6ccff"), VIOLETA_O = Hex("5a28a8");
	static readonly Color AZUL = Hex("4fb6ff"), AZUL_C = Hex("c8ecff"), AZUL_O = Hex("1f5fbf");
	static readonly Color VERDE = Hex("4fe07a"), VERDE_C = Hex("c8ffd6"), VERDE_O = Hex("1f8a3f");
	static readonly Color ORO = Hex("ffd34d"), ORO_O = Hex("c08a18");

	//Glifo de píxeles: '#' pinta, cualquier otro carácter deja el hueco. La primera fila es la de arriba.
	static void Glifo(Lienzo l, string[] filas, int x, int y, Color c, int escala = 1) {
		for (int f = 0; f < filas.Length; f++)
			for (int i = 0; i < filas[f].Length; i++)
				if (filas[f][i] == '#') l.R(x + i * escala, y + (filas.Length - 1 - f) * escala, x + (i + 1) * escala - 1, y + (filas.Length - f) * escala - 1, c);
	}

	static readonly string[] G_LLAVE_A = { "...##", "..#..", "..#..", ".#...", "#....", ".#...", "..#..", "..#..", "...##" };
	static readonly string[] G_LLAVE_C = { "##...", "..#..", "..#..", "...#.", "....#", "...#.", "..#..", "..#..", "##..." };
	static readonly string[] G_DOS = { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" };
	static readonly string[] G_ETIQUETA = { "..#.....#..", ".#.....#.#.", "#.....#...#", ".#...#...#.", "..#.#.....#" };

	static void Anillo(Lienzo l, float cx, float cy, float rx, float ry, float grosor, Color c) {
		for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
			for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++) {
				float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
				float d = Mathf.Sqrt(dx * dx + dy * dy);
				if (d <= 1f && d >= 1f - grosor / Mathf.Min(rx, ry)) l.P(x, y, c);
			}
	}

	//Ventana de código violeta: con líneas de código de colores o con el símbolo </>
	static void VentanaCodigo(Lienzo l, int x0, int y0, int w, int h, bool simbolo, int variante) {
		l.R(x0 - 1, y0 - 1, x0 + w, y0 + h, VIOLETA_C);
		l.R(x0, y0, x0 + w - 1, y0 + h - 1, VIOLETA);
		l.R(x0 + 1, y0 + 1, x0 + w - 2, y0 + h - 4, Hex("1a1430"));
		l.R(x0 + 1, y0 + h - 3, x0 + w - 2, y0 + h - 2, VIOLETA_O);
		l.P(x0 + w - 3, y0 + h - 3, Hex("ff6a6a"));
		l.P(x0 + w - 5, y0 + h - 3, Hex("ffd34d"));
		if (simbolo) {
			int sx = x0 + w / 2 - 5, sy = y0 + (h - 4) / 2 - 2;
			Glifo(l, G_ETIQUETA, sx, sy, VIOLETA_C);
			return;
		}
		Color[] col = { Hex("6fe08a"), Hex("ffd34d"), Hex("8fd0ff"), Hex("ff8ac0"), Hex("c8a8ff") };
		int fila = 0;
		for (int y = y0 + h - 6; y >= y0 + 2; y -= 2, fila++) {
			int sangria = (fila + variante) % 3 == 1 ? 2 : (fila + variante) % 3 == 2 ? 4 : 0;
			int largo = 3 + (fila * 7 + variante * 3) % Mathf.Max(1, w - 8 - sangria);
			l.R(x0 + 2 + sangria, y, Mathf.Min(x0 + w - 3, x0 + 2 + sangria + largo), y, col[(fila + variante) % col.Length]);
		}
	}

	static void ArbolNodos(Lienzo l, int x, int y, int niveles) {
		void Nodo(int nx, int ny) { l.R(nx - 1, ny - 1, nx + 1, ny + 1, ORO); l.P(nx - 1, ny + 1, Hex("fff2b0")); }
		var raiz = new Vector2Int(x + 6, y + 5);
		var hijos = new[] { new Vector2Int(x + 1, y - 1), new Vector2Int(x + 11, y - 1) };
		var nietos = new[] { new Vector2Int(x - 1, y - 7), new Vector2Int(x + 4, y - 7), new Vector2Int(x + 9, y - 7), new Vector2Int(x + 14, y - 7) };
		if (niveles >= 2) foreach (var h in hijos) l.Linea(raiz.x, raiz.y, h.x, h.y, ORO_O);
		if (niveles >= 3) for (int i = 0; i < 4; i++) l.Linea(hijos[i / 2].x, hijos[i / 2].y, nietos[i].x, nietos[i].y, ORO_O);
		Nodo(raiz.x, raiz.y);
		if (niveles >= 2) foreach (var h in hijos) Nodo(h.x, h.y);
		if (niveles >= 3) foreach (var n in nietos) Nodo(n.x, n.y);
	}

	static void Chip(Lienzo l, int x, int y, bool encendido) {
		for (int i = 1; i <= 7; i += 2) { l.R(x + i, y - 2, x + i, y + 10, Hex("9aa0b8")); l.R(x - 2, y + i, x + 10, y + i, Hex("9aa0b8")); }
		l.R(x, y, x + 8, y + 8, VIOLETA_O);
		l.R(x + 1, y + 1, x + 7, y + 7, VIOLETA);
		l.R(x + 2, y + 2, x + 6, y + 6, encendido ? ORO : ORO_O);
		l.R(x + 3, y + 3, x + 5, y + 5, encendido ? Hex("fff2b0") : ORO);
	}

	//Escudo azul con candado: lados rectos arriba y punta abajo (y = 0 es la punta)
	static void Escudo(Lienzo l, int cx, int y0, int w, int h, int pulso) {
		int corte = Mathf.RoundToInt(h * 0.45f);
		int Media(int y) => y >= corte ? w / 2 : Mathf.Max(1, Mathf.RoundToInt(w / 2f * Mathf.Pow(y / (float)corte, 0.6f)));
		for (int y = 0; y < h; y++) {
			int m = Media(y), yy = y0 + y;
			l.R(cx - m, yy, cx + m - 1, yy, AZUL_O);
			int mi = Media(Mathf.Max(0, y - 2)) - 2;
			if (y >= 2 && y < h - 2 && mi > 0) {
				l.R(cx - mi, yy, cx + mi - 1, yy, Hex("2f7fe0"));
				l.R(cx - mi, yy, cx - 1, yy, AZUL);
			}
		}
		//candado: arco y cuerpo
		int ly = y0 + h / 2 - 3;
		l.R(cx - 3, ly + 5, cx - 2, ly + 8, AZUL_C);
		l.R(cx + 1, ly + 5, cx + 2, ly + 8, AZUL_C);
		l.R(cx - 2, ly + 9, cx + 1, ly + 9, AZUL_C);
		l.R(cx - 4, ly, cx + 3, ly + 5, Hex("eef8ff"));
		l.R(cx - 4, ly, cx + 3, ly, AZUL_C);
		l.R(cx - 1, ly + 2, cx, ly + 3, AZUL_O);
		l.P(cx - 1, ly + 1, AZUL_O);
		if (pulso % 2 == 1) l.P(cx - 3, ly + 4, Color.white);
	}

	static void Bits(Lienzo l, int seed, int n, Color c, Color c2, int x0, int y0, int x1, int y1) {
		for (int i = 0; i < n; i++) {
			int x = x0 + Mathf.FloorToInt(Ruido(i, seed, 71) * (x1 - x0));
			int y = y0 + Mathf.FloorToInt(Ruido(seed, i, 72) * (y1 - y0));
			l.R(x, y, x + 1, y + 1, i % 3 == 0 ? c2 : c);
		}
	}

	static void Destellos(Lienzo l, int seed, int n, Color c, int x0, int y0, int x1, int y1) {
		for (int i = 0; i < n; i++) {
			int x = x0 + Mathf.FloorToInt(Ruido(i, seed, 73) * (x1 - x0));
			int y = y0 + Mathf.FloorToInt(Ruido(seed, i, 74) * (y1 - y0));
			l.P(x, y, c); l.P(x - 1, y, c); l.P(x + 1, y, c); l.P(x, y - 1, c); l.P(x, y + 1, c);
		}
	}

	static void Cable(Lienzo l, Vector2Int m, int largo, int fase) {
		int ex = m.x, ey = m.y;
		for (int i = 0; i <= largo; i++) {
			int x = m.x + 1 + i;
			int y = m.y + Mathf.RoundToInt(Mathf.Sin((i + fase * 2) * 0.6f) * 1.6f);
			l.R(x, y - 1, x, y, AZUL_O);
			l.P(x, y, AZUL);
			ex = x; ey = y;
		}
		//conector RJ45
		l.R(ex + 1, ey - 2, ex + 4, ey + 1, AZUL_C);
		l.R(ex + 4, ey - 1, ex + 5, ey, ORO);
		l.R(ex + 1, ey + 1, ex + 3, ey + 1, Hex("8fc8f0"));
	}

	static void Parabolica(Lienzo l, Vector2Int m, int ondas, int fase) {
		int dx = m.x + 4, dy = m.y + 3;
		l.R(m.x, m.y - 1, m.x + 2, m.y, Hex("8a94a6"));
		l.Elipse(dx + 0.5f, dy + 0.5f, 2.6f, 5.2f, Hex("d0d6e0"));
		l.Elipse(dx + 1.5f, dy + 0.5f, 1.6f, 4f, Hex("9aa4b6"));
		l.Linea(dx + 1, dy, dx + 6, dy, Hex("c0c8d4"));
		l.R(dx + 6, dy - 1, dx + 7, dy + 1, AZUL);
		for (int k = 1; k <= ondas; k++) {
			float r = 2.5f + k * 3f + (fase % 2) * 0.5f;
			for (int a = -55; a <= 55; a += 4) {
				float rad = a * Mathf.Deg2Rad;
				l.P(dx + 7 + Mathf.RoundToInt(Mathf.Cos(rad) * r), dy + Mathf.RoundToInt(Mathf.Sin(rad) * r * 1.2f), k == ondas ? AZUL_C : AZUL);
			}
		}
	}

	static void Gantt(Lienzo l, Vector2Int m, int barras) {
		int x0 = m.x + 1, y0 = m.y - 7, x1 = m.x + 17, y1 = m.y + 6;
		l.R(x0, y0, x1, y1, VERDE_O);
		l.R(x0 + 1, y0 + 1, x1 - 1, y1 - 1, Hex("f4f4ee"));
		l.R(x0 + 1, y1 - 2, x1 - 1, y1 - 1, VERDE);
		for (int x = x0 + 5; x < x1; x += 3) l.R(x, y0 + 1, x, y1 - 3, Hex("dcdcd4"));
		Color[] col = { VERDE, ORO, Hex("5fa8ff"), VERDE_O };
		for (int i = 0; i < 4; i++) {
			int y = y1 - 5 - i * 3;
			l.R(x0 + 1, y, x0 + 3, y, Hex("9a9a94"));
			if (i < barras) l.R(x0 + 5 + i * 3, y - 1, Mathf.Min(x1 - 1, x0 + 9 + i * 3), y, col[i]);
		}
	}

	static void ListaChequeo(Lienzo l, Vector2Int m, int marcadas) {
		int x0 = m.x + 1, y0 = m.y - 8, x1 = m.x + 12, y1 = m.y + 6;
		l.R(x0, y0, x1, y1, Hex("8a5a2b"));
		l.R(x0 + 1, y0 + 1, x1 - 1, y1 - 1, Hex("f7f7f2"));
		l.R(x0 + 4, y1 - 1, x1 - 4, y1 + 1, Hex("c0c4cc"));
		for (int i = 0; i < 3; i++) {
			int y = y1 - 4 - i * 4;
			l.R(x0 + 2, y - 1, x0 + 4, y + 1, Hex("b8b8b0"));
			l.R(x0 + 3, y, x0 + 3, y, Hex("f7f7f2"));
			l.R(x0 + 6, y, x1 - 2, y, Hex("8a8a84"));
			if (i < marcadas) { l.P(x0 + 2, y, VERDE_O); l.P(x0 + 3, y - 1, VERDE_O); l.Linea(x0 + 3, y - 1, x0 + 5, y + 2, VERDE_O); }
		}
		if (marcadas >= 3) {
			l.Elipse(x1 + 1.5f, y1 + 0.5f, 3.4f, 3.4f, VERDE);
			l.Linea(x1 - 1, y1, x1, y1 - 1, Color.white);
			l.Linea(x1, y1 - 1, x1 + 3, y1 + 2, Color.white);
		}
	}

	static void Tarjeta(Lienzo l, int x0, int y0, string texto) {
		l.R(x0, y0, x0 + 24, y0 + 11, VERDE_O);
		l.R(x0 + 1, y0 + 1, x0 + 23, y0 + 10, Hex("f7fff8"));
		l.R(x0 + 1, y0 + 10, x0 + 23, y0 + 10, VERDE);
		l.Texto(texto, x0 + 3, y0 + 2, Hex("1f5a34"));
	}

	static void Diagrama(Lienzo l, int x, int y) {
		l.R(x + 3, y + 6, x + 7, y + 8, VERDE);
		l.R(x + 5, y + 3, x + 5, y + 5, VERDE_O);
		l.R(x + 1, y + 3, x + 9, y + 3, VERDE_O);
		l.R(x, y, x + 2, y + 2, VERDE);
		l.R(x + 8, y, x + 10, y + 2, VERDE);
	}

	static void Golpe(Lienzo l, Anclas an, int fuerza) {
		int x = an.cx + 9, y = an.cabezaTop - 1;
		l.Linea(x, y, x + 3 + fuerza, y + 2 + fuerza, ORO);
		l.Linea(x + 1, y - 3, x + 5 + fuerza, y - 3, ORO);
		l.Linea(x, y - 6, x + 3 + fuerza, y - 8 - fuerza, ORO);
	}

	//Capa de efectos de un cuadro: "detras" se pinta antes del cuerpo y "delante" después
	static void Efecto(Lienzo detras, Lienzo delante, string fx, int f, Anclas an, Apariencia a) {
		var md = an.manoDer;
		switch (fx) {
			case "codigo":
			case "codigoSimbolo": {
				bool simbolo = fx == "codigoSimbolo";
				if (f == 0) { delante.R(md.x - 1, md.y - 1, md.x + 1, md.y + 1, VIOLETA_C); break; }
				int w = f == 1 ? 10 : 16, h = f == 1 ? 8 : 12;
				VentanaCodigo(delante, md.x + 2, md.y - h / 2 + (f == 3 ? 1 : 0), w, h, simbolo, f);
				if (f >= 2) Destellos(delante, f, 2, VIOLETA_C, md.x - 2, md.y - 8, md.x + 4, md.y + 8);
				break;
			}
			case "sintaxis": {
				if (f == 0) break;
				int bx = an.cx + 9, by = an.hombro + 10 + (f == 3 ? 1 : 0);
				int esc = f == 1 ? 1 : 2;
				Glifo(delante, G_LLAVE_A, bx, by, VIOLETA, esc);
				Glifo(delante, G_LLAVE_C, bx + 5 * esc + 2 * esc, by, VIOLETA, esc);
				if (f >= 2) Destellos(delante, f + 10, 3, VIOLETA_C, bx - 3, by - 3, bx + 20, by + 20);
				break;
			}
			case "dos": {
				if (f >= 1) Anillo(detras, an.cx, 2.5f, 15f + (f % 2), 4.5f, 1.6f, f >= 2 ? VIOLETA : VIOLETA_O);
				if (f >= 2) {
					//el "2" completo sobre la cabeza
					int gx = an.cx - 5, gy = an.cabezaTop + 5 + (f % 2);
					foreach (var o in new[] { new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
						Glifo(delante, G_DOS, gx + o.x, gy + o.y, VIOLETA_C, 2);
					Glifo(delante, G_DOS, gx, gy, VIOLETA, 2);
					VentanaCodigo(delante, 2, an.hombro - 2 + (f % 2), 11, 9, false, f);
					VentanaCodigo(delante, 51, an.hombro + 2 - (f % 2), 11, 9, false, f + 2);
					Destellos(delante, f + 20, 4, VIOLETA_C, 4, 4, 60, 40);
				}
				break;
			}
			case "estructuras": {
				if (f == 0) { delante.R(md.x - 1, md.y - 1, md.x + 1, md.y + 1, ORO); break; }
				ArbolNodos(delante, md.x + 2, md.y + 1, f);
				break;
			}
			case "paralelo": {
				if (f >= 1) Chip(delante, an.cx - 4, an.cabezaTop + 6, f % 2 == 0);
				if (f >= 2) {
					VentanaCodigo(delante, 3, an.cabezaTop - 4 + (f % 2), 10, 8, true, 0);
					VentanaCodigo(delante, 51, an.cabezaTop - 2 - (f % 2), 10, 8, true, 0);
					VentanaCodigo(delante, 5, an.hombro - 12, 9, 7, false, f);
					VentanaCodigo(delante, 50, an.hombro - 10, 9, 7, false, f + 1);
				}
				break;
			}
			case "red": {
				if (f == 0) { delante.R(md.x - 1, md.y - 2, md.x + 1, md.y, AZUL); break; }
				Cable(delante, md, f == 1 ? 5 : 11, f);
				if (f >= 2) Destellos(delante, f + 30, 3, AZUL_C, md.x + 10, md.y - 5, md.x + 18, md.y + 5);
				break;
			}
			case "telecom": {
				if (f == 0) { delante.R(md.x - 1, md.y - 1, md.x + 1, md.y + 1, AZUL); break; }
				Parabolica(delante, md, f, f);
				break;
			}
			case "ciberseguridad": {
				if (f >= 1) Escudo(detras, an.cx + 14, an.cuerpoBase - 4, f == 1 ? 16 : 22, f == 1 ? 20 : 26, f);
				if (f >= 2) Bits(delante, f + 40, 14, AZUL, AZUL_C, 2, 4, 62, 54);
				break;
			}
			case "proyecto": {
				if (f == 0) { delante.R(md.x - 1, md.y - 1, md.x + 1, md.y + 1, VERDE); break; }
				Gantt(delante, md, f == 1 ? 0 : f == 2 ? 2 : 4);
				break;
			}
			case "gestion": {
				if (f == 0) { delante.R(md.x - 1, md.y - 1, md.x + 1, md.y + 1, VERDE); break; }
				ListaChequeo(delante, md, f);
				break;
			}
			case "ingsoftware": {
				if (f >= 1) Anillo(detras, an.cx, 2.5f, 14f + (f % 2), 4f, 1.4f, f >= 2 ? VERDE : VERDE_O);
				if (f >= 2) {
					Tarjeta(delante, 1, 48 + (f % 2), "IS 1");
					Tarjeta(delante, 38, 49 - (f % 2), "IS 2");
					Diagrama(delante, 3, an.cuerpoBase + 1);
					Diagrama(delante, 50, an.cuerpoBase + 3);
					Destellos(delante, f + 50, 5, VERDE_C, 2, 6, 62, 46);
				}
				break;
			}
		}
	}

	class CuadroProfesor {
		public string nombre;
		public Pose pose;
		public string fx;
		public int f;
		public bool golpe;
		public int fuerzaGolpe;
		public Color brillo = Color.clear;
		public bool fantasmas;
	}

	static Lienzo Componer(Apariencia a, CuadroProfesor c) {
		var pose = c.pose;
		if (c.brillo.a > 0f) { pose.brillo = true; pose.brilloColor = c.brillo; }
		var cuerpo = Dibujar(a, pose, out var an);
		var detras = new Lienzo(a.pr.W, a.pr.H);
		var delante = new Lienzo(a.pr.W, a.pr.H);
		if (!string.IsNullOrEmpty(c.fx)) Efecto(detras, delante, c.fx, c.f, an, a);
		if (c.golpe) Golpe(delante, an, c.fuerzaGolpe);
		detras.Contorno(CONTORNO);
		delante.Contorno(CONTORNO);
		var r = new Lienzo(a.pr.W, a.pr.H);
		r.Pegar(detras, 0, 0);
		if (c.fantasmas) {
			//copias del Paralelo: siluetas lilas a los lados
			var copia = new Lienzo(a.pr.W, a.pr.H);
			for (int i = 0; i < cuerpo.px.Length; i++) {
				var p = cuerpo.px[i];
				if (p.a > 0.5f) copia.px[i] = Color.Lerp(p, Hex("b9a6ff"), 0.62f);
			}
			int off = 11 + (c.f % 2);
			r.Pegar(copia, -off, 1);
			r.Pegar(copia, off, 1);
		}
		r.Pegar(cuerpo, 0, 0);
		r.Pegar(delante, 0, 0);
		return r;
	}

	static SpritesJefe CrearProfesor(Apariencia a) {
		string carpeta = "Profesores/" + Carpeta(a.nombre) + "/";
		var r = new SpritesJefe { nombre = a.nombre };
		Sprite[] Serie(string nombre, params CuadroProfesor[] cuadros) {
			var lista = new Sprite[cuadros.Length];
			for (int i = 0; i < cuadros.Length; i++)
				lista[i] = Guardar(carpeta + nombre + "_" + i, Componer(a, cuadros[i]), ABAJO);
			return lista;
		}
		bool cruzado = a.nombre != "Santana" && a.nombre != "Integrador";
		int reposoBrazo = cruzado ? 6 : 0;
		string fx1 = "", fx2 = "", fxE = "";
		switch (a.nombre) {
			case "Fausto": fx1 = "codigo"; fx2 = "sintaxis"; fxE = "dos"; break;
			case "Iván": fx1 = "codigoSimbolo"; fx2 = "estructuras"; fxE = "paralelo"; break;
			case "Gioberty": fx1 = "red"; fx2 = "telecom"; fxE = "ciberseguridad"; break;
			case "Santana": fx1 = "proyecto"; fx2 = "gestion"; fxE = "ingsoftware"; break;
		}
		Color Brillo(string fx) => fx == "estructuras" ? ORO : a.efecto;

		//Reposo (×4): brazos cruzados, respira
		r.reposo = Serie("reposo",
			new CuadroProfesor { pose = new Pose { brazoIzq = reposoBrazo, brazoDer = reposoBrazo } },
			new CuadroProfesor { pose = new Pose { brazoIzq = reposoBrazo, brazoDer = reposoBrazo } },
			new CuadroProfesor { pose = new Pose { brazoIzq = reposoBrazo, brazoDer = reposoBrazo, cuerpoY = -1 } },
			new CuadroProfesor { pose = new Pose { brazoIzq = reposoBrazo, brazoDer = reposoBrazo, cuerpoY = -1 } });
		//Caminar (×4)
		r.caminata = Serie("caminata",
			new CuadroProfesor { pose = new Pose() },
			new CuadroProfesor { pose = new Pose { levantaIzq = 1, cuerpoY = 1, brazoDer = 1 } },
			new CuadroProfesor { pose = new Pose() },
			new CuadroProfesor { pose = new Pose { levantaDer = 1, cuerpoY = 1, brazoIzq = 1 } });

		//Ataques (×4): preparación, aparece el objeto, objeto completo y variación
		Sprite[] Ataque(string nombre, string fx) {
			if (fx == "") {
				return Serie(nombre,
					new CuadroProfesor { pose = new Pose { brazoDer = 5, brazoIzq = 4 } },
					new CuadroProfesor { pose = new Pose { brazoDer = 2, brazoIzq = 4 }, brillo = a.efecto },
					new CuadroProfesor { pose = new Pose { brazoDer = 2, brazoIzq = 4 }, brillo = a.efecto },
					new CuadroProfesor { pose = new Pose { brazoDer = 2, brazoIzq = 4, cuerpoY = 1 }, brillo = a.efecto });
			}
			bool arriba = fx == "sintaxis";
			var cuadros = new CuadroProfesor[4];
			for (int i = 0; i < 4; i++) {
				var p = i == 0 ? new Pose { brazoDer = arriba ? 4 : 5, brazoIzq = 4 }
					: new Pose { brazoDer = arriba ? 3 : 2, brazoIzq = arriba ? 4 : (i == 3 ? 4 : 1), cuerpoY = i == 3 ? 1 : 0 };
				cuadros[i] = new CuadroProfesor { pose = p, fx = fx, f = i, brillo = i == 0 ? Color.clear : Brillo(fx) };
			}
			return Serie(nombre, cuadros);
		}
		r.ataque1 = Ataque("ataque_principal", fx1);
		r.ataque2 = Ataque("ataque_secundario", fx2);

		//Especial (×6): se agacha, abre los brazos y el efecto late
		{
			bool brazosArriba = fxE == "ingsoftware" || fxE == "";
			var cuadros = new CuadroProfesor[6];
			for (int i = 0; i < 6; i++) {
				Pose p;
				if (i == 0) p = new Pose { brazoIzq = 4, brazoDer = 4, cuerpoY = -1 };
				else if (brazosArriba) p = new Pose { brazoIzq = 3, brazoDer = 3, cuerpoY = i % 2, objetoVisible = false };
				else p = new Pose { brazoIzq = 2, brazoDer = 2, cuerpoY = i >= 2 ? i % 2 : 0 };
				cuadros[i] = new CuadroProfesor { pose = p, fx = fxE, f = i, brillo = i == 0 ? Color.clear : a.efecto, fantasmas = fxE == "paralelo" && i >= 2 };
			}
			r.especial = Serie("especial", cuadros);
		}
		//Recibir daño (×2) con marcas de golpe amarillas
		r.dano = Serie("dano",
			new CuadroProfesor { pose = new Pose { ojosX = true, brazoIzq = 4, brazoDer = 3, inclinado = true, objetoVisible = false }, golpe = true, fuerzaGolpe = 1 },
			new CuadroProfesor { pose = new Pose { ojosCerrados = true, brazoIzq = 4, brazoDer = 0, inclinado = true, cuerpoY = -1, objetoVisible = false }, golpe = true });
		//Derrota (×3): se tambalea, cae de rodillas y queda a gatas
		r.derrota = Serie("derrota",
			new CuadroProfesor { pose = new Pose { ojosCerrados = true, inclinado = true, cuerpoY = -1, objetoVisible = false } },
			new CuadroProfesor { pose = new Pose { arrodillado = true, ojosCerrados = true, brazoIzq = 4, brazoDer = 4, objetoVisible = false } },
			new CuadroProfesor { pose = new Pose { aGatas = true, ojosCerrados = true, inclinado = true, cuerpoY = -3, brazoIzq = 8, brazoDer = 8, objetoVisible = false } });
		//Celebración (graduación): brazos arriba, sin efectos
		r.celebra = Serie("celebra",
			new CuadroProfesor { pose = new Pose { brazoIzq = 3, brazoDer = 3, cuerpoY = 1, objetoVisible = false } },
			new CuadroProfesor { pose = new Pose { brazoIzq = 3, brazoDer = 3, objetoVisible = false } });
		r.sentado = Guardar(carpeta + "sentado", Componer(a, new CuadroProfesor { pose = new Pose { sentado = true, brazoIzq = cruzado ? 6 : 4, brazoDer = cruzado ? 6 : 4, objetoVisible = false } }), ABAJO);
		var frente = Dibujar(a, new Pose { brazoIzq = reposoBrazo, brazoDer = reposoBrazo }, out var an);
		r.retrato = Guardar(carpeta + "retrato", frente.Recorte(an.cx - 16, an.cabezaTop - 22, 32, 28), CENTRO);
		return r;
	}

	static string Carpeta(string n) => n.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u");
}
