using UnityEngine;

//Lectura del teclado y el ratón. Las pruebas automáticas pueden simular todo.
public static class Entrada {

	public static bool Simulando;
	public static Vector2 movimientoSimulado;
	public static Vector2? apuntarSimulado;   //punto del suelo (x, z)
	public static bool disparoSimulado;
	static bool esquivaSimulada, pausaSimulada;

	public static void SimularEsquiva() { Simulando = true; esquivaSimulada = true; }
	public static void SimularPausa() { pausaSimulada = true; }

	public static void DejarDeSimular() {
		Simulando = false;
		movimientoSimulado = Vector2.zero;
		apuntarSimulado = null;
		disparoSimulado = false;
		esquivaSimulada = false;
		pausaSimulada = false;
	}

	//WASD (también flechas) en direcciones de pantalla: x = derecha, y = arriba
	public static Vector2 Movimiento {
		get {
			if (Simulando) return Vector2.ClampMagnitude(movimientoSimulado, 1f);
			float x = 0f, y = 0f;
			if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
			if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
			if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
			if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
			return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
		}
	}

	//Punto del suelo bajo el puntero del ratón
	public static Vector2? Apuntado {
		get {
			if (Simulando) return apuntarSimulado;
			var cam = CamaraIso.I;
			if (cam == null) return null;
			return cam.PuntoSuelo(Input.mousePosition);
		}
	}

	//Clic izquierdo mantenido: ráfaga continua
	public static bool Disparando => Simulando ? disparoSimulado : Input.GetMouseButton(0);

	public static bool Esquivar {
		get {
			if (Simulando) {
				bool e = esquivaSimulada;
				esquivaSimulada = false;
				return e;
			}
			return Input.GetKeyDown(KeyCode.Space);
		}
	}

	public static bool Pausa {
		get {
			if (pausaSimulada) {
				pausaSimulada = false;
				return true;
			}
			//P también pausa: en el navegador a pantalla completa, Esc lo usa el navegador para salir
			return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
		}
	}
}
