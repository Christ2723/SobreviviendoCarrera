using System;
using UnityEngine;

//Referencias a todo el arte generado (sprites, atlas de baldosas, materiales). Vive en Resources/Biblioteca.asset.

[Serializable]
public class SpritesPersonaje {
	public string nombre;
	public Sprite[] quietoFrente, quietoEspalda, caminarFrente, caminarEspalda;
	public Sprite ataqueFrente, ataqueEspalda, esquiva, dano, derrota;
	public Sprite[] graduado;       //con toga: quieto, recibe el diploma, celebra
	public Sprite retrato;
}

[Serializable]
public class SpritesJefe {
	public string nombre;
	//animaciones como en la hoja de referencia: reposo ×4, caminata ×4, ataques ×4, especial ×6, daño ×2, derrota ×3
	public Sprite[] reposo, caminata, ataque1, ataque2, especial, dano, derrota, celebra;
	public Sprite sentado;
	public Sprite retrato;
}

[Serializable]
public class SpritesEnemigo {
	public Sprite[] mover;
	public Sprite aviso;
}

public class Biblioteca : ScriptableObject {

	static Biblioteca instancia;
	public static Biblioteca I {
		get {
			if (instancia == null) instancia = Resources.Load<Biblioteca>("Biblioteca");
			return instancia;
		}
	}

	[Header("Personajes")]
	public SpritesPersonaje[] personajes;   //Stanley, Christopher, Raidimil
	public SpritesJefe[] jefes;             //Fausto, Iván, Gioberty, Santana, Profesor del Proyecto Integrador
	public SpritesEnemigo[] enemigos;       //Bicho, Virus, Monitor, Impresora, Ventana

	[Header("Mundo")]
	public Texture2D atlas;
	public Material matMundo;
	public Material matSprite;
	public Material matTransparente;
	public Material matEncima;
	public Material matSilueta;
	public Material matLinea;

	[Header("Objetos")]
	public Sprite arbol, zafacon, carpa, mapaCampus, bandera;
	public Sprite palmera, arbusto, farol, monitorMesa, lampara, cafe, letrero, maquinaCafe, router, podio, diploma, birrete, trofeo;
	public Sprite[] decoracionPared;        //pizarra, póster, ventana, reloj, puerta, tablón, pantalla
	public Sprite fachadaUtesa;

	[Header("Efectos")]
	public Sprite blanco, circulo, anillo, sombra, mira, chispa, humo, confeti, flecha;
	public Sprite[] moneda;
	public Sprite proyectilJugador, balaRoja, hoja, chispaAzul, ventanaCodigo, llaveAbre, llaveCierra, nodo, paquete, libro, onda, escudo, casilla, casillaMarcada;
	public Sprite dos, chip;
	public Sprite barrera;

	[Header("Interfaz")]
	public Sprite iconoVida, iconoMoneda, iconoReloj, iconoNivel, iconoEsquiva;
	public Sprite[] iconosMejora;
	public Sprite panel, boton, botonActivo, marco;
}

//Índices del atlas de baldosas (16 x 16 px por baldosa, atlas de 16 x 16 baldosas)
public static class Tiles {
	public const int COLUMNAS = 16;
	public const float TAM = 1f / COLUMNAS;

	//Suelos (2 variantes por zona)
	public const int SUELO_LAB = 0, SUELO_LAB2 = 1, SUELO_BIB = 2, SUELO_BIB2 = 3, SUELO_RED = 4, SUELO_RED2 = 5,
		SUELO_COMP = 6, SUELO_COMP2 = 7, SUELO_AUD = 8, SUELO_AUD2 = 9, ACERA = 10, CESPED = 11, ADOQUIN = 12, CESPED2 = 13,
		PASILLO = 14, UMBRAL = 15;

	//Paredes: región de 1 x 2 baldosas (cara lateral) en las filas 2-3, tapas en la fila 4
	public const int PARED_LAB = 32, PARED_BIB = 33, PARED_RED = 34, PARED_COMP = 35, PARED_AUD = 36, PARED_CAMPUS = 37,
		PARED_PASILLO = 38, PARED_CAMPUS2 = 39;
	public const int TAPA_LAB = 64, TAPA_BIB = 65, TAPA_RED = 66, TAPA_COMP = 67, TAPA_AUD = 68, TAPA_CAMPUS = 69, TAPA_PASILLO = 70;

	//Muebles: tapa (fila 5) y lado (fila 6)
	public const int ESCRITORIO = 80, ESTANTE = 81, RACK = 82, SERVIDOR = 83, BANCO = 84, JARDINERA = 85, COLUMNA = 86,
		MESA = 87, ESCENARIO = 88, CAJA_CABLES = 89, MOSTRADOR = 90, BUTACA = 91;
	public const int LADO = 16;   //el lado está una fila más abajo

	public static Rect UV(int indice, int altoBaldosas = 1) {
		int col = indice % COLUMNAS;
		int fila = indice / COLUMNAS;
		//la fila 0 del atlas está arriba
		float y = 1f - (fila + altoBaldosas) * TAM;
		return new Rect(col * TAM, y, TAM, altoBaldosas * TAM);
	}
}

//Direcciones de la cámara isométrica sobre el suelo (x, z)
public static class Iso {
	public const float GIRO = 45f, INCLINACION = 30f;
	public static readonly Vector2 Derecha = new Vector2(0.70710678f, -0.70710678f);
	public static readonly Vector2 Arriba = new Vector2(0.70710678f, 0.70710678f);
	public static readonly Quaternion Cartel = Quaternion.Euler(0f, GIRO, 0f);
	public static readonly float EstiramientoY = 1f / Mathf.Cos(INCLINACION * Mathf.Deg2Rad);

	public static Vector2 DesdePantalla(Vector2 p) => Derecha * p.x + Arriba * p.y;
	public static Vector2 APantalla(Vector2 d) => new Vector2(Vector2.Dot(d, Derecha), Vector2.Dot(d, Arriba));
	public static Vector3 V3(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
	public static Vector2 V2(Vector3 p) => new Vector2(p.x, p.z);

	//Pone un objeto de pie mirando a la cámara (sin inclinarse hacia las paredes)
	public static void DePie(Transform t, float escala = 1f) {
		t.rotation = Cartel;
		t.localScale = new Vector3(escala, escala * EstiramientoY, escala);
	}

	//Acostado sobre el suelo
	public static void Plano(Transform t, float giroY = 0f) {
		t.rotation = Quaternion.Euler(90f, giroY, 0f);
	}
}
