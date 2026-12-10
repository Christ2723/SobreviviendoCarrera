using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Profesor del Bucle: repite siempre la misma secuencia y luego "compila" (momento para acercarse y atacar)
public class JefeFausto : Jefe {

	protected override void Configurar() {
		nombre = "Fausto";
		subtitulo = "Laboratorio de Programación";
		frase = "El bucle nunca miente: obsérvenlo.";
		vidaMax = 650f * (1f + 0.32f * k) * Partida.FactorTiempo;
		actor = Profesor.Crear(0, centro);
	}

	protected override IEnumerator Ciclo() {
		while (!Muerto) {
			bool especial = iteraciones % 3 == 2 || (vida < vidaMax * 0.5f && iteraciones % 2 == 1);
			if (especial) {
				Registro.Add("Programación 2");
				actor.Pose(actor.spr.especial, 1f);
				Sobre(actor, b.dos, 1.6f, 4.25f);
				actor.Decir("Especial: Programación 2", 1.4f, VIOLETA);
				HUD.I?.Mensaje("Programación 2: la secuencia se repite con una variación", VIOLETA);
				yield return Esperar(0.9f);
			}
			yield return VentanasCodigo(actor, false, iteraciones);
			yield return Llaves(actor, 2 + Mathf.FloorToInt(k / 2f), false);
			if (especial) {
				yield return VentanasCodigo(actor, true, iteraciones);
				yield return Llaves(actor, 2, true);
			}
			//Compilando: queda quieto y recibe más daño
			actor.Decir("Compilando…", Aviso(2.4f), Color.white);
			multiplicador = 1.25f;
			yield return Esperar(Aviso(2.4f));
			multiplicador = 1f;
			yield return Reposicionar(actor);
			iteraciones++;
		}
	}
}

//Iván: pila de libros (LIFO), árbol de nodos dorados, ventanas violetas y el especial "Paralelo"
public class JefeIvan : Jefe {

	protected override void Configurar() {
		nombre = "Iván";
		subtitulo = "Biblioteca · Estructuras de Datos";
		frase = "Lo último que entra es lo primero que sale.";
		vidaMax = 650f * (1f + 0.32f * k) * Partida.FactorTiempo;
		actor = Profesor.Crear(1, centro);
	}

	protected override IEnumerator Ciclo() {
		while (!Muerto) {
			yield return PilaLibros(actor, 4 + Mathf.FloorToInt(k / 1.5f));
			yield return Reposicionar(actor);
			yield return ArbolNodos(actor, k >= 2f ? 3 : 2);
			yield return VentanasVioletas(actor, 3);
			if (iteraciones % 3 == 2 || (vida < vidaMax * 0.6f && iteraciones % 2 == 0)) yield return Paralelo(actor);
			actor.Decir("Revisando apuntes…", 1.8f);
			yield return Esperar(Aviso(1.8f));
			yield return Reposicionar(actor);
			iteraciones++;
		}
	}
}

//Gioberty: rutas de paquetes entre computadoras, ondas de antena y el escudo "Ciberseguridad"
public class JefeGioberty : Jefe {

	GameObject escudo;

	protected override void Configurar() {
		nombre = "Gioberty";
		subtitulo = "Laboratorio de Redes";
		frase = "Todo paquete sigue su ruta. ¿Y tú?";
		vidaMax = 650f * (1f + 0.32f * k) * Partida.FactorTiempo;
		actor = Profesor.Crear(2, centro);
	}

	protected override IEnumerator Ciclo() {
		while (!Muerto) {
			yield return RutaPaquete(actor, 5 + Mathf.FloorToInt(k));
			yield return Antena(actor, 2 + Mathf.FloorToInt(k / 2f));
			yield return Reposicionar(actor);
			if (iteraciones % 2 == 1 || vida < vidaMax * 0.5f) yield return Ciberseguridad();
			else yield return RutaPaquete(actor, 4);
			actor.Decir("Reiniciando el router…", 1.4f);
			yield return Esperar(Aviso(1.4f));
			iteraciones++;
		}
	}

	//Escudo temporal: es invulnerable, parpadea antes de apagarse y queda sobrecargado (recibe más daño)
	IEnumerator Ciberseguridad() {
		Registro.Add("Ciberseguridad");
		actor.Pose(actor.spr.especial, 1.2f);
		actor.Decir("¡Ciberseguridad!", 1.6f, CIAN);
		Sonido.Efecto(Sonido.I?.sEscudo, 0.9f, 0f);
		invulnerable = true;
		escudo = Flotante(b.escudo, actor.pos, 0.2f, new Color(0.4f, 0.8f, 1f, 0.55f), 0f, 1f, true);
		var seguir = StartCoroutine(SeguirEscudo());
		yield return Esperar(0.6f);
		var r1 = StartCoroutine(RutaPaquete(actor, 4, 0.9f));
		yield return Antena(actor, 2);
		yield return r1;
		//parpadeo de aviso
		actor.Decir("El escudo se apaga…", 1.4f, CIAN);
		float t = 0f;
		var sr = escudo.GetComponent<SpriteRenderer>();
		while (t < 1.4f) {
			t += Time.deltaTime;
			sr.enabled = Mathf.Repeat(t, 0.2f) < 0.11f;
			yield return null;
		}
		StopCoroutine(seguir);
		Destruir(escudo);
		invulnerable = false;
		//sobrecarga: oportunidad de contraataque
		multiplicador = 1.6f;
		actor.Fijar(actor.spr.dano);
		actor.Decir("¡Sobrecarga!", 2.8f, new Color(1f, 0.85f, 0.3f));
		HUD.I?.Mensaje("¡Escudo caído! Contraataca", new Color(1f, 0.85f, 0.3f));
		yield return Esperar(Aviso(2.8f) + 0.4f);
		actor.Soltar();
		multiplicador = 1f;
	}

	IEnumerator SeguirEscudo() {
		while (escudo != null) {
			escudo.transform.position = Iso.V3(actor.pos, 1.1f);
			yield return null;
		}
	}
}

//Santana: cronograma en el suelo, lista de tareas y el especial "Ingeniería de Software 1 y 2"
public class JefeSantana : Jefe {

	protected override void Configurar() {
		nombre = "Santana";
		subtitulo = "Centro de Cómputos";
		frase = "Todo proyecto se entrega según el cronograma.";
		vidaMax = 650f * (1f + 0.32f * k) * Partida.FactorTiempo;
		actor = Profesor.Crear(3, centro);
	}

	protected override IEnumerator Ciclo() {
		while (!Muerto) {
			yield return Cronograma(actor, 3);
			yield return ListaTareas(actor, 3 + Mathf.FloorToInt(k / 2f));
			yield return Reposicionar(actor);
			if (iteraciones % 2 == 1 || vida < vidaMax * 0.5f) yield return IngenieriaSoftware();
			actor.Decir("Revisando entregables…", 1.6f);
			yield return Esperar(Aviso(1.6f));
			iteraciones++;
		}
	}

	//Dos etapas: primero el cronograma; después cronograma y lista de tareas a la vez,
	//con las tareas fuera de las franjas seguras para que siempre quede una ruta.
	IEnumerator IngenieriaSoftware() {
		Registro.Add("Ingeniería de Software");
		actor.Pose(actor.spr.especial, 1.4f);
		actor.Decir("Ingeniería de Software 1", 1.6f, VERDE);
		HUD.I?.Mensaje("Especial: Ingeniería de Software 1 y 2", VERDE);
		yield return Esperar(0.6f);
		yield return Cronograma(actor, 3);
		actor.Decir("Ingeniería de Software 2", 1.6f, VERDE);
		var seguras = new List<Rect>();
		var r = StartCoroutine(Cronograma(null, 2, seguras, 0.6f));
		yield return null;
		yield return ListaTareas(actor, 3, seguras);
		yield return r;
	}
}
