using System.Collections.Generic;
using UnityEngine;

//Parte visual de un personaje: sprite de pie que mira a la cámara, sombra en el suelo y destello al recibir golpes.
public class Cuerpo : MonoBehaviour {

	public SpriteRenderer sr;
	public SpriteRenderer sombra;
	public SpriteRenderer silueta;
	MaterialPropertyBlock mpb;
	float destello;
	Color colorDestello = Color.white;
	static readonly int ID_DESTELLO = Shader.PropertyToID("_Destello");
	static readonly int ID_COLOR = Shader.PropertyToID("_ColorDestello");

	public static Cuerpo Crear(Transform padre, Sprite s, float tamSombra, bool conSilueta = false) {
		var b = Biblioteca.I;
		var go = new GameObject("Cuerpo");
		go.transform.SetParent(padre, false);
		var c = go.AddComponent<Cuerpo>();
		var vis = new GameObject("Sprite");
		vis.transform.SetParent(go.transform, false);
		Iso.DePie(vis.transform);
		c.sr = vis.AddComponent<SpriteRenderer>();
		c.sr.sprite = s;
		c.sr.sharedMaterial = b.matSprite;
		if (tamSombra > 0f) {
			var so = new GameObject("Sombra");
			so.transform.SetParent(go.transform, false);
			so.transform.localPosition = new Vector3(0f, 0.012f, 0f);
			Iso.Plano(so.transform, 45f);
			so.transform.localScale = new Vector3(tamSombra, tamSombra * 0.8f, 1f);
			c.sombra = so.AddComponent<SpriteRenderer>();
			c.sombra.sprite = b.sombra;
			c.sombra.sharedMaterial = b.matTransparente;
			c.sombra.color = new Color(0f, 0f, 0f, 0.45f);
		}
		if (conSilueta) {
			var si = new GameObject("Silueta");
			si.transform.SetParent(vis.transform, false);
			c.silueta = si.AddComponent<SpriteRenderer>();
			c.silueta.sprite = s;
			c.silueta.sharedMaterial = b.matSilueta;
		}
		return c;
	}

	public void Mostrar(Sprite s, bool voltear) {
		if (sr.sprite != s) sr.sprite = s;
		sr.flipX = voltear;
		if (silueta != null) {
			silueta.sprite = s;
			silueta.flipX = voltear;
		}
	}

	public void Destellar(float intensidad = 1f, Color? color = null) {
		destello = Mathf.Max(destello, intensidad);
		colorDestello = color ?? Color.white;
		Aplicar();
	}

	public Color Tinte {
		get => sr.color;
		set => sr.color = value;
	}

	void Update() {
		if (destello > 0f) {
			destello = Mathf.Max(0f, destello - Time.deltaTime * 7f);
			Aplicar();
		}
	}

	void Aplicar() {
		if (mpb == null) mpb = new MaterialPropertyBlock();
		sr.GetPropertyBlock(mpb);
		mpb.SetFloat(ID_DESTELLO, destello);
		mpb.SetColor(ID_COLOR, colorDestello);
		sr.SetPropertyBlock(mpb);
	}

	public static Sprite Cuadro(Sprite[] cuadros, float t, float fps) {
		if (cuadros == null || cuadros.Length == 0) return null;
		int i = Mathf.FloorToInt(t * fps) % cuadros.Length;
		return cuadros[i < 0 ? 0 : i];
	}
}

//Algo que los proyectiles del jugador pueden golpear (enemigos y jefes)
public interface IObjetivo {
	Vector2 Pos { get; }
	float Radio { get; }
	bool Golpeable { get; }
	void Golpear(float dano, Vector2 dir, bool critico);
}

public static class Objetivos {
	public static readonly List<IObjetivo> Lista = new List<IObjetivo>();
}

//Acceso al mapa del nivel actual
public static class Mundo {
	public static Mapa Mapa;
}
